using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;

namespace Game.Combat
{
    public static class CombatTutorials
    {
        public const int GuideStage = 1;

        public static bool IsGuideStage(CombatContext context)
        {
            return context.Sandbox == false && context.Field.Stage == GuideStage && context.Field.ModeIndex == 0;
        }

        public static void BeginArrive(CombatContext context)
        {
            var field = context.Field;
            field.ArriveGuide = IsGuideStage(context) && GameManager.Instance.SaveMgr.IsTutorialPending(TutorialType.StageOneTalk);
        }

        public static void TickArrive(CombatContext context, float dt)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var field = context.Field;
            if (field.ArriveGuide == false)
            {
                return;
            }
            var step = dt * (combatMotionStyleData.ArriveZoomScale - 1f) / Math.Max(0.01f, combatMotionStyleData.ArriveZoomSeconds);
            if (field.IntroT > 0f)
            {
                field.ArriveZoom = Math.Min(combatMotionStyleData.ArriveZoomScale, field.ArriveZoom + step);
            }
            else
            {
                field.ArriveZoom = Math.Max(1f, field.ArriveZoom - step);
                if (field.ArriveShaken == false && FirstEnemy(context) != null)
                {
                    field.ArriveShaken = true;
                    CombatFx.Shake(context, CombatShakeType.TutorialEnemyArrive);
                }
            }
        }

        public static bool UltimateShown(CombatContext context)
        {
            return IsGuideStage(context) == false || context.Field.UltimateRevealed
                || GameManager.Instance.SaveMgr.IsTutorialPending(TutorialType.LastCrowdUltimate) == false;
        }

        public static bool IntroDue(CombatContext context)
        {
            var chart = context.Chart;
            var config = GameRoot.Instance.WaveConfigDataContainer.Data;
            return context.Field.IntroT <= 0f && chart.WaveNumber >= config.UltimateGuideFromWave
                && UnityEngine.Time.unscaledTime - context.Field.LevelUpPickedAt >= config.UltimateGuideCardGapSeconds;
        }

        public static bool CrowdArrived(CombatContext context)
        {
            var chart = context.Chart;
            var field = context.Field;
            if (field.IntroT > 0f)
            {
                return false;
            }
            var config = GameRoot.Instance.WaveConfigDataContainer.Data;
            var shown = 0;
            var alive = 0;
            var past = 0;
            var lineY = FieldWorld.ViewY0(context) + CombatContext.ViewH * config.UltimateGuideLineRatio;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e.Dead)
                {
                    continue;
                }
                alive++;
                if (FieldWorld.OffView(context, e.X, e.Y, 0f) == false)
                {
                    shown++;
                }
                if (e.Y >= lineY)
                {
                    past++;
                }
            }
            if (alive == 0 || past < alive * config.UltimateGuideArrivedRatio)
            {
                return false;
            }
            return shown >= config.UltimateGuideMinEnemies || (chart.FinalNode && shown > 0);
        }

        public static void NoticePickup(CombatContext context, FieldPickup pickup)
        {
            if (context.Sandbox)
            {
                return;
            }
            switch (pickup.Kind)
            {
                case ArenaPickupType.HealingCore:
                    Notice(context, CombatNoticeType.HealingCore);
                    return;
            }
        }

        public static void NoticeFirstKill(CombatContext context)
        {
            if (IsGuideStage(context))
            {
                return;
            }
            Notice(context, CombatNoticeType.FirstKill);
        }

        public static void Notice(CombatContext context, CombatNoticeType noticeType)
        {
            var combatNoticeData = GameRoot.Instance.CombatNoticeDataContainer.GetByType(noticeType);
            if (context.Sandbox || combatNoticeData == null)
            {
                return;
            }
            if (combatNoticeData.Repeat == false)
            {
                var save = GameManager.Instance.SaveMgr;
                if (save.IsTutorialPending(combatNoticeData.TutorialType) == false)
                {
                    return;
                }
                HoldNotice(save, noticeType, combatNoticeData.TutorialType);
            }
            Notice(context, combatNoticeData.Text, noticeType == CombatNoticeType.FirstEnemy);
        }

        private static void HoldNotice(SaveManager save, CombatNoticeType noticeType, TutorialType tutorialType)
        {
            switch (noticeType)
            {
                case CombatNoticeType.FirstHurt:
                case CombatNoticeType.FirstDivisionBoss:
                case CombatNoticeType.FirstLegionBoss:
                case CombatNoticeType.FirstWeakEnemy:
                    save.CompleteTutorial(tutorialType);
                    save.Save();
                    return;
            }
            save.HoldRunTutorial(tutorialType);
        }

        public static void Notice(CombatContext context, CombatNoticeType noticeType, object arg)
        {
            var combatNoticeData = GameRoot.Instance.CombatNoticeDataContainer.GetByType(noticeType);
            if (context.Sandbox || combatNoticeData == null)
            {
                return;
            }
            var save = GameManager.Instance.SaveMgr;
            if (combatNoticeData.Repeat == false)
            {
                if (save.IsTutorialPending(combatNoticeData.TutorialType) == false)
                {
                    return;
                }
                HoldNotice(save, noticeType, combatNoticeData.TutorialType);
            }
            Notice(context, string.Format(combatNoticeData.Text, arg), false);
        }

        public static void Notice(CombatContext context, string text, bool front = false)
        {
            if (context.Sandbox)
            {
                return;
            }
            var field = context.Field;
            if (field.NoticeList.Count == 0 || front)
            {
                field.NoticeAge = 0f;
            }
            if (front)
            {
                field.NoticeList.Insert(0, text);
                return;
            }
            field.NoticeList.Add(text);
        }

        public static void TickFirstSeen(CombatContext context, float dt)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var field = context.Field;
            if (field.NoticeList.Count > 0 && field.BannerHold == false)
            {
                field.NoticeAge += dt;
                if (field.NoticeAge >= combatMotionStyleData.FirstSeenSeconds)
                {
                    field.NoticeList.RemoveAt(0);
                    field.NoticeAge = 0f;
                }
            }
            if (context.Run.Combo > 1 && context.Augment.PendingLevels == 0)
            {
                Notice(context, CombatNoticeType.Combo);
            }
            TickStageNotice(context);
            TickHurtFirstSeen(context);
            TickBossFirstSeen(context);
            TickWeakFirstSeen(context);
        }

        private static void TickWeakFirstSeen(CombatContext context)
        {
            if (context.Sandbox || NoticePending(CombatNoticeType.FirstWeakEnemy) == false
                || GameManager.Instance.UnlockMgr.IsUnlocked(SystemUnlockType.ElementEnhance) == false)
            {
                return;
            }
            var element = context.PlayerState.Element;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e.Dead || FieldWorld.OffVisible(context, e.X, e.Y, 0f))
                {
                    continue;
                }
                if (ElementMatchup.Multiplier(context, element, e) > 1f)
                {
                    Notice(context, CombatNoticeType.FirstWeakEnemy);
                    return;
                }
            }
        }

        private static bool NoticePending(CombatNoticeType noticeType)
        {
            var row = GameRoot.Instance.CombatNoticeDataContainer.GetByType(noticeType);
            return row != null && GameManager.Instance.SaveMgr.IsTutorialPending(row.TutorialType);
        }

        private static void TickHurtFirstSeen(CombatContext context)
        {
            if (context.Sandbox)
            {
                return;
            }
            var player = context.PlayerState;
            if (player.MaxHp > 0f && player.Hp < player.MaxHp && player.Hp > 0f && NoticePending(CombatNoticeType.FirstHurt))
            {
                Notice(context, CombatNoticeType.FirstHurt);
                FieldPickups.DropTutorialHeart(context, player.X, context.Field.CamY - CombatContext.VisibleHeight * 0.5f);
            }
        }

        private static void TickBossFirstSeen(CombatContext context)
        {
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e.Dead || FieldWorld.OffVisible(context, e.X, e.Y, 0f))
                {
                    continue;
                }
                if (e.LegionBoss != null)
                {
                    Notice(context, CombatNoticeType.FirstLegionBoss);
                }
                else if (e.Elite != null)
                {
                    Notice(context, CombatNoticeType.FirstDivisionBoss);
                }
            }
        }

        private static void TickStageNotice(CombatContext context)
        {
            var field = context.Field;
            if (field.StageNoticed || context.Sandbox || context.IsDungeonRun)
            {
                return;
            }
            var stage = GameRoot.Instance.StageDataContainer.GetByNumber(field.Stage);
            if (stage == null || string.IsNullOrEmpty(stage.NoticeText) || context.Chart.WaveNumber != stage.NoticeWave)
            {
                return;
            }
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e.Dead || (e.WaveMob == false && e.HoldsWave == false) || FieldWorld.OffVisible(context, e.X, e.Y, 0f))
                {
                    continue;
                }
                field.StageNoticed = true;
                Notice(context, stage.NoticeText);
                return;
            }
        }

        public static Enemy FirstEnemy(CombatContext context)
        {
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                if (enemies[i].Dead == false)
                {
                    return enemies[i];
                }
            }
            return null;
        }

        public static bool EnemyArrived(CombatContext context)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var enemy = FirstEnemy(context);
            var top = context.Field.CamY - CombatContext.VisibleHeight * 0.5f;
            return context.Field.IntroT <= 0f && enemy != null && enemy.Y >= top + CombatContext.VisibleHeight * combatMotionStyleData.ArriveTalkEnemyDepth;
        }

        private static readonly List<AugmentKindType> _guideSkillList = new List<AugmentKindType>(3);

        public static IReadOnlyList<AugmentKindType> GuideSkills()
        {
            _guideSkillList.Clear();
            var rows = GameRoot.Instance.TutorialFirstChoiceDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                _guideSkillList.Add(rows[i].AugmentKindType);
            }
            return _guideSkillList;
        }

        private static AugmentKindType GrownSkill(CombatContext context)
        {
            var grown = AugmentKindType.None;
            var most = 0;
            var skills = GuideSkills();
            for(int i = 0; i < skills.Count; ++i)
            {
                var fills = CombatAugments.FillsOf(context.Augment, skills[i]);
                if (fills > most)
                {
                    most = fills;
                    grown = skills[i];
                }
            }
            return grown;
        }

        public static void ShapeDraft(CombatContext context, List<AugmentChoice> choices)
        {
            if (IsGuideStage(context) == false || choices.Count == 0)
            {
                return;
            }
            if (GameManager.Instance.SaveMgr.IsTutorialPending(TutorialType.FirstLevelUp))
            {
                OfferFirstChoices(context, choices);
                return;
            }
            var grown = GrownSkill(context);
            if (grown != AugmentKindType.None)
            {
                GuaranteeUpgrade(context, choices, grown);
            }
        }

        public static int GuidedCardIndex(CombatContext context)
        {
            var rows = GameRoot.Instance.TutorialFirstChoiceDataContainer.AllValueList;
            var choices = context.Augment.ChoiceList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].Guided == false)
                {
                    continue;
                }
                for(int c = 0; c < choices.Count; ++c)
                {
                    if (CombatAugments.SkillOf(choices[c]) == rows[i].AugmentKindType)
                    {
                        return c;
                    }
                }
            }
            return -1;
        }

        private static void OfferFirstChoices(CombatContext context, List<AugmentChoice> choices)
        {
            var rows = GameRoot.Instance.TutorialFirstChoiceDataContainer.AllValueList;
            for(int i = 0; i < rows.Count && i < choices.Count; ++i)
            {
                var kind = rows[i].AugmentKindType;
                choices[i] = CombatAugments.Has(context, kind) && CombatAugments.TryUpgradeChoice(context, kind, out var upgrade)
                    ? upgrade
                    : AugmentChoice.Of(AugmentChoiceType.Skill, kind);
            }
        }

        private static void GuaranteeUpgrade(CombatContext context, List<AugmentChoice> choices, AugmentKindType skill)
        {
            var replace = -1;
            var skillAt = -1;
            var skillCount = 0;
            for(int i = 0; i < choices.Count; ++i)
            {
                var choice = choices[i];
                if (CombatAugments.SkillOf(choice) == skill)
                {
                    return;
                }
                if (choice.ChoiceType == AugmentChoiceType.Skill)
                {
                    skillAt = i;
                    skillCount++;
                }
                else if (choice.ChoiceType != AugmentChoiceType.Breakthrough)
                {
                    replace = i;
                }
            }
            if (replace < 0 && skillCount > 1)
            {
                replace = skillAt;
            }
            var upgrades = GameRoot.Instance.SkillUpgradeDataContainer.GetSkill(skill);
            if (replace < 0 || CombatAugments.CanOfferSkill(context, skill) == false || upgrades == null)
            {
                return;
            }
            SkillUpgradeData best = null;
            var resting = CombatAugments.RestingUpgrade(context, skill);
            for(int i = 0; i < upgrades.Count; ++i)
            {
                if (CombatAugments.InUpgradeBand(context, upgrades[i]) && upgrades[i].Id != resting
                    && (best == null || CombatAugments.UpgradesOf(context, upgrades[i].Id) < CombatAugments.UpgradesOf(context, best.Id)))
                {
                    best = upgrades[i];
                }
            }
            if (best == null)
            {
                return;
            }
            choices[replace] = AugmentChoice.OfUpgrade(skill, best.Id);
        }
    }
}
