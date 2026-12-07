using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;

namespace Game.Combat
{
    public sealed class SquadMember
    {
        public int Id;

        public int Side;

        public float X;

        public float Y;

        public ElpisAttackData Attack;

        public string Source;

        public float Cooldown;

        public float Charge;

        public bool Ready;

        public float GestureT;

        public float Beat;

        public int BurstLeft;

        public float BurstTimer;

        public int SideIndex => Side < 0 ? 0 : 1;
    }

    public sealed class SquadStats
    {
        public readonly double[] OutgoingArray = { 1d, 1d };

        public readonly double[] HasteArray = new double[2];

        public readonly int[] PulseArray = new int[2];

        public double CriticalChance;

        public double CriticalMultiplier;

        public double FireCooldown;

        public double AttackSpeed;
    }

    public static class CombatSquad
    {
        public static void Begin(CombatContext context, int stageId)
        {
            var root = GameRoot.Instance;
            var gm = GameManager.Instance;
            context.SquadList.Clear();
            context.SquadList.AddRange(gm.ElpisMgr.Squad());
            context.SquadScaleDict.Clear();
            context.SubList.Clear();
            context.SubShield.Clear();
            context.Fx.ShieldUp = false;
            var main =gm.StatMgr.FirepowerOf(root.ElpisDataContainer.Get(context.SquadList[0]));
            var player = context.PlayerState;
            for(int i = 1; i < context.SquadList.Count; ++i)
            {
                var id = context.SquadList[i];
                var elpis = root.ElpisDataContainer.Get(id);
                var firepower = gm.StatMgr.FirepowerOf(elpis);
                context.SquadScaleDict[id] = (float)(main > 0d ? firepower / main * gm.ElpisMgr.SubRate(id) : 0d);
                var member = new SquadMember
                {
                    Id = id,
                    Side = i == 1 ? -1 : 1,
                    Attack = ElpisAttack.Of(elpis),
                    Source = elpis.AttackName,
                };
                Target(context, member, out member.X, out member.Y);
                var squadConfigData = root.SquadConfigDataContainer.Data;
                member.Charge = -(member.Side < 0 ? squadConfigData.SubStartRatioLeft : squadConfigData.SubStartRatioRight) * member.Attack.WingBeat;
                context.SubList.Add(member);
            }
        }

        public static float Gesture(SquadMember sub)
        {
            var seconds = GameRoot.Instance.SquadConfigDataContainer.Data.WingGestureSeconds;
            if (sub.GestureT <= 0f || seconds <= 0f)
            {
                return 0f;
            }
            return (float)Math.Sin(Math.PI * Math.Min(1f, sub.GestureT / seconds));
        }

        public static void Tick(CombatContext context, float dt)
        {
            var seconds = GameRoot.Instance.SquadConfigDataContainer.Data.SubFollowSeconds;
            var follow = seconds > 0f ? 1f - (float)Math.Exp(-dt / seconds) : 1f;
            var subs = context.SubList;
            for(int i = 0; i < subs.Count; ++i)
            {
                var sub = subs[i];
                Target(context, sub, out var x, out var y);
                sub.X += (x - sub.X) * follow;
                sub.Y += (y - sub.Y) * follow;
                if (sub.GestureT > 0f)
                {
                    sub.GestureT = Math.Max(0f, sub.GestureT - dt);
                }
            }
        }

        private static void Target(CombatContext context, SquadMember sub, out float x, out float y)
        {
            var config = GameRoot.Instance.SquadConfigDataContainer.Data;
            var player = context.PlayerState;
            x = player.X + sub.Side * config.SubOffsetX;
            y = player.Y + config.SubOffsetY;
        }

        public static int SideOf(CombatContext context, string source, AugmentKindType skillKind)
        {
            var owner = skillKind != AugmentKindType.None ? ExclusiveWeapons.ElpisOf(skillKind) : 0;
            var subs = context.SubList;
            for(int i = 0; i < subs.Count; ++i)
            {
                if ((owner != 0 && subs[i].Id == owner) || (owner == 0 && skillKind == AugmentKindType.None && subs[i].Source == source))
                {
                    return subs[i].SideIndex;
                }
            }
            return -1;
        }

        public static bool HasSide(CombatContext context, int sideIndex)
        {
            var subs = context.SubList;
            for(int i = 0; i < subs.Count; ++i)
            {
                if (subs[i].SideIndex == sideIndex)
                {
                    return true;
                }
            }
            return false;
        }

        public static int Main(CombatContext context)
        {
            return context.SquadList.Count > 0 ? context.SquadList[0] : GameManager.Instance.ElpisMgr.EquippedId;
        }

        public static float Scale(CombatContext context, int elpisId)
        {
            return context.SquadScaleDict.TryGetValue(elpisId, out var scale) ? scale : 1f;
        }

        public static float SkillScale(CombatContext context, AugmentKindType skillKind)
        {
            return Scale(context, ExclusiveWeapons.ElpisOf(skillKind));
        }

        public static int IdOf(CombatContext context, string source)
        {
            var subs = context.SubList;
            for(int i = 0; i < subs.Count; ++i)
            {
                if (subs[i].Source == source)
                {
                    return subs[i].Id;
                }
            }
            return 0;
        }

        public static void ShotOrigin(CombatContext context, string source, ref float x, ref float y)
        {
            var subs = context.SubList;
            for(int i = 0; i < subs.Count; ++i)
            {
                if (subs[i].Source == source)
                {
                    x = subs[i].X;
                    y = subs[i].Y;
                    return;
                }
            }
        }

        public static void Origin(CombatContext context, AugmentKindType skillKind, ref float x, ref float y)
        {
            var owner = ExclusiveWeapons.ElpisOf(skillKind);
            var subs = context.SubList;
            for(int i = 0; owner != 0 && i < subs.Count; ++i)
            {
                if (subs[i].Id == owner)
                {
                    x = subs[i].X;
                    y = subs[i].Y;
                    return;
                }
            }
        }
    }
}
