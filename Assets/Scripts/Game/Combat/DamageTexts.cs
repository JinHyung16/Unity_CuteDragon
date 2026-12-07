using Game.DataLoader;
using System;
using Game.Core;

namespace Game.Combat
{
    public static class DamageTexts
    {
        public static void Add(CombatContext context, Enemy enemy, float amount, bool critical, bool strong)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            if (context == null || context.Over || enemy == null || amount <= 0f
                || GameManager.Instance.SaveMgr.Data.Settings.DamageNumbers == false)
            {
                return;
            }

            var list = context.Fx.DamageTextList;
            if (list.Count >= combatMotionStyleData.DamageTextCapacity)
            {
                list.RemoveAt(0);
            }

            var x = enemy.X + (float)Utility.RandomUtil.Range(combatMotionStyleData.DamageTextOffsetXMin, combatMotionStyleData.DamageTextOffsetXMax);
            var y = enemy.Y - enemy.R - combatMotionStyleData.DamageTextSpawnGapY
                - (float)Utility.RandomUtil.Range(combatMotionStyleData.DamageTextOffsetYMin, combatMotionStyleData.DamageTextOffsetYMax);

            list.Add(new DamageText
            {
                Value = amount,
                Text = Format(amount),
                Critical = critical,
                Strong = strong,
                Age = 0f,
                X = x,
                Y = y,
            });
        }

        public static void AddSustained(CombatContext context, Enemy enemy, float amount, bool strong)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            if (context == null || context.Over || enemy == null || amount <= 0f
                || GameManager.Instance.SaveMgr.Data.Settings.DamageNumbers == false)
            {
                return;
            }

            var list = context.Fx.DamageTextList;
            for(int i = list.Count - 1; i >= 0; --i)
            {
                var entry = list[i];
                if (entry.Sustained == false || entry.EnemyId != enemy.Id)
                {
                    continue;
                }
                entry.Value += amount;
                entry.Text = Format(entry.Value);
                entry.Strong = entry.Strong || strong;
                entry.Age = Math.Min(entry.Age, combatMotionStyleData.DamageTextPopSeconds);
                entry.X = enemy.X;
                entry.Y = enemy.Y - enemy.R - combatMotionStyleData.DamageTextSpawnGapY;
                list[i] = entry;
                return;
            }

            Add(context, enemy, amount, false, strong);
            var last = list.Count - 1;
            if (last >= 0)
            {
                var added = list[last];
                added.Sustained = true;
                added.EnemyId = enemy.Id;
                list[last] = added;
            }
        }

        public static void AddElpis(CombatContext context, float amount)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            if (amount <= 0f || GameManager.Instance.SaveMgr.Data.Settings.DamageNumbers == false)
            {
                return;
            }
            var offset = combatMotionStyleData.ElpisDamageTextOffset;
            AddPlayer(context, DamageTextKindType.Elpis, Format(amount), amount, offset.x, offset.y);
        }

        public static void AddGold(CombatContext context, float amount)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var offset = combatMotionStyleData.ElpisDamageTextOffset;
            AddPlayer(context, DamageTextKindType.Gold, "+" + FormatGold(amount), amount, offset.x, offset.y);
        }

        private static void AddPlayer(CombatContext context, DamageTextKindType kind, string text, float value, float offsetX, float offsetY)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            if (context == null || context.Over)
            {
                return;
            }
            var list = context.Fx.DamageTextList;
            if (list.Count >= combatMotionStyleData.DamageTextCapacity)
            {
                list.RemoveAt(0);
            }
            var p = context.PlayerState;
            list.Add(new DamageText
            {
                Kind = kind,
                Value = value,
                Text = text,
                X = p.X + offsetX,
                Y = p.Y + offsetY,
            });
        }

        public static void AddImmune(CombatContext context, Enemy enemy, SkillEffectType effectType)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            if (context == null || context.Over || enemy == null)
            {
                return;
            }

            var list = context.Fx.DamageTextList;
            for(int i = list.Count - 1; i >= 0; --i)
            {
                var entry = list[i];
                if (entry.Immune && entry.EnemyId == enemy.Id && entry.Effect == effectType)
                {
                    return;
                }
            }
            if (list.Count >= combatMotionStyleData.DamageTextCapacity)
            {
                list.RemoveAt(0);
            }
            list.Add(new DamageText
            {
                Text = Localization.GetString(LocalKey.Combat_Immune),
                Critical = true,
                Immune = true,
                Effect = effectType,
                EnemyId = enemy.Id,
                X = enemy.X,
                Y = enemy.Y - enemy.R - combatMotionStyleData.DamageTextSpawnGapY,
            });
        }

        public static void Tick(CombatContext context, float dt)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var list = context.Fx.DamageTextList;
            if (list.Count == 0)
            {
                return;
            }

            for(int i = list.Count - 1; i >= 0; --i)
            {
                var entry = list[i];
                entry.Age += dt;
                if (entry.Age >= combatMotionStyleData.DamageTextLifeSeconds)
                {
                    list.RemoveAt(i);
                    continue;
                }
                list[i] = entry;
            }
        }

        public static void Clear(CombatContext context)
        {
            context.Fx.DamageTextList.Clear();
        }

        public static float Scale(DamageText entry)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var data = GameRoot.Instance.CombatConfigDataContainer.Data;
            var pop = entry.Critical ? combatMotionStyleData.DamageTextPopScaleCritical : combatMotionStyleData.DamageTextPopScale;
            var popSeconds = Math.Max(0.0001f, combatMotionStyleData.DamageTextPopSeconds);
            var settleSeconds = Math.Max(0.0001f, combatMotionStyleData.DamageTextSettleSeconds);
            var age = entry.Age;
            if (age < popSeconds)
            {
                return pop + (combatMotionStyleData.DamageTextEndScale - pop) * age / popSeconds;
            }
            age -= popSeconds;
            return age < settleSeconds
                ? combatMotionStyleData.DamageTextEndScale + (combatMotionStyleData.DamageTextSettleScale - combatMotionStyleData.DamageTextEndScale) * age / settleSeconds
                : combatMotionStyleData.DamageTextSettleScale;
        }

        public static float Rise(DamageText entry)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var data = GameRoot.Instance.CombatConfigDataContainer.Data;
            return entry.Age < combatMotionStyleData.DamageTextPopSeconds ? 0f : combatMotionStyleData.DamageTextRise * Settle(entry, data);
        }

        public static string Format(float value)
        {
            var run = GameManager.Instance.CombatMgr.Context;
            return Utility.Format.RunDamage(Math.Max(1.0, Math.Round((double)value)), run != null ? run.Augment.Level : 1);
        }

        private static string FormatGold(float value)
        {
            return Utility.Format.Compact(Math.Max(1.0, Math.Round((double)value)));
        }

        private static float Settle(DamageText entry, DataLoader.CombatConfigData data)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var span = combatMotionStyleData.DamageTextLifeSeconds - combatMotionStyleData.DamageTextPopSeconds;
            return span > 0f ? Math.Min(1f, (entry.Age - combatMotionStyleData.DamageTextPopSeconds) / span) : 1f;
        }
    }
}
