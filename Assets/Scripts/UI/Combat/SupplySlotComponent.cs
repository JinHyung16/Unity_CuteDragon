using Game.UIFramework;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class SupplySlotComponent : BaseComponent
    {
        private const float PickScale = 1.14f;

        private const float PulseAmount = 0.05f;

        private const float PulseSpeed = 7f;

        [SerializeField] private Image _icon;

        [SerializeField] private GameObject _glow;

        [SerializeField] private GameObject _pick;

        private TweenHandle _pulse;

        public void SetData(Sprite icon)
        {
            _icon.sprite = icon;
            _glow.SetActive(false);
            _pick.SetActive(false);
            _pulse?.Kill();
            _pulse = null;
            transform.localScale = Vector3.one;
        }

        public void SetLit(bool lit)
        {
            _glow.SetActive(lit);
        }

        public void SetPicked()
        {
            _glow.SetActive(true);
            _pick.SetActive(true);
            _pulse?.Kill();
            _pulse = Tween.Loop(elapsed =>
            {
                var pulse = Mathf.Sin(elapsed * PulseSpeed) * PulseAmount;
                transform.localScale = Vector3.one * (PickScale + pulse);
            }).SetLink(this);
        }

    }
}
