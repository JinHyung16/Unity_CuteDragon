using Game.DataLoader;
using Game.Core;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class NewBadgeComponent : BaseComponent
    {
        [SerializeField] private RectTransform _root;

        [SerializeField] private Graphic _glow;

        private TweenHandle _pop;

        private TweenHandle _pulse;

        public void SetVisible(bool visible)
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            if (gameObject.activeSelf == visible)
            {
                return;
            }

            _pop?.Kill();
            _pulse?.Kill();
            gameObject.SetActive(visible);
            if (visible == false)
            {
                return;
            }

            _root.localScale = Vector3.zero;
            _pop = Tween.Scale(_root, 1f, unlockStyleData.BadgePopSeconds).SetEase(EaseType.OutBack);
            _pulse = Tween.Pulse(_glow, null, unlockStyleData.BadgePulseSeconds,
                unlockStyleData.BadgeGlowMinimumAlpha, unlockStyleData.BadgeGlowMaxAlpha, 1f, 1f);
        }
    }
}
