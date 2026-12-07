using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class SupplyCardComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<SupplyCardComponent> Auto =
            PrefabAuto.Get<SupplyCardComponent>("UI/Components/SupplyCardComponent");

        [SerializeField] private RectTransform _body;

        [SerializeField] private CanvasGroup _bodyGroup;

        [SerializeField] private Image _gradeBG;

        [SerializeField] private Image _icon;

        [SerializeField] private TextMeshProUGUI _name;

        [SerializeField] private GameObject _stageBand;

        [SerializeField] private StagePipsComponent _stage;

        [SerializeField] private TextMeshProUGUI _description;

        [SerializeField] private GameObject _newBadge;

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            Tween.Kill(_body);
            Land();
        }

        public void SetData(AugmentCardEntry entry)
        {
            var style = GameRoot.Instance.AugmentCardStyleDataContainer.Data;
            _name.text = entry.Name;
            _description.text = entry.Description;
            _stageBand.SetActive(entry.MaxStage > 1);
            _stage.SetType(PipsType.BreakthroughPip);
            if (entry.SkillStage)
            {
                _stage.SetTier(entry.Stage, entry.MaxStage, style.CardStageFilledColor, style.CardStageEmptyColor);
            }
            else
            {
                _stage.SetStage(entry.Stage, entry.MaxStage, style);
            }
            _newBadge.SetActive(entry.IsNew);
            _icon.sprite = entry.Icon;
            _gradeBG.color = entry.FrameColor;
            Land();
        }

        public void Drop()
        {
            var supplyStyleData = GameRoot.Instance.SupplyStyleDataContainer.Data;
            _body.localScale = new Vector3(supplyStyleData.CardPopScale, supplyStyleData.CardPopScale, 1f);
            _bodyGroup.alpha = 0f;
            Tween.Scale(_body, 1f, supplyStyleData.CardPopSeconds)
                .SetEase(EaseType.OutBack)
                .SetLink(_body);
            Tween.Play(supplyStyleData.CardFadeSeconds, t => _bodyGroup.alpha = t)
                .SetLink(_body);
        }

        private void Land()
        {
            _body.anchoredPosition = Vector2.zero;
            _body.localScale = Vector3.one;
            _bodyGroup.alpha = 1f;
        }
    }
}
