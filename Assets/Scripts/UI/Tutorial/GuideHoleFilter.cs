using UnityEngine;

namespace Game.UI
{
    public class GuideHoleFilter : MonoBehaviour, ICanvasRaycastFilter
    {
        public RectTransform Hole { get; set; }

        bool ICanvasRaycastFilter.IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            return Hole == null || RectTransformUtility.RectangleContainsScreenPoint(Hole, screenPoint, eventCamera) == false;
        }
    }
}
