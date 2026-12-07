namespace Game.System
{
    public class ElpisRunState
    {
        public float Gauge;

        public ElpisUltimateType? ActiveKind;

        public string ActiveName;

        public string ActiveVisualPath;

        public ColorType ActiveColor;

        public ElpisUltimateType? CastKind;

        public float ActiveTime;

        public float ActiveDuration;

        public float ActivePower = 1f;

        public float ActiveAccum;

        public int ActiveShotsLeft;

        public float ActiveDamage;

        public float ActiveX;

        public float ActiveY;

        public float BuffFire;

        public double ChargeBonus;

        public float BuffSpeed;

        public float BuffRemain;

        public float Invuln;

        public float WeaponMultiplier = 1f;

        public bool HasBuff => BuffFire > 0f || BuffSpeed > 0f;

        public bool IsInvulnerable => Invuln > 0f;

        public void Reset()
        {
            Gauge = 0f;
            ChargeBonus = 0.0;
            ClearActive();
            ClearBuff();
            Invuln = 0f;
        }

        public void ClearActive()
        {
            ActiveKind = null;
            ActiveName = null;
            ActiveVisualPath = null;
            ActiveTime = 0f;
            ActiveDuration = 0f;
            ActivePower = 1f;
            ActiveAccum = 0f;
            ActiveShotsLeft = 0;
            ActiveDamage = 0f;
            ActiveX = 0f;
            ActiveY = 0f;
            WeaponMultiplier = 1f;
        }

        public void ClearBuff()
        {
            BuffFire = 0f;
            BuffSpeed = 0f;
            BuffRemain = 0f;
        }
    }
}
