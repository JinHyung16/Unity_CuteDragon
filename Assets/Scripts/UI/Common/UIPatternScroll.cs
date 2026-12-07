using Game.Core;
using Game.DataLoader;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class UIPatternScroll : MonoBehaviour
    {
        [SerializeField] private RawImage _image;

        private void Awake()
        {
            Tween.Loop(Step).SetLink(this);
        }

        private void Step(float elapsed)
        {
            if (_image.isActiveAndEnabled == false)
            {
                return;
            }
            var uiPatternStyleData = GameRoot.Instance.UIPatternStyleDataContainer.Data;
            var tile = (double)uiPatternStyleData.TileSize;
            var offsetX = uiPatternStyleData.MoveSpeedX * (double)elapsed / tile % 1d;
            var offsetY = uiPatternStyleData.MoveSpeedY * (double)elapsed / tile % 1d;
            var rect = _image.rectTransform.rect;
            _image.uvRect = new Rect((float)-offsetX, (float)-offsetY, (float)(rect.width / tile), (float)(rect.height / tile));
        }
    }
}
