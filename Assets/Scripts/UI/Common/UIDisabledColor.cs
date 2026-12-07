using System.Collections.Generic;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class UIDisabledColor
    {
        private readonly List<Graphic> _targetList = new List<Graphic>();

        private readonly List<Color> _originList = new List<Color>();

        private readonly List<UIGradient> _gradientList = new List<UIGradient>();

        private readonly List<UIGradient> _offGradientList = new List<UIGradient>();

        private bool _applied;

        public void Set(GameObject root, bool disabled, IReadOnlyList<Graphic> plates)
        {
            if (disabled == _applied)
            {
                return;
            }
            _applied = disabled;

            if (disabled == false)
            {
                Restore();
                return;
            }

            Capture(root);
            var background = ColorHelper.Get(ColorType.PublicDisabledBackground);
            var text = ColorHelper.Get(ColorType.PublicDisabledText);
            for(int i = 0; i < _targetList.Count; ++i)
            {
                var color = IsPlate(plates, _targetList[i]) ? background : text;
                _targetList[i].color = new Color(color.r, color.g, color.b, _originList[i].a);
            }
        }

        private static bool IsPlate(IReadOnlyList<Graphic> plates, Graphic target)
        {
            for(int i = 0; i < plates.Count; ++i)
            {
                if (plates[i] == target)
                {
                    return true;
                }
            }
            return false;
        }

        private void Capture(GameObject root)
        {
            _targetList.Clear();
            _originList.Clear();

            root.GetComponentsInChildren(true, _targetList);
            for(int i = 0; i < _targetList.Count; ++i)
            {
                _originList.Add(_targetList[i].color);
            }

            root.GetComponentsInChildren(true, _gradientList);
            for(int i = 0; i < _gradientList.Count; ++i)
            {
                if (_gradientList[i].enabled == false)
                {
                    continue;
                }
                _gradientList[i].enabled = false;
                _offGradientList.Add(_gradientList[i]);
            }
            _gradientList.Clear();
        }

        private void Restore()
        {
            for(int i = 0; i < _targetList.Count; ++i)
            {
                if (_targetList[i] == null)
                {
                    continue;
                }
                _targetList[i].color = _originList[i];
            }
            _targetList.Clear();
            _originList.Clear();

            for(int i = 0; i < _offGradientList.Count; ++i)
            {
                if (_offGradientList[i] != null)
                {
                    _offGradientList[i].enabled = true;
                }
            }
            _offGradientList.Clear();
        }
    }
}
