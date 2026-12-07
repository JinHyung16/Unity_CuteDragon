using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Game.ActionScript
{
    public static class ActionScriptValidator
    {
        public static void Validate(JObject entry, string file, ActionScriptErrors errors, string runner)
        {
            var code = (string)entry["code"];
            if (IsLowerAscii(code) == false)
            {
                errors.Add(file, 1, 1, "code 는 소문자 영문/숫자/밑줄이다 — " + code);
            }
            var actions = entry["actions"] as JArray;
            if (actions == null || actions.Count == 0)
            {
                errors.Add(file, 1, 1, "action 이 없다");
                return;
            }

            var names = new HashSet<string>();
            foreach (var action in actions)
            {
                names.Add((string)action["name"]);
            }
            var initial = (string)entry["initial"];
            if (initial != null && names.Contains(initial) == false)
            {
                errors.Add(file, 1, 1, "initial '" + initial + "' 인 동작이 없다");
            }

            if (runner == "Weapon")
            {
                foreach (var action in actions)
                {
                    Walk(action["nodes"] as JArray, node =>
                    {
                        if ((string)node["kind"] == "Fire" && node["move"] != null)
                        {
                            errors.Add(file, LineOf(node), 1,
                                "무기 fire 는 [move] 를 안에 못 담는다 — 탄 궤적은 fire 와 나란히 [move] 블록으로 적는다");
                        }
                    });
                }
            }

            foreach (var action in actions)
            {
                var name = (string)action["name"];
                var length = (double)action["length"];
                var loop = (bool)action["loop"];
                var nodes = action["nodes"] as JArray;

                if (loop && length <= 0d)
                {
                    errors.Add(file, LineOf(action), 1, name + " : loop 인데 length 가 0 이다");
                }
                if (nodes == null || nodes.Count == 0)
                {
                    errors.Add(file, LineOf(action), 1, name + " : 비었다");
                }

                Walk(nodes, node =>
                {
                    var time = node["time"];
                    if (time == null || (double)time < 0d)
                    {
                        errors.Add(file, LineOf(node), 1, name + " : time 이 0 이상 숫자가 아니다");
                    }
                    if (length > 0d && time != null && (double)time >= length)
                    {
                        errors.Add(file, LineOf(node), 1, name + " t=" + (double)time + " : length " + length
                            + " 밖이다 — 영영 안 터진다");
                    }
                    if ((string)node["kind"] == "If")
                    {
                        var sawElse = false;
                        foreach (var branch in (JArray)node["branches"])
                        {
                            if (branch["condition"] == null || branch["condition"].Type == JTokenType.Null)
                            {
                                if (sawElse)
                                {
                                    errors.Add(file, LineOf(node), 1, name + " : else 가 둘이다");
                                }
                                sawElse = true;
                                continue;
                            }
                            if (sawElse)
                            {
                                errors.Add(file, LineOf(node), 1, name + " : else 뒤에 else if 가 왔다 — 영영 안 걸린다");
                            }
                        }
                    }
                });
            }

            var transitions = entry["transitions"] as JArray;
            foreach (var transition in transitions ?? new JArray())
            {
                var src = transition["src"];
                if (src != null && src.Type != JTokenType.Null && names.Contains((string)src) == false)
                {
                    errors.Add(file, LineOf(transition), 1, "to 를 담은 '" + (string)src + "' 인 동작이 없다");
                }
                foreach (var branch in (JArray)transition["branches"])
                {
                    var dst = (string)branch["dst"];
                    if (names.Contains(dst) == false)
                    {
                        errors.Add(file, LineOf(transition), 1, "to 의 '" + dst + "' 인 동작이 없다");
                    }
                }
            }
        }

        private static void Walk(JArray nodes, global::System.Action<JToken> visit)
        {
            if (nodes == null)
            {
                return;
            }
            foreach (var node in nodes)
            {
                visit(node);
                if ((string)node["kind"] == "If")
                {
                    foreach (var branch in (JArray)node["branches"])
                    {
                        Walk(branch["nodes"] as JArray, visit);
                    }
                }
            }
        }

        private static int LineOf(JToken token)
        {
            var line = token?["@line"];
            return line == null ? 1 : (int)line;
        }

        private static bool IsLowerAscii(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }
            for(int i = 0; i < value.Length; ++i)
            {
                var c = value[i];
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')
                {
                    continue;
                }
                return false;
            }
            return true;
        }
    }
}
