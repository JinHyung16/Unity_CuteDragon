using System;
using System.Collections.Generic;
using Game.Core;
using Game.Utility;
using Game.DataLoader;

namespace Game.Combat
{
    public static class EnemyColors
    {
        private const int FirstWaveColorCount = 2;

        private static readonly List<DragonColorType> _poolList = new List<DragonColorType>(8);

        private static readonly List<float> _weightList = new List<float>(8);

        private static readonly List<DragonColorType> _groupList = new List<DragonColorType>(4);

        public static void Begin(CombatAugmentState state, int stageId)
        {
            state.StageColorList.Clear();
            var rows = GameRoot.Instance.StageEnemyColorDataContainer.OfStage(stageId);
            if (rows != null)
            {
                state.StageColorList.AddRange(rows);
            }
        }

        public static void Apply(CombatContext context, List<DragonColorType> palette, Enemy e)
        {
            if (palette.Count == 0)
            {
                PickGroupMix(context, palette);
            }
            Paint(context, palette, e);
        }

        public static void PickGroupMix(CombatContext context, List<DragonColorType> group)
        {
            group.Clear();
            var rows = context.Augment.StageColorList;
            var open = Math.Min(rows.Count, FirstWaveColorCount + Math.Max(0, context.Chart.WaveNumber - 1));
            for(int i = 0; i < open; ++i)
            {
                group.Add(rows[i].DragonColorType);
            }
        }

        public static void Mix(CombatContext context, Enemy e)
        {
            var group = context.Chart.VertGroupMixList;
            if (group.Count == 0)
            {
                PickGroupMix(context, _groupList);
                group = _groupList;
            }
            Paint(context, group, e);
        }

        public static void Allowed(int stage, int phase, EnemyType type, List<DragonColorType> into)
        {
            into.Clear();
            var root = GameRoot.Instance;
            var colors = root.EnemyColorDataContainer.Colors(type);
            for(int i = 0; colors != null && i < colors.Count; ++i)
            {
                if (root.ColorIntroDataContainer.Opened(stage, type, colors[i], phase))
                {
                    into.Add(colors[i]);
                }
            }
        }

        public static void Force(Enemy e, DragonColorType color)
        {
            var colors = GameRoot.Instance.EnemyColorDataContainer.Colors(e.Type);
            if (e.Rank != EnemyRankType.Normal || colors == null || colors.Contains(color) == false)
            {
                return;
            }
            SetColor(e, color);
        }

        public static void ApplyElement(Enemy e, ElementType element)
        {
            var root = GameRoot.Instance;
            var colors = root.EnemyColorDataContainer.Colors(e.Type);
            var color = root.ElementDataContainer.Get(element).DragonColorType;
            if (colors != null && colors.Contains(color))
            {
                e.DragonColor = color;
                Repath(e);
            }
            e.Element = element;
        }

        public static void PaintBomber(CombatContext context, Enemy e, DragonColorType? forced = null)
        {
            _poolList.Clear();
            _weightList.Clear();
            var rows = context.Augment.StageColorList;
            for(int i = 0; i < rows.Count; ++i)
            {
                _poolList.Add(rows[i].DragonColorType);
                _weightList.Add(rows[i].Weight);
            }
            Log.Assert(_poolList.Count > 0, $"[EnemyColors] 폭탄병 색 목록이 비었다 stage {context.Field.Stage}");
            var color = forced ?? _poolList[WeightedIndex()];
            SetColor(e, color);
            e.BombType = GameRoot.Instance.BombDataContainer.Of(color).BombType;
        }

        private static void Paint(CombatContext context, List<DragonColorType> palette, Enemy e)
        {
            if (e.Rank != EnemyRankType.Normal || (e.Elite != null && e.Elite.Row.ElementType != ElementType.None))
            {
                return;
            }
            var root = GameRoot.Instance;
            var colors = root.EnemyColorDataContainer.Colors(e.Type);
            if (colors == null)
            {
                return;
            }
            _poolList.Clear();
            _weightList.Clear();
            Allowed(context.Field.Stage, context.Chart.WaveNumber, e.Type, _poolList);
            var rows = context.Augment.StageColorList;
            for(int i = 0; i < _poolList.Count; ++i)
            {
                var weight = 1f;
                for(int r = 0; r < rows.Count; ++r)
                {
                    if (rows[r].DragonColorType == _poolList[i])
                    {
                        weight = rows[r].Weight;
                        break;
                    }
                }
                _weightList.Add(weight);
            }
            if (_poolList.Count == 0)
            {
                return;
            }
            SetColor(e, _poolList[WeightedIndex()]);
        }

        private static void Repath(Enemy e)
        {
            if (e.Type != EnemyType.Bomb && e.Type != EnemyType.Bomber && e.Elite == null && e.LegionBoss == null
                && GameRoot.Instance.EnemyColorDataContainer.TryGet(e.Type, e.DragonColor, out _))
            {
                e.PrefabPath = EnemyVariants.Resolve(e);
            }
        }

        private static void SetColor(Enemy e, DragonColorType color)
        {
            var root = GameRoot.Instance;
            e.DragonColor = color;
            Repath(e);
            e.Element = root.ElementDataContainer.OfColor(color);
            var trait = root.EnemyColorTraitDataContainer.Of(color);
            var again = e.ColorTraited;
            var before = again ? root.EnemyColorTraitDataContainer.Of(e.TraitColor) : null;
            var hp = again ? trait.HpMultiplier / before.HpMultiplier : trait.HpMultiplier;
            e.Hp *= hp;
            e.MaxHp = again ? e.MaxHp * hp : e.Hp;
            e.ColorDamageMul = trait.DamageMultiplier;
            e.ColorTrait = trait;
            var behavior = root.EnemyBehaviorDataContainer.Of(e.Type, color);
            e.BehaviorOn = behavior != null;
            if (behavior != null)
            {
                e.Behavior = behavior.BehaviorType;
                if (e.Type == EnemyType.Tank)
                {
                    e.TankTick = EnemyColorTraits.TickOf(root.TankBehaviorDataContainer.Of(e.Behavior));
                }
            }
            e.ColorTraited = true;
            e.TraitColor = color;
            VertFormation.SyncAssassinGun(e);
        }

        private static int WeightedIndex()
        {
            var total = 0d;
            for(int i = 0; i < _weightList.Count; ++i)
            {
                total += _weightList[i];
            }
            var roll = RandomUtil.Value * total;
            for(int i = 0; i < _weightList.Count; ++i)
            {
                roll -= _weightList[i];
                if (roll < 0d)
                {
                    return i;
                }
            }
            return _weightList.Count - 1;
        }
    }
}
