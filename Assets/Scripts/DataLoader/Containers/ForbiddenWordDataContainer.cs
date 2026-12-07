using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ForbiddenWordDataContainer : ForbiddenWordDataDictionaryContainer
    {
        private List<string> _upperWordList;

        public bool AnyIn(string text)
        {
            var upper = text.ToUpperInvariant();
            for(int i = 0; i < _upperWordList.Count; ++i)
            {
                if (upper.Contains(_upperWordList[i]))
                {
                    return true;
                }
            }
            return false;
        }

        public override void Clear()
        {
            _upperWordList?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _upperWordList = new List<string>(count);
        }

        protected override void SubCollectionAdd(int key, ForbiddenWordData value)
        {
            base.SubCollectionAdd(key, value);
            _upperWordList.Add(value.Word.ToUpperInvariant());
        }
    }
}
