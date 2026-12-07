using System;
using Game.Core;
using Game.DataLoader;
using Game.System;

namespace Game.Combat
{
    public static class SkillCombos
    {
        public static bool Is(CombatSkillModule module)
        {
            return GameRoot.Instance.SkillComboDataContainer.Of(module.Data.SkillBreakthroughType) != null;
        }

        public static CombatSkillModule Module(CombatSkill skill, SkillBreakthroughType breakthroughType)
        {
            if (skill == null || skill.BreakthroughSet.Contains(breakthroughType) == false)
            {
                return null;
            }
            for(int i = 0; i < skill.ModuleList.Count; ++i)
            {
                if (skill.ModuleList[i].Data.SkillBreakthroughType == breakthroughType)
                {
                    return skill.ModuleList[i];
                }
            }
            return null;
        }

        public static CombatSkill Owner(CombatContext context, SkillBreakthroughType breakthroughType)
        {
            var skills = context.Augment.Skills.List;
            for(int i = 0; i < skills.Count; ++i)
            {
                if (skills[i].BreakthroughSet.Contains(breakthroughType))
                {
                    return skills[i];
                }
            }
            return null;
        }

        public static CombatSkill Partner(CombatContext context, SkillBreakthroughType breakthroughType)
        {
            var row = GameRoot.Instance.SkillComboDataContainer.Of(breakthroughType);
            var skills = context.Augment.Skills.List;
            for(int i = 0; i < skills.Count; ++i)
            {
                if (skills[i].BaseData.Id == row.PartnerSkillId)
                {
                    return skills[i];
                }
            }
            return null;
        }

        public static void PopThorns(CombatContext context, DamageSystem damage, CombatSkillModule module, Enemy e, float angle)
        {
            var thorn = Partner(context, module.Data.SkillBreakthroughType);
            var stackModule = thorn != null ? thorn.Module(SkillTriggerType.Hit, SkillModuleType.Stack) : null;
            if (stackModule == null || thorn.EnemyStackDict.TryGetValue(e.Id, out var stack) == false || stack.Count <= 0
                || context.Time - stack.At > stackModule.Values.Get(AugmentValueType.HoldSeconds))
            {
                return;
            }
            thorn.EnemyStackDict.Remove(e.Id);
            var v = module.Values;
            var radius = v.Get(AugmentValueType.Radius);
            var shot = new SkillShot { Skill = module.Owner, Via = module, Source = module.Source };
            var x = e.X;
            var y = e.Y;
            for(int i = 0; i < thorn.ModuleList.Count; ++i)
            {
                var burst = thorn.ModuleList[i];
                if (burst.Data.SkillModuleType == SkillModuleType.SubShot && burst.Values.Has(AugmentValueType.StackCap))
                {
                    SkillEffects.Pop(context, shot, null, burst.Data.VisualPath, x, y, radius, angle);
                    break;
                }
            }
            SkillTriggers.Splash(context, damage, shot, x, y, radius,
                thorn.Damage(AugmentValueType.Ratio) * v.Get(AugmentValueType.BurstRatio) * stack.Count, null);
        }

        public static void CloneThorns(CombatContext context, DamageSystem damage, CombatSkill skill, WeaponFireRequest req)
        {
            var module = Module(skill, SkillBreakthroughType.TailSpinComboCloneThorn);
            if (module == null)
            {
                return;
            }
            var clones = context.Augment.Skills.CloneList;
            for(int i = 0; i < clones.Count; ++i)
            {
                var clone = clones[i];
                if (clone.DashTargetId >= 0)
                {
                    continue;
                }
                var copy = req;
                copy.X = clone.X;
                copy.Y = clone.Y;
                copy.Dmg = req.Dmg * module.Values.Get(AugmentValueType.Amount);
                copy.Clone = clone.Shot;
                copy.Shot = null;
                copy.Charge = null;
                WeaponMethods.FireMethod(context, damage, skill.Data.MethodPath, skill.VisualPath, copy);
            }
        }

        public static Enemy Marked(CombatContext context, CombatSkill skill)
        {
            if (Module(skill, SkillBreakthroughType.CuttingWindComboMarked) == null)
            {
                return null;
            }
            return WeaponMethods.BeamHeld(Partner(context, SkillBreakthroughType.CuttingWindComboMarked));
        }

        public static float MarkedCritical(CombatContext context, SkillShot shot, Enemy e)
        {
            if (shot.Main == false || Marked(context, shot.Skill) != e)
            {
                return 0f;
            }
            return Module(shot.Skill, SkillBreakthroughType.CuttingWindComboMarked).Values.Get(AugmentValueType.CriticalChance);
        }

        public static float MarkedTurn(CombatContext context, SkillShot shot, Enemy e)
        {
            if (shot == null || shot.Main == false || Marked(context, shot.Skill) != e)
            {
                return 1f;
            }
            return Module(shot.Skill, SkillBreakthroughType.CuttingWindComboMarked).Values.Or(AugmentValueType.TurnSpeed, 1f);
        }

        public static void Fork(CombatContext context, DamageSystem damage, SkillShot shot, Enemy e)
        {
            var laser = Owner(context, SkillBreakthroughType.LaserBeamComboFork);
            if (laser == null || e.Dead || e.Hp <= 0f || shot.Skill != Partner(context, SkillBreakthroughType.LaserBeamComboFork))
            {
                return;
            }
            var module = Module(laser, SkillBreakthroughType.LaserBeamComboFork);
            var v = module.Values;
            if (shot.Forks >= (int)v.Get(AugmentValueType.MaxCount))
            {
                return;
            }
            shot.Forks++;
            context.DamageLog.Tally(module.Source, "Forks", 1.0);
            var player = context.PlayerState;
            var x = player.X;
            var y = player.Y;
            CombatSquad.Origin(context, laser.Card, ref x, ref y);
            y -= CombatMuzzle.Forward(context, ExclusiveWeapons.ElpisOf(laser.Card));
            var req = new WeaponFireRequest();
            req.X = x;
            req.Y = y;
            req.Angle = (float)Math.Atan2(e.Y - y, e.X - x);
            req.Source = module.Source;
            req.Skill = laser;
            req.Via = module;
            req.Level = 1;
            req.Count = 1;
            req.Dmg = module.Damage(AugmentValueType.Ratio);
            req.Duration = v.Get(AugmentValueType.Seconds);
            req.Tick = v.Get(AugmentValueType.TickSeconds);
            req.SizeScale = v.Or(AugmentValueType.BodyScale, 1f);
            req.Target = e;
            WeaponMethods.FireMethod(context, damage, module.Data.MethodPath, module.Data.VisualPath, req);
        }
    }
}
