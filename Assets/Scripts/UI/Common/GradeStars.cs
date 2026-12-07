using Game.UIFramework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class GradeStars : BaseComponent
    {
        [SerializeField] private Image[] _starArray;
        [SerializeField] private Sprite _filledSprite;
        [SerializeField] private Sprite _emptySprite;
        [SerializeField] private bool _tinted;
        [SerializeField] private Color _filledColor = Color.white;
        [SerializeField] private Color _emptyColor = Color.white;

        public int Capacity => _starArray.Length;

        public void SetStars(int filled, int max = -1)
        {
            var visible = max < 0 ? _starArray.Length : Mathf.Min(max, _starArray.Length);
            for(int i = 0; i < _starArray.Length; ++i)
            {
                var star = _starArray[i];
                if (star == null)
                {
                    continue;
                }

                var used = i < visible;
                star.gameObject.SetActive(used);
                if (used)
                {
                    star.sprite = i < filled ? _filledSprite : _emptySprite;
                    if (_tinted)
                    {
                        star.color = i < filled ? _filledColor : _emptyColor;
                    }
                }
            }
        }
    }
}
