using Game.Core;

namespace Game.System
{
    public static class StageLabel
    {
        public static string Of(int stageNumber)
        {
            var chapters = GameRoot.Instance.ZoneDataContainer;
            var chapter = chapters.GetByStage(stageNumber);
            return Localization.GetString(LocalKey.Stage_Label,
                chapter.ChapterNumber, chapters.StageInChapter(stageNumber));
        }

        public static string ChapterOf(int stageNumber)
        {
            var chapter = GameRoot.Instance.ZoneDataContainer.GetByStage(stageNumber);
            return Localization.GetString(LocalKey.Stage_Chapter, chapter.ChapterNumber);
        }
    }
}
