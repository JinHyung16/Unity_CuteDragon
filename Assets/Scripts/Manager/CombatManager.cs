using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;

namespace Game.Combat
{
    public class CombatManager : BaseManager, IGameUpdate
    {
        private EnemySpawner _enemySpawner;

        private DamageSystem _damageSystem;

        private SpatialHash _hash = new SpatialHash();

        private int _sortieStage;

        private ElpisManager _elpis;

        private const float BossArenaMargin = 18f;

        public CombatContext Context { get; private set; }

        public int RunCount { get; private set; }

        public bool IsRunning => Context != null && Context.Over == false;

        public int RerollAdsLeft => Context.Augment.RerollAdsLeft;

        public void SetSupplyFlight(float seconds, Func<float, float> ease)
        {
            FieldPickups.SetSupplyFlight(seconds, ease);
        }

        public bool RerollWithTicket(int keepRow = -1)
        {
            if (GameManager.Instance.EconomyMgr.TrySpend(CurrencyType.RerollTicket, 1) == false)
            {
                return false;
            }
            CombatAugments.Reroll(Context, keepRow);
            return true;
        }

        public bool RerollWithAd(int keepRow = -1)
        {
            if (Context.Augment.RerollAdsLeft <= 0)
            {
                return false;
            }
            Context.Augment.RerollAdsLeft--;
            CombatAugments.Reroll(Context, keepRow);
            return true;
        }

        public bool LastRunCleared { get; private set; }

        public RunResult LastResult { get; private set; }

        
        public void EnterCombat(bool enterCombat)
        {
            var difficultyMgr = GameManager.Instance.DifficultyMgr;
            var stage = difficultyMgr.GetSelectedStage();
            difficultyMgr.CurStage = stage;
            EnterCombat(enterCombat, stage, difficultyMgr.CurDifficulty);
        }

        private void EnterCombat(bool enterCombat, int stage, int difficultyIndex)
        {
            MoveMotionBuilder.Warm();
            MovePathTable.Warm();

            var gameManager = GameManager.Instance;
            var statMgr = gameManager.StatMgr;
            var statSnapShot = statMgr.Compute();

            _sortieStage = stage;
            RunCount++;

            var c = new CombatContext
            {
                Stats = statSnapShot,
                PlayerState = new PlayerState
                {
                    X = CombatContext.ViewW / 2f,
                    Y = CombatContext.ViewH / 2f,
                    Hp = (float)(statSnapShot.MaxHp),
                    MaxHp = (float)(statSnapShot.MaxHp),
                    Angle = -(float)Math.PI / 2f,
                },
            };

            c.Field.Stage = _sortieStage;
            CoreSetEffects.Begin(c);
            c.Wave.SpawnCd = 1.5f;

            var gameRoot = GameRoot.Instance;
            
            var difficultyData = gameRoot.DifficultyDataContainer.Get(GetStageLevel(difficultyIndex));
            if (enterCombat && difficultyData != null)
            {
                c.EnemyRules.DifficultyHpMul = (float)(difficultyData.MobHpMultiplier > 0f ? difficultyData.MobHpMultiplier : difficultyData.HpMultiplier);
                c.EnemyRules.RewardMult *= (float)(difficultyData.GoldMultiplier * DifficultyManager.EasyGold(difficultyIndex, c.Field.Stage));
                c.EnemyRules.DifficultyFireRateMul = (float)difficultyData.FireRateMultiplier;
                c.EnemyRules.DifficultyBossFireRateMul = (float)difficultyData.BossFireRateMultiplier;
                c.EnemyRules.ShotSpeedMul = (float)difficultyData.BulletSpeedMultiplier;
            }

            if (enterCombat)
            {
                var stageProgress = gameRoot.StageScalingConfigDataContainer;
                var chapterData = gameRoot.ZoneDataContainer.GetByStage(_sortieStage);
                var stageHpScale = stageProgress.HpMultiplierFor(_sortieStage) * chapterData.HpMultiplier;
                c.EnemyRules.DifficultyHpMul *= (float)Math.Pow(stageHpScale, difficultyData.StageScalingPower);
                c.EnemyRules.SpdMult *= stageProgress.SpeedMultiplierFor(_sortieStage);
                c.EnemyRules.ShotSpeedMul *= (float)Math.Pow(1d + gameRoot.EnemyConfigDataContainer.Data.BulletSpeedPerStage,
                    Math.Max(0, _sortieStage - 1));

                c.EnemyRules.SpdMult *= (float)chapterData.SpeedMultiplier;

                c.EnemyRules.DifficultyHpMul *= stageProgress.Data.ScaleHpBaseMultiplier;
            }

            if (enterCombat)
            {
                var fieldConfigData = gameRoot.CombatFieldConfigDataContainer.Data;
                c.Run.Duration = (int)fieldConfigData.RunSeconds;
                c.PlayerState.X = CombatContext.ViewW * (fieldConfigData.WorldScreensWide / 2f);
                c.PlayerState.Y = CombatContext.ViewH * (fieldConfigData.WorldScreensTall / 2f);
                FieldWorld.Setup(c, c.PlayerState.X, c.PlayerState.Y, _sortieStage, difficultyIndex);

                ChartStageEntry.Begin(c);
                CombatTutorials.BeginArrive(c);
                VerticalMeteor.Enter(c);
            }

            var combatConfigData = gameRoot.CombatConfigDataContainer.Data;
            c.EnemyRules.PlayerShotDamage = (float)(combatConfigData.PlayerShotDamageBase
                * Math.Pow(1d + combatConfigData.PlayerShotDamageGrowthPerStage,
                    Math.Max(0, _sortieStage - 1) * (difficultyData != null ? difficultyData.StageScalingPower : 1d))
                * (difficultyData != null ? difficultyData.DamageMultiplier : 1d));

            Context = c;
            gameManager.SaveMgr.DropRunTutorials();
            LastRunCleared = false;
            LastResult = null;

            if (enterCombat)
            {
                c.Stats = statMgr.Compute();
                c.PlayerState.MaxHp = (float)c.Stats.MaxHp;
                c.PlayerState.Hp = c.PlayerState.MaxHp;
            }

            _enemySpawner = new EnemySpawner(c);
            _damageSystem = new DamageSystem(c);

            WeaponMethods.Setup(c);
            CombatSkills.Setup(c);

            _elpis = gameManager.ElpisMgr;
            if (_elpis != null)
            {
                c.PlayerState.Element = _elpis.ElementOf(_elpis.EquippedId);
                _damageSystem.OnEnemyKilled += HandleEnemyKilled;
                _damageSystem.IsPlayerInvulnerable = IsElpisInvulnerable;
                _damageSystem.ElpisWeaponMultiplier = ElpisWeaponMultiplier;
                _elpis.OnUltimateExecute -= HandleElpisUltimate;
                _elpis.OnUltimateExecute += HandleElpisUltimate;
                _elpis.BeginRun();
            }
        }

        public void ExitCombat()
        {
            if (Context == null)
            {
                return;
            }

            LogDungeonLeave();

            ReleaseElpis();
            _hash.Clear();

            _enemySpawner = null;
            _damageSystem = null;
            Context = null;
        }

        public void LogDungeonLeave()
        {
            if (Context != null && Context.DungeonRun != null && Context.Over == false)
            {
                Metrics.Log(Metrics.DungeonRunLeave, Context.DungeonRun.DungeonType.ToString());
            }
        }

        public void DraftAugments()
        {
            if (CombatAugments.PairDue(Context))
            {
                CombatAugments.DraftPair(Context, -1);
                return;
            }
            Context.Augment.ChoiceList2.Clear();
            CombatAugments.Draft(Context);
        }

        public void PickPair(int first, int second)
        {
            CombatAugments.PickPair(Context, first, second);
        }

        public void DraftSupply()
        {
            CombatAugments.DraftSupply(Context);
        }

        public void AcquireSupply()
        {
            CombatAugments.AcquireSupply(Context);
        }

        public void PickAugment(int index)
        {
            CombatAugments.Pick(Context, index);
        }

        public void EnterChartSortie()
        {
            EnterCombat(true);

            var context = Context;
            var stageData = GameRoot.Instance.StageDataContainer.GetByNumber(_sortieStage);
            var stageId = stageData != null ? stageData.Id : 0;
            GameManager.Instance.ChartMgr.Build(stageId);

            ChartNodeRunner.Begin(context);
            CombatAugments.Begin(context, stageId);
            GameManager.Instance.MissionMgr.Record(MissionGoalType.StageEnter);
        }

        public void ShowSweepResult(DungeonRunResult dungeon)
        {
            LastResult = new RunResult
            {
                ModeIndex = GameManager.Instance.DifficultyMgr.IndexOf(StageLevelType.Easy),
                Cleared = true,
                Dungeon = dungeon,
            };
        }

        public void EnterChallengeRun(ElementType element, EquipmentPartType partA, EquipmentPartType partB)
        {
            var gm = GameManager.Instance;
            var type = gm.DungeonMgr.CurrentType;
            var rule = GameRoot.Instance.DungeonRuleDataContainer.Of(type);
            var easy = gm.DifficultyMgr.IndexOf(StageLevelType.Easy);
            var stage = rule.ReferenceStage > 0 ? rule.ReferenceStage : Math.Max(1, gm.DifficultyMgr.GetClearedStage(easy));
            EnterCombat(true, stage, easy);

            var context = Context;
            context.DungeonRun = new CombatDungeonRunState
            {
                DungeonType = type,
                Auto = rule.AutoPlayDefault,
                Element = element,
                PartA = partA,
                PartB = partB,
            };
            var stageId = GameRoot.Instance.StageDataContainer.GetByNumber(_sortieStage).Id;
            gm.ChartMgr.BuildBossOnly(stageId);

            ChartNodeRunner.Begin(context);
            CombatAugments.Begin(context, stageId);
            DungeonChallenge.Begin(context, context.DungeonRun, rule);
            AutoPilot.Reset();
        }

        public void EnterSandbox(int stage)
        {
            var gm = GameManager.Instance;
            EnterCombat(true, stage, gm.DifficultyMgr.CurDifficulty);

            var context = Context;
            context.Sandbox = true;
            context.SandboxBasicAttack = true;
            var stageId = GameRoot.Instance.StageDataContainer.GetByNumber(stage).Id;
            gm.ChartMgr.Build(stageId);

            ChartNodeRunner.Begin(context);
            context.Chart.VertWaveN = 1;
            CombatAugments.Begin(context, stageId);
        }

        public Enemy SpawnTestEnemy(EnemyType type, float x, float y)
        {
            return _enemySpawner.SpawnEnemy(type, x, y);
        }

        public void SandboxHurtPlayer(float ratio)
        {
            Context.Fx.PlayerHitSerial++;
            CombatFx.Shake(Context, CombatShakeType.PlayerHit, ratio);
        }

        public int SpawnSandboxKamikaze(int count)
        {
            var context = Context;
            var top = context.Field.CamY - CombatContext.VisibleHeight * 0.5f;
            var spawned = 0;
            for(int i = 0; i < count; ++i)
            {
                var x = context.Field.CamX + (i - (count - 1) * 0.5f) * CombatContext.VisibleWidth * 0.2f;
                var e = _enemySpawner.SpawnEnemy(EnemyType.Kamikaze, x, top + CombatContext.VisibleHeight * 0.25f);
                if (e == null)
                {
                    continue;
                }
                e.Stationary = true;
                e.BehaviorOn = true;
                e.Behavior = EnemyBehaviorType.KamikazeStraight;
                KamikazeEnemies.Prime(context, e);
                spawned++;
            }
            return spawned;
        }

        public int SpawnSandboxWave(int phaseNumber)
        {
            var context = Context;
            var mix = SandboxMix(phaseNumber, out var phase);
            if (mix == null)
            {
                return 0;
            }

            context.Chart.VertWaveN = phaseNumber;
            var formation = VertFormation.Enabled(context);
            if (formation)
            {
                VertFormation.NewWave(context, phaseNumber, phase.Size);
            }

            var types = new List<EnemyType>(phase.Size);
            var lineType = default(EnemyType);
            var lineCount = 0;
            var throwerCap = GameRoot.Instance.ZoneDataContainer.GetByStage(context.Field.Stage).BomberWaveCount;
            var throwers = 0;
            for(int i = 0; i < phase.Size; ++i)
            {
                var type = MobRoster.Pick(mix);
                if (type == EnemyType.Bomber && throwers >= throwerCap)
                {
                    type = MobRoster.PickExcept(mix, EnemyType.Bomber);
                }
                if (type == EnemyType.Bomber)
                {
                    throwers++;
                    types.Add(type);
                    continue;
                }
                types.Add(type);
                if (VertFormation.InLine(type))
                {
                    lineType = type;
                    lineCount++;
                }
            }
            if (formation)
            {
                VertFormation.ReserveLines(context, lineType, lineCount);
                VertFormation.BeginBatch(context, lineCount);
            }

            var spawned = 0;
            for(int i = 0; i < types.Count; ++i)
            {
                if (types[i] == EnemyType.Bomber)
                {
                    var thrower = Bombs.WaveBomber(context, _enemySpawner);
                    if (thrower != null)
                    {
                        thrower.WaveMob = true;
                        spawned++;
                    }
                    continue;
                }
                var e = _enemySpawner.SpawnEnemy(types[i]);
                if (e == null)
                {
                    continue;
                }
                e.WaveMob = true;
                _enemySpawner.ApplyWaveHp(e);
                if (formation)
                {
                    VertFormation.Assign(context, e);
                }
                EnemyColors.Mix(context, e);
                spawned++;
            }
            return spawned;
        }

        public int SpawnSandboxElite(int phaseNumber)
        {
            var context = Context;
            var mix = SandboxMix(phaseNumber, out _);
            if (mix == null)
            {
                return 0;
            }

            var root = GameRoot.Instance;
            var chapterElite = new List<EliteDivisionBossData>(4);
            EliteRoster.Fill(context.Field.Stage, false, chapterElite);
            if (chapterElite.Count == 0 && HasElite(mix) == false)
            {
                return 0;
            }

            context.Chart.VertWaveN = phaseNumber;
            var formation = VertFormation.Enabled(context);
            if (formation)
            {
                VertFormation.NewWave(context, phaseNumber, 1, true);
            }

            var e = _enemySpawner.SpawnElite(chapterElite.Count > 0 ? chapterElite[0].EnemyType : MobRoster.PickElite(mix));
            if (e == null)
            {
                return 0;
            }
            e.X = context.Field.BossCamX;
            e.Y = VertFormation.HiddenTop(context, e);
            if (formation)
            {
                VertFormation.AssignElite(context, e);
                EnemyColors.Apply(context, context.Chart.VertWaveColorList, e);
            }
            return 1;
        }

        public string SpawnSandboxLegion(int variant)
        {
            var context = Context;
            if (context == null || context.Sandbox == false)
            {
                return "샌드박스가 돌고 있지 않다";
            }
            var data = GameRoot.Instance.LegionBossDataContainer.Get(variant);
            if (data == null)
            {
                return "군단 보스를 찾지 못했다";
            }
            var field = context.Field;
            var enemy = _enemySpawner.SpawnEnemy(EnemyType.LegionBoss, field.BossCamX,
                field.BossCamY - CombatContext.ViewH * 0.5f);
            if (enemy == null)
            {
                return "군단 보스를 소환하지 못했다";
            }
            LegionBossCombat.Assign(enemy, variant);
            enemy.Y = VertFormation.HiddenTop(context, enemy);
            if (VertFormation.Enabled(context))
            {
                VertFormation.NewWave(context, context.Chart.VertWaveN, 1, true);
                VertFormation.AssignElite(context, enemy);
            }
            enemy.Hp *= data.HpMultiplier * (float)GameRoot.Instance.ZoneDataContainer.GetByStage(context.Field.Stage).BossHpMultiplier;
            enemy.MaxHp = enemy.Hp;
            return data.Name + " 소환";
        }

        public void ClearSandboxEnemies()
        {
            var context = Context;
            for(int i = context.EnemyList.Count - 1; i >= 0; --i)
            {
                context.DespawnEnemyAt(i);
            }
        }

        private IReadOnlyList<StagePhaseEnemyWeightData> SandboxMix(int phaseNumber, out StagePhaseData phase)
        {
            phase = null;
            var context = Context;
            if (context == null || context.Sandbox == false)
            {
                return null;
            }
            var root = GameRoot.Instance;
            var phases = root.StagePhaseDataContainer.GetStage(GameManager.Instance.ChartMgr.StageId);
            for(int i = 0; phases != null && i < phases.Count; ++i)
            {
                if (phases[i].PhaseNumber == phaseNumber)
                {
                    phase = phases[i];
                    break;
                }
            }
            if (phase == null)
            {
                return null;
            }
            var mix = root.StagePhaseEnemyWeightDataContainer.GetGroup(phase.Id);
            return mix != null && mix.Count > 0 ? mix : null;
        }

        private static bool HasElite(IReadOnlyList<StagePhaseEnemyWeightData> mix)
        {
            var elites = GameRoot.Instance.EliteDivisionBossDataContainer;
            for(int i = 0; i < mix.Count; ++i)
            {
                if (elites.Has(mix[i].EnemyType))
                {
                    return true;
                }
            }
            return false;
        }

        public bool FireMethod(string methodPath, string visualPath, WeaponFireRequest req)
        {
            if (Context == null)
            {
                return false;
            }
            return WeaponMethods.FireMethod(Context, _damageSystem, methodPath, visualPath, req);
        }

        public void SetMoveInput(float x, float y)
        {
            if (Context == null)
            {
                return;
            }
            Context.Input.MoveX = x;
            Context.Input.MoveY = y;
        }

        public bool AutoPlay => Context != null && Context.DungeonRun != null && Context.DungeonRun.Auto;

        public void SetAutoPlay(bool on)
        {
            if (Context == null || Context.DungeonRun == null)
            {
                return;
            }
            Context.DungeonRun.Auto = on;
            AutoPilot.Reset();
        }

        public void AddTouch(float x, float y)
        {
            if (Context == null)
            {
                return;
            }
            CombatFx.AddTouch(Context, x, y);
        }

        public void AddDragInput(float x, float y)
        {
            if (Context == null)
            {
                return;
            }
            Context.Input.DragX += x;
            Context.Input.DragY += y;
        }

        public void SetPaused(bool paused)
        {
            if (Context == null)
            {
                return;
            }
            Context.Run.Paused = paused;
            if (paused)
            {
                Context.Input.MoveX = 0f;
                Context.Input.MoveY = 0f;
                Context.Input.DragX = 0f;
                Context.Input.DragY = 0f;
            }
        }

        public void EndRun(bool cleared)
        {
            var context = Context;
            if (context == null || context.Over)
            {
                return;
            }
            context.Over = true;
            context.Run.Cleared = cleared;
            context.Run.EndDelay = 1.1f;
            LastRunCleared = cleared;
            if (cleared && context.Field.On && context.Chart.Keypoint.Phase == 0)
            {
                ChartStageExit.Begin(context);
            }

            if (context.Chart.On)
            {
                GameManager.Instance.ChartMgr.End();
            }
        }

        private static CurrencyType RunClawShard(CombatContext context)
        {
            return EconomyManager.StageClawShard(context.Field.Stage);
        }

        private static int PurifiedPercent(CombatContext context, bool win)
        {
            if (win || StagePurify.Active(context) == false)
            {
                return win ? 100 : 0;
            }
            return (int)Math.Floor((1d - StagePurify.Of(context)) * 100d);
        }

        public void FinishRun()
        {
            var context = Context;
            if (context == null)
            {
                return;
            }

            if (context.IsDungeonRun)
            {
                FinishDungeonRun(context);
                return;
            }

            var gm = GameManager.Instance;
            var mode = GameRoot.Instance.DifficultyDataContainer.Get(GetStageLevel(gm.DifficultyMgr.CurDifficulty));
            var goldMul = (float)((mode != null ? mode.GoldMultiplier : 1f) * DifficultyManager.EasyGold(gm.DifficultyMgr.CurDifficulty, _sortieStage));

            var win = context.Run.Cleared;
            var reward = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            var clearBonus = win
                ? Math.Round(((double)reward.ClearGoldBase + _sortieStage * reward.ClearGoldPerStage) * goldMul)
                : 0.0;
            var tier = GameRoot.Instance.PurifyScoreTierDataContainer.TierOf(context.Run.PurifyScoreRate);
            var rewardMultiplier = tier.RewardMultiplier;
            var earned = Math.Round((context.Run.Gold + clearBonus) * rewardMultiplier);
            var diamond = (int)Math.Round(context.Run.Diamond * (double)rewardMultiplier);
            var dragonClawShards = (int)Math.Round(context.Run.DragonClawShards * (double)rewardMultiplier);

            var result = new RunResult
            {
                ModeIndex = gm.DifficultyMgr.CurDifficulty,
                Stage = _sortieStage,
                Cleared = win,
                Purified = PurifiedPercent(context, win),
                Kills = context.Run.Kills,
                GoldRun = context.Run.Gold,
                DiamondRun = diamond,
                DragonClawShardRun = dragonClawShards,
                ClearBonus = clearBonus,
                Earned = earned,
                PurifyScore = context.Run.PurifyScore,
                PurifyScoreFull = context.Run.PurifyScoreFull,
                MaxCombo = context.Run.MaxCombo,
                MaxSweep = context.Run.MaxSweep,
                RewardMultiplier = rewardMultiplier,
                StageReward = new StageRewardResult(),
                DragonClawShardType = RunClawShard(context),
            };
            context.DamageLog.CollectRun(context, result.DamageList);
            if (win == false)
            {
                RunRecommend.Build(context.Field.Stage, result.RecommendedList);
            }
            gm.StageRewardMgr.Settle(gm.DifficultyMgr.CurDifficulty, _sortieStage, context.Run.ClearedWaves, win, result.StageReward);

            gm.EconomyMgr.AddGold(earned);
            gm.EconomyMgr.AddDiamond(diamond);
            gm.EconomyMgr.Add(result.DragonClawShardType, dragonClawShards);
            gm.WingMgr.SettleStage(win);

            if (win)
            {
                var difficultyMgr = gm.DifficultyMgr;
                var enhanceLocked = gm.UnlockMgr.IsUnlocked(SystemUnlockType.ElementEnhance) == false;
                difficultyMgr.RecordClear(_sortieStage);
                if (enhanceLocked && gm.UnlockMgr.IsUnlocked(SystemUnlockType.ElementEnhance))
                {
                    gm.StageRewardMgr.GrantEnhanceStart(context.PlayerState.Element, result.StageReward);
                }
                gm.SaveMgr.CommitRunTutorials();
                difficultyMgr.SetSelectedStage(Math.Min(difficultyMgr.GetStageBound(), _sortieStage + 1));
            }
            else
            {
                gm.DifficultyMgr.SetSelectedStage(_sortieStage);
            }

            RecordBestScore(gm, result);
            gm.MissionMgr.Record(MissionGoalType.MonsterKill, context.Run.Kills);
            gm.MissionMgr.Record(MissionGoalType.DivisionBossKill, context.Run.DivisionBossKills);
            gm.MissionMgr.Record(MissionGoalType.LegionBossKill, context.Run.LegionBossKills);
            gm.SaveMgr.Save();
            LastResult = result;
            ReleaseElpis();
            GameEvents.RaiseCurrencyChanged();
        }

        public bool CanCastElpisUltimate()
        {
            var combatContext = Context;
            if (combatContext == null || combatContext.Over || combatContext.Run.Paused || combatContext.Augment.Downed
                || _elpis == null || _elpis.Equipped == null)
            {
                return false;
            }
            return ElpisUltimate.HasTarget(combatContext, _elpis.Equipped.UltimateType);
        }

        public bool TryCastElpisUltimate()
        {
            if (CanCastElpisUltimate() == false)
            {
                return false;
            }
            var cast = _elpis.TryCast();
            if (cast && CombatTutorials.IsGuideStage(Context) && Context.Chart.FinalNode && Context.Chart.GuideSweepT <= 0f)
            {
                Context.Chart.GuideSweepT = GameRoot.Instance.StageConfigDataContainer.Data.GuideFinalSweepSeconds;
            }
            return cast;
        }

        protected override void OnDispose()
        {
            ExitCombat();
        }

        private void FinishDungeonRun(CombatContext context)
        {
            var gm = GameManager.Instance;
            var win = context.Run.Cleared;
            var dungeon = gm.DungeonMgr.FinishChallenge(context.DungeonRun);

            var result = new RunResult
            {
                ModeIndex = gm.DifficultyMgr.IndexOf(StageLevelType.Easy),
                Stage = _sortieStage,
                Cleared = win,
                Kills = context.Run.Kills,
                DragonClawShardType = RunClawShard(context),
                Dungeon = dungeon,
            };

            gm.WingMgr.SettleDungeon();
            gm.SaveMgr.Save();
            LastResult = result;
            ReleaseElpis();
            GameEvents.RaiseCurrencyChanged();
        }

        private void HandlePlayerDead()
        {
            EndRun(false);
        }

        public bool DiamondRevive()
        {
            if (Context == null || CombatRevive.CanDiamondRevive(Context) == false)
            {
                return false;
            }
            var cost = GameRoot.Instance.ReviveConfigDataContainer.Data.DiamondReviveCost;
            if (GameManager.Instance.EconomyMgr.TrySpendDiamond(cost) == false)
            {
                return false;
            }
            CombatRevive.DiamondRevive(Context);
            return true;
        }

        public void AdRevive()
        {
            CombatRevive.AdRevive(Context);
        }

        public void GiveUpRevive()
        {
            var augment = Context.Augment;
            augment.Downed = false;
            augment.RevivePrompt = false;
            HandlePlayerDead();
        }

        private static void RecordBestScore(GameManager gm, RunResult result)
        {
            var save = gm.SaveMgr.Data;
            if (result.PurifyScore > save.BestScore)
            {
                save.BestScore = result.PurifyScore;
            }
        }

        private void UpdateChartTimers(float dt)
        {
            var chart = Context.Chart;
            if (chart.On == false)
            {
                return;
            }

            ChartNodeRunner.TickStage(Context, dt);

            if (chart.StageCleared && Context.Augment.Downed == false && Context.Over == false)
            {
                chart.StageCleared = false;
                if (ChartKeypoint.TryBegin(Context))
                {
                    return;
                }
                if (GameRoot.Instance.StageConfigDataContainer.Data.AutoNextStage != 0)
                {
                    Log.Error("[항로] AutoNextStage 무한 연속 경로는 아직 이관되지 않았다 — 정산으로 끝낸다");
                }
                EndRun(true);
            }
        }

        private bool AnyEliteAlive(Enemy except)
        {
            var list = Context.EnemyList;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i] != except && list[i].Elite != null && list[i].Dead == false && list[i].Hp > 0f)
                {
                    return true;
                }
            }
            return false;
        }

        private void HandleEnemyKilled(Enemy enemy)
        {
            // 보급 상자는 증강만 준다. 경험치와 드랍이 없다
            if (SupplySlimes.Is(enemy))
            {
                return;
            }

            if (Context.Sandbox == false)
            {
                CombatAugments.GainExperience(Context, enemy);
                Context.Run.DivisionBossKills += enemy.Elite != null ? 1 : 0;
                if (enemy.Elite != null && AnyEliteAlive(enemy) == false)
                {
                    Context.Run.DivisionNodesCleared++;
                }
                Context.Run.LegionBossKills += enemy.LegionBoss != null ? 1 : 0;
                CoreSetEffects.OnBossKilled(Context, enemy);
            }

            if (Context == null || Context.Chart.On == false)
            {
                return;
            }

            FieldPickups.DropCoins(Context, enemy);
        }

        private bool IsElpisInvulnerable()
        {
            return Context.Sandbox || (_elpis != null && _elpis.Run.IsInvulnerable);
        }

        private float ElpisWeaponMultiplier()
        {
            return _elpis != null ? _elpis.Run.WeaponMultiplier : 1f;
        }

        private void HandleElpisUltimate(ElpisData elpis, float power)
        {
            if (_elpis == null)
            {
                return;
            }
            ElpisUltimate.Execute(Context, _damageSystem, _elpis.Run, elpis,
                power * (1f + CombatAugmentStats.Value(Context, AugmentKindType.UltimatePower, AugmentValueType.DamageBonus)));
            var clones = Context.Augment.Skills.CloneList;
            for(int i = 0; i < clones.Count; ++i)
            {
                var mimic = clones[i].Shot.Skill.Module(SkillTriggerType.Ultimate, SkillModuleType.MimicUltimate);
                if (mimic != null)
                {
                    ElpisUltimate.Mimic(Context, _damageSystem, _elpis.Run, mimic.Values.Get(AugmentValueType.Amount),
                        clones[i].X, clones[i].Y);
                }
            }
        }

        private void ReleaseElpis()
        {
            if (_elpis == null)
            {
                return;
            }
            _elpis.OnUltimateExecute -= HandleElpisUltimate;
            _elpis.EndRun();
            _elpis = null;
        }

        private StageLevelType GetStageLevel(int difficultyIndex)
        {
            return GameRoot.Instance.DifficultyDataContainer.AllValueList[difficultyIndex].StageLevelType;
        }

        private void UpdateCombat(float dt)
        {
            if (Context.Field.HitStopT > 0f)
            {
                Context.Field.HitStopT -= dt;
                return;
            }
            if (_elpis != null)
            {
                _elpis.TickRun(dt);
            }

            CombatFx.Tick(Context, dt);
            if (_elpis != null)
            {
                ElpisUltimate.TickActive(Context, _damageSystem, _elpis.Run, dt);
            }
            DivisionBossDeath.Advance(Context, dt);
            CombatSceneFx.Tick(Context, dt);
            ElpisUltimateBabyDragons.Tick(Context, dt);

            if (Context.Over == false)
            {
                UpdateRunTimer(dt);
                if (Context.Field.On)
                {
                    VerticalMeteor.Tick(Context, _damageSystem, dt);
                    FieldTerrain.RefreshNear(Context);
                    FieldTerrain.ChainTick(Context, _damageSystem, dt);
                    VerticalMeteor.PlayerHit(Context, _damageSystem, dt);
                }
                if (DungeonChallenge.Active(Context))
                {
                    DungeonChallenge.Tick(Context, _enemySpawner, _damageSystem, dt);
                    if (Context.DungeonRun.Finish && Context.Over == false)
                    {
                        EndRun(true);
                    }
                }
                else if (Context.Sandbox == false)
                {
                    FieldDirector.Tick(Context, _enemySpawner, _damageSystem, dt);
                    UpdateChartTimers(dt);
                }
                else if (Context.Field.BossFinal.On)
                {
                    VerticalBossFinal.Tick(Context, _enemySpawner, _damageSystem, dt);
                    if (Context.Field.BossFinal.Done)
                    {
                        Context.Field.BossFinal.Clear();
                    }
                }
                DivisionBossBeams.Tick(Context, _damageSystem, dt);
                DivisionBossTelegraphs.Tick(Context, dt);
                BossPresence.TickDeath(Context, dt);
                EnemyBulletV2.Tick(Context, dt);
                KamikazeEnemies.Tick(Context, _damageSystem, dt);
                DamageTexts.Tick(Context, dt);
                ElpisShouts.Tick(Context, dt);
                CombatBanter.Tick(Context, dt);
                CombatTutorials.TickArrive(Context, dt);
                CombatTutorials.TickFirstSeen(Context, dt);
                if (Context.Field.On)
                {
                    FieldPickups.Tick(Context, _damageSystem, dt);
                    if (Context.Field.ReviveInvulnT > 0f)
                    {
                        Context.Field.ReviveInvulnT -= dt;
                    }
                    if (Context.Field.ReviveGuardT > 0f)
                    {
                        Context.Field.ReviveGuardT -= dt;
                    }
                }
                Context.PlayerState.TickBeam(dt);
                if (Context.Augment.Downed == false && Context.Chart.Keypoint.Locked == false)
                {
                    UpdatePlayerMove(dt);
                }
                if (Context.Field.On)
                {
                    if (Context.Field.IntroT <= 0f)
                    {
                        FieldWorld.CamTick(Context, dt);
                    }
                }
                if (Context.Augment.Downed == false)
                {
                    UpdatePlayerAim();
                }
                CombatSquad.Tick(Context, dt);
                SubAugments.Tick(Context, dt);
                if ((Context.Sandbox == false || Context.SandboxBasicAttack) && Context.Augment.Downed == false && InIntro() == false && Context.Chart.Keypoint.Locked == false)
                {
                    UpdatePlayerFire(dt);
                }
            }

            CombatRevive.Tick(Context, dt);
            if (Context.Augment.Downed == false)
            {
                UpdateWeapons(dt);
            }

            if (VertFormation.Enabled(Context))
            {
                VertFormation.Tick(Context, dt);
            }
            UpdateEnemies(dt);
            UpdateFoeShots(dt);
            EnemyShotBehaviors.Advance(Context, dt, _damageSystem);
            UpdateProjectiles(dt);

            UpdateRunEnd(dt);
        }

        private void UpdateRunTimer(float dt)
        {
            Context.Time += dt;
            Context.Run.Elapsed += dt;
        }

        private void UpdatePlayerMove(float dt)
        {
            var combatConfigData = GameRoot.Instance.CombatConfigDataContainer.Data;
            var minVelocityDt = GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.MinVelocityDeltaTime);
            var playerState = Context.PlayerState;
            var prevX = playerState.X;
            var prevY = playerState.Y;

            if (Context.Field.On && ChartStageEntry.Tick(Context, dt))
            {
                Context.Input.DragX = 0f;
                Context.Input.DragY = 0f;
                var introSpan = Math.Max(dt, minVelocityDt);
                playerState.Vx = (playerState.X - prevX) / introSpan;
                playerState.Vy = (playerState.Y - prevY) / introSpan;
                return;
            }

            var mvx = Context.Input.MoveX;
            var mvy = Context.Input.MoveY;
            if (Context.DungeonRun != null && Context.DungeonRun.Auto)
            {
                AutoPilot.Steer(Context, (float)(Context.Stats.MoveSpeed * GameRoot.Instance.ElpisConfigDataContainer.Data.ElpisMoveSpeedMultiplier), out mvx, out mvy);
            }
            var magSq = mvx * mvx + mvy * mvy;
            if (magSq > GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.MoveDeadzoneSquared))
            {
                if (magSq > 1f)
                {
                    var mag = (float)Math.Sqrt(magSq);
                    mvx /= mag;
                    mvy /= mag;
                }

                var moveSpeed = Context.Stats.MoveSpeed;
                if (Context.Chart.On)
                {
                    moveSpeed *= GameRoot.Instance.ElpisConfigDataContainer.Data.ElpisMoveSpeedMultiplier;
                }
                moveSpeed *= playerState.MoveScale;
                playerState.X += (float)(mvx * moveSpeed * dt);
                playerState.Y += (float)(mvy * moveSpeed * dt);
                var dirMag = (float)Math.Sqrt(mvx * mvx + mvy * mvy);
                Context.Field.DirX = mvx / dirMag;
                Context.Field.DirY = mvy / dirMag;
            }

            var dragX = Context.Input.DragX * combatConfigData.DragMoveMultiplierX;
            var dragY = Context.Input.DragY;
            Context.Input.DragX = 0f;
            Context.Input.DragY = 0f;
            var dragMag = (float)Math.Sqrt(dragX * dragX + dragY * dragY);
            if (dragMag > 0f)
            {
                playerState.X += dragX * playerState.MoveScale;
                playerState.Y += dragY * playerState.MoveScale;
                Context.Field.DirX = dragX / dragMag;
                Context.Field.DirY = dragY / dragMag;
            }

            if (Context.Field.On == false)
            {
                var edgeMargin = combatConfigData.PlayerEdgeMargin;
                playerState.X = Clamp(playerState.X, edgeMargin, CombatContext.ViewW - edgeMargin);
                playerState.Y = Clamp(playerState.Y, edgeMargin, CombatContext.ViewH - edgeMargin);
            }
            else
            {
                var pushX = playerState.X;
                var pushY = playerState.Y;
                FieldTerrain.Push(Context, ref pushX, ref pushY, CombatCollision.ElpisRadius(Context));
                playerState.X = pushX;
                playerState.Y = pushY;
                if (Context.Field.BossCamActive && Context.Field.IntroT <= 0f)
                {
                    var halfX = FieldWorld.PlayerReach;
                    playerState.X = Clamp(playerState.X,
                        Context.Field.BossCamX - halfX,
                        Context.Field.BossCamX + halfX);
                    playerState.Y = Clamp(playerState.Y,
                        Context.Field.BossCamY - CombatContext.ViewH / 2f + BossArenaMargin,
                        Context.Field.BossCamY + CombatContext.ViewH / 2f - BossArenaMargin);
                }
            }

            Context.Run.Travel += Math.Abs(playerState.X - prevX) + Math.Abs(playerState.Y - prevY);
            var span = Math.Max(dt, minVelocityDt);
            playerState.Vx = (playerState.X - prevX) / span;
            playerState.Vy = (playerState.Y - prevY) / span;

            var bankSpeed = Context.Stats.MoveSpeed;
            if (Context.Chart.On)
            {
                bankSpeed *= GameRoot.Instance.ElpisConfigDataContainer.Data.ElpisMoveSpeedMultiplier;
            }
            TickBank(ref playerState.Bank, ref playerState.BankLastX, ref playerState.BankHasLastX,
                playerState.X, dt,
                Math.Max(GameRoot.Instance.CombatMotionStyleDataContainer.Data.BankSpeedFloorElpis, (float)bankSpeed),
                GameRoot.Instance.CombatMotionStyleDataContainer.Data.BankFollowRateElpis, GameRoot.Instance.CombatMotionStyleDataContainer.Data.BankTeleportGuardFraction);
        }

        private static void TickBank(ref float bank, ref float lastX, ref bool hasLastX,
            float x, float dt, float speedFloor, float followRate, float teleportGuardFraction)
        {
            var previousX = hasLastX ? lastX : x;
            lastX = x;
            hasLastX = true;
            var moved = x - previousX;
            var velocity = 0f;
            if (Math.Abs(moved) <= CombatContext.ViewW * teleportGuardFraction && dt > 0f)
            {
                velocity = moved / dt;
            }
            var goal = velocity / (speedFloor > 0f ? speedFloor : 1f);
            if (goal > 1f)
            {
                goal = 1f;
            }
            else if (goal < -1f)
            {
                goal = -1f;
            }
            var step = followRate * dt;
            bank += (goal - bank) * (step > 1f ? 1f : step);
        }

        private void UpdatePlayerAim()
        {
            var playerState = Context.PlayerState;
            var combatConfigData = GameRoot.Instance.CombatConfigDataContainer.Data;

            playerState.Angle = LerpAngle(playerState.Angle,
                -(float)(Math.PI / 2.0), combatConfigData.VerticalAimLerp);
        }

        private struct CloneEcho
        {
            public SkillClone Clone;
            public ElpisAttackData Attack;
            public int Step;
            public WeaponFireRequest Request;
            public float Delay;
        }

        private readonly List<CloneEcho> _cloneEchoList = new List<CloneEcho>(8);

        private void TickCloneEchoes(float dt)
        {
            var clones = Context.Augment.Skills.CloneList;
            for(int i = _cloneEchoList.Count - 1; i >= 0; --i)
            {
                var echo = _cloneEchoList[i];
                echo.Delay -= dt;
                if (echo.Delay > 0f)
                {
                    _cloneEchoList[i] = echo;
                    continue;
                }
                _cloneEchoList.RemoveAt(i);
                if (clones.Contains(echo.Clone) && Context.Over == false)
                {
                    FireClone(Context, echo.Attack, echo.Step, echo.Request, echo.Clone, true);
                }
            }
        }

        private void UpdatePlayerFire(float dt)
        {
            var statSnapShot = Context.Stats;
            TickCloneEchoes(dt);

            var cooldowns = Context.Cooldowns;
            if (cooldowns.FireBurstLeft > 0)
            {
                cooldowns.FireBurstTimer -= dt * Context.PlayerState.ActionScale;
                if (cooldowns.FireBurstTimer <= 0f)
                {
                    cooldowns.FireBurstLeft--;
                    cooldowns.FireBurstIndex++;
                    cooldowns.FireBurstTimer += ElpisAttack.Of(Context).BurstGap;
                    Fire();
                }
            }

            cooldowns.Fire -= dt * (1f + DragonForce.Haste(Context) / (float)(1.0 + statSnapShot.AttackSpeed))
                * Context.PlayerState.ActionScale;
            var attackNow = ElpisAttack.Of(Context);
            if (cooldowns.Fire <= 0f && attackNow.ProjectileType == ProjectileType.Melee
                && ElpisShots.MeleeHas(Context, attackNow, Context.PlayerState.X, Context.PlayerState.Y) == false)
            {
                cooldowns.Fire = 0f;
            }
            else if (cooldowns.Fire <= 0f)
            {
                cooldowns.Fire += (float)statSnapShot.FireCooldown;
                cooldowns.FireBurstIndex = 0;
                Fire();
                var attack = attackNow;
                cooldowns.FireBurstLeft = ElpisAttack.BurstOf(attack, ElpisAttack.Step(Context)) - 1;
                cooldowns.FireBurstTimer = attack.BurstGap;
            }
            TickSubs(dt);

        }

        private bool InIntro()
        {
            return Context.Field.On && Context.Field.IntroT > 0f;
        }

        private void UpdateWeapons(float dt)
        {
            CombatHit.TickBurn(Context, _damageSystem, dt);
            Bombs.Tick(Context, _damageSystem, dt);
            CombatGraze.Tick(Context, _damageSystem);
            if (InIntro() || Context.Chart.Keypoint.Locked)
            {
                return;
            }
            WeaponMethods.Tick(Context, _damageSystem, dt);
            CombatSkills.Tick(Context, _damageSystem, dt);
            SkillFields.Tick(Context, _damageSystem, dt);
            CoreSetEffects.Tick(Context, dt);
        }

        private void UpdateRunEnd(float dt)
        {
            ChartKeypoint.Tick(Context, this, dt);
            if (Context.Over == false)
            {
                if (Context.Time >= Context.Run.Duration && Context.PlayerState.Hp > 0f)
                {
                    EndRun(true);
                }
                else if (CombatIdle.Lost(Context))
                {
                    EndRun(false);
                }

                if (Context.Over == false)
                {
                    return;
                }
            }

            ChartStageExit.Tick(Context, _damageSystem, dt);
            Context.Run.EndDelay -= dt;
            if (Context.Run.EndDelay > 0f || Context.Run.Finished)
            {
                return;
            }

            Context.Run.Finished = true;

            FinishRun();
        }

        private void UpdateEnemies(float dt)
        {
            var context = Context;
            var p = context.PlayerState;
            var root = GameRoot.Instance;
            _hash.Build(context.EnemyList);

            for(int i = context.EnemyList.Count - 1; i >= 0; --i)
            {
                if (i >= context.EnemyList.Count)
                {
                    continue;
                }
                var e = context.EnemyList[i];

                e.Speed = e.BaseSpeed;

                if (e.SlowT > 0f)
                {
                    e.SlowT -= dt;
                    e.Speed *= e.SlowFactor;
                }

                var dx = p.X - e.X;
                var dy = p.Y - e.Y;
                var d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= 0f)
                {
                    d = 1f;
                }
                if (e.LaserFreezeT <= 0f)
                {
                    e.Angle = (float)Math.Atan2(dy, dx);
                }
                e.Facing = AimAngle(e, e.Attack, dx, dy, p);
                EnemyColorTraits.TankClock(context, e);
                EnemyColorTraits.Kick(e, dt);

                TickBank(ref e.Bank, ref e.BankLastX, ref e.BankHasLastX, e.X, dt,
                    Math.Max(GameRoot.Instance.CombatMotionStyleDataContainer.Data.BankSpeedFloorEnemy,
                        e.Speed > 0f ? e.Speed : e.BaseSpeed),
                    GameRoot.Instance.CombatMotionStyleDataContainer.Data.BankFollowRateEnemy, GameRoot.Instance.CombatMotionStyleDataContainer.Data.BankTeleportGuardFraction);

                if (context.Over)
                {
                    continue;
                }

                var field = context.Field;
                if (e.StunT > 0f)
                {
                    e.StunT -= dt;
                    if (e.Frosted)
                    {
                        TouchElpis(e);
                    }
                    continue;
                }

                if (e.BindT > 0f)
                {
                    e.BindT -= dt;
                }
                else if (e.LaserFreezeT > 0f)
                {
                    if (e.LaserFreezeT > 0f)
                    {
                        e.LaserFreezeT -= dt;
                    }
                }
                else if (e.Stationary)
                {
                    e.Facing = e.Shoot ? e.Facing : DownAngle;
                }
                else if (e.Type == EnemyType.Bomber && e.WaveMob)
                {
                    Bombs.StandWaveBomber(context, e, dt);
                }
                else if (e.Stream)
                {
                    e.StreamT -= dt;
                    e.X += e.StreamVx * dt;
                    e.Y += e.StreamVy * dt;
                    e.Angle = (float)Math.Atan2(e.StreamVy, e.StreamVx);
                    if (e.StreamT <= 0f)
                    {
                        e.Stream = false;
                    }
                }
                else if (e.MoveType == EnemyMoveType.Wander)
                {
                    e.Facing = DownAngle;
                    if (SupplySlimes.Move(context, e, dt) == false)
                    {
                        context.DespawnEnemyAt(i);
                        continue;
                    }
                }
                else if (VertFormation.Handles(context, e))
                {
                    VertFormation.MoveOne(context, e, e.SlowT > 0f ? dt * e.SlowFactor : dt);
                }
                else if (field.On && e.Shoot && e.Type != EnemyType.Boss)
                {
                    var ranged = GameRoot.Instance.CombatFieldConfigDataContainer.Data;
                    var keep = ranged.GunnerKeepDistance;
                    var band = ranged.GunnerBand;
                    if (d < keep - band)
                    {
                        e.X -= dx / d * e.Speed * 0.55f * dt;
                        e.Y -= dy / d * e.Speed * 0.55f * dt;
                    }
                    else if (d < keep + band)
                    {
                        var strafe = e.Id % 2 == 1 ? 1f : -1f;
                        e.X += -dy / d * e.Speed * 0.4f * strafe * dt;
                        e.Y += dx / d * e.Speed * 0.4f * strafe * dt;
                    }
                    else
                    {
                        e.X += dx / d * e.Speed * dt;
                        e.Y += dy / d * e.Speed * dt;
                    }
                }
                else
                {
                    e.X += dx / d * e.Speed * dt;
                    e.Y += dy / d * e.Speed * dt;
                }

                if (e.Stream == false && e.LaserFreezeT <= 0f
                    && e.MoveType != EnemyMoveType.Wander)
                {
                    var separation = field.On ? GameRoot.Instance.CombatFieldConfigDataContainer.Data.Separation : 30f;
                    var neighbors = _hash.Query(e.X, e.Y, e.R + 56f);
                    for(int j = 0; j < neighbors.Count; ++j)
                    {
                        var o = neighbors[j];
                        if (o == e || o.Dead)
                        {
                            continue;
                        }
                        var ox = e.X - o.X;
                        var oy = e.Y - o.Y;
                        var min = e.R + o.R;
                        var d2 = ox * ox + oy * oy;
                        if (d2 > 0f && d2 < min * min)
                        {
                            var od = (float)Math.Sqrt(d2);
                            var f = (min - od) / min * separation * dt;
                            e.X += ox / od * f;
                            e.Y += oy / od * f;
                        }
                    }
                }

                if (e.Shoot && CanFire(e, d) && ElpisUltimate.AttackHeld(context, e) == false)
                {
                    var scale = SkillStatus.AttackSpeedScale(e);
                    if (e.BurstLeft > 0)
                    {
                        e.BurstGapT -= dt * scale;
                        if (e.BurstGapT <= 0f)
                        {
                            e.BurstLeft--;
                            e.BurstGapT = Math.Max(ShotSpacingSeconds(), GameRoot.Instance.GunnerBehaviorDataContainer.Of(e.Behavior).ShotIntervalSeconds);
                            FireVolleyShot(e, e.BurstAim);
                        }
                    }
                    e.FireCooldown -= dt * scale;
                    if (e.FireCooldown <= 0f)
                    {
                        e.ShotCount++;
                        if (e.WaveMob && e.BehaviorOn && MobRoster.Gunner(e.Type) && e.Elite == null)
                        {
                            e.FireCooldown = Math.Max(ShotSpacingSeconds(), GameRoot.Instance.GunnerBehaviorDataContainer.Of(e.Behavior).VolleyIntervalSeconds);
                            FireGunnerVolley(e, dx, dy, d);
                        }
                        else
                        {
                            e.FireCooldown = NextFireCooldown(e);
                            FireFoeShot(e, dx, dy, d);
                        }
                    }
                }
                else
                {
                    e.BurstLeft = 0;
                }

                if (e.LegionBoss != null)
                {
                    LegionBossCombat.Tick(context, e, _damageSystem, dt * SkillStatus.AttackSpeedScale(e));
                }
                if (e.Elite != null)
                {
                    Elites.Tick(context, e, _damageSystem, dt * SkillStatus.AttackSpeedScale(e));
                }

                TouchElpis(e);
            }
        }

        private void TouchElpis(Enemy e)
        {
            var context = Context;
            var p = context.PlayerState;
            if (SupplySlimes.Is(e) || EnemyHitShapes.Hits(e, p.X, p.Y, CombatCollision.ElpisRadius(context)) == false)
            {
                return;
            }
            if (_damageSystem.ElpisHittable() == false)
            {
                return;
            }
            if (Bombs.Is(e))
            {
                Bombs.Touch(context, _damageSystem, e);
                return;
            }
            _damageSystem.HitPlayer(PlayerHitType.Body, false, SkillStatus.AttackScale(e), LegionBossCombat.BodyScale(e));
            if (e.BreakOnContact)
            {
                _damageSystem.BreakEnemy(e);
            }
        }

        private const float DegToRad = (float)(Math.PI / 180.0);
        private const float DownAngle = (float)(Math.PI * 0.5);

        private bool CanFire(Enemy e, float d)
        {
            var context = Context;
            var barrage = GameRoot.Instance.EnemyConfigDataContainer.Data;
            var viewH = CombatContext.ViewH;
            var camY = context.Field.BossCamY;
            if (e.Y > viewH * barrage.BarrageFireTopFraction + camY)
            {
                return false;
            }
            return e.Y >= camY - viewH * 0.5f + barrage.BarrageFireBottomMargin;
        }

        private void FireFoeShot(Enemy e, float dx, float dy, float d)
        {
            var context = Context;
            var p = context.PlayerState;
            var barrage = GameRoot.Instance.EnemyConfigDataContainer.Data;
            var attack = e.Attack;

            var aim = AimAngle(e, attack, dx, dy, p);
            var v2 = EnemyBulletV2.IsV2(e);

            if (v2)
            {
                var ready = EnemyBulletV2.IsSpecialOpen(context) ? EnemyBulletV2.Ready(e) : null;
                if (ready != null)
                {
                    EnemyBulletV2.Arm(e, ready);
                    EnemyBulletV2.Fire(context, e, aim, ready);
                    return;
                }
                FireGradeShot(e, aim);
                return;
            }

            var speed = barrage.BarrageBulletSpeed * EnemyBulletV2.SlowOf(e);
            var radius = barrage.BarrageBulletRadius;
            if (e.Type == EnemyType.LegionBoss)
            {
                radius = barrage.BarrageEliteBulletRadius;
            }
            var sharp = attack != null && attack.ShotStyleType == EnemyShotStyleType.Sharp;
            var heavy = e.Type == EnemyType.Boss || (attack != null && attack.ShotStyleType == EnemyShotStyleType.Heavy);
            if (sharp)
            {
                speed *= barrage.BarrageSniperSpeedMultiplier;
            }
            var life = barrage.BarrageBulletLifeSeconds;
            var shots = attack != null ? Math.Max(1, attack.ShotCount) : 1;
            if (shots == 1)
            {
                AddFoeShot(e, aim, speed, radius, life, sharp, heavy);
                return;
            }

            var spread = attack.SpreadAngle * DegToRad;
            var step = spread / (shots - 1);
            var start = aim - spread * 0.5f;
            for(int i = 0; i < shots; ++i)
            {
                var offset = Math.Abs(i - (shots - 1) * 0.5f) / ((shots - 1) * 0.5f);
                AddFoeShot(e, start + step * i, speed, radius, life, sharp, heavy);
            }
        }

        private void FireGunnerVolley(Enemy e, float dx, float dy, float d)
        {
            var behavior = GameRoot.Instance.GunnerBehaviorDataContainer.Of(e.Behavior);
            var aim = AimAngle(e, e.Attack, dx, dy, Context.PlayerState);
            if (behavior.BounceCount > 0)
            {
                aim = WallAimAngle(e, Context.PlayerState);
            }
            var count = Math.Max(1, behavior.ShotCount);
            if (behavior.SpreadDegrees > 0f && count > 1)
            {
                var step = behavior.SpreadDegrees * DegToRad / (count - 1);
                for(int i = 0; i < count; ++i)
                {
                    FireVolleyShot(e, aim + (i - (count - 1) * 0.5f) * step);
                }
                return;
            }
            FireVolleyShot(e, aim, behavior.BounceCount);
            e.BurstLeft = count - 1;
            e.BurstAim = aim;
            e.BurstGapT = Math.Max(ShotSpacingSeconds(), behavior.ShotIntervalSeconds);
        }

        private float WallAimAngle(Enemy e, PlayerState p)
        {
            var left = Context.Field.CamX - CombatContext.VisibleWidth * 0.5f;
            var right = Context.Field.CamX + CombatContext.VisibleWidth * 0.5f;
            var wall = p.X - left < right - p.X ? left : right;
            return (float)Math.Atan2(p.Y - e.Y, 2f * wall - p.X - e.X);
        }

        private void FireVolleyShot(Enemy e, float angle, int bounces = 0)
        {
            var list = Context.EnemyShotList;
            var before = list.Count;
            if (EnemyBulletV2.IsV2(e))
            {
                FireGradeShot(e, angle);
            }
            else
            {
                var barrage = GameRoot.Instance.EnemyConfigDataContainer.Data;
                AddFoeShot(e, angle, barrage.BarrageBulletSpeed * EnemyBulletV2.SlowOf(e), barrage.BarrageBulletRadius,
                    barrage.BarrageBulletLifeSeconds, false, false);
            }
            if (bounces > 0 && list.Count > before)
            {
                list[list.Count - 1].Bounces = bounces;
            }
        }

        private void FireGradeShot(Enemy e, float aim)
        {
            var context = Context;
            if (context.EnemyShotList.Count > CombatContext.EnemyShotCap)
            {
                return;
            }
            var config = GameRoot.Instance.EnemyConfigDataContainer.Data;
            var grade = EnemyBulletV2.SpiritGradeData(e);
            var angle = aim;
            var speed = EnemyBulletV2.ShotSpeed(context, e);
            var radius = config.BulletNormalRadius * config.BulletSizeMultiplier;
            var shot = context.Pools.EnemyShots.Get();
            shot.DamageScale = SkillStatus.ShotScale(e);
            shot.X = e.X + (float)Math.Cos(angle) * (e.R + 3f);
            shot.Y = e.Y + (float)Math.Sin(angle) * (e.R + 3f);
            shot.Vx = (float)Math.Cos(angle) * speed;
            shot.Vy = (float)Math.Sin(angle) * speed;
            shot.Life = config.BulletNormalLifeSeconds;
            shot.R = radius;
            shot.FromBoss = e.Rank != EnemyRankType.Normal;
            EnemyShotSprites.Apply(shot, grade.NormalSpriteType);
            context.AddEnemyShot(shot);
        }

        private float AimAngle(Enemy e, DataLoader.EnemyAttackData attack, float dx, float dy, PlayerState p)
        {
            if (attack != null && attack.AimType == EnemyAimType.PlayerLead && attack.LeadSeconds > 0f)
            {
                var lead = attack.LeadSeconds;
                return (float)Math.Atan2(p.Y + p.Vy * lead - e.Y, p.X + p.Vx * lead - e.X);
            }
            if (attack != null && attack.AimType == EnemyAimType.Down)
            {
                return DownAngle;
            }
            if (attack != null && attack.AimType == EnemyAimType.Away)
            {
                return (float)Math.Atan2(-dy, -dx);
            }
            if (attack != null && attack.AimType == EnemyAimType.Player)
            {
                return (float)Math.Atan2(dy, dx);
            }
            return DownAngle;
        }

        private float NextFireCooldown(Enemy e)
        {
            var span = (float)Utility.RandomUtil.Range(e.Attack.FireIntervalMin, e.Attack.FireIntervalMax);
            var stageRate = (1f + GameRoot.Instance.StageScalingConfigDataContainer.Data.ScaleFireRatePerStage
                * Math.Max(0, Context.Field.Stage - 1)) * Context.EnemyRules.DifficultyFireRateMul;
            var waveRate = e.WaveMob && MobRoster.Gunner(e.Type) ? Context.Chart.AttackMultiplier : 1f;
            return Math.Max(ShotSpacingSeconds(), span / (stageRate * waveRate));
        }

        private float ShotSpacingSeconds()
        {
            var config = GameRoot.Instance.EnemyConfigDataContainer.Data;
            var diameter = config.BulletNormalRadius * config.BulletSizeMultiplier * 2f;
            var speed = config.BulletSpeed * Context.EnemyRules.ShotSpeedMul;
            return Math.Max(config.ShotSpacingMinSeconds, speed > 0f ? diameter * config.ShotSpacingDiameterMultiplier / speed : 0f);
        }

        private void AddFoeShot(Enemy e, float angle, float speed, float radius, float life, bool sharp, bool heavy)
        {
            var context = Context;
            if (context.EnemyShotList.Count > CombatContext.EnemyShotCap)
            {
                return;
            }
            {
                var _p1 = context.Pools.EnemyShots.Get();
                _p1.DamageScale = SkillStatus.ShotScale(e);
                _p1.X = e.X + (float)Math.Cos(angle) * (e.R + 3f);
                _p1.Y = e.Y + (float)Math.Sin(angle) * (e.R + 3f);
                _p1.Vx = (float)Math.Cos(angle) * speed;
                _p1.Vy = (float)Math.Sin(angle) * speed;
                _p1.Life = life;
                _p1.R = radius;
                _p1.Sniper = sharp;
                _p1.Boss = heavy;
                _p1.FromBoss = e.Rank != EnemyRankType.Normal;
                EnemyShotSprites.Apply(_p1, EnemyShotSprites.Foe(e));
                context.AddEnemyShot(_p1);
            }
        }

        private static void AdvanceSpiral(Projectile pr, float dt)
        {
            pr.Age += dt;
            var angle = pr.BaseAngle + pr.Turn * pr.Age;
            var reach = pr.Speed * pr.Age;
            var x = pr.OriginX + (float)Math.Cos(angle) * reach;
            var y = pr.OriginY + (float)Math.Sin(angle) * reach;
            var dx = x - pr.X;
            var dy = y - pr.Y;
            pr.Traveled += (float)Math.Sqrt(dx * dx + dy * dy);
            if (dt > 0f)
            {
                pr.Vx = dx / dt;
                pr.Vy = dy / dt;
            }
            pr.X = x;
            pr.Y = y;
        }

        private const float UnspritedShotCullRadii = 4f;

        private const float StoppedShotSpeed = 1f;

        private static float ShotCullMargin(EnemyShot fs)
        {
            var data = EnemyShotSprites.Data(fs.Sprite);
            return (data != null ? fs.R * data.Scale * 0.5f : fs.R * UnspritedShotCullRadii)
                * GameRoot.Instance.CombatGlowStyleDataContainer.Data.ShotDrawScale(fs);
        }

        private static bool LifeEnds(EnemyShot fs)
        {
            return fs.FadeSeconds > 0f || fs.Vx * fs.Vx + fs.Vy * fs.Vy < StoppedShotSpeed * StoppedShotSpeed;
        }

        private void UpdateFoeShots(float dt)
        {
            var context = Context;
            var p = context.PlayerState;
            var elpisRadius = CombatCollision.ElpisRadius(context);
            var hittable = _damageSystem.ElpisHittable();
            var shotDt = dt * ElpisUltimate.ShotTimeScale();
            for(int i = 0; i < context.EnemyShotList.Count; ++i)
            {
                var fs = context.EnemyShotList[i];
                if (fs.Removed)
                {
                    continue;
                }

                MoveFoeShot(fs, p, shotDt);
                BounceFoeShot(fs);
                fs.Life -= shotDt;

                if (FieldWorld.OffVisible(context, fs.X, fs.Y, Math.Max(ShotCullMargin(fs), fs.Margin))
                    || (fs.Life <= 0f && LifeEnds(fs)))
                {
                    fs.Removed = true;
                    continue;
                }

                if (context.Field.On && context.Field.TerrainNearList.Count > 0
                    && FieldTerrain.BlockProjectile(context, fs.X, fs.Y, fs.R, 0f, true) != null)
                {
                    fs.Removed = true;
                    continue;
                }

                if (context.Over == false && hittable)
                {
                    if (fs.Hits(p.X, p.Y, elpisRadius))
                    {
                        _damageSystem.HitPlayerScaled(fs.DamageScale, fs.Boss || fs.Apostle);
                        fs.Removed = true;
                    }
                }
            }
            CompactFoeShots();
        }

        private void BounceFoeShot(EnemyShot fs)
        {
            if (fs.Bounces <= 0)
            {
                return;
            }
            var left = Context.Field.CamX - CombatContext.VisibleWidth * 0.5f;
            var right = Context.Field.CamX + CombatContext.VisibleWidth * 0.5f;
            if (fs.X < left || fs.X > right)
            {
                fs.X = fs.X < left ? 2f * left - fs.X : 2f * right - fs.X;
                fs.Vx = -fs.Vx;
                fs.Bounces--;
            }
        }

        private void MoveFoeShot(EnemyShot fs, PlayerState p, float dt)
        {
            if (fs.HomeT > 0f)
            {
                fs.HomeT = Math.Max(0f, fs.HomeT - dt);
            }
            if (fs.Homing && Context.Over == false && fs.HomeT != 0f)
            {
                var want = (float)Math.Atan2(p.Y - fs.Y, p.X - fs.X);
                var cur = (float)Math.Atan2(fs.Vy, fs.Vx);
                var da = WrapAngle(want - cur);
                var na = fs.HomeTurnRate > 0f
                    ? cur + Clamp(da, -fs.HomeTurnRate * dt, fs.HomeTurnRate * dt)
                    : cur + da * Clamp(fs.Turn * dt, 0f, 1f);
                var sp = (float)Math.Sqrt(fs.Vx * fs.Vx + fs.Vy * fs.Vy);
                if (sp <= 0f)
                {
                    sp = 240f;
                }
                fs.Vx = (float)Math.Cos(na) * sp;
                fs.Vy = (float)Math.Sin(na) * sp;
            }

            fs.Vy += fs.Gravity * dt;
            fs.X += fs.Vx * dt;
            fs.Y += fs.Vy * dt;
        }

        private static Projectile _trailProbe = new Projectile();

        private static void DrawTrail(CombatContext context, Projectile pr, float dt)
        {
            if (pr.TrailRibbonLength > 0f)
            {
                var span = pr.TrailRibbonLength;
                var probe = _trailProbe;
                probe.Motion = pr.Motion;
                probe.OriginX = pr.OriginX;
                probe.OriginY = pr.OriginY;
                probe.BaseAngle = pr.BaseAngle;
                probe.BaseRadius = pr.BaseRadius;
                probe.NoiseSeed = pr.NoiseSeed;

                var points = context.Fx.BoltScratchList;
                points.Clear();
                const int Segments = 10;
                for(int k = Segments; k >= 0; --k)
                {
                    var back = span * k / Segments;
                    var age = pr.Age - back;
                    if (age < 0f)
                    {
                        continue;
                    }
                    probe.Age = 0f;
                    AdvanceParametric(probe, age);
                    points.Add(new CombatSpinePoint { X = probe.X, Y = probe.Y });
                }
                if (points.Count >= 2)
                {
                    CombatFx.AddBeamSpine(context, points, points.Count,
                        pr.TrailRibbonWidth, dt * 1.2f,
                        pr.TrailHeadR, pr.TrailHeadG, pr.TrailHeadB, BeamVariantType.Laser);
                }
            }
        }

        private static void SteerHoming(CombatContext context, Projectile pr, float dt)
        {
            pr.Age += dt;
            if (pr.Accel != 0f)
            {
                pr.Speed += pr.Accel * dt;
            }

            var range = pr.Motion.HomingRange;
            var rangeSq = range > 0f ? range * range : float.MaxValue;
            var locked = pr.HomingTarget != null && HomingLost(context, pr.HomingTarget) == false && (pr.HitSet == null || pr.HitSet.Contains(pr.HomingTarget.Id) == false);
            Enemy best = locked ? pr.HomingTarget : null;
            var bestSq = rangeSq;
            for(int i = 0; locked == false && i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (HomingLost(context, e) || (pr.HitSet != null && pr.HitSet.Contains(e.Id)))
                {
                    continue;
                }
                var ex = e.X - pr.X;
                var ey = e.Y - pr.Y;
                var d = ex * ex + ey * ey;
                if (d < bestSq)
                {
                    bestSq = d;
                    best = e;
                }
            }

            if (locked == false)
            {
                pr.HomingTarget = best;
            }
            if (best != null)
            {
                var tx = best.X;
                var ty = best.Y;
                var lead = pr.Motion.HomingLeadSeconds;
                if (lead > 0f)
                {
                    tx += best.StreamVx * lead;
                    ty += best.StreamVy * lead;
                }

                var want = (float)Math.Atan2(ty - pr.Y, tx - pr.X);
                var turn = pr.Motion.HomingTurnRate * dt;
                pr.BaseAngle = WeaponCalculator.TurnToward(pr.BaseAngle, want,
                    WeaponCalculator.CloseTurn(turn, turn, pr.Speed * dt, best.X - pr.X, best.Y - pr.Y));
            }

            pr.Vx = (float)Math.Cos(pr.BaseAngle) * pr.Speed;
            pr.Vy = (float)Math.Sin(pr.BaseAngle) * pr.Speed;
        }

        private static void SteerSeek(CombatContext context, Projectile pr, float dt)
        {
            var speed = (float)Math.Sqrt(pr.Vx * pr.Vx + pr.Vy * pr.Vy);
            if (speed <= 0f)
            {
                return;
            }
            var dx = pr.Vx / speed;
            var dy = pr.Vy / speed;
            if (pr.Curving == false)
            {
                var online = false;
                var anyLeft = false;
                for(int i = 0; i < context.EnemyList.Count; ++i)
                {
                    var e = context.EnemyList[i];
                    if (HomingLost(context, e) || pr.HitSet.Contains(e.Id))
                    {
                        continue;
                    }
                    anyLeft = true;
                    var rx = e.X - pr.X;
                    var ry = e.Y - pr.Y;
                    var along = rx * dx + ry * dy;
                    var across = Math.Abs(rx * -dy + ry * dx);
                    if (along > -e.R && across <= pr.R + e.R)
                    {
                        online = true;
                        break;
                    }
                }
                if (online || anyLeft == false)
                {
                    return;
                }
                pr.Curving = true;
            }

            var target = pr.HomingTarget;
            if (target == null || HomingLost(context, target) || pr.HitSet.Contains(target.Id))
            {
                target = null;
                var bestSq = float.MaxValue;
                for(int i = 0; i < context.EnemyList.Count; ++i)
                {
                    var e = context.EnemyList[i];
                    if (HomingLost(context, e) || pr.HitSet.Contains(e.Id))
                    {
                        continue;
                    }
                    var ex = e.X - pr.X;
                    var ey = e.Y - pr.Y;
                    var d = ex * ex + ey * ey;
                    if (d < bestSq)
                    {
                        bestSq = d;
                        target = e;
                    }
                }
                pr.HomingTarget = target;
            }
            if (target == null)
            {
                return;
            }
            var want = (float)Math.Atan2(target.Y - pr.Y, target.X - pr.X);
            pr.BaseAngle = WeaponCalculator.TurnToward(pr.BaseAngle, want, pr.CurveTurn * dt);
            pr.Vx = (float)Math.Cos(pr.BaseAngle) * speed;
            pr.Vy = (float)Math.Sin(pr.BaseAngle) * speed;
        }

        private static bool HomingLost(CombatContext context, Enemy e)
        {
            return CombatCollision.Hittable(e) == false || FieldWorld.OffView(context, e.X, e.Y, 0f);
        }

        internal static void AdvanceParametric(Projectile pr, float dt)
        {
            pr.Age += dt;
            MoveEvaluator.Advance(pr.Motion, pr.Age, pr.BaseAngle, pr.OriginX, pr.OriginY, pr.NoiseSeed,
                out MoveResult move);

            pr.X = move.X;
            pr.Y = move.Y;
            pr.Vx = move.Vx;
            pr.Vy = move.Vy;
            if (pr.Motion.ScaleGrowPerSecond != 0f && pr.BaseRadius > 0f)
            {
                pr.R = pr.BaseRadius * move.RadiusMultiplier;
            }
        }

        private static bool AllyGone(CombatContext context, Projectile pr)
        {
            var drawn = pr.SpriteWidth > 0f ? pr.SpriteWidth : pr.R * 2f;
            return FieldWorld.Leaving(context, pr.X, pr.Y, pr.Vx, pr.Vy, drawn * 2f + pr.Length);
        }

        private static bool AllyLifeEnds(Projectile pr)
        {
            return pr.Parametric || string.IsNullOrEmpty(pr.DeathPatternPath) == false
                || pr.Vx * pr.Vx + pr.Vy * pr.Vy < StoppedShotSpeed * StoppedShotSpeed;
        }

        private void UpdateProjectiles(float dt)
        {
            var context = Context;
            var s = context.Stats;
            _hash.Build(context.EnemyList);

            var sweepStepPixels = 0f;
            var sweepMaxSubdivisions = 1;
            if (context.Chart.On)
            {
                if (GameRoot.Instance.ElpisConfigDataContainer.Data.ProjectileSweepEnabled != 0)
                {
                    sweepStepPixels = Math.Max(8f, GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.ProjectileSweepStepPixels));
                    sweepMaxSubdivisions = Math.Max(1, GameRoot.Instance.ConstantDataContainer.GetInt(ConstantType.ProjectileSweepMaxSubdivisions));
                }
            }

            for(int i = context.ProjectileList.Count - 1; i >= 0; --i)
            {
                var pr = context.ProjectileList[i];
                var sub = 1;
                var subDt = dt;
                if (pr.Parametric)
                {
                    AdvanceParametric(pr, dt);
                    DrawTrail(context, pr, dt);
                }
                else if (pr.Turn != 0f)
                {
                    AdvanceSpiral(pr, dt);
                }
                else
                {
                    if (pr.Seek)
                    {
                        SteerSeek(context, pr, dt);
                    }
                    else if (pr.Motion.HomingTurnRate != 0f && pr.Life > 0f)
                    {
                        SteerHoming(context, pr, dt);
                    }
                    else if (pr.Accel != 0f)
                    {
                        pr.Speed += pr.Accel * dt;
                        pr.Vx = (float)Math.Cos(pr.BaseAngle) * pr.Speed;
                        pr.Vy = (float)Math.Sin(pr.BaseAngle) * pr.Speed;
                    }
                    if (pr.BendFrom != pr.BendTo && pr.Traveled >= pr.BendAt && pr.BendT < 1f)
                    {
                        pr.BendT = pr.BendSeconds > 0f ? Math.Min(1f, pr.BendT + dt / pr.BendSeconds) : 1f;
                        var k = pr.BendOut ? 1f - (1f - pr.BendT) * (1f - pr.BendT) : pr.BendT * pr.BendT * (3f - 2f * pr.BendT);
                        pr.BaseAngle = pr.BendFrom + (pr.BendTo - pr.BendFrom) * k;
                        pr.Vx = (float)Math.Cos(pr.BaseAngle) * pr.Speed;
                        pr.Vy = (float)Math.Sin(pr.BaseAngle) * pr.Speed;
                    }
                    if (sweepMaxSubdivisions > 1)
                    {
                        var moveLength = (float)Math.Sqrt(pr.Vx * pr.Vx + pr.Vy * pr.Vy) * dt;
                        sub = Math.Max(1, Math.Min(sweepMaxSubdivisions,
                            (int)Math.Ceiling(moveLength / sweepStepPixels)));
                        subDt = dt / sub;
                    }
                    pr.X += pr.Vx * subDt;
                    pr.Y += pr.Vy * subDt;
                    pr.Traveled += (float)Math.Sqrt(pr.Vx * pr.Vx + pr.Vy * pr.Vy) * dt;
                    if (pr.WeaveFrequency > 0f && pr.WeaveAmplitude > 0f)
                    {
                        var before = (float)Math.Sin(pr.WeaveT * pr.WeaveFrequency + pr.WeavePhase);
                        pr.WeaveT += dt;
                        var after = (float)Math.Sin(pr.WeaveT * pr.WeaveFrequency + pr.WeavePhase);
                        var slide = (after - before) * pr.WeaveAmplitude;
                        pr.X += -(float)Math.Sin(pr.BaseAngle) * slide;
                        pr.Y += (float)Math.Cos(pr.BaseAngle) * slide;
                        var slideRate = (float)Math.Cos(pr.WeaveT * pr.WeaveFrequency + pr.WeavePhase) * pr.WeaveFrequency * pr.WeaveAmplitude;
                        pr.SlideVx = -(float)Math.Sin(pr.BaseAngle) * slideRate;
                        pr.SlideVy = (float)Math.Cos(pr.BaseAngle) * slideRate;
                    }
                    ElpisShots.Fly(context, pr, dt);
                }
                if (pr.Removed)
                {
                    continue;
                }
                pr.Life -= dt;
                if (pr.Shot != null && pr.Shot.Main)
                {
                    SkillTriggers.Fly(context, pr, dt);
                }

                if (pr.FadeSeconds > 0f)
                {
                    pr.FadeT -= dt;
                    if (pr.FadeT <= 0f || AllyGone(context, pr))
                    {
                        pr.Removed = true;
                    }
                    continue;
                }
                if (pr.Fragment && pr.Life <= 0f)
                {
                    pr.FadeSeconds = pr.FadeT = GameRoot.Instance.CombatConfigDataContainer.Data.AllyFragmentFadeSeconds;
                    if (pr.FadeSeconds <= 0f)
                    {
                        pr.Removed = true;
                    }
                    continue;
                }

                var expired = pr.Life <= 0f && AllyLifeEnds(pr);
                if (expired || AllyGone(context, pr))
                {
                    if (expired && string.IsNullOrEmpty(pr.DeathPatternPath) == false)
                    {
                        WeaponMethods.FireChildPattern(context, _damageSystem, pr.DeathPatternPath,
                            pr.X, pr.Y, pr.BaseAngle, pr.Dmg, pr.Src, pr.PatternDepth + 1);
                    }
                    if (pr.Shot != null)
                    {
                        if (expired == false && SkillTriggers.Edge(context, _damageSystem, pr))
                        {
                            continue;
                        }
                    }
                    pr.Removed = true;
                    continue;
                }

                if (pr.Shot != null && pr.Shot.Partner != null)
                {
                    SkillTriggers.CheckCross(context, _damageSystem, pr);
                }

                if (pr.Main && pr.Split == false && pr.Parametric == false && context.Augment.Skills.PearlList.Count > 0)
                {
                    SkillTriggers.Pass(context, pr);
                }

                if (pr.EraseShots)
                {
                    CombatCollision.EraseShots(context, pr.X, pr.Y, pr.R, false);
                }

                if (pr.Parametric && pr.Motion.HasStage)
                {
                    var hit = pr.Motion.StageAtSeconds > 0f && pr.Age >= pr.Motion.StageAtSeconds;
                    if (hit == false && pr.Motion.StageAtDistance > 0f)
                    {
                        var sdx = pr.X - pr.OriginX;
                        var sdy = pr.Y - pr.OriginY;
                        hit = sdx * sdx + sdy * sdy >= pr.Motion.StageAtDistance * pr.Motion.StageAtDistance;
                    }
                    if (hit)
                    {
                        if (string.IsNullOrEmpty(pr.StageSpawnPatternPath) == false)
                        {
                            WeaponMethods.FireChildPattern(context, _damageSystem, pr.StageSpawnPatternPath,
                                pr.X, pr.Y, pr.BaseAngle, pr.Dmg, pr.Src, pr.PatternDepth + 1);
                        }
                        var ended = WeaponMethods.ApplyMotionStage(pr);
                        if (ended)
                        {
                            pr.Removed = true;
                            continue;
                        }
                    }
                }

                if (string.IsNullOrEmpty(pr.CarryPatternPath) == false && pr.CarryInterval > 0f)
                {
                    pr.CarryElapsed += dt;
                    while (pr.CarryElapsed >= pr.CarryInterval)
                    {
                        pr.CarryElapsed -= pr.CarryInterval;
                        WeaponMethods.FireChildPattern(context, _damageSystem, pr.CarryPatternPath,
                            pr.X, pr.Y, pr.BaseAngle, pr.Dmg, pr.Src, pr.PatternDepth + 1);
                    }
                }

                if (pr.Side == false && EnemyBulletV2.ArmorShotList.Count > 0
                    && EnemyBulletV2.ArmorHit(context, pr.X, pr.Y, pr.R))
                {
                    pr.Removed = true;
                    continue;
                }

                if (pr.Side == false && EnemyShotBehaviors.ShootDown(context, pr.X, pr.Y, pr.R))
                {
                    pr.Removed = true;
                    continue;
                }

                if (context.Field.On && context.Field.TerrainNearList.Count > 0)
                {
                    var rock = FieldTerrain.BlockProjectile(context, pr.X, pr.Y, pr.R, pr.Dmg, false);
                    if (rock != null)
                    {
                        if (pr.Explosive)
                        {
                            if (pr.Main)
                            {
                                ElpisAttack.Explode(context, _damageSystem, pr, -1);
                            }
                            else
                            {
                                _damageSystem.DoSplash(pr.X, pr.Y, (float)(s.SplashRadius), (float)(pr.Dmg * s.SplashFraction), -1, pr.Src);
                            }
                            _hash.Sync(context.EnemyList);
                        }
                        pr.Removed = true;
                        continue;
                    }
                }

                var queryRadius = pr.Motion.SpinHalfLength > 0f ? pr.R + pr.Motion.SpinHalfLength : pr.R;
                for(int j = 0; ; ++j)
                {
                    var candidates = _hash.Query(pr.X, pr.Y, queryRadius);
                    for(int q = 0; q < candidates.Count; ++q)
                    {
                        var e = candidates[q];
                        if (CombatCollision.Hittable(e) == false || pr.HitSet.Contains(e.Id))
                        {
                            continue;
                        }
                        if (pr.Motion.SpinHalfLength > 0f)
                        {
                            var spin = pr.BaseAngle + pr.Motion.SpinAngularSpeed * pr.Age;
                            var half = pr.Motion.SpinHalfLength;
                            var ax = (float)Math.Cos(spin) * half;
                            var ay = (float)Math.Sin(spin) * half;
                            if (EnemyHitShapes.HitsSegment(e, pr.X - ax, pr.Y - ay, pr.X + ax, pr.Y + ay, pr.R * 2f)
                                == false)
                            {
                                continue;
                            }
                        }
                        else if (EnemyHitShapes.Hits(e, pr.X, pr.Y, pr.R) == false)
                        {
                            continue;
                        }

                        pr.HitSet.Add(e.Id);
                        if (pr.Shot != null)
                        {
                            SkillTriggers.Hit(context, _damageSystem, pr.Shot, e, pr.Dmg, pr.BaseAngle);
                            SkillEffects.MarkAt(context, pr.Shot, pr, 0, SkillEffects.VisualOf(pr.Shot), pr.X, pr.Y, 0f, pr.BaseAngle);
                            if (pr.Shot.Via != null && pr.Shot.BlastRadius > 0f)
                            {
                                SkillTriggers.Splash(context, _damageSystem, pr.Shot, pr.X, pr.Y, pr.Shot.BlastRadius, pr.Dmg, e);
                                SkillEffects.Pop(context, pr.Shot, pr, SkillEffects.VisualOf(pr.Shot), pr.X, pr.Y,
                                    pr.Shot.BlastRadius, pr.BaseAngle);
                            }
                            _hash.Sync(context.EnemyList);
                            if (pr.Seek && pr.Curving && --pr.Curve <= 0)
                            {
                                SkillTriggers.Edge(context, _damageSystem, pr);
                                pr.Removed = true;
                                break;
                            }
                            if (pr.Pierce <= 0 && ElpisAttack.Rebound(context, pr, e))
                            {
                                break;
                            }
                            if (pr.Pierce <= 0)
                            {
                                pr.Removed = true;
                                break;
                            }
                            pr.Pierce--;
                            continue;
                        }
                        var main = pr.Main;
                        var hitDamage = main ? pr.Dmg * SkillTriggers.CloneScale(context, pr, e) : pr.Dmg;
                        _damageSystem.HurtEnemy(e, hitDamage, pr.Pierce, pr.Src, pr.Crit, true);
                        if (main)
                        {
                            CombatHit.Flash(context, e, pr.BaseAngle, pr.X, pr.Y, 0f);
                        }
                        if (pr.Clone != null)
                        {
                            SkillTriggers.CloneHit(context, pr.Clone, e);
                        }

                        if (pr.Explosive)
                        {
                            if (main)
                            {
                                ElpisAttack.Explode(context, _damageSystem, pr, e.Id);
                            }
                            else
                            {
                                var subAttack = ElpisAttack.SubOf(context, pr.Src, out var subStep);
                                var radius = subAttack != null ? ElpisAttack.ExplosionRadius(subAttack, subStep) : (float)s.SplashRadius;
                                var fraction = subAttack != null ? subAttack.ExplosionDamageRatio : s.SplashFraction;
                                _damageSystem.DoSplash(pr.X, pr.Y, radius, (float)(pr.Dmg * fraction), e.Id, pr.Src,
                                    false, true);
                            }
                            _hash.Sync(context.EnemyList);
                        }

                        if (e.Hp <= 0f && e.Dead == false)
                        {
                            _damageSystem.KillEnemy(e);
                            _hash.Sync(context.EnemyList);
                        }
                        if ((main || pr.Boomer > 0) && pr.Pierce <= 0 && ElpisAttack.Rebound(context, pr))
                        {
                            _hash.Sync(context.EnemyList);
                            break;
                        }
                        if (pr.Pierce <= 0)
                        {
                            pr.Removed = true;
                            break;
                        }
                        pr.Pierce--;
                    }

                    if (pr.Removed || j >= sub - 1)
                    {
                        break;
                    }
                    pr.X += pr.Vx * subDt;
                    pr.Y += pr.Vy * subDt;
                    if (AllyGone(context, pr))
                    {
                        pr.Removed = true;
                        break;
                    }
                }
            }
            CompactProjectiles();
        }

        private void Fire()
        {
            var context = Context;
            var s = context.Stats;
            var p = context.PlayerState;
            var combatConfigData = GameRoot.Instance.CombatConfigDataContainer.Data;
            var mainShotRadius = combatConfigData.MainShotRadius;

            var baseAngle = -(float)(Math.PI / 2.0);
            var attack = ElpisAttack.Of(context);
            var step = ElpisAttack.Step(context);

            var dmgMul = (float)s.MainGunDamageMultiplier;
            var mainReq = ElpisAttack.Request(attack, step);
            mainReq.Count = Math.Max(1, mainReq.Count);

            mainReq.X = p.X;
            mainReq.Y = p.Y - CombatMuzzle.Forward(context, 0);
            mainReq.Angle = baseAngle;
            mainReq.Dmg = (float)(s.GunDamage * dmgMul
                * ElpisAttack.ShotShare(attack, mainReq.Count, ElpisAttack.BurstOf(attack, step)));
            if (mainReq.Duration > 0f)
            {
                mainReq.Dmg /= mainReq.Duration;
            }
            mainReq.PierceCount += s.Pierce;
            mainReq.Explosive |= s.Explosive;
            mainReq.CritChance = (float)Math.Min(1.0, s.CriticalChance);
            mainReq.CritMultiplier = (float)s.CriticalMultiplier;
            mainReq.Source = ElpisAttack.MainShotSource;
            FireFrom(attack, step, mainReq, null);
            var clones = context.Augment.Skills.CloneList;
            for(int i = 0; i < clones.Count; ++i)
            {
                var clone = clones[i];
                clone.ShotCharge += clone.Shot.Skill.Values.Or(AugmentValueType.AttackSpeed, 1f);
                var volleys = (int)clone.ShotCharge;
                clone.ShotCharge -= volleys;
                for(int v = 0; v < volleys; ++v)
                {
                    FireClone(context, attack, step, mainReq, clone);
                }
            }
        }

        private void TickSubs(float dt)
        {
            var context = Context;
            var squad = context.SquadStats;
            var action = context.PlayerState.ActionScale;
            var subs = context.SubList;
            for(int i = 0; i < subs.Count; ++i)
            {
                var sub = subs[i];
                var side = sub.SideIndex;
                var step = squad.PulseArray[side];
                if (sub.BurstLeft > 0)
                {
                    sub.BurstTimer -= dt * action;
                    if (sub.BurstTimer <= 0f)
                    {
                        sub.BurstLeft--;
                        sub.BurstTimer += sub.Attack.BurstGap;
                        FireSub(context, sub, step);
                    }
                }
                if (sub.Ready == false)
                {
                    sub.Charge += dt * (1f + DragonForce.Haste(context) / (float)(1.0 + squad.AttackSpeed)) * action;
                    sub.Beat = sub.Attack.WingBeat * (float)((1.0 + squad.AttackSpeed) / (1.0 + squad.AttackSpeed + squad.HasteArray[side]));
                    if (sub.Charge < sub.Beat)
                    {
                        continue;
                    }
                    sub.Ready = true;
                }
                if (sub.Attack.ProjectileType == ProjectileType.Melee
                    && ElpisShots.MeleeHas(context, sub.Attack, sub.X, sub.Y, true) == false)
                {
                    continue;
                }
                sub.Ready = false;
                sub.Charge = 0f;
                sub.GestureT = GameRoot.Instance.SquadConfigDataContainer.Data.WingGestureSeconds;
                FireSub(context, sub, step);
                sub.BurstLeft = ElpisAttack.BurstOf(sub.Attack, step) * Math.Max(1, sub.Attack.WingSalvo) - 1;
                sub.BurstTimer = sub.Attack.BurstGap;
            }
        }

        private void FireSub(CombatContext context, SquadMember sub, int step)
        {
            if (sub.Attack.ProjectileType == ProjectileType.Beam && CombatTargets.NearestInView(context, sub.X, sub.Y) == null)
            {
                return;
            }
            var squadConfigData = GameRoot.Instance.SquadConfigDataContainer.Data;
            var squad = context.SquadStats;
            var req = ElpisAttack.Request(sub.Attack, step, true);
            req.Count = Math.Max(1, req.Count);
            req.Duration *= SubAugments.SpreadLife(context, sub.Id);
            req.X = sub.X;
            req.Y = sub.Y - CombatMuzzle.Forward(context, sub.Id);
            req.Angle = -(float)(Math.PI / 2.0);
            req.Dmg = (float)(context.Stats.GunDamage * CombatSquad.Scale(context, sub.Id) * squadConfigData.SubBasicDamageScale
                * ElpisAttack.ShotShare(sub.Attack, req.Count, ElpisAttack.BurstOf(sub.Attack, step))
                * sub.Attack.WingBeat / Math.Max(0.1, squad.FireCooldown) / Math.Max(1, sub.Attack.WingSalvo));
            if (req.Duration > 0f)
            {
                req.Dmg /= req.Duration;
            }
            req.CritChance = (float)squad.CriticalChance;
            req.CritMultiplier = (float)squad.CriticalMultiplier;
            req.SizeScale = SubAugments.SpreadArea(context, sub.Id);
            req.Sub = true;
            req.Source = sub.Source;
            FireFrom(sub.Attack, step, req, null);
        }

        private void FireClone(CombatContext context, ElpisAttackData attack, int step, WeaponFireRequest mainReq,
            SkillClone clone, bool echoed = false)
        {
            var echo = echoed ? null : clone.Shot.Skill.Module(SkillTriggerType.Fire, SkillModuleType.Echo);
            if (echo != null)
            {
                var times = (int)echo.Values.Get(AugmentValueType.Amount);
                for(int k = 1; k <= times; ++k)
                {
                    _cloneEchoList.Add(new CloneEcho
                    {
                        Clone = clone,
                        Attack = attack,
                        Step = step,
                        Request = mainReq,
                        Delay = echo.Values.Get(AugmentValueType.Seconds) * k,
                    });
                }
            }
            var cloneReq = mainReq;
            cloneReq.X = clone.X;
            cloneReq.Y = clone.Y;
            cloneReq.Dmg = mainReq.Dmg * clone.Ratio;
            var cloneSkill = clone.Shot.Skill;
            var pierce = cloneSkill.Module(SkillTriggerType.Fire, SkillModuleType.Pierce);
            if (pierce != null)
            {
                cloneReq.PierceCount += (int)pierce.Values.Get(AugmentValueType.Count);
            }
            var body = cloneSkill.Branch.Or(AugmentValueType.BodyScale, 1f);
            cloneReq.SizeScale = (mainReq.SizeScale > 0f ? mainReq.SizeScale : 1f) * body;
            cloneReq.ShotLength = mainReq.ShotLength * body;
            cloneReq.CritMultiplier = mainReq.CritMultiplier + clone.Shot.Skill.CriticalDamage;
            if (cloneSkill.BreakthroughSet.Contains(SkillBreakthroughType.ShadowReleaseBarrage))
            {
                cloneReq.Count += (int)cloneSkill.Branch.Get(AugmentValueType.Amount);
            }
            var firstShot = context.ProjectileList.Count;
            FireFrom(attack, step, cloneReq, clone.Shot);
            if (clone.Tilt != 0f)
            {
                WeaponMethodDiagonal.Bend(context, firstShot, clone.Tilt, clone.BendPath);
            }
        }

        private void FireFrom(ElpisAttackData attack, int step, WeaponFireRequest req, SkillShot clone)
        {
            var context = Context;
            if (attack.ProjectileType == ProjectileType.Melee)
            {
                if (ElpisShots.Swing(context, _damageSystem, attack, req))
                {
                    _hash.Sync(context.EnemyList);
                }
                return;
            }
            var firstShot = context.ProjectileList.Count;
            WeaponMethods.FireMethod(context, _damageSystem, attack.MethodPath, attack.VisualPath, req);
            ElpisShots.Shape(context, attack, step, firstShot);
            var bounce = ElpisAttack.BounceOf(attack, step);
            for(int i = firstShot; i < context.ProjectileList.Count; ++i)
            {
                context.ProjectileList[i].Bounce = bounce;
                context.ProjectileList[i].EraseShots = attack.EraseEnemyShot;
                ElpisAttack.Dress(context.ProjectileList[i], attack, req.Sub);
                context.ProjectileList[i].Clone = clone;
            }
        }

        private void CompactProjectiles()
        {
            var list = Context.ProjectileList;
            var w = 0;
            for(int i = 0; i < list.Count; ++i)
            {
                var o = list[i];
                if (o.Removed == false)
                {
                    list[w++] = o;
                    continue;
                }

                Context.Pools.Release(o);
            }
            list.RemoveRange(w, list.Count - w);
        }

        private void CompactFoeShots()
        {
            var list = Context.EnemyShotList;
            var w = 0;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].Removed == false)
                {
                    list[w++] = list[i];
                    continue;
                }
                Context.Pools.EnemyShots.Release(list[i]);
            }
            list.RemoveRange(w, list.Count - w);
        }

        private float Clamp(float v, float min, float max)
        {
            return v < min ? min : v > max ? max : v;
        }

        private float WrapAngle(float a)
        {
            while (a > Math.PI)
            {
                a -= 2f * (float)Math.PI;
            }
            while (a < -Math.PI)
            {
                a += 2f * (float)Math.PI;
            }
            return a;
        }

        private float LerpAngle(float from, float to, float t)
        {
            return from + WrapAngle(to - from) * t;
        }
        
        void IGameUpdate.OnUpdate(float deltaTime)
        {
            if (Context == null || Context.Run.Paused)
            {
                return;
            }

            UpdateCombat(deltaTime);
        }

        void IGameUpdate.OnFixedUpdate(float fixedDeltaTime)
        {
        }
    }
}
