using System;
using System.Collections.Generic;

namespace Game.Condition
{
    public static class ConditionRegistry
    {
        private static readonly Dictionary<string, IConditionFunction> _keyFunctionDict =
            new Dictionary<string, IConditionFunction>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, IConditionNumber> _keyNumberDict =
            new Dictionary<string, IConditionNumber>(StringComparer.OrdinalIgnoreCase);

        public static int Count => _keyFunctionDict.Count;

        public static void Add(IConditionNumber number)
        {
            if (number == null || string.IsNullOrEmpty(number.Name))
            {
                return;
            }
            _keyNumberDict[number.Name] = number;
        }

        public static bool TryGetNumber(string name, out IConditionNumber number)
        {
            number = null;
            return string.IsNullOrEmpty(name) == false && _keyNumberDict.TryGetValue(name, out number);
        }

        public static void Add(IConditionFunction function)
        {
            if (function == null || string.IsNullOrEmpty(function.Name))
            {
                return;
            }
            _keyFunctionDict[function.Name] = function;
        }

        public static bool TryGet(string name, out IConditionFunction function)
        {
            function = null;
            return string.IsNullOrEmpty(name) == false && _keyFunctionDict.TryGetValue(name, out function);
        }
    }
}
