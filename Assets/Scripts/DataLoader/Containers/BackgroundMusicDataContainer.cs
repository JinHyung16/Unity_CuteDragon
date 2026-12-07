using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class BackgroundMusicDataContainer : BackgroundMusicDataDictionaryContainer
    {
        private Dictionary<BackgroundMusicType, BackgroundMusicData> _byBgm;

        public BackgroundMusicData Get(BackgroundMusicType bgm)
        {
            _byBgm.TryGetValue(bgm, out var data);
            if (data == null)
            {
                Log.Assert(false, $"[{Name}] '{bgm}' 트랙 행이 없다");
            }
            return data;
        }

        public override void Clear()
        {
            _byBgm?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _byBgm = new Dictionary<BackgroundMusicType, BackgroundMusicData>(count);
        }

        protected override void SubCollectionAdd(int key, BackgroundMusicData value)
        {
            base.SubCollectionAdd(key, value);

            _byBgm[value.BackgroundMusicType] = value;
        }
    }
}
