using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class RecruitRateRowComponent : BaseComponent, IRecyclableItem
    {
        [SerializeField] private TextMeshProUGUI _nameLabel;
        [SerializeField] private TextMeshProUGUI _percentLabel;

        public void SetData(RecruitRateEntry entry)
        {
            _nameLabel.SetText(entry.Name);
            _percentLabel.SetText(entry.PercentText);
        }
    }
}
