using System;
using System.Collections.Generic;
using Game.Core;
using Game.Utility;

namespace Game.Combat
{
    public class MovePathBaked
    {
        public MovePathType Code;
        public bool Closed;
        public float[] XArray;
        public float[] YArray;
        public float[] CumulativeArray;
        public float Length;
    }

    public static class MovePathTable
    {
        private const int SegmentsPerSpan = 10;

        private static List<MovePathBaked> _pathList;
        private static Dictionary<MovePathType, int> _pathTypeIdDict;

        public static int IdOf(MovePathType pathType)
        {
            Ensure();
            int id;
            return _pathTypeIdDict.TryGetValue(pathType, out id) ? id : 0;
        }

        public static MovePathBaked Get(int id)
        {
            Ensure();
            return id >= 1 && id <= _pathList.Count ? _pathList[id - 1] : null;
        }

        public static int Count
        {
            get
            {
                Ensure();
                return _pathList.Count;
            }
        }

        public static void Warm()
        {
            Ensure();
            ActionScript.Move.PathTag.Sampler = Sample;
        }

        public static bool Sample(int id, float distance,
            out float x, out float y, out float dirX, out float dirY)
        {
            x = y = dirX = dirY = 0f;
            var path = Get(id);
            if (path == null || path.Length <= 0f)
                {
                return false;
            }

            var d = distance % path.Length;
            if (d < 0f)
            {
                d += path.Length;
            }

            var cum = path.CumulativeArray;
            var lo = 0;
            var hi = cum.Length - 1;
            while (lo < hi - 1)
            {
                var mid = (lo + hi) >> 1;
                if (cum[mid] <= d)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            var span = cum[hi] - cum[lo];
            if (span <= 0f)
            {
                span = 1f;
            }
            var f = (d - cum[lo]) / span;
            x = path.XArray[lo] + (path.XArray[hi] - path.XArray[lo]) * f;
            y = path.YArray[lo] + (path.YArray[hi] - path.YArray[lo]) * f;

            var dx = path.XArray[hi] - path.XArray[lo];
            var dy = path.YArray[hi] - path.YArray[lo];
            var len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len > 1e-6f)
            {
                dirX = dx / len;
                dirY = dy / len;
            }
            return true;
        }

        private static void Ensure()
        {
            if (_pathList != null)
            {
                return;
            }
            _pathList = new List<MovePathBaked>(8);
            _pathTypeIdDict = new Dictionary<MovePathType, int>(8);

            var root = GameRoot.Instance;
            var hubs = root.MovePathDataContainer.AllValueList;
            var points = root.MovePathPointDataContainer;

            for(int i = 0; i < hubs.Count; ++i)
            {
                var hub = hubs[i];
                var list = points.GetGroup(hub.PathType);
                if (list == null || list.Count < 2)
                {
                    Log.Error("[MovePathTable] 점이 모자라다: " + hub.PathType);
                    continue;
                }
                if (list.Count != hub.PointCount)
                {
                    Log.Error("[MovePathTable] " + hub.PathType + " 의 PointCount "
                        + hub.PointCount + " 와 실제 점 " + list.Count + " 이 다르다");
                }
                var baked = Bake(hub.PathType, hub.Closed != 0, list);
                _pathList.Add(baked);
                _pathTypeIdDict[hub.PathType] = _pathList.Count;
            }
        }

        private static MovePathBaked Bake(MovePathType code, bool closed,
            IReadOnlyList<DataLoader.MovePathPointData> points)
        {
            var n = points.Count;
            var px = new float[n];
            var py = new float[n];
            for(int i = 0; i < n; ++i)
            {
                px[i] = points[i].X * CombatContext.ViewW;
                py[i] = points[i].Y * CombatContext.ViewH;
            }

            var spans = closed ? n : n - 1;
            var count = spans * SegmentsPerSpan + 1;
            var sx = new float[count];
            var sy = new float[count];

            var at = 0;
            for(int i = 0; i < spans; ++i)
            {
                var i0 = Index(i - 1, n, closed);
                var i1 = Index(i, n, closed);
                var i2 = Index(i + 1, n, closed);
                var i3 = Index(i + 2, n, closed);
                for(int k = 0; k < SegmentsPerSpan; ++k)
                {
                    var t = k / (float)SegmentsPerSpan;
                    var t2 = t * t;
                    var t3 = t2 * t;
                    sx[at] = 0.5f * ((2f * px[i1]) + (-px[i0] + px[i2]) * t
                        + (2f * px[i0] - 5f * px[i1] + 4f * px[i2] - px[i3]) * t2
                        + (-px[i0] + 3f * px[i1] - 3f * px[i2] + px[i3]) * t3);
                    sy[at] = 0.5f * ((2f * py[i1]) + (-py[i0] + py[i2]) * t
                        + (2f * py[i0] - 5f * py[i1] + 4f * py[i2] - py[i3]) * t2
                        + (-py[i0] + 3f * py[i1] - 3f * py[i2] + py[i3]) * t3);
                    at++;
                }
            }
            sx[at] = closed ? sx[0] : px[n - 1];
            sy[at] = closed ? sy[0] : py[n - 1];

            var cum = new float[count];
            var total = 0f;
            for(int i = 1; i < count; ++i)
            {
                var dx = sx[i] - sx[i - 1];
                var dy = sy[i] - sy[i - 1];
                total += (float)Math.Sqrt(dx * dx + dy * dy);
                cum[i] = total;
            }

            return new MovePathBaked
            {
                Code = code,
                Closed = closed,
                XArray = sx,
                YArray = sy,
                CumulativeArray = cum,
                Length = total > 0f ? total : 1f,
            };
        }

        private static int Index(int k, int n, bool closed)
        {
            if (closed)
            {
                return ((k % n) + n) % n;
            }
            return k < 0 ? 0 : (k > n - 1 ? n - 1 : k);
        }
    }
}
