using System.Collections.Generic;

namespace Game.Combat
{
    public class CombatSkillState
    {
        public readonly List<CombatSkill> List = new List<CombatSkill>(16);

        public readonly Dictionary<string, SkillEffect> KeyEffectDict = new Dictionary<string, SkillEffect>(32);

        public readonly Dictionary<string, CombatSkill> SourceDict = new Dictionary<string, CombatSkill>(32);

        public readonly Dictionary<string, int> CritMissDict = new Dictionary<string, int>(4);

        public readonly List<SkillEcho> EchoList = new List<SkillEcho>(4);

        public readonly List<SkillFan> FanList = new List<SkillFan>(8);

        public readonly List<SkillApplied> AppliedList = new List<SkillApplied>(16);

        public readonly List<SkillPearl> PearlList = new List<SkillPearl>(4);

        public readonly List<SkillClone> CloneList = new List<SkillClone>(4);

        public readonly List<int> ComboNoticeList = new List<int>(2);

        public readonly List<SkillField> FieldList = new List<SkillField>(32);

        public readonly List<SkillRise> RiseList = new List<SkillRise>(32);

        public void ResetValues()
        {
            KeyEffectDict.Clear();
            SourceDict.Clear();
        }

        public void ClearRun()
        {
            List.Clear();
            CritMissDict.Clear();
            EchoList.Clear();
            FanList.Clear();
            AppliedList.Clear();
            PearlList.Clear();
            CloneList.Clear();
            ComboNoticeList.Clear();
            FieldList.Clear();
            RiseList.Clear();
        }

        public CombatSkill Get(AugmentKindType card)
        {
            for(int i = 0; i < List.Count; ++i)
            {
                if (List[i].Card == card)
                {
                    return List[i];
                }
            }
            return null;
        }
    }

    public struct SkillApplied
    {
        public Enemy Enemy;

        public SkillEffectType EffectType;
    }

    public struct SkillPearl
    {
        public CombatSkillModule Module;

        public float X;

        public float Y;

        public float Radius;
    }

    public sealed class SkillClone
    {
        public SkillShot Shot;

        public float X;

        public float Y;

        public float OffsetX;

        public float OffsetY;

        public float Remain;

        public float Ratio;

        public float Tilt;

        public string BendPath;

        public float Follow;

        public float Hp;

        public float MaxHp;

        public float GuardHitT = float.MinValue;

        public float ShotCharge;

        public CombatSkill MimicSkill;

        public float MimicCooldown;

        public int DashTargetId = -1;

        public float DashT;

        public float DashSeconds;

        public float DashFromX;

        public float DashFromY;
    }

    public struct SkillEcho
    {
        public WeaponFireRequest Request;

        public float Delay;
    }
}
