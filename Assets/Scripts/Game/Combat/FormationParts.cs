using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public sealed class CaseSlot
    {
        public int Column;
        public int Row;
        public EnemyType EnemyType;
        public DragonColorType DragonColorType;
        public float SpawnDelaySeconds;
        public float HpMultiplier = 1f;
    }

    public sealed class CaseLayout
    {
        public int Width;
        public int Height;
        public FormationEntryType Entry;
        public readonly List<CaseSlot> SlotList = new List<CaseSlot>(32);
    }

    public static class FormationParts
    {
        private const int PickTries = 40;

        private static readonly List<FormationPartPoolData> _poolList = new List<FormationPartPoolData>(8);
        private static readonly List<DragonColorType> _colorList = new List<DragonColorType>(8);
        private static readonly List<CaseSlot> _orderList = new List<CaseSlot>(64);
        private static readonly Dictionary<EnemyType, DragonColorType> _oneDict = new Dictionary<EnemyType, DragonColorType>(4);
        private static readonly Dictionary<EnemyType, DragonColorType> _otherDict = new Dictionary<EnemyType, DragonColorType>(4);

        private static FormationShapeType _lastShape = (FormationShapeType)(-1);
        private static FormationEntryType _lastEntry = (FormationEntryType)(-1);
        private static readonly Dictionary<int, int> _stageByPhase = new Dictionary<int, int>(16);
        private static readonly Dictionary<int, int> _keyByPhase = new Dictionary<int, int>(16);
        private static readonly Dictionary<int, int> _prevKeyByPhase = new Dictionary<int, int>(16);

        public static CaseLayout FromCase(FormationCaseData data, IReadOnlyList<FormationCaseSlotData> rows)
        {
            var layout = new CaseLayout { Width = data.Width, Height = data.Height, Entry = FormationEntryType.Straight };
            for(int i = 0; i < rows.Count; ++i)
            {
                layout.SlotList.Add(new CaseSlot
                {
                    Column = rows[i].Column,
                    Row = rows[i].Row,
                    EnemyType = rows[i].EnemyType,
                    DragonColorType = rows[i].DragonColorType,
                    SpawnDelaySeconds = rows[i].SpawnDelaySeconds,
                    HpMultiplier = rows[i].HpMultiplier > 0f ? rows[i].HpMultiplier : 1f,
                });
            }
            return layout;
        }

        public static bool Active(int stageNumber, int phaseNumber)
        {
            var config = GameRoot.Instance.FormationPartConfigDataContainer.Data;
            if (stageNumber < config.PartFromStageNumber)
            {
                return false;
            }
            return stageNumber > config.PartFromStageNumber || phaseNumber >= config.FirstStageFromPhaseNumber;
        }

        public static CaseLayout Build(CombatContext context, int stageNumber, int phaseNumber)
        {
            var root = GameRoot.Instance;
            if (Active(stageNumber, phaseNumber) == false)
            {
                return null;
            }
            var role = root.FormationWaveRoleDataContainer.OfPhase(phaseNumber);
            if (role == null)
            {
                return null;
            }
            var zone = root.ZoneDataContainer.GetByStage(stageNumber);
            var kind = stageNumber % 2 == 1 ? role.MixKindOnOddStage : role.MixKindOnEvenStage;
            var pool = PickPool(role.WaveRole, kind, zone.ChapterNumber);
            if (pool == null)
            {
                return null;
            }
            if (_stageByPhase.TryGetValue(phaseNumber, out var lastStage) && lastStage != stageNumber && _keyByPhase.TryGetValue(phaseNumber, out var lastKey))
            {
                _prevKeyByPhase[phaseNumber] = lastKey;
            }
            _prevKeyByPhase.TryGetValue(phaseNumber, out var prevKey);
            for(int attempt = 0; attempt < PickTries; ++attempt)
            {
                var shape = root.FormationShapeDataContainer.Of(RandomUtil.Pick(pool.ShapeTypeArray));
                var size = root.FormationSizeDataContainer.Get(RandomUtil.Pick(pool.SizeIdArray));
                var entry = RandomUtil.Pick(pool.EntryTypeArray);
                var mix = root.FormationMixDataContainer.Get(RandomUtil.Pick(pool.MixIdArray));
                if (shape == null || size == null || mix == null || size.Width < shape.MinWidth || size.Height < shape.MinHeight
                    || size.Height < mix.MinHeight || mix.MinZone > zone.ChapterNumber)
                {
                    continue;
                }
                if (attempt < PickTries / 2 && (shape.ShapeType == _lastShape || entry == _lastEntry))
                {
                    continue;
                }
                var key = ComboKey(shape, size, entry, mix);
                if (attempt < PickTries * 3 / 4 && key == prevKey)
                {
                    continue;
                }
                _stageByPhase[phaseNumber] = stageNumber;
                _keyByPhase[phaseNumber] = key;
                _lastShape = shape.ShapeType;
                _lastEntry = entry;
                return Make(context, shape, size, entry, mix, zone, stageNumber, phaseNumber);
            }
            return null;
        }

        private static int ComboKey(FormationShapeData shape, FormationSizeData size, FormationEntryType entry, FormationMixData mix)
        {
            return ((((int)shape.ShapeType * 31 + size.Id) * 31 + (int)entry) * 31) + mix.Id;
        }

        private static FormationPartPoolData PickPool(FormationWaveRoleType role, FormationMixKindType kind, int zone)
        {
            _poolList.Clear();
            var all = GameRoot.Instance.FormationPartPoolDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                if (all[i].WaveRole == role && all[i].MixKind == kind && all[i].MinZone <= zone && all[i].Weight > 0f)
                {
                    _poolList.Add(all[i]);
                }
            }
            return _poolList.Count == 0 ? null : RandomUtil.PickWeighted(_poolList, p => p.Weight);
        }

        private static CaseLayout Make(CombatContext context, FormationShapeData shape, FormationSizeData size,
            FormationEntryType entry, FormationMixData mix, ZoneData zone, int stageNumber, int phaseNumber)
        {
            var layout = new CaseLayout { Width = size.Width, Height = size.Height, Entry = entry };
            var scatterFill = GameRoot.Instance.FormationPartConfigDataContainer.Data.ScatterFillFraction;
            for(int r = 0; r < size.Height; ++r)
            {
                for(int c = 0; c < size.Width; ++c)
                {
                    if (Filled(shape.ShapeType, c, r, size.Width, size.Height, scatterFill))
                    {
                        layout.SlotList.Add(new CaseSlot { Column = c, Row = r, EnemyType = EnemyType.Tank });
                    }
                }
            }
            KeepCenter(layout);
            AssignKinds(layout, mix, zone);
            AssignColors(context, layout, mix, stageNumber, phaseNumber);
            return layout;
        }

        private static bool Filled(FormationShapeType shape, int c, int r, int w, int h, float scatterFill)
        {
            var cx = (w - 1) * 0.5f;
            var cy = (h - 1) * 0.5f;
            var dx = Math.Abs(c - cx);
            var half = w * 0.5f;
            switch (shape)
            {
                case FormationShapeType.Wedge:
                    return dx <= half * (r + 1f) / h;
                case FormationShapeType.InvertedWedge:
                    return dx <= half * (h - r) / h;
                case FormationShapeType.Checker:
                    return (c + r) % 2 == 0;
                case FormationShapeType.Gate:
                    return dx >= w / 6f || r == h - 1;
                case FormationShapeType.Hollow:
                    return r == 0 || r == h - 1 || c == 0 || c == w - 1;
                case FormationShapeType.Stairs:
                    return c >= r * w / (float)h;
                case FormationShapeType.Diamond:
                    return dx / half + Math.Abs(r - cy) / (h * 0.5f) <= 1f;
                case FormationShapeType.Columns:
                    return c % 2 == 0;
                case FormationShapeType.Split:
                    return dx >= 1f;
                case FormationShapeType.VShape:
                    return Math.Abs(dx - r * half / h) < 1f;
                case FormationShapeType.Ring:
                {
                    var nx = dx / half;
                    var ny = Math.Abs(r - cy) / (h * 0.5f);
                    var n = nx * nx + ny * ny;
                    return n <= 1f && n >= 0.35f;
                }
                case FormationShapeType.Arrow:
                    return r < h * 0.5f ? dx <= half * (r + 1f) / (h * 0.5f) : dx <= 1f;
                case FormationShapeType.ZigZag:
                    return (c + (r % 2) * 2) % 4 < 2;
                case FormationShapeType.Scatter:
                    return RandomUtil.Chance(scatterFill);
                default:
                    return true;
            }
        }

        private static bool InCenter(CaseLayout layout, CaseSlot slot)
        {
            return slot.Column == (layout.Width - 1) / 2 || slot.Column == layout.Width / 2;
        }

        private static void KeepCenter(CaseLayout layout)
        {
            for(int i = 0; i < layout.SlotList.Count; ++i)
            {
                if (InCenter(layout, layout.SlotList[i]))
                {
                    return;
                }
            }
            layout.SlotList.Add(new CaseSlot { Column = (layout.Width - 1) / 2, Row = 0, EnemyType = EnemyType.Tank });
        }

        private static void AssignKinds(CaseLayout layout, FormationMixData mix, ZoneData zone)
        {
            var slots = layout.SlotList;
            var count = slots.Count;
            var gunners = mix.GunnerFraction > 0f
                ? Math.Min(Math.Max(1, (int)Math.Round(count * mix.GunnerFraction)), Math.Max(1, zone.GunnerScreenCap))
                : 0;
            var assassins = mix.AssassinFraction > 0f ? Math.Max(1, (int)Math.Round(count * mix.AssassinFraction)) : 0;
            var cx = (layout.Width - 1) * 0.5f;
            _orderList.Clear();
            _orderList.AddRange(slots);
            _orderList.Sort((a, b) =>
            {
                var order = b.Row.CompareTo(a.Row);
                if (order != 0)
                {
                    return order;
                }
                switch (mix.GunnerPlacement)
                {
                    case FormationGunnerPlacementType.BackEdges:
                        return Math.Abs(b.Column - cx).CompareTo(Math.Abs(a.Column - cx));
                    case FormationGunnerPlacementType.BackCenter:
                        return Math.Abs(a.Column - cx).CompareTo(Math.Abs(b.Column - cx));
                    default:
                        return a.Column.CompareTo(b.Column);
                }
            });
            if (mix.GunnerPlacement == FormationGunnerPlacementType.BackScatter)
            {
                var back = _orderList.FindAll(s => s.Row >= layout.Height / 2);
                RandomUtil.Shuffle(back);
                _orderList.RemoveAll(s => s.Row >= layout.Height / 2);
                _orderList.InsertRange(0, back);
            }
            var placed = 0;
            for(int i = 0; i < _orderList.Count && placed < gunners; ++i)
            {
                var slot = _orderList[i];
                if (layout.Height > 1 && slot.Row == 0)
                {
                    continue;
                }
                if (InCenter(layout, slot) && OnlyBodyInCenter(layout, slot))
                {
                    continue;
                }
                slot.EnemyType = EnemyType.Gunner;
                placed++;
            }
            for(int tries = 0; tries < count * 3 && assassins > 0; ++tries)
            {
                var slot = slots[RandomUtil.Range(0, count)];
                if (slot.EnemyType == EnemyType.Tank)
                {
                    slot.EnemyType = EnemyType.Assassin;
                    assassins--;
                }
            }
        }

        private static bool OnlyBodyInCenter(CaseLayout layout, CaseSlot candidate)
        {
            for(int i = 0; i < layout.SlotList.Count; ++i)
            {
                var other = layout.SlotList[i];
                if (other != candidate && InCenter(layout, other) && other.EnemyType != EnemyType.Gunner)
                {
                    return false;
                }
            }
            return true;
        }

        private static void AssignColors(CombatContext context, CaseLayout layout, FormationMixData mix, int stageNumber, int phaseNumber)
        {
            if (mix.ColorMode == FormationColorModeType.Mixed)
            {
                return;
            }
            var slots = layout.SlotList;
            _oneDict.Clear();
            _otherDict.Clear();
            for(int i = 0; i < slots.Count; ++i)
            {
                var type = slots[i].EnemyType;
                EnemyColors.Allowed(stageNumber, phaseNumber, type, _colorList);
                if (_colorList.Count == 0)
                {
                    continue;
                }
                if (_oneDict.ContainsKey(type) == false)
                {
                    _oneDict[type] = RandomUtil.Pick(_colorList);
                    _otherDict[type] = RandomUtil.Pick(_colorList);
                }
                var one = _oneDict[type];
                switch (mix.ColorMode)
                {
                    case FormationColorModeType.Single:
                        slots[i].DragonColorType = one;
                        break;
                    case FormationColorModeType.FrontNew:
                        slots[i].DragonColorType = slots[i].Row == 0 ? _colorList[_colorList.Count - 1] : one;
                        break;
                    case FormationColorModeType.TwoAlternate:
                        slots[i].DragonColorType = slots[i].Column % 2 == 0 ? one : _otherDict[type];
                        break;
                }
            }
        }
    }
}
