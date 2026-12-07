using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class HomingTag : MoveTag
    {
        public override string Name => "homing";
        public override int Order => 70;
        public override string CSharp => "Homing";
        public override string Summary => "유도. 초당 그만큼까지 적 쪽으로 튼다. 이 항이 붙은 탄에는 궤적 미리보기가 안 걸린다";

        public override TagArg[] ArgArray => new[]
        {
            Arg("turnRate", "HomingTurnRate", "float", "deg/s", required: true),
            Arg("lead", "HomingLeadSeconds", "int", "ms", fallback: 0d, hint: "적 이동을 앞질러 겨누는 양"),
            Arg("range", "HomingRange", "float", "px", fallback: 0d, hint: "0 이면 제한 없음"),
        };
        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "HomingTurnRate": m.HomingTurnRate = value; break;
                case "HomingLeadSeconds": m.HomingLeadSeconds = value; break;
                case "HomingRange": m.HomingRange = value; break;
            }
        }
    }
}
