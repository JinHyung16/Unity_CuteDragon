using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public class StagePipsComponent : BaseComponent
    {
        [SerializeField, SearchableEnum(typeof(PipsType))] private string _pipsType = nameof(PipsType.BreakthroughPip);

        private readonly List<PipsComponent> _pipList = new List<PipsComponent>(8);

        private int _lastFilled = -1;

        private void OnDisable()
        {
            _lastFilled = -1;
        }

        public void SetStage(int stage, int maxStage, AugmentCardStyleData style)
        {
            if (maxStage <= 0)
            {
                Clear();
                return;
            }
            
            Fill(maxStage);
            
            for(int i = 0; i < maxStage; ++i)
            {
                var isOn = i < stage;
                _pipList[i].SetData(isOn, isOn ? style.StageFilledColor : style.StageEmptyColor);
            }
        }
        
        public void SetTier(int filled, int count, Color filledColor, Color emptyColor)
        {
            var previous = _pipList.Count == count ? _lastFilled : -1;
            Fill(count);
            var style = GameRoot.Instance.UITweenStyleDataContainer.Data;
            for(int i = 0; i < count; ++i)
            {
                var on = i < filled;
                _pipList[i].SetData(on, on ? filledColor : emptyColor);
                if (on && previous >= 0 && i >= previous && style.PipFlipSeconds > 0f)
                {
                    _pipList[i].Flip((i - previous) * style.PipFlipStaggerSeconds, style.PipFlipSeconds, filledColor);
                }
            }
            _lastFilled = filled;
        }

        public void Blink(int index, float cycleSeconds)
        {
            for(int i = 0; i < _pipList.Count; ++i)
            {
                _pipList[i].SetBlink(i == index ? cycleSeconds : 0f);
            }
        }

        public void SetGrown(int count)
        {
            Fill(count);
            for(int i = 0; i < count; ++i)
            {
                _pipList[i].SetGrown();
            }
        }

        public void SetType(PipsType pipsType)
        {
            if (EnumParser<PipsType>.Parse(_pipsType) == pipsType)
            {
                return;
            }
            Clear();
            _pipsType = pipsType.ToString();
        }

        public void Clear()
        {
            Fill(0);
        }
        
        private void Fill(int count)
        {
            while (_pipList.Count > count)
            {
                PipsComponent.Auto.Release(_pipList[_pipList.Count - 1]);
                _pipList.RemoveAt(_pipList.Count - 1);
            }
            
            while (_pipList.Count < count)
            {
                var pip = PipsComponent.Auto.CreateForUI(CachedTransform);
                pip.SetType(EnumParser<PipsType>.Parse(_pipsType));
                _pipList.Add(pip);
            }
        }
    }
}
