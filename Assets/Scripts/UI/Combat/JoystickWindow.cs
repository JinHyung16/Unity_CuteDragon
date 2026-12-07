using Game.UIFramework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.RenderGraphModule;

namespace Game.UI
{
    public class JoystickWindow : BaseWindow, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public static readonly WindowKey<JoystickWindow> Key = new WindowKey<JoystickWindow>("UI/Windows/JoystickWindow");
        
        private const int InvalidPointer = int.MinValue;
        
        [SerializeField] private RectTransform _pad;
        [SerializeField] private RectTransform _stick;
        [SerializeField] private RectTransform _knob;

        private int _pointerId = InvalidPointer;

        private Vector2 _origin;

        private Vector2 _lastScreen;

        private Vector2 _drag;

        private bool _tapped;

        private Vector2 _tapScreen;

        public bool IsActive { get; private set; }
        public float Magnitude { get; private set; }
        public Vector2 Direction { get; private set; }

        public void Open()
        {
            OpenInternal();
        }

        public Vector2 ConsumeDrag()
        {
            var drag = _drag;
            _drag = Vector2.zero;
            return drag;
        }

        public bool ConsumeTap(out Vector2 screen)
        {
            screen = _tapScreen;
            var tapped = _tapped;
            _tapped = false;
            return tapped;
        }

        public void ResetStick()
        {
            _drag = Vector2.zero;
            IsActive = false;
            Direction = Vector2.zero;
            Magnitude = 0f;
            _pointerId = InvalidPointer;

            _stick.gameObject.SetActive(false);
            _knob.anchoredPosition = Vector2.zero;
        }

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            if (IsActive)
            {
                return;
            }
            if (TryGetLocal(eventData, out var local) == false)
            {
                return;
            }

            _pointerId = eventData.pointerId;
            _origin = local;
            _lastScreen = eventData.position;
            _drag = Vector2.zero;
            _tapped = true;
            _tapScreen = eventData.position;
            IsActive = true;
            Direction = Vector2.zero;
            Magnitude = 0f;
        }

        void IDragHandler.OnDrag(PointerEventData eventData)
        {
            var blockDrag = IsActive == false || eventData.pointerId != _pointerId;
            if (blockDrag)
                return;
            
            _drag += eventData.position - _lastScreen;
            _lastScreen = eventData.position;
        }

        void IPointerUpHandler.OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId)
            {
                return;
            }
            ResetStick();
        }

        protected override void Awake()
        {
            base.Awake();
            ResetStick();
        }

        protected override void OnClose()
        {
            ResetStick();
        }

        private bool TryGetLocal(PointerEventData eventData, out Vector2 local)
        {
            local = Vector2.zero;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _pad, eventData.position, eventData.pressEventCamera, out local);
        }
    }
}
