#if ENABLE_CHEAT || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using UnityEngine;
using Game.Utility;

namespace Game.UI
{

    public static partial class DevCheats
    {
        private static readonly float[] SpeedArray = { 1f, 2f, 4f };

        public static bool HpLock { get; private set; }

        public static float Speed => Time.timeScale;

        public static bool InCombat => Ready() && GameManager.Instance.CombatMgr.IsRunning;

        public static string Run(string code, string arg = null)
        {
            if (Ready() == false)
            {
                return "아직 준비되지 않았습니다";
            }

            var g = GameManager.Instance;

            switch (code)
            {
                case "hero": return GrantElpis(arg);
                case "heroReset": return ResetElpis();

                case "stage": return UnlockStage(arg);
                case "stageAll": return UnlockAllStages();
                case "stageEnter": return EnterStage(arg);
                case "damageStep":
                    Game.Combat.DamageSystem.DevDamageMultiplier += 10f;
                    return "대미지 배율 ×" + Game.Combat.DamageSystem.DevDamageMultiplier;
                case "damageOff":
                    Game.Combat.DamageSystem.DevDamageMultiplier = 0f;
                    return "대미지 배율 해제";
                case "stageReset": return ResetStages();

                case "bookmark": return AddBookmarks(IntPart(arg, 0));
                case "dungeonDay": return SetDungeonDay(arg);

                case "unlock": return ForceUnlock(arg);
                case "unlockAll": return ForceUnlockAll();
                case "unlockReset": return ResetUnlocks();
                case "tutorialAll": return CompleteAllTutorials();

                case "language": return ChangeLanguage(arg);

                case "currency": return GainCurrency(arg);

                case "accountDelete": return DeleteAccount();

                case "skillCard": return SetCardLevel(arg);
                case "skill": return GrantSkill(arg);
                case "skillUpgrade": return GrantUpgrade(arg);
                case "skillBreakthrough": return GrantBreakthrough(arg);
                case "hpLock": return ToggleHpLock();
                case "hitBox": return ToggleHitBox();
                case "speed": return SetSpeed(arg);

                default:
                    return "준비 중인 명령입니다";
            }
        }

        public static IReadOnlyList<AugmentData> Skills()
        {
            var list = new List<AugmentData>();
            var augments = GameRoot.Instance.AugmentDataContainer.AllValueList;
            for(int i = 0; i < augments.Count; ++i)
            {
                if (augments[i].AugmentType == AugmentType.Skill)
                {
                    list.Add(augments[i]);
                }
            }
            return list;
        }

        public static bool HasSkill(AugmentKindType kind)
        {
            return InCombat && Game.Combat.CombatAugments.Has(Context(), kind);
        }

        public static bool SkillSlotLeft()
        {
            return InCombat && Game.Combat.CombatAugments.SlotsUsed(Context(), AugmentType.Skill)
                < Game.Combat.CombatAugments.OpenSkillSlots(Context());
        }

        public static int CardLevel(AugmentKindType kind)
        {
            return GameManager.Instance.SkillCardMgr.LevelOf(kind);
        }

        public static int UpgradesOf(int upgradeId)
        {
            return InCombat ? Game.Combat.CombatAugments.UpgradesOf(Context(), upgradeId) : 0;
        }

        public static bool CanBreakthrough(SkillBreakthroughData breakthrough)
        {
            return HasSkill(breakthrough.AugmentKindType) && CardLevel(breakthrough.AugmentKindType) >= breakthrough.UnlockLevel
                && HasBreakthrough(breakthrough.Id) == false;
        }

        public static bool HasBreakthrough(int breakthroughId)
        {
            return InCombat && Game.Combat.CombatAugments.HasBreakthrough(Context(), breakthroughId);
        }

        private static Game.Combat.CombatContext Context()
        {
            return GameManager.Instance.CombatMgr.Context;
        }

        private static bool ParseKind(string arg, out AugmentKindType kind)
        {
            return Enum.TryParse(Part(arg, 0), out kind);
        }

        private static string SetCardLevel(string arg)
        {
            var skillLevelDataContainer = GameRoot.Instance.SkillLevelDataContainer;
            var cards = GameManager.Instance.SkillCardMgr;
            var level = Clamp(IntPart(arg, 1), 1, skillLevelDataContainer.Count);
            var all = Part(arg, 0) == "0";
            AugmentKindType target = AugmentKindType.None;
            if (all == false && ParseKind(arg, out target) == false)
            {
                return "스킬을 찾지 못했습니다";
            }

            var skills = Skills();
            var n = 0;
            for(int i = 0; i < skills.Count; ++i)
            {
                var kind = skills[i].AugmentKindType;
                if (all == false && kind != target)
                {
                    continue;
                }
                cards.Obtain(kind);
                GameManager.Instance.SaveMgr.Data.KindTypeSkillCardLevelDict[kind] = level;
                n++;
            }

            Finish();
            return all ? $"스킬 카드 전부 Lv{level} ({n}장)" : $"{GameRoot.Instance.AugmentDataContainer.Get(target).CardName} 카드 Lv{level}";
        }

        private static string GrantSkill(string arg)
        {
            if (InCombat == false || ParseKind(arg, out var kind) == false)
            {
                return "전투 중에만 쓸 수 있습니다";
            }
            if (HasSkill(kind))
            {
                return "이미 가진 스킬입니다";
            }
            if (SkillSlotLeft() == false)
            {
                return "스킬 슬롯이 가득 찼습니다";
            }
            Game.Combat.CombatAugments.Grant(Context(), Game.Combat.AugmentChoice.Of(Game.Combat.AugmentChoiceType.Skill, kind));
            return GameRoot.Instance.AugmentDataContainer.Get(kind).CardName + " 획득";
        }

        private static string GrantUpgrade(string arg)
        {
            var id = IntPart(arg, 0);
            var row = GameRoot.Instance.SkillUpgradeDataContainer.Get(id);
            if (row == null || HasSkill(row.AugmentKindType) == false)
            {
                return "스킬을 먼저 얻어야 합니다";
            }
            Game.Combat.CombatAugments.Grant(Context(), Game.Combat.AugmentChoice.OfUpgrade(row.AugmentKindType, id));
            return "강화 획득 · " + UpgradesOf(id) + "회";
        }

        private static string GrantBreakthrough(string arg)
        {
            if (InCombat == false || int.TryParse(Part(arg, 0), out var breakthroughId) == false)
            {
                return "전투 중에만 쓸 수 있습니다";
            }
            GameRoot.Instance.SkillBreakthroughDataContainer.TryGet(breakthroughId, out var breakthrough);
            if (breakthrough == null)
            {
                return "돌파를 찾지 못했습니다";
            }
            if (CanBreakthrough(breakthrough) == false)
            {
                return "지금은 얻을 수 없습니다 (카드 Lv" + breakthrough.UnlockLevel + " 필요)";
            }
            Game.Combat.CombatAugments.Grant(Context(), Game.Combat.AugmentChoice.OfBranch(breakthrough.AugmentKindType, breakthroughId));
            return breakthrough.Name + " 돌파";
        }

        private static string ToggleHitBox()
        {
            Game.World.HitBoxOverlay.Shown = Game.World.HitBoxOverlay.Shown == false;
            return Game.World.HitBoxOverlay.Shown ? "히트박스 켬" : "히트박스 끔";
        }

        private static string ToggleHpLock()
        {
            HpLock = HpLock == false;
            return HpLock ? "체력 고정 켬" : "체력 고정 끔";
        }

        private static bool _speedChanged;

        public static void Tick()
        {
            if (Ready() == false)
            {
                return;
            }
            if (InCombat == false)
            {
                if (_speedChanged)
                {
                    _speedChanged = false;
                    Time.timeScale = 1f;
                }
                return;
            }
            if (HpLock == false)
            {
                return;
            }
            var player = GameManager.Instance.CombatMgr.Context.PlayerState;
            if (player.Hp < player.MaxHp)
            {
                player.Hp = player.MaxHp;
            }
        }

        private static string SetSpeed(string arg)
        {
            var speed = SpeedArray[0];
            for(int i = 0; i < SpeedArray.Length; ++i)
            {
                if (Mathf.Approximately(SpeedArray[i], (float)DoublePart(arg, 0)))
                {
                    speed = SpeedArray[i];
                }
            }
            Time.timeScale = speed;
            _speedChanged = speed > 1f;
            return "배속 ×" + speed.ToString("0", CultureInfo.InvariantCulture);
        }

        private static string GrantElpis(string arg)
        {
            var elpisStarCostDataContainer = GameRoot.Instance.ElpisStarCostDataContainer;
            var g = GameManager.Instance;
            var id = IntPart(arg, 0);
            var stars = Clamp(IntPart(arg, 1), 1, elpisStarCostDataContainer.MaxStar);
            var roster = GameRoot.Instance.ElpisDataContainer.AllValueList;

            var n = 0;
            string name = null;
            for(int i = 0; i < roster.Count; ++i)
            {
                var elpis = roster[i];
                if (id != 0 && elpis.Id != id)
                {
                    continue;
                }
                if (g.ElpisMgr.IsOwned(elpis.Id) == false)
                {
                    g.ElpisMgr.Grant(elpis.Id);
                }
                g.SaveMgr.Data.ElpisIdDict[elpis.Id] = stars;
                name = elpis.Name;
                n++;
            }

            if (n == 0)
            {
                return "히어로를 찾지 못했습니다";
            }

            Finish();
            return id == 0 ? $"히어로 전원 획득 · ★{stars} ({n}명)" : $"{name} 획득 · ★{stars}";
        }

        private static string UnlockStage(string arg)
        {
            var stageDataContainer = GameRoot.Instance.StageDataContainer;
            var g = GameManager.Instance;
            var mode = Clamp(IntPart(arg, 0), 0, g.DifficultyMgr.DifficultyCount - 1);
            var stage = Clamp(IntPart(arg, 1), 1, stageDataContainer.Count);
            for(int i = 0; i < mode; ++i)
            {
                g.DifficultyMgr.SetClearedStage(i, stageDataContainer.Count);
            }
            g.DifficultyMgr.SetClearedStage(mode, stage - 1);
            g.DifficultyMgr.SelectDifficulty(mode);
            g.DifficultyMgr.SetSelectedStage(stage);
            Finish();

            var modes = GameRoot.Instance.DifficultyDataContainer.AllValueList;
            var name = mode < modes.Count ? modes[mode].Label : mode.ToString();
            return $"{name} · {StageLabel.Of(stage)} 까지 해금";
        }

        private static string EnterStage(string arg)
        {
            var stageDataContainer = GameRoot.Instance.StageDataContainer;
            var g = GameManager.Instance;
            var stage = ParseStage(arg);
            if (stage < 1 || stage > stageDataContainer.Count)
            {
                return "스테이지를 찾지 못했습니다 (예: 13 또는 2-3)";
            }

            var mode = g.DifficultyMgr.CurDifficulty;
            if (g.DifficultyMgr.GetClearedStage(mode) < stage - 1)
            {
                g.DifficultyMgr.SetClearedStage(mode, stage - 1);
            }
            g.DifficultyMgr.SetSelectedStage(stage);
            Finish();

            BaseManagement.Get<ResultManagement>()?.CloseResult();
            var combat = BaseManagement.Get<CombatManagement>();
            combat?.LeaveCombat();
            g.CombatMgr.EnterChartSortie();
            combat?.EnterCombat();
            return $"{StageLabel.Of(stage)} 입장";
        }

        private static int ParseStage(string arg)
        {
            if (string.IsNullOrEmpty(arg))
            {
                return 0;
            }

            var text = arg.Trim();
            var dash = text.IndexOf('-');
            if (dash < 0)
            {
                return int.TryParse(text, out var number) ? number : 0;
            }

            if (int.TryParse(text.Substring(0, dash), out var chapterNumber) == false
                || int.TryParse(text.Substring(dash + 1), out var inChapter) == false)
            {
                return 0;
            }

            var chapters = GameRoot.Instance.ZoneDataContainer.AllValueList;
            for(int i = 0; i < chapters.Count; ++i)
            {
                var chapter = chapters[i];
                if (chapter.ChapterNumber != chapterNumber)
                {
                    continue;
                }
                var stage = chapter.StageNumberFrom + inChapter - 1;
                return inChapter >= 1 && stage <= chapter.StageNumberTo ? stage : 0;
            }
            return 0;
        }

        private static string UnlockAllStages()
        {
            var stageDataContainer = GameRoot.Instance.StageDataContainer;
            var g = GameManager.Instance;
            var current = g.DifficultyMgr.CurDifficulty;
            var total = 0;
            for(int i = 0; i < g.DifficultyMgr.DifficultyCount; ++i)
            {
                var max = stageDataContainer.Count;
                g.DifficultyMgr.SetClearedStage(i, max);
                g.DifficultyMgr.SelectDifficulty(i);
                g.DifficultyMgr.SetSelectedStage(max);
                total += max;
            }
            g.DifficultyMgr.SelectDifficulty(current);
            Finish();
            return $"모든 난이도 해금 · 스테이지 {total}개 전부";
        }

        private static string ForceUnlock(string arg)
        {
            if (Enum.TryParse<SystemUnlockType>(arg, false, out var unlockType) == false
                || GameRoot.Instance.SystemUnlockDataContainer.GetByType(unlockType) == null)
            {
                return "시스템을 찾지 못했습니다";
            }

            var unlock = GameManager.Instance.UnlockMgr;
            if (unlock.IsUnlocked(unlockType))
            {
                return $"{unlockType} 은 이미 해금되어 있습니다";
            }

            unlock.ForceUnlock(unlockType);
            FinishUnlock();
            return $"{unlockType} 해금";
        }

        private static string ForceUnlockAll()
        {
            var unlock = GameManager.Instance.UnlockMgr;
            var rows = GameRoot.Instance.SystemUnlockDataContainer.AllValueList;
            var n = 0;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (unlock.IsUnlocked(rows[i]) || IsClosed(rows[i]))
                {
                    continue;
                }
                unlock.ForceUnlock(rows[i].SystemUnlockType);
                n++;
            }

            if (n == 0)
            {
                return "이미 전부 해금되어 있습니다";
            }

            FinishUnlock();
            return $"시스템 전체 해금 ({n}개)";
        }

        private static bool IsClosed(SystemUnlockData row)
        {
            return string.Equals(row.UnlockCondition?.Trim(), "false", StringComparison.OrdinalIgnoreCase);
        }

        private static string ResetUnlocks()
        {
            var n = GameManager.Instance.UnlockMgr.ClearForced();
            if (n == 0)
            {
                return "치트로 해금한 시스템이 없습니다";
            }

            Finish();
            BaseManagement.Get<UnlockManagement>()?.RefreshSites();
            return $"해금 초기화 ({n}개)";
        }

        private static string CompleteAllTutorials()
        {
            var save = GameManager.Instance.SaveMgr;
            save.DropRunTutorials();
            save.Data.TutorialPendingSet.Clear();
            save.MarkControlGuideSeen();
            BaseManagement.Get<TutorialManagement>()?.HidePointer();
            Finish();
            return "튜토리얼 전체 완료";
        }

        private static void FinishUnlock()
        {
            Finish();
            BaseManagement.Get<UnlockManagement>()?.RunAgain();
        }

        private static string SetDungeonDay(string arg)
        {
            if (int.TryParse(Part(arg, 0), out var day) == false || day > 6)
            {
                return "0(월)~6(일), 해제는 -1";
            }
            Game.System.DungeonManager.DevDayOverride = day < 0 ? -1 : day;
            Finish();
            return day < 0 ? "요일 덮어쓰기 해제" : "던전 요일 " + (WeekdayType)day;
        }

        private static string AddBookmarks(int amount)
        {
            if (amount == 0)
            {
                return "수량을 확인하세요";
            }
            var bookmarks = GameManager.Instance.SaveMgr.Data.DungeonTypeDungeonBookmarkDict;
            var rows = GameRoot.Instance.DungeonDataContainer.SortedByOrderList;
            for(int i = 0; i < rows.Count; ++i)
            {
                var type = rows[i].DungeonType;
                bookmarks[type] = (bookmarks.TryGetValue(type, out var count) ? count : 0) + amount;
            }
            Finish();
            return "책갈피 +" + amount;
        }

        private static string ChangeLanguage(string arg)
        {
            if (string.IsNullOrEmpty(arg))
            {
                return "언어를 고르지 않았습니다";
            }

            var locale = GameManager.Instance.LocaleMgr;
            if (arg == locale.CurrentId)
            {
                return $"이미 {arg} 입니다";
            }

            locale.SetLanguage(arg, ok =>
            {
                if (ok == false)
                {
                    return;
                }
                BaseManagement.Get<LobbyManagement>()?.RefreshForLanguage();
            });
            return $"언어 변경 중 → {arg}";
        }

        private static string GainCurrency(string arg)
        {
            if (Enum.TryParse<CurrencyType>(Part(arg, 0), false, out var currencyType) == false)
            {
                return "재화를 찾지 못했습니다";
            }
            return GainCurrency(currencyType, DoublePart(arg, 1));
        }

        public static string GainCurrency(CurrencyType currencyType, double amount)
        {
            if (Ready() == false)
            {
                return "아직 준비되지 않았습니다";
            }

            var economy = GameManager.Instance.EconomyMgr;
            var held = economy.Amount(currencyType);
            var granted = held + amount < 0d ? -held : amount;
            if (granted == 0d)
            {
                return "수량이 0 입니다";
            }

            economy.Add(currencyType, granted);
            Finish();

            var currency = GameRoot.Instance.CurrencyDataContainer.GetByType(currencyType);
            return $"{currency.Name} {granted:+#,##0;-#,##0;0} · 보유 {economy.Amount(currencyType):N0}";
        }

        private static string DeleteAccount()
        {
            GameManager.Instance.LoginMgr.DeleteAccount();
            return "계정 삭제 — 재부팅";
        }

        private static string ResetStages()
        {
            var g = GameManager.Instance;
            var d = g.SaveMgr.Data;
            var difficultyCount = g.DifficultyMgr.DifficultyCount;
            d.CurDifficulty = 0;
            d.SbStageArrArray = new int[difficultyCount];
            d.SelStageArrArray = new int[difficultyCount];
            for(int i = 0; i < difficultyCount; ++i)
            {
                d.SbStageArrArray[i] = 1;
                d.SelStageArrArray[i] = 1;
            }
            d.BestScore = 0;
            Finish();
            return "스테이지 초기화 완료";
        }

        private static string ResetElpis()
        {
            var d = GameManager.Instance.SaveMgr.Data;
            d.ElpisIdDict.Clear();
            d.IdElpisLevelDict.Clear();
            d.ElpisEquippedId = 0;
            d.ElpisPickId = 0;
            Finish();
            return "히어로 초기화 완료";
        }

        private static string Part(string arg, int index)
        {
            if (string.IsNullOrEmpty(arg))
            {
                return string.Empty;
            }
            var parts = arg.Split(':');
            return index < parts.Length ? parts[index] : string.Empty;
        }

        private static int IntPart(string arg, int index)
        {
            return int.TryParse(Part(arg, index), out var value) ? value : 0;
        }

        private static double DoublePart(string arg, int index)
        {
            return double.TryParse(Part(arg, index), NumberStyles.Float, CultureInfo.InvariantCulture,
                out var value)
                ? value
                : 0d;
        }

        private static int Clamp(int value, int min, int max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        private static void Finish()
        {
            var g = GameManager.Instance;
            g.StatMgr.Invalidate();
            g.SaveMgr.Save();
        }

        private static bool Ready()
        {
            return GameManager.Instance.IsBootstrapped;
        }
    }
}
#endif
