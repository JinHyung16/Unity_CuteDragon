using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Utility;

namespace Game.DataLoader
{
    public class ConstantDataContainer : ConstantDataDictionaryContainer
    {
        private readonly Dictionary<int, double> _idParsedDict = new Dictionary<int, double>(64);

        public string GetString(ConstantType key)
        {
            TryGet(key, out var data);
            if (data == null)
            {
                Log.Assert(false, $"[{Name}] '{key}' 행이 없다 — ConstantData 시트에 추가해야 한다");
            }
            return data.Value;
        }

        public int GetInt(ConstantType key)
        {
            return (int)Math.Round(GetDouble(key));
        }

        public float GetFloat(ConstantType key)
        {
            return (float)GetDouble(key);
        }

        public double GetDouble(ConstantType key)
        {
            if (_idParsedDict.TryGetValue((int)key, out var cached))
            {
                return cached;
            }
            var value = GetString(key);
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture,
                    out var parsed) == false)
            {
                Log.Assert(false, $"[{Name}] '{key}' 값 '{value}' 은 숫자가 아니다");
                return 0.0;
            }
            _idParsedDict[(int)key] = parsed;
            return parsed;
        }

        public override void Clear()
        {
            base.Clear();
            _idParsedDict.Clear();
        }

        protected override void MainCollectionConstructor(int count)
        {
            base.MainCollectionConstructor(count);
            _idParsedDict.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }

            var builder = StringBuilderPool.Get();
            foreach (ConstantType key in Enum.GetValues(typeof(ConstantType)))
            {
                if (ContainsKey(key) == false)
                {
                    builder.AppendLine($"'{key}' 행이 없다");
                }
            }

            var values = AllValueList;
            for(int i = 0; i < values.Count; ++i)
            {
                if (string.IsNullOrEmpty(values[i].Value))
                {
                    builder.AppendLine($"'{values[i].ConstantKey}' Value 가 비었다");
                }
            }

            errorMessage = StringBuilderPool.Restore(builder);
            return errorMessage.Length == 0;
        }
    }
}
