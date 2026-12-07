using System;
using Game.Core;
using System.Collections.Generic;

namespace Game.Combat
{
    public class WeaponMethodBoomerang : IWeaponMethod
    {
        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);

        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over || req.Skill == null)
            {
                return;
            }

            var p = Params(req.MethodPath);
            var n = req.Count > 0 ? req.Count : Math.Max(1, p.Count);
            var speed = p.Speed * SkillTriggers.SpeedOf(req);
            var radius = p.Radius * (req.SizeScale > 0f ? req.SizeScale : 1f);
            var sideX = -(float)Math.Sin(req.Angle);
            var sideY = (float)Math.Cos(req.Angle);
            for(int i = 0; i < n; ++i)
            {
                var offset = (i - (n - 1) * 0.5f) * p.CrossGap;
                var pr = SkillTriggers.Shoot(context, req, SkillTriggers.Begin(req), req.X + sideX * offset, req.Y + sideY * offset,
                    req.Angle, speed, req.Dmg, DeployWeapons.FlyOff, radius);
                if (req.Via == null && req.Jumps > 0)
                {
                    pr.Seek = true;
                    pr.Curve = req.Jumps;
                    pr.CurveTurn = p.CurveTurn;
                }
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

            var data = GameRoot.Instance.WeaponMethodBoomerangDataContainer.Get(key);
            p.Count = (int)data.Count;
            p.Speed = data.Speed;
            p.Radius = data.Radius;
            p.CrossGap = data.CrossGap;
            p.CurveTurn = data.TurnSpeed;

            _keyParamDict[key] = p;
            return p;
        }

        private struct Preset
        {
            public int Count;
            public float Speed;
            public float Radius;
            public float CrossGap;
            public float CurveTurn;
        }
    }
}
