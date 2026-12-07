using System;
using Game.Utility;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.UI
{
    public class ItemInfoTap : MonoBehaviour, IPointerClickHandler
    {
        public static event Action<ItemType, int, Vector2> OnTapped;

        public static event Action<AugmentKindType, Vector2> OnSkillTapped;

        public static event Action<int, Vector2> OnCoreTapped;

        private static readonly Vector3[] Corners = new Vector3[4];

        [SerializeField, SearchableEnum(typeof(ItemType))] private string _itemType;

        [SerializeField] private bool _active = true;

        private int _subId;

        private AugmentKindType _skill;

        private int _coreId;

        private bool _below;

        private RectTransform _floor;

        public void SetBelow(RectTransform floor)
        {
            _below = true;
            _floor = floor;
        }

        public void Set(ItemType itemType, int subId = 0)
        {
            _below = false;
            _floor = null;
            _itemType = itemType.ToString();
            _subId = subId;
            _skill = AugmentKindType.None;
            _coreId = 0;
            _active = true;
        }

        public static void Attach(UnityEngine.UI.Graphic graphic, CurrencyType currencyType)
        {
            var tap = graphic.GetComponent<ItemInfoTap>();
            if (tap == null)
            {
                tap = graphic.gameObject.AddComponent<ItemInfoTap>();
            }
            tap.Set(ItemInfoHelper.Of(currencyType));
            graphic.raycastTarget = true;
        }

        public void SetSkill(AugmentKindType skill)
        {
            _below = false;
            _floor = null;
            _skill = skill;
            _coreId = 0;
            _active = skill != AugmentKindType.None;
        }

        public void SetCore(int coreId)
        {
            _below = false;
            _floor = null;
            _coreId = coreId;
            _skill = AugmentKindType.None;
            _active = coreId > 0;
        }

        public void Clear()
        {
            _active = false;
        }

        void IPointerClickHandler.OnPointerClick(PointerEventData eventData)
        {
            if (_active == false)
            {
                return;
            }
            ((RectTransform)transform).GetWorldCorners(Corners);
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var point = RectTransformUtility.WorldToScreenPoint(uiCamera, (Corners[1] + Corners[2]) * 0.5f);
            if (_below)
            {
                var bottom = RectTransformUtility.WorldToScreenPoint(uiCamera, (Corners[0] + Corners[3]) * 0.5f);
                var floorY = 0f;
                if (_floor != null)
                {
                    _floor.GetWorldCorners(Corners);
                    floorY = RectTransformUtility.WorldToScreenPoint(uiCamera, (Corners[1] + Corners[2]) * 0.5f).y;
                }
                TooltipPopup.NextHint = new TooltipPopup.PlaceHint { Below = true, FloorY = floorY, RectHeight = point.y - bottom.y };
                point = bottom;
            }
            if (_skill != AugmentKindType.None)
            {
                OnSkillTapped?.Invoke(_skill, point);
                return;
            }
            if (_coreId > 0)
            {
                OnCoreTapped?.Invoke(_coreId, point);
                return;
            }
            OnTapped?.Invoke(EnumParser<ItemType>.Parse(_itemType), _subId, point);
        }
    }
}
