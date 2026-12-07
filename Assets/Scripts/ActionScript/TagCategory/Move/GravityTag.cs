using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class GravityTag : MoveTag
    {
        public override string Name => "gravity";
        public override int Order => 100;
        public override string CSharp => "Gravity";
        public override MoveTermRole Role => MoveTermRole.World;
        public override string Summary => "세계 아래로 당긴다. 정점 = 속도/중력";

        public override TagArg[] ArgArray => new[]
        {
            Arg("gravity", "Gravity", "float", "px/s2", required: true),
        };

        public static void Apply(in MoveMotion m, float t, ref MoveResult result)
        {
            if (m.Gravity == 0f)
            {
                return;
            }
            result.Y += 0.5f * m.Gravity * t * t;
            result.Vy += m.Gravity * t;
        }

        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "Gravity": m.Gravity = value; break;
            }
        }
    }
}
