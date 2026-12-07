using System.Collections.Generic;

using Game.Utility;

namespace Game.Condition
{
    public static class ConditionEvaluator
    {
        public static bool IsTrue(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
            {
                return true;
            }

            var parser = new Parser(expression);
            var result = parser.ParseOr();
            if (parser.Failed)
            {
                Log.Warning($"[Condition] 식을 해석하지 못했다: {expression} ({parser.Error})");
                return false;
            }
            
            if (parser.AtEnd == false)
            {
                Log.Warning($"[Condition] 식 뒤에 남는 문자가 있다: {expression}");
                return false;
            }
            return result;
        }

        public static bool Validate(string expression, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(expression))
            {
                return true;
            }

            var parser = new Parser(expression) { CollectOnly = true };
            parser.ParseOr();
            if (parser.Failed)
            {
                error = parser.Error;
                return false;
            }
            if (parser.AtEnd == false)
            {
                error = "식 뒤에 남는 문자가 있다";
                return false;
            }
            return true;
        }

        private sealed class Parser
        {
            private string _text;

            private int _pos;

            public bool CollectOnly;

            public List<string> CollectedList;

            public bool Failed;

            public string Error;

            public bool AtEnd
            {
                get
                {
                    SkipSpace();
                    return _pos >= _text.Length;
                }
            }

            public Parser(string text)
            {
                _text = text;
                _pos = 0;
            }

            public bool ParseOr()
            {
                var value = ParseAnd();
                while (Failed == false && Match("||"))
                {
                    var right = ParseAnd();
                    value = value || right;
                }
                return value;
            }

            private bool ParseAnd()
            {
                var value = ParseEquality();
                while (Failed == false && Match("&&"))
                {
                    var right = ParseEquality();

                    value = value && right;
                }
                return value;
            }

            private bool ParseEquality()
            {
                var value = ParseUnary();
                while (Failed == false)
                {
                    if (Match("=="))
                    {
                        value = value == ParseUnary();
                        continue;
                    }
                    if (Match("!="))
                    {
                        value = value != ParseUnary();
                        continue;
                    }
                    break;
                }
                return value;
            }

            private bool ParseUnary()
            {
                SkipSpace();
                if (Match("!"))
                {
                    return ParseUnary() == false;
                }
                return ParsePrimary();
            }

            private bool ParsePrimary()
            {
                SkipSpace();
                if (_pos >= _text.Length)
                {
                    Fail("식이 도중에 끝났다");
                    return false;
                }

                if (_text[_pos] == '(')
                {
                    _pos++;
                    var inner = ParseOr();
                    SkipSpace();
                    if (_pos >= _text.Length || _text[_pos] != ')')
                    {
                        Fail("닫는 괄호가 없다");
                        return false;
                    }
                    _pos++;
                    return inner;
                }

                var name = ReadIdentifier();
                if (string.IsNullOrEmpty(name))
                {
                    Fail($"함수 이름을 읽지 못했다 (위치 {_pos})");
                    return false;
                }

                if (name.Equals("true", global::System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                if (name.Equals("false", global::System.StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                var args = ReadArgs();
                if (Failed)
                {
                    return false;
                }

                if (TryReadComparison(out var op, out var target))
                {
                    CollectedList?.Add(name);
                    if (CollectOnly)
                    {
                        return true;
                    }
                    if (ConditionRegistry.TryGetNumber(name, out var number) == false)
                    {
                        Fail($"등록되지 않은 숫자 함수: {name}");
                        return false;
                    }
                    return Compare(number.Value(args), op, target);
                }

                CollectedList?.Add(name);
                if (CollectOnly)
                {
                    return true;
                }

                if (ConditionRegistry.TryGet(name, out var function) == false)
                {
                    Fail($"등록되지 않은 조건 함수: {name}");
                    return false;
                }
                return function.Execute(args);
            }

            private static readonly string[] ComparisonArray = { ">=", "<=", "==", "!=", ">", "<" };

            private bool TryReadComparison(out string op, out double target)
            {
                op = null;
                target = 0d;
                SkipSpace();
                var start = _pos;
                for(int i = 0; i < ComparisonArray.Length; ++i)
                {
                    if (Match(ComparisonArray[i]) == false)
                    {
                        continue;
                    }
                    SkipSpace();
                    var numberStart = _pos;
                    while (_pos < _text.Length && (char.IsDigit(_text[_pos]) || _text[_pos] == '.' || _text[_pos] == '-'))
                    {
                        _pos++;
                    }
                    if (_pos > numberStart && double.TryParse(_text.Substring(numberStart, _pos - numberStart),
                            global::System.Globalization.NumberStyles.Float, global::System.Globalization.CultureInfo.InvariantCulture, out target))
                    {
                        op = ComparisonArray[i];
                        return true;
                    }
                    _pos = start;
                    return false;
                }
                return false;
            }

            private static bool Compare(double value, string op, double target)
            {
                switch (op)
                {
                    case ">=": return value >= target;
                    case "<=": return value <= target;
                    case "==": return value == target;
                    case "!=": return value != target;
                    case ">": return value > target;
                    default: return value < target;
                }
            }

            private string[] ReadArgs()
            {
                SkipSpace();
                if (_pos >= _text.Length || _text[_pos] != '(')
                {
                    return global::System.Array.Empty<string>();
                }
                _pos++;

                var args = new List<string>();
                var buffer = new global::System.Text.StringBuilder();
                var depth = 0;
                while (_pos < _text.Length)
                {
                    var c = _text[_pos];
                    if (c == '(')
                    {
                        depth++;
                    }
                    else if (c == ')')
                    {
                        if (depth == 0)
                        {
                            _pos++;
                            AddArg(args, buffer);
                            return args.ToArray();
                        }
                        depth--;
                    }
                    else if (c == ',' && depth == 0)
                    {
                        _pos++;
                        AddArg(args, buffer);
                        continue;
                    }
                    buffer.Append(c);
                    _pos++;
                }

                Fail("인자 목록이 닫히지 않았다");
                return global::System.Array.Empty<string>();
            }

            private void AddArg(List<string> args, global::System.Text.StringBuilder buffer)
            {
                var value = buffer.ToString().Trim();
                buffer.Clear();

                if (value.Length > 0 || args.Count > 0)
                {
                    args.Add(value);
                }
            }

            private string ReadIdentifier()
            {
                SkipSpace();
                var start = _pos;
                while (_pos < _text.Length)
                {
                    var c = _text[_pos];
                    if (char.IsLetterOrDigit(c) || c == '_')
                    {
                        _pos++;
                        continue;
                    }
                    break;
                }
                return _pos > start ? _text.Substring(start, _pos - start) : null;
            }

            private bool Match(string token)
            {
                SkipSpace();
                if (_pos + token.Length > _text.Length)
                {
                    return false;
                }
                if (string.CompareOrdinal(_text, _pos, token, 0, token.Length) != 0)
                {
                    return false;
                }
                _pos += token.Length;
                return true;
            }

            private void SkipSpace()
            {
                while (_pos < _text.Length && char.IsWhiteSpace(_text[_pos]))
                {
                    _pos++;
                }
            }

            private void Fail(string reason)
            {
                if (Failed)
                {
                    return;
                }
                Failed = true;
                Error = reason;
            }
        }
    }
}
