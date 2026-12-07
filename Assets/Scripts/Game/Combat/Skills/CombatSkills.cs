using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;

namespace Game.Combat
{
    public static class CombatSkills
    {
        private static readonly Dictionary<AugmentKindType, CombatSkill> _kindTypePreviousDict =
            new Dictionary<AugmentKindType, CombatSkill>(16);

        private static readonly Dictionary<int, CombatSkillModule> _idPreviousModuleDict =
            new Dictionary<int, CombatSkillModule>(32);

        private static readonly SkillValues _base = new SkillValues();

        private static readonly List<ValueOp> _opList = new List<ValueOp>(16);

        private static readonly HashSet<SkillBreakthroughType> _breakthroughTypeSet = new HashSet<SkillBreakthroughType>();

        private readonly struct ValueOp
        {
            public readonly AugmentValueType ValueType;

            public readonly ValueOperationType OperationType;

            public readonly float Value;

            public readonly SkillBreakthroughType Breakthrough;

            public ValueOp(AugmentValueType valueType, ValueOperationType operationType, float value,
                SkillBreakthroughType breakthrough = SkillBreakthroughType.None)
            {
                ValueType = valueType;
                OperationType = operationType;
                Value = value;
                Breakthrough = breakthrough;
            }
        }


        public static void Setup(CombatContext context)
        {
            context.Augment.Skills.ClearRun();
            SkillTriggers.ClearLatches();
        }

        public static float Unit(CombatContext context)
        {
            var s = context.Stats;
            return (float)(s.BaseShotDamage * s.AugmentWeaponDamageMultiplier);
        }

        public static string SourceOf(AugmentKindType kindType)
        {
            return GameRoot.Instance.AugmentDataContainer.Get(kindType).CardName;
        }

        public static CombatSkill Get(CombatContext context, AugmentKindType card)
        {
            return context.Augment.Skills.Get(card);
        }

        public static CombatSkill BySource(CombatContext context, string source)
        {
            if (string.IsNullOrEmpty(source))
            {
                return null;
            }
            return context.Augment.Skills.SourceDict.TryGetValue(source, out var skill) ? skill : null;
        }

        private static readonly AugmentValueType[] DurationTypeArray =
        {
            AugmentValueType.HoldSeconds, AugmentValueType.BurnSeconds, AugmentValueType.SlowSeconds,
            AugmentValueType.FreezeSeconds, AugmentValueType.StunSeconds,
        };

        private static void ScaleDurations(CombatSkill skill, float scale)
        {
            if (scale == 1f)
            {
                return;
            }
            var effect = skill.Effect;
            effect.BurnSeconds *= scale;
            effect.SlowSeconds *= scale;
            effect.StunSeconds *= scale;
            skill.Effect = effect;
            var values = skill.Values;
            for(int i = 0; i < DurationTypeArray.Length; ++i)
            {
                if (values.Has(DurationTypeArray[i]))
                {
                    values.Apply(DurationTypeArray[i], ValueOperationType.Multiply, scale);
                }
            }
        }

        public static void Build(CombatContext context, StatSnapshot s)
        {
            var state = context.Augment;
            var skills = state.Skills;
            _kindTypePreviousDict.Clear();
            for(int i = 0; i < skills.List.Count; ++i)
            {
                _kindTypePreviousDict[skills.List[i].Card] = skills.List[i];
            }
            skills.List.Clear();

            var augments = GameRoot.Instance.AugmentDataContainer;
            var unit = (float)(s.BaseShotDamage * s.AugmentWeaponDamageMultiplier);
            var order = state.OrderList;
            for(int i = 0; i < order.Count; ++i)
            {
                var card = order[i];
                var cardData = augments.Get(card);
                if (cardData == null || cardData.AugmentType != AugmentType.Skill)
                {
                    continue;
                }
                var acquired = _kindTypePreviousDict.TryGetValue(card, out var skill) == false;
                if (acquired)
                {
                    skill = new CombatSkill { Card = card };
                }
                Fill(context, skill, unit * CombatSquad.SkillScale(context, card));
                if (acquired)
                {
                    var player = context.PlayerState;
                    SkillEffects.Ultimate(context, GameRoot.Instance.AugmentConfigDataContainer.Data.AcquireVisualPath,
                        skill.ColorType, player.X, player.Y, SkillTargets.Forward, 0f, false);
                }
                ScaleDurations(skill, (float)s.SkillDurationMultiplier
                    * (SubAugments.SubOwned(context, card, out var subOwner) ? SubAugments.SpreadLife(context, subOwner) : 1f));
                skills.List.Add(skill);
                Register(skills, skill);
            }
        }

        private static void Fill(CombatContext context, CombatSkill skill, float unit)
        {
            var state = context.Augment;
            var root = GameRoot.Instance;
            var augments = root.AugmentDataContainer;
            var table = root.SkillDataContainer;
            var card = skill.Card;
            var cardData = augments.Get(card);
            var baseSkill = table.Get(cardData.SkillId);
            var awakenData = root.SkillBreakthroughDataContainer.UniqueOf(card);
            skill.Awakened = awakenData != null && CombatAugments.HasBreakthrough(context, awakenData.Id);
            skill.BaseData = baseSkill;
            skill.Data = baseSkill;
            skill.Source = skill.Data.Name;
            skill.ColorType = skill.Data.ColorType;
            skill.VisualPath = skill.Data.VisualPath;
            skill.Unit = unit;
            skill.Live = false;

            var scale = CombatAugments.LevelScale(card);
            var values = skill.Values;
            values.Clear();
            ApplyRows(values, root.SkillValueDataContainer.GetSkill(baseSkill.Id), scale);

            values.CopyTo(_base);
            _opList.Clear();
            var upgrades = root.SkillUpgradeDataContainer.GetSkill(card);
            for(int u = 0; u < upgrades.Count; ++u)
            {
                var picks = CombatAugments.UpgradesOf(context, upgrades[u].Id);
                var ops = root.SkillUpgradeValueDataContainer.GetUpgrade(upgrades[u].Id);
                for(int n = 0; n < picks; ++n)
                {
                    for(int k = 0; k < ops.Count; ++k)
                    {
                        _opList.Add(new ValueOp(ops[k].AugmentValueType, ops[k].ValueOperationType, ops[k].Value));
                    }
                }
            }

            _breakthroughTypeSet.Clear();
            foreach (var breakthroughId in state.BreakthroughSet)
            {
                var breakthrough = root.SkillBreakthroughDataContainer.Get(breakthroughId);
                if (breakthrough.AugmentKindType != card)
                {
                    continue;
                }
                _breakthroughTypeSet.Add(breakthrough.SkillBreakthroughType);
                if (string.IsNullOrEmpty(breakthrough.VisualPath) == false)
                {
                    skill.VisualPath = breakthrough.VisualPath;
                }
                var ops = root.SkillBreakthroughValueDataContainer.GetBreakthrough(breakthrough.SkillBreakthroughType);
                for(int k = 0; k < ops.Count; ++k)
                {
                    _opList.Add(new ValueOp(ops[k].AugmentValueType, ops[k].ValueOperationType, ops[k].Value,
                        breakthrough.SkillBreakthroughType));
                }
            }

            var combos = root.SkillComboDataContainer.AllValueList;
            for(int i = 0; i < combos.Count; ++i)
            {
                if (combos[i].SkillId == baseSkill.Id && Holds(context, combos[i].PartnerSkillId))
                {
                    _breakthroughTypeSet.Add(combos[i].SkillBreakthroughType);
                    if (skill.BreakthroughSet.Contains(combos[i].SkillBreakthroughType) == false)
                    {
                        state.Skills.ComboNoticeList.Add(combos[i].Id);
                    }
                }
            }

            skill.BreakthroughSet.Clear();
            skill.BreakthroughSet.UnionWith(_breakthroughTypeSet);
            _idPreviousModuleDict.Clear();
            for(int i = 0; i < skill.ModuleList.Count; ++i)
            {
                _idPreviousModuleDict[skill.ModuleList[i].Data.Id] = skill.ModuleList[i];
            }
            skill.ModuleList.Clear();
            var modules = root.SkillModuleDataContainer;
            AddModules(skill, modules.GetSkill(baseSkill.Id), scale);
            foreach (var breakthroughType in _breakthroughTypeSet)
            {
                AddModules(skill, modules.GetBreakthrough(breakthroughType), scale);
            }

            _base.CopyTo(skill.Branch);
            for(int k = 0; k < _opList.Count; ++k)
            {
                var op = _opList[k];
                skill.Branch.Apply(op.ValueType, op.OperationType, op.Value);
                if (_base.Has(op.ValueType) == false && ApplyToModules(skill, op))
                {
                    continue;
                }
                values.Apply(op.ValueType, op.OperationType, op.Value);
            }

            skill.BaseRatio = values.Get(AugmentValueType.Ratio);
            skill.CriticalChance = values.Get(AugmentValueType.CriticalChance);
            skill.CriticalDamage = values.Get(AugmentValueType.CriticalDamage);

            skill.Effect = new SkillEffect
            {
                BurnSeconds = values.Get(AugmentValueType.BurnSeconds),
                BurnScale = values.Or(AugmentValueType.BurnRatio, 1f),
                BurnStack = (int)values.Get(AugmentValueType.BurnStack),
                SlowSeconds = values.Get(AugmentValueType.SlowSeconds),
                SlowChance = values.Or(AugmentValueType.Chance, 1f),
                StunSeconds = values.Get(AugmentValueType.StunSeconds),
                Kind = card,
            };
        }

        public static bool Holds(CombatContext context, int skillId)
        {
            var augments = GameRoot.Instance.AugmentDataContainer;
            var order = context.Augment.OrderList;
            for(int i = 0; i < order.Count; ++i)
            {
                var data = augments.Get(order[i]);
                if (data != null && data.AugmentType == AugmentType.Skill && data.SkillId == skillId)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ApplyToModules(CombatSkill skill, ValueOp op)
        {
            var applied = false;
            var owned = false;
            for(int i = 0; i < skill.ModuleList.Count; ++i)
            {
                owned |= op.Breakthrough != SkillBreakthroughType.None
                    && skill.ModuleList[i].Data.SkillBreakthroughType == op.Breakthrough;
            }
            for(int i = 0; i < skill.ModuleList.Count; ++i)
            {
                var values = skill.ModuleList[i].Values;
                var owner = skill.ModuleList[i].Data.SkillBreakthroughType;
                if (owned && owner != SkillBreakthroughType.None && owner != op.Breakthrough)
                {
                    continue;
                }
                if (values.Has(op.ValueType) && SkillTriggers.Refires(skill.ModuleList[i]) == false)
                {
                    values.Apply(op.ValueType, op.OperationType, op.Value);
                    applied = true;
                }
            }
            return applied;
        }

        private static void ApplyRows(SkillValues values, IReadOnlyList<SkillValueData> rows, float scale)
        {
            for(int k = 0; k < rows.Count; ++k)
            {
                var row = rows[k];
                values.Apply(row.AugmentValueType, row.ValueOperationType, row.LevelScaled ? row.Value * scale : row.Value);
            }
        }

        private static void AddModules(CombatSkill skill, IReadOnlyList<SkillModuleData> rows, float scale)
        {
            var moduleValues = GameRoot.Instance.SkillModuleValueDataContainer;
            for(int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                if (_idPreviousModuleDict.TryGetValue(row.Id, out var module) == false)
                {
                    module = new CombatSkillModule();
                }
                module.Data = row;
                module.Owner = skill;
                module.Values.Clear();
                var values = moduleValues.GetModule(row.Id);
                for(int k = 0; k < values.Count; ++k)
                {
                    var value = values[k];
                    module.Values.Apply(value.AugmentValueType, ValueOperationType.Set,
                        value.LevelScaled ? value.Value * scale : value.Value);
                }
                module.Source = row.InheritEffect || row.SkillModuleType == SkillModuleType.Rebound
                    || string.IsNullOrEmpty(row.MethodPath)
                    || row.MethodPath == skill.Data.MethodPath || row.MethodPath == skill.BaseData.MethodPath
                    ? skill.Source
                    : WeaponMethods.NameOf(row.MethodPath);
                skill.ModuleList.Add(module);
            }
        }

        private static void Register(CombatSkillState skills, CombatSkill skill)
        {
            skills.SourceDict[skill.Source] = skill;
            if (skill.Effect.Any)
            {
                skills.KeyEffectDict[skill.Source] = skill.Effect;
            }
            for(int i = 0; i < skill.ModuleList.Count; ++i)
            {
                var module = skill.ModuleList[i];
                var source = module.Source;
                if (skills.SourceDict.ContainsKey(source) == false)
                {
                    skills.SourceDict[source] = skill;
                }
                if (source != skill.Source && module.Data.SkillModuleType == SkillModuleType.SubShot
                    && module.Data.SkillEffectType != SkillEffectType.None)
                {
                    skills.KeyEffectDict[source] = EffectOf(skill, module);
                }
            }
        }

        private static SkillEffect EffectOf(CombatSkill skill, CombatSkillModule module)
        {
            var whole = skill.Effect;
            var effect = new SkillEffect { Kind = whole.Kind };
            switch (module.Data.SkillEffectType)
            {
                case SkillEffectType.Burn:
                    effect.BurnSeconds = module.Values.Or(AugmentValueType.BurnSeconds, whole.BurnSeconds);
                    effect.BurnScale = whole.BurnScale;
                    break;
                case SkillEffectType.Stun:
                    effect.StunSeconds = module.Values.Or(AugmentValueType.StunSeconds, whole.StunSeconds);
                    break;
                case SkillEffectType.Slow:
                    effect.SlowSeconds = module.Values.Or(AugmentValueType.SlowSeconds, whole.SlowSeconds);
                    effect.SlowChance = module.Values.Or(AugmentValueType.Chance, whole.SlowChance);
                    break;
            }
            return effect;
        }

        public static void Tick(CombatContext context, DamageSystem damage, float dt)
        {
            var skills = context.Augment.Skills;

            TickEchoes(context, damage, dt);
            SkillTriggers.TickLatches(context, damage, dt);
            SkillTriggers.TickWalls(context, dt);
            SkillTriggers.FlushApplied(context, damage);

            DragonForce.Tick(context, dt);
            var cooldownScale = CooldownScale(context);
            var action = context.PlayerState.ActionScale;
            var list = skills.List;
            for(int i = 0; i < list.Count; ++i)
            {
                var skill = list[i];
                if (action > 0f)
                {
                    SkillTriggers.TickTimers(context, damage, skill, dt * action, cooldownScale);
                }
                if (string.IsNullOrEmpty(skill.Data.MethodPath) || context.Over || action <= 0f)
                {
                    continue;
                }
                var interval = skill.Values.Get(AugmentValueType.Interval);
                if (interval <= 0f)
                {
                    if (skill.Live == false && Fire(context, damage, skill))
                    {
                        skill.Live = true;
                    }
                    continue;
                }
                if (WeaponMethodClone.Full(context, skill))
                {
                    continue;
                }
                skill.Cooldown -= dt * action * CoreSetEffects.CooldownSpeed(context);
                var ready = SkillTargets.Ready(context, skill.Data.SkillTargetType);
                if (ready == false)
                {
                    skill.Frenzy = 0;
                }
                if (skill.Cooldown > 0f || ready == false)
                {
                    continue;
                }
                if (Fire(context, damage, skill))
                {
                    skill.Cooldown = interval * cooldownScale / Frenzy(skill);
                }
            }

            TickFans(skills, dt);
            SkillStatus.Tick(context, dt);
        }

        public static float CooldownScale(CombatContext context)
        {
            var max = GameRoot.Instance.SkillConfigDataContainer.Data.SkillCooldownReductionMax;
            return 1f - (float)Math.Min(max, Math.Max(0.0, context.Stats.SkillCooldownReduction));
        }

        private static float Frenzy(CombatSkill skill)
        {
            var v = skill.Branch;
            if (v.Has(AugmentValueType.AttackSpeed) == false)
            {
                return 1f;
            }
            skill.Frenzy = Math.Min((int)v.Get(AugmentValueType.MaxCount), skill.Frenzy + 1);
            return 1f + v.Get(AugmentValueType.AttackSpeed) * skill.Frenzy;
        }

        private static void TickFans(CombatSkillState skills, float dt)
        {
            var fans = skills.FanList;
            for(int i = fans.Count - 1; i >= 0; --i)
            {
                var fan = fans[i];
                fan.Life -= dt;
                if (fan.Life <= 0f || fan.Removed)
                {
                    fans.RemoveAt(i);
                }
            }
        }

        private static void TickEchoes(CombatContext context, DamageSystem damage, float dt)
        {
            var echoes = context.Augment.Skills.EchoList;
            for(int i = echoes.Count - 1; i >= 0; --i)
            {
                var echo = echoes[i];
                echo.Delay -= dt;
                if (echo.Delay > 0f)
                {
                    echoes[i] = echo;
                    continue;
                }
                echoes.RemoveAt(i);
                if (context.Over == false)
                {
                    var req = echo.Request;
                    WeaponMethods.FireMethod(context, damage, req.MethodPath, req.VisualPath, req);
                }
            }
        }

        public static bool Fire(CombatContext context, DamageSystem damage, CombatSkill skill)
        {
            var p = context.PlayerState;
            var x = p.X;
            var y = p.Y;
            CombatSquad.Origin(context, skill.Card, ref x, ref y);
            y -= CombatMuzzle.Forward(context, ExclusiveWeapons.ElpisOf(skill.Card));
            return FireFrom(context, damage, skill, x, y);
        }

        public static bool FireFrom(CombatContext context, DamageSystem damage, CombatSkill skill, float x, float y,
            bool mimic = false)
        {
            var targetType = skill.Data.SkillTargetType;

            var req = new WeaponFireRequest();
            req.X = x;
            req.Y = y;
            req.Source = skill.Source;
            req.Skill = skill;
            req.Level = 1;
            req.Dmg = skill.Damage(AugmentValueType.Ratio) * CoreSetEffects.ResetDamageScale(context, skill);
            req.Angle = SkillTargets.Aim(context, targetType, x, y, null, out req.Target);
            if ((targetType == SkillTargetType.Nearest || targetType == SkillTargetType.Strongest) && req.Target == null)
            {
                return false;
            }
            var follow = skill.Module(SkillTriggerType.Fire, SkillModuleType.Follow);
            if (follow != null && WeaponMethods.Get(skill.Data.MethodPath) is WeaponMethodBeamHold
                && WeaponMethodBeamHold.Catch(context, follow, x, y, null) == null)
            {
                return false;
            }
            Shape(skill, skill.Data.MethodPath, ref req);
            if (req.Count > 0 && skill.BreakthroughSet.Contains(SkillBreakthroughType.GoldShowerRain)
                && context.Rand01() < skill.Branch.Get(AugmentValueType.Chance))
            {
                req.Count *= 2;
            }
            req.SpeedScale = skill.Branch.Or(AugmentValueType.ProjectileSpeed, 1f);
            if (req.Count > 0 && WeaponMethods.Get(skill.Data.MethodPath) is WeaponMethodStraight == false
                && context.Stats.SkillCountChance > 0d && context.Rand01() < context.Stats.SkillCountChance)
            {
                req.Count++;
            }
            req.SizeScale = (req.SizeScale > 0f ? req.SizeScale : 1f) * (float)context.Stats.SkillAreaMultiplier
                * skill.Values.Or(AugmentValueType.BodyScale, 1f)
                * (SubAugments.SubOwned(context, skill.Card, out var subOwner) ? SubAugments.SpreadArea(context, subOwner) : 1f);

            SkillTriggers.Charge(skill, ref req);
            var fired = WeaponMethods.FireMethod(context, damage, skill.Data.MethodPath, skill.VisualPath, req);
            SkillTriggers.OnFire(context, damage, skill, req);
            if (fired && mimic == false)
            {
                SkillCombos.CloneThorns(context, damage, skill, req);
            }
            if (fired && CoreSetEffects.RollReset(context, skill))
            {
                return false;
            }
            return fired;
        }

        public static void Shape(CombatSkill skill, string methodPath, ref WeaponFireRequest req)
        {
            var v = skill.Values;
            var count = v.Has(AugmentValueType.Count) ? (int)v.Get(AugmentValueType.Count) : 0;
            var persistent = v.Get(AugmentValueType.Interval) <= 0f;

            switch (WeaponMethods.Get(methodPath))
            {
                case WeaponMethodLob _:
                    req.Count = count;
                    req.BlastRadius = v.Get(AugmentValueType.Radius);
                    req.Jumps = (int)v.Get(AugmentValueType.Bounce);
                    break;
                case WeaponMethodBoomerang _:
                    req.Count = count;
                    req.Range = v.Get(AugmentValueType.Distance);
                    req.SizeScale = v.Or(AugmentValueType.AreaScale, 1f);
                    req.Jumps = (int)v.Get(AugmentValueType.Bounce);
                    break;
                case WeaponMethodDrop _:
                    req.Count = count;
                    req.BlastRadius = v.Get(AugmentValueType.Radius);
                    req.Step = v.Get(AugmentValueType.Seconds);
                    break;
                case WeaponMethodPullBall _:
                    req.Count = count;
                    req.Arc = v.Get(AugmentValueType.Arc);
                    req.Radius = v.Get(AugmentValueType.Radius);
                    break;
                case WeaponMethodCone _:
                    req.Range = v.Get(AugmentValueType.Distance);
                    req.Arc = v.Get(AugmentValueType.Arc);
                    req.Duration = persistent ? float.MaxValue
                        : v.Has(AugmentValueType.Seconds) ? v.Get(AugmentValueType.Seconds) : 0f;
                    req.Once = persistent == false && v.Has(AugmentValueType.Seconds) == false;
                    break;
                case WeaponMethodSpread _:
                    req.Count = count;
                    req.Arc = Math.Min(v.Get(AugmentValueType.Arc), WeaponCalculator.Pi);
                    req.SizeScale = v.Or(AugmentValueType.AreaScale, 1f);
                    break;
                case WeaponMethodStraight _:
                    req.Count = count;
                    break;
                case WeaponMethodLance _:
                    req.Count = count;
                    req.Width = v.Has(AugmentValueType.Width) ? v.Get(AugmentValueType.Width) : 0f;
                    break;
                case WeaponMethodBeamHold _:
                    req.Duration = v.Get(AugmentValueType.Seconds);
                    req.Range = v.Get(AugmentValueType.Distance);
                    req.Tick = v.Get(AugmentValueType.TickSeconds);
                    req.Dmg *= 1f + skill.Heat;
                    break;
                case WeaponMethodHoming _:
                    req.Count = count;
                    req.BlastRadius = v.Get(AugmentValueType.Radius);
                    req.TurnSpeed = v.Or(AugmentValueType.TurnSpeed, 1f);
                    req.Jumps = (int)v.Get(AugmentValueType.Bounce);
                    req.LifeScale = v.Or(AugmentValueType.LifeScale, 1f);
                    req.HitScale = v.Or(AugmentValueType.MaxCount, 1f);
                    break;
                case WeaponMethodBounce _:
                    req.Count = count;
                    req.Arc = v.Get(AugmentValueType.Arc);
                    req.Jumps = (int)v.Get(AugmentValueType.Bounce);
                    req.BounceRange = v.Get(AugmentValueType.Range);
                    break;
                case WeaponMethodWave _:
                    req.Count = count;
                    req.SizeScale = v.Or(AugmentValueType.AreaScale, 1f);
                    break;
                case WeaponMethodRadial _:
                    req.Count = count;
                    break;
                case WeaponMethodClone _:
                    req.Count = count;
                    req.Duration = persistent ? 0f : v.Get(AugmentValueType.Seconds);
                    break;
                case WeaponMethodLockBeam _:
                    req.Count = count;
                    req.Range = v.Get(AugmentValueType.Range);
                    req.Duration = v.Get(AugmentValueType.Seconds);
                    req.Tick = v.Get(AugmentValueType.TickSeconds);
                    break;
                case WeaponMethodOrbit _:
                    req.Count = count;
                    req.Radius = v.Get(AugmentValueType.Range);
                    req.Duration = persistent || v.Has(AugmentValueType.Seconds) == false ? float.MaxValue
                        : v.Get(AugmentValueType.Seconds);
                    break;
            }
        }
    }
}
