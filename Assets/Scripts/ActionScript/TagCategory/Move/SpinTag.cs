using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class SpinTag : MoveTag
    {
        public override string Name => "spin";
        public override int Order => 120;
        public override string CSharp => "Spin";
        public override string Summary => "자전. 판정이 원에서 회전 캡슐로 바뀐다";

        public override TagArg[] ArgArray => new[]
        {
            Arg("angularSpeed", "SpinAngularSpeed", "float", "deg/s", required: true),
            Arg("halfLength", "SpinHalfLength", "float", "px", required: true),
        };
        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "SpinAngularSpeed": m.SpinAngularSpeed = value; break;
                case "SpinHalfLength": m.SpinHalfLength = value; break;
            }
        }
    }
}
