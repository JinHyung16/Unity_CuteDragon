using System.Collections.Generic;

namespace Game.ActionScript
{
    public class ActionArg
    {
        public bool Literal;
        public ActionTokenType Type;
        public object Value;
        public ActionTreeNode Node;
        public ActionCondition Condition;
        public int Line;
        public int Column;

        public static ActionArg FromLiteral(ActionTokenType type, object value, int line, int column)
        {
            return new ActionArg { Literal = true, Type = type, Value = value, Line = line, Column = column };
        }

        public static ActionArg FromNode(ActionTreeNode node)
        {
            return new ActionArg { Literal = false, Node = node, Line = node.Line, Column = node.Column };
        }
    }

    public class ActionCondition
    {
        public List<object> PartList = new List<object>();
    }

    public class ActionComparison
    {
        public string Subject;
        public string Modifier;
        public double? ModifierValue;
        public string Property;
        public string Op;
        public double? Value;
        public bool Percent;
        public bool Broken;
        public TagComparison Map;
        public int Line;
        public int Column;
    }

    public class ActionTreeNode
    {
        public string Name;
        public ActionTag Def;
        public string Suffix;
        public TagTarget Target;
        public string Scope;
        public string ChainOf;
        public bool Chained;

        public List<ActionArg> ArgList = new List<ActionArg>();
        public List<ActionTreeNode> ChildList = new List<ActionTreeNode>();
        public Dictionary<string, ActionTreeNode> KeyModifierDict = new Dictionary<string, ActionTreeNode>();

        public int Line;
        public int Column;

        public ActionTreeNode Child(string name)
        {
            for(int i = 0; i < ChildList.Count; ++i)
            {
                if (ChildList[i].Name == name)
                {
                    return ChildList[i];
                }
            }
            return null;
        }
    }
}
