using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class RewardCellComponent : BaseComponent
    {
        public static readonly PrefabAuto<RewardCellComponent> Auto =
            PrefabAuto.Get<RewardCellComponent>("UI/Components/RewardCellComponent");

        public static readonly PrefabAuto<RewardCellComponent> SmallAuto =
            PrefabAuto.Get<RewardCellComponent>("UI/Components/RewardSmallCellComponent");

        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _amount;
        [SerializeField] private ItemInfoTap _tap;
        [SerializeField] private Image _frame;
        [SerializeField] private GameObject _shardMark;

        public RectTransform IconRect => _icon.rectTransform;

        public virtual void SetData(RewardIconEntry entry)
        {
            _icon.sprite = entry.Icon;
            _amount.SetText(Format.Compact(entry.Amount));
            _shardMark.SetActive(entry.Skill != AugmentKindType.None);
            RewardHelper.Apply(entry, _tap);
        }

        public void HideShardMark()
        {
            _shardMark.SetActive(false);
        }

        public void SetTooltipBelow(RectTransform floor)
        {
            _tap.SetBelow(floor);
        }

        public void SetFrameColor(Color color)
        {
            _frame.color = color;
        }

        public void SetAmount(double amount)
        {
            _amount.SetText(Format.Compact(amount));
        }

        public void SetAmount(string text)
        {
            _amount.SetText(text);
        }
    }
}
