using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Game.ActionScript
{
    public enum TagKind
    {
        Block,
        Line,
        Value,
    }

    public class TagArg
    {
        public string Name;
        public string Field;
        public string Type;
        public string Unit;
        public bool Required;
        public double? Default;
        public string[] EnumArray;
        public string[] KeywordArray;
        public string Hint;

        public string IdTable;

        public TagArg(string name)
        {
            Name = name;
        }
    }

    public class TagTarget
    {
        public string Name;
        public string Field;
        public string Unit;
    }

    public class TagEmitField
    {
        public string Child;
        public int Arg = -1;
        public string Field;
        public double? Default;
    }

    public class ActionTag
    {
        public string Name;
        public TagKind Kind;
        public string[] InArray;
        public string CSharp;
        public string Emit;
        public string Suffix;
        public string SuffixHint;
        public string EmitPrefix;
        public TagTarget[] TargetArray;
        public bool EmitDefaults;
        public bool ClosesPrevious;
        public bool Deprecated;
        public bool Planned;
        public string[] ModifierArray;
        public string[] RequiresOneOfArray;
        public string RequiresOneOfMessage;
        public string Summary;
        public TagEmitField[] EmitFieldArray;
        public TagArg[] ArgArray;

        public ActionTag(string name, TagKind kind)
        {
            Name = name;
            Kind = kind;
        }
    }

    public class TagSubject
    {
        public string Name;
        public string Summary;
        public bool Planned;

        public TagSubject(string name)
        {
            Name = name;
        }
    }

    public class TagProperty
    {
        public string Name;
        public string Unit;
        public string Summary;

        public TagProperty(string name)
        {
            Name = name;
        }
    }

    public class TagComparator
    {
        public string Name;
        public string Op;
        public string Summary;

        public TagComparator(string name)
        {
            Name = name;
        }
    }

    public class TagComparison
    {
        public string Subject;
        public string Modifier;
        public string Property;
        public string Op;
        public string CSharp;
        public string[] ArgArray;
        public string Summary;
    }

    public class TagRules
    {
        public string[] ExclusiveArray;
        public string ExclusiveMessage;
        public string[] RequiresLinearArray;
        public string RequiresLinearMessage;
        public bool NoDuplicate;
    }

    public class ActionTagList
    {
        public string Category;
        public string Note;
        public string Comment;
        public int Indent;
        public TagRules Rules;
        public Dictionary<string, string[]> KeyScopeAliaseDict = new Dictionary<string, string[]>();
        public Dictionary<string, string> KeyUnitDict = new Dictionary<string, string>();
        public List<ActionTag> TagList = new List<ActionTag>();
        public List<TagSubject> SubjectList = new List<TagSubject>();
        public List<TagProperty> PropertyList = new List<TagProperty>();
        public List<TagProperty> SubjectModifierList = new List<TagProperty>();
        public List<TagComparator> ComparatorList = new List<TagComparator>();
        public List<TagComparison> ComparisonList = new List<TagComparison>();

        public ActionTagList(string category)
        {
            Category = category;
        }

        public void Add(ActionTag tag)
        {
            TagList.Add(tag);
        }
    }

    public static class ActionTagJson
    {
        public static string Write(ActionTagList list)
        {
            var text = new StringBuilder();
            text.Append("{\n");
            Field(text, 1, "category", list.Category, true);
            Field(text, 1, "note", list.Note, true);
            if (string.IsNullOrEmpty(list.Comment) == false)
            {
                Field(text, 1, "comment", list.Comment, true);
            }
            if (list.Indent > 0)
            {
                Indent(text, 1);
                text.Append("\"indent\": ").Append(list.Indent).Append(",\n");
            }
            if (list.KeyScopeAliaseDict.Count > 0)
            {
                Indent(text, 1);
                text.Append("\"scopeAliases\": {\n");
                WriteMap(text, 2, list.KeyScopeAliaseDict);
                Indent(text, 1);
                text.Append("},\n");
            }
            if (list.KeyUnitDict.Count > 0)
            {
                Indent(text, 1);
                text.Append("\"units\": {\n");
                WriteStringMap(text, 2, list.KeyUnitDict);
                Indent(text, 1);
                text.Append("},\n");
            }
            if (list.Rules != null)
            {
                Indent(text, 1);
                text.Append("\"rules\": {\n");
                WriteRules(text, 2, list.Rules);
                Indent(text, 1);
                text.Append("},\n");
            }

            Indent(text, 1);
            text.Append("\"tags\": [\n");
            for(int i = 0; i < list.TagList.Count; ++i)
            {
                WriteTag(text, 2, list.TagList[i], i == list.TagList.Count - 1);
            }
            var hasCondition = list.SubjectList.Count > 0 || list.ComparisonList.Count > 0;
            Indent(text, 1);
            text.Append(hasCondition ? "],\n" : "]\n");

            if (hasCondition)
            {
                WriteSubjects(text, 1, list);
            }
            text.Append("}\n");
            return text.ToString();
        }

        private static void WriteTag(StringBuilder text, int depth, ActionTag tag, bool last)
        {
            Indent(text, depth);
            text.Append("{\n");
            Field(text, depth + 1, "name", tag.Name, true);
            Field(text, depth + 1, "kind", tag.Kind.ToString().ToLowerInvariant(), true);
            Array(text, depth + 1, "in", tag.InArray, true);
            if (tag.CSharp != null) { Field(text, depth + 1, "csharp", tag.CSharp, true); }
            if (tag.Emit != null) { Field(text, depth + 1, "emit", tag.Emit, true); }
            if (tag.Suffix != null) { Field(text, depth + 1, "suffix", tag.Suffix, true); }
            if (tag.SuffixHint != null) { Field(text, depth + 1, "suffixHint", tag.SuffixHint, true); }
            if (tag.EmitDefaults) { Bool(text, depth + 1, "emitDefaults", true); }
            if (tag.ClosesPrevious) { Bool(text, depth + 1, "closesPrevious", true); }
            if (tag.Deprecated) { Bool(text, depth + 1, "deprecated", true); }
            if (tag.Planned) { Bool(text, depth + 1, "planned", true); }
            if (tag.EmitPrefix != null) { Field(text, depth + 1, "emitPrefix", tag.EmitPrefix, true); }
            if (tag.ModifierArray != null) { Array(text, depth + 1, "modifiers", tag.ModifierArray, true); }
            if (tag.RequiresOneOfArray != null) { Array(text, depth + 1, "requiresOneOf", tag.RequiresOneOfArray, true); }
            if (tag.RequiresOneOfMessage != null) { Field(text, depth + 1, "requiresOneOfMessage", tag.RequiresOneOfMessage, true); }
            if (tag.Summary != null) { Field(text, depth + 1, "summary", tag.Summary, true); }

            if (tag.EmitFieldArray != null)
            {
                Indent(text, depth + 1);
                text.Append("\"emitFields\": [\n");
                for(int i = 0; i < tag.EmitFieldArray.Length; ++i)
                {
                    var spec = tag.EmitFieldArray[i];
                    Indent(text, depth + 2);
                    text.Append("{ ");
                    var parts = new List<string>();
                    if (spec.Child != null) { parts.Add("\"child\": " + Quote(spec.Child)); }
                    if (spec.Arg >= 0) { parts.Add("\"arg\": " + spec.Arg); }
                    parts.Add("\"field\": " + Quote(spec.Field));
                    if (spec.Default.HasValue) { parts.Add("\"default\": " + Number(spec.Default.Value)); }
                    text.Append(string.Join(", ", parts.ToArray()));
                    text.Append(i == tag.EmitFieldArray.Length - 1 ? " }\n" : " },\n");
                }
                Indent(text, depth + 1);
                text.Append("],\n");
            }
            if (tag.TargetArray != null && tag.TargetArray.Length > 0)
            {
                Indent(text, depth + 1);
                text.Append("\"targets\": [\n");
                for(int i = 0; i < tag.TargetArray.Length; ++i)
                {
                    var target = tag.TargetArray[i];
                    Indent(text, depth + 2);
                    text.Append("{ \"name\": ").Append(Quote(target.Name));
                    text.Append(", \"field\": ").Append(Quote(target.Field));
                    if (target.Unit != null)
                    {
                        text.Append(", \"unit\": ").Append(Quote(target.Unit));
                    }
                    text.Append(i == tag.TargetArray.Length - 1 ? " }\n" : " },\n");
                }
                Indent(text, depth + 1);
                text.Append("],\n");
            }
            WriteArgs(text, depth + 1, tag.ArgArray);
            TrimComma(text);
            Indent(text, depth);
            text.Append(last ? "}\n" : "},\n");
        }

        private static void WriteSubjects(StringBuilder text, int depth, ActionTagList list)
        {
            Indent(text, depth);
            text.Append("\"subjects\": [\n");
            for(int i = 0; i < list.SubjectList.Count; ++i)
            {
                var item = list.SubjectList[i];
                Indent(text, depth + 1);
                text.Append("{ \"name\": ").Append(Quote(item.Name));
                if (item.Planned)
                {
                    text.Append(", \"planned\": true");
                }
                text.Append(", \"summary\": ").Append(Quote(item.Summary));
                text.Append(i == list.SubjectList.Count - 1 ? " }\n" : " },\n");
            }
            Indent(text, depth);
            text.Append("],\n");

            WriteProperties(text, depth, "properties", list.PropertyList);
            WriteProperties(text, depth, "subjectModifiers", list.SubjectModifierList);
            WriteComparators(text, depth, list.ComparatorList);

            Indent(text, depth);
            text.Append("\"conditionMap\": [\n");
            for(int i = 0; i < list.ComparisonList.Count; ++i)
            {
                var item = list.ComparisonList[i];
                Indent(text, depth + 1);
                text.Append("{ \"subject\": ").Append(Quote(item.Subject));
                if (item.Modifier != null)
                {
                    text.Append(", \"modifier\": ").Append(Quote(item.Modifier));
                }
                text.Append(", \"property\": ").Append(Quote(item.Property));
                text.Append(", \"op\": ").Append(Quote(item.Op));
                text.Append(", \"csharp\": ").Append(Quote(item.CSharp));
                text.Append(", \"args\": ").Append(QuoteArray(item.ArgArray));
                text.Append(", \"summary\": ").Append(Quote(item.Summary));
                text.Append(i == list.ComparisonList.Count - 1 ? " }\n" : " },\n");
            }
            Indent(text, depth);
            text.Append("]\n");
        }

        private static void WriteComparators(StringBuilder text, int depth, List<TagComparator> items)
        {
            Indent(text, depth);
            text.Append("\"comparators\": [\n");
            for(int i = 0; i < items.Count; ++i)
            {
                var item = items[i];
                Indent(text, depth + 1);
                text.Append("{ \"name\": ").Append(Quote(item.Name));
                text.Append(", \"op\": ").Append(Quote(item.Op));
                text.Append(", \"summary\": ").Append(Quote(item.Summary));
                text.Append(i == items.Count - 1 ? " }\n" : " },\n");
            }
            Indent(text, depth);
            text.Append("],\n");
        }

        private static void WriteProperties(StringBuilder text, int depth, string key, List<TagProperty> items)
        {
            Indent(text, depth);
            text.Append(Quote(key)).Append(": [\n");
            for(int i = 0; i < items.Count; ++i)
            {
                var item = items[i];
                Indent(text, depth + 1);
                text.Append("{ \"name\": ").Append(Quote(item.Name));
                if (item.Unit != null)
                {
                    text.Append(", \"unit\": ").Append(Quote(item.Unit));
                }
                text.Append(", \"summary\": ").Append(Quote(item.Summary));
                text.Append(i == items.Count - 1 ? " }\n" : " },\n");
            }
            Indent(text, depth);
            text.Append("],\n");
        }

        private static void WriteArgs(StringBuilder text, int depth, TagArg[] args)
        {
            if (args == null || args.Length == 0)
            {
                Indent(text, depth);
                text.Append("\"args\": [],\n");
                return;
            }
            Indent(text, depth);
            text.Append("\"args\": [\n");
            for(int i = 0; i < args.Length; ++i)
            {
                var arg = args[i];
                var parts = new List<string>();
                parts.Add("\"name\": " + Quote(arg.Name));
                if (arg.Field != null) { parts.Add("\"field\": " + Quote(arg.Field)); }
                if (arg.Type != null) { parts.Add("\"type\": " + Quote(arg.Type)); }
                if (arg.Unit != null) { parts.Add("\"unit\": " + Quote(arg.Unit)); }
                if (arg.Required) { parts.Add("\"required\": true"); }
                if (arg.Default.HasValue) { parts.Add("\"default\": " + Number(arg.Default.Value)); }
                if (arg.EnumArray != null) { parts.Add("\"enum\": " + QuoteArray(arg.EnumArray)); }
                if (arg.KeywordArray != null) { parts.Add("\"keywords\": " + QuoteArray(arg.KeywordArray)); }
                if (arg.Hint != null) { parts.Add("\"hint\": " + Quote(arg.Hint)); }
                if (arg.IdTable != null) { parts.Add("\"idTable\": " + Quote(arg.IdTable)); }
                Indent(text, depth + 1);
                text.Append("{ ").Append(string.Join(", ", parts.ToArray()));
                text.Append(i == args.Length - 1 ? " }\n" : " },\n");
            }
            Indent(text, depth);
            text.Append("],\n");
        }

        private static void WriteRules(StringBuilder text, int depth, TagRules rules)
        {
            if (rules.ExclusiveArray != null) { Array(text, depth, "exclusive", rules.ExclusiveArray, true); }
            if (rules.ExclusiveMessage != null) { Field(text, depth, "exclusiveMessage", rules.ExclusiveMessage, true); }
            if (rules.RequiresLinearArray != null) { Array(text, depth, "requiresLinear", rules.RequiresLinearArray, true); }
            if (rules.RequiresLinearMessage != null) { Field(text, depth, "requiresLinearMessage", rules.RequiresLinearMessage, true); }
            if (rules.NoDuplicate) { Bool(text, depth, "noDuplicate", true); }
            TrimComma(text);
        }

        private static void WriteMap(StringBuilder text, int depth, Dictionary<string, string[]> map)
        {
            int index = 0;
            foreach (var pair in map)
            {
                Indent(text, depth);
                text.Append(Quote(pair.Key)).Append(": ").Append(QuoteArray(pair.Value));
                text.Append(index == map.Count - 1 ? "\n" : ",\n");
                index++;
            }
        }

        private static void WriteStringMap(StringBuilder text, int depth, Dictionary<string, string> map)
        {
            int index = 0;
            foreach (var pair in map)
            {
                Indent(text, depth);
                text.Append(Quote(pair.Key)).Append(": ").Append(Quote(pair.Value));
                text.Append(index == map.Count - 1 ? "\n" : ",\n");
                index++;
            }
        }

        private static void TrimComma(StringBuilder text)
        {
            if (text.Length >= 2 && text[text.Length - 1] == '\n' && text[text.Length - 2] == ',')
            {
                text.Remove(text.Length - 2, 1);
            }
        }

        private static void Field(StringBuilder text, int depth, string key, string value, bool comma)
        {
            Indent(text, depth);
            text.Append(Quote(key)).Append(": ").Append(Quote(value)).Append(comma ? ",\n" : "\n");
        }

        private static void Bool(StringBuilder text, int depth, string key, bool value)
        {
            Indent(text, depth);
            text.Append(Quote(key)).Append(": ").Append(value ? "true" : "false").Append(",\n");
        }

        private static void Array(StringBuilder text, int depth, string key, string[] value, bool comma)
        {
            Indent(text, depth);
            text.Append(Quote(key)).Append(": ").Append(QuoteArray(value)).Append(comma ? ",\n" : "\n");
        }

        private static string QuoteArray(string[] value)
        {
            var parts = new string[value.Length];
            for(int i = 0; i < value.Length; ++i)
            {
                parts[i] = Quote(value[i]);
            }
            return "[" + string.Join(", ", parts) + "]";
        }

        private static string Number(double value)
        {
            if (value == (long)value)
            {
                return ((long)value).ToString(CultureInfo.InvariantCulture);
            }
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        private static string Quote(string value)
        {
            var text = new StringBuilder("\"");
            foreach (var ch in value)
            {
                if (ch == '"') { text.Append("\\\""); }
                else if (ch == '\\') { text.Append("\\\\"); }
                else if (ch == '\n') { text.Append("\\n"); }
                else { text.Append(ch); }
            }
            return text.Append('"').ToString();
        }

        private static void Indent(StringBuilder text, int depth)
        {
            text.Append(' ', depth * 4);
        }
    }
}
