using System;
using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class WaypointTag : MoveTag
    {
        public override string Name => "waypoint";
        public override int Order => 60;
        public override string CSharp => "Waypoint";
        public override MoveTermRole Role => MoveTermRole.Forward;
        public override string Summary => "얼마쯤 가다가 꺾는다. 꺾임 지점 = 속도 x 시각. 이음 구간은 원호다";

        public override TagArg[] ArgArray => new[]
        {
            Arg("at", "WaypointAtSeconds", "int", "ms", required: true),
            Arg("turnAngle", "WaypointTurnAngle", "float", "deg", required: true),
            Arg("blend", "WaypointBlendSeconds", "int", "ms", fallback: 0d),
        };

        public static bool TryAdvance(in MoveMotion m, float t, ref MoveTravel travel)
        {
            if (m.WaypointTurnAngle == 0f || m.WaypointAtSeconds <= 0f)
            {
                return false;
            }
            var v = m.Speed;
            var blend = m.WaypointBlendSeconds;
            var turn = m.WaypointTurnAngle;
            if (t <= m.WaypointAtSeconds)
            {
                travel.Forward = v * t;
                travel.ForwardRate = v;
                return true;
            }

            var head = v * m.WaypointAtSeconds;
            var s2 = t - m.WaypointAtSeconds;
            if (blend > 0f && s2 < blend)
            {
                var w = turn / blend;
                var radius = v / w;
                travel.Forward = head + radius * (float)Math.Sin(w * s2);
                travel.ForwardRate = v * (float)Math.Cos(w * s2);
                travel.Lateral = radius * (1f - (float)Math.Cos(w * s2));
                travel.LateralRate = v * (float)Math.Sin(w * s2);
                return true;
            }

            var used = blend > 0f ? blend : 0f;
            var arcForward = 0f;
            var arcLateral = 0f;
            if (used > 0f)
            {
                var w = turn / used;
                var radius = v / w;
                arcForward = radius * (float)Math.Sin(turn);
                arcLateral = radius * (1f - (float)Math.Cos(turn));
            }
            var after = s2 - used;
            var c2 = (float)Math.Cos(turn);
            var sn2 = (float)Math.Sin(turn);
            travel.Forward = head + arcForward + v * after * c2;
            travel.ForwardRate = v * c2;
            travel.Lateral = arcLateral + v * after * sn2;
            travel.LateralRate = v * sn2;
            return true;
        }

        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "WaypointAtSeconds": m.WaypointAtSeconds = value; break;
                case "WaypointTurnAngle": m.WaypointTurnAngle = value; break;
                case "WaypointBlendSeconds": m.WaypointBlendSeconds = value; break;
            }
        }
    }
}
