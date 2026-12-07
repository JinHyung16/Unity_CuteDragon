using System;
using Game.Core;
using Game.Utility;
using Game.DataLoader;

namespace Game.Combat
{
    public static class VertFormation
    {
        private const int StateFill = 3;
        private const int StateHold = 4;
        private const int StateSolo = 5;
        private const int StateDrop = 6;
        private const int StateAssassin = 7;
        private const int StateLine = 8;
        private const int StateReturn = 12;

        public static bool Enabled(CombatContext context)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            return context.Chart.On
                && formationConfigData.FormHoldEnabled != 0;
        }

        public static bool Holding(Enemy e)
        {
            return e.VertState == StateLine;
        }

        public static bool Handles(CombatContext context, Enemy e)
        {
            return e.VertState >= 0;
        }

        public static void NewWave(CombatContext context, int stageWave, int plannedSize, bool keepColors = false)
        {
            var chart = context.Chart;
            var gameRoot = GameRoot.Instance;
            var config = gameRoot.StageScalingConfigDataContainer.Data;

            var stageId = GameManager.Instance.ChartMgr.StageId;
            var stage = gameRoot.StageDataContainer.Get(stageId);
            var phase = gameRoot.StagePhaseDataContainer.Get(stageId, stageWave);

            chart.VertWaveN = stageWave;
            chart.IdVertGroupCycleDict.Clear();
            chart.IdVertGroupLaneDict.Clear();
            chart.VertPlanned = Math.Max(1, plannedSize);
            chart.VertCols = Math.Max(3, Math.Min(stage.FormationColumns,
                (int)Math.Ceiling(chart.VertPlanned / 2d)));
            chart.VertShape = phase.FormationType;
            SetSlot(chart, config);
            chart.VertCount = 0;
            chart.VertEliteCount = 0;
            chart.VertEntry = phase.EntryType;
            chart.VertLineLeft = 0;
            chart.VertLineBatch = 0;
            chart.VertAssassinLeft = 0;
            chart.VertAssassinNext = 0f;
            chart.VertDropDepth = 0f;
            chart.VertGroupIndex = 0;
            chart.VertGroupMixList.Clear();
            if (keepColors == false)
            {
                chart.VertWaveColorList.Clear();
                chart.VertDropColorList.Clear();
            }
        }

        public static void NewGroup(CombatContext context)
        {
            var chart = context.Chart;
            chart.VertGroupIndex++;
            EnemyColors.PickGroupMix(context, chart.VertGroupMixList);
            chart.VertDropDepth = 0f;
            chart.VertLineLeft = 0;
            chart.VertLineBatch = 0;
            chart.VertAssassinLeft = 0;
            chart.VertAssassinNext = 0f;
        }

        public static bool InLine(EnemyType type)
        {
            var gameRoot = GameRoot.Instance;
            return gameRoot.EnemyStatDataContainer.Get(gameRoot.EnemyDataContainer.Get(type).StatEnemyType).LineCount > 1;
        }

        public static void BeginBatch(CombatContext context, int lineCount)
        {
            context.Chart.VertLineBatch = lineCount;
        }

        public static void Assign(CombatContext context, Enemy e)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            e.VertGroup = context.Chart.VertGroupIndex;
            if (e.MoveType == EnemyMoveType.Assassin)
            {
                AssignAssassin(context, e);
                return;
            }
            e.DescendSpeed = DescendSpeedOf(context, e);
            if (e.MoveType != EnemyMoveType.Formation)
            {
                AssignDrop(context, e);
                e.X = ClampInside(context, e.X, EnemyBodies.HalfBox(e));
                return;
            }

            var chart = context.Chart;
            var gameRoot = GameRoot.Instance;
            var config = gameRoot.StageScalingConfigDataContainer.Data;
            var camX = context.Field.CamX;
            var top = HiddenTop(context, e);

            EnemyColors.Apply(context, chart.VertWaveColorList, e);
            var idx = FreeSlot(context, e);
            chart.VertCount++;
            var stage = gameRoot.StageDataContainer.Get(GameManager.Instance.ChartMgr.StageId);
            ShapeOffset(chart, stage, config, idx, out var offsetX, out var offsetY);
            var lane = offsetX / stage.FormationGapX;
            e.VertIndex = idx;
            e.VertRow = (int)Math.Round(offsetY / stage.FormationGapY);
            e.VertState = StateFill;
            e.VertWait = 0f;
            e.Angle = (float)(Math.PI * 0.5d);
            e.FormationHold = true;
            ArmGun(e);
            ArmGunnerHold(context, e);

            SlotOf(context, e, config, out var slotX, out var slotY);

            switch (chart.VertEntry)
            {
                case ChartEntryType.VDive:
                    e.X = ClampInside(context, camX + lane * formationConfigData.EntryVDiveGapX, EnemyBodies.HalfBox(e));
                    e.Y = top - 130f - Math.Abs(lane) * formationConfigData.EntryVDiveStep;
                    return;
                default:
                    e.X = ClampInside(context, slotX + (float)((RandomUtil.Value - 0.5d) * 60d), EnemyBodies.HalfBox(e));
                    e.Y = top - 90f - e.VertRow * 70f;
                    return;
            }
        }

        public static float ClampInside(CombatContext context, float x, float half)
        {
            var edge = CombatContext.VisibleWidth * 0.5f - half;
            if (edge <= 0f)
            {
                return context.Field.CamX;
            }
            return Math.Max(context.Field.CamX - edge, Math.Min(context.Field.CamX + edge, x));
        }

        private static readonly global::System.Collections.Generic.List<bool> _slotUsedList =
            new global::System.Collections.Generic.List<bool>(64);

        private static bool HoldsSlot(Enemy e)
        {
            return e.Dead == false && e.Elite == null && e.MoveType == EnemyMoveType.Formation && e.VertState >= 0;
        }

        private static int FreeSlot(CombatContext context, Enemy self)
        {
            _slotUsedList.Clear();
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e == self || HoldsSlot(e) == false)
                {
                    continue;
                }
                while (_slotUsedList.Count <= e.VertIndex)
                {
                    _slotUsedList.Add(false);
                }
                _slotUsedList[e.VertIndex] = true;
            }
            for(int i = 0; i < _slotUsedList.Count; ++i)
            {
                if (_slotUsedList[i] == false)
                {
                    return i;
                }
            }
            return _slotUsedList.Count;
        }

        public static bool SlotsFit(CombatContext context, global::System.Collections.Generic.List<EnemyType> pendingList)
        {
            if (Enabled(context) == false)
            {
                return true;
            }
            var incoming = 0;
            for(int i = 0; i < pendingList.Count; ++i)
            {
                if (GameRoot.Instance.EnemyDataContainer.Get(pendingList[i]).MoveType == EnemyMoveType.Formation
                    && MobRoster.Gunner(pendingList[i]) == false)
                {
                    incoming++;
                }
            }
            if (incoming == 0)
            {
                return true;
            }
            var held = 0;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                if (HoldsSlot(enemies[i]))
                {
                    held++;
                }
            }
            var capacity = context.Chart.VertCapacity;
            return held == 0 || held + Math.Min(incoming, capacity) <= capacity;
        }

        public static void PlaceCase(CombatContext context, Enemy e, CaseLayout formationCase, CaseSlot slot)
        {
            if (e.VertState != StateDrop)
            {
                return;
            }
            var stat = GameRoot.Instance.EnemyStatDataContainer.Get(GameRoot.Instance.EnemyDataContainer.Get(e.Type).StatEnemyType);
            var rowGap = stat.LineGap * e.R / stat.Radius;
            var columnGap = CombatContext.VisibleWidth / Math.Max(1, formationCase.Width);
            var x = context.Field.CamX + (slot.Column - (formationCase.Width - 1) * 0.5f) * columnGap;
            e.VertViaX = ClampInside(context, x, EnemyBodies.HalfBox(e));
            e.VertViaY = HoldOffset(slot.Row * rowGap);
            EnemyColorTraits.AssignSlot(e, slot.Column, formationCase.Width, slot.Row, formationCase.Height, columnGap, rowGap);
            e.Y = HiddenTop(context, e) - slot.Row * rowGap - EntryLead(formationCase, slot);
            e.X = e.VertViaX;
            e.DropCleared = true;
        }

        private static float EntryLead(CaseLayout layout, CaseSlot slot)
        {
            var step = GameRoot.Instance.FormationConfigDataContainer.Data.EntryVDiveStep;
            var center = (layout.Width - 1) * 0.5f;
            var offset = slot.Column - center;
            switch (layout.Entry)
            {
                case FormationEntryType.VDive:
                    return Math.Abs(offset) * step;
                case FormationEntryType.LeftSlant:
                    return slot.Column * step;
                case FormationEntryType.RightSlant:
                    return (layout.Width - 1 - slot.Column) * step;
                case FormationEntryType.Converge:
                    return (center - Math.Abs(offset)) * step;
                case FormationEntryType.Zipper:
                    return (slot.Row % 2 == 0 ? slot.Column : layout.Width - 1 - slot.Column) * step * 0.5f;
                default:
                    return 0f;
            }
        }

        private static void AssignDrop(CombatContext context, Enemy e)
        {
            var chart = context.Chart;
            var stat = GameRoot.Instance.EnemyStatDataContainer.Get(
                GameRoot.Instance.EnemyDataContainer.Get(e.Type).StatEnemyType);
            var camX = context.Field.CamX;
            var top = HiddenTop(context, e);
            var depthPhase = GameRoot.Instance.StagePhaseDataContainer.Get(GameManager.Instance.ChartMgr.StageId, chart.VertWaveN);
            if (depthPhase != null && depthPhase.DropDepthMaxSeconds > 0f && e.DescendSpeed > 0f)
            {
                chart.VertDropDepth = Math.Min(chart.VertDropDepth, depthPhase.DropDepthMaxSeconds * e.DescendSpeed * context.Field.EntryBackgroundMultiplier);
            }

            e.VertState = StateDrop;
            e.VertFlyS = 0f;
            e.DropWaitT = 0f;
            e.DropCleared = stat.LineCount > 1;
            e.FormationHold = false;
            e.Angle = (float)(Math.PI * 0.5d);

            var reach = CombatContext.VisibleWidth * 0.5f - EnemyBodies.HalfBox(e);
            var lane = camX + (float)((RandomUtil.Value * 2d - 1d) * Math.Max(0f, reach));
            if (stat.LineCount > 1)
            {
                var phase = GameRoot.Instance.StagePhaseDataContainer
                    .Get(GameManager.Instance.ChartMgr.StageId, chart.VertWaveN);
                var lineGap = stat.LineGap * e.R / stat.Radius;
                var beat = lineGap * GameRoot.Instance.WaveConfigDataContainer.Data.TankLineBeatFraction;
                var columnGap = stat.LineColumnGap * e.R / stat.Radius;
                var lines = Math.Max(1, phase.TankLineCount);
                var group = stat.LineCount * lines;
                if (chart.VertLineLeft <= 0)
                {
                    chart.VertLineSize = chart.VertLineBatch > 0 ? Math.Min(group, chart.VertLineBatch) : group;
                    chart.VertLineLeft = chart.VertLineSize;
                    var halfWidth = (lines - 1) * columnGap * 0.5f;
                    chart.VertLineFlip = RandomUtil.Chance(0.5);
                    chart.VertLineColorList.Clear();
                    if (chart.VertSpotNext < chart.VertSpotXList.Count)
                    {
                        chart.VertLineX = chart.VertSpotXList[chart.VertSpotNext];
                        chart.VertLineBase = chart.VertSpotBaseList[chart.VertSpotNext];
                        chart.VertSpotNext++;
                    }
                    else
                    {
                        chart.VertLineX = AimsAtElpis(context, chart.VertGroupIndex) ? ElpisLane(context, reach, halfWidth)
                            : BlockCenter(context, reach, halfWidth);
                        FreeDropX(context, e.R, halfWidth, ref chart.VertLineX);
                        chart.VertLineBase = 0;
                    }
                }
                EnemyColors.Apply(context, chart.VertLineColorList, e);
                var seat = chart.VertLineSize - chart.VertLineLeft;
                var column = seat % lines;
                var row = seat / lines;
                var fullRows = chart.VertLineSize / lines;
                var center = row >= fullRows ? (lines - (chart.VertLineSize - fullRows * lines)) * 0.5f : 0f;
                e.VertViaX = chart.VertLineX + (column + center - (lines - 1) * 0.5f) * columnGap;
                var order = LineOrder(phase.TankLineDropType, column, lines, chart.VertLineFlip);
                e.Y = top - chart.VertDropDepth - row * lineGap - order * beat;
                e.VertViaY = HoldOffset((chart.VertLineBase + row) * lineGap);
                EnemyColorTraits.AssignSlot(e, column, lines, row, (chart.VertLineSize + lines - 1) / lines, columnGap, lineGap);
                chart.VertLineLeft--;
                if (chart.VertLineBatch > 0)
                {
                    chart.VertLineBatch--;
                }
                if (chart.VertLineLeft == 0)
                {
                    var rows = (chart.VertLineSize + lines - 1) / lines;
                    chart.VertDropDepth += rows * lineGap + stat.LineBlockGap * e.R / stat.Radius;
                    if (phase.TankLineDropType != EnemyLineDropType.Abreast)
                    {
                        chart.VertDropDepth += (lines - 1) * beat;
                    }
                }
            }
            else
            {
                EnemyColors.Apply(context, chart.VertDropColorList, e);
                e.VertViaX = lane;
                e.Y = top - chart.VertDropDepth;
                e.VertViaY = HoldOffset(chart.VertDropDepth);
                chart.VertDropDepth += stat.LineGap;
            }
            e.X = e.VertViaX;

            if (ArmGun(e))
            {
                e.FireCooldown = FirstCooldown(context, e);
            }
        }

        public static void PackCrowd(CombatContext context, int from)
        {
            var enemies = context.EnemyList;
            if (from >= enemies.Count)
            {
                return;
            }
            var cell = 0f;
            for(int i = from; i < enemies.Count; ++i)
            {
                cell = Math.Max(cell, EnemyBodies.HalfBox(enemies[i]) * 2f);
            }
            var reach = CombatContext.VisibleWidth * 0.5f - cell * 0.5f;
            cell *= GameRoot.Instance.CombatMotionStyleDataContainer.Data.LastCrowdSpacing;
            var columns = Math.Max(2, (int)(reach * 2f / cell) + 1);
            var gap = reach * 2f / (columns - 1);
            var camX = context.Field.CamX;
            var top = HiddenTop(context, enemies[from]);
            for(int i = from; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                var seat = i - from;
                e.VertViaX = e.X = camX - reach + seat % columns * gap;
                e.Y = top - seat / columns * cell;
            }
        }

        public static bool ReserveLines(CombatContext context, EnemyType lineType, int lineCount)
        {
            var chart = context.Chart;
            chart.VertSpotXList.Clear();
            chart.VertSpotBaseList.Clear();
            chart.VertSpotNext = 0;
            var gameRoot = GameRoot.Instance;
            var phase = gameRoot.StagePhaseDataContainer.Get(GameManager.Instance.ChartMgr.StageId, chart.VertWaveN);
            if (lineCount <= 0 || phase.TankLineDropType == EnemyLineDropType.Wall)
            {
                return true;
            }
            var stat = gameRoot.EnemyStatDataContainer.Get(gameRoot.EnemyDataContainer.Get(lineType).StatEnemyType);
            var lineGap = stat.LineGap;
            var columnGap = stat.LineColumnGap;
            var lines = Math.Max(1, phase.TankLineCount);
            var group = stat.LineCount * lines;
            var reach = CombatContext.VisibleWidth * 0.5f - EnemyBodies.HalfBox(stat.Radius);
            var halfWidth = (lines - 1) * columnGap * 0.5f;
            _reservedList.Clear();
            var left = lineCount;
            while (left > 0)
            {
                var size = Math.Min(group, left);
                var rows = (size + lines - 1) / lines;
                var x = AimsAtElpis(context, chart.VertGroupIndex + 1) ? ElpisLane(context, reach, halfWidth)
                    : BlockCenter(context, reach, halfWidth);
                if (FreeLineSpot(context, rows, lineGap, halfWidth, columnGap, reach, ref x, out var lineBase) == false)
                {
                    chart.VertSpotXList.Clear();
                    chart.VertSpotBaseList.Clear();
                    _reservedList.Clear();
                    return false;
                }
                chart.VertSpotXList.Add(x);
                chart.VertSpotBaseList.Add(lineBase);
                _reservedList.Add(new Spot
                {
                    X = x,
                    HalfWidth = halfWidth,
                    Top = HoldOffset(lineBase * lineGap) - lineGap * 0.5f,
                    Bottom = HoldOffset((lineBase + rows - 1) * lineGap) + lineGap * 0.5f,
                });
                left -= size;
            }
            _reservedList.Clear();
            return true;
        }

        private struct Spot
        {
            public float X;
            public float HalfWidth;
            public float Top;
            public float Bottom;
        }

        private static readonly global::System.Collections.Generic.List<Spot> _reservedList =
            new global::System.Collections.Generic.List<Spot>(4);

        private static bool FreeLineSpot(CombatContext context, int rows, float lineGap, float halfWidth, float columnGap,
            float reach, ref float centerX, out int lineBase)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            var deepest = (CombatContext.ViewH - CombatContext.VisibleHeight) * 0.5f
                + CombatContext.VisibleHeight * formationConfigData.FormHoldStopDepthFraction;
            var bands = Math.Max(0, (int)((deepest - formationConfigData.FormHoldFormTop) / lineGap) - rows + 1);
            var camX = context.Field.CamX;
            var span = Math.Max(0f, reach - halfWidth);
            var step = columnGap * 0.5f;
            var preferX = centerX;
            var found = false;
            var bestX = centerX;
            var bestBase = 0;
            var bestShift = float.MaxValue;
            for(int k = 0; k <= bands; ++k)
            {
                var top = HoldOffset(k * lineGap) - lineGap * 0.5f;
                var bottom = HoldOffset((k + rows - 1) * lineGap) + lineGap * 0.5f;
                for(float x = camX - span; x <= camX + span + 0.5f; x += step)
                {
                    var shift = Math.Abs(x - preferX) + k * columnGap;
                    if (shift >= bestShift || Occupied(context, top, bottom, x, halfWidth, columnGap))
                    {
                        continue;
                    }
                    found = true;
                    bestShift = shift;
                    bestX = x;
                    bestBase = k;
                }
            }
            centerX = bestX;
            lineBase = bestBase;
            return found;
        }

        private static bool Occupied(CombatContext context, float top, float bottom, float x, float halfWidth, float columnGap)
        {
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var other = context.EnemyList[i];
                if (other.Dead || other.DescendSpeed > 0f || other.VertState < StateLine && other.VertState != StateDrop)
                {
                    continue;
                }
                if (other.VertViaY > top && other.VertViaY < bottom
                    && Math.Abs(other.VertViaX + other.GatherX - x) < halfWidth + columnGap * 0.9f)
                {
                    return true;
                }
            }
            for(int i = 0; i < _reservedList.Count; ++i)
            {
                var spot = _reservedList[i];
                if (spot.Top < bottom && spot.Bottom > top
                    && Math.Abs(spot.X - x) < spot.HalfWidth + halfWidth + columnGap * 0.9f)
                {
                    return true;
                }
            }
            return false;
        }

        private static float HoldOffset(float depth)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            var deepest = (CombatContext.ViewH - CombatContext.VisibleHeight) * 0.5f
                + CombatContext.VisibleHeight * formationConfigData.FormHoldStopDepthFraction;
            return Math.Min(formationConfigData.FormHoldFormTop + depth, deepest);
        }

        private static float SlotTop(CombatContext context)
        {
            return context.Field.BossCamY - CombatContext.ViewH * 0.5f;
        }

        private const int AimWave = 1;

        private const int AimGroup = 2;

        private static bool AimsAtElpis(CombatContext context, int groupIndex)
        {
            return CombatTutorials.IsGuideStage(context) && context.Chart.VertWaveN == AimWave && groupIndex == AimGroup;
        }

        private static float ElpisLane(CombatContext context, float reach, float halfWidth)
        {
            var room = Math.Max(0f, reach - halfWidth);
            var camX = context.Field.CamX;
            return Math.Max(camX - room, Math.Min(camX + room, context.PlayerState.X));
        }

        private static readonly global::System.Collections.Generic.List<float> _dropEdgeList =
            new global::System.Collections.Generic.List<float>();

        private static bool FreeDropX(CombatContext context, float radius, float halfWidth, ref float x)
        {
            var gap = GameRoot.Instance.EnemyConfigDataContainer.Data.DropMinGap;
            var camX = context.Field.CamX;
            var room = Math.Max(0f, CombatContext.VisibleWidth * 0.5f - radius - halfWidth);
            var low = camX - room;
            var high = camX + room;
            _dropEdgeList.Clear();
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var other = context.EnemyList[i];
                if (other.Dead || Hidden(context, other))
                {
                    continue;
                }
                var pad = other.R + radius + halfWidth + gap;
                _dropEdgeList.Add(other.X - pad);
                _dropEdgeList.Add(other.X + pad);
            }
            var want = Math.Max(low, Math.Min(high, x));
            var best = float.MaxValue;
            for(int c = -1; c < _dropEdgeList.Count; ++c)
            {
                var pick = c < 0 ? want : Math.Max(low, Math.Min(high, _dropEdgeList[c]));
                if (Math.Abs(pick - want) >= best || Blocked(pick))
                {
                    continue;
                }
                best = Math.Abs(pick - want);
                x = pick;
            }
            if (best < float.MaxValue)
            {
                return true;
            }
            x = WidestBodyGap(context, low, high, want);
            return false;
        }

        private static bool Hidden(CombatContext context, Enemy other)
        {
            if (other.VertState == StateDrop && other.DropCleared && other.DescendSpeed <= 0f)
            {
                return false;
            }
            return FieldWorld.OffVisible(context, other.X, other.Y, 0f);
        }

        private static bool Blocked(float x)
        {
            for(int i = 0; i < _dropEdgeList.Count; i += 2)
            {
                if (x > _dropEdgeList[i] && x < _dropEdgeList[i + 1])
                {
                    return true;
                }
            }
            return false;
        }

        private static float WidestBodyGap(CombatContext context, float low, float high, float want)
        {
            _dropEdgeList.Clear();
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var other = context.EnemyList[i];
                if (other.Dead || Hidden(context, other))
                {
                    continue;
                }
                _dropEdgeList.Add(Math.Max(low, Math.Min(high, other.X)));
            }
            if (_dropEdgeList.Count == 0)
            {
                return want;
            }
            _dropEdgeList.Sort();
            var widest = _dropEdgeList[0] - low;
            var x = low;
            for(int i = 1; i < _dropEdgeList.Count; ++i)
            {
                if (_dropEdgeList[i] - _dropEdgeList[i - 1] > widest)
                {
                    widest = _dropEdgeList[i] - _dropEdgeList[i - 1];
                    x = (_dropEdgeList[i] + _dropEdgeList[i - 1]) * 0.5f;
                }
            }
            if (high - _dropEdgeList[_dropEdgeList.Count - 1] > widest)
            {
                x = high;
            }
            return x;
        }

        private static float BlockCenter(CombatContext context, float reach, float halfWidth)
        {
            var chart = context.Chart;
            var room = Math.Max(0f, reach - halfWidth);
            var previous = chart.VertBlockX;
            var x = (float)(RandomUtil.Value * 2d - 1d) * room;
            if (chart.NextEntryPending)
            {
                chart.NextEntryPending = false;
                x = chart.NextEntrySide * room;
            }
            else if (Math.Abs(x - previous) < room * 0.5f)
            {
                x = Math.Max(-room, Math.Min(room, previous > 0f ? x - room : x + room));
            }
            chart.VertBlockX = x;
            return context.Field.CamX + x;
        }

        private static void AssignAssassin(CombatContext context, Enemy e)
        {
            var chart = context.Chart;
            if (chart.VertAssassinLeft <= 0 || chart.VertAssassinRow == null)
            {
                var pick = GameRoot.Instance.AssassinPathDataContainer.Pick();
                chart.VertAssassinRow = pick;
                chart.VertAssassinLeft = Math.Max(1, pick.FlockSize);
                chart.VertAssassinSide = RandomUtil.Chance(0.5) ? 1f : -1f;
                chart.VertAssassinStart = chart.VertAssassinNext;
                chart.VertAssassinNext += chart.VertAssassinLeft * pick.FlockGapSeconds + pick.FlockSpacingSeconds;
            }
            var row = chart.VertAssassinRow;
            var seat = Math.Max(1, row.FlockSize) - chart.VertAssassinLeft;
            chart.VertAssassinLeft--;

            e.VertState = StateAssassin;
            e.FormationHold = false;
            e.VertSide = 1f;
            EnemyColors.Apply(context, chart.VertDropColorList, e);
            e.VertWait = row.FlockSpacingSeconds;
            e.VertFlyS = -(chart.VertAssassinStart + seat * row.FlockGapSeconds);
            e.AssassinRow = row;
            AssassinSync(context, e);
            e.Angle = (float)(Math.PI * 0.5d);

            if (ArmGun(e))
            {
                e.FireCooldown = FirstCooldown(context, e);
                SyncAssassinGun(e);
            }
        }

        public static void NextFlock(CombatContext context, bool fresh)
        {
            var chart = context.Chart;
            chart.VertAssassinLeft = fresh || chart.VertAssassinRow == null ? 0 : 1;
        }

        public static void SeatAssassin(CombatContext context, Enemy e, CaseLayout layout, CaseSlot slot)
        {
            var stat = GameRoot.Instance.EnemyStatDataContainer.Get(GameRoot.Instance.EnemyDataContainer.Get(e.Type).StatEnemyType);
            var rowGap = stat.LineGap * e.R / stat.Radius;
            var columnGap = CombatContext.VisibleWidth / Math.Max(1, layout.Width);
            var edge = Math.Max(0f, CombatContext.VisibleWidth * 0.5f - EnemyBodies.HalfBox(e));
            var shift = (slot.Column - (layout.Width - 1) * 0.5f) * columnGap;
            var path = MovePathTable.Get(e.AssassinPathId);
            e.AssassinSeated = true;
            e.AssassinShift = Math.Max(-edge, Math.Min(edge, shift));
            e.VertFlyS = path != null && path.Length > 0f ? -slot.Row * rowGap / path.Length * e.AssassinSeconds : 0f;
            AssassinSync(context, e);
            e.Y -= SeatLead(e);
        }

        private static float SeatLead(Enemy e)
        {
            if (e.AssassinSeated == false || e.VertFlyS >= 0f || e.AssassinSeconds <= 0f)
            {
                return 0f;
            }
            var path = MovePathTable.Get(e.AssassinPathId);
            return path != null ? -e.VertFlyS / e.AssassinSeconds * path.Length : 0f;
        }

        public static void SyncAssassinGun(Enemy e)
        {
            if (e.MoveType != EnemyMoveType.Assassin || e.Attack == null)
            {
                return;
            }
            e.Shoot = e.BehaviorOn && GameRoot.Instance.AssassinBehaviorDataContainer.Of(e.Behavior).Fires;
        }

        private static float FirstCooldown(CombatContext context, Enemy e)
        {
            var span = (float)RandomUtil.Range(e.Attack.FireIntervalMin, e.Attack.FireIntervalMax);
            return MobRoster.Gunner(e.Type) ? span / context.Chart.AttackMultiplier : span;
        }

        private static void AssassinSync(CombatContext context, Enemy e)
        {
            var row = e.AssassinRow;
            e.AssassinPathId = MovePathTable.IdOf(row.MovePathType);
            e.AssassinSeconds = row.TraverseSeconds;
            e.AssassinLift = 0f;
            AssassinPoint(context, e, 0f, out var x, out var y, out _);
            if (Math.Abs(x - context.Field.CamX) < HiddenSide(e) && y > HiddenTop(context, e))
            {
                e.AssassinLift = HiddenTop(context, e) - y;
                y += e.AssassinLift;
            }
            e.X = x;
            e.Y = y;
        }

        private static void MoveAssassin(CombatContext context, Enemy e, float dt)
        {
            var pace = AssassinPace(e);
            e.VertFlyS += dt * pace;
            if (e.VertFlyS > e.AssassinSeconds && e.AssassinSeconds > 0f)
            {
                var path = MovePathTable.Get(e.AssassinPathId);
                var speed = path != null ? path.Length / e.AssassinSeconds : 0f;
                e.X += e.VertViaX * speed * dt * pace;
                e.Y += e.VertViaY * speed * dt * pace;
                if (FieldWorld.OffVisible(context, e.X, e.Y, e.R * GoneRadii))
                {
                    e.VertFlyS = -e.VertWait;
                }
                return;
            }
            var k = e.AssassinSeconds > 0f ? Math.Max(0f, Math.Min(1f, e.VertFlyS / e.AssassinSeconds)) : 1f;
            AssassinPoint(context, e, k, out var x, out var y, out var angle);
            y -= SeatLead(e);
            if (e.AssassinSeated && k < AssassinLiftSpan && (x != e.X || y != e.Y))
            {
                angle = (float)Math.Atan2(y - e.Y, x - e.X);
            }
            e.X = x;
            e.Y = y;
            e.VertViaX = (float)Math.Cos(angle);
            e.VertViaY = (float)Math.Sin(angle);
            if (e.VertFlyS > 0f)
            {
                e.Angle = angle;
            }
        }

        private static float AssassinPace(Enemy e)
        {
            if (e.BehaviorOn == false)
            {
                return 1f;
            }
            var behavior = GameRoot.Instance.AssassinBehaviorDataContainer.Of(e.Behavior);
            if (behavior == null)
            {
                return 1f;
            }
            if (behavior.ShiftEndPathFraction <= behavior.ShiftStartPathFraction || e.AssassinSeconds <= 0f)
            {
                return behavior.SpeedMultiplier;
            }
            var k = Math.Max(0f, Math.Min(1f, e.VertFlyS / e.AssassinSeconds));
            var t = Math.Max(0f, Math.Min(1f, (k - behavior.ShiftStartPathFraction) / (behavior.ShiftEndPathFraction - behavior.ShiftStartPathFraction)));
            var eased = t * t * (3f - 2f * t);
            return behavior.SpeedMultiplier + (behavior.ShiftSpeedMultiplier - behavior.SpeedMultiplier) * eased;
        }

        private static void AssassinPoint(CombatContext context, Enemy e, float k, out float x, out float y,
            out float angle)
        {
            var path = MovePathTable.Get(e.AssassinPathId);
            var distance = path != null ? Math.Min(k * path.Length, path.Length - 0.01f) : 0f;
            MovePathTable.Sample(e.AssassinPathId, distance, out var px, out var py, out var dirX, out var dirY);
            x = context.Field.CamX + px * e.VertSide;
            if (e.AssassinSeated)
            {
                x = context.Field.CamX + e.AssassinShift + px * e.VertSide * Math.Min(1f, k / AssassinLiftSpan);
            }
            y = context.Field.CamY + py + e.AssassinLift * Math.Max(0f, 1f - k / AssassinLiftSpan);
            angle = (float)Math.Atan2(dirY, dirX * e.VertSide);
        }

        private const float AssassinLiftSpan = 0.2f;

        private static int LineOrder(EnemyLineDropType dropType, int column, int lines, bool flip)
        {
            switch (dropType)
            {
                case EnemyLineDropType.ZigZag:
                    var fromRight = lines - 1 - column;
                    return column <= fromRight ? column * 2 : fromRight * 2 + 1;
                case EnemyLineDropType.Stairs:
                    return flip ? lines - 1 - column : column;
                default:
                    return 0;
            }
        }

        private const float GoneRadii = 2f;

        private static float VisibleTop(CombatContext context)
        {
            return context.Field.BossCamY - CombatContext.VisibleHeight * 0.5f;
        }

        public static float HiddenTop(CombatContext context, Enemy e)
        {
            var camY = Math.Min(context.Field.CamY, context.Field.BossCamY);
            return camY - CombatContext.VisibleHeight * 0.5f - EnemyBodies.HalfBox(e);
        }

        private static float HiddenSide(Enemy e)
        {
            return CombatContext.VisibleWidth * 0.5f + EnemyBodies.HalfBox(e);
        }

        public static void SpawnPoint(CombatContext context, out float x, out float y)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            var field = context.Field;
            x = field.CamX + (float)((RandomUtil.Value * 2d - 1d) * CombatContext.ViewW
                * formationConfigData.FormHoldSpawnSpreadFraction);
            y = field.CamY - CombatContext.ViewH * 0.5f
                - (float)RandomUtil.Range(formationConfigData.FormHoldSpawnAboveMin, formationConfigData.FormHoldSpawnAboveMax);
        }

        public static void AssignSolo(CombatContext context, Enemy e)
        {
            e.VertState = StateSolo;
            e.VertFlyS = 0f;
            e.VertSide = RandomUtil.Chance(0.5) ? 1f : -1f;
            e.Angle = (float)(Math.PI * 0.5d);
            e.FormationHold = false;
            ArmGun(e);
        }

        private static void ArmGunnerHold(CombatContext context, Enemy e)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            e.GunnerPass = false;
            e.GunnerHoldFixed = false;
            e.GunnerHoldT = context.Time + (float)RandomUtil.Range(formationConfigData.GunnerHoldSecondsMin, formationConfigData.GunnerHoldSecondsMax);
        }

        private static bool ArmGun(Enemy e)
        {
            var gameRoot = GameRoot.Instance;
            var barrage = gameRoot.EnemyConfigDataContainer.Data;
            var enemyData = gameRoot.EnemyDataContainer.Get(e.Type);
            if (enemyData.AttackId <= 0)
            {
                e.Shoot = false;
                return false;
            }
            e.Shoot = true;
            if (e.Attack == null)
            {
                e.Attack = gameRoot.EnemyAttackDataContainer.Get(enemyData.AttackId);
            }
            e.FireCooldown = (float)RandomUtil.Range(barrage.BarrageFirstShotMin, barrage.BarrageFirstShotMax);
            return true;
        }

        public static void AssignElite(CombatContext context, Enemy e)
        {
            var chart = context.Chart;
            e.VertIndex = chart.VertEliteCount++;
            e.VertState = StateFill;
            e.Angle = (float)(Math.PI * 0.5d);
        }

        public static void Tick(CombatContext context, float dt)
        {
            HomingTick(context, dt);
        }

        public static void MoveOne(CombatContext context, Enemy e, float dt)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            var gameRoot = GameRoot.Instance;
            var config = gameRoot.StageScalingConfigDataContainer.Data;
            var chart = context.Chart;
            var camX = context.Field.CamX;
            var camY = context.Field.BossCamY;
            var previousX = e.X;
            var previousY = e.Y;
            float targetX;
            float targetY;

            if (e.VertState == StateReturn)
            {
                e.VertWait -= dt;
                if (e.VertWait <= 0f)
                {
                    Redescend(context, e);
                }
                return;
            }

            if (e.VertState == StateDrop || e.VertState >= StateLine)
            {
                MoveLine(context, e, dt);
                return;
            }

            if (e.VertState == StateAssassin)
            {
                MoveAssassin(context, e, dt);
                return;
            }

            if (e.VertState == StateSolo)
            {
                MoveSolo(context, e, config, out targetX, out targetY, dt);
            }
            else if (e.LegionBoss != null || e.Elite != null)
            {
                var count = Math.Max(1, chart.VertEliteCount);
                var lane = (e.VertIndex + 0.5d) / count - 0.5d;
                var elite = e.Elite != null ? e.Elite.Row : null;
                var slotX = camX + (float)(elite != null
                    ? lane * CombatContext.ViewW * elite.SpreadFraction
                    : lane * formationConfigData.FormHoldBossGapX * count);
                var slotY = camY - CombatContext.ViewH * 0.5f + (elite != null ? elite.TopOffset : formationConfigData.FormHoldBossTop);
                if (e.VertState == StateHold)
                {
                    BossHover.Tick(context, e, slotX, slotY, dt, out targetX, out targetY);
                }
                else
                {
                    targetX = slotX;
                    targetY = slotY;
                    if (e.VertState == StateFill && Math.Abs(e.Y - targetY) < formationConfigData.FormHoldBossArriveDistance)
                    {
                        e.VertState = StateHold;
                    }
                }
            }
            else
            {
                SlotOf(context, e, config, out var slotX, out var slotY);
                var holdsBand = MobRoster.Gunner(e.Type) && e.DescendSpeed > 0f && e.GunnerPass == false;
                if (e.VertState == StateHold)
                {
                    if (holdsBand)
                    {
                        e.GunnerPass = context.Time >= e.GunnerHoldT;
                    }
                    e.DescendY += e.DescendSpeed * context.Field.EntryBackgroundMultiplier * dt
                        * EnemyColorTraits.Advance(context, e, VisibleTop(context), dt);
                }
                if (holdsBand)
                {
                    var top = VisibleTop(context);
                    e.DescendY = Math.Max(top + CombatContext.VisibleHeight * (float)formationConfigData.GunnerHoldBandTopFraction - slotY,
                        Math.Min(top + CombatContext.VisibleHeight * (float)formationConfigData.GunnerHoldBandBottomFraction - slotY, e.DescendY));
                }
                var sway = 0f;
                if (e.VertState == StateHold && MobRoster.Gunner(e.Type))
                {
                    var enemyConfigData = GameRoot.Instance.EnemyConfigDataContainer.Data;
                    sway = (float)Math.Sin((context.Time + (e.GunnerSlotSet ? 0 : e.Id * 0.37)) * 2d * Math.PI / enemyConfigData.GunnerSwayPeriodSeconds) * enemyConfigData.GunnerSwayDistance;
                }
                targetX = ClampInside(context, slotX + e.TraitOffsetX + sway, EnemyBodies.HalfBox(e));
                targetY = slotY + e.DescendY;
                if (MobRoster.Gunner(e.Type))
                {
                    if (e.GunnerSlotSet)
                    {
                        var half = EnemyBodies.HalfBox(e);
                        var body = half * 2f;
                        if (targetY - VisibleTop(context) >= body * 4f)
                        {
                            var step = (e.GunnerSlotRow + 1) / 2 * body;
                            targetY += e.GunnerSlotRow % 2 == 1 ? -step : step;
                        }
                        else
                        {
                            targetY += e.GunnerSlotRow * body;
                        }
                    }
                    if (e.GunnerSlotSet)
                    {
                        if (e.VertState == StateHold && e.GunnerHoldFixed == false)
                        {
                            e.GunnerHoldDX = ClearOfBodies(context, e, targetX, targetY, true) - targetX;
                            e.GunnerHoldFixed = true;
                        }
                        if (e.GunnerHoldFixed)
                        {
                            targetX = ClampInside(context, targetX + e.GunnerHoldDX, EnemyBodies.HalfBox(e));
                        }
                    }
                    else
                    {
                        targetX = ClearOfBodies(context, e, targetX, targetY);
                        targetY = ClearBelow(context, e, targetX, targetY);
                    }
                }
                if (e.VertState == StateFill
                    && Math.Abs(e.X - targetX) < formationConfigData.FormHoldArriveDistance
                    && Math.Abs(e.Y - targetY) < formationConfigData.FormHoldArriveDistance)
                {
                    e.VertState = StateHold;
                }
            }

            var dx = targetX - e.X;
            var dy = targetY - e.Y;
            var farLimit = CombatContext.ViewH * formationConfigData.FormHoldSnapDistanceFraction;
            if (e.EnterFromSide && dx * dx + dy * dy <= farLimit * farLimit)
            {
                e.EnterFromSide = false;
            }
            if (dx * dx + dy * dy > farLimit * farLimit && e.EnterFromSide == false)
            {
                e.X = targetX;
                e.Y = targetY;
            }
            else
            {
                var k = 1f - (float)Math.Exp(-formationConfigData.FormHoldFollow * dt);
                var stepX = dx * k;
                var stepY = dy * k;
                var cap = (e.LegionBoss != null || e.Elite != null ? formationConfigData.FormHoldMaxSpeed : e.BaseSpeed) * dt;
                var step = (float)Math.Sqrt(stepX * stepX + stepY * stepY);
                if (step > cap && step > 0f)
                {
                    stepX *= cap / step;
                    stepY *= cap / step;
                }
                e.X += stepX;
                e.Y += stepY;
            }
            if (e.VertState == StateHold && MobRoster.Gunner(e.Type) && e.GunnerSlotSet == false)
            {
                e.X = ClearOfBodies(context, e, e.X, e.Y);
            }

            var movedX = e.X - previousX;
            var movedY = e.Y - previousY;
            var speed = (float)Math.Sqrt(movedX * movedX + movedY * movedY) / Math.Max(dt, 0.001f);
            var held = e.VertState == StateHold;
            var want = held == false && speed > formationConfigData.FormHoldFaceMinSpeed
                ? (float)Math.Atan2(movedY, movedX)
                : (float)(Math.PI * 0.5d);
            var da = want - e.Angle;
            while (da > Math.PI)
            {
                da -= (float)(Math.PI * 2d);
            }
            while (da < -Math.PI)
            {
                da += (float)(Math.PI * 2d);
            }
            var turn = formationConfigData.FormHoldTurnRate * dt;
            if (da > turn)
            {
                da = turn;
            }
            else if (da < -turn)
            {
                da = -turn;
            }
            e.Angle += da;

            if (e.VertState == StateSolo)
            {
                Reenter(context, e, config);
            }
            else if (e.VertState == StateHold && e.DescendSpeed > 0f)
            {
                LeaveBottom(context, e);
            }
        }

        private static float DescendSpeedOf(CombatContext context, Enemy e)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            var gameRoot = GameRoot.Instance;
            if (gameRoot.EnemyStatDataContainer.Get(gameRoot.EnemyDataContainer.Get(e.Type).StatEnemyType).DescendEnabled == 0)
            {
                return 0f;
            }
            return (float)(FieldWorld.FloorScrollSpeed(context) * formationConfigData.DescendFloorScrollMultiplier);
        }

        private static float HiddenBottom(CombatContext context, Enemy e)
        {
            var camY = Math.Max(context.Field.CamY, context.Field.BossCamY);
            return camY + CombatContext.VisibleHeight * 0.5f + EnemyBodies.HalfBox(e);
        }

        private static void LeaveBottom(CombatContext context, Enemy e)
        {
            if (e.Y <= HiddenBottom(context, e))
            {
                return;
            }
            e.VertState = StateReturn;
            e.VertWait = GameRoot.Instance.WaveConfigDataContainer.Data.RedescendDelaySeconds;
            if (StagePurify.Active(context) && e.MissCounted == false)
            {
                e.MissCounted = true;
                context.Run.MissedEnemies++;
            }
        }

        private static void Redescend(CombatContext context, Enemy e)
        {
            var lift = HiddenTop(context, e) - e.Y;
            e.Y += lift;
            e.DescendY += lift;
            e.VertState = e.MoveType == EnemyMoveType.Formation ? StateHold : StateDrop;
            e.VertCycle++;
            SkillTriggers.ClearStacks(context, e);
            ArmGunnerHold(context, e);
            var mean = GroupSpan(context, e, out var half);
            e.GatherX = GroupLane(context, e, mean, half) - mean;
            e.X = LaneX(context, e) + e.GatherX;
        }

        private static float GroupSpan(CombatContext context, Enemy e, out float half)
        {
            var sum = 0f;
            var count = 0;
            var min = float.MaxValue;
            var max = float.MinValue;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var other = context.EnemyList[i];
                if (other.Dead || other.WaveMob == false || other.DescendSpeed <= 0f || other.VertGroup != e.VertGroup)
                {
                    continue;
                }
                var lane = LaneX(context, other);
                sum += lane;
                count++;
                min = Math.Min(min, lane);
                max = Math.Max(max, lane);
            }
            half = (count > 0 ? (max - min) * 0.5f : 0f) + EnemyBodies.HalfBox(e);
            return count > 0 ? sum / count : LaneX(context, e);
        }

        private static float GroupLane(CombatContext context, Enemy e, float mean, float half)
        {
            var chart = context.Chart;
            if (chart.IdVertGroupCycleDict.TryGetValue(e.VertGroup, out var cycle) && cycle >= e.VertCycle)
            {
                return chart.IdVertGroupLaneDict[e.VertGroup];
            }
            var camX = context.Field.CamX;
            var room = Math.Max(0f, CombatContext.VisibleWidth * 0.5f - half);
            var remaining = ChartNodeRunner.IsWaveKind(chart.NodeKind) ? ChartNodeRunner.WaveRemaining(context) : -1;
            float x;
            if (remaining >= 0 && remaining <= GameRoot.Instance.StageConfigDataContainer.Data.RemainingEnemyShowCount)
            {
                x = Math.Max(-room, Math.Min(room, context.PlayerState.X - camX));
            }
            else
            {
                var previous = mean + e.GatherX - camX;
                x = (float)(RandomUtil.Value * 2d - 1d) * room;
                if (Math.Abs(x - previous) < Math.Max(half * 2f, room * 0.5f))
                {
                    x = Math.Max(-room, Math.Min(room, previous > 0f ? previous - Math.Max(half * 2f, room) : previous + Math.Max(half * 2f, room)));
                }
            }
            chart.IdVertGroupCycleDict[e.VertGroup] = e.VertCycle;
            chart.IdVertGroupLaneDict[e.VertGroup] = camX + x;
            return camX + x;
        }

        private static float LaneX(CombatContext context, Enemy e)
        {
            if (e.MoveType != EnemyMoveType.Formation)
            {
                return e.VertViaX;
            }
            SlotOf(context, e, GameRoot.Instance.StageScalingConfigDataContainer.Data, out var slotX, out _);
            return slotX - e.GatherX;
        }

        private static void MoveLine(CombatContext context, Enemy e, float dt)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            var slotX = e.VertViaX + e.GatherX;
            var slotY = SlotTop(context) + e.VertViaY;
            switch (e.VertState)
            {
                case StateDrop:
                    if (e.DropCleared == false && e.DescendSpeed <= 0f && e.Y + EnemyBodies.HalfBox(e) >= VisibleTop(context))
                    {
                        var x = e.VertViaX;
                        var free = FreeDropX(context, e.R, 0f, ref x);
                        if (free == false && e.DropWaitT < GameRoot.Instance.EnemyConfigDataContainer.Data.DropDelayMaxSeconds)
                        {
                            e.DropWaitT += dt;
                            return;
                        }
                        e.VertViaX = x;
                        e.X = x + e.GatherX;
                        e.DropCleared = true;
                        slotX = e.X;
                    }
                    e.VertFlyS += dt;
                    var traitPace = e.DescendSpeed > 0f ? EnemyColorTraits.Advance(context, e, VisibleTop(context), dt) : 1f;
                    e.Y += (e.DescendSpeed > 0f ? e.DescendSpeed * context.Field.EntryBackgroundMultiplier : e.BaseSpeed) * dt * traitPace + e.TraitDeltaY;
                    e.TraitDeltaY = 0f;
                    e.X += (ClampInside(context, slotX + e.TraitOffsetX, EnemyBodies.HalfBox(e)) - e.X) * (1f - (float)Math.Exp(-formationConfigData.FormHoldFollow * dt));
                    e.Angle = (float)(Math.PI * 0.5d);
                    if (e.DescendSpeed > 0f)
                    {
                        LeaveBottom(context, e);
                    }
                    else if (e.Y >= slotY)
                    {
                        e.VertState = StateLine;
                    }
                    return;
            }
            var k = 1f - (float)Math.Exp(-formationConfigData.FormHoldFollow * dt);
            e.X += (slotX - e.X) * k;
            e.Y += (slotY - e.Y) * k;
            e.Angle = (float)(Math.PI * 0.5d);
        }

        private static void MoveSolo(CombatContext context, Enemy e,
            DataLoader.StageScalingConfigData config, out float targetX, out float targetY, float dt)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            var id = MovePathTable.IdOf(MovePathType.Solo);
            var path = MovePathTable.Get(id);
            e.VertFlyS += formationConfigData.FormHoldSoloSpeed * dt;
            if (path == null || e.VertFlyS > path.Length)
            {
                e.VertFlyS = 0f;
            }
            SoloPoint(context, e, id, e.VertFlyS, out targetX, out targetY);
        }

        private static void Reenter(CombatContext context, Enemy e,
            DataLoader.StageScalingConfigData config)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            if (e.Y <= context.Field.CamY + CombatContext.ViewH * 0.5f + formationConfigData.FormHoldReenterMargin)
            {
                return;
            }
            e.VertFlyS = 0f;
            SoloPoint(context, e, MovePathTable.IdOf(MovePathType.Solo), 0f, out var x, out var y);
            e.X = x;
            e.Y = y;
            e.Angle = (float)(Math.PI * 0.5d);
        }

        private static void SoloPoint(CombatContext context, Enemy e, int pathId, float distance,
            out float x, out float y)
        {
            MovePathTable.Sample(pathId, distance, out var px, out var py, out _, out _);
            x = context.Field.CamX + px * e.VertSide;
            y = context.Field.CamY + py;
        }

        private static void HomingTick(CombatContext context, float dt)
        {
            var enemyHomingMissileConfigData = GameRoot.Instance.EnemyHomingMissileConfigDataContainer.Data;
            var gameRoot = GameRoot.Instance;
            if (enemyHomingMissileConfigData.Enabled == 0)
            {
                return;
            }
            var chart = context.Chart;
            if (chart.VertWaveN < enemyHomingMissileConfigData.FromWave)
            {
                return;
            }
            if (chart.VertHomingT < 0f)
            {
                chart.VertHomingT = (float)RandomUtil.Range(enemyHomingMissileConfigData.SpawnGapMin, enemyHomingMissileConfigData.SpawnGapMax);
            }
            chart.VertHomingT -= dt;
            if (chart.VertHomingT > 0f)
            {
                return;
            }
            chart.VertHomingT = (float)RandomUtil.Range(enemyHomingMissileConfigData.SpawnGapMin, enemyHomingMissileConfigData.SpawnGapMax);

            var live = 0;
            for(int i = 0; i < context.EnemyShotList.Count; ++i)
            {
                var shot = context.EnemyShotList[i];
                if (shot.Homing && shot.Removed == false)
                {
                    live++;
                }
            }
            if (live >= enemyHomingMissileConfigData.MaxConcurrent)
            {
                return;
            }

            var camY = context.Field.BossCamY;
            var top = camY - CombatContext.ViewH * 0.5f;
            var pool = 0;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                if (HomingSource(context.EnemyList[i], top, camY))
                {
                    pool++;
                }
            }
            if (pool == 0 || context.EnemyShotList.Count > CombatContext.EnemyShotCap)
            {
                return;
            }
            var pick = RandomUtil.Index(pool);
            Enemy source = null;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (HomingSource(e, top, camY) && pick-- == 0)
                {
                    source = e;
                    break;
                }
            }
            if (source == null)
            {
                return;
            }

            var player = context.PlayerState;
            var aim = (float)(Math.Atan2(player.Y - source.Y, player.X - source.X)
                + (RandomUtil.Value - 0.5d) * enemyHomingMissileConfigData.AimScatter);
            var missile = context.Pools.EnemyShots.Get();
            missile.DamageScale = SkillStatus.AttackScale(source);
            missile.X = source.X;
            missile.Y = source.Y;
            missile.Vx = (float)Math.Cos(aim) * enemyHomingMissileConfigData.Speed;
            missile.Vy = (float)Math.Sin(aim) * enemyHomingMissileConfigData.Speed;
            missile.Life = enemyHomingMissileConfigData.LifeSeconds;
            missile.R = enemyHomingMissileConfigData.Radius;
            missile.Homing = true;
            missile.FromBoss = source.Rank != EnemyRankType.Normal;
            missile.Turn = enemyHomingMissileConfigData.TurnRate;
            missile.HomeT = enemyHomingMissileConfigData.HomeSeconds;
            EnemyShotSprites.Apply(missile, EnemyShotSpriteType.CommonMissile);
            context.AddEnemyShot(missile);
        }

        private static bool HomingSource(Enemy e, float top, float camY)
        {
            if (e.Dead || e.Charger)
            {
                return false;
            }
            return e.Y >= top + 40f && e.Y <= camY + CombatContext.ViewH * 0.25f;
        }

        private static float ClearBelow(CombatContext context, Enemy e, float x, float y)
        {
            var half = EnemyBodies.HalfBox(e);
            var list = context.EnemyList;
            for(int pass = 0; pass < 4; ++pass)
            {
                var moved = false;
                for(int i = 0; i < list.Count; ++i)
                {
                    var other = list[i];
                    if (other == e || other.Dead || other.WaveMob == false || MobRoster.Gunner(other.Type) == false || other.Id > e.Id)
                    {
                        continue;
                    }
                    var reach = half + EnemyBodies.HalfBox(other);
                    if (Math.Abs(other.X - x) < reach && Math.Abs(other.Y - y) < reach)
                    {
                        y = other.Y + reach;
                        moved = true;
                    }
                }
                if (moved == false)
                {
                    break;
                }
            }
            return y;
        }

        private static float ClearOfBodies(CombatContext context, Enemy e, float x, float y, bool skipGunners = false)
        {
            var half = EnemyBodies.HalfBox(e);
            var list = context.EnemyList;
            for(int pass = 0; pass < 6; ++pass)
            {
                var moved = false;
                for(int i = 0; i < list.Count; ++i)
                {
                    var other = list[i];
                    if (other == e || other.Dead || other.WaveMob == false || (MobRoster.Gunner(other.Type) && (skipGunners ? other.GunnerHoldFixed == false : other.Id > e.Id)))
                    {
                        continue;
                    }
                    var reach = half + EnemyBodies.HalfBox(other);
                    if (Math.Abs(other.Y - y) >= reach || Math.Abs(other.X - x) >= reach)
                    {
                        continue;
                    }
                    var right = other.X + reach;
                    var left = other.X - reach;
                    var rightOk = right <= context.Field.CamX + CombatContext.VisibleWidth * 0.5f - half;
                    x = rightOk && (x >= other.X || left < context.Field.CamX - CombatContext.VisibleWidth * 0.5f + half) ? right : left;
                    moved = true;
                }
                if (moved == false)
                {
                    break;
                }
            }
            return ClampInside(context, x, half);
        }

        private static void SlotOf(CombatContext context, Enemy e, DataLoader.StageScalingConfigData config,
            out float slotX, out float slotY)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            var stage = GameRoot.Instance.StageDataContainer.Get(GameManager.Instance.ChartMgr.StageId);
            ShapeOffset(context.Chart, stage, config, e.VertIndex, out var offsetX, out var offsetY);
            var room = Math.Max(0f, CombatContext.VisibleWidth * 0.5f - EnemyBodies.HalfBox(e));
            slotX = context.Field.BossCamX + Math.Max(-room, Math.Min(room, e.GunnerSlotSet ? e.GunnerSlotX : offsetX + e.GatherX));
            slotY = context.Field.BossCamY - CombatContext.ViewH * 0.5f + formationConfigData.FormHoldFormTop + offsetY
            ;
            if (MobRoster.Gunner(e.Type))
            {
                var top = VisibleTop(context);
                slotY = Math.Max(top + CombatContext.VisibleHeight * (float)formationConfigData.GunnerHoldBandTopFraction,
                    Math.Min(top + CombatContext.VisibleHeight * (float)formationConfigData.GunnerHoldBandBottomFraction, slotY));
            }
        }

        private static void SetSlot(CombatChartState chart, DataLoader.StageScalingConfigData config)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            var gameRoot = GameRoot.Instance;
            var radius = 0f;
            var enemies = gameRoot.EnemyDataContainer.AllValueList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var enemy = enemies[i];
                if (enemy.MoveType != EnemyMoveType.Formation || enemy.RankType != EnemyRankType.Normal)
                {
                    continue;
                }
                radius = Math.Max(radius, gameRoot.EnemyStatDataContainer.Get(enemy.StatEnemyType).Radius);
            }
            chart.VertSlotW = radius * formationConfigData.FormationSlotPerRadius;
            chart.VertSlotH = radius * formationConfigData.FormationSlotHeightPerRadius;

            chart.VertPacked = false;
            var stage = gameRoot.StageDataContainer.Get(GameManager.Instance.ChartMgr.StageId);
            var count = Math.Max(1, chart.VertPlanned);
            var minX = 0f;
            var maxX = 0f;
            var minY = 0f;
            var maxY = 0f;
            for(int i = 0; i < count; ++i)
            {
                ShapeOffset(chart, stage, config, i, out var x, out var y);
                minX = Math.Min(minX, x);
                maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y);
                maxY = Math.Max(maxY, y);
            }
            chart.VertPacked = maxX - minX > formationConfigData.FormationMaxWidth || maxY - minY > formationConfigData.FormationMaxHeight;

            chart.VertCapacity = count;
            if (chart.FinalNode)
            {
                return;
            }
            minY = 0f;
            maxY = 0f;
            for(int i = 0; i < count; ++i)
            {
                ShapeOffset(chart, stage, config, i, out _, out var y);
                minY = Math.Min(minY, y);
                maxY = Math.Max(maxY, y);
                if (i > 0 && maxY - minY > formationConfigData.FormationMaxHeight)
                {
                    chart.VertCapacity = i;
                    break;
                }
            }
        }

        private static void ShapeOffset(CombatChartState chart, DataLoader.StageData stage,
            DataLoader.StageScalingConfigData config, int index, out float offsetX, out float offsetY)
        {
            var formationConfigData = GameRoot.Instance.FormationConfigDataContainer.Data;
            var count = Math.Max(1, chart.VertPlanned);
            var maxWidth = formationConfigData.FormationMaxWidth;
            var slotW = chart.VertSlotW;
            var slotH = chart.VertSlotH;
            var gapX = Math.Max(stage.FormationGapX, slotW);
            var gapY = Math.Max(stage.FormationGapY, slotH);
            var perRow = Math.Min(slotW > 0f ? (int)(maxWidth / slotW) + 1 : count, Math.Max(1, chart.VertCols));
            if (chart.VertPacked)
            {
                Packed(index, count, perRow, count, gapX, gapY, maxWidth, out offsetX, out offsetY);
                return;
            }
            switch (chart.VertShape)
            {
                case EnemyFormationType.Row:
                    Packed(index, count, perRow, count, gapX, gapY, maxWidth, out offsetX, out offsetY);
                    return;
                case EnemyFormationType.Column:
                {
                    var cols = count >= GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Column).TripleFrom ? 3 : 2;
                    var stepX = Math.Max(slotW, Math.Min(stage.FormationGapX * GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Column).Spread, maxWidth / (cols - 1)));
                    Lattice(index, count, cols, stepX,
                        Math.Max(stage.FormationGapY * GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Column).StepY, slotH), out offsetX, out offsetY);
                    return;
                }
                case EnemyFormationType.Wedge:
                {
                    var stepX = Math.Max(stage.FormationGapX * GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Wedge).StepX, slotW);
                    var stepY = Math.Max(stage.FormationGapY * GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Wedge).StepY, slotH);
                    var sideMax = Math.Max(1, (int)(maxWidth * 0.5f / stepX));
                    var per = Math.Min(GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Wedge).PerLayer, sideMax * 2 + 1);
                    var layer = index / per;
                    var slot = index % per;
                    var depth = per / 2;
                    var step = (slot + 1) / 2;
                    var side = slot == 0 ? 0 : slot % 2 == 1 ? -1 : 1;
                    offsetX = side * step * stepX;
                    offsetY = (depth - step) * stepY + layer * stepY;
                    return;
                }
                case EnemyFormationType.Arc:
                {
                    var span = GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Arc).ArcSpanDegrees * Math.PI / 180d;
                    var halfSin = Math.Sin(span * 0.5d);
                    var arcStep = Math.Max(stage.FormationGapX, Math.Sqrt(slotW * slotW + slotH * slotH));
                    var widthLimit = halfSin > 0d ? (int)(maxWidth * span / (2d * arcStep * halfSin)) + 1 : count;
                    var per = Math.Max(1, Math.Min(GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Arc).PerLayer, widthLimit));
                    var layer = index / per;
                    var slot = index % per;
                    var layerCount = Math.Min(per, count - layer * per);
                    var inner = per > 1 ? arcStep * (per - 1) / span : 0d;
                    var radius = inner + layer * Math.Max(gapY, halfSin > 0d ? slotW / halfSin : slotW);
                    var first = (per - layerCount) / 2;
                    var angle = per > 1 ? ((first + slot) / (double)(per - 1) - 0.5d) * span : 0d;
                    offsetX = (float)(radius * Math.Sin(angle));
                    offsetY = (float)(radius * Math.Cos(angle) - inner * Math.Cos(span * 0.5d));
                    return;
                }
                case EnemyFormationType.Ring:
                {
                    RingSlot(config, index, slotW, Math.Max(GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Ring).RadiusStep, slotW), out offsetX, out offsetY);
                    return;
                }
                case EnemyFormationType.Diamond:
                {
                    var side = (int)Math.Ceiling(Math.Sqrt(count));
                    var remaining = index;
                    var row = 0;
                    var width = 1;
                    while (row < side * 2 - 1)
                    {
                        width = row < side ? row + 1 : side * 2 - 1 - row;
                        if (remaining < width)
                        {
                            break;
                        }
                        remaining -= width;
                        row++;
                    }
                    var stepX = Math.Max(stage.FormationGapX * GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Diamond).StepX, slotW);
                    var stepY = Math.Max(stage.FormationGapY * GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Diamond).StepY, slotH);
                    offsetX = (remaining - (width - 1) * 0.5f) * stepX;
                    offsetY = row * stepY;
                    return;
                }
                default:
                    Packed(index, count, Math.Min(perRow, Math.Max(1, chart.VertCols)), count, gapX, gapY, maxWidth,
                        out offsetX, out offsetY);
                    return;
            }
        }

        private static void Packed(int index, int count, int perRow, int total, float stepX, float stepY, float maxWidth,
            out float offsetX, out float offsetY)
        {
            var rows = (total + perRow - 1) / perRow;
            var cols = (total + rows - 1) / rows;
            var spacing = cols > 1 ? Math.Min(stepX, maxWidth / (cols - 1)) : stepX;
            Lattice(index, count, cols, spacing, stepY, out offsetX, out offsetY);
        }

        private static void RingSlot(DataLoader.StageScalingConfigData config, int index, float slotW, float step,
            out float offsetX, out float offsetY)
        {
            var outer = GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Ring).Radius;
            var radius = (double)outer;
            var remaining = index;
            var inward = true;
            while (true)
            {
                var capacity = radius < slotW * 0.5d ? 1 : Math.Max(1, Math.Min(GameRoot.Instance.FormationDataContainer.Get(EnemyFormationType.Ring).PerLayer,
                    (int)(Math.PI * 2d * radius / Math.Max(1d, slotW))));
                if (remaining < capacity)
                {
                    var angle = capacity > 1 ? remaining * Math.PI * 2d / capacity : 0d;
                    var r = capacity > 1 ? radius : 0d;
                    offsetX = (float)(r * Math.Sin(angle));
                    offsetY = (float)(outer - r * Math.Cos(angle));
                    return;
                }
                remaining -= capacity;
                if (inward && capacity > 1)
                {
                    radius -= step;
                    if (radius < slotW)
                    {
                        radius = 0d;
                    }
                    continue;
                }
                if (inward)
                {
                    inward = false;
                    radius = outer;
                }
                radius += step;
            }
        }

        private static void Lattice(int index, int count, int cols, float stepX, float stepY,
            out float offsetX, out float offsetY)
        {
            var col = index % cols;
            var row = index / cols;
            var rowCount = Math.Min(cols, count - row * cols);
            offsetX = (col - (rowCount - 1) * 0.5f) * stepX;
            offsetY = row * stepY;
        }
    }
}
