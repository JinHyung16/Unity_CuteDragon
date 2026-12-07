using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct StageRewardCellEntry
    {
        public Sprite Icon;
        public string Amount;
        public bool Claimed;
        public bool HasInfo;
        public ItemType Info;
    }

    public class StageRewardCellComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<StageRewardCellComponent> Auto =
            PrefabAuto.Get<StageRewardCellComponent>("UI/Components/StageRewardCellComponent");

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
        }

        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _amount;
        [SerializeField] private GameObject _claimed;
        [SerializeField] private ItemInfoTap _tap;

        public void SetData(StageRewardCellEntry entry)
        {
            _icon.sprite = entry.Icon;
            _amount.text = entry.Amount;
            _claimed.SetActive(entry.Claimed);
            if (entry.HasInfo)
            {
                _tap.Set(entry.Info);
            }
            else
            {
                _tap.Clear();
            }
        }
    }
}
