using System;

namespace Game.Combat
{
    public class PlayerState
    {
        public float X;
        public float Y;
        public float Hp;
        public float MaxHp;
        public float Overheal;
        public ElementType Element;
        public float Angle;
        public float Vx;
        public float Vy;

        public float BodyScale = 1f;

        public float Bank;

        public float BankLastX;

        public bool BankHasLastX;

        public float BurnT;

        public float BurnDamagePerSecond;

        public float BurnTickT;

        public float HealReduction;

        public float PoisonT;

        public float PoisonDamagePerSecond;

        public float PoisonTickT;

        public float AttackReduction;

        public float StunT;

        public float FaintT;

        public float SlowT;

        public float SlowRatio;

        public float HealBonus;

        public float BeamGuardT;

        public float BeamHurtT;

        public float BeamTextT;

        public float BeamPending;

        public float HealScale => (BurnT > 0f ? 1f - HealReduction : 1f) * (1f + HealBonus);

        public float AttackScale => PoisonT > 0f ? 1f - AttackReduction : 1f;

        public float ActionScale => FaintT > 0f ? 0f : SlowT > 0f ? 1f - SlowRatio : 1f;

        public float MoveScale => StunT > 0f ? 0f : ActionScale;

        public void ClearStatus()
        {
            BurnT = BurnDamagePerSecond = BurnTickT = HealReduction = 0f;
            PoisonT = PoisonDamagePerSecond = PoisonTickT = AttackReduction = 0f;
            StunT = FaintT = SlowT = SlowRatio = 0f;
            BeamGuardT = BeamHurtT = BeamTextT = BeamPending = 0f;
        }

        public void TickBeam(float dt)
        {
            BeamGuardT = Math.Max(0f, BeamGuardT - dt);
            BeamHurtT = Math.Max(0f, BeamHurtT - dt);
            BeamTextT = Math.Max(0f, BeamTextT - dt);
        }

        public void Heal(float amount)
        {
            amount *= HealScale;
            Hp = Math.Min(MaxHp, Hp + amount);
        }

        public void HealOver(float amount)
        {
            amount *= HealScale;
            var room = MaxHp - Hp;
            if (amount <= room)
            {
                Hp += amount;
                return;
            }
            Hp = MaxHp;
            Overheal = Math.Min(MaxHp, Overheal + amount - room);
        }
    }
}
