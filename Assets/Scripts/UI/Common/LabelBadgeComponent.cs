using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class LabelBadgeComponent : BaseComponent
    {
        [SerializeField] private Image _frame;

        [SerializeField] private TextMeshProUGUI _label;

        public void SetLabel(string text, Color color)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            _label.SetText(text);
            _label.color = color;
            _frame.color = new Color(color.r, color.g, color.b, uiTweenStyleData.LabelBadgeFrameAlpha);

            _label.ForceMeshUpdate();
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)CachedTransform);
        }
    }
}
