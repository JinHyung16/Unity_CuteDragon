namespace Game.ActionScript
{

    public abstract class ContainerTag : TagDefinition
    {
        public sealed override TagKind Kind => TagKind.Block;
        public sealed override string Emit => null;
        public sealed override TagEmitField[] EmitFieldArray => null;
        public sealed override string EmitPrefix => null;
        public sealed override TagTarget[] TargetArray => null;
        public sealed override string Suffix => null;
        public sealed override string SuffixHint => null;
        public sealed override bool ClosesPrevious => false;
        public sealed override bool EmitDefaults => false;
        public sealed override string[] RequiresOneOfArray => null;
        public sealed override string RequiresOneOfMessage => null;
    }

    public abstract class StatementTag : TagDefinition
    {
        public override TagKind Kind => TagKind.Line;
        public sealed override string EmitPrefix => null;
        public sealed override TagTarget[] TargetArray => null;
        public sealed override string Suffix => null;
        public sealed override string SuffixHint => null;
        public sealed override bool EmitDefaults => false;
    }

    public abstract class ArgumentTag : TagDefinition
    {
        public override TagKind Kind => TagKind.Line;
        public sealed override string Emit => null;
        public sealed override bool ClosesPrevious => false;
        public sealed override string[] ModifierArray => null;
        public sealed override bool EmitDefaults => false;
        public sealed override string[] RequiresOneOfArray => null;
        public sealed override string RequiresOneOfMessage => null;
    }

    public abstract class TargetedArgumentTag : ArgumentTag
    {
    }

    public abstract class InlineArgumentTag : ArgumentTag
    {
        public sealed override TagKind Kind => TagKind.Value;
        public sealed override TagEmitField[] EmitFieldArray => null;
        public sealed override TagTarget[] TargetArray => null;
        public sealed override string Suffix => null;
        public sealed override string SuffixHint => null;
        public sealed override string EmitPrefix => null;
    }

    public abstract class ValueTag : TagDefinition
    {
        public sealed override TagKind Kind => TagKind.Value;
        public sealed override string Emit => null;
        public sealed override TagEmitField[] EmitFieldArray => null;
        public sealed override string EmitPrefix => null;
        public sealed override TagTarget[] TargetArray => null;
        public sealed override string Suffix => null;
        public sealed override string SuffixHint => null;
        public sealed override bool ClosesPrevious => false;
        public sealed override bool EmitDefaults => false;
        public sealed override string[] ModifierArray => null;
        public sealed override string[] RequiresOneOfArray => null;
        public sealed override string RequiresOneOfMessage => null;
    }
}
