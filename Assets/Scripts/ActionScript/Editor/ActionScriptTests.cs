using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.ActionScript
{
    public static class ActionScriptTests
    {
        private class Broken
        {
            public string Name;
            public int Line;
            public string Expect;
            public string[] TextArray;
        }

        private static readonly Broken[] ErrorArray =
        {
            new Broken { Name = "블록이 안 닫혔다", Line = 1, Expect = "[action] 이 안 닫혔다", TextArray = new[] {
                "[action] Fire", "    [length] 1200", "    [fire] [visual] Shot [count] 1 [/fire]" } },
            new Broken { Name = "열린 적 없는 것을 닫는다", Line = 2, Expect = "열린 적 없는데 닫는다", TextArray = new[] {
                "[action] Fire", "    [/fire]", "[/action]" } },
            new Broken { Name = "원장에 없는 태그", Line = 2, Expect = "원장에 없는 태그다 — [fier]", TextArray = new[] {
                "[action] Fire", "    [fier] [visual] Shot [/fier]", "[/action]" } },
            new Broken { Name = "올 수 없는 자리", Line = 1, Expect = "올 수 있는 곳 — fire", TextArray = new[] {
                "[count] 3" } },
            new Broken { Name = "탭을 썼다", Line = 2, Expect = "탭을 썼다", TextArray = new[] {
                "[action] Approach", "\t[length] 12000", "[/action]" } },
            new Broken { Name = "닫는 대괄호가 없다", Line = 1, Expect = "] 이 없다", TextArray = new[] {
                "[action Approach" } },
            new Broken { Name = "속성 앞에 대상이 없다", Line = 4, Expect = "앞에 대상이 없다", TextArray = new[] {
                "[action] Fire", "    [length] 1200", "    [fire] [visual] Shot [/fire]",
                "    [to] Fire [when] [hp] [less] 40%", "[/action]" } },
            new Broken { Name = "비교를 기호로 썼다", Line = 4,
                Expect = "비교는 기호가 아니라 태그로 쓴다 — < 대신 [less]", TextArray = new[] {
                "[action] Fire", "    [length] 1200", "    [fire] [visual] Shot [/fire]",
                "    [to] Fire [when] [player] [hp] < 40%", "[/action]" } },
            new Broken { Name = "없는 비교를 썼다", Line = 4, Expect = "이런 비교는 없다", TextArray = new[] {
                "[action] Fire", "    [length] 1200", "    [fire] [visual] Shot [/fire]",
                "    [to] Fire [when] [player] [hp] [more] 40%", "[/action]" } },
            new Broken { Name = "대상만 적고 속성이 없다", Line = 4, Expect = "뒤에 속성이 없다", TextArray = new[] {
                "[action] Fire", "    [length] 1200", "    [fire] [visual] Shot [/fire]",
                "    [to] Fire [when] [player]", "[/action]" } },
            new Broken { Name = "전진을 정하는 항이 둘", Line = 3, Expect = "전진을 정하는 항은 하나만 쓴다", TextArray = new[] {
                "[action] Fire", "    [length] 1200",
                "    [move]", "        [linear] 260", "        [spiral] 150 126", "    [/move]",
                "    [fire] [visual] Shot [/fire]", "[/action]" } },
            new Broken { Name = "국면 길이 밖에서 터진다", Line = 4, Expect = "영영 안 터진다", TextArray = new[] {
                "[action] Fire", "    [length] 1200", "    [at] 2000",
                "    [fire] [visual] Shot [/fire]", "[/action]" } },
            new Broken { Name = "없는 behavior 를 부른다", Line = 3, Expect = "[behavior] 9 인 것이 없다", TextArray = new[] {
                "[action] Approach", "    [length] 12000", "    [do behavior] 9", "[/action]" } },
            new Broken { Name = "behavior 가 자기를 다시 부른다", Line = 8, Expect = "재귀는 못 쓴다", TextArray = new[] {
                "[action] Fire", "    [length] 1200", "    [do behavior] 0", "[/action]", "",
                "[behavior] 0", "    [fire] [visual] Shot [/fire]", "    [do behavior] 0", "[/behavior]" } },
            new Broken { Name = "to 의 대상 국면이 없다", Line = 4, Expect = "to 의 'Nowhere' 인 동작이 없다", TextArray = new[] {
                "[action] Fire", "    [length] 1200", "    [fire] [visual] Shot [/fire]",
                "    [to] Nowhere", "[/action]" } },
            new Broken { Name = "최상위에는 to 를 못 쓴다", Line = 5, Expect = "올 수 있는 곳 — action", TextArray = new[] {
                "[action] Fire", "    [length] 1200", "    [fire] [visual] Shot [/fire]", "[/action]",
                "[to] Fire" } },
            new Broken { Name = "아직 런타임이 없는 태그를 썼다", Line = 3, Expect = "아직 런타임에 없다", TextArray = new[] {
                "[action] Approach", "    [length] 12000", "    [on attack]", "    [/on attack]", "[/action]" } },
            new Broken { Name = "fire 가 쓰지 않는 인자를 줬다", Line = 3, Expect = "굽어도 값이 안 실린다", TextArray = new[] {
                "[action] Fire", "    [length] 1200", "    [fire] [visual] Shot [slot] 2 [/fire]", "[/action]" } },
            new Broken { Name = "change 가 바꿀 수 없는 대상", Line = 3, Expect = "바꿀 수 없는 것이다", TextArray = new[] {
                "[action] Fire", "    [length] 1200",
                "    [fire] [visual] Shot [change nonsense] 50 [/fire]", "[/action]" } },
            new Broken { Name = "같은 대상에 change 와 fix", Line = 3, Expect = "change 와 fix 를 같이 쓰지 않는다", TextArray = new[] {
                "[action] Fire", "    [length] 1200",
                "    [fire] [visual] Shot [change damage] 50 [fix damage] 10 [/fire]", "[/action]" } },
            new Broken { Name = "[random] 을 수정자 아닌 자리에 썼다", Line = 3, Expect = "의 값으로 못 쓴다", TextArray = new[] {
                "[action] Fire", "    [length] 1200",
                "    [fire] [visual] Shot [count] [random] 2 5 [/fire]", "[/action]" } },
            new Broken { Name = "튜토리얼 내부 조건은 액션 스크립트에서 못 쓴다", Line = 4, Expect = "원장에 없는 태그다", TextArray = new[] {
                "[action] Fire", "    [length] 1200", "    [fire] [visual] Shot [/fire]",
                "    [to] Fire [when] [tutorial] [cleared] [equal] 1", "[/action]" } },
            new Broken { Name = "stage 에 시각이 없다", Line = 5, Expect = "at 이나 at distance 중 하나를 줘야 한다", TextArray = new[] {
                "[action] Fire", "    [length] 1200",
                "    [move]", "        [linear] 900", "        [stage]", "            [then]",
                "                [linear] 0", "            [/then]",
                "        [/stage]", "    [/move]", "    [fire] [visual] Shot [/fire]", "[/action]" } },
        };

        [MenuItem("Tools/ActionScript/Run Tests")]
        private static void Menu()
        {
            var report = Run(out var failed);
            if (failed == 0)
            {
                Debug.Log(report);
                return;
            }
            Debug.LogError(report);
        }

        public static string Run(out int failed)
        {
            var log = new StringBuilder();
            var passed = 0;
            failed = 0;
            var problems = new List<string>();

            RunErrors(ref passed, problems);
            RunConditions(ref passed, problems);
            RunLedger(ref passed, problems);

            failed = problems.Count;
            log.Append("액션 스크립트 회귀 — 케이스 ").Append(passed + problems.Count)
                .Append("개 · 통과 ").Append(passed).Append("개 · 실패 ").Append(problems.Count).Append("개\n");
            for(int i = 0; i < problems.Count; ++i)
            {
                log.Append("  실패  ").Append(problems[i]).Append('\n');
            }
            return log.ToString();
        }

        private static ActionScriptErrors Compile(string[] lines, string system, out JObject entry)
        {
            var errors = new ActionScriptErrors();
            entry = ActionScriptReader.Compile(string.Join("\n", lines), "test", system, "test.js", errors);
            return errors;
        }

        private static void RunErrors(ref int passed, List<string> problems)
        {
            for(int i = 0; i < ErrorArray.Length; ++i)
            {
                var item = ErrorArray[i];
                var errors = Compile(item.TextArray, "Weapon", out _);
                var hit = -1;
                for(int k = 0; k < errors.AllList.Count; ++k)
                {
                    if (errors.AllList[k].Message.Contains(item.Expect))
                    {
                        hit = k;
                        break;
                    }
                }
                if (hit < 0)
                {
                    problems.Add(item.Name + " — 기대한 메시지가 없다 (" + item.Expect + ")\n      나온 것 : "
                        + (errors.Count == 0 ? "없음" : errors.Format().Trim()));
                    continue;
                }
                if (item.Line > 0 && errors.AllList[hit].Line != item.Line)
                {
                    problems.Add(item.Name + " — 줄번호가 다르다. 기대 " + item.Line + "줄, 실제 "
                        + errors.AllList[hit].Line + "줄");
                    continue;
                }
                passed++;
            }
        }

        private static readonly string[] TargetBaseArray =
        {
            "[action] Fire",
            "    [length] 1200",
            "    [fire] [visual] Shot [/fire]",
        };

        private static void RunConditions(ref int passed, List<string> problems)
        {
            var ok = new[]
            {
                new[] { "함선 내구", "    [to] Fire [when] [player] [hp] [less] 40%", "PlayerHpBelow(40) == true" },
                new[] { "반경 안의 적 수", "    [to] Fire [when] [enemy] [within] 900 [count] [more equal] 4",
                    "EnemiesInRange(900, 4) == true" },
                new[] { "무기 강화 단계", "    [to] Fire [when] [weapon] [level] [more equal] 3", "WeaponLevel(3) == true" },
                new[] { "조건 둘을 같이",
                    "    [to] Fire [when] [player] [hp] [less] 40% && [weapon] [level] [more equal] 3",
                    "PlayerHpBelow(40) == true && WeaponLevel(3) == true" },
            };
            for(int i = 0; i < ok.Length; ++i)
            {
                var lines = new List<string>(TargetBaseArray) { ok[i][1], "[/action]" };
                var errors = Compile(lines.ToArray(), "Weapon", out var entry);
                if (entry == null)
                {
                    problems.Add(ok[i][0] + " — 굽지 못했다 : " + errors.Format().Trim());
                    continue;
                }
                var got = (string)entry["transitions"][0]["branches"][0]["condition"];
                if (got != ok[i][2])
                {
                    problems.Add(ok[i][0] + "\n      기대 : " + ok[i][2] + "\n      실제 : " + got);
                    continue;
                }
                passed++;
            }

            var broken = new[]
            {
                new[] { "반경 값을 안 적었다", "    [to] Fire [when] [enemy] [within] [count] [more equal] 4",
                    "[within] 뒤에 값이 없다" },
                new[] { "없는 비교", "    [to] Fire [when] [weapon] [level] [less] 3", "이런 비교는 없다" },
            };
            for(int i = 0; i < broken.Length; ++i)
            {
                var lines = new List<string>(TargetBaseArray) { broken[i][1], "[/action]" };
                var errors = Compile(lines.ToArray(), "Weapon", out _);
                if (Has(errors, broken[i][2]) == false)
                {
                    problems.Add(broken[i][0] + " — 기대한 에러가 없다 (" + broken[i][2] + ")");
                    continue;
                }
                passed++;
            }
        }

        private static void RunLedger(ref int passed, List<string> problems)
        {
            var ledger = ActionLedger.Shared;

            var cases = new object[][]
            {
                new object[] { "move", "s", false, null, "scale sine spin spiral spring stage" },
                new object[] { "root", "", false, null, "action behavior initial" },
                new object[] { "stage", "", false, null, "at at distance keep heading then" },
                new object[] { "repeat", "e", false, null, "else else if every" },
                new object[] { "action", "f", false, null, "fire" },
                new object[] { "fire", "a", false, null, "aim lead aim line aim range angle offset angle step" },
                new object[] { "move", "", true, null, "envelope gravity homing linear noise orbit path random scale sine spin spiral spring stage turn waypoint" },
                new object[] { "action", "w", true, "to", "when" },
                new object[] { "action", "w", true, "at", "" },
            };
            for(int i = 0; i < cases.Length; ++i)
            {
                var got = string.Join(" ", Suggest(ledger, (string)cases[i][0], (string)cases[i][1],
                    (bool)cases[i][2], (string)cases[i][3]));
                if (got != (string)cases[i][4])
                {
                    problems.Add("자동완성 [" + cases[i][1] + " (scope " + cases[i][0] + ")"
                        + "\n      기대 : " + cases[i][4] + "\n      실제 : " + got);
                    continue;
                }
                passed++;
            }

            var internalOnly = new[] { "StageCleared" };
            var leaked = new List<string>();
            for(int i = 0; i < ledger.ConditionList.Count; ++i)
            {
                if (global::System.Array.IndexOf(internalOnly, ledger.ConditionList[i].CSharp) >= 0)
                {
                    leaked.Add(ledger.ConditionList[i].CSharp);
                }
            }
            if (ledger.ConditionList.Count == 3 && leaked.Count == 0)
            {
                passed++;
            }
            else
            {
                problems.Add("조건 노출이 어긋났다 — " + ledger.ConditionList.Count + "가지, 내부 유출 "
                    + string.Join(" ", leaked));
            }

            var stageInMove = ledger.Find("stage", "move");
            if (stageInMove != null && stageInMove.Misplaced == false)
            {
                passed++;
            }
            else
            {
                problems.Add("겹치는 이름이 어긋났다 — [stage] in move 가 이동 항으로 안 잡힌다");
            }

            var fireOrigin = ledger.Find("origin", "fire");
            var fireEnum = fireOrigin == null ? "" : string.Join(" ", fireOrigin.Tag.ArgArray[0].EnumArray);
            if (fireOrigin != null && fireOrigin.Misplaced == false && fireEnum == "Muzzle Rack Offscreen")
            {
                passed++;
            }
            else
            {
                problems.Add("fire 의 origin 이 무기 어휘로 안 잡힌다 — " + fireEnum);
            }
        }

        private static List<string> Suggest(ActionLedger ledger, string scope, string prefix,
            bool inArgument, string owner)
        {
            var names = new List<string>();
            var all = ledger.NameList;
            for(int i = 0; i < all.Count; ++i)
            {
                var name = all[i];
                var found = ledger.Find(name, scope);
                if (found == null)
                {
                    continue;
                }
                if (found.Tag.Kind == TagKind.Value)
                {
                    var scopes = found.Tag.InArray ?? new string[0];
                    if (inArgument && (global::System.Array.IndexOf(scopes, "@value") >= 0
                        || (owner != null && global::System.Array.IndexOf(scopes, owner) >= 0)))
                    {
                        names.Add(name);
                    }
                    continue;
                }
                if (found.Misplaced)
                {
                    continue;
                }
                names.Add(name);
            }
            var made = new List<string>();
            for(int i = 0; i < names.Count; ++i)
            {
                if (names[i].StartsWith(prefix))
                {
                    made.Add(names[i]);
                }
            }
            made.Sort(global::System.StringComparer.Ordinal);
            return made;
        }

        private static bool Has(ActionScriptErrors errors, string what)
        {
            for(int i = 0; i < errors.AllList.Count; ++i)
            {
                if (errors.AllList[i].Message.Contains(what))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
