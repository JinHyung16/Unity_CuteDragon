using Game.Combat;

namespace Game.ActionScript.Move
{
    public delegate bool MovePathSampler(int id, float distance,
        out float x, out float y, out float dirX, out float dirY);

    public sealed class PathTag : MoveTag
    {
        public static MovePathSampler Sampler;

        public override string Name => "path";
        public override int Order => 65;
        public override string CSharp => "Path";
        public override MoveTermRole Role => MoveTermRole.Path;
        public override string Summary => "그려 둔 경로를 따라간다. 여러 마리가 시차로 같은 경로를 돌면 군무가 된다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("path") { Field = "PathId", Type = "code", Required = true,
                IdTable = "MovePathData",
                Hint = "MovePathData 의 Code — DoubleLoop · Snake · Sweep · Wedge · Rain · Solo · Peel" },
            Arg("speed", "PathSpeed", "float", "px/s", required: true, hint: "경로를 달리는 속도"),
            Arg("mirror", "PathMirror", "float", null, fallback: 1d, hint: "-1 이면 좌우를 뒤집는다"),
        };

        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "PathId": m.PathId = (int)value; break;
                case "PathSpeed": m.PathSpeed = value; break;
                case "PathMirror": m.PathMirror = value; break;
            }
        }

        public static bool TryAdvance(in MoveMotion m, float t, float originX, float originY,
            ref MoveResult result)
        {
            if (m.PathId <= 0)
            {
                return false;
            }
            if (Sampler == null)
            {
                return false;
            }
            float x, y, dirX, dirY;
            if (Sampler(m.PathId, m.PathSpeed * t, out x, out y, out dirX, out dirY) == false)
            {
                return false;
            }
            var mirror = m.PathMirror < 0f ? -1f : 1f;
            result.X = originX + x * mirror;
            result.Y = originY + y;
            result.Vx = dirX * m.PathSpeed * mirror;
            result.Vy = dirY * m.PathSpeed;
            return true;
        }
    }
}
