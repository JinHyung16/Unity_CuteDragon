using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public static class SystemUnlockHelper
    {
        public static bool IsUnlocked(SystemUnlockType unlockType)
        {
            var systemUnlockData = GameRoot.Instance.SystemUnlockDataContainer.GetByType(unlockType);
            Log.Assert(systemUnlockData != null, $"[SystemUnlock] '{unlockType}' 행이 없다 — SystemUnlockData 시트에 추가해야 한다");
            return GameManager.Instance.UnlockMgr.IsUnlocked(systemUnlockData);
        }

        public static bool IsLockShown(SystemUnlockType unlockType)
        {
            return IsUnlocked(unlockType) == false || GameManager.Instance.UnlockMgr.IsRevealPending(unlockType);
        }

        public static bool HasRevealDue()
        {
            return GameManager.Instance.UnlockMgr.CollectOpened().Count > 0;
        }

        public static bool HasNewAt(SystemUnlockType siteType)
        {
            return GameManager.Instance.UnlockMgr.HasNewAt(siteType);
        }

        public static string Description(SystemUnlockType unlockType)
        {
            var systemUnlockData = GameRoot.Instance.SystemUnlockDataContainer.GetByType(unlockType);
            Log.Assert(systemUnlockData != null, $"[SystemUnlock] '{unlockType}' 행이 없다 — SystemUnlockData 시트에 추가해야 한다");
            return systemUnlockData.Description;
        }

        public static List<UnlockRevealEntry> BuildReveals(IReadOnlyList<SystemUnlockType> opened, LobbyWindow lobby, LobbyMenuWindow menu)
        {
            var reveals = new List<UnlockRevealEntry>();
            var hardOpened = Contains(opened, SystemUnlockType.HardDifficulty);
            for(int i = 0; i < opened.Count; ++i)
            {
                var unlockType = opened[i];
                if (unlockType == SystemUnlockType.Lobby || unlockType == SystemUnlockType.Skill || (unlockType == SystemUnlockType.DifficultySelect && hardOpened))
                {
                    continue;
                }
                var siteType = GameRoot.Instance.SystemUnlockDataContainer.GetByType(unlockType).BadgeUnlockType;
                var site = lobby.GetRevealSite(siteType) ?? menu.GetRevealSite(siteType);
                reveals.Add(new UnlockRevealEntry
                {
                    Name = RevealName(unlockType),
                    Icon = RevealIcon(unlockType),
                    Site = site,
                    Usage = Usage(unlockType),
                });
            }
            return reveals;
        }

        private static readonly global::System.Text.RegularExpressions.Regex EasyStageRegex =
            new global::System.Text.RegularExpressions.Regex(@"EasyStageCleared\((\d+)\)");

        public static string Usage(SystemUnlockType unlockType)
        {
            return global::System.Enum.TryParse<LocalKey>("Unlock_Usage_" + unlockType, out var key) ? Localization.GetString(key) : null;
        }

        public static string NextUnlockLine()
        {
            var cleared = GameManager.Instance.DifficultyMgr.GetClearedStage(0);
            var nextStage = int.MaxValue;
            SystemUnlockData next = null;
            var rows = GameRoot.Instance.SystemUnlockDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                var match = string.IsNullOrEmpty(rows[i].UnlockCondition) ? null : EasyStageRegex.Match(rows[i].UnlockCondition);
                if (match == null || match.Success == false)
                {
                    continue;
                }
                var stage = int.Parse(match.Groups[1].Value);
                if (stage > cleared && stage < nextStage)
                {
                    nextStage = stage;
                    next = rows[i];
                }
            }
            return next == null ? null
                : Localization.GetString(LocalKey.Lobby_NextUnlock, DifficultyHelper.GetStageLabel(nextStage), next.Name);
        }

        private static string RevealName(SystemUnlockType unlockType)
        {
            return GameRoot.Instance.SystemUnlockDataContainer.GetByType(unlockType).Name;
        }

        private static Sprite RevealIcon(SystemUnlockType unlockType)
        {
            return SpriteLoaders.Instance.Get(GameRoot.Instance.SystemUnlockDataContainer.GetByType(unlockType).IconPath);
        }

        private static bool Contains(IReadOnlyList<SystemUnlockType> list, SystemUnlockType unlockType)
        {
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i] == unlockType)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
