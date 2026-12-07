using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class EliteDivisionBossDataContainer : EliteDivisionBossDataDictionaryContainer
    {
        private Dictionary<EnemyType, EliteDivisionBossData> _enemyTypeDict;

        private Dictionary<int, List<EliteDivisionBossData>> _chapterDict;

        public EliteDivisionBossData Of(EnemyType type)
        {
            _enemyTypeDict.TryGetValue(type, out var data);
            if (data == null)
            {
                Log.Assert(false, $"[{Name}] '{type}' 사단장 행이 없다");
            }
            return data;
        }

        public bool Has(EnemyType type)
        {
            return _enemyTypeDict.ContainsKey(type);
        }

        public IReadOnlyList<EliteDivisionBossData> OfChapter(int chapterNumber)
        {
            _chapterDict.TryGetValue(chapterNumber, out var rows);
            return rows;
        }

        public override void Clear()
        {
            _enemyTypeDict?.Clear();
            _chapterDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _enemyTypeDict = new Dictionary<EnemyType, EliteDivisionBossData>(count);
            _chapterDict = new Dictionary<int, List<EliteDivisionBossData>>(count);
        }

        protected override void SubCollectionAdd(int key, EliteDivisionBossData value)
        {
            base.SubCollectionAdd(key, value);

            _enemyTypeDict[value.EnemyType] = value;
            if (value.ChapterNumber > 0)
            {
                if (_chapterDict.TryGetValue(value.ChapterNumber, out var rows) == false)
                {
                    rows = new List<EliteDivisionBossData>(2);
                    _chapterDict[value.ChapterNumber] = rows;
                }
                rows.Add(value);
            }
        }
    }
}
