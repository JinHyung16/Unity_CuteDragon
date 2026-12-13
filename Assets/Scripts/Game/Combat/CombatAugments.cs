using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;

namespace Game.Combat
{
    public static class CombatAugments
    {
        private static readonly AugmentKindType[] SupplementArray =
        {
            AugmentKindType.GoldCargo, AugmentKindType.RepairKit, AugmentKindType.UltimateRefill,
        };

        private const double ExperienceTolerance = 1e-9;

        private static readonly List<AugmentChoice> _poolList = new List<AugmentChoice>(64);


        private static readonly List<double> _weightList = new List<double>(64);

        private static readonly List<AugmentGradeType> _gradeList = new List<AugmentGradeType>(64);

        private static readonly List<AugmentKindType> _recommendList = new List<AugmentKindType>(RunRecommend.Count);

        public static void Begin(CombatContext context, int stageId)
        {
            var state = context.Augment;
            var config = GameRoot.Instance.AugmentConfigDataContainer.Data;
            state.On = true;
            state.Level = 1;
            state.Experience = 0d;
            state.PendingLevels = 0;
            state.HeldLevels = 0;
            state.Picks = 0;
            state.RerollAdsLeft = config.AdRerollPerRun;
            state.KindTypeStageDict.Clear();
            state.OrderList.Clear();
            state.BreakthroughSet.Clear();
            state.IdUpgradeDict.Clear();
            state.ChoiceList.Clear();
            state.DiscardedList.Clear();
            state.GradeBoost = false;
            state.PendingSupplies = 0;
            state.SupplyWheelList.Clear();
            state.SupplyCount = 0;
            state.KindTypeFillDict.Clear();
            state.UnseenDict.Clear();
            state.NewSubRunDict.Clear();
            state.NewSubGuaranteeDict.Clear();
            state.BreakthroughWaitingList.Clear();
            state.BranchPreviewDict.Clear();
            state.ShownUpgradeDict.Clear();
            state.WaveGainDict.Clear();
            state.Branching = AugmentKindType.None;
            state.UtilPicks = 0;
            state.PulseSeen = false;
            state.SubPicks = 0;
            state.SubDue = 0;
            state.AdReviveCount = 0;
            state.DiamondReviveCount = 0;
            state.NextExperience = 1d;
            EnemyColors.Begin(state, stageId);
            CombatSquad.Begin(context, stageId);
            CountNewSubs(context, config);
            CombatAugmentStats.Refresh(context);
            ApplyStartBonuses(context);
            var mainSkill = ExclusiveWeapons.SkillOf(CombatSquad.Main(context));
            if (mainSkill != AugmentKindType.None && context.Sandbox)
            {
                Apply(context, AugmentChoice.Of(AugmentChoiceType.Skill, mainSkill));
            }
            if (context.Sandbox == false && GameManager.Instance.BloodlineMgr.HasNode(BloodlineNodeType.StartLevelUp))
            {
                state.PendingLevels++;
            }
        }

        private static void ApplyStartBonuses(CombatContext context)
        {
            var state = context.Augment;
            var stats = context.Stats;
            state.RerollAdsLeft += stats.ExtraRerolls;
            if (stats.StartSkillAugment)
            {
                var skills = GameManager.Instance.SkillCardMgr;
                var owned = new List<AugmentKindType>(8);
                owned.AddRange(skills.OwnedSkillList);
                if (owned.Count > 0)
                {
                    Apply(context, AugmentChoice.Of(AugmentChoiceType.Skill, RandomUtil.Pick(owned)));
                }
            }
            if (stats.StartShield > 0d)
            {
                var player = context.PlayerState;
                player.Overheal = Math.Max(player.Overheal, (float)(player.MaxHp * stats.StartShield));
            }
        }

        public static int StageOf(CombatContext context, AugmentKindType kindType)
        {
            return context.Augment.KindTypeStageDict.TryGetValue(kindType, out var stage) ? stage : 0;
        }

        public static bool Has(CombatContext context, AugmentKindType kindType)
        {
            return context.Augment.KindTypeStageDict.ContainsKey(kindType);
        }

        public static bool HasBreakthroughType(CombatContext context, SkillBreakthroughType breakthroughType)
        {
            var rows = GameRoot.Instance.SkillBreakthroughDataContainer;
            foreach (var id in context.Augment.BreakthroughSet)
            {
                if (rows.Get(id).SkillBreakthroughType == breakthroughType)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HasBreakthrough(CombatContext context, int breakthroughId)
        {
            return context.Augment.BreakthroughSet.Contains(breakthroughId);
        }

        public static int UpgradesOf(CombatContext context, int upgradeId)
        {
            return context.Augment.IdUpgradeDict.TryGetValue(upgradeId, out var picks) ? picks : 0;
        }

        public static int SkillUpgradesOf(CombatContext context, AugmentKindType skillKind)
        {
            var rows = GameRoot.Instance.SkillUpgradeDataContainer.GetSkill(skillKind);
            var picks = 0;
            for(int i = 0; i < rows.Count; ++i)
            {
                picks += UpgradesOf(context, rows[i].Id);
            }
            return picks;
        }

        public static void GainExperience(CombatContext context, Enemy enemy)
        {
            var state = context.Augment;
            if (state.On == false)
            {
                return;
            }
            if (IsMiddle(enemy))
            {
                return;
            }
            if (enemy.Elite != null)
            {
                var config = GameRoot.Instance.AugmentConfigDataContainer.Data;
                state.GradeBoost = true;
                state.SubDue += config.DivisionKillLevelUps;
                LevelUp(context, config.DivisionKillLevelUps);
                return;
            }
            var wave = context.Chart.BattleClock >= 0f && enemy.Wave > 0 ? enemy.Wave : context.Chart.WaveNumber;
            if (wave <= 1 && context.Field.ExperienceGains >= ShareKills(context, wave))
            {
                return;
            }
            var gain = Math.Min(KillShare(context, wave), WaveOwed(context, wave));
            if (gain <= 0d)
            {
                return;
            }
            state.WaveGainDict[wave] = WaveGained(state, wave) + gain;
            context.Field.ExperienceGains++;
            AddExperience(context, gain);
        }

        public static void EndWave(CombatContext context, int waveNumber)
        {
            var state = context.Augment;
            if (state.On == false || waveNumber < 1)
            {
                return;
            }
            var owed = WaveOwed(context, waveNumber);
            if (owed > 0d)
            {
                state.WaveGainDict[waveNumber] = WaveGained(state, waveNumber) + owed;
                AddExperience(context, owed);
            }
            if (state.HeldLevels > 0)
            {
                var held = state.HeldLevels;
                state.HeldLevels = 0;
                LevelUp(context, held);
            }
            if (CountedKills(context.Field.Stage, waveNumber) > 0)
            {
                return;
            }
            LevelUp(context, WaveLevelUps(context.Field.Stage, waveNumber));
        }

        private static void LevelUp(CombatContext context, int count)
        {
            var state = context.Augment;
            state.Level += count;
            state.PendingLevels += count;
        }

        private static double WaveGained(CombatAugmentState state, int waveNumber)
        {
            return state.WaveGainDict.TryGetValue(waveNumber, out var gained) ? gained : 0d;
        }

        private static double WaveOwed(CombatContext context, int waveNumber)
        {
            if (CountedKills(context.Field.Stage, waveNumber) <= 0)
            {
                return 0d;
            }
            return WaveLevelUps(context.Field.Stage, waveNumber) - WaveGained(context.Augment, waveNumber);
        }

        private static double KillShare(CombatContext context, int waveNumber)
        {
            var counted = ShareKills(context, waveNumber);
            return counted > 0 ? (double)WaveLevelUps(context.Field.Stage, waveNumber) / counted : 0d;
        }

        private static int ShareKills(CombatContext context, int waveNumber)
        {
            var counted = CountedKills(context.Field.Stage, waveNumber);
            if (waveNumber > 1 || counted <= 0)
            {
                return counted;
            }
            var config = GameRoot.Instance.AugmentConfigDataContainer.Data;
            var state = context.Augment;
            if (state.PowerRatio < 0f)
            {
                var stage = GameRoot.Instance.StageDataContainer.GetByNumber(context.Field.Stage);
                state.PowerRatio = stage != null && stage.RecommendedCombatPower > 0
                    ? (float)(GameManager.Instance.StatMgr.CombatPower() / stage.RecommendedCombatPower) : 1f;
            }
            var fraction = Math.Max(config.FirstWaveLevelUpKillFractionMin,
                config.FirstWaveLevelUpKillFraction - config.FirstWaveLevelUpPowerSlope * Math.Max(0f, state.PowerRatio - 1f));
            return Math.Max(1, (int)Math.Ceiling(counted * fraction));
        }

        private static int WaveLevelUps(int stageId, int waveNumber)
        {
            var root = GameRoot.Instance;
            var phase = root.StagePhaseDataContainer.Get(stageId, waveNumber);
            if (phase != null && phase.LevelUps > 0)
            {
                return phase.LevelUps;
            }
            var config = root.AugmentConfigDataContainer.Data;
            return waveNumber <= 1 ? config.FirstWaveLevelUps : config.LevelUpsPerWave;
        }

        private static int CountedKills(int stageId, int waveNumber)
        {
            if (waveNumber < 1)
            {
                return 0;
            }
            var root = GameRoot.Instance;
            var phase = root.StagePhaseDataContainer.Get(stageId, waveNumber);
            if (phase == null || ChartNodeRunner.IsWaveKind(phase.PhaseType) == false)
            {
                return 0;
            }
            return phase.Size * root.StagePhaseTypeDataContainer.Get(phase.PhaseType).WaveCount + phase.AmbushEnemyCount;
        }

        public static void AddExperience(CombatContext context, double gain)
        {
            var state = context.Augment;
            if (state.On == false || DungeonChallenge.Active(context))
            {
                return;
            }
            state.Experience += gain;
            var hold = context.Chart.WaveNumber > 1 && context.Chart.AdvanceWave < 0
                && (context.Chart.BattleClock < 0f || context.Chart.NodeDone == false);
            while (state.NextExperience > 0d && state.Experience >= state.NextExperience * (1d - ExperienceTolerance))
            {
                state.Experience -= state.NextExperience;
                if (hold)
                {
                    state.HeldLevels++;
                    continue;
                }
                LevelUp(context, 1);
            }
        }

        public static void Draft(CombatContext context)
        {
            var state = context.Augment;
            var config = GameRoot.Instance.AugmentConfigDataContainer.Data;
            state.ChoiceList.Clear();
            CollectCandidates(context, config);
            Exclude(state.DiscardedList);
            if (_pairExtra != null)
            {
                Exclude(_pairExtra);
            }
            if (CombatTutorials.IsGuideStage(context))
            {
                for(int i = _poolList.Count - 1; i >= 0; --i)
                {
                    if (IsUtil(_poolList[i].Kind))
                    {
                        RemoveAt(i);
                    }
                }
            }
            var waiting = FirstWaiting(context);
            if (waiting != AugmentKindType.None)
            {
                state.ChoiceList.Add(AugmentChoice.Of(AugmentChoiceType.Breakthrough, waiting));
                for(int i = _poolList.Count - 1; i >= 0; --i)
                {
                    if (SkillOf(_poolList[i]) == waiting)
                    {
                        RemoveAt(i);
                    }
                }
            }
            var forcedMain = FirstMainExclusive(context, config);
            if (forcedMain != AugmentKindType.None)
            {
                state.ChoiceList.Add(AugmentChoice.Of(AugmentChoiceType.Skill, forcedMain));
                for(int i = _poolList.Count - 1; i >= 0; --i)
                {
                    if (SkillOf(_poolList[i]) == forcedMain)
                    {
                        RemoveAt(i);
                    }
                }
            }
            var newSub = NewSubGuarantee(context);
            if (newSub != AugmentKindType.None && state.ChoiceList.Count < config.ChoiceCount)
            {
                state.ChoiceList.Add(AugmentChoice.Of(AugmentChoiceType.Skill, newSub));
                state.NewSubGuaranteeDict.Remove(newSub);
                for(int i = _poolList.Count - 1; i >= 0; --i)
                {
                    if (SkillOf(_poolList[i]) == newSub)
                    {
                        RemoveAt(i);
                    }
                }
            }
            var newSkillOnly = config.FirstLevelUpNewSkillOnly && state.Picks == 0;
            if (state.Picks == 0 && context.Sandbox == false
                && GameManager.Instance.BloodlineMgr.HasNode(BloodlineNodeType.FirstLevelUpRare)
                && (newSkillOnly == false || DrawOne(state.ChoiceList, AugmentGradeType.Rare, true) == false))
            {
                DrawOne(state.ChoiceList, AugmentGradeType.Rare, false);
            }
            if (newSkillOnly)
            {
                DrawInto(state.ChoiceList, config.ChoiceCount, true);
            }
            else
            {
                var subMin = state.SubDue > 0 ? config.DivisionKillSubAugmentMin : 0;
                var firstWave = state.Picks >= 1 && state.Picks <= 2 && context.Chart.WaveNumber <= 1;
                if (firstWave && config.FirstWaveSubAugmentMin > 0)
                {
                    DrawSubs(state.ChoiceList, config.FirstWaveSubAugmentMin, config.FirstWaveGuaranteeKindType);
                }
                DrawSubs(state.ChoiceList, firstWave ? 0 : subMin);
            }
            if (newSkillOnly == false && CombatTutorials.IsGuideStage(context) == false && HasSkillish(state.ChoiceList) == false)
            {
                if (state.ChoiceList.Count >= config.ChoiceCount && state.ChoiceList.Count > 0)
                {
                    state.ChoiceList.RemoveAt(state.ChoiceList.Count - 1);
                }
                DrawSkillish(state.ChoiceList);
            }
            while (newSkillOnly == false && state.ChoiceList.Count < config.ChoiceCount
                && DrawGraded(state.ChoiceList, RollGrade(context, state.GradeBoost)))
            {
            }
            if (newSkillOnly == false && state.ChoiceList.Count < config.ChoiceCount && CombatTutorials.IsGuideStage(context))
            {
                CollectCandidates(context, config, true);
                Exclude(state.DiscardedList);
                Exclude(state.ChoiceList);
                while (state.ChoiceList.Count < config.ChoiceCount
                    && DrawGraded(state.ChoiceList, RollGrade(context, state.GradeBoost)))
                {
                }
            }

            if (newSkillOnly == false && state.ChoiceList.Count < config.ChoiceCount && config.PoolLockWhenSkillSlotsFull
                && config.UtilFillsEmptySlotsWhenLocked && SlotsUsed(context, AugmentType.Skill) >= OpenSkillSlots(context)
                && CombatTutorials.IsGuideStage(context) == false)
            {
                _statFillPass = true;
                CollectCandidates(context, config);
                _statFillPass = false;
                Exclude(state.DiscardedList);
                Exclude(state.ChoiceList);
                while (state.ChoiceList.Count < config.ChoiceCount
                    && DrawGraded(state.ChoiceList, RollGrade(context, state.GradeBoost)))
                {
                }
            }

            EnsureNewSkill(context, config, state);
            for(int i = 0; i < SupplementArray.Length && state.ChoiceList.Count < config.ChoiceCount; ++i)
            {
                state.ChoiceList.Add(AugmentChoice.Of(AugmentChoiceType.Supplement, SupplementArray[i]));
            }
            GuaranteePulse(context, config, state);
            SplitSameDeck(context, state, config);
            CombatTutorials.ShapeDraft(context, state.ChoiceList);
            EnsureTraitCard(context, state);
            RememberShown(state);
            state.RecentUtilList.Clear();
            for(int i = 0; i < state.ChoiceList.Count; ++i)
            {
                if (state.ChoiceList[i].ChoiceType == AugmentChoiceType.Stat)
                {
                    state.RecentUtilList.Add(state.ChoiceList[i].Kind);
                }
            }
            state.PulseSeen |= ChoiceHas(state.ChoiceList, AugmentKindType.MainGun);
            RandomUtil.Shuffle(state.ChoiceList);
        }

        private static bool ChoiceHas(List<AugmentChoice> choices, AugmentKindType kind)
        {
            for(int i = 0; i < choices.Count; ++i)
            {
                if (choices[i].ChoiceType == AugmentChoiceType.Stat && choices[i].Kind == kind)
                {
                    return true;
                }
            }
            return false;
        }

        private static void GuaranteePulse(CombatContext context, AugmentConfigData config, CombatAugmentState state)
        {
            var choices = state.ChoiceList;
            var data = GameRoot.Instance.AugmentDataContainer.Get(AugmentKindType.MainGun);
            if (state.PulseSeen || config.PulseGuaranteeLevelUps <= 0 || state.Picks < config.PulseGuaranteeLevelUps
                || state.UtilPicks >= config.UtilAugmentCount || data == null || StageOf(context, AugmentKindType.MainGun) >= data.MaxStage
                || CombatTutorials.IsGuideStage(context) || choices.Count == 0 || ChoiceHas(choices, AugmentKindType.MainGun))
            {
                return;
            }
            var at = choices.Count - 1;
            for(int i = choices.Count - 1; i >= 0; --i)
            {
                if (choices[i].ChoiceType == AugmentChoiceType.Stat)
                {
                    at = i;
                    break;
                }
            }
            choices[at] = AugmentChoice.Of(AugmentChoiceType.Stat, AugmentKindType.MainGun);
        }

        private static bool ListHas(IReadOnlyList<AugmentKindType> source, AugmentKindType kind)
        {
            for(int i = 0; i < source.Count; ++i)
            {
                if (source[i] == kind)
                {
                    return true;
                }
            }
            return false;
        }

        private static void EnsureNewSkill(CombatContext context, AugmentConfigData config, CombatAugmentState state)
        {
            var list = state.ChoiceList;
            if (SlotsUsed(context, AugmentType.Skill) >= OpenSkillSlots(context))
            {
                return;
            }
            var equipped = CombatTutorials.IsGuideStage(context) ? CombatTutorials.GuideSkills() : GameManager.Instance.SkillCardMgr.OwnedSkillList;
            var wantEquipped = false;
            for(int i = 0; i < equipped.Count; ++i)
            {
                if (ExclusiveWeapons.IsExclusive(equipped[i]) == false && Has(context, equipped[i]) == false)
                {
                    wantEquipped = true;
                    break;
                }
            }
            var replace = -1;
            for(int i = 0; i < list.Count; ++i)
            {
                var type = list[i].ChoiceType;
                if (type == AugmentChoiceType.Skill && (wantEquipped == false || ListHas(equipped, list[i].Kind)))
                {
                    return;
                }
                if (type == AugmentChoiceType.Breakthrough || type == AugmentChoiceType.BreakthroughBranch)
                {
                    continue;
                }
                if (type == AugmentChoiceType.Supplement || (replace < 0 && (type == AugmentChoiceType.Stat || type == AugmentChoiceType.SkillUpgrade || type == AugmentChoiceType.Skill)))
                {
                    replace = i;
                }
            }
            CollectCandidates(context, config);
            Exclude(state.DiscardedList);
            Exclude(list);
            if (wantEquipped)
            {
                for(int i = _poolList.Count - 1; i >= 0; --i)
                {
                    if (_poolList[i].ChoiceType == AugmentChoiceType.Skill && ListHas(equipped, _poolList[i].Kind) == false)
                    {
                        RemoveAt(i);
                    }
                }
            }
            var drawn = new List<AugmentChoice>(1);
            DrawInto(drawn, 1, true);
            if (drawn.Count == 0)
            {
                return;
            }
            if (list.Count < config.ChoiceCount)
            {
                list.Add(drawn[0]);
            }
            else if (replace >= 0)
            {
                list[replace] = drawn[0];
            }
        }

        private static List<AugmentChoice> _pairExtra;

        private static readonly List<AugmentChoice> _pairHold = new List<AugmentChoice>(3);

        public static bool PairDue(CombatContext context)
        {
            var state = context.Augment;
            return state.PendingLevels >= 2 && state.Picks >= 1 && context.Sandbox == false
                && CombatTutorials.IsGuideStage(context) == false && IsBranching(context) == false
                && FirstWaiting(context) == AugmentKindType.None;
        }

        public static void DraftPair(CombatContext context, int keepRow)
        {
            var state = context.Augment;
            if (keepRow == 1)
            {
                _pairExtra = state.ChoiceList2;
                Draft(context);
                _pairExtra = null;
                return;
            }
            if (keepRow < 0)
            {
                Draft(context);
            }
            _pairHold.Clear();
            _pairHold.AddRange(state.ChoiceList);
            _pairExtra = _pairHold;
            Draft(context);
            _pairExtra = null;
            state.ChoiceList2.Clear();
            state.ChoiceList2.AddRange(state.ChoiceList);
            state.ChoiceList.Clear();
            state.ChoiceList.AddRange(_pairHold);
        }

        public static void PickPair(CombatContext context, int first, int second)
        {
            var state = context.Augment;
            _pairHold.Clear();
            _pairHold.AddRange(state.ChoiceList2);
            state.ChoiceList2.Clear();
            Pick(context, first);
            state.ChoiceList.Clear();
            state.ChoiceList.AddRange(_pairHold);
            Pick(context, second);
        }

        private static void Discard(CombatAugmentState state, List<AugmentChoice> list)
        {
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].ChoiceType != AugmentChoiceType.Supplement)
                {
                    state.DiscardedList.Add(list[i]);
                }
            }
        }

        private static AugmentKindType FirstMainExclusive(CombatContext context, AugmentConfigData config)
        {
            if (context.Augment.Picks != 0 || config.FirstLevelUpMainExclusiveCount <= 0 || CombatTutorials.IsGuideStage(context))
            {
                return AugmentKindType.None;
            }
            var main = ExclusiveWeapons.SkillOf(CombatSquad.Main(context));
            return main != AugmentKindType.None && Has(context, main) == false && CanOfferSkill(context, main)
                ? main : AugmentKindType.None;
        }

        private static void CountNewSubs(CombatContext context, AugmentConfigData config)
        {
            if (context.Sandbox)
            {
                return;
            }
            var elpisMgr = GameManager.Instance.ElpisMgr;
            for(int i = 0; i < context.SquadList.Count; ++i)
            {
                var id = context.SquadList[i];
                var runs = elpisMgr.SquadRuns(id);
                elpisMgr.CountSquadRun(id);
                var kind = ExclusiveWeapons.SkillOf(id);
                if (i == 0 || kind == AugmentKindType.None)
                {
                    continue;
                }
                context.Augment.NewSubRunDict[kind] = runs;
                if (runs == 0 && config.NewSubGuaranteeLevelUpMax > 0)
                {
                    var min = Math.Max(1, config.NewSubGuaranteeLevelUpMin);
                    context.Augment.NewSubGuaranteeDict[kind] = RandomUtil.RangeInclusive(min, Math.Max(min, config.NewSubGuaranteeLevelUpMax));
                }
            }
        }

        private static AugmentKindType NewSubGuarantee(CombatContext context)
        {
            var state = context.Augment;
            foreach(var pair in state.NewSubGuaranteeDict)
            {
                if (state.Picks + 1 >= pair.Value && Has(context, pair.Key) == false && CanOfferSkill(context, pair.Key))
                {
                    return pair.Key;
                }
            }
            return AugmentKindType.None;
        }

        private static double NewSubWeight(CombatContext context, AugmentConfigData config, AugmentKindType kind)
        {
            if (context.Augment.NewSubRunDict.TryGetValue(kind, out var runs) == false)
            {
                return 1d;
            }
            return runs == 1 ? config.NewSubSecondStageWeightMultiplier : config.NewSubLaterStageWeightMultiplier;
        }

        private static void CountUnseen(CombatContext context)
        {
            var state = context.Augment;
            for(int i = 0; i < context.SquadList.Count; ++i)
            {
                var kind = ExclusiveWeapons.SkillOf(context.SquadList[i]);
                if (kind == AugmentKindType.None || Has(context, kind))
                {
                    continue;
                }
                var shown = false;
                for(int c = 0; c < state.ChoiceList.Count; ++c)
                {
                    shown |= state.ChoiceList[c].ChoiceType == AugmentChoiceType.Skill && state.ChoiceList[c].Kind == kind;
                }
                state.UnseenDict.TryGetValue(kind, out var unseen);
                state.UnseenDict[kind] = shown ? 0 : unseen + 1;
            }
        }

        private static double UnseenBonus(CombatContext context, AugmentConfigData config, AugmentKindType kind)
        {
            if (config.UnseenCardWeightStep <= 0d || ExclusiveWeapons.IsExclusive(kind) == false)
            {
                return 0d;
            }
            context.Augment.UnseenDict.TryGetValue(kind, out var unseen);
            return Math.Min(unseen * config.UnseenCardWeightStep, config.UnseenCardWeightCap);
        }

        public static void Pick(CombatContext context, int index)
        {
            var state = context.Augment;
            if (index < 0 || index >= state.ChoiceList.Count)
            {
                return;
            }
            var choice = state.ChoiceList[index];
            if (choice.ChoiceType != AugmentChoiceType.Breakthrough)
            {
                CountUnseen(context);
            }
            state.ChoiceList.Clear();
            if (choice.ChoiceType == AugmentChoiceType.Breakthrough)
            {
                OpenBranches(context, choice.Kind);
                return;
            }
            state.DiscardedList.Clear();
            state.GradeBoost = false;
            state.SubDue = Math.Max(0, state.SubDue - 1);
            state.PendingLevels = Math.Max(0, state.PendingLevels - 1);
            state.Picks++;
            context.Chart.LastPickTime = context.Time;
            Apply(context, choice);
        }

        private static void Apply(CombatContext context, AugmentChoice choice)
        {
            var state = context.Augment;
            switch (choice.ChoiceType)
            {
                case AugmentChoiceType.Supplement:
                    ApplySupplement(context, choice.Kind, GameRoot.Instance.AugmentConfigDataContainer.Data);
                    return;
                case AugmentChoiceType.SkillUpgrade:
                    state.IdUpgradeDict[choice.Upgrade] = UpgradesOf(context, choice.Upgrade) + 1;
                    state.ShownUpgradeDict.Remove(choice.Kind);
                    break;
                case AugmentChoiceType.BreakthroughBranch:
                    state.BreakthroughSet.Add(choice.BreakthroughId);
                    state.Branching = AugmentKindType.None;
                    break;
                default:
                    if (choice.Kind == AugmentKindType.FirstAid)
                    {
                        var player = context.PlayerState;
                        var row = GameRoot.Instance.AugmentValueDataContainer.Get(AugmentKindType.FirstAid, AugmentValueType.Ratio);
                        player.Heal(player.MaxHp * SkillValues.FromSheet(AugmentValueType.Ratio, row.BaseValue));
                        GameManager.Instance.SoundMgr.PlaySoundEffect(SoundEffectType.HpRecover);
                        return;
                    }
                    Add(state, choice.Kind);
                    CountUtil(context, choice.Kind);
                    if (IsSub(choice.Kind))
                    {
                        state.SubPicks++;
                    }
                    break;
            }
            Fill(state, choice);
            CombatAugmentStats.Refresh(context);
        }

        private static AugmentKindType FirstWaiting(CombatContext context)
        {
            var list = context.Augment.BreakthroughWaitingList;
            return list.Count > 0 ? list[0] : AugmentKindType.None;
        }

        private const int BranchCount = 2;

        public static bool IsUtil(AugmentKindType kindType)
        {
            var data = GameRoot.Instance.AugmentDataContainer.Get(kindType);
            return data != null && data.AugmentCategoryType == AugmentCategoryType.Util;
        }

        public static bool IsSub(AugmentKindType kindType)
        {
            var data = GameRoot.Instance.AugmentDataContainer.Get(kindType);
            return data != null && data.AugmentCategoryType == AugmentCategoryType.Sub;
        }

        private static bool SubOpen(CombatContext context, AugmentData data, AugmentConfigData config)
        {
            if (context.Augment.SubPicks >= config.SubAugmentCount || context.SubList.Count == 0)
            {
                return false;
            }
            var side = SubSideOf(data.AugmentKindType);
            return side == 2 || CombatSquad.HasSide(context, side);
        }

        public static int SubSideOf(AugmentKindType kindType)
        {
            switch (kindType)
            {
                case AugmentKindType.LeftMainGun:
                case AugmentKindType.LeftStrength:
                    return 0;
                case AugmentKindType.RightMainGun:
                case AugmentKindType.RightStrength:
                    return 1;
                default:
                    return IsSub(kindType) ? 2 : -1;
            }
        }

        private static void DrawSubs(List<AugmentChoice> into, int count, AugmentKindType only = AugmentKindType.None)
        {
            for(int n = 0; n < count; ++n)
            {
                var total = 0d;
                for(int i = 0; i < _poolList.Count; ++i)
                {
                    if (IsSub(_poolList[i].Kind) && (only == AugmentKindType.None || _poolList[i].Kind == only))
                    {
                        total += _weightList[i];
                    }
                }
                if (total <= 0d)
                {
                    return;
                }
                var roll = RandomUtil.Value * total;
                var index = -1;
                for(int i = 0; i < _poolList.Count; ++i)
                {
                    if (IsSub(_poolList[i].Kind) == false || (only != AugmentKindType.None && _poolList[i].Kind != only))
                    {
                        continue;
                    }
                    index = i;
                    roll -= _weightList[i];
                    if (roll < 0d)
                    {
                        break;
                    }
                }
                Take(into, index);
            }
        }

        private static void CountUtil(CombatContext context, AugmentKindType kindType)
        {
            var state = context.Augment;
            if (IsUtil(kindType) == false)
            {
                return;
            }
            var count = GameRoot.Instance.AugmentConfigDataContainer.Data.UtilAugmentCount;
            state.UtilPicks++;
        }

        private static void OpenBranches(CombatContext context, AugmentKindType skillKind)
        {
            var state = context.Augment;
            state.KindTypeFillDict[skillKind] = FillsOf(state, skillKind) + 1;
            state.BreakthroughWaitingList.Remove(skillKind);
            state.Branching = skillKind;
            var preview = BranchPreview(context, skillKind);
            for(int i = 0; i < preview.Count; ++i)
            {
                state.ChoiceList.Add(AugmentChoice.OfBranch(skillKind, preview[i]));
            }
            state.BranchPreviewDict.Remove(skillKind);
        }

        public static IReadOnlyList<int> BranchPreview(CombatContext context, AugmentKindType skillKind)
        {
            var state = context.Augment;
            if (state.BranchPreviewDict.TryGetValue(skillKind, out var preview))
            {
                return preview;
            }
            preview = new List<int>(BranchCount);
            state.BranchPreviewDict[skillKind] = preview;
            var rows = GameRoot.Instance.SkillBreakthroughDataContainer.GetSkill(skillKind);
            var uniqueRow = GameRoot.Instance.SkillBreakthroughDataContainer.UniqueOf(skillKind);
            var unique = 0;
            for(int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                if (BranchOpen(context, skillKind, row) == false)
                {
                    continue;
                }
                if (row == uniqueRow)
                {
                    unique = row.Id;
                    continue;
                }
                preview.Add(row.Id);
            }
            RandomUtil.Shuffle(preview);
            var keep = unique != 0 ? BranchCount - 1 : BranchCount;
            while (preview.Count > keep)
            {
                preview.RemoveAt(preview.Count - 1);
            }
            if (unique != 0)
            {
                preview.Add(unique);
                RandomUtil.Shuffle(preview);
            }
            return preview;
        }

        private static bool BranchOpen(CombatContext context, AugmentKindType skillKind, SkillBreakthroughData row)
        {
            return row.UnlockLevel <= GameManager.Instance.SkillCardMgr.LevelOf(skillKind)
                && HasBreakthrough(context, row.Id) == false
                && (row.RequiredSkillBreakthroughType == SkillBreakthroughType.None
                    || HasBreakthroughType(context, row.RequiredSkillBreakthroughType));
        }

        private static bool HasOpenBranch(CombatContext context, AugmentKindType skillKind)
        {
            var rows = GameRoot.Instance.SkillBreakthroughDataContainer.GetSkill(skillKind);
            for(int i = 0; i < rows.Count; ++i)
            {
                if (BranchOpen(context, skillKind, rows[i]))
                {
                    return true;
                }
            }
            return false;
        }

        public static int BreakthroughStepOf(CombatContext context, AugmentKindType skillKind)
        {
            var every = GameRoot.Instance.AugmentConfigDataContainer.Data.BreakthroughEvery;
            return every > 0 ? FillsOf(context.Augment, skillKind) / every : 0;
        }

        private static void Fill(CombatAugmentState state, AugmentChoice choice)
        {
            var skill = choice.ChoiceType == AugmentChoiceType.BreakthroughBranch ? AugmentKindType.None : SkillOf(choice);
            if (skill == AugmentKindType.None)
            {
                return;
            }
            var fills = FillsOf(state, skill) + 1;
            state.KindTypeFillDict[skill] = fills;
            var config = GameRoot.Instance.AugmentConfigDataContainer.Data;
            var every = config.BreakthroughEvery;
            if (every > 0 && fills % every == every - 1 && fills / every < config.BreakthroughCount
                && state.BreakthroughWaitingList.Contains(skill) == false)
            {
                if (HasOpenBranch(GameManager.Instance.CombatMgr.Context, skill))
                {
                    state.BreakthroughWaitingList.Add(skill);
                }
                else
                {
                    state.KindTypeFillDict[skill] = every * config.BreakthroughCount;
                }
            }
        }

        public static int FillsOf(CombatAugmentState state, AugmentKindType skillKind)
        {
            return state.KindTypeFillDict.TryGetValue(skillKind, out var fills) ? fills : 0;
        }

        public static bool IsBranching(CombatContext context)
        {
            return context.Augment.Branching != AugmentKindType.None;
        }

        public static bool CanOfferSkill(CombatContext context, AugmentKindType skillKind)
        {
            return context.Augment.BreakthroughWaitingList.Contains(skillKind) == false;
        }

        public static AugmentKindType SkillOf(AugmentChoice choice)
        {
            switch (choice.ChoiceType)
            {
                case AugmentChoiceType.Skill:
                case AugmentChoiceType.SkillUpgrade:
                case AugmentChoiceType.Breakthrough:
                case AugmentChoiceType.BreakthroughBranch:
                    return choice.Kind;
                default:
                    return AugmentKindType.None;
            }
        }

        public static int GoldCargoAmount(CombatContext context)
        {
            var config = GameRoot.Instance.AugmentConfigDataContainer.Data;
            return config.GoldCargoBase + config.GoldCargoPerStage * Math.Max(1, context.Field.Stage);
        }

        public static bool IsMiddle(Enemy enemy)
        {
            return enemy.LegionBoss != null
                || enemy.Type == EnemyType.Boss;
        }

        public static bool IsElite(Enemy enemy)
        {
            return enemy.Elite != null || enemy.Type == EnemyType.LegionBoss;
        }

        public static float LevelScale(AugmentKindType kindType)
        {
            var config = GameRoot.Instance.AugmentConfigDataContainer.Data;
            var level = Math.Max(1, GameManager.Instance.SkillCardMgr.LevelOf(kindType));
            return 1f + config.CardLevelBonus * (level - 1);
        }

        public static int SkillSlotUnlockLevel(int slotIndex)
        {
            var config = GameRoot.Instance.AugmentConfigDataContainer.Data;
            var over = slotIndex + 1 - config.StartSkillSlotCount;
            return over > 0 ? over * config.SkillSlotUnlockLevelStep : 0;
        }

        public static int OpenSkillSlots(CombatContext context)
        {
            var config = GameRoot.Instance.AugmentConfigDataContainer.Data;
            var open = 0;
            while (open < config.SkillSlotCount && SkillSlotUnlockLevel(open) <= context.Augment.Level)
            {
                open++;
            }
            return open;
        }

        public static int SlotsUsed(CombatContext context, AugmentType augmentType)
        {
            var augments = GameRoot.Instance.AugmentDataContainer;
            var order = context.Augment.OrderList;
            var used = 0;
            for(int i = 0; i < order.Count; ++i)
            {
                var data = augments.Get(order[i]);
                if (data.AugmentType == augmentType && data.UsesSlot)
                {
                    used++;
                }
            }
            return used;
        }

        private static void Add(CombatAugmentState state, AugmentKindType kindType)
        {
            if (state.KindTypeStageDict.TryGetValue(kindType, out var stage))
            {
                state.KindTypeStageDict[kindType] = stage + 1;
                return;
            }
            state.KindTypeStageDict.Add(kindType, 1);
            state.OrderList.Add(kindType);
        }

        public const int SupplyWheelSize = 16;

        private static readonly List<AugmentChoice> _supplyList = new List<AugmentChoice>(3);

        private static readonly List<AugmentChoice> _decoyList = new List<AugmentChoice>(SupplyWheelSize);

        public static void QueueSupply(CombatContext context)
        {
            if (context.Augment.On)
            {
                context.Augment.PendingSupplies++;
            }
        }

        public static void DraftSupply(CombatContext context)
        {
            var state = context.Augment;
            var root = GameRoot.Instance;
            var config = root.AugmentConfigDataContainer.Data;
            CollectCandidates(context, config);
            ExcludeChoiceType(AugmentChoiceType.Breakthrough);
            ExcludeChoiceType(AugmentChoiceType.BreakthroughBranch);
            var count = RollSupplyCount(config);
            var slotsLeft = OpenSkillSlots(context) - SlotsUsed(context, AugmentType.Skill);
            var utilLeft = config.UtilAugmentCount - 1 - state.UtilPicks;
            _supplyList.Clear();
            for(int i = 0; i < count; ++i)
            {
                // 증강만 담는다. 남은 증강이 없으면 그 장은 없다
                if (DrawGraded(_supplyList, RollSupplyGrade(EnemyType.SupplySlime)) == false
                    && DrawGraded(_supplyList, AugmentGradeType.Rare) == false)
                {
                    break;
                }
                var drawn = _supplyList[_supplyList.Count - 1];
                if (drawn.ChoiceType == AugmentChoiceType.Skill && root.AugmentDataContainer.Get(drawn.Kind).UsesSlot && --slotsLeft <= 0)
                {
                    ExcludeChoiceType(AugmentChoiceType.Skill);
                }
                if (IsUtil(drawn.Kind) && --utilLeft <= 0)
                {
                    for(int k = _poolList.Count - 1; k >= 0; --k)
                    {
                        if (IsUtil(_poolList[k].Kind))
                        {
                            RemoveAt(k);
                        }
                    }
                }
            }
            count = _supplyList.Count;
            state.SupplyCount = count;
            state.SupplyWheelList.Clear();
            if (count == 0)
            {
                return;
            }
            if (context.Field.SupplyGuide)
            {
                GuaranteeSupplySkill(context, config);
            }
            _decoyList.Clear();
            DrawInto(_decoyList, SupplyWheelSize - count, false);
            for(int i = 0; _decoyList.Count < SupplyWheelSize - count; ++i)
            {
                _decoyList.Add(_decoyList.Count > 0 ? _decoyList[i] : _supplyList[i % count]);
            }
            RandomUtil.Shuffle(_decoyList);
            state.SupplyPin = RandomUtil.Range(0, SupplyWheelSize);
            for(int i = 0; i < SupplyWheelSize; ++i)
            {
                var offset = (i - state.SupplyPin + SupplyWheelSize) % SupplyWheelSize;
                state.SupplyWheelList.Add(offset < count ? _supplyList[offset] : _decoyList[offset - count]);
            }
        }

        private static void GuaranteeSupplySkill(CombatContext context, AugmentConfigData config)
        {
            for(int i = 0; i < _supplyList.Count; ++i)
            {
                if (_supplyList[i].ChoiceType == AugmentChoiceType.Skill || _supplyList[i].ChoiceType == AugmentChoiceType.SkillUpgrade)
                {
                    return;
                }
            }
            var kinds = new[] { AugmentChoiceType.Skill, AugmentChoiceType.SkillUpgrade };
            for(int k = 0; k < kinds.Length; ++k)
            {
                CollectCandidates(context, config);
                for(int i = _poolList.Count - 1; i >= 0; --i)
                {
                    if (_poolList[i].ChoiceType != kinds[k])
                    {
                        RemoveAt(i);
                    }
                }
                _decoyList.Clear();
                DrawInto(_decoyList, 1, false);
                if (_decoyList.Count > 0)
                {
                    _supplyList[0] = _decoyList[0];
                    break;
                }
            }
            CollectCandidates(context, config);
            ExcludeChoiceType(AugmentChoiceType.Breakthrough);
            ExcludeChoiceType(AugmentChoiceType.BreakthroughBranch);
            for(int i = 0; i < _supplyList.Count; ++i)
            {
                for(int j = _poolList.Count - 1; j >= 0; --j)
                {
                    if (_poolList[j].ChoiceType == _supplyList[i].ChoiceType && _poolList[j].Kind == _supplyList[i].Kind)
                    {
                        RemoveAt(j);
                    }
                }
            }
        }

        public static void AcquireSupply(CombatContext context)
        {
            var state = context.Augment;
            state.PendingSupplies = Math.Max(0, state.PendingSupplies - 1);
            for(int i = 0; i < state.SupplyCount && i < state.SupplyWheelList.Count; ++i)
            {
                Apply(context, state.SupplyWheelList[(state.SupplyPin + i) % state.SupplyWheelList.Count]);
            }
            state.SupplyWheelList.Clear();
            state.SupplyCount = 0;
        }

        private static int RollSupplyCount(AugmentConfigData config)
        {
            var first = (double)config.SupplyCountWeight1;
            var second = (double)config.SupplyCountWeight2;
            var total = first + second + config.SupplyCountWeight3;
            if (total <= 0d)
            {
                return 1;
            }
            var roll = RandomUtil.Value * total;
            return roll < first ? 1 : roll < first + second ? 2 : 3;
        }

        private static void ExcludeChoiceType(AugmentChoiceType choiceType)
        {
            for(int i = _poolList.Count - 1; i >= 0; --i)
            {
                if (_poolList[i].ChoiceType == choiceType)
                {
                    RemoveAt(i);
                }
            }
        }

        public static AugmentGradeType GradeOf(AugmentChoice choice)
        {
            switch (choice.ChoiceType)
            {
                case AugmentChoiceType.SkillUpgrade:
                    return AugmentGradeType.Common;
                case AugmentChoiceType.Breakthrough:
                case AugmentChoiceType.BreakthroughBranch:
                    return AugmentGradeType.Rare;
                default:
                    return GameRoot.Instance.AugmentDataContainer.Get(choice.Kind).AugmentGradeType;
            }
        }

        private static AugmentGradeType RollSupplyGrade(EnemyType enemyType)
        {
            var rows = GameRoot.Instance.SupplyGradeWeightDataContainer.Of(enemyType);
            var total = 0d;
            for(int i = 0; i < rows.Count; ++i)
            {
                total += rows[i].Weight;
            }
            if (total <= 0d)
            {
                return AugmentGradeType.Common;
            }
            var roll = RandomUtil.Value * total;
            for(int i = 0; i < rows.Count; ++i)
            {
                roll -= rows[i].Weight;
                if (roll < 0d)
                {
                    return rows[i].AugmentGradeType;
                }
            }
            return rows[rows.Count - 1].AugmentGradeType;
        }

        private static AugmentGradeType RollGrade(CombatContext context, bool boosted)
        {
            var root = GameRoot.Instance;
            var level = root.DifficultyDataContainer.AllValueList[context.Field.ModeIndex].StageLevelType;
            var rows = root.AugmentGradeDataContainer.AllValueList;
            var total = 0d;
            for(int i = 0; i < rows.Count; ++i)
            {
                total += GradeWeight(rows[i], level, boosted);
            }
            if (total <= 0d)
            {
                return AugmentGradeType.Common;
            }
            var roll = RandomUtil.Value * total;
            for(int i = 0; i < rows.Count; ++i)
            {
                roll -= GradeWeight(rows[i], level, boosted);
                if (roll < 0d)
                {
                    return rows[i].AugmentGradeType;
                }
            }
            return rows[rows.Count - 1].AugmentGradeType;
        }

        private static double GradeWeight(AugmentGradeData row, StageLevelType level, bool boosted)
        {
            var weight = GameRoot.Instance.AugmentGradeWeightDataContainer.Weight(level, row.AugmentGradeType);
            weight = boosted ? weight * row.AfterEliteMultiplier : weight;
            return weight;
        }

        private static bool DrawGraded(List<AugmentChoice> into, AugmentGradeType grade)
        {
            for(int g = (int)grade; g >= (int)AugmentGradeType.Common; --g)
            {
                if (DrawOne(into, (AugmentGradeType)g, false))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool DrawOne(List<AugmentChoice> into, AugmentGradeType grade, bool skillsOnly)
        {
            var total = 0d;
            for(int i = 0; i < _poolList.Count; ++i)
            {
                if (_gradeList[i] == grade && (skillsOnly == false || _poolList[i].ChoiceType == AugmentChoiceType.Skill))
                {
                    total += _weightList[i];
                }
            }
            if (total <= 0d)
            {
                return false;
            }
            var roll = RandomUtil.Value * total;
            var index = -1;
            for(int i = 0; i < _poolList.Count; ++i)
            {
                if (_gradeList[i] != grade || (skillsOnly && _poolList[i].ChoiceType != AugmentChoiceType.Skill))
                {
                    continue;
                }
                index = i;
                roll -= _weightList[i];
                if (roll < 0d)
                {
                    break;
                }
            }
            Take(into, index);
            return true;
        }

        private static void Exclude(List<AugmentChoice> discarded)
        {
            for(int i = _poolList.Count - 1; i >= 0; --i)
            {
                if (discarded.Contains(_poolList[i]))
                {
                    RemoveAt(i);
                }
            }
        }

        private static bool IsSkillish(AugmentChoiceType type)
        {
            return type == AugmentChoiceType.Skill || type == AugmentChoiceType.SkillUpgrade
                || type == AugmentChoiceType.Breakthrough || type == AugmentChoiceType.BreakthroughBranch;
        }

        private static bool HasSkillish(List<AugmentChoice> list)
        {
            for(int i = 0; i < list.Count; ++i)
            {
                if (IsSkillish(list[i].ChoiceType))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool DrawSkillish(List<AugmentChoice> into)
        {
            var total = 0d;
            for(int i = 0; i < _poolList.Count; ++i)
            {
                if (IsSkillish(_poolList[i].ChoiceType))
                {
                    total += _weightList[i];
                }
            }
            if (total <= 0d)
            {
                return false;
            }
            var roll = RandomUtil.Value * total;
            var index = -1;
            for(int i = 0; i < _poolList.Count; ++i)
            {
                if (IsSkillish(_poolList[i].ChoiceType) == false)
                {
                    continue;
                }
                index = i;
                roll -= _weightList[i];
                if (roll < 0d)
                {
                    break;
                }
            }
            Take(into, index);
            return true;
        }

        private static void Take(List<AugmentChoice> into, int index)
        {
            var choice = _poolList[index];
            into.Add(choice);
            RemoveAt(index);
            var skill = SkillOf(choice);
            for(int i = _poolList.Count - 1; skill != AugmentKindType.None && i >= 0; --i)
            {
                if (SkillOf(_poolList[i]) == skill)
                {
                    RemoveAt(i);
                }
            }
        }

        private static bool SharesDeck(AugmentKindType a, AugmentKindType b)
        {
            var root = GameRoot.Instance;
            var first = root.AugmentDataContainer.Get(a).Skill;
            var second = root.AugmentDataContainer.Get(b).Skill;
            if (first == null || second == null)
            {
                return false;
            }
            var decks = root.SkillDeckDataContainer;
            var mine = decks.OfSkill(first.Id);
            var other = decks.OfSkill(second.Id);
            for(int i = 0; mine != null && other != null && i < mine.Count; ++i)
            {
                for(int r = 0; r < other.Count; ++r)
                {
                    if (mine[i].DeckKey == other[r].DeckKey)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static int OverlapIndex(List<AugmentChoice> choices)
        {
            for(int j = 1; j < choices.Count; ++j)
            {
                var kindJ = SkillOf(choices[j]);
                for(int i = 0; kindJ != AugmentKindType.None && i < j; ++i)
                {
                    var kindI = SkillOf(choices[i]);
                    if (kindI != AugmentKindType.None && SharesDeck(kindI, kindJ))
                    {
                        return j;
                    }
                }
            }
            return -1;
        }

        private static void SplitSameDeck(CombatContext context, CombatAugmentState state, AugmentConfigData config)
        {
            var choices = state.ChoiceList;
            if (choices.Count < config.ChoiceCount)
            {
                return;
            }
            for(int pass = 0; pass < config.ChoiceCount; ++pass)
            {
                var index = OverlapIndex(choices);
                if (index < 0)
                {
                    return;
                }
                var removed = choices[index];
                choices.RemoveAt(index);
                for(int i = _poolList.Count - 1; i >= 0; --i)
                {
                    var kind = SkillOf(_poolList[i]);
                    for(int c = 0; kind != AugmentKindType.None && c < choices.Count; ++c)
                    {
                        var other = SkillOf(choices[c]);
                        if (other != AugmentKindType.None && SharesDeck(other, kind))
                        {
                            RemoveAt(i);
                            break;
                        }
                    }
                }
                if (DrawGraded(choices, RollGrade(context, state.GradeBoost)) == false && DrawAnyGrade(choices) == false)
                {
                    choices.Insert(index, removed);
                    break;
                }
            }
            for(int pass = 0; pass < config.ChoiceCount; ++pass)
            {
                var extra = ExtraGrowthIndex(choices);
                if (extra < 0)
                {
                    return;
                }
                var removed = choices[extra];
                choices.RemoveAt(extra);
                for(int i = _poolList.Count - 1; i >= 0; --i)
                {
                    var kind = SkillOf(_poolList[i]);
                    var drop = kind == AugmentKindType.None;
                    for(int c = 0; drop == false && c < choices.Count; ++c)
                    {
                        var other = SkillOf(choices[c]);
                        drop = other != AugmentKindType.None && SharesDeck(other, kind);
                    }
                    if (drop)
                    {
                        RemoveAt(i);
                    }
                }
                if (DrawGraded(choices, RollGrade(context, state.GradeBoost)) == false && DrawAnyGrade(choices) == false)
                {
                    choices.Insert(extra, removed);
                    return;
                }
            }
        }

        private static int ExtraGrowthIndex(List<AugmentChoice> choices)
        {
            var count = 0;
            var last = -1;
            for(int i = 0; i < choices.Count; ++i)
            {
                var choice = choices[i];
                if (choice.ChoiceType != AugmentChoiceType.Stat && choice.ChoiceType != AugmentChoiceType.Attack)
                {
                    continue;
                }
                count++;
                if (choice.Kind != AugmentKindType.MainGun && IsSub(choice.Kind) == false)
                {
                    last = i;
                }
            }
            return count >= 2 ? last : -1;
        }

        private static bool DrawAnyGrade(List<AugmentChoice> into)
        {
            var grades = (AugmentGradeType[])global::System.Enum.GetValues(typeof(AugmentGradeType));
            for(int i = grades.Length - 1; i >= 0; --i)
            {
                if (DrawOne(into, grades[i], false))
                {
                    return true;
                }
            }
            return false;
        }

        private static void RemoveAt(int index)
        {
            _poolList.RemoveAt(index);
            _weightList.RemoveAt(index);
            _gradeList.RemoveAt(index);
        }

        private static void DrawInto(List<AugmentChoice> into, int count, bool skillsOnly)
        {
            while (into.Count < count)
            {
                var total = 0d;
                for(int i = 0; i < _poolList.Count; ++i)
                {
                    if (skillsOnly == false || _poolList[i].ChoiceType == AugmentChoiceType.Skill)
                    {
                        total += _weightList[i];
                    }
                }
                if (total <= 0d)
                {
                    return;
                }
                var roll = RandomUtil.Value * total;
                var index = -1;
                for(int i = 0; i < _poolList.Count; ++i)
                {
                    if (skillsOnly && _poolList[i].ChoiceType != AugmentChoiceType.Skill)
                    {
                        continue;
                    }
                    index = i;
                    roll -= _weightList[i];
                    if (roll < 0d)
                    {
                        break;
                    }
                }
                Take(into, index);
            }
        }

        private static void ApplySupplement(CombatContext context, AugmentKindType kindType, AugmentConfigData config)
        {
            switch (kindType)
            {
                case AugmentKindType.GoldCargo:
                    context.Run.Gold += GoldCargoAmount(context);
                    break;
                case AugmentKindType.RepairKit:
                    var player = context.PlayerState;
                    player.Heal((float)(player.MaxHp * config.RepairKitFraction * context.Stats.HealAmount));
                    GameManager.Instance.SoundMgr.PlaySoundEffect(SoundEffectType.HpRecover);
                    break;
                case AugmentKindType.UltimateRefill:
                    GameManager.Instance.ElpisMgr.AddGaugeFlat((float)(GameRoot.Instance.UltimateConfigDataContainer.Data.GaugeFull * config.UltimateRefillFraction));
                    break;
            }
        }

        public static void Reroll(CombatContext context, int keepRow = -1)
        {
            var state = context.Augment;
            if (state.ChoiceList2.Count > 0)
            {
                if (keepRow != 0)
                {
                    Discard(state, state.ChoiceList);
                }
                if (keepRow != 1)
                {
                    Discard(state, state.ChoiceList2);
                }
                DraftPair(context, keepRow);
                return;
            }
            for(int i = 0; i < state.ChoiceList.Count; ++i)
            {
                if (state.ChoiceList[i].ChoiceType != AugmentChoiceType.Supplement)
                {
                    state.DiscardedList.Add(state.ChoiceList[i]);
                }
            }
            Draft(context);
        }

        private static bool _statFillPass;

        private static void CollectCandidates(CombatContext context, AugmentConfigData config, bool guideFill = false)
        {
            _poolList.Clear();
            _weightList.Clear();
            _gradeList.Clear();

            var root = GameRoot.Instance;
            var augments = root.AugmentDataContainer;
            var skillCards = GameManager.Instance.SkillCardMgr;

            var skillSlotLeft = SlotsUsed(context, AugmentType.Skill) < OpenSkillSlots(context);
            var guidePool = CombatTutorials.IsGuideStage(context);
            var skillSource = SkillSource(context, guidePool);
            var recommendMultiplier = root.ZoneDataContainer.GetByStage(context.Field.Stage).RecommendSkillWeightMultiplier;
            RunRecommend.Build(context.Field.Stage, _recommendList);
            for(int i = 0; i < skillSource.Count; ++i)
            {
                var kind = skillSource[i];
                if (kind == AugmentKindType.None
                    || (guidePool == false && ExclusiveWeapons.IsExclusive(kind) == false && skillCards.IsOwned(kind) == false))
                {
                    continue;
                }
                if (CanOfferSkill(context, kind) == false)
                {
                    continue;
                }
                if (Has(context, kind) == false)
                {
                    if (skillSlotLeft)
                    {
                        Offer(AugmentChoice.Of(AugmentChoiceType.Skill, kind),
                            (config.SkillWeight * Concentrate(context, config, kind, recommendMultiplier) + UnseenBonus(context, config, kind))
                            * NewSubWeight(context, config, kind));
                    }
                    continue;
                }
                if (PickUpgrade(context, kind, out var upgrade))
                {
                    Offer(AugmentChoice.OfUpgrade(kind, upgrade.Id), config.SkillUpgradeWeight * Concentrate(context, config, kind, recommendMultiplier));
                }
            }

            var locked = config.PoolLockWhenSkillSlotsFull && skillSlotLeft == false;
            if ((guidePool && guideFill == false) || (locked && _statFillPass == false))
            {
                return;
            }

            var all = augments.AllValueList;
            var utilOpen = context.Augment.UtilPicks < config.UtilAugmentCount;
            for(int i = 0; i < all.Count; ++i)
            {
                var data = all[i];
                if (StageOf(context, data.AugmentKindType) >= data.MaxStage
                    || (utilOpen == false && IsUtil(data.AugmentKindType)))
                {
                    continue;
                }
                if (data.AugmentCategoryType == AugmentCategoryType.Sub)
                {
                    if (SubOpen(context, data, config))
                    {
                        Offer(AugmentChoice.Of(AugmentChoiceType.Stat, data.AugmentKindType),
                            context.Augment.RecentUtilList.Contains(data.AugmentKindType) ? config.SubAugmentWeight * config.RecentUtilCardWeightMultiplier : config.SubAugmentWeight);
                    }
                    continue;
                }
                switch (data.AugmentType)
                {
                    case AugmentType.Stat:
                        Offer(AugmentChoice.Of(AugmentChoiceType.Stat, data.AugmentKindType),
                            context.Augment.RecentUtilList.Contains(data.AugmentKindType) ? config.UtilAugmentWeight * config.RecentUtilCardWeightMultiplier : config.UtilAugmentWeight);
                        break;
                    case AugmentType.Contract:
                        if (ContractOpen(context))
                        {
                            Offer(AugmentChoice.Of(AugmentChoiceType.Stat, data.AugmentKindType), config.UtilAugmentWeight);
                        }
                        break;
                }
            }

            if (_statFillPass)
            {
                for(int i = _poolList.Count - 1; i >= 0; --i)
                {
                    if (_poolList[i].ChoiceType != AugmentChoiceType.Stat)
                    {
                        RemoveAt(i);
                    }
                }
            }
        }

        private static readonly List<AugmentKindType> _sourceList = new List<AugmentKindType>(8);

        private static IReadOnlyList<AugmentKindType> SkillSource(CombatContext context, bool guidePool)
        {
            _sourceList.Clear();
            var common = guidePool ? CombatTutorials.GuideSkills() : GameManager.Instance.SkillCardMgr.OwnedSkillList;
            for(int i = 0; i < common.Count; ++i)
            {
                if (ExclusiveWeapons.IsExclusive(common[i]) == false)
                {
                    _sourceList.Add(common[i]);
                }
            }
            for(int i = 0; i < context.SquadList.Count; ++i)
            {
                var kind = ExclusiveWeapons.SkillOf(context.SquadList[i]);
                if (kind != AugmentKindType.None && _sourceList.Contains(kind) == false)
                {
                    _sourceList.Add(kind);
                }
            }
            return _sourceList;
        }

        public static bool TryUpgradeChoice(CombatContext context, AugmentKindType skillKind, out AugmentChoice choice)
        {
            choice = default;
            if (CanOfferSkill(context, skillKind) == false || PickUpgrade(context, skillKind, out var upgrade) == false)
            {
                return false;
            }
            choice = AugmentChoice.OfUpgrade(skillKind, upgrade.Id);
            return true;
        }

        private static double Concentrate(CombatContext context, AugmentConfigData config, AugmentKindType kind, double recommendMultiplier)
        {
            var owned = 1d + Math.Min(FillsOf(context.Augment, kind) * config.OwnedSkillCardWeightStep, config.OwnedSkillCardWeightCap);
            return _recommendList.Contains(kind) ? owned * recommendMultiplier : owned;
        }

        public static bool InUpgradeBand(CombatContext context, SkillUpgradeData row)
        {
            return InUpgradeBand(row, FillsOf(context.Augment, row.AugmentKindType) + 1);
        }

        private static bool InUpgradeBand(SkillUpgradeData row, int order)
        {
            return order >= row.FromCardOrder && order <= row.ToCardOrder;
        }

        private static bool PickUpgrade(CombatContext context, AugmentKindType skillKind, out SkillUpgradeData picked)
        {
            return PickUpgrade(context, skillKind, FillsOf(context.Augment, skillKind) + 1, out picked);
        }

        private static bool PickUpgrade(CombatContext context, AugmentKindType skillKind, int order, out SkillUpgradeData picked)
        {
            var upgrades = GameRoot.Instance.SkillUpgradeDataContainer.GetSkill(skillKind);
            var boost = GameRoot.Instance.AugmentConfigDataContainer.Data.SkillUpgradePickedWeightMultiplier;
            var resting = RestingUpgrade(context, skillKind);
            var total = 0d;
            for(int i = 0; i < upgrades.Count; ++i)
            {
                if (InUpgradeBand(upgrades[i], order) && upgrades[i].Id != resting)
                {
                    total += UpgradesOf(context, upgrades[i].Id) > 0 ? boost : 1d;
                }
            }
            var roll = RandomUtil.Value * total;
            picked = null;
            for(int i = 0; i < upgrades.Count && total > 0d; ++i)
            {
                if (InUpgradeBand(upgrades[i], order) == false || upgrades[i].Id == resting)
                {
                    continue;
                }
                picked = upgrades[i];
                roll -= UpgradesOf(context, upgrades[i].Id) > 0 ? boost : 1d;
                if (roll < 0d)
                {
                    break;
                }
            }
            return picked != null;
        }

        public static int RestingUpgrade(CombatContext context, AugmentKindType skillKind)
        {
            if (context.Augment.ShownUpgradeDict.TryGetValue(skillKind, out var shown) == false)
            {
                return 0;
            }
            var upgrades = GameRoot.Instance.SkillUpgradeDataContainer.GetSkill(skillKind);
            for(int i = 0; i < upgrades.Count; ++i)
            {
                if (upgrades[i].Id != shown && InUpgradeBand(context, upgrades[i]))
                {
                    return shown;
                }
            }
            return 0;
        }

        private static void RememberShown(CombatAugmentState state)
        {
            if (_pairExtra == null)
            {
                state.ShownUpgradeDict.Clear();
            }
            for(int i = 0; i < state.ChoiceList.Count; ++i)
            {
                var choice = state.ChoiceList[i];
                if (choice.ChoiceType == AugmentChoiceType.SkillUpgrade)
                {
                    state.ShownUpgradeDict[choice.Kind] = choice.Upgrade;
                }
            }
        }

        private static readonly HashSet<AugmentValueType> NumberValueSet = new HashSet<AugmentValueType>
        {
            AugmentValueType.Ratio, AugmentValueType.Interval, AugmentValueType.CriticalChance, AugmentValueType.CriticalDamage,
        };

        private static bool IsTrait(int upgradeId)
        {
            var rows = GameRoot.Instance.SkillUpgradeValueDataContainer.GetUpgrade(upgradeId);
            for(int i = 0; i < rows.Count; ++i)
            {
                if (NumberValueSet.Contains(rows[i].AugmentValueType) == false)
                {
                    return true;
                }
            }
            return false;
        }

        private static void EnsureTraitCard(CombatContext context, CombatAugmentState state)
        {
            var choices = state.ChoiceList;
            for(int i = 0; i < choices.Count; ++i)
            {
                var type = choices[i].ChoiceType;
                if (type == AugmentChoiceType.Skill || type == AugmentChoiceType.Breakthrough || type == AugmentChoiceType.BreakthroughBranch
                    || (type == AugmentChoiceType.SkillUpgrade && IsTrait(choices[i].Upgrade)))
                {
                    return;
                }
            }
            var at = -1;
            var trait = 0;
            for(int i = 0; i < choices.Count; ++i)
            {
                if (choices[i].ChoiceType != AugmentChoiceType.SkillUpgrade)
                {
                    continue;
                }
                var kind = choices[i].Kind;
                var upgrades = GameRoot.Instance.SkillUpgradeDataContainer.GetSkill(kind);
                var id = 0;
                for(int u = 0; u < upgrades.Count && id == 0; ++u)
                {
                    if (InUpgradeBand(context, upgrades[u]) && IsTrait(upgrades[u].Id)
                        && state.DiscardedList.Contains(AugmentChoice.OfUpgrade(kind, upgrades[u].Id)) == false)
                    {
                        id = upgrades[u].Id;
                    }
                }
                if (id == 0)
                {
                    continue;
                }
                var shownTrait = state.ShownUpgradeDict.TryGetValue(kind, out var shown) && IsTrait(shown);
                if (at < 0 || shownTrait == false)
                {
                    at = i;
                    trait = id;
                }
                if (shownTrait == false)
                {
                    break;
                }
            }
            if (at >= 0)
            {
                choices[at] = AugmentChoice.OfUpgrade(choices[at].Kind, trait);
            }
        }

        private static bool ContractOpen(CombatContext context)
        {
            var root = GameRoot.Instance;
            if (GameManager.Instance.DifficultyMgr.CurDifficulty == 0
                && root.ZoneDataContainer.GetByStage(context.Field.Stage).ChapterNumber == 1)
            {
                return false;
            }
            var order = context.Augment.OrderList;
            for(int i = 0; i < order.Count; ++i)
            {
                var data = root.AugmentDataContainer.Get(order[i]);
                if (data != null && data.AugmentType == AugmentType.Contract)
                {
                    return false;
                }
            }
            return true;
        }

        private static void Offer(AugmentChoice choice, double weight)
        {
            _poolList.Add(choice);
            _weightList.Add(weight);
            _gradeList.Add(GradeOf(choice));
        }

        public static void Grant(CombatContext context, AugmentChoice choice)
        {
            Apply(context, choice);
        }

        public static void Revoke(CombatContext context, AugmentKindType skillKind)
        {
            var state = context.Augment;
            var root = GameRoot.Instance;
            Remove(state, skillKind);
            state.BranchPreviewDict.Remove(skillKind);
            state.ShownUpgradeDict.Remove(skillKind);
            var breakthroughs = root.SkillBreakthroughDataContainer.GetSkill(skillKind);
            for(int i = 0; i < breakthroughs.Count; ++i)
            {
                state.BreakthroughSet.Remove(breakthroughs[i].Id);
            }
            var upgrades = root.SkillUpgradeDataContainer.GetSkill(skillKind);
            for(int i = 0; i < upgrades.Count; ++i)
            {
                state.IdUpgradeDict.Remove(upgrades[i].Id);
            }
            CombatAugmentStats.Refresh(context);
        }

        private static void Remove(CombatAugmentState state, AugmentKindType kindType)
        {
            state.KindTypeStageDict.Remove(kindType);
            state.OrderList.Remove(kindType);
        }
    }
}
