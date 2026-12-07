using System;

namespace Game.Combat
{
    public sealed class SkillValues
    {
        public const float PercentScale = 100f;

        private static readonly int Size = CountTypes();

        private readonly float[] _valueArray = new float[Size];

        private readonly bool[] _haArray = new bool[Size];

        public void Clear()
        {
            Array.Clear(_valueArray, 0, Size);
            Array.Clear(_haArray, 0, Size);
        }

        public void CopyTo(SkillValues other)
        {
            Array.Copy(_valueArray, other._valueArray, Size);
            Array.Copy(_haArray, other._haArray, Size);
        }

        public bool Has(AugmentValueType valueType)
        {
            return _haArray[(int)valueType];
        }

        public float Get(AugmentValueType valueType)
        {
            return _valueArray[(int)valueType];
        }

        public float Or(AugmentValueType valueType, float missing)
        {
            var index = (int)valueType;
            return _haArray[index] ? _valueArray[index] : missing;
        }

        public static bool IsPercent(AugmentValueType valueType)
        {
            return valueType == AugmentValueType.Ratio || valueType == AugmentValueType.BurnRatio
                || valueType == AugmentValueType.BurstRatio;
        }

        public static float FromSheet(AugmentValueType valueType, float value)
        {
            return IsPercent(valueType) ? value / PercentScale : value;
        }

        public void Apply(AugmentValueType valueType, ValueOperationType operationType, float value)
        {
            value = FromSheet(valueType, value);
            var index = (int)valueType;
            var current = _haArray[index] ? _valueArray[index] : operationType == ValueOperationType.Multiply ? 1f : 0f;
            switch (operationType)
            {
                case ValueOperationType.Add:
                    current += value;
                    break;
                case ValueOperationType.Multiply:
                    current *= value;
                    break;
                default:
                    current = value;
                    break;
            }
            _valueArray[index] = current;
            _haArray[index] = true;
        }

        private static int CountTypes()
        {
            var max = 0;
            foreach (AugmentValueType valueType in Enum.GetValues(typeof(AugmentValueType)))
            {
                max = Math.Max(max, (int)valueType);
            }
            return max + 1;
        }
    }
}
