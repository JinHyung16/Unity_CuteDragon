#if ENABLE_CHEAT || UNITY_EDITOR
using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public static partial class DevCheats
    {
        private static readonly AugmentKindType[] _forcedAugmentArray = new AugmentKindType[3];

        public static IReadOnlyList<AugmentData> AugmentOptions()
        {
            var list = new List<AugmentData>();
            var augments = GameRoot.Instance.AugmentDataContainer.AllValueList;
            for(int i = 0; i < augments.Count; ++i)
            {
                if (augments[i].AugmentKindType != AugmentKindType.None && augments[i].AugmentKindType != AugmentKindType.Merge)
                {
                    list.Add(augments[i]);
                }
            }
            return list;
        }

        public static AugmentKindType ForcedAugment(int slot)
        {
            return slot >= 0 && slot < _forcedAugmentArray.Length ? _forcedAugmentArray[slot] : AugmentKindType.None;
        }

        public static void SetForcedAugment(int slot, AugmentKindType kind)
        {
            if (slot >= 0 && slot < _forcedAugmentArray.Length)
            {
                _forcedAugmentArray[slot] = kind;
            }
        }

        public static void ClearForcedAugments()
        {
            Array.Clear(_forcedAugmentArray, 0, _forcedAugmentArray.Length);
        }

        public static string RerollAugments(bool useForced)
        {
            if (InCombat == false)
            {
                return "전투 중에만 쓸 수 있습니다";
            }
            if (WindowManagement.Instance.GetWindow(LevelUpPopup.Key).IsOpen() == false)
            {
                BaseManagement.Get<CombatManagement>().OpenLevelUpPopup();
            }
            var context = GameManager.Instance.CombatMgr.Context;
            CombatAugments.Reroll(context);
            var forced = 0;
            if (useForced)
            {
                var choices = context.Augment.ChoiceList;
                for(int slot = 0; slot < _forcedAugmentArray.Length && slot < choices.Count; ++slot)
                {
                    var kind = _forcedAugmentArray[slot];
                    if (kind == AugmentKindType.None)
                    {
                        continue;
                    }
                    var data = GameRoot.Instance.AugmentDataContainer.Get(kind);
                    var type = data.AugmentType == AugmentType.Skill ? AugmentChoiceType.Skill : AugmentChoiceType.Stat;
                    choices[slot] = AugmentChoice.Of(type, kind);
                    forced++;
                }
            }
            WindowManagement.Instance.GetWindow(LevelUpPopup.Key).Refresh();
            return useForced ? $"증강 리롤 (지정 {forced}장)" : "증강 랜덤 리롤";
        }

        public static IReadOnlyList<TutorialType> TutorialOptions()
        {
            var list = new List<TutorialType>();
            var rows = GameRoot.Instance.DialogueDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (list.Contains(rows[i].TutorialType) == false)
                {
                    list.Add(rows[i].TutorialType);
                }
            }
            return list;
        }

        public static string PlayTutorial(TutorialType type)
        {
            if (Ready() == false)
            {
                return "아직 준비되지 않았습니다";
            }
            var save = GameManager.Instance.SaveMgr;
            save.Data.TutorialPendingSet.Add(type);
            var tutorial = BaseManagement.Get<TutorialManagement>();
            if (tutorial == null)
            {
                return "튜토리얼 관리자를 찾지 못했습니다";
            }
            tutorial.Talk(type, null);
            return $"튜토리얼 {type} 실행";
        }

        public static IReadOnlyList<ElpisData> ElpisOptions()
        {
            return GameRoot.Instance.ElpisDataContainer.AllValueList;
        }

        public static int MaxElpisGrade => GameRoot.Instance.ElpisStarCostDataContainer.MaxStar;

        public static string GrantElpis(int elpisId, int grade)
        {
            return Run("hero", elpisId + ":" + grade);
        }

        public static IReadOnlyList<AugmentData> SkillCardOptions()
        {
            return Skills();
        }

        public static int MaxCardLevel => GameRoot.Instance.SkillLevelDataContainer.Count;

        public static string GrantSkillCard(AugmentKindType kind, int level)
        {
            return Run("skillCard", (kind == AugmentKindType.None ? "0" : kind.ToString()) + ":" + level);
        }

        public static IReadOnlyList<SystemUnlockType> SystemOptions()
        {
            var list = new List<SystemUnlockType>();
            var rows = GameRoot.Instance.SystemUnlockDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (IsClosed(rows[i]) == false)
                {
                    list.Add(rows[i].SystemUnlockType);
                }
            }
            return list;
        }

        public static string UnlockSystem(SystemUnlockType type)
        {
            return Run("unlock", type.ToString());
        }

        public static string UnlockAllSystems()
        {
            return Run("unlockAll");
        }

        public static int DifficultyCount => GameRoot.Instance.DifficultyDataContainer.AllValueList.Count;

        public static string DifficultyLabel(int difficulty)
        {
            var rows = GameRoot.Instance.DifficultyDataContainer.AllValueList;
            return difficulty >= 0 && difficulty < rows.Count ? rows[difficulty].Label : difficulty.ToString();
        }

        public static IReadOnlyList<ZoneData> ChapterOptions()
        {
            return GameRoot.Instance.ZoneDataContainer.AllValueList;
        }

        public static int StageCountOf(int chapterNumber)
        {
            var zone = ZoneOf(chapterNumber);
            return zone == null ? 0 : zone.StageNumberTo - zone.StageNumberFrom + 1;
        }

        public static string UnlockStageUpTo(int difficulty, int chapterNumber, int stageInChapter)
        {
            var zone = ZoneOf(chapterNumber);
            if (zone == null)
            {
                return "챕터를 찾지 못했습니다";
            }
            var stage = zone.StageNumberFrom + Clamp(stageInChapter, 1, StageCountOf(chapterNumber)) - 1;
            return Run("stage", difficulty + ":" + stage);
        }

        public static IReadOnlyList<CurrencyData> CurrencyOptions()
        {
            var list = new List<CurrencyData>();
            var rows = GameRoot.Instance.CurrencyDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].Visible)
                {
                    list.Add(rows[i]);
                }
            }
            return list;
        }

        public static string GainCurrencyAmount(CurrencyType type, double amount)
        {
            return GainCurrency(type, amount);
        }

        public static string HeldCurrencyLine(CurrencyType type)
        {
            if (Ready() == false)
            {
                return string.Empty;
            }
            var currency = GameRoot.Instance.CurrencyDataContainer.GetByType(type);
            return $"{currency.Name} | {GameManager.Instance.EconomyMgr.Amount(type):N0}";
        }

        private static ZoneData ZoneOf(int chapterNumber)
        {
            var zones = GameRoot.Instance.ZoneDataContainer.AllValueList;
            for(int i = 0; i < zones.Count; ++i)
            {
                if (zones[i].ChapterNumber == chapterNumber)
                {
                    return zones[i];
                }
            }
            return null;
        }
    }
}
#endif
