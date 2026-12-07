using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class WaveTrackItemComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<WaveTrackItemComponent> Auto =
            PrefabAuto.Get<WaveTrackItemComponent>("UI/Components/WaveTrackItemComponent");

        [SerializeField] private TextMeshProUGUI _number;

        [SerializeField] private UIEnableController _mark;

        [SerializeField] private UIEnableController _state;

        public void SetData(int wave, WaveMarkType markType, bool current)
        {
            _number.SetText(wave.ToString());
            _mark.Set(markType.ToString());
            _state.Set(current ? "Current" : "Normal");
        }

        public void Release()
        {
            Auto.Release(this);
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
        }
    }
}
