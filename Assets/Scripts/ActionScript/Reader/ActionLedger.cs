using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.ActionScript
{
    public class ActionLedger
    {
        public const double RadPerDeg = Math.PI / 180.0;

        public class Found
        {
            public ActionTag Tag;
            public bool Misplaced;
            public string[] AllowedArray;
        }

        public class FoundSuffix
        {
            public ActionTag Tag;
            public string Suffix;
        }

        private static ActionLedger _shared;

        private Dictionary<string, List<ActionTag>> _nameDict = new Dictionary<string, List<ActionTag>>();
        private Dictionary<string, string[]> _keyAliaseDict = new Dictionary<string, string[]>();
        private Dictionary<string, TagSubject> _keySubjectDict = new Dictionary<string, TagSubject>();
        private Dictionary<string, TagProperty> _keyPropertyDict = new Dictionary<string, TagProperty>();
        private Dictionary<string, TagProperty> _keySubjectModifierDict = new Dictionary<string, TagProperty>();
        private Dictionary<string, TagComparator> _keyComparatorDict = new Dictionary<string, TagComparator>();
        private List<TagComparison> _conditionList = new List<TagComparison>();
        private TagRules _rules = new TagRules();
        private string _comment = "#";

        public static ActionLedger Shared
        {
            get
            {
                if (_shared == null)
                {
                    _shared = Build();
                }
                return _shared;
            }
        }

        public string Comment => _comment;

        public TagRules Rules => _rules;

        public IReadOnlyDictionary<string, TagSubject> KeySubjectDict => _keySubjectDict;

        public IReadOnlyDictionary<string, TagProperty> KeyPropertyDict => _keyPropertyDict;

        public IReadOnlyDictionary<string, TagProperty> KeySubjectModifierDict => _keySubjectModifierDict;

        public IReadOnlyDictionary<string, TagComparator> KeyComparatorDict => _keyComparatorDict;

        public IReadOnlyList<TagComparison> ConditionList => _conditionList;

        public List<string> NameList
        {
            get
            {
                var made = new List<string>(_nameDict.Keys);
                made.Sort(StringComparer.Ordinal);
                return made;
            }
        }

        public static ActionLedger Build()
        {
            var ledger = new ActionLedger();
            for(int i = 0; i < TagRegistry.CategoryOrderArray.Length; ++i)
            {
                var list = TagRegistry.Build(TagRegistry.CategoryOrderArray[i]);
                if (string.IsNullOrEmpty(list.Comment) == false)
                {
                    ledger._comment = list.Comment;
                }
                foreach (var pair in list.KeyScopeAliaseDict)
                {
                    ledger._keyAliaseDict[pair.Key] = pair.Value;
                }
                if (list.Rules != null)
                {
                    ledger._rules = list.Rules;
                }
                for(int j = 0; j < list.TagList.Count; ++j)
                {
                    var tag = list.TagList[j];
                    if (ledger._nameDict.TryGetValue(tag.Name, out var bucket) == false)
                    {
                        bucket = new List<ActionTag>(2);
                        ledger._nameDict.Add(tag.Name, bucket);
                    }
                    bucket.Add(tag);
                }
                for(int j = 0; j < list.SubjectList.Count; ++j)
                {
                    ledger._keySubjectDict[list.SubjectList[j].Name] = list.SubjectList[j];
                }
                for(int j = 0; j < list.PropertyList.Count; ++j)
                {
                    ledger._keyPropertyDict[list.PropertyList[j].Name] = list.PropertyList[j];
                }
                for(int j = 0; j < list.SubjectModifierList.Count; ++j)
                {
                    ledger._keySubjectModifierDict[list.SubjectModifierList[j].Name] = list.SubjectModifierList[j];
                }
                for(int j = 0; j < list.ComparatorList.Count; ++j)
                {
                    ledger._keyComparatorDict[list.ComparatorList[j].Name] = list.ComparatorList[j];
                }
                ledger._conditionList.AddRange(list.ComparisonList);
            }
            return ledger;
        }

        private string[] Expand(string[] list)
        {
            if (list == null)
            {
                return new string[0];
            }
            var out_ = new List<string>(list.Length + 4);
            for(int i = 0; i < list.Length; ++i)
            {
                if (_keyAliaseDict.TryGetValue(list[i], out var wider))
                {
                    out_.AddRange(wider);
                    continue;
                }
                out_.Add(list[i]);
            }
            return out_.ToArray();
        }

        public Found Find(string name, string scope)
        {
            if (_nameDict.TryGetValue(name, out var list) == false)
            {
                return null;
            }
            for(int i = 0; i < list.Count; ++i)
            {
                var scopes = Expand(list[i].InArray);
                if (Array.IndexOf(scopes, scope) >= 0 || Array.IndexOf(scopes, "*") >= 0)
                {
                    return new Found { Tag = list[i] };
                }
            }
            for(int i = 0; i < list.Count; ++i)
            {
                if (Array.IndexOf(Expand(list[i].InArray), "@value") >= 0)
                {
                    return new Found { Tag = list[i] };
                }
            }
            return new Found { Tag = list[0], Misplaced = true, AllowedArray = Expand(list[0].InArray) };
        }

        public FoundSuffix FindSuffix(string name, string scope)
        {
            var words = name.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            for(int take = words.Length - 1; take >= 1; --take)
            {
                var head = string.Join(" ", words, 0, take);
                var found = Find(head, scope);
                if (found == null || found.Misplaced)
                {
                    continue;
                }
                if (found.Tag.Suffix != "free")
                {
                    continue;
                }
                return new FoundSuffix
                {
                    Tag = found.Tag,
                    Suffix = string.Join(" ", words, take, words.Length - take),
                };
            }
            return null;
        }

        public List<string> AllowedNames(string scope)
        {
            var out_ = new List<string>();
            foreach (var pair in _nameDict)
            {
                for(int i = 0; i < pair.Value.Count; ++i)
                {
                    var scopes = Expand(pair.Value[i].InArray);
                    if (Array.IndexOf(scopes, scope) >= 0 || Array.IndexOf(scopes, "*") >= 0)
                    {
                        out_.Add(pair.Value[i].Name);
                        break;
                    }
                }
            }
            out_.Sort(StringComparer.Ordinal);
            return out_;
        }

        public TagComparison MatchCondition(string subject, string modifier, string property, string op)
        {
            for(int i = 0; i < _conditionList.Count; ++i)
            {
                var item = _conditionList[i];
                if (item.Subject != subject || item.Property != property)
                {
                    continue;
                }
                if ((item.Modifier ?? null) != (modifier ?? null))
                {
                    continue;
                }
                if (item.Op != op)
                {
                    continue;
                }
                return item;
            }
            return null;
        }

        public string ComparatorName(string op)
        {
            foreach (var pair in _keyComparatorDict)
            {
                if (pair.Value.Op == op)
                {
                    return pair.Value.Name;
                }
            }
            return op;
        }

        public List<string> ComparisonsFor(string subject, string property)
        {
            var out_ = new List<string>();
            for(int i = 0; i < _conditionList.Count; ++i)
            {
                var item = _conditionList[i];
                if (item.Subject != subject)
                {
                    continue;
                }
                if (property != null && item.Property != property)
                {
                    continue;
                }
                var mod = string.IsNullOrEmpty(item.Modifier) ? "" : " [" + item.Modifier + "] 값";
                out_.Add("[" + item.Subject + "]" + mod + " [" + item.Property + "] ["
                    + ComparatorName(item.Op) + "] 값");
            }
            return out_;
        }

        public string PlannedSubjectList()
        {
            return string.Join(" · ", _keySubjectDict.Where(p => p.Value.Planned == false).Select(p => p.Key));
        }

        public string ComparatorList()
        {
            return string.Join(" ", _keyComparatorDict.Keys.Select(n => "[" + n + "]"));
        }

        public static double Convert(double value, string unit)
        {
            if (unit == "ms")
            {
                return value / 1000.0;
            }
            if (unit == "deg" || unit == "deg/s")
            {
                return value * RadPerDeg;
            }
            return value;
        }
    }
}
