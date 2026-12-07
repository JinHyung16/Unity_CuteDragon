using System.Collections.Generic;

namespace Game.Combat
{
    public class CombatFxState
    {
        public List<CombatBeam> BeamList = new List<CombatBeam>();

        public List<CombatSpinePoint> SpinePointList = new List<CombatSpinePoint>(CombatFx.MaxSpinePoints);

        public List<CombatSpinePoint> BoltScratchList = new List<CombatSpinePoint>(24);

        public List<CombatSpinePoint> SpineKeptList = new List<CombatSpinePoint>(CombatFx.MaxSpinePoints);

        public List<CombatFxAnim> AnimList = new List<CombatFxAnim>();

        public int AnimCursor;

        public List<SkillPop> PopList = new List<SkillPop>(32);

        public List<SkillSwipe> SwipeList = new List<SkillSwipe>(4);

        public List<CombatFlipbook> FlipbookList = new List<CombatFlipbook>(16);

        public List<CombatBurst> DeathCloudList = new List<CombatBurst>(32);

        public List<WhiteBurst> WhiteBurstList = new List<WhiteBurst>(32);

        public int WhiteBurstSeed;

        public List<CombatBurst> TouchList = new List<CombatBurst>(8);

        public List<SkillEffectEvent> EffectList = new List<SkillEffectEvent>(32);

        public List<CombatSpinePoint> EffectPointList = new List<CombatSpinePoint>(64);

        public int EffectSerial;

        public bool PlayerBarShown;

        public float PlayerBarTop;

        public bool ShieldUp;

        public ColorType ShieldColor;

        public int ShieldBreakSerial;

        public ColorType ShieldBreakColor;

        public float ShieldBreakX;

        public float ShieldBreakY;

        public float ZoneFade;

        public float ZoneAlpha;

        public float ZoneY0;

        public float ZoneY1;

        public ColorType ZoneColor;

        public List<MethodRenderItem> UltimateItemList = new List<MethodRenderItem>(2);

        public List<MethodRenderItem> FoeItemList = new List<MethodRenderItem>(4);

        public List<CombatSpinePoint> UltimatePointList = new List<CombatSpinePoint>(32);

        public List<CombatSpinePoint> UltimateDropList = new List<CombatSpinePoint>(16);

        public List<float> UltimateDropTimeList = new List<float>(16);

        public List<DamageText> DamageTextList = new List<DamageText>(48);

        public string ShoutText;

        public ColorType ShoutColor;

        public int CutinElpisId;

        public float CutinAge;

        public float ShoutAge;

        public float Shake;

        public float HeavyHitCooldown;

        public int PlayerHitSerial;

        public int BeamContactSerial;

        public List<CombatShakeRequest> ShakeRequestList = new List<CombatShakeRequest>(8);

        public float Flash;

        public float FlashSeconds;

        public float SpeedLineIntensity;

        public string BannerText;


        public UnityEngine.Color BannerColor;

        public float BannerSeconds;

        public int BannerSerial;

        public bool BannerAlert;

        public float WarnBandSeconds;

        public int WarnBandSerial;
    }
}
