using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.UI
{
    public class ElpisCinemaCardComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<ElpisCinemaCardComponent> Auto =
            PrefabAuto.Get<ElpisCinemaCardComponent>("UI/Components/ElpisCinemaCardComponent");

        [SerializeField] private Image _frontBg;

        [SerializeField] private Image _front;
        [FormerlySerializedAs("_flipPivot")]
        [SerializeField] private RectTransform _pivot;
        [SerializeField] private GameObject _badgeRoot;
        [SerializeField] private CostLabelComponent _badge;
        [SerializeField] private Image _frame;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private GameObject _guaranteedRoot;
        [SerializeField] private UIColorList _faceColors;

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            Tween.Kill(this);
        }

        public void SetFrontTint(Color tint)
        {
            _front.color = tint;
        }

        public void SetData(Sprite front, CostText badge, Color badgeColor, bool card)
        {
            _front.sprite = front;
            _badge.Set(badge);
            _badge.SetColor(badgeColor);
            _badgeRoot.SetActive(string.IsNullOrEmpty(badge.Format) == false);
            _frontBg.enabled = card;
            _frame.enabled = card;
            _faceColors.Set(card ? "Card" : "Item");
            Tween.Kill(this);
            _pivot.localScale = Vector3.zero;
        }

        public void SetDetail(string name, Color frameColor, bool guaranteed)
        {
            _name.text = name;
            _frame.color = frameColor;
            _guaranteedRoot.SetActive(guaranteed);
        }

        public void Show(bool animate)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            Tween.Kill(this);
            if (animate == false)
            {
                _pivot.localScale = Vector3.one;
                return;
            }
            Tween.Play(uiTweenStyleData.ElpisCinemaCardPopSeconds, t =>
                {
                    var scale = Mathf.LerpUnclamped(uiTweenStyleData.ElpisCinemaCardPopStartScale, 1f, t);
                    _pivot.localScale = new Vector3(scale, scale, 1f);
                })
                .SetEase(EaseType.OutBack)
                .SetLink(this)
                .SetOnComplete(() => _pivot.localScale = Vector3.one);
        }
    }
}
