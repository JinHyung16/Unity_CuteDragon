using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace Game.ActionScript
{
    public class ActionEmitter
    {
        private ActionLedger _ledger;
        private ActionScriptErrors _errors;
        private string _file;
        private Dictionary<double, ActionTreeNode> _valueBehaviorDict = new Dictionary<double, ActionTreeNode>();

        public ActionEmitter(ActionLedger ledger, ActionScriptErrors errors, string file)
        {
            _ledger = ledger;
            _errors = errors;
            _file = file;
        }

        private void Fail(ActionTreeNode node, string message)
        {
            _errors.Add(_file, node.Line, node.Column, message);
        }

        private void Fail(ActionComparison item, string message)
        {
            _errors.Add(_file, item.Line, item.Column, message);
        }

        private static object Literal(ActionArg arg)
        {
            return arg != null && arg.Literal ? arg.Value : null;
        }

        private static object Convert(object value, string unit)
        {
            if (value is double number)
            {
                return ActionLedger.Convert(number, unit);
            }
            return value;
        }

        private static object FirstArg(ActionTreeNode node, string unit)
        {
            if (node.ArgList.Count == 0)
            {
                return null;
            }
            var value = Literal(node.ArgList[0]);
            return value == null ? null : Convert(value, unit);
        }

        private static object ChildValue(ActionTreeNode node, string name)
        {
            var child = node.Child(name);
            if (child == null)
            {
                return null;
            }
            var unit = child.Def.ArgArray != null && child.Def.ArgArray.Length > 0 ? child.Def.ArgArray[0].Unit : null;
            return FirstArg(child, unit);
        }

        public JObject Entry(ActionTreeNode root, string code)
        {
            var actions = new JArray();
            var transitions = new JArray();
            string initial = null;

            _valueBehaviorDict.Clear();
            for(int i = 0; i < root.ChildList.Count; ++i)
            {
                var child = root.ChildList[i];
                if (child.Name == "behavior")
                {
                    var number = Literal(child.ArgList.Count > 0 ? child.ArgList[0] : null);
                    if (number is double key)
                    {
                        _valueBehaviorDict[key] = child;
                    }
                }
            }

            for(int i = 0; i < root.ChildList.Count; ++i)
            {
                var child = root.ChildList[i];
                if (child.Name == "behavior")
                {
                    continue;
                }
                if (child.Name == "initial")
                {
                    initial = Literal(child.ArgList.Count > 0 ? child.ArgList[0] : null) as string;
                    continue;
                }
                if (child.Name == "action")
                {
                    var name = Literal(child.ArgList[0]) as string;
                    var length = ChildValue(child, "length");
                    var action = new JObject
                    {
                        ["name"] = name,
                        ["length"] = Num(length ?? 0d),
                        ["loop"] = child.Child("loop") != null,
                        ["nodes"] = new JArray(),
                        ["@line"] = child.Line,
                    };
                    actions.Add(action);
                    if (initial == null)
                    {
                        initial = name;
                    }
                    Body(child, (JArray)action["nodes"], 0d, new List<double>());

                    for(int j = 0; j < child.ChildList.Count; ++j)
                    {
                        var transition = child.ChildList[j];
                        if (transition.Name != "to")
                        {
                            continue;
                        }
                        var branch = new JObject
                        {
                            ["dst"] = Literal(transition.ArgList[0]) as string,
                            ["condition"] = RenderCondition(transition, "when"),
                        };
                        transitions.Add(new JObject
                        {
                            ["src"] = name,
                            ["branches"] = new JArray { branch },
                            ["@line"] = transition.Line,
                        });
                    }
                    continue;
                }
                Fail(child, "[" + child.Name + "] 은 파일 최상위에 못 온다");
            }

            return new JObject
            {
                ["code"] = code,
                ["initial"] = initial,
                ["actions"] = actions,
                ["transitions"] = transitions,
            };
        }

        private double Body(ActionTreeNode host, JArray nodes, double cursor, List<double> depth)
        {
            var time = cursor;

            for(int i = 0; i < host.ChildList.Count; ++i)
            {
                var child = host.ChildList[i];
                var name = child.Name;

                if (name == "length" || name == "loop" || name == "every" || name == "to")
                {
                    continue;
                }
                if (child.Def.Planned)
                {
                    Fail(child, "[" + name + "] 은 아직 런타임에 없다 — 지금 굽는 것은 "
                        + "action · fire · move · if · repeat · do behavior · to 다");
                    continue;
                }
                if (name == "at")
                {
                    time = (double)(FirstArg(child, "ms") ?? 0d);
                    continue;
                }
                if (name == "delay")
                {
                    time += (double)(FirstArg(child, "ms") ?? 0d);
                    continue;
                }
                if (name == "do behavior")
                {
                    var number = Literal(child.ArgList[0]);
                    if (number is double key == false || _valueBehaviorDict.TryGetValue((double)number, out var behavior) == false)
                    {
                        Fail(child, "[behavior] " + number + " 인 것이 없다");
                        continue;
                    }
                    if (depth.Contains((double)number))
                    {
                        Fail(child, "[behavior] " + number + " 이 자기를 다시 부른다 — 재귀는 못 쓴다");
                        continue;
                    }
                    var deeper = new List<double>(depth) { (double)number };
                    Body(behavior, nodes, time, deeper);
                    continue;
                }
                if (name == "repeat")
                {
                    var count = Literal(child.ArgList[0]);
                    var interval = ChildValue(child, "every");
                    if (interval == null)
                    {
                        Fail(child, "[repeat] 에 [every] 가 없다");
                        continue;
                    }
                    var times = count is double c ? (int)c : 0;
                    for(int k = 0; k < times; ++k)
                    {
                        Body(child, nodes, time + k * (double)interval, depth);
                    }
                    continue;
                }
                if (name == "if")
                {
                    var branches = new JArray();
                    var first = new JObject { ["condition"] = RenderCondition(child, null), ["nodes"] = new JArray() };
                    branches.Add(first);
                    Body(child, (JArray)first["nodes"], time, depth);

                    for(int j = 0; j < host.ChildList.Count; ++j)
                    {
                        var extra = host.ChildList[j];
                        if (extra.Chained == false || extra.Line <= child.Line)
                        {
                            continue;
                        }
                        JObject added;
                        if (extra.Name == "else if")
                        {
                            added = new JObject { ["condition"] = RenderCondition(extra, null), ["nodes"] = new JArray() };
                        }
                        else if (extra.Name == "else")
                        {
                            added = new JObject { ["condition"] = null, ["nodes"] = new JArray() };
                        }
                        else
                        {
                            continue;
                        }
                        branches.Add(added);
                        Body(extra, (JArray)added["nodes"], time, depth);
                        if (extra.Name == "else")
                        {
                            break;
                        }
                    }
                    Push(nodes, new JObject { ["kind"] = "If", ["branches"] = branches }, time, child);
                    continue;
                }
                if (name == "else if" || name == "else")
                {
                    continue;
                }
                if (name == "move")
                {
                    var folded = FoldMove(child);
                    var node = new JObject { ["kind"] = "Move", ["params"] = folded.Values };
                    if (folded.StageNext != null)
                    {
                        node["stageNext"] = folded.StageNext;
                        node["stageKeepHeading"] = folded.StageKeepHeading;
                    }
                    Push(nodes, node, time, child);
                    continue;
                }
                if (string.IsNullOrEmpty(child.Def.Emit) == false)
                {
                    EmitEntity(child, nodes, time);
                    continue;
                }
                Fail(child, "[" + name + "] 은 여기서 굽는 방법이 없다");
            }
            return time;
        }

        private void Push(JArray list, JObject node, double time, ActionTreeNode source)
        {
            node["time"] = Num(time);
            node["@line"] = source.Line;
            list.Add(node);
        }

        private void EmitEntity(ActionTreeNode child, JArray nodes, double time)
        {
            var args = EmitFields(child);
            EmitModifiers(child, args);

            var consumed = new List<string>();
            for(int i = 0; child.Def.EmitFieldArray != null && i < child.Def.EmitFieldArray.Length; ++i)
            {
                consumed.Add(child.Def.EmitFieldArray[i].Child);
            }
            for(int i = 0; i < child.ChildList.Count; ++i)
            {
                var inner = child.ChildList[i];
                if (inner.Name == "move" || consumed.Contains(inner.Name))
                {
                    continue;
                }
                if (string.IsNullOrEmpty(inner.Def.EmitPrefix) == false)
                {
                    continue;
                }
                Fail(inner, "[" + inner.Name + "] 은 [" + child.Name + "] 이 쓰지 않는다 — 굽어도 값이 안 실린다");
            }
            if (child.Def.RequiresOneOfArray != null)
            {
                var has = Literal(child.ArgList.Count > 0 ? child.ArgList[0] : null) != null;
                for(int i = 0; has == false && i < child.Def.RequiresOneOfArray.Length; ++i)
                {
                    has = ChildValue(child, child.Def.RequiresOneOfArray[i]) != null;
                }
                if (has == false)
                {
                    Fail(child, child.Def.RequiresOneOfMessage ?? "필수 인자가 없다");
                }
            }

            var node = new JObject { ["kind"] = child.Def.Emit, ["args"] = args };
            Push(nodes, node, time, child);

            var move = child.Child("move");
            if (move == null)
            {
                return;
            }
            node["move"] = FoldMove(move).Values;
        }

        private void EmitModifiers(ActionTreeNode node, JObject outValues)
        {
            for(int i = 0; i < node.ChildList.Count; ++i)
            {
                var child = node.ChildList[i];
                if (string.IsNullOrEmpty(child.Def.EmitPrefix))
                {
                    continue;
                }
                var key = child.Def.EmitPrefix + child.Target.Field;
                if (outValues[key] != null)
                {
                    Fail(child, "[" + child.Name + "] 이 두 번 왔다");
                    continue;
                }
                var other = (child.Def.EmitPrefix == "Fix" ? "Change" : "Fix") + child.Target.Field;
                if (outValues[other] != null)
                {
                    Fail(child, "같은 대상에 change 와 fix 를 같이 쓰지 않는다 — " + child.Suffix);
                    continue;
                }
                var unit = child.Def.EmitPrefix == "Fix" ? child.Target.Unit : null;
                var value = child.ArgList.Count > 0 ? child.ArgList[0] : null;

                if (value != null && value.Literal == false && value.Node != null && value.Node.Name == "random")
                {
                    var min = Literal(value.Node.ArgList.Count > 0 ? value.Node.ArgList[0] : null);
                    var max = Literal(value.Node.ArgList.Count > 1 ? value.Node.ArgList[1] : null);
                    if (min == null || max == null)
                    {
                        Fail(child, "[random] 은 두 값을 줘야 한다");
                        continue;
                    }
                    outValues[key] = Num(Convert(min, unit));
                    outValues[key + "Max"] = Num(Convert(max, unit));
                    continue;
                }
                var plain = Literal(value);
                if (plain == null)
                {
                    Fail(child, "[" + child.Name + "] 에 값이 없다");
                    continue;
                }
                outValues[key] = Num(Convert(plain, unit));
            }
        }

        private JObject EmitFields(ActionTreeNode node)
        {
            var outValues = new JObject();
            var writtenBy = new Dictionary<string, string>();
            for(int i = 0; node.Def.EmitFieldArray != null && i < node.Def.EmitFieldArray.Length; ++i)
            {
                var spec = node.Def.EmitFieldArray[i];
                object value = null;

                if (spec.Child != null)
                {
                    var child = node.Child(spec.Child);
                    if (child != null && child.ArgList.Count > 0 && child.ArgList[0] != null
                        && child.ArgList[0].Literal == false && child.ArgList[0].Node != null)
                    {
                        Fail(child, "[" + child.ArgList[0].Node.Name + "] 은 [" + child.Name
                            + "] 의 값으로 못 쓴다 — change · fix 자리에서만 된다");
                        continue;
                    }
                    value = ChildValue(node, spec.Child);
                }
                if (value == null && spec.Arg >= 0)
                {
                    var specs = node.Def.ArgArray;
                    var argSpec = specs != null && spec.Arg < specs.Length ? specs[spec.Arg] : null;
                    value = FirstArg(node, argSpec?.Unit);
                }
                if (value == null && spec.Default.HasValue)
                {
                    value = spec.Default.Value;
                }
                if (value != null)
                {
                    var source = spec.Child ?? node.Name;
                    if (outValues[spec.Field] != null && writtenBy.TryGetValue(spec.Field, out var first)
                        && first != source)
                    {
                        Fail(node.Child(source) ?? node, "[" + first + "] 와 [" + source
                            + "] 가 같은 것을 정한다 — 하나만 쓴다");
                        continue;
                    }
                    outValues[spec.Field] = Num(value);
                    writtenBy[spec.Field] = source;
                }
            }
            return outValues;
        }

        private class Folded
        {
            public JObject Values = new JObject();
            public JObject StageNext;
            public bool StageKeepHeading = true;
        }

        private List<string> FoldTerms(ActionTreeNode host, JObject values)
        {
            var used = new List<string>();
            for(int i = 0; i < host.ChildList.Count; ++i)
            {
                var child = host.ChildList[i];
                if (child.Def.EmitDefaults == false)
                {
                    continue;
                }
                if (used.Contains(child.Name))
                {
                    Fail(child, "[" + child.Name + "] 이 두 번 왔다");
                    continue;
                }
                used.Add(child.Name);
                var specs = child.Def.ArgArray ?? new TagArg[0];
                for(int k = 0; k < specs.Length; ++k)
                {
                    var spec = specs[k];
                    if (spec.Field == null)
                    {
                        continue;
                    }
                    var raw = Literal(k < child.ArgList.Count ? child.ArgList[k] : null);
                    if (raw != null && spec.IdTable != null)
                    {
                        if (ActionIdTable.TryResolve(spec.IdTable, raw,
                                "[" + child.Name + "] 의 " + spec.Name, out var id, out var error) == false)
                        {
                            Fail(child, "[" + child.Name + "] " + Text(raw) + " — " + error);
                            continue;
                        }
                        values[spec.Field] = id;
                        continue;
                    }
                    object value = raw == null
                        ? (spec.Default.HasValue ? (object)spec.Default.Value : null)
                        : Convert(raw, spec.Unit);
                    if (value == null)
                    {
                        Fail(child, "[" + child.Name + "] 의 " + spec.Name + " 이 없다");
                        continue;
                    }
                    values[spec.Field] = Num(value);
                }
            }
            return used;
        }

        private Folded FoldMove(ActionTreeNode moveNode)
        {
            var folded = new Folded();
            var used = FoldTerms(moveNode, folded.Values);

            var stage = moveNode.Child("stage");
            if (stage != null)
            {
                used.Add("stage");
                var fields = EmitFields(stage);
                foreach (var pair in fields)
                {
                    folded.Values[pair.Key] = pair.Value;
                }
                var atSeconds = folded.Values["StageAtSeconds"] == null ? 0d : (double)folded.Values["StageAtSeconds"];
                var atDistance = folded.Values["StageAtDistance"] == null ? 0d : (double)folded.Values["StageAtDistance"];
                if (atSeconds <= 0d && atDistance <= 0d)
                {
                    Fail(stage, "[stage] 는 at 이나 at distance 중 하나를 줘야 한다");
                }
                if (atSeconds > 0d && atDistance > 0d)
                {
                    Fail(stage, "[stage] 에 at 과 at distance 를 같이 주지 않는다 — 어느 쪽이 먼저인지 읽는 사람이 모른다");
                }
                var then = stage.Child("then");
                if (then != null)
                {
                    var nextValues = new JObject();
                    FoldTerms(then, nextValues);
                    if (then.Child("stage") != null)
                    {
                        Fail(then, "[then] 안에 [stage] 를 또 넣지 않는다 — 단이 몇 겹인지 읽는 사람이 모른다");
                    }
                    folded.StageNext = nextValues.Count > 0 ? nextValues : null;
                }
                var keep = ChildValue(stage, "keep heading");
                folded.StageKeepHeading = keep == null || (keep is bool flag && flag);
            }

            var rules = _ledger.Rules;
            if (used.Count == 0)
            {
                Fail(moveNode, "[move] 에 넣은 항이 없다");
            }
            var travel = new List<string>();
            for(int i = 0; i < used.Count; ++i)
            {
                if (rules.ExclusiveArray != null && Array.IndexOf(rules.ExclusiveArray, used[i]) >= 0)
                {
                    travel.Add(used[i]);
                }
            }
            if (travel.Count > 1)
            {
                Fail(moveNode, (rules.ExclusiveMessage ?? "전진을 정하는 항은 하나만 쓴다")
                    + " — " + string.Join(" 과 ", travel) + " 이 같이 왔다");
            }
            for(int i = 0; i < used.Count; ++i)
            {
                if (rules.RequiresLinearArray == null || Array.IndexOf(rules.RequiresLinearArray, used[i]) < 0)
                {
                    continue;
                }
                if (used.Contains("linear") == false && travel.Count > 0)
                {
                    Fail(moveNode, "[" + used[i] + "] 는 " + (rules.RequiresLinearMessage ?? "linear 가 필요하다")
                        + " — " + travel[0] + " 과 같이 왔다");
                }
            }
            return folded;
        }

        private string RenderComparison(ActionComparison item)
        {
            var map = item.Map;
            if (map == null)
            {
                return null;
            }
            var propertyUnit = _ledger.KeyPropertyDict.TryGetValue(item.Property, out var property) ? property.Unit : null;
            string modifierUnit = null;
            if (item.Modifier != null && _ledger.KeySubjectModifierDict.TryGetValue(item.Modifier, out var modifier))
            {
                modifierUnit = modifier.Unit;
            }

            var values = new List<string>();
            for(int i = 0; map.ArgArray != null && i < map.ArgArray.Length; ++i)
            {
                var which = map.ArgArray[i];
                if (which == "value")
                {
                    values.Add(Text(ActionLedger.Convert(item.Value ?? 0d, propertyUnit)));
                    continue;
                }
                if (which == "modifier")
                {
                    values.Add(Text(ActionLedger.Convert(item.ModifierValue ?? 0d, modifierUnit)));
                    continue;
                }
                Fail(item, "대응표의 args 에 모르는 것이 있다 — " + which);
                return null;
            }
            return map.CSharp + "(" + string.Join(", ", values) + ") == true";
        }

        private string RenderCondition(ActionTreeNode node, string modifierName)
        {
            var holder = node;
            if (modifierName != null && node.KeyModifierDict.TryGetValue(modifierName, out var found) == false)
            {
                return null;
            }
            else if (modifierName != null)
            {
                holder = node.KeyModifierDict[modifierName];
            }

            ActionCondition bag = null;
            for(int i = 0; i < holder.ArgList.Count; ++i)
            {
                if (holder.ArgList[i] != null && holder.ArgList[i].Condition != null)
                {
                    bag = holder.ArgList[i].Condition;
                    break;
                }
            }
            if (bag == null || bag.PartList.Count == 0)
            {
                Fail(holder, "조건이 비었다");
                return null;
            }
            var rendered = new List<string>();
            for(int i = 0; i < bag.PartList.Count; ++i)
            {
                if (bag.PartList[i] is string joiner)
                {
                    rendered.Add(joiner);
                    continue;
                }
                var text = RenderComparison((ActionComparison)bag.PartList[i]);
                if (text == null)
                {
                    return null;
                }
                rendered.Add(text);
            }
            return string.Join(" ", rendered);
        }

        private static JToken Num(object value)
        {
            if (value is double number)
            {
                if (number == Math.Floor(number) && Math.Abs(number) < 9007199254740992d)
                {
                    return new JValue((long)number);
                }
                return new JValue(number);
            }
            return JToken.FromObject(value);
        }

        public static string Text(object value)
        {
            if (value is double number)
            {
                if (number == Math.Floor(number) && Math.Abs(number) < 1e15)
                {
                    return ((long)number).ToString(CultureInfo.InvariantCulture);
                }
                return number.ToString("R", CultureInfo.InvariantCulture);
            }
            if (value is bool flag)
            {
                return flag ? "true" : "false";
            }
            return value == null ? "null" : value.ToString();
        }
    }
}
