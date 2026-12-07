using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class BagCellComponent : RewardCellComponent, IRecyclableItem
    {
        [SerializeField] private TextMeshProUGUI _name;

        public override void SetData(RewardIconEntry entry)
        {
            base.SetData(entry);
            _name.SetText(entry.Name);
        }
    }
}
