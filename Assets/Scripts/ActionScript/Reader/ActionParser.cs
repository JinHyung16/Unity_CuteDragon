using System.Collections.Generic;

namespace Game.ActionScript
{
    public class ActionParser
    {
        private ActionLedger _ledger;
        private ActionScriptErrors _errors;
        private string _file;

        private ActionTreeNode _root;
        private List<ActionTreeNode> _stackList = new List<ActionTreeNode>();
        private List<ActionTreeNode> _activeList = new List<ActionTreeNode>();
        private ActionCondition _conditionTarget;
        private ActionTreeNode _lastLineTag;
        private ActionComparison _condition;

        public ActionParser(ActionLedger ledger, ActionScriptErrors errors, string file)
        {
            _ledger = ledger;
            _errors = errors;
            _file = file;
        }

        public ActionTreeNode Parse(string text)
        {
            _root = new ActionTreeNode { Name = "root", Scope = "root", Line = 0, Column = 0 };
            _stackList.Clear();
            _stackList.Add(_root);
            _activeList.Clear();
            _conditionTarget = null;
            _lastLineTag = null;
            _condition = null;

            var tokens = ActionTokenizer.Tokenize(text, _ledger.Comment);

            for(int i = 0; i < tokens.Count; ++i)
            {
                Step(tokens[i]);
            }

            if (_condition != null)
            {
                CloseComparison(_condition);
            }
            for(int k = _stackList.Count - 1; k >= 1; --k)
            {
                _errors.Add(_file, _stackList[k].Line, _stackList[k].Column, "[" + _stackList[k].Name + "] 이 안 닫혔다");
            }
            CheckIndent(text);
            return _root;
        }

        private void Fail(ActionToken token, string message)
        {
            _errors.Add(_file, token.Line, token.Column, message);
        }

        private ActionTreeNode Top => _stackList[_stackList.Count - 1];

        private string Scope()
        {
            var top = Top;
            if (top == _root)
            {
                return "root";
            }
            return top.Name;
        }

        private static int ExpectedArgs(ActionTreeNode node)
        {
            return node.Def != null && node.Def.ArgArray != null ? node.Def.ArgArray.Length : 0;
        }

        private void PruneActive()
        {
            while (_activeList.Count > 0
                && _activeList[_activeList.Count - 1].ArgList.Count >= ExpectedArgs(_activeList[_activeList.Count - 1]))
            {
                _activeList.RemoveAt(_activeList.Count - 1);
            }
        }

        private string ArgTypeAt(ActionTreeNode node)
        {
            var list = node.Def != null ? node.Def.ArgArray : null;
            if (list == null || node.ArgList.Count >= list.Length)
            {
                return null;
            }
            return list[node.ArgList.Count].Type;
        }

        private void Step(ActionToken token)
        {
            if (token.Type == ActionTokenType.Error)
            {
                Fail(token, token.Text);
                return;
            }
            if (token.Type == ActionTokenType.Eol)
            {
                if (_condition != null)
                {
                    CloseComparison(_condition);
                }
                _conditionTarget = null;
                _lastLineTag = null;
                _condition = null;
                return;
            }
            if (token.Type == ActionTokenType.Tag)
            {
                StepTag(token);
                return;
            }
            if (token.Type == ActionTokenType.Operator)
            {
                if (token.Text != "&&" && token.Text != "||")
                {
                    Fail(token, "비교는 기호가 아니라 태그로 쓴다 — " + token.Text + " 대신 ["
                        + _ledger.ComparatorName(token.Text) + "]");
                    if (_condition != null)
                    {
                        _condition.Broken = true;
                    }
                    return;
                }
                if (_conditionTarget != null)
                {
                    if (_condition != null)
                    {
                        CloseComparison(_condition);
                        _condition = null;
                    }
                    _conditionTarget.PartList.Add(token.Text);
                    return;
                }
                Fail(token, "연산자 " + token.Text + " 는 조건 안에서만 쓴다");
                return;
            }

            if (_condition != null && token.Type == ActionTokenType.Number)
            {
                if (_condition.Broken)
                {
                    return;
                }
                if (_condition.Op != null)
                {
                    _condition.Value = token.Number;
                    _condition.Percent = token.Percent;
                    return;
                }
                if (_condition.Modifier != null && _condition.ModifierValue == null)
                {
                    _condition.ModifierValue = token.Number;
                    return;
                }
                Fail(token, "이 숫자가 무엇인지 모르겠다 — 비교 태그를 먼저 적는다 : " + _ledger.ComparatorList());
                return;
            }

            PruneActive();
            if (_activeList.Count == 0)
            {
                Fail(token, "이 값이 어느 태그의 인자인지 모르겠다 — "
                    + (token.NumberRaw ?? token.Text));
                return;
            }
            var target = _activeList[_activeList.Count - 1];
            object value = token.Type == ActionTokenType.Number ? (object)token.Number : token.Text;
            if (token.Type == ActionTokenType.Name && (token.Text == "true" || token.Text == "false"))
            {
                value = token.Text == "true";
            }
            target.ArgList.Add(ActionArg.FromLiteral(token.Type, value, token.Line, token.Column));
        }

        private void StepTag(ActionToken token)
        {
            var name = token.Text;

            if (name.StartsWith("/", global::System.StringComparison.Ordinal))
            {
                var closing = name.Substring(1).Trim();
                var hit = -1;
                for(int k = _stackList.Count - 1; k >= 1; --k)
                {
                    if (_stackList[k].Name == closing || _stackList[k].ChainOf == closing)
                    {
                        hit = k;
                        break;
                    }
                }
                if (hit < 0)
                {
                    Fail(token, "[" + closing + "] 이 열린 적 없는데 닫는다");
                    return;
                }
                for(int k = _stackList.Count - 1; k > hit; --k)
                {
                    Fail(token, "[" + _stackList[k].Name + "] 이 안 닫혔다 (" + _stackList[k].Line + "줄에서 열렸다)");
                }
                _stackList.RemoveRange(hit, _stackList.Count - hit);
                _activeList.Clear();
                _conditionTarget = null;
                return;
            }

            var here = Scope();

            if (_conditionTarget != null && _ledger.KeySubjectDict.ContainsKey(name))
            {
                var subject = _ledger.KeySubjectDict[name];
                if (subject.Planned)
                {
                    Fail(token, "[" + name + "] 은 아직 런타임에 없다 — 쓸 수 있는 대상은 "
                        + _ledger.PlannedSubjectList());
                    return;
                }
                var comparison = new ActionComparison
                {
                    Subject = name,
                    Line = token.Line,
                    Column = token.Column,
                };
                _conditionTarget.PartList.Add(comparison);
                _activeList.Clear();
                _condition = comparison;
                return;
            }
            if (_condition != null && _ledger.KeySubjectModifierDict.ContainsKey(name))
            {
                if (_condition.Property != null)
                {
                    Fail(token, "[" + name + "] 은 속성보다 앞에 온다 — [" + _condition.Subject + "] ["
                        + name + "] 값 [속성] 비교 값");
                    return;
                }
                _condition.Modifier = name;
                return;
            }
            if (_condition != null && _ledger.KeyPropertyDict.ContainsKey(name))
            {
                if (_condition.Property != null)
                {
                    Fail(token, "비교식 하나에 속성이 둘이다 — [" + _condition.Property + "] 와 [" + name + "]");
                    return;
                }
                _condition.Property = name;
                return;
            }
            if (_condition != null && _ledger.KeyComparatorDict.ContainsKey(name))
            {
                if (_condition.Op != null)
                {
                    Fail(token, "비교가 둘이다 — " + _ledger.ComparatorName(_condition.Op) + " 와 " + name);
                    return;
                }
                if (_condition.Property == null)
                {
                    Fail(token, "[" + name + "] 앞에 속성이 없다 — [" + _condition.Subject
                        + "] [속성] [" + name + "] 값 처럼 쓴다");
                    return;
                }
                _condition.Op = _ledger.KeyComparatorDict[name].Op;
                return;
            }
            if (_conditionTarget != null && _condition == null && _ledger.KeyPropertyDict.ContainsKey(name))
            {
                Fail(token, "[" + name + "] 앞에 대상이 없다 — 쓸 수 있는 대상은 " + _ledger.PlannedSubjectList());
                return;
            }

            var found = _ledger.Find(name, here);
            string suffix = null;
            if (found == null || found.Misplaced)
            {
                var bySuffix = _ledger.FindSuffix(name, here);
                if (bySuffix != null)
                {
                    found = new ActionLedger.Found { Tag = bySuffix.Tag };
                    suffix = bySuffix.Suffix;
                }
            }
            if (found == null)
            {
                Fail(token, "원장에 없는 태그다 — [" + name + "]. 여기 올 수 있는 것 — "
                    + Nearest(name, _ledger.AllowedNames(here)));
                return;
            }
            var def = found.Tag;

            if (found.Misplaced && def.Kind != TagKind.Value)
            {
                Fail(token, "[" + name + "] 은 " + here + " 안에 못 온다. 올 수 있는 곳 — "
                    + string.Join(" ", found.AllowedArray));
                return;
            }

            var node = new ActionTreeNode
            {
                Name = name,
                Def = def,
                Suffix = suffix,
                Line = token.Line,
                Column = token.Column,
            };
            if (suffix != null)
            {
                TagTarget target = null;
                for(int i = 0; def.TargetArray != null && i < def.TargetArray.Length; ++i)
                {
                    if (def.TargetArray[i].Name == suffix)
                    {
                        target = def.TargetArray[i];
                        break;
                    }
                }
                if (target == null)
                {
                    var names = new List<string>();
                    for(int i = 0; def.TargetArray != null && i < def.TargetArray.Length; ++i)
                    {
                        names.Add(def.TargetArray[i].Name);
                    }
                    Fail(token, "[" + def.Name + "] 이 바꿀 수 없는 것이다 — " + suffix
                        + ". 쓸 수 있는 것 — " + string.Join(" · ", names));
                    return;
                }
                node.Target = target;
            }

            if (def.Kind == TagKind.Value)
            {
                PruneActive();
                var attached = false;

                var owners = new List<ActionTreeNode>();
                owners.Add(_lastLineTag);
                for(int i = _activeList.Count - 1; i >= 0; --i)
                {
                    owners.Add(_activeList[i]);
                }
                owners.Add(Top);
                for(int i = 0; i < owners.Count; ++i)
                {
                    var holder = owners[i];
                    if (holder == null || holder.Def == null)
                    {
                        continue;
                    }
                    if (holder.Def.ModifierArray != null
                        && global::System.Array.IndexOf(holder.Def.ModifierArray, name) >= 0)
                    {
                        holder.KeyModifierDict[name] = node;
                        attached = true;
                        break;
                    }
                }
                if (attached == false)
                {
                    var last = Top;
                    var holder = _activeList.Count > 0 ? _activeList[_activeList.Count - 1] : last;
                    if (holder == last && last == _root)
                    {
                        Fail(token, "[" + name + "] 이 인자 자리가 아닌 데 왔다");
                        return;
                    }
                    holder.ArgList.Add(ActionArg.FromNode(node));
                }
                if (ArgTypeAt(node) == "condition")
                {
                    var bag = new ActionCondition();
                    node.ArgList.Add(new ActionArg { Condition = bag, Line = node.Line, Column = node.Column });
                    _conditionTarget = bag;
                }
                _activeList.Add(node);
                return;
            }

            if (def.Kind == TagKind.Block && def.ClosesPrevious)
            {
                var previous = Top;
                if (previous != _root && (previous.Name == "if" || previous.ChainOf == "if"))
                {
                    _stackList.RemoveAt(_stackList.Count - 1);
                    node.Chained = true;
                    node.ChainOf = "if";
                }
            }

            Top.ChildList.Add(node);
            _activeList.Clear();
            _activeList.Add(node);
            _conditionTarget = null;
            _lastLineTag = def.Kind == TagKind.Line ? node : null;
            if (ArgTypeAt(node) == "condition")
            {
                var bag = new ActionCondition();
                node.ArgList.Add(new ActionArg { Condition = bag, Line = node.Line, Column = node.Column });
                _conditionTarget = bag;
            }

            if (def.Kind == TagKind.Block)
            {
                node.Scope = name;
                _stackList.Add(node);
            }
        }

        private void CloseComparison(ActionComparison item)
        {
            if (item.Broken)
            {
                return;
            }
            if (item.Property == null)
            {
                _errors.Add(_file, item.Line, item.Column, "[" + item.Subject + "] 뒤에 속성이 없다 — 쓸 수 있는 비교 : "
                    + string.Join(" · ", _ledger.ComparisonsFor(item.Subject, null)));
                return;
            }
            if (item.Op == null || (item.Value == null && item.ModifierValue == null))
            {
                _errors.Add(_file, item.Line, item.Column, "[" + item.Subject + "] [" + item.Property
                    + "] 에 비교와 값이 없다 — 쓸 수 있는 비교 : "
                    + string.Join(" · ", _ledger.ComparisonsFor(item.Subject, item.Property)));
                return;
            }
            if (item.Modifier != null && item.ModifierValue == null)
            {
                _errors.Add(_file, item.Line, item.Column, "[" + item.Modifier + "] 뒤에 값이 없다");
                return;
            }
            var hit = _ledger.MatchCondition(item.Subject, item.Modifier, item.Property, item.Op);
            if (hit == null)
            {
                var able = _ledger.ComparisonsFor(item.Subject, item.Property);
                if (able.Count == 0)
                {
                    able = _ledger.ComparisonsFor(item.Subject, null);
                }
                _errors.Add(_file, item.Line, item.Column, "이런 비교는 없다 — [" + item.Subject + "] ["
                    + item.Property + "] [" + _ledger.ComparatorName(item.Op) + "]. 쓸 수 있는 것 : "
                    + string.Join(" · ", able));
                return;
            }
            item.Map = hit;
        }

        private static string Nearest(string name, List<string> candidates)
        {
            var head = name.Split(' ')[0];
            var first = head.Length > 0 ? head[0] : ' ';
            var hit = new List<string>();
            for(int i = 0; i < candidates.Count; ++i)
            {
                if (candidates[i].Length > 0 && candidates[i][0] == first)
                {
                    hit.Add(candidates[i]);
                }
            }
            var use = hit.Count > 0 ? hit : candidates;
            var take = use.Count < 8 ? use.Count : 8;
            return string.Join(" ", use.GetRange(0, take));
        }

        private void CheckIndent(string text)
        {
            var lines = text.Replace("\r\n", "\n").Split('\n');
            for(int i = 0; i < lines.Length; ++i)
            {
                var body = lines[i].Split('#')[0];
                if (body.Trim().Length == 0)
                {
                    continue;
                }
                var indent = 0;
                var tab = false;
                while (indent < body.Length && (body[indent] == ' ' || body[indent] == '\t'))
                {
                    if (body[indent] == '\t')
                    {
                        tab = true;
                    }
                    indent++;
                }
                if (tab)
                {
                    _errors.Add(_file, i + 1, 1, "탭을 썼다 — 스페이스 4칸이다");
                }
                if (indent % 4 != 0)
                {
                    _errors.Add(_file, i + 1, 1, "들여쓰기가 4칸 배수가 아니다 — " + indent + "칸");
                }
            }
        }
    }
}
