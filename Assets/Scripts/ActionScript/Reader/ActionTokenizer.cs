using System.Collections.Generic;
using System.Globalization;

namespace Game.ActionScript
{
    public enum ActionTokenType
    {
        Tag,
        Name,
        Number,
        String,
        Operator,
        Eol,
        Error,
    }

    public struct ActionToken
    {
        public ActionTokenType Type;
        public string Text;
        public double Number;
        public string NumberRaw;
        public bool Percent;
        public int Line;
        public int Column;
    }

    public static class ActionTokenizer
    {
        private static readonly string[] OperatorArray = { "&&", "||", "==", "!=", ">=", "<=", ">", "<" };

        public static List<ActionToken> Tokenize(string text, string comment)
        {
            var tokens = new List<ActionToken>(256);
            var lines = text.Replace("\r\n", "\n").Split('\n');

            for(int i = 0; i < lines.Length; ++i)
            {
                var raw = lines[i];
                var line = i + 1;
                var column = 0;

                while (column < raw.Length)
                {
                    var ch = raw[column];

                    if (StartsWith(raw, comment, column))
                    {
                        break;
                    }
                    if (ch == ' ' || ch == '\t')
                    {
                        column++;
                        continue;
                    }
                    if (ch == '[')
                    {
                        var close = raw.IndexOf(']', column);
                        if (close < 0)
                        {
                            Push(tokens, ActionTokenType.Error, "] 이 없다", line, column + 1);
                            break;
                        }
                        var tagName = raw.Substring(column + 1, close - column - 1).Trim();
                        Push(tokens, ActionTokenType.Tag, tagName, line, column + 1);
                        column = close + 1;
                        continue;
                    }
                    if (ch == ']')
                    {
                        Push(tokens, ActionTokenType.Error, "[ 없이 ] 가 왔다", line, column + 1);
                        column++;
                        continue;
                    }
                    if (ch == '\'')
                    {
                        var close = raw.IndexOf('\'', column + 1);
                        if (close < 0)
                        {
                            Push(tokens, ActionTokenType.Error, "따옴표가 안 닫혔다", line, column + 1);
                            break;
                        }
                        Push(tokens, ActionTokenType.String, raw.Substring(column + 1, close - column - 1),
                            line, column + 1);
                        column = close + 1;
                        continue;
                    }

                    var op = MatchOperator(raw, column);
                    if (op != null)
                    {
                        Push(tokens, ActionTokenType.Operator, op, line, column + 1);
                        column += op.Length;
                        continue;
                    }

                    var numberLength = MatchNumber(raw, column);
                    if (numberLength > 0)
                    {
                        var slice = raw.Substring(column, numberLength);
                        var percent = slice.EndsWith("%", global::System.StringComparison.Ordinal);
                        var digits = percent ? slice.Substring(0, slice.Length - 1) : slice;
                        tokens.Add(new ActionToken
                        {
                            Type = ActionTokenType.Number,
                            Number = double.Parse(digits, CultureInfo.InvariantCulture),
                            NumberRaw = slice,
                            Percent = percent,
                            Line = line,
                            Column = column + 1,
                        });
                        column += numberLength;
                        continue;
                    }

                    var wordLength = MatchWord(raw, column);
                    if (wordLength > 0)
                    {
                        Push(tokens, ActionTokenType.Name, raw.Substring(column, wordLength), line, column + 1);
                        column += wordLength;
                        continue;
                    }

                    Push(tokens, ActionTokenType.Error, "모르는 글자다 — " + ch, line, column + 1);
                    column++;
                }
                Push(tokens, ActionTokenType.Eol, null, line, raw.Length + 1);
            }
            return tokens;
        }

        private static void Push(List<ActionToken> tokens, ActionTokenType type, string text, int line, int column)
        {
            tokens.Add(new ActionToken { Type = type, Text = text, Line = line, Column = column });
        }

        private static bool StartsWith(string raw, string what, int at)
        {
            if (string.IsNullOrEmpty(what) || at + what.Length > raw.Length)
            {
                return false;
            }
            return string.CompareOrdinal(raw, at, what, 0, what.Length) == 0;
        }

        private static string MatchOperator(string raw, int at)
        {
            for(int i = 0; i < OperatorArray.Length; ++i)
            {
                if (StartsWith(raw, OperatorArray[i], at))
                {
                    return OperatorArray[i];
                }
            }
            return null;
        }

        private static int MatchNumber(string raw, int at)
        {
            var i = at;
            if (i < raw.Length && raw[i] == '-')
            {
                i++;
            }
            var digits = 0;
            while (i < raw.Length && raw[i] >= '0' && raw[i] <= '9')
            {
                i++;
                digits++;
            }
            if (digits == 0)
            {
                return 0;
            }
            if (i < raw.Length && raw[i] == '.')
            {
                var save = i;
                i++;
                var frac = 0;
                while (i < raw.Length && raw[i] >= '0' && raw[i] <= '9')
                {
                    i++;
                    frac++;
                }
                if (frac == 0)
                {
                    i = save;
                }
            }
            if (i < raw.Length && (raw[i] == 'e' || raw[i] == 'E'))
            {
                var save = i;
                i++;
                if (i < raw.Length && (raw[i] == '+' || raw[i] == '-'))
                {
                    i++;
                }
                var exp = 0;
                while (i < raw.Length && raw[i] >= '0' && raw[i] <= '9')
                {
                    i++;
                    exp++;
                }
                if (exp == 0)
                {
                    i = save;
                }
            }
            if (i < raw.Length && raw[i] == '%')
            {
                i++;
            }
            return i - at;
        }

        private static int MatchWord(string raw, int at)
        {
            if (at >= raw.Length)
            {
                return 0;
            }
            var first = raw[at];
            var ok = (first >= 'A' && first <= 'Z') || (first >= 'a' && first <= 'z') || first == '_';
            if (ok == false)
            {
                return 0;
            }
            var i = at + 1;
            while (i < raw.Length)
            {
                var c = raw[i];
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')
                {
                    i++;
                    continue;
                }
                break;
            }
            return i - at;
        }
    }
}
