using System.Collections.Generic;
using Game.Core;

namespace Game.Combat
{
    public static class CombatTargets
    {
        private static float _sortX;

        private static float _sortY;

        private static readonly global::System.Comparison<Enemy> _byDistance = CompareByDistance;

        private static readonly List<Enemy> _scratchList = new List<Enemy>(64);

        public static Enemy Nearest(CombatContext context, float x, float y)
        {
            Enemy best = null;
            var bd = float.MaxValue;
            var enemies = context.EnemyList;
            var vertical = context.Chart.On;
            var belowY = context.PlayerState.Y + GameRoot.Instance.CombatConfigDataContainer.Data.NearestBelowMargin;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e.Invuln || e.Dead)
                {
                    continue;
                }
                var dx = e.X - x;
                var dy = e.Y - y;
                var d = dx * dx + dy * dy;
                if (vertical && e.Y > belowY)
                {
                    d *= GameRoot.Instance.CombatConfigDataContainer.Data.NearestBelowPenalty;
                }
                if (d < bd)
                {
                    bd = d;
                    best = e;
                }
            }
            return best;
        }

        public static Enemy NearestInView(CombatContext context, float x, float y)
        {
            Enemy best = null;
            var bd = float.MaxValue;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (SkillTargets.Pickable(context, e) == false)
                {
                    continue;
                }
                var dx = e.X - x;
                var dy = e.Y - y;
                var d = dx * dx + dy * dy;
                if (d < bd)
                {
                    bd = d;
                    best = e;
                }
            }
            return best;
        }

        public static Enemy ById(CombatContext context, int id)
        {
            if (id < 0)
            {
                return null;
            }
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                if (enemies[i].Id == id)
                {
                    return enemies[i].Dead ? null : enemies[i];
                }
            }
            return null;
        }

        public static void PickSpreadTargets(CombatContext context, float x, float y, int count, List<Enemy> output)
        {
            output.Clear();
            if (count <= 0)
            {
                return;
            }

            _scratchList.Clear();
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e.Invuln || e.Dead)
                {
                    continue;
                }
                _scratchList.Add(e);
            }
            if (_scratchList.Count == 0)
            {
                return;
            }

            _sortX = x;
            _sortY = y;
            _scratchList.Sort(_byDistance);
            for(int i = 0; i < count; ++i)
            {
                output.Add(_scratchList[i % _scratchList.Count]);
            }
        }

        private static int CompareByDistance(Enemy a, Enemy b)
        {
            return Dist2(a, _sortX, _sortY).CompareTo(Dist2(b, _sortX, _sortY));
        }

        private static float Dist2(Enemy e, float x, float y)
        {
            var dx = e.X - x;
            var dy = e.Y - y;
            return dx * dx + dy * dy;
        }
    }
}
