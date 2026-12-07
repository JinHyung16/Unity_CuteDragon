using System.Collections.Generic;
using Game.Core;
using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class WaveTrackPanel : BasePanel, IUpdate
    {
        [SerializeField] private RectTransform _itemRoot;

        private readonly List<WaveTrackItemComponent> _itemList = new List<WaveTrackItemComponent>(8);

        private int _shownWave;

        private float _hideT;

        public void Open()
        {
            _shownWave = 0;
            _hideT = 0f;
            Clear();
            Hide();
        }

        public void Close()
        {
            Clear();
            Hide();
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            CombatHelper.GetWaveProgress(out var wave, out var total);
            if (wave > 0 && wave != _shownWave)
            {
                _shownWave = wave;
                Build(wave, total);
            }
            if (_hideT <= 0f)
            {
                return;
            }
            _hideT -= deltaTime;
            if (_hideT <= 0f)
            {
                Hide();
            }
        }

        private void Build(int wave, int total)
        {
            Clear();
            var config = GameRoot.Instance.StageConfigDataContainer.Data;
            for(int w = wave; w < wave + config.WaveTrackShowCount && w <= total; ++w)
            {
                var item = WaveTrackItemComponent.Auto.CreateForUI(_itemRoot);
                item.SetData(w, CombatHelper.GetWaveMark(w, true), w == wave);
                _itemList.Add(item);
            }
            _hideT = config.WaveTrackSeconds;
            Show();
        }

        private void Clear()
        {
            for(int i = 0; i < _itemList.Count; ++i)
            {
                _itemList[i].Release();
            }
            _itemList.Clear();
        }
    }
}
