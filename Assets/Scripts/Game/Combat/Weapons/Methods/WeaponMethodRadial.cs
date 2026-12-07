using Game.Core;
using System.Collections.Generic;

namespace Game.Combat
{
    public class WeaponMethodRadial : IWeaponMethod
    {
        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);


        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
        }

        private const string CloneBurstPath = "Weapon/Method/Skill/Module/ShadowCloneBurst";

        private const string CloneMethodPath = "Weapon/Method/Skill/ShadowClone";

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over)
            {
                return;
            }

            var p = Params(req.MethodPath);
            var n = req.Count > 0 ? req.Count : p.Count;
            if (n <= 0)
            {
                return;
            }

            var speed = req.Speed > 0f ? req.Speed : p.Speed;
            if (req.MethodPath == CloneBurstPath)
            {
                speed *= GameRoot.Instance.WeaponMethodCloneDataContainer.Get(CloneMethodPath).BreakSpreadScale;
            }
            var life = p.Fragment ? p.FragmentLife : DeployWeapons.FlyOff;
            if (req.Skill != null)
            {
                if (p.Fragment && req.Except != null && (req.Except.Elite != null || req.Except.LegionBoss != null))
                {
                    req.Except = null;
                }
                var radius = p.Radius * (req.SizeScale > 0f ? req.SizeScale : 1f);
                var bonus = req.Arc > 0f ? SkillTriggers.ArcBonus(req) : 0f;
                for(int i = 0; i < n; ++i)
                {
                    var a = req.Arc > 0f
                        ? WeaponCalculator.FanAngle(req.Angle, i, n, req.Arc)
                        : WeaponCalculator.RadialAngle(req.Angle, i, n);
                    var shot = SkillTriggers.Shoot(context, req, SkillTriggers.Begin(req), req.X, req.Y, a, speed,
                        req.Dmg * SkillTriggers.ArcScale(bonus, a - req.Angle), life, radius);
                    shot.Fragment = p.Fragment;
                    if (req.Via != null && req.Via.Values.Has(AugmentValueType.GrowthRatio) && req.Via.Values.Has(AugmentValueType.Distance))
                    {
                        shot.Shot.FarRatio = req.Via.Values.Get(AugmentValueType.GrowthRatio);
                        shot.Shot.FarDistance = req.Via.Values.Get(AugmentValueType.Distance);
                    }
                }
                return;
            }
            for(int i = 0; i < n; ++i)
            {
                var a = WeaponCalculator.RadialAngle(req.Angle, i, n);
                var shot = DeployWeapons.AddAllyShot(context, req.X, req.Y, a, speed, req.Dmg, life, p.Radius,
                    req.Source, req.PierceCount, req.Explosive, req.Side, req.Drone);
                shot.Fragment = p.Fragment;
            }
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
        }

        private Preset Params(string methodPath)
        {
            var key = methodPath ?? string.Empty;
            if (_keyParamDict.TryGetValue(key, out var p))
            {
                return p;
            }
            
            var data = GameRoot.Instance.WeaponMethodRadialDataContainer.Get(key);
            p.Count = (int)data.Count;
            p.Speed = data.Speed;
            p.FragmentLife = data.FragmentLifeSeconds;
            p.Radius = data.Radius;
            p.Fragment = data.FragmentEnabled;

            _keyParamDict[key] = p;
            return p;
        }

        private struct Preset
        {
            public int Count;
            public float Speed;
            public float FragmentLife;
            public float Radius;
            public bool Fragment;
        }
    }
}
