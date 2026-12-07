using System;
using Game.Core;

namespace Game.Combat
{
    public static class CombatGraze
    {
        public static void Tick(CombatContext context, DamageSystem damage)
        {
            var augment = context.Augment;
            if (context.Over || augment.Downed || damage.ElpisHittable() == false)
            {
                return;
            }
            var skills = SkillTriggers.Grazes(context);
            var config = GameRoot.Instance.UltimateConfigDataContainer.Data;
            var p = context.PlayerState;
            var elpisRadius = CombatCollision.ElpisRadius(context);
            var reach = elpisRadius + GameRoot.Instance.AugmentConfigDataContainer.Data.GrazeDistance;
            var shots = context.EnemyShotList;
            for(int i = 0; i < shots.Count; ++i)
            {
                var shot = shots[i];
                if (shot.Removed || shot.Grazed)
                {
                    continue;
                }
                var dx = shot.X - p.X;
                var dy = shot.Y - p.Y;
                var edge = shot.EdgeDistance(p.X, p.Y);
                if (edge <= elpisRadius || edge > reach || dx * shot.Vx + dy * shot.Vy <= 0f)
                {
                    continue;
                }
                shot.Grazed = true;
                var toward = (float)Math.Atan2(-dy, -dx);
                CombatFx.AddPop(context, config.GrazeSparkPath, shot.X - dx * 0.3f, shot.Y - dy * 0.3f, config.GrazeSparkRadius, toward);
                if (skills)
                {
                    SkillTriggers.Graze(context, damage, shot);
                }
            }
        }
    }
}
