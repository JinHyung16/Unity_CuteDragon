using System;
using Game.Core;
using Game.DataLoader;
using Game.System;

namespace Game.Combat
{
    public sealed class SubShieldState
    {
        public bool Up;

        public float Timer;

        public int Turn;

        public void Clear()
        {
            Up = false;
            Timer = 0f;
            Turn = 0;
        }
    }

    public static class SubAugments
    {
        private const float SpawnDelaySeconds = 0.5f;

        public static bool ResonanceOn(CombatContext context)
        {
            var subs = context.SubList;
            if (subs.Count < 2 || CombatAugments.StageOf(context, AugmentKindType.SubResonance) <= 0)
            {
                return false;
            }
            var root = GameRoot.Instance.ElpisDataContainer;
            var main = root.Get(CombatSquad.Main(context)).ElementType;
            var a = root.Get(subs[0].Id).ElementType;
            var b = root.Get(subs[1].Id).ElementType;
            return main != a && main != b && a != b;
        }

        public static float Resonance(CombatContext context)
        {
            return ResonanceOn(context) ? CombatAugmentStats.Value(context, AugmentKindType.SubResonance, AugmentValueType.DamageBonus) : 0f;
        }

        public static float SpreadArea(CombatContext context, int elpisId)
        {
            return 1f + CombatAugmentStats.Value(context, AugmentKindType.SubSpread, AugmentValueType.AreaScale)
                * (float)GameManager.Instance.ElpisMgr.SubRate(elpisId);
        }

        public static float SpreadLife(CombatContext context, int elpisId)
        {
            return 1f + CombatAugmentStats.Value(context, AugmentKindType.SubSpread, AugmentValueType.LifeScale)
                * (float)GameManager.Instance.ElpisMgr.SubRate(elpisId);
        }

        public static bool SubOwned(CombatContext context, AugmentKindType skillKind, out int elpisId)
        {
            elpisId = ExclusiveWeapons.ElpisOf(skillKind);
            var subs = context.SubList;
            for(int i = 0; elpisId != 0 && i < subs.Count; ++i)
            {
                if (subs[i].Id == elpisId)
                {
                    return true;
                }
            }
            return false;
        }

        public static void Tick(CombatContext context, float dt)
        {
            var shield = context.SubShield;
            var fx = context.Fx;
            var stage = CombatAugments.StageOf(context, AugmentKindType.SubShield);
            if (stage <= 0 || context.SubList.Count == 0)
            {
                shield.Clear();
                fx.ShieldUp = false;
                return;
            }
            if (shield.Up == false)
            {
                shield.Timer -= dt;
                if (shield.Timer <= 0f)
                {
                    shield.Up = true;
                }
            }
            fx.ShieldUp = shield.Up;
            fx.ShieldColor = ColorOf(context, shield.Turn);
        }

        public static bool Block(CombatContext context)
        {
            var shield = context.SubShield;
            if (shield.Up == false)
            {
                return false;
            }
            var subs = context.SubList;
            var recharge = CombatAugmentStats.Value(context, AugmentKindType.SubShield, AugmentValueType.RechargeSeconds);
            shield.Up = false;
            shield.Timer = Math.Max(SpawnDelaySeconds, recharge);
            shield.Turn++;
            var fx = context.Fx;
            fx.ShieldUp = false;
            fx.ShieldBreakColor = ColorOf(context, shield.Turn - 1);
            fx.ShieldBreakX = context.PlayerState.X;
            fx.ShieldBreakY = context.PlayerState.Y;
            fx.ShieldBreakSerial++;
            return true;
        }

        private static ColorType ColorOf(CombatContext context, int turn)
        {
            var subs = context.SubList;
            if (subs.Count == 0)
            {
                return default(ColorType);
            }
            return GameRoot.Instance.ElpisDataContainer.Get(subs[turn % subs.Count].Id).UltimateColorType;
        }
    }
}
