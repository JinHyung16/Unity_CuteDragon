using Game.UIFramework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class BreakthroughSigilComponent : BaseComponent
    {
        [SerializeField] private Image _image;
        [SerializeField] private Sprite[] _spriteArray;
        [SerializeField] private Vector2[] _ringCenterArray;
        [SerializeField] private float _baseAlpha = 0.3f;

        public void SetCardTier(int index)
        {
            SetTier(Mathf.Max(0, index));
            var color = _image.color;
            color.a = index >= 0 ? 1f : _baseAlpha;
            _image.color = color;
        }

        public void SetTier(int index)
        {
            var shown = index >= 0 && _spriteArray.Length > 0;
            gameObject.SetActive(shown);
            if (shown == false)
            {
                return;
            }
            var tier = Mathf.Min(index, _spriteArray.Length - 1);
            _image.sprite = _spriteArray[tier];
            _image.rectTransform.anchoredPosition = -Vector2.Scale(_ringCenterArray[tier], RectTransform.rect.size);
        }
    }
}
