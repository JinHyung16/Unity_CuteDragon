using System.Collections.Generic;
using Game.Core;

namespace Game.Combat.Pooling
{
    public class CombatPools
    {
        private Stack<HashSet<int>> _hitSetStack = new Stack<HashSet<int>>(64);

        
        public ObjectPool<Enemy> Enemies = new ObjectPool<Enemy>(256);

        public ObjectPool<Projectile> Projectiles = new ObjectPool<Projectile>(512);

        public ObjectPool<EnemyShot> EnemyShots = new ObjectPool<EnemyShot>(512);

        public ObjectPool<DivisionBossBeam> DivisionBossBeams = new ObjectPool<DivisionBossBeam>(16);

        public ObjectPool<DivisionBossTelegraph> DivisionBossTelegraphs = new ObjectPool<DivisionBossTelegraph>(16);

        public ObjectPool<HomingBolt> HomingBolts = new ObjectPool<HomingBolt>(64);

        public ObjectPool<MethodBolt> MethodBolts = new ObjectPool<MethodBolt>(128);

        public ObjectPool<MethodField> MethodFields = new ObjectPool<MethodField>(64);

        public ObjectPool<MethodUnit> MethodUnits = new ObjectPool<MethodUnit>(32);

        public CombatPools()
        {
            Projectiles.Prewarm(256);
            EnemyShots.Prewarm(256);
            Enemies.Prewarm(128);
            HomingBolts.Prewarm(32);
            for(int i = 0; i < 64; ++i)
            {
                _hitSetStack.Push(new HashSet<int>());
            }
        }

        
        public void Release(MethodBolt b)
        {
            if (b == null)
            {
                return;
            }
            ReleaseHitSet(b.HitSet);
            b.HitSet = null;
            MethodBolts.Release(b);
        }

        public void Release(MethodField f)
        {
            if (f == null)
                return;
            
            ReleaseHitSet(f.HitSet);
            f.HitSet = null;
            MethodFields.Release(f);
        }

        public HashSet<int> GetHitSet()
        {
            if (_hitSetStack.Count > 0)
            {
                return _hitSetStack.Pop();
            }
            return new HashSet<int>();
        }

        public void ReleaseHitSet(HashSet<int> set)
        {
            var maxIdleHitSets = GameRoot.Instance.ConstantDataContainer.GetInt(ConstantType.HitSetPoolMaxIdle);
            if (set == null || _hitSetStack.Count >= maxIdleHitSets)
            {
                return;
            }
            set.Clear();
            _hitSetStack.Push(set);
        }

        public void Release(Projectile p)
        {
            if (p == null)
            {
                return;
            }
            ReleaseHitSet(p.HitSet);
            p.HitSet = null;
            Projectiles.Release(p);
        }

    }
}
