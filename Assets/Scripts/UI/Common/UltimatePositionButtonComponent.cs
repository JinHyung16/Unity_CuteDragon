using Game.UIFramework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.UI
{
    public class UltimatePositionButtonComponent : BaseComponent, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Vector2 Anchor => RectTransform.anchorMin;

        public void Place(Vector2 anchor)
        {
            RectTransform.anchorMin = anchor;
            RectTransform.anchorMax = anchor;
            RectTransform.pivot = anchor;
        }

        void IBeginDragHandler.OnBeginDrag(PointerEventData eventData)
        {
            Drag(eventData);
        }

        void IDragHandler.OnDrag(PointerEventData eventData)
        {
            Drag(eventData);
        }

        void IEndDragHandler.OnEndDrag(PointerEventData eventData)
        {
            Drag(eventData);
        }

        private void Drag(PointerEventData eventData)
        {
            var parent = (RectTransform)RectTransform.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, eventData.pressEventCamera, out var local) == false)
            {
                return;
            }
            Place(Rect.PointToNormalized(parent.rect, local));
        }
    }
}
