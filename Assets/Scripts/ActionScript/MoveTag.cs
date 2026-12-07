using Game.Combat;

namespace Game.ActionScript
{
    public enum MoveTermRole
    {
        None,
        Path,
        Forward,
        Wobble,
        Envelope,
        World,
    }

    public struct MoveTravel
    {
        public float Forward;
        public float ForwardRate;
        public float Lateral;
        public float LateralRate;
        public float Wobble;
        public float WobbleRate;
    }

    public abstract class MoveTag : TagDefinition
    {
        public override TagKind Kind => TagKind.Line;
        public override string[] InArray => new[] { "move", "then" };
        public override bool EmitDefaults => true;

        public virtual MoveTermRole Role => MoveTermRole.None;

        public virtual void Overlay(ref MoveMotion m, string field, float value)
        {
        }

        public virtual string[] ExtraFieldArray => null;
    }
}
