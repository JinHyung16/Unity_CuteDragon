using UnityEngine;

namespace Game.UI
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        [SerializeField] private RectTransform _rectTF;

        private void Awake()
        {
            SafeAreaHelper.ApplySafeArea(_rectTF, SafeAreaHelper.ApplySideType.Vertical);
        }
    }
}