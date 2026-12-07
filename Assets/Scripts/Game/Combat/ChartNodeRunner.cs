using System;
using Game.Core;
using Game.System;
using Game.Utility;
using Game.DataLoader;

namespace Game.Combat
{
    public static class ChartNodeRunner
    {
        public const int EndlessDuration = 1000000000;

        private const float GuideHoldLimitSeconds = 10f;

        public static void Begin(CombatContext context)
        {
            var chart = context.Chart;
            chart.On = true;
            chart.NodeId = -1;
            chart.NodeDone = true;
            chart.WaveActive = false;

            var field = context.Field;
            context.Run.Duration = EndlessDuration;
            chart.StageStartT = 0f;
            chart.GuideHoldT = 0f;
            chart.FeatureShown = false;
            chart.AdvanceWave = -1;
            chart.BattleClock = -1f;
            chart.SupplyLeadWave = 0;
            chart.StageCleared = false;
            chart.Keypoint.Clear();
            chart.WaveNumber = 0;
            chart.GuideSweepT = 0f;
            chart.FinalOut = false;
            chart.FinalRest = false;
            chart.FinalNode = false;
            chart.SenderList.Clear();
            StagePurify.Begin(context);
            CorruptedCore.Begin(context);
            var stage = GameRoot.Instance.StageDataContainer.GetByNumber(context.Field.Stage);
            PickBackDivision(context, stage);
            chart.SupplySlimeWave = stage != null ? stage.FirstSupplyPhaseNumber : 0;
            context.Run.ScoreTargets = stage != null ? stage.PurifyTargetKills : 0;
            chart.SupplySlimeSecondWave = stage != null ? stage.SecondSupplyPhaseNumber : 0;
            chart.SupplySlimeExtraWave = SupplySlimes.PickExtraWave(context);

            FreezeCamera(context);

            chart.StageCamX = field.BossCamX;
            chart.StageCamY = field.BossCamY;

            chart.StageStartT = GameRoot.Instance.StageConfigDataContainer.Data.StageStartSeconds;
        }

        public static void StageAdvance(CombatContext context)
        {
            var waveConfigData = GameRoot.Instance.WaveConfigDataContainer.Data;
            var chart = context.Chart;
            if (chart.On == false || context.Over)
            {
                return;
            }

            context.Run.ClearedWaves = global::System.Math.Max(context.Run.ClearedWaves, chart.WaveNumber);
            CombatAugments.EndWave(context, chart.WaveNumber);
            var next = chart.WaveNumber + 1;
            if (StagePurify.Active(context))
            {
                if (chart.FinalOut)
                {
                    if (FinalResolved(context) && CorruptedCore.Blocks(context) == false)
                    {
                        chart.AdvanceWave = -1;
                        chart.StageCleared = true;
                    }
                    return;
                }
                if (TimedStart(context, next) >= 0f)
                {
                    chart.AdvanceWave = -1;
                    return;
                }
                var stageConfigData = GameRoot.Instance.StageConfigDataContainer.Data;
                var pace = stageConfigData.WaveRestTargetSeconds > 0f ? global::UnityEngine.Mathf.Clamp01(chart.WaveElapsed / stageConfigData.WaveRestTargetSeconds) : 1f;
                chart.AdvanceWave = next;
                chart.AdvanceEnterT = global::UnityEngine.Mathf.Lerp(stageConfigData.WaveRestMinSeconds, stageConfigData.WaveRestMaxSeconds, pace);
                if (next > GameManager.Instance.ChartMgr.NodeList.Count)
                {
                    chart.FinalRest = true;
                    chart.RestSeconds = chart.AdvanceEnterT;
                    chart.RestWarn = stageConfigData.WaveWarnOnFinalPhase;
                    return;
                }
                var endedPhase = chart.WaveNumber >= 1
                    ? GameRoot.Instance.StagePhaseDataContainer.Get(GameManager.Instance.ChartMgr.StageId, chart.WaveNumber)
                    : null;
                if (endedPhase != null && endedPhase.WaveRestSeconds > 0f)
                {
                    chart.AdvanceEnterT = endedPhase.WaveRestSeconds;
                }
                chart.RestSeconds = chart.AdvanceEnterT;
                chart.RestWarn = WarnsRest(endedPhase, next);
                chart.NextEntrySide = PickEntrySide(chart.NextEntrySide);
                chart.NextEntryWide = IsWideEntry(next);
                chart.NextEntryPending = true;
                return;
            }
            if (next > GameManager.Instance.ChartMgr.NodeList.Count)
            {
                chart.AdvanceWave = -1;
                chart.StageCleared = true;
                return;
            }

            chart.AdvanceWave = next;
            chart.AdvanceEnterT = waveConfigData.WaveIntervalSeconds;
        }

        private static bool WarnsRest(StagePhaseData ended, int next)
        {
            var stageId = GameManager.Instance.ChartMgr.StageId;
            var config = GameRoot.Instance.StageConfigDataContainer.Data;
            var coming = GameRoot.Instance.StagePhaseDataContainer.Get(stageId, next);
            if (coming == null)
            {
                return false;
            }
            if (config.WaveWarnOnFinalPhase && next == GameRoot.Instance.StageDataContainer.Get(stageId).FinalPhaseNumber)
            {
                return true;
            }
            if (config.WaveWarnOnChargePhase && coming.PhaseType == ChartNodeType.Charge)
            {
                return true;
            }
            return ended != null && ended.Size > 0 && coming.Size >= ended.Size * config.WaveWarnBigSizeRatio;
        }

        private static bool IsWideEntry(int phaseNumber)
        {
            var stage = StagePurify.StageOf();
            var phase = GameRoot.Instance.StagePhaseDataContainer.Get(stage.Id, phaseNumber);
            return phase != null && (phase.PhaseType != ChartNodeType.Battle || phase.FormationType == EnemyFormationType.Row);
        }

        private static float PickEntrySide(float previous)
        {
            var side = (float)RandomUtil.Range(-1, 2);
            return side == previous ? (side == 0f ? (RandomUtil.Chance(0.5) ? -1f : 1f) : 0f) : side;
        }

        public static void TickStage(CombatContext context, float dt)
        {
            var chart = context.Chart;
            if (chart.On == false || context.Over)
            {
                return;
            }

            if (chart.StageStartT > 0f)
            {
                if (chart.FeatureShown == false && context.Field.IntroT <= 0f)
                {
                    chart.FeatureShown = true;
                    ShowFeature(context, chart.StageStartT);
                }
                if (context.Field.MoveGuideHold)
                {
                    chart.GuideHoldT += global::UnityEngine.Time.unscaledDeltaTime;
                    if (chart.GuideHoldT < GuideHoldLimitSeconds)
                    {
                        return;
                    }
                    context.Field.MoveGuideHold = false;
                }
                chart.StageStartT -= dt;
                if (chart.StageStartT <= 0f)
                {
                    chart.StageStartT = 0f;
                    StageAdvance(context);
                }
                return;
            }

            if (chart.AdvanceWave < 0)
            {
                chart.WaveElapsed += dt;
                return;
            }

            chart.AdvanceEnterT -= dt;
            if (chart.AdvanceEnterT > 0f)
            {
                return;
            }

            var wave = chart.AdvanceWave;
            chart.AdvanceWave = -1;
            if (chart.WaveNumber >= wave)
            {
                return;
            }
            if (chart.FinalRest)
            {
                chart.FinalRest = false;
                chart.RestSeconds = 0f;
                chart.RestWarn = false;
                StagePurify.Clear(context);
                StartFinal(context, StagePurify.StageOf());
                return;
            }
            chart.WaveNumber = wave;
            chart.WaveElapsed = 0f;
            chart.WaveRushed = false;
            chart.RestSeconds = 0f;
            var node = GameManager.Instance.ChartMgr.EnterNode(wave - 1);
            if (node != null)
            {
                SetupEncounter(context, node);
            }
        }

        public static void SetupEncounter(CombatContext context, ChartNode node, bool sweep = true)
        {
            var waveConfigData = GameRoot.Instance.WaveConfigDataContainer.Data;
            var gameRoot = GameRoot.Instance;
            var nodeTypeContainer = gameRoot.StagePhaseTypeDataContainer;
            var chartMgr = GameManager.Instance.ChartMgr;
            var kind = node.Type;

            var chart = context.Chart;
            var field = context.Field;

            chart.NodeKind = kind;
            chart.NodeId = node.Id;
            chart.NodeDone = false;
            chart.VertWaveN = node.Floor + 1;
            SupplySlimes.Enter(context, kind);
            if (StagePurify.Active(context) == false)
            {
                CombatBanners.Push(context, Localization.GetString(LocalKey.CombatUi_WaveBanner, chart.WaveNumber),
                    ColorType.White, GameRoot.Instance.StageConfigDataContainer.Data.BannerSeconds);
            }

            var clock = (float)JsMath.Round(node.Floor / (double)(GameRoot.Instance.StageScalingConfigDataContainer.Data.Floors - 1) * GameRoot.Instance.StageScalingConfigDataContainer.Data.ThreatClockMax);
            chart.NodeStartTime = clock;

            context.Run.Duration = EndlessDuration;

            if (sweep)
            {
                Sweep(context);
            }

            chart.WaveActive = false;

            field.BossCamActive = true;
            field.BossCamX = chart.StageCamX;
            field.BossCamY = chart.StageCamY;

            VerticalMeteor.Enter(context);

            if (kind == ChartNodeType.Meteor)
            {
                VerticalMeteor.ZoneStart(context,
                    gameRoot.StageMeteorWaveDataContainer.GetByStage(chartMgr.StageId));
            }

            if (kind == ChartNodeType.Charge)
            {
                VerticalCharge.ZoneStart(context,
                    gameRoot.StageChargeWaveDataContainer.GetByStage(chartMgr.StageId));
            }

            if (IsBossKind(kind))
            {
                VerticalBossFinal.ZoneStart(context, kind);
            }

            if (IsWaveKind(kind))
            {
                var nodeTypeData = nodeTypeContainer.Get(kind);
                var phaseData = gameRoot.StagePhaseDataContainer.Get(chartMgr.StageId, node.Floor + 1);
                var planned = phaseData != null ? phaseData.Size : 0;
                var size = planned > 0
                    ? planned
                    : (int)JsMath.Round(waveConfigData.WaveSizeBase + waveConfigData.WaveSizePerFloor * node.Floor);
                chart.WaveActive = true;
                chart.WaveIndex = 0;
                chart.WaveSize = size;
                chart.WaveCooldown = chart.WaveNumber == 1 ? waveConfigData.WaveFirstCooldownSeconds : 0f;
                chart.WaveBackDivision = false;
                chart.WaveEliteCount = nodeTypeData.EliteCount + (phaseData != null ? phaseData.DivisionBossCount : 0)
                    + BackDivisionCount(context, phaseData);
                chart.GunnerList.Clear();
                chart.WaveMixList = null;
                chart.AmbushCount = phaseData != null ? phaseData.AmbushEnemyCount : 0;
                chart.AttackMultiplier = phaseData != null && phaseData.EnemyAttackMultiplier > 0f ? phaseData.EnemyAttackMultiplier : 1f;
                chart.AmbushDone = false;
                chart.WaveStartTime = context.Time;
            }
        }

        public static void Sweep(CombatContext context)
        {
            for(int i = context.EnemyList.Count - 1; i >= 0; --i)
            {
                if (SupplySlimes.Is(context.EnemyList[i]))
                {
                    continue;
                }
                context.DespawnEnemyAt(i);
            }
            DivisionBossBeams.Clear(context);
            DivisionBossTelegraphs.Clear(context);
            DamageTexts.Clear(context);

            context.Field.BossFinal.Clear();
        }

        public static void Tick(CombatContext context, EnemySpawner spawner, DamageSystem damage,
            float dt)
        {
            var chart = context.Chart;
            if (chart.On == false)
            {
                return;
            }
            chart.WarnFlashT = global::System.Math.Max(0f, chart.WarnFlashT - dt);
            TickTimetable(context, spawner, dt);
            CorruptedCore.Tick(context, dt);
            TickGuideSweep(context, damage, dt);
            TickSenders(context, spawner, dt);
            TickBombers(context, spawner, dt);
            if (chart.NodeDone)
            {
                if (chart.FinalOut && chart.StageCleared == false)
                {
                    StageAdvance(context);
                }
                return;
            }

            if (chart.WaveActive)
            {
                WaveTick(context, spawner, dt);
            }

            if (chart.NodeKind == ChartNodeType.Meteor && chart.NodeDone == false)
            {
                MeteorZoneTick(context);
                return;
            }

            if (IsBossKind(chart.NodeKind) && chart.NodeDone == false)
            {
                VerticalBossFinal.Tick(context, spawner, damage, dt);
                if (context.Field.BossFinal.Done)
                {
                    context.Field.BossFinal.Clear();
                    NodeClear(context);
                }
                return;
            }

            if (chart.NodeKind == ChartNodeType.Charge && chart.NodeDone == false)
            {
                VerticalCharge.Tick(context, spawner, dt);
                if (context.Field.Charge.Done)
                {
                    context.Field.Charge.Clear();
                    NodeClear(context);
                }
            }
        }

        private static float TimedStart(CombatContext context, int wave)
        {
            var chart = context.Chart;
            if (chart.BattleClock < 0f || chart.FinalOut || wave < 1)
            {
                return -1f;
            }
            var chartMgr = GameManager.Instance.ChartMgr;
            var nodes = chartMgr.NodeList;
            var number = wave <= nodes.Count ? nodes[wave - 1].Floor + 1
                : wave == nodes.Count + 1 ? StagePurify.StageOf().FinalPhaseNumber : 0;
            var phase = number > 0 ? GameRoot.Instance.StagePhaseDataContainer.Get(chartMgr.StageId, number) : null;
            return phase != null ? phase.StartSeconds : -1f;
        }

        private static void TickTimetable(CombatContext context, EnemySpawner spawner, float dt)
        {
            var chart = context.Chart;
            if (chart.BattleClock < 0f || context.Over)
            {
                return;
            }
            chart.BattleClock += dt;
            var next = chart.WaveNumber + 1;
            var start = TimedStart(context, next);
            if (start < 0f || chart.FinalRest)
            {
                return;
            }
            var waveConfigData = GameRoot.Instance.WaveConfigDataContainer.Data;
            if (chart.BattleClock < start - waveConfigData.NextWaveAfterClearSeconds && WaveEmptied(context))
            {
                chart.BattleClock = start - waveConfigData.NextWaveAfterClearSeconds;
            }
            if (next > chart.SupplyLeadWave && SupplySlimes.IsWave(chart, next)
                && chart.BattleClock >= start - waveConfigData.SupplyLeadSeconds)
            {
                chart.SupplyLeadWave = next;
                SupplySlimes.SpawnLead(context, spawner);
            }
            if (chart.BattleClock < start)
            {
                return;
            }
            if (chart.NodeDone == false)
            {
                CombatAugments.EndWave(context, chart.WaveNumber);
            }
            chart.AdvanceWave = -1;
            chart.WaveElapsed = 0f;
            chart.WaveRushed = false;
            chart.RestSeconds = 0f;
            var chartMgr = GameManager.Instance.ChartMgr;
            if (next > chartMgr.NodeList.Count)
            {
                StagePurify.Clear(context);
                StartFinal(context, StagePurify.StageOf());
                return;
            }
            chart.WaveNumber = next;
            SetupEncounter(context, chartMgr.EnterNode(next - 1), false);
        }

        private static bool WaveEmptied(CombatContext context)
        {
            var chart = context.Chart;
            if (chart.NodeDone == false || chart.SenderList.Count > 0 || chart.GunnerList.Count > 0)
            {
                return false;
            }
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.Dead == false && (e.WaveMob || e.HoldsWave) && SupplySlimes.Is(e) == false)
                {
                    return false;
                }
            }
            return true;
        }

        public static float KillReward(CombatContext context, Enemy enemy)
        {
            if (context.Chart.On == false || enemy.WaveMob == false || enemy.Wave <= 0)
            {
                return 1f;
            }
            var phase = GameRoot.Instance.StagePhaseDataContainer.Get(GameManager.Instance.ChartMgr.StageId, enemy.Wave);
            return phase != null && phase.KillRewardMultiplier > 0f ? phase.KillRewardMultiplier : 1f;
        }

        private static void MeteorZoneTick(CombatContext context)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            var state = context.Field.Meteor;
            if (state.ZoneOn && state.ZoneDone == false)
            {
                return;
            }
            if (state.ZoneEarly)
            {
                var data = state.ZoneData;
                var goldGain = context.Stats != null ? context.Stats.GoldGain : 1d;
                var bonus = JsMath.Round((stageRewardConfigData.MeteorBonusGoldBase
                    + stageRewardConfigData.MeteorBonusGoldPerStage * context.Field.Stage) * goldGain
                    * DifficultyManager.EasyGold(GameManager.Instance.DifficultyMgr.CurDifficulty, context.Field.Stage));
                context.Run.Gold += bonus;
            }
            state.ClearZone();
            NodeClear(context);
        }

        public static void NodeClear(CombatContext context)
        {
            var chart = context.Chart;
            if (chart.NodeDone)
            {
                return;
            }
            chart.NodeDone = true;

            var chartMgr = GameManager.Instance.ChartMgr;
            chart.WaveActive = false;

            var keepSlimes = StagePurify.Active(context) ? chart.FinalOut == false : chartMgr.Current + 1 < chartMgr.NodeList.Count;
            for(int i = context.EnemyList.Count - 1; i >= 0; --i)
            {
                if (keepSlimes && SupplySlimes.Is(context.EnemyList[i]))
                {
                    continue;
                }
                if (StagePurify.Active(context) && (context.EnemyList[i].WaveMob || context.EnemyList[i].HoldsWave))
                {
                    continue;
                }
                context.DespawnEnemyAt(i);
            }

            StageAdvance(context);
        }

        public static void FreezeCamera(CombatContext context)
        {
            var field = context.Field;
            var shipY = field.IntroT > 0f ? field.IntroY1 : context.PlayerState.Y;
            field.BossCamActive = true;
            field.BossCamX = context.PlayerState.X;
            field.BossCamY = shipY
                - GameRoot.Instance.ElpisConfigDataContainer.CameraOffsetY;
            field.CamX = field.BossCamX;
            field.CamY = field.BossCamY;
        }

        private static void WaveTick(CombatContext context, EnemySpawner spawner, float dt)
        {
            var chart = context.Chart;
            if (chart.WaveIndex == 0)
            {
                chart.WaveCooldown -= dt;
                if (chart.WaveCooldown > 0f)
                {
                    return;
                }
                StartSender(context, spawner);
                chart.SoloEliteCount = 0;
                if (chart.WaveEliteCount > 0 && chart.BattleClock < 0f && SoloDivision(context))
                {
                    chart.SoloEliteCount = chart.WaveEliteCount;
                }
                else if (chart.WaveEliteCount > 0)
                {
                    ArriveElites(context, spawner, chart.WaveEliteCount, false);
                }
                return;
            }
            var own = TimedStart(context, chart.WaveNumber + 1) >= 0f;
            TickAmbush(context, spawner);
            if (own == false)
            {
                TickWaveLimit(context);
            }
            TickEdgeEnemies(context, dt);
            TickStallGuide(context, dt);
            if (chart.SenderList.Count > 0 || chart.GunnerList.Count > 0)
            {
                return;
            }
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.Dead == false && (e.WaveMob || e.HoldsWave) && (own == false || e.Wave == chart.VertWaveN))
                {
                    return;
                }
            }
            if (chart.SoloEliteCount > 0)
            {
                var count = chart.SoloEliteCount;
                chart.SoloEliteCount = 0;
                ArriveElites(context, spawner, count, true);
                return;
            }
            if (chart.BattleClock < 0f && SupplySlimes.HoldWave(context, spawner))
            {
                return;
            }
            NodeClear(context);
        }

        private static void TickEdgeEnemies(CombatContext context, float dt)
        {
            var enter = GameRoot.Instance.WaveConfigDataContainer.Data.EdgeEnemyEnterSeconds;
            var x = context.PlayerState.X;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                var gunner = MobRoster.Gunner(e.Type) && e.GunnerSlotSet;
                if (e.Dead || e.WaveMob == false || e.Elite != null || e.LegionBoss != null || e.Type == EnemyType.Bomber
                    || e.MoveType != EnemyMoveType.Formation || (gunner == false && (e.FormationHold == false || e.DescendSpeed > 0f)) || SupplySlimes.Is(e))
                {
                    e.EdgeT = 0f;
                    continue;
                }
                if (gunner)
                {
                    if (e.EdgeT < 0f)
                    {
                        continue;
                    }
                    e.EdgeT += dt;
                    if (e.EdgeT >= enter)
                    {
                        var pitch = EnemyBodies.HalfBox(e) * 2.1f;
                        var room = Math.Max(0f, CombatContext.VisibleWidth * 0.5f - EnemyBodies.HalfBox(e));
                        e.GunnerSlotX = Math.Max(-room, Math.Min(room, x - context.Field.BossCamX + (e.GunnerLane % 3 - 1) * pitch));
                        e.EdgeT = -1f;
                    }
                    continue;
                }
                e.EdgeT += dt;
                if (e.EdgeT >= enter)
                {
                    e.FormationHold = false;
                    e.VertViaX = x;
                    e.GatherX = 0f;
                }
            }
        }

        private static void TickStallGuide(CombatContext context, float dt)
        {
            var chart = context.Chart;
            var remaining = WaveRemaining(context);
            if (remaining < 0 || remaining != chart.StallLast)
            {
                chart.StallLast = remaining;
                chart.StallT = 0f;
                if (chart.StallShown)
                {
                    chart.StallShown = false;
                    context.Field.NoticeList.Remove(Localization.GetString(LocalKey.Combat_StallGuide));
                }
                return;
            }
            chart.StallT += dt;
            if (chart.StallShown == false && chart.StallT >= GameRoot.Instance.WaveConfigDataContainer.Data.StallGuideSeconds)
            {
                chart.StallShown = true;
                CombatTutorials.Notice(context, Localization.GetString(LocalKey.Combat_StallGuide), true);
            }
        }

        private static void TickWaveLimit(CombatContext context)
        {
            var chart = context.Chart;
            var waveConfig = GameRoot.Instance.WaveConfigDataContainer.Data;
            if (chart.WaveElapsed < waveConfig.WaveMaxSeconds)
            {
                return;
            }
            var rushX = context.PlayerState.X;
            var rush = chart.WaveRushed == false;
            chart.WaveRushed = true;
            var forceClear = chart.WaveElapsed >= waveConfig.WaveForceClearSeconds;
            if (forceClear)
            {
                chart.SenderList.Clear();
                chart.GunnerList.Clear();
            }
            for(int i = context.EnemyList.Count - 1; i >= 0; --i)
            {
                var e = context.EnemyList[i];
                if (e.Dead || e.WaveMob == false || e.Elite != null || SupplySlimes.Is(e))
                {
                    continue;
                }
                e.FormationHold = false;
                if (rush)
                {
                    e.VertViaX = rushX;
                    e.GatherX = 0f;
                }
                if (forceClear)
                {
                    context.DespawnEnemyAt(i);
                }
            }
        }

        private static void TickGuideSweep(CombatContext context, DamageSystem damage, float dt)
        {
            var chart = context.Chart;
            if (chart.GuideSweepT <= 0f)
            {
                return;
            }
            chart.GuideSweepT -= dt;
            if (chart.GuideSweepT > 0f)
            {
                return;
            }
            chart.SenderList.Clear();
            chart.GunnerList.Clear();
            for(int i = context.EnemyList.Count - 1; i >= 0; --i)
            {
                if (i >= context.EnemyList.Count)
                {
                    continue;
                }
                var e = context.EnemyList[i];
                if (e.Dead == false && e.WaveMob)
                {
                    damage.KillEnemy(e);
                }
            }
        }

        private static void TickAmbush(CombatContext context, EnemySpawner spawner)
        {
            var chart = context.Chart;
            if (chart.AmbushCount <= 0 || chart.AmbushDone || chart.WaveMixList == null)
            {
                return;
            }
            var stageConfigData = GameRoot.Instance.StageConfigDataContainer.Data;
            var remaining = WaveRemaining(context);
            var afterPick = chart.LastPickTime >= chart.WaveStartTime
                && context.Time - chart.LastPickTime <= stageConfigData.AmbushAfterPickSeconds;
            if ((remaining < 0 || remaining > stageConfigData.RemainingEnemyShowCount) && afterPick == false)
            {
                return;
            }
            chart.AmbushDone = true;
            var element = GroupElement(context);
            _batchList.Clear();
            for(int i = 0; i < chart.AmbushCount; ++i)
            {
                if (MobRoster.TryPickGunner(chart.WaveMixList, out var type) || MobRoster.TryAnyGunner(out type))
                {
                    _batchList.Add(Queued(context, type, element));
                }
            }
            if (_batchList.Count == 0)
            {
                return;
            }
            var side = RandomUtil.Value < 0.5d ? -1f : 1f;
            var first = context.EnemyList.Count;
            SpawnBatch(context, spawner);
            for(int i = first; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                e.X = VertFormation.ClampInside(context, context.Field.CamX + side * CombatContext.VisibleWidth, EnemyBodies.HalfBox(e));
                e.EnterFromSide = true;
            }
            chart.WarnFlashT = stageConfigData.WaveWarnOnAmbush ? stageConfigData.WaveWarnFastBlinkSeconds : 0f;
            chart.WarnFlashSide = side;
            GameManager.Instance.SoundMgr.PlaySoundEffect(SoundEffectType.EnemyWingFlap);
        }

        private static void TickBombers(CombatContext context, EnemySpawner spawner, float dt)
        {
            var warn = GameRoot.Instance.ChargeEnemyConfigDataContainer.Data.WarnSeconds;
            for(int i = context.EnemyList.Count - 1; i >= 0; --i)
            {
                if (i >= context.EnemyList.Count)
                {
                    continue;
                }
                var e = context.EnemyList[i];
                if (Bombs.Is(e) && context.Chart.NodeKind != ChartNodeType.Charge
                    && FieldWorld.OffVisible(context, e.X, e.Y, e.R))
                {
                    context.DespawnEnemyAt(i);
                    continue;
                }
                if (e.Type != EnemyType.Bomber || e.WaveMob == false || e.Dead)
                {
                    continue;
                }
                if (e.LeaveT >= 0f)
                {
                    Bombs.TickRepeat(context, spawner, e, warn);
                }
            }
        }

        private static void StartSender(CombatContext context, EnemySpawner spawner)
        {
            var chart = context.Chart;
            var gameRoot = GameRoot.Instance;
            chart.WaveIndex = 1;
            VerticalMeteor.OnWave(context, chart.VertWaveN);
            var phase = gameRoot.StagePhaseDataContainer.Get(
                GameManager.Instance.ChartMgr.StageId, chart.VertWaveN);
            if (chart.BattleClock < 0f && chart.WaveNumber == 1 && phase.StartSeconds >= 0f && StagePurify.Active(context))
            {
                chart.BattleClock = 0f;
            }
            if (VertFormation.Enabled(context))
            {
                VertFormation.NewWave(context, chart.VertWaveN, chart.WaveSize);
            }
            chart.WaveMixList = gameRoot.StagePhaseEnemyWeightDataContainer.GetGroup(phase.Id);
            var caseLink = VertFormation.Enabled(context) ? PickCase(context, phase.Id) : null;
            var formationCase = caseLink != null ? gameRoot.FormationCaseDataContainer.Get(caseLink.CaseId) : null;
            var caseRows = formationCase != null ? gameRoot.FormationCaseSlotDataContainer.GetGroup(formationCase.Id) : null;
            CaseLayout layout = null;
            var repeat = 1;
            if (formationCase != null && caseRows != null && caseRows.Count > 0)
            {
                layout = FormationParts.FromCase(formationCase, caseRows);
                repeat = Math.Max(1, caseLink.Repeat);
            }
            else if (VertFormation.Enabled(context))
            {
                layout = FormationParts.Build(context, gameRoot.StageDataContainer.Get(GameManager.Instance.ChartMgr.StageId).StageNumber, chart.VertWaveN);
            }
            var sender = new WaveSender
            {
                Phase = chart.VertWaveN,
                MixList = chart.WaveMixList,
                Size = chart.WaveSize,
                GroupSize = phase.GroupSize > 0 ? phase.GroupSize : chart.WaveSize,
                IntervalMin = phase.GroupIntervalMinSeconds,
                IntervalMax = Math.Max(phase.GroupIntervalMinSeconds, phase.GroupIntervalMaxSeconds),
                Threat = chart.NodeStartTime,
                BomberCap = gameRoot.ZoneDataContainer.GetByStage(context.Field.Stage).BomberWaveCount,
            };
            if (layout != null && layout.SlotList.Count > 0)
            {
                sender.Case = layout;
                sender.Size = layout.SlotList.Count * repeat;
                sender.GroupSize = layout.SlotList.Count;
                sender.CaseSlotList.AddRange(layout.SlotList);
                if (formationCase != null && chart.BattleClock >= 0f && phase.StartSeconds >= 0f)
                {
                    sender.Timed = true;
                    sender.StartClock = phase.StartSeconds;
                    sender.Size = layout.SlotList.Count;
                    sender.CaseSlotList.Sort((a, b) => a.SpawnDelaySeconds.CompareTo(b.SpawnDelaySeconds));
                    VertFormation.NewGroup(context);
                }
            }
            chart.SenderList.Add(sender);
        }

        private static StagePhaseFormationCaseData PickCase(CombatContext context, int stagePhaseId)
        {
            var gameRoot = GameRoot.Instance;
            var rows = gameRoot.StagePhaseFormationCaseDataContainer.GetGroup(stagePhaseId);
            if (rows == null || rows.Count == 0)
            {
                return null;
            }
            var total = 0d;
            for(int i = 0; i < rows.Count; ++i)
            {
                total += rows[i].Weight;
            }
            if (total <= 0d)
            {
                return null;
            }
            var roll = RandomUtil.Value * total;
            StagePhaseFormationCaseData picked = null;
            for(int i = 0; i < rows.Count; ++i)
            {
                picked = rows[i];
                roll -= rows[i].Weight;
                if (roll < 0d)
                {
                    break;
                }
            }
            return picked;
        }

        private static void TickSenders(CombatContext context, EnemySpawner spawner, float dt)
        {
            var chart = context.Chart;
            if (chart.GunnerList.Count > 0)
            {
                chart.GunnerDelayT -= dt;
                if (chart.GunnerDelayT <= 0f)
                {
                    SpawnGunner(context, spawner);
                }
            }
            if (chart.SenderList.Count == 0)
            {
                return;
            }
            var current = chart.VertWaveN;
            var threat = chart.NodeStartTime;
            var cleared = FieldCleared(context);
            for(int i = chart.SenderList.Count - 1; i >= 0; --i)
            {
                var sender = chart.SenderList[i];
                if (sender.Timed)
                {
                    var elapsed = chart.BattleClock - sender.StartClock;
                    while (sender.Sent < sender.Size && sender.CaseSlotList[sender.Sent].SpawnDelaySeconds <= elapsed)
                    {
                        SpawnTimed(context, spawner, sender, sender.CaseSlotList[sender.Sent]);
                    }
                    if (sender.Sent >= sender.Size)
                    {
                        chart.SenderList.RemoveAt(i);
                    }
                    continue;
                }
                if (sender.PendingList.Count == 0)
                {
                    sender.SendT += dt;
                    PullGroupOnClear(sender, cleared);
                    if (sender.SendT >= sender.NextGroupT && sender.Sent < sender.Size)
                    {
                        PickGroup(context, sender);
                        sender.NextGroupT += (float)RandomUtil.Range(sender.IntervalMin, sender.IntervalMax);
                    }
                }
                if (sender.PendingList.Count > 0 && GroupsFull(context) == false
                    && VertFormation.SlotsFit(context, sender.PendingList))
                {
                    SpawnGroup(context, spawner, sender);
                }
                if (sender.Sent >= sender.Size)
                {
                    chart.SenderList.RemoveAt(i);
                }
            }
            chart.VertWaveN = current;
            chart.NodeStartTime = threat;
        }

        private static bool FieldCleared(CombatContext context)
        {
            if (context.Chart.GunnerList.Count > 0)
            {
                return false;
            }
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.Dead == false && e.WaveMob)
                {
                    return false;
                }
            }
            return true;
        }

        private static void PullGroupOnClear(WaveSender sender, bool cleared)
        {
            var waveConfigData = GameRoot.Instance.WaveConfigDataContainer.Data;
            if (cleared == false || sender.Sent == 0 || sender.Sent >= sender.Size)
            {
                sender.ClearT = -1f;
                return;
            }
            if (sender.ClearT < 0f)
            {
                sender.ClearT = sender.SendT;
            }
            if (sender.SendT - sender.ClearT >= waveConfigData.NextGroupAfterClearSeconds)
            {
                sender.NextGroupT = Math.Min(sender.NextGroupT, sender.SendT);
                sender.ClearT = -1f;
            }
        }

        private static readonly global::System.Collections.Generic.List<EliteDivisionBossData> _eliteList =
            new global::System.Collections.Generic.List<EliteDivisionBossData>(4);

        private static readonly global::System.Collections.Generic.List<int> _groupList =
            new global::System.Collections.Generic.List<int>(8);

        private static bool GroupsFull(CombatContext context)
        {
            var waveConfigData = GameRoot.Instance.WaveConfigDataContainer.Data;
            if (VertFormation.Enabled(context) == false)
            {
                return false;
            }
            _groupList.Clear();
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.Dead == false && e.WaveMob && e.Type != EnemyType.Bomber && _groupList.Contains(e.VertGroup) == false)
                {
                    _groupList.Add(e.VertGroup);
                }
            }
            var queue = context.Chart.GunnerList;
            for(int i = 0; i < queue.Count; ++i)
            {
                if (_groupList.Contains(queue[i].Group) == false)
                {
                    _groupList.Add(queue[i].Group);
                }
            }
            return _groupList.Count >= waveConfigData.MaxActiveGroupCount;
        }

        private static void PickGroup(CombatContext context, WaveSender sender)
        {
            if (sender.Case != null)
            {
                for(int i = 0; i < sender.CaseSlotList.Count; ++i)
                {
                    sender.PendingList.Add(sender.CaseSlotList[i].EnemyType);
                }
                return;
            }
            var count = Math.Min(sender.GroupSize, sender.Size - sender.Sent);
            var cap = sender.BomberCap;
            for(int i = 0; i < count; ++i)
            {
                var type = MobRoster.Pick(sender.MixList);
                if (type == EnemyType.Bomber && sender.BomberCount >= cap)
                {
                    type = MobRoster.PickExcept(sender.MixList, EnemyType.Bomber);
                }
                type = KamikazeEnemies.Swap(context, sender.Phase, type);
                if (type == EnemyType.Bomber)
                {
                    sender.BomberCount++;
                }
                sender.PendingList.Add(type);
            }
            if (sender.BomberCount == 0 && count > 0 && sender.Sent + sender.PendingList.Count >= sender.Size
                && MobRoster.Has(sender.MixList, EnemyType.Bomber))
            {
                sender.PendingList[sender.PendingList.Count - 1] = EnemyType.Bomber;
                sender.BomberCount++;
            }
        }

        private static void SpawnGroup(CombatContext context, EnemySpawner spawner, WaveSender sender)
        {
            var waveConfigData = GameRoot.Instance.WaveConfigDataContainer.Data;
            var chart = context.Chart;
            chart.VertWaveN = sender.Phase;
            chart.NodeStartTime = sender.Threat;
            chart.WaveMixList = sender.MixList;
            if (sender.Case != null)
            {
                SpawnCase(context, spawner, sender);
                return;
            }
            if (VertFormation.Enabled(context))
            {
                var lineType = default(EnemyType);
                var lineCount = 0;
                for(int i = 0; i < sender.PendingList.Count; ++i)
                {
                    var type = sender.PendingList[i];
                    if (MobRoster.Gunner(type) == false && VertFormation.InLine(type))
                    {
                        lineType = type;
                        lineCount++;
                    }
                }
                var fit = lineCount;
                while (fit > 0 && VertFormation.ReserveLines(context, lineType, fit) == false)
                {
                    fit--;
                }
                if (lineCount > 0 && fit == 0)
                {
                    return;
                }
                VertFormation.NewGroup(context);
                _heldList.Clear();
                for(int i = sender.PendingList.Count - 1; i >= 0 && lineCount > fit; --i)
                {
                    var type = sender.PendingList[i];
                    if (MobRoster.Gunner(type) == false && VertFormation.InLine(type))
                    {
                        _heldList.Add(type);
                        sender.PendingList.RemoveAt(i);
                        lineCount--;
                    }
                }
            }
            sender.Sent += sender.PendingList.Count;
            var element = GroupElement(context);
            var queued = chart.GunnerList.Count > 0;
            _batchList.Clear();
            for(int i = 0; i < sender.PendingList.Count; ++i)
            {
                var type = sender.PendingList[i];
                if (type == EnemyType.Bomber)
                {
                    SpawnWaveBomber(context, spawner, element);
                    continue;
                }
                if (MobRoster.Gunner(type))
                {
                    chart.GunnerList.Add(Queued(context, type, element));
                    continue;
                }
                _batchList.Add(Queued(context, type, element));
            }
            sender.PendingList.Clear();
            sender.PendingList.AddRange(_heldList);
            _heldList.Clear();
            if (queued == false && chart.GunnerList.Count > 0)
            {
                chart.GunnerDelayT = waveConfigData.GunnerEntryDelaySeconds;
            }
            SpawnBatch(context, spawner);
        }

        private static void SpawnTimed(CombatContext context, EnemySpawner spawner, WaveSender sender, CaseSlot slot)
        {
            var chart = context.Chart;
            chart.VertWaveN = sender.Phase;
            chart.NodeStartTime = sender.Threat;
            chart.WaveMixList = sender.MixList;
            sender.Sent++;
            if (slot.EnemyType == EnemyType.Assassin)
            {
                VertFormation.NextFlock(context, sender.FlockDelay < 0f || slot.SpawnDelaySeconds - sender.FlockDelay > FlockJoinSeconds);
                sender.FlockDelay = slot.SpawnDelaySeconds;
            }
            var mob = Queued(context, slot.EnemyType, GroupElement(context));
            mob.Case = sender.Case;
            mob.CaseSlot = slot;
            var first = context.EnemyList.Count;
            _batchList.Clear();
            _batchList.Add(mob);
            SpawnBatch(context, spawner);
            for(int i = first; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.MoveType == EnemyMoveType.Assassin)
                {
                    VertFormation.SeatAssassin(context, e, sender.Case, slot);
                }
            }
        }

        private const float FlockJoinSeconds = 0.5f;

        private static void SpawnCase(CombatContext context, EnemySpawner spawner, WaveSender sender)
        {
            var waveConfigData = GameRoot.Instance.WaveConfigDataContainer.Data;
            var chart = context.Chart;
            VertFormation.NewGroup(context);
            sender.Sent += sender.PendingList.Count;
            var element = GroupElement(context);
            var queued = chart.GunnerList.Count > 0;
            _batchList.Clear();
            for(int i = 0; i < sender.PendingList.Count; ++i)
            {
                var mob = Queued(context, sender.PendingList[i], element);
                mob.Case = sender.Case;
                mob.CaseSlot = sender.CaseSlotList[i];
                if (MobRoster.Gunner(mob.Type))
                {
                    chart.GunnerList.Add(mob);
                    continue;
                }
                _batchList.Add(mob);
            }
            sender.PendingList.Clear();
            if (queued == false && chart.GunnerList.Count > 0)
            {
                chart.GunnerDelayT = waveConfigData.GunnerEntryDelaySeconds + 0.5f * global::System.Math.Max(0, sender.Case.Height - 1);
            }
            SpawnBatch(context, spawner);
        }

        private static readonly global::System.Collections.Generic.List<EnemyType> _heldList =
            new global::System.Collections.Generic.List<EnemyType>(16);

        private static ElementType GroupElement(CombatContext context)
        {
            return GameRoot.Instance.ZoneDataContainer.GetByStage(context.Field.Stage).EnemyElementType;
        }

        private static void SpawnWaveBomber(CombatContext context, EnemySpawner spawner, ElementType element)
        {
            var e = Bombs.WaveBomber(context, spawner);
            if (e == null)
            {
                return;
            }
            e.WaveMob = true;
            EnemyColors.ApplyElement(e, element);
            EnemyColors.Mix(context, e);
        }

        private static Enemy SpawnWaveMob(CombatContext context, EnemySpawner spawner, QueuedMob queued)
        {
            var e = spawner.SpawnEnemy(queued.Type);
            if (e == null)
            {
                return null;
            }
            e.WaveMob = true;
            e.Wave = context.Chart.VertWaveN;
            e.SigId = queued.SigId;
            e.PrefabPath = EnemyVariants.Resolve(e);
            if (e.SigId > 0 && context.Sandbox == false)
            {
                GameManager.Instance.MonsterCollectionMgr.MarkSeen(e.Type, 0, e.SigId);
            }
            spawner.ApplyWaveHp(e);
            if (queued.CaseSlot != null && queued.CaseSlot.EnemyType == e.Type)
            {
                e.Hp *= queued.CaseSlot.HpMultiplier;
                e.MaxHp = e.Hp;
            }
            if (VertFormation.Enabled(context))
            {
                VertFormation.Assign(context, e);
                e.VertGroup = queued.Group;
            }
            EnemyColors.ApplyElement(e, queued.Element);
            EnemyColors.Mix(context, e);
            if (e.Type == EnemyType.Bomber)
            {
                EnemyColors.PaintBomber(context, e, queued.CaseSlot != null && queued.CaseSlot.DragonColorType != DragonColorType.None ? queued.CaseSlot.DragonColorType : (DragonColorType?)null);
            }
            if (MobRoster.Gunner(e.Type) && e.MoveType == EnemyMoveType.Formation)
            {
                var lane = 0;
                var used = new global::System.Collections.Generic.HashSet<int>();
                for(int i = 0; i < context.EnemyList.Count; ++i)
                {
                    var other = context.EnemyList[i];
                    if (other != e && other.Dead == false && other.WaveMob && other.GunnerSlotSet)
                    {
                        used.Add(other.GunnerLane);
                    }
                }
                while (used.Contains(lane))
                {
                    lane++;
                }
                var pitch = EnemyBodies.HalfBox(e) * 2.1f;
                var lanes = global::System.Math.Max(1, (int)(CombatContext.VisibleWidth / pitch));
                e.GunnerLane = lane;
                e.GunnerSlotX = (lane % lanes - (lanes - 1) * 0.5f) * pitch;
                e.GunnerSlotRow = lane / lanes;
                e.GunnerSlotSet = true;
                if (queued.CaseSlot != null)
                {
                    EnemyColors.Force(e, queued.CaseSlot.DragonColorType);
                }
            }
            else if (queued.CaseSlot != null)
            {
                EnemyColors.Force(e, queued.CaseSlot.DragonColorType);
                VertFormation.PlaceCase(context, e, queued.Case, queued.CaseSlot);
            }
            return e;
        }

        private static void SpawnGunner(CombatContext context, EnemySpawner spawner)
        {
            var chart = context.Chart;
            var cap = (int)global::System.Math.Ceiling(GameRoot.Instance.ZoneDataContainer.GetByStage(context.Field.Stage).GunnerScreenCap * chart.AttackMultiplier);
            var standing = 0;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.WaveMob && e.Dead == false && MobRoster.Gunner(e.Type))
                {
                    standing++;
                }
            }
            _batchList.Clear();
            for(int i = 0; i < chart.GunnerList.Count; ++i)
            {
                var queued = chart.GunnerList[i];
                if (standing >= cap && MobRoster.TryPickMelee(chart.WaveMixList, out var melee))
                {
                    queued.Type = melee;
                }
                else
                {
                    standing++;
                }
                _batchList.Add(queued);
            }
            chart.GunnerList.Clear();
            SpawnBatch(context, spawner);
        }

        private static readonly global::System.Collections.Generic.List<QueuedMob> _batchList =
            new global::System.Collections.Generic.List<QueuedMob>(32);

        private static QueuedMob Queued(CombatContext context, EnemyType type, ElementType element)
        {
            return new QueuedMob { Type = type, Threat = context.Chart.NodeStartTime, Element = element, Group = context.Chart.VertGroupIndex, SigId = ZoneSignatures.Pick(context, context.Chart.VertWaveN, type) };
        }

        private static void SpawnBatch(CombatContext context, EnemySpawner spawner)
        {
            if (VertFormation.Enabled(context))
            {
                var lineCount = 0;
                for(int i = 0; i < _batchList.Count; ++i)
                {
                    if (VertFormation.InLine(_batchList[i].Type))
                    {
                        lineCount++;
                    }
                }
                VertFormation.BeginBatch(context, lineCount);
            }
            var threat = context.Chart.NodeStartTime;
            var first = context.EnemyList.Count;
            for(int i = 0; i < _batchList.Count; ++i)
            {
                context.Chart.NodeStartTime = _batchList[i].Threat;
                SpawnWaveMob(context, spawner, _batchList[i]);
            }
            if (context.Chart.FinalNode)
            {
                VertFormation.PackCrowd(context, first);
            }
            context.Chart.NodeStartTime = threat;
            _batchList.Clear();
        }

        private static void ShowFeature(CombatContext context, float seconds)
        {
            CombatBanners.Push(context, Localization.GetString(LocalKey.CombatUi_StageMission), ColorType.White, seconds);
        }

        private static void PickBackDivision(CombatContext context, StageData stage)
        {
            var chart = context.Chart;
            chart.BackDivisionWave = 0;
            chart.BackDivisionLastWave = 0;
            if (stage == null || context.Sandbox || context.IsDungeonRun || stage.StageNumber % 10 == 1)
            {
                return;
            }
            var config = GameRoot.Instance.StageConfigDataContainer.Data;
            var phases = GameRoot.Instance.StagePhaseDataContainer.GetStage(stage.Id);
            var last = 0;
            var lastKind = ChartNodeType.Battle;
            for(int i = 0; phases != null && i < phases.Count; ++i)
            {
                if (phases[i].PhaseNumber > last)
                {
                    last = phases[i].PhaseNumber;
                    lastKind = phases[i].PhaseType;
                }
            }
            var high = lastKind == ChartNodeType.Battle ? last : last - 1;
            high = global::System.Math.Min(config.DivisionBossWaveMax, high);
            if (high < config.DivisionBossWaveMin)
            {
                return;
            }
            chart.BackDivisionWave = RandomUtil.Range(config.DivisionBossWaveMin, high + 1);
            chart.BackDivisionLastWave = high;
            context.Run.PurifyTargetKills++;
        }

        private static int BackDivisionCount(CombatContext context, StagePhaseData phase)
        {
            var chart = context.Chart;
            if (phase == null || chart.BackDivisionWave <= 0 || phase.PhaseNumber != chart.BackDivisionWave)
            {
                return 0;
            }
            if (phase.DivisionBossCount > 0)
            {
                if (chart.BackDivisionWave < chart.BackDivisionLastWave)
                {
                    chart.BackDivisionWave++;
                }
                return 0;
            }
            if (context.Augment.Level < GameRoot.Instance.StageConfigDataContainer.Data.DivisionBossMinLevel
                && chart.BackDivisionWave < chart.BackDivisionLastWave)
            {
                chart.BackDivisionWave++;
                return 0;
            }
            chart.WaveBackDivision = true;
            return 1;
        }

        private static bool SoloDivision(CombatContext context)
        {
            var root = GameRoot.Instance;
            var phase = root.StagePhaseDataContainer.Get(GameManager.Instance.ChartMgr.StageId, context.Chart.VertWaveN);
            var stage = root.StageDataContainer.GetByNumber(context.Field.Stage);
            return phase != null && (phase.DivisionBossCount > 0 || context.Chart.WaveBackDivision) && (stage == null || phase.PhaseNumber != stage.FinalPhaseNumber)
                && root.ZoneDataContainer.GetByStage(context.Field.Stage).ChapterNumber >= root.StageConfigDataContainer.Data.SoloDivisionBossFromChapter;
        }

        private static void ArriveElites(CombatContext context, EnemySpawner spawner, int count, bool solo)
        {
            var before = context.EnemyList.Count;
            SpawnElites(context, spawner, count, context.Chart.VertWaveN);
            for(int i = before; solo && i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.Elite != null)
                {
                    e.SoloBoss = true;
                    e.Hp *= GameRoot.Instance.StageConfigDataContainer.Data.SoloDivisionBossHpMultiplier;
                    e.MaxHp = e.Hp;
                }
            }
        }

        private static void SpawnElites(CombatContext context, EnemySpawner spawner, int count, int phaseNumber)
        {
            var gameRoot = GameRoot.Instance;
            var chart = context.Chart;
            var phase = gameRoot.StagePhaseDataContainer.Get(GameManager.Instance.ChartMgr.StageId, phaseNumber);
            var mix = gameRoot.StagePhaseEnemyWeightDataContainer.GetGroup(phase.Id);
            var vertHold = VertFormation.Enabled(context);
            if (vertHold)
            {
                chart.VertEliteCount = 0;
            }
            EliteRoster.Fill(context.Field.Stage, EliteRoster.FinalWave(context.Field.Stage, phaseNumber), _eliteList);
            if (_eliteList.Count > count)
            {
                count = _eliteList.Count;
            }
            for(int i = 0; i < count; ++i)
            {
                var e = spawner.SpawnElite(_eliteList.Count > 0 ? _eliteList[i % _eliteList.Count].EnemyType : MobRoster.PickElite(mix));
                if (e == null)
                {
                    continue;
                }
                e.Wave = phaseNumber;
                e.X = context.Field.BossCamX
                    + (float)(((i + 0.5d) / count - 0.5d) * CombatContext.ViewW * e.Elite.Row.SpreadFraction);
                e.Y = VertFormation.HiddenTop(context, e) - i * 60f;
                if (vertHold)
                {
                    VertFormation.AssignElite(context, e);
                    EnemyColors.Apply(context, chart.VertWaveColorList, e);
                }
            }
        }

        public static int WaveRemaining(CombatContext context)
        {
            var chart = context.Chart;
            if (chart.NodeDone || (IsWaveKind(chart.NodeKind) && chart.WaveIndex == 0)
                || (IsWaveKind(chart.NodeKind) == false && IsBossKind(chart.NodeKind) == false))
            {
                return -1;
            }
            var left = chart.GunnerList.Count;
            for(int i = 0; i < chart.SenderList.Count; ++i)
            {
                left += chart.SenderList[i].Size - chart.SenderList[i].Sent;
            }
            if (IsBossKind(chart.NodeKind) && context.Field.BossFinal.Spawned == false)
            {
                left++;
            }
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.Dead == false && (e.WaveMob || e.HoldsWave || VerticalBossFinal.IsBoss(e)))
                {
                    left++;
                }
            }
            return left;
        }

        private static void StartFinal(CombatContext context, StageData stage)
        {
            var chart = context.Chart;
            chart.FinalOut = true;
            chart.AdvanceWave = -1;
            var root = GameRoot.Instance;
            if (stage.FinalPhaseNumber <= 0)
            {
                StageAdvance(context);
                return;
            }
            var phase = root.StagePhaseDataContainer.Get(stage.Id, stage.FinalPhaseNumber);
            chart.WaveNumber++;
            chart.FinalNode = true;
            GameManager.Instance.ElpisMgr.FillGauge();
            SetupEncounter(context, new ChartNode
            {
                Id = GameManager.Instance.ChartMgr.NodeList.Count,
                Floor = stage.FinalPhaseNumber - 1,
                Type = phase.PhaseType,
            }, false);
        }

        private static bool FinalResolved(CombatContext context)
        {
            if (context.Chart.FinalNode && context.Chart.NodeDone == false)
            {
                return false;
            }
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.Dead == false && (e.HoldsWave || VerticalBossFinal.IsBoss(e)))
                {
                    return false;
                }
            }
            return true;
        }

        public static bool IsWaveKind(ChartNodeType kind)
        {
            return kind == ChartNodeType.Battle || kind == ChartNodeType.EliteDivision;
        }

        public static bool IsBossKind(ChartNodeType kind)
        {
            return kind == ChartNodeType.Legion;
        }
    }
}
