using System.Collections.Generic;
using Game.Core;

namespace Game.Combat
{
    public class SpatialHash
    {

        private Dictionary<long, List<Enemy>> _idCellDict = new Dictionary<long, List<Enemy>>();
        private List<Enemy> _queryList = new List<Enemy>(64);
        private Stack<List<Enemy>> _listPoolStack = new Stack<List<Enemy>>();
        private float _maxRadius;
        private int _cellSize;
        private int _count;

        public void Clear()
        {
            foreach (var kv in _idCellDict)
            {
                kv.Value.Clear();
                _listPoolStack.Push(kv.Value);
            }
            _idCellDict.Clear();
            _queryList.Clear();
            _maxRadius = 0f;
            _count = 0;
        }

        public void Build(IReadOnlyList<Enemy> enemies)
        {
            foreach (var kv in _idCellDict)
            {
                kv.Value.Clear();
                _listPoolStack.Push(kv.Value);
            }
            _idCellDict.Clear();
            _cellSize = GameRoot.Instance.ConstantDataContainer.GetInt(ConstantType.SpatialHashCellSize);
            _maxRadius = 0f;
            _count = enemies.Count;

            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                var reach = EnemyHitShapes.Reach(e);
                if (reach > _maxRadius)
                {
                    _maxRadius = reach;
                }

                var key = Key(FloorCell(e.X), FloorCell(e.Y));
                if (_idCellDict.TryGetValue(key, out var list) == false)
                {
                    list = _listPoolStack.Count > 0 ? _listPoolStack.Pop() : new List<Enemy>(8);
                    _idCellDict[key] = list;
                }
                list.Add(e);
            }
        }

        public void Sync(IReadOnlyList<Enemy> enemies)
        {
            if (enemies.Count != _count)
            {
                Build(enemies);
            }
        }

        public List<Enemy> Query(float x, float y, float r)
        {
            _queryList.Clear();
            var range = r + _maxRadius;
            var x0 = FloorCell(x - range);
            var x1 = FloorCell(x + range);
            var y0 = FloorCell(y - range);
            var y1 = FloorCell(y + range);

            for(int cx = x0; cx <= x1; ++cx)
            {
                for(int cy = y0; cy <= y1; ++cy)
                {
                    if (_idCellDict.TryGetValue(Key(cx, cy), out var list))
                    {
                        for(int i = 0; i < list.Count; ++i)
                        {
                            _queryList.Add(list[i]);
                        }
                    }
                }
            }
            return _queryList;
        }

        private int FloorCell(float v)
        {
            return (int)global::System.Math.Floor(v / _cellSize);
        }

        private long Key(int cx, int cy)
        {
            return ((long)cx << 32) ^ (uint)cy;
        }
    }
}
