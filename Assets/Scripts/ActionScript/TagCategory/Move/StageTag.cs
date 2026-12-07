using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class StageTag : MoveTag
    {
        public override string Name => "stage";
        public override int Order => 150;
        public override TagKind Kind => TagKind.Block;
        public override string[] InArray => new[] { "move" };
        public override string CSharp => "Stage";
        public override bool EmitDefaults => false;
        public override string Summary => "어느 지점까지 가다가 다음 단으로 갈아탄다. at 이나 at distance 중 하나만 준다";

        public override TagEmitField[] EmitFieldArray => new[]
        {
            new TagEmitField { Child = "at", Field = "StageAtSeconds", Default = 0d },
            new TagEmitField { Child = "at distance", Field = "StageAtDistance", Default = 0d },
        };
        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "StageAtSeconds": m.StageAtSeconds = value; break;
                case "StageAtDistance": m.StageAtDistance = value; break;
            }
        }

        public override string[] ExtraFieldArray => new[] { "StageAtSeconds", "StageAtDistance" };
    }
}
