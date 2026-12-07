using System;
using System.Collections.Generic;
using System.Reflection;

namespace Game.ActionScript
{
    public static class TagRegistry
    {
        public static readonly string[] CategoryOrderArray = { "common", "move", "weapon" };

        private static List<TagDefinition> _tagList;
        private static List<TagCategoryHead> _headList;
        private static List<ConditionDefinition> _conditionList;

        public static TagCategoryHead HeadOf(string category)
        {
            Load();
            for(int i = 0; i < _headList.Count; ++i)
            {
                if (_headList[i].Name == category)
                {
                    return _headList[i];
                }
            }
            return null;
        }

        public static List<TagDefinition> TagsOf(string category)
        {
            Load();
            var hit = new List<TagDefinition>();
            for(int i = 0; i < _tagList.Count; ++i)
            {
                if (_tagList[i].Category == category)
                {
                    hit.Add(_tagList[i]);
                }
            }
            return hit;
        }

        public static ActionTagList Build(string category)
        {
            var head = HeadOf(category);
            var list = new ActionTagList(category);
            if (head != null)
            {
                list.Note = head.Note;
                list.Rules = head.Rules;
                list.Comment = head.Comment;
                list.Indent = head.Indent;
                Fill(list.KeyUnitDict, head.UnitArray);
                Fill(list.KeyScopeAliaseDict, head.ScopeAliaseArray);
                Add(list.SubjectList, head.SubjectArray);
                Add(list.PropertyList, head.PropertyArray);
                Add(list.SubjectModifierList, head.SubjectModifierArray);
                Add(list.ComparatorList, head.ComparatorArray);
            }
            foreach (var tag in TagsOf(category))
            {
                list.Add(tag.Build());
            }
            foreach (var condition in ConditionsOf(category))
            {
                list.ComparisonList.Add(condition.Build());
            }
            return list;
        }

        public static List<ConditionDefinition> ConditionsOf(string category)
        {
            Load();
            var hit = new List<ConditionDefinition>();
            for(int i = 0; i < _conditionList.Count; ++i)
            {
                if (_conditionList[i].Category == category)
                {
                    hit.Add(_conditionList[i]);
                }
            }
            return hit;
        }

        private static void Fill<T>(Dictionary<string, T> target, KeyValuePair<string, T>[] items)
        {
            for(int i = 0; items != null && i < items.Length; ++i)
            {
                target[items[i].Key] = items[i].Value;
            }
        }

        private static void Add<T>(List<T> target, T[] items)
        {
            for(int i = 0; items != null && i < items.Length; ++i)
            {
                target.Add(items[i]);
            }
        }

        private static void Load()
        {
            if (_tagList != null)
            {
                return;
            }
            _tagList = new List<TagDefinition>();
            _headList = new List<TagCategoryHead>();
            _conditionList = new List<ConditionDefinition>();

            foreach (var type in ConcreteTypes())
            {
                if (typeof(TagDefinition).IsAssignableFrom(type))
                {
                    _tagList.Add((TagDefinition)Activator.CreateInstance(type));
                    continue;
                }
                if (typeof(TagCategoryHead).IsAssignableFrom(type))
                {
                    _headList.Add((TagCategoryHead)Activator.CreateInstance(type));
                    continue;
                }
                if (typeof(ConditionDefinition).IsAssignableFrom(type))
                {
                    _conditionList.Add((ConditionDefinition)Activator.CreateInstance(type));
                }
            }

            _tagList.Sort(CompareTags);
            _headList.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            _conditionList.Sort(CompareConditions);
        }

        private static int CompareConditions(ConditionDefinition a, ConditionDefinition b)
        {
            var byCategory = string.CompareOrdinal(a.Category, b.Category);
            if (byCategory != 0)
            {
                return byCategory;
            }
            if (a.Order != b.Order)
            {
                return a.Order - b.Order;
            }
            return string.CompareOrdinal(a.CSharp, b.CSharp);
        }

        private static int CompareTags(TagDefinition a, TagDefinition b)
        {
            var byCategory = string.CompareOrdinal(a.Category, b.Category);
            if (byCategory != 0)
            {
                return byCategory;
            }
            if (a.Order != b.Order)
            {
                return a.Order - b.Order;
            }
            return string.CompareOrdinal(a.Name, b.Name);
        }

        private static List<Type> ConcreteTypes()
        {
            var found = new List<Type>();
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException error)
                {
                    types = error.Types;
                }
                if (types == null)
                {
                    continue;
                }
                foreach (var type in types)
                {
                    if (type == null || type.IsAbstract || type.IsGenericTypeDefinition)
                    {
                        continue;
                    }
                    if (typeof(TagDefinition).IsAssignableFrom(type)
                        || typeof(TagCategoryHead).IsAssignableFrom(type)
                        || typeof(ConditionDefinition).IsAssignableFrom(type))
                    {
                        found.Add(type);
                    }
                }
            }
            return found;
        }
    }
}
