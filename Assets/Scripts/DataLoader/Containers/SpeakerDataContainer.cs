using System.Collections.Generic;

namespace Game.DataLoader
{
    public class SpeakerDataContainer : SpeakerDataDictionaryContainer
    {
        private Dictionary<SpeakerType, SpeakerData> _speakerTypeDict;

        public SpeakerData GetByType(SpeakerType speakerType)
        {
            _speakerTypeDict.TryGetValue(speakerType, out var value);
            return value;
        }

        public override void Clear()
        {
            _speakerTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _speakerTypeDict = new Dictionary<SpeakerType, SpeakerData>(count);
        }

        protected override void SubCollectionAdd(int key, SpeakerData value)
        {
            base.SubCollectionAdd(key, value);

            _speakerTypeDict[value.SpeakerType] = value;
        }
    }
}
