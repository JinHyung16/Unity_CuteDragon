using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public static class TutorialHelper
    {
        public static bool IsPending(TutorialType tutorialType)
        {
            return GameManager.Instance.SaveMgr.IsTutorialPending(tutorialType);
        }

        public static bool IsClosingLine(DialogueData line)
        {
            return line.Order >= 2;
        }

        public static bool HasClosing(TutorialType tutorialType)
        {
            var lines = GameRoot.Instance.DialogueDataContainer.GetTutorial(tutorialType);
            for(int i = 0; lines != null && i < lines.Count; ++i)
            {
                if (IsClosingLine(lines[i]))
                {
                    return true;
                }
            }
            return false;
        }

        public static void BuildLines(TutorialType tutorialType, List<DialogueLineEntry> into, Func<DialogueData, bool> keep = null)
        {
            keep = keep ?? (line => line.Order == 1);
            into.Clear();
            var gameRoot = GameRoot.Instance;
            var lines = gameRoot.DialogueDataContainer.GetTutorial(tutorialType);
            if (lines == null)
            {
                return;
            }
            var joinerFilter = tutorialType == TutorialType.ElpisJoinGuide ? JoinerId() : 0;
            var specific = false;
            for(int i = 0; joinerFilter != 0 && i < lines.Count; ++i)
            {
                if (lines[i].JoinerElpisId == joinerFilter)
                {
                    specific = true;
                    break;
                }
            }
            for(int i = 0; i < lines.Count; ++i)
            {
                if (keep != null && keep(lines[i]) == false)
                {
                    continue;
                }
                if (tutorialType == TutorialType.ElpisJoinGuide && lines[i].JoinerElpisId != (specific ? joinerFilter : 0))
                {
                    continue;
                }
                var speaker = gameRoot.SpeakerDataContainer.GetByType(lines[i].SpeakerType);
                var joinerId = tutorialType == TutorialType.ElpisJoinGuide ? JoinerId() : 0;
                var joiner = joinerId != 0 ? gameRoot.ElpisDataContainer.Get(joinerId) : null;
                into.Add(new DialogueLineEntry
                {
                    Name = joiner != null ? joiner.Name : SpeakerName(speaker),
                    Portrait = joiner != null ? ElpisHelper.UpperBodyIllustrationOf(joiner.Id) : Portrait(speaker),
                    Text = lines[i].Text,
                });
            }
        }

        private static int JoinerId()
        {
            var id = TutorialManagement.GuideJoiner;
            return id != 0 ? id : TutorialManagement.Newcomer();
        }

        public static Sprite Portrait(SpeakerType speakerType)
        {
            return Portrait(GameRoot.Instance.SpeakerDataContainer.GetByType(speakerType));
        }

        private static Sprite Portrait(SpeakerData speaker)
        {
            return speaker.ElpisId != 0 ? ElpisHelper.UpperBodyIllustrationOf(speaker.ElpisId) : SpriteLoaders.Instance.Get(speaker.PortraitPath);
        }

        public static string Nickname()
        {
            return GameManager.Instance.NicknameMgr.Nickname;
        }

        private static string SpeakerName(SpeakerData speaker)
        {
            var gameRoot = GameRoot.Instance;
            if (speaker.ElpisId != 0)
            {
                return gameRoot.ElpisDataContainer.Get(speaker.ElpisId).Name;
            }
            if (speaker.LegionBossId != 0)
            {
                return gameRoot.LegionBossDataContainer.Get(speaker.LegionBossId).Name;
            }
            return GameManager.Instance.NicknameMgr.Nickname;
        }
    }
}
