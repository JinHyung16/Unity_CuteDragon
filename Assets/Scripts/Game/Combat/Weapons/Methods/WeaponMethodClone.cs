using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Combat
{
    public class WeaponMethodClone : IWeaponMethod, IWeaponMethodRenderSource
    {
        private const string BreakVisualPath = "Weapon/Visual/Skill/Module/ShadowCloneBurst";

        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(2);

        private List<SkillClone> _cloneList;

        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
            _cloneList = context.Augment.Skills.CloneList;
        }

        void IWeaponMethodRenderSource.Collect(List<MethodRenderItem> output)
        {
            if (_cloneList == null)
            {
                return;
            }
            for(int i = 0; i < _cloneList.Count; ++i)
            {
                var clone = _cloneList[i];
                SkillEffects.Track(output, clone, 0, clone.Shot, SkillEffects.VisualOf(clone.Shot), clone.X, clone.Y,
                    SkillTargets.Forward, 0f);
            }
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over || req.Skill == null)
            {
                return;
            }
            var p = Params(req.MethodPath);
            var clones = context.Augment.Skills.CloneList;
            var held = 0;
            for(int i = 0; i < clones.Count; ++i)
            {
                if (clones[i].Shot.Skill == req.Skill)
                {
                    held++;
                }
            }
            var pl = context.PlayerState;
            var n = req.Count > 0 ? req.Count : 1;
            var guard = req.Skill.BreakthroughSet.Contains(SkillBreakthroughType.ShadowReleaseShadowGuard)
                ? pl.MaxHp * req.Skill.Branch.Get(AugmentValueType.MaxHp) : 0f;
            var cross = req.Skill.Module(SkillTriggerType.Fire, SkillModuleType.AngleBonus);
            var tilt = cross != null ? cross.Values.Get(AugmentValueType.Arc) * 0.5f : 0f;
            var bonus = cross != null ? cross.Values.Get(AugmentValueType.ArcBonus) : 0f;
            for(int i = held; i < n; ++i)
            {
                var side = i % 2 == 0 ? 1f : -1f;
                var rank = i / 2 + 1;
                var clone = new SkillClone
                {
                    Shot = SkillTriggers.Begin(req),
                    OffsetX = side * rank * p.Gap,
                    OffsetY = p.Lift,
                    Remain = req.Duration > 0f ? req.Duration : float.MaxValue,
                    Ratio = req.Skill.Values.Get(AugmentValueType.Ratio) * SkillTriggers.ArcScale(bonus, tilt),
                    Tilt = side * tilt,
                    BendPath = cross != null ? cross.Data.MethodPath : null,
                    Follow = p.Follow,
                    Hp = guard,
                    MaxHp = guard,
                };
                clone.X = pl.X;
                clone.Y = pl.Y;
                if (req.Skill.Module(SkillTriggerType.Fire, SkillModuleType.MimicSkill) != null)
                {
                    clone.MimicSkill = PickMimic(context, req.Skill);
                }
                clones.Add(clone);
            }
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
            var clones = context.Augment.Skills.CloneList;
            var pl = context.PlayerState;
            for(int i = clones.Count - 1; i >= 0; --i)
            {
                var clone = clones[i];
                if (context.Augment.Skills.List.Contains(clone.Shot.Skill) == false)
                {
                    clones.RemoveAt(i);
                    continue;
                }
                if (clone.DashTargetId >= 0)
                {
                    TickDash(context, damage, clones, i, dt);
                    continue;
                }
                Refresh(context, clone);
                var k = Math.Min(1f, clone.Follow * dt);
                clone.X += (pl.X + clone.OffsetX - clone.X) * k;
                clone.Y += (pl.Y + clone.OffsetY - clone.Y) * k;
                Mimic(context, damage, clone, dt);
                clone.Remain -= dt;
                if (clone.Remain > 0f)
                {
                    continue;
                }
                if (context.Over == false && BeginDash(context, clone))
                {
                    continue;
                }
                clones.RemoveAt(i);
                if (context.Over == false)
                {
                    SkillTriggers.End(context, damage, clone.Shot, clone.X, clone.Y, SkillTargets.Forward);
                }
            }
        }

        private void Refresh(CombatContext context, SkillClone clone)
        {
            var skill = clone.Shot.Skill;
            var cross = skill.Module(SkillTriggerType.Fire, SkillModuleType.AngleBonus);
            var tilt = cross != null ? cross.Values.Get(AugmentValueType.Arc) * 0.5f : 0f;
            var bonus = cross != null ? cross.Values.Get(AugmentValueType.ArcBonus) : 0f;
            clone.Ratio = skill.Values.Get(AugmentValueType.Ratio) * SkillTriggers.ArcScale(bonus, tilt);
            clone.Tilt = (clone.OffsetX < 0f ? -1f : 1f) * tilt;
            clone.BendPath = cross != null ? cross.Data.MethodPath : null;
            var guard = skill.BreakthroughSet.Contains(SkillBreakthroughType.ShadowReleaseShadowGuard)
                ? context.PlayerState.MaxHp * skill.Branch.Get(AugmentValueType.MaxHp) : 0f;
            if (guard > clone.MaxHp)
            {
                clone.Hp += guard - clone.MaxHp;
                clone.MaxHp = guard;
            }
            if (skill.Module(SkillTriggerType.Fire, SkillModuleType.MimicSkill) != null
                && (clone.MimicSkill == null || context.Augment.Skills.List.Contains(clone.MimicSkill) == false))
            {
                clone.MimicSkill = PickMimic(context, skill);
            }
        }

        private readonly List<CombatSkill> _mimicList = new List<CombatSkill>(16);

        private CombatSkill PickMimic(CombatContext context, CombatSkill owner)
        {
            _mimicList.Clear();
            var skills = context.Augment.Skills.List;
            var clones = context.Augment.Skills.CloneList;
            for(int i = 0; i < skills.Count; ++i)
            {
                var skill = skills[i];
                if (skill == owner || skill.Values.Get(AugmentValueType.Interval) <= 0f)
                {
                    continue;
                }
                var taken = false;
                for(int k = 0; k < clones.Count; ++k)
                {
                    taken |= clones[k].MimicSkill == skill;
                }
                if (taken == false)
                {
                    _mimicList.Add(skill);
                }
            }
            return _mimicList.Count > 0 ? _mimicList[(int)(context.Rand01() * _mimicList.Count) % _mimicList.Count] : null;
        }

        private static void Mimic(CombatContext context, DamageSystem damage, SkillClone clone, float dt)
        {
            var skill = clone.MimicSkill;
            if (skill == null || context.Over || context.Augment.Skills.List.Contains(skill) == false)
            {
                return;
            }
            clone.MimicCooldown -= dt;
            if (clone.MimicCooldown > 0f || CombatSkills.FireFrom(context, damage, skill, clone.X, clone.Y, true) == false)
            {
                return;
            }
            clone.MimicCooldown = skill.Values.Get(AugmentValueType.Interval);
        }

        public static bool Full(CombatContext context, CombatSkill skill)
        {
            var clones = context.Augment.Skills.CloneList;
            var held = 0;
            for(int i = 0; i < clones.Count; ++i)
            {
                if (clones[i].Shot.Skill == skill)
                {
                    held++;
                }
            }
            return held > 0 && held >= Math.Max(1, (int)skill.Values.Get(AugmentValueType.Count));
        }

        public static bool Guard(CombatContext context, float amount)
        {
            var clones = context.Augment.Skills.CloneList;
            for(int i = 0; i < clones.Count; ++i)
            {
                var clone = clones[i];
                if (clone.DashTargetId >= 0 || clone.Hp <= 0f)
                {
                    continue;
                }
                clone.Hp -= amount;
                clone.GuardHitT = context.Time;
                if (clone.Hp > 0f)
                {
                    return true;
                }
                clones.RemoveAt(i);
                SkillEffects.Pop(context, clone.Shot, null, SkillEffects.VisualOf(clone.Shot), clone.X, clone.Y, 0f,
                    SkillTargets.Forward);
                SkillEffects.Ultimate(context, BreakVisualPath, clone.Shot.Skill.ColorType, clone.X, clone.Y, 0f, 0f, false);
                return true;
            }
            return false;
        }

        private static bool BeginDash(CombatContext context, SkillClone clone)
        {
            var dash = clone.Shot.Skill.Module(SkillTriggerType.End, SkillModuleType.Dash);
            if (dash == null)
            {
                return false;
            }
            var target = SkillTargets.Pick(context, dash.Data.SkillTargetType, clone.X, clone.Y, null);
            if (target == null)
            {
                return false;
            }
            clone.DashTargetId = target.Id;
            clone.DashSeconds = Math.Max(0.01f, dash.Values.Get(AugmentValueType.Seconds));
            clone.DashT = 0f;
            clone.DashFromX = clone.X;
            clone.DashFromY = clone.Y;
            return true;
        }

        private static void TickDash(CombatContext context, DamageSystem damage, List<SkillClone> clones, int index, float dt)
        {
            var clone = clones[index];
            var target = CombatTargets.ById(context, clone.DashTargetId);
            clone.DashT += dt;
            var t = Math.Min(1f, clone.DashT / clone.DashSeconds);
            if (target != null && target.Dead == false)
            {
                clone.X = clone.DashFromX + (target.X - clone.DashFromX) * t;
                clone.Y = clone.DashFromY + (target.Y - clone.DashFromY) * t;
            }
            if (t < 1f && target != null && target.Dead == false)
            {
                return;
            }
            clones.RemoveAt(index);
            if (context.Over == false)
            {
                SkillTriggers.End(context, damage, clone.Shot, clone.X, clone.Y, SkillTargets.Forward);
            }
        }

        private Preset Params(string methodPath)
        {
            var key = methodPath ?? string.Empty;
            if (_keyParamDict.TryGetValue(key, out var p))
            {
                return p;
            }
            var data = GameRoot.Instance.WeaponMethodCloneDataContainer.Get(key);
            p.Gap = data.SideGap;
            p.Lift = data.OffsetY;
            p.Follow = data.FollowRate;
            _keyParamDict[key] = p;
            return p;
        }

        private struct Preset
        {
            public float Gap;
            public float Lift;
            public float Follow;
        }
    }
}
