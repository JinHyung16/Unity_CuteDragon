using System.Collections.Generic;

namespace Game.DataLoader
{
    public class DialogueDataContainer : DialogueDataDictionaryContainer
    {
        private Dictionary<TutorialType, List<DialogueData>> _tutorialTypeDict;

        public IReadOnlyList<DialogueData> GetTutorial(TutorialType tutorialType)
        {
            return _tutorialTypeDict.TryGetValue(tutorialType, out var list) ? list : null;
        }

        public override void Clear()
        {
            _tutorialTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _tutorialTypeDict = new Dictionary<TutorialType, List<DialogueData>>(count);
        }

        protected override void SubCollectionAdd(int key, DialogueData value)
        {
            base.SubCollectionAdd(key, value);

            if (_tutorialTypeDict.TryGetValue(value.TutorialType, out var list) == false)
            {
                list = new List<DialogueData>();
                _tutorialTypeDict.Add(value.TutorialType, list);
            }
            var index = list.Count;
            while (index > 0 && list[index - 1].Order > value.Order)
            {
                index--;
            }
            list.Insert(index, value);
        }
    }
}
