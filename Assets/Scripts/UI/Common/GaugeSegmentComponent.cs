using Game.UIFramework;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class GaugeSegmentComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<GaugeSegmentComponent> Auto =
            PrefabAuto.Get<GaugeSegmentComponent>("UI/Components/GaugeSegmentComponent");

        [SerializeField] private Image _bar;

        public void SetOn(bool on)
        {
            _bar.color = ColorHelper.Get(on ? ColorType.PublicGaugeOn : ColorType.PublicGaugeOff);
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
