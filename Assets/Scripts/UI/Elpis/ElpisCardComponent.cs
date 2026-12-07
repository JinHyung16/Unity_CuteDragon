using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game.Utility;
using Game.Core;

namespace Game.UI
{
    public class ElpisCardComponent : BaseComponent, IRecyclableItem
        , IPointerDownHandler
        , IPointerUpHandler
        , IInitializePotentialDragHandler
        , IBeginDragHandler
        , IDragHandler
        , IEndDragHandler
    {
        [SerializeField] private CButton _button;
        [SerializeField] private Image _elpisArt;
        [SerializeField] private ElementIconComponent _elementIcon;
        [SerializeField] private TextMeshProUGUI _nameLabel;
        [SerializeField] private GradeStars _stars;
        [SerializeField] private GameObject _lockMark;
        [SerializeField] private GameObject _equipMark;
        [SerializeField] private UIMaterialList _artState;
        [SerializeField] private UIColorList _artColor;
        [SerializeField] private RedDotComponent _redDot;

        private int _id;
        private bool _pickable;
        private bool _pressing;
        private bool _picking;
        private TweenHandle _pickTimer;
        private Vector2 _pressPosition;
        private ScrollRect _scroll;

        public int Id => _id;

        public event Action<int> OnClicked;
        public event Action<ElpisCardComponent, Vector2> OnPickBegin;
        public event Action<ElpisCardComponent, Vector2> OnPickMove;
        public event Action<ElpisCardComponent, Vector2> OnPickEnd;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        public void SetData(int elpisId)
        {
            if (_picking == false)
            {
                CancelPick();
            }
            _id = elpisId;
            _elpisArt.sprite = ElpisHelper.UpperBodyIllustrationOf(_id);
            _elementIcon.Set(ElementHelper.ElpisElement(_id));
        }

        public void SetName(string displayName)
        {
            _nameLabel.text = displayName;
        }

        public void SetStars(int filled, int maxStars)
        {
            _stars.SetStars(filled, maxStars);
        }

        public void SetEquipped(bool equipped)
        {
            _equipMark.SetActive(equipped);
        }

        public void SetRedDot(bool shown)
        {
            _redDot.SetVisible(shown);
        }

        public void SetLocked(bool locked)
        {
            _lockMark.SetActive(locked);
            _artState.Set(locked ? "Locked" : "Owned");
            _artColor.Set(locked ? "Locked" : "Owned");
        }

        public void SetPickable(bool pickable)
        {
            _pickable = pickable;
        }

        protected override void OnDestroy()
        {
            CancelPick();
            base.OnDestroy();
        }

        private void HandlePickTimer()
        {
            if (_pressing && _picking == false && _pickable)
            {
                StartPick(_pressPosition);
            }
        }

        private void StartPick(Vector2 screenPoint)
        {
            var style = GameRoot.Instance.UITweenStyleDataContainer.Data;
            _picking = true;
            transform.localScale = Vector3.one * style.ElpisDragPickScale;
            OnPickBegin?.Invoke(this, screenPoint);
        }

        private void CancelPick()
        {
            _pickTimer?.Kill();
            _pickTimer = null;
            _pressing = false;
            if (_picking)
            {
                _picking = false;
                transform.localScale = Vector3.one;
                OnPickEnd?.Invoke(this, _pressPosition);
            }
        }

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            _pressing = true;
            _pressPosition = eventData.position;
            _pickTimer?.Kill();
            _pickTimer = Tween.Delay(GameRoot.Instance.UITweenStyleDataContainer.Data.ElpisDragPickSeconds, HandlePickTimer).SetLink(this);
        }

        void IPointerUpHandler.OnPointerUp(PointerEventData eventData)
        {
            _pressPosition = eventData.position;
            CancelPick();
        }

        void IInitializePotentialDragHandler.OnInitializePotentialDrag(PointerEventData eventData)
        {
            Scroll()?.OnInitializePotentialDrag(eventData);
        }

        void IBeginDragHandler.OnBeginDrag(PointerEventData eventData)
        {
            if (_picking)
            {
                return;
            }
            var style = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var delta = eventData.position - eventData.pressPosition;
            var angle = Mathf.Atan2(Mathf.Abs(delta.y), Mathf.Abs(delta.x)) * Mathf.Rad2Deg;
            if (_pressing && _pickable && angle <= style.ElpisDragHorizontalAngle)
            {
                StartPick(eventData.position);
                return;
            }
            _pressing = false;
            Scroll()?.OnBeginDrag(eventData);
        }

        void IDragHandler.OnDrag(PointerEventData eventData)
        {
            _pressPosition = eventData.position;
            if (_picking)
            {
                OnPickMove?.Invoke(this, eventData.position);
                return;
            }
            Scroll()?.OnDrag(eventData);
        }

        void IEndDragHandler.OnEndDrag(PointerEventData eventData)
        {
            _pressPosition = eventData.position;
            if (_picking)
            {
                CancelPick();
                return;
            }
            Scroll()?.OnEndDrag(eventData);
        }

        private ScrollRect Scroll()
        {
            if (_scroll == null)
            {
                _scroll = GetComponentInParent<ScrollRect>();
            }
            return _scroll;
        }

        private void HandleClick()
        {
            OnClicked?.Invoke(_id);
        }
    }
}
