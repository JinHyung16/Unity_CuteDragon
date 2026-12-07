using System.Collections.Generic;

namespace Game.ActionScript
{
    public abstract class TagDefinition
    {
        public abstract string Name { get; }
        public abstract TagKind Kind { get; }
        public abstract string[] InArray { get; }

        public string Category => CategoryOf(GetType());

        public abstract int Order { get; }

        public virtual string Summary => null;
        public virtual TagArg[] ArgArray => null;
        public virtual string CSharp => null;
        public virtual string Emit => null;
        public virtual string EmitPrefix => null;
        public virtual TagEmitField[] EmitFieldArray => null;
        public virtual TagTarget[] TargetArray => null;
        public virtual bool EmitDefaults => false;
        public virtual bool Planned => false;
        public virtual string[] RequiresOneOfArray => null;
        public virtual string RequiresOneOfMessage => null;
        public virtual string Suffix => null;
        public virtual string SuffixHint => null;
        public virtual string[] ModifierArray => null;
        public virtual bool ClosesPrevious => false;
        public virtual bool Deprecated => false;

        public ActionTag Build()
        {
            return new ActionTag(Name, Kind)
            {
                InArray = InArray,
                Summary = Summary,
                ArgArray = ArgArray,
                CSharp = CSharp,
                Emit = Emit,
                EmitPrefix = EmitPrefix,
                EmitFieldArray = EmitFieldArray,
                TargetArray = TargetArray,
                EmitDefaults = EmitDefaults,
                Planned = Planned,
                RequiresOneOfArray = RequiresOneOfArray,
                RequiresOneOfMessage = RequiresOneOfMessage,
                Suffix = Suffix,
                SuffixHint = SuffixHint,
                ModifierArray = ModifierArray,
                ClosesPrevious = ClosesPrevious,
                Deprecated = Deprecated,
            };
        }

        public static string CategoryOf(global::System.Type type)
        {
            var space = type.Namespace;
            if (string.IsNullOrEmpty(space))
            {
                return "common";
            }
            var at = space.LastIndexOf('.');
            var tail = at < 0 ? space : space.Substring(at + 1);
            return tail == "ActionScript" ? "common" : tail.ToLowerInvariant();
        }

        protected static TagArg Arg(string name, string field, string type, string unit,
            bool required = false, double? fallback = null, string hint = null)
        {
            return new TagArg(name)
            {
                Field = field,
                Type = type,
                Unit = unit,
                Required = required,
                Default = fallback,
                Hint = hint,
            };
        }
    }

    public abstract class TagCategoryHead
    {
        public abstract string Name { get; }

        public virtual string Note => null;
        public virtual TagRules Rules => null;
        public virtual string Comment => null;
        public virtual int Indent => 0;

        public virtual KeyValuePair<string, string>[] UnitArray => null;
        public virtual KeyValuePair<string, string[]>[] ScopeAliaseArray => null;
        public virtual TagSubject[] SubjectArray => null;
        public virtual TagProperty[] PropertyArray => null;
        public virtual TagProperty[] SubjectModifierArray => null;
        public virtual TagComparator[] ComparatorArray => null;
    }

    public abstract class ConditionDefinition
    {
        public abstract int Order { get; }

        public string Category => TagDefinition.CategoryOf(GetType());
        public abstract string Subject { get; }
        public abstract string Property { get; }
        public abstract string Op { get; }
        public abstract string CSharp { get; }
        public abstract string Summary { get; }

        public virtual string Modifier => null;
        public virtual string[] ArgArray => new[] { "value" };

        public TagComparison Build()
        {
            return new TagComparison
            {
                Subject = Subject,
                Modifier = Modifier,
                Property = Property,
                Op = Op,
                CSharp = CSharp,
                ArgArray = ArgArray,
                Summary = Summary,
            };
        }
    }
}
