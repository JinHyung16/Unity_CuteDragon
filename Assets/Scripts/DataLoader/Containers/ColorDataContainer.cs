using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Game.DataLoader
{
    public class ColorDataContainer : ColorDataDictionaryContainer
    {
        private Dictionary<ColorType, Color32> _colorTypeColorDict;
        private Dictionary<ColorType, string> _colorTypeHexDict;

        public override void Clear()
        {
            _colorTypeColorDict?.Clear();
            _colorTypeHexDict?.Clear();
            base.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }

            var sb = new StringBuilder();
            var seen = new HashSet<ColorType>(_keyDict.Count);
            foreach (var data in _keyDict.Values)
            {
                if (seen.Add(data.ColorType) == false)
                {
                    sb.AppendLine($"ColorData({data.Id}), ColorType({data.ColorType}) 이 중복되었습니다.");
                }
                if (data.Color32Array == null || data.Color32Array.Length != 4)
                {
                    sb.AppendLine($"ColorData({data.Id}), Color32 는 r,g,b,a 네 값이어야 합니다.");
                    continue;
                }
                for(int i = 0; i < 4; ++i)
                {
                    if (data.Color32Array[i] < 0 || data.Color32Array[i] > 255)
                    {
                        sb.AppendLine($"ColorData({data.Id}), Color32[{i}]({data.Color32Array[i]}) 이 0~255 를 벗어났습니다.");
                    }
                }
            }
            foreach (ColorType type in Enum.GetValues(typeof(ColorType)))
            {
                if (seen.Contains(type) == false)
                {
                    sb.AppendLine($"ColorData, ColorType({type}) 행이 없습니다.");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _colorTypeColorDict = new Dictionary<ColorType, Color32>(count);
            _colorTypeHexDict = new Dictionary<ColorType, string>(count);
        }

        protected override void SubCollectionAdd(int key, ColorData value)
        {
            base.SubCollectionAdd(key, value);
            var channels = value.Color32Array;
            var color = new Color32(
                (byte)channels[0], (byte)channels[1], (byte)channels[2], (byte)channels[3]);
            _colorTypeColorDict[value.ColorType] = color;
            _colorTypeHexDict[value.ColorType] = "#" + ColorUtility.ToHtmlStringRGB(color).ToLowerInvariant();
        }

        public string GetHexByType(ColorType colorType)
        {
            _colorTypeHexDict.TryGetValue(colorType, out var value);
            return value;
        }

        public Color32 GetByType(ColorType colorType)
        {
            _colorTypeColorDict.TryGetValue(colorType, out var value);
            return value;
        }
    }
}
