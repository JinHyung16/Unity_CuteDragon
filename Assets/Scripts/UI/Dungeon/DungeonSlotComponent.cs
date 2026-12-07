using System;
using System.Collections.Generic;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class DungeonSlotComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<DungeonSlotComponent> Auto =
            PrefabAuto.Get<DungeonSlotComponent>("UI/Components/DungeonSlotComponent");

        [SerializeField] private Image _icon;

        [SerializeField] private TextMeshProUGUI _name;

        [SerializeField] private CButton _enterButton;

        [SerializeField] private RedDotComponent _redDot;

        [SerializeField] private TextMeshProUGUI _ticketCount;

        [SerializeField] private TextMeshProUGUI _reset;

        [SerializeField] private Image _bookmarkIcon;

        [SerializeField] private UIGradient _cardGradient;

        [SerializeField] private RectTransform _rewardRoot;

        [SerializeField] private GameObject _lock;

        [SerializeField] private TextMeshProUGUI _lockDescription;

        [SerializeField] private TextMeshProUGUI _step;

        [SerializeField] private RectTransform _rewardPanel;

        private DungeonType _dungeonType;

        private RewardCellType _rewardCellType;

        private List<ItemComponent> _rewardCompList = new List<ItemComponent>(4);

        public event Action<DungeonType> OnClicked;

        public DungeonType DungeonType => _dungeonType;

        public GameObject LockObject => _lock;

        public void SetData(DungeonData row)
        {
            _dungeonType = row.DungeonType;
            _redDot.SetVisible(NoticeHelper.DungeonRow(row));
            _rewardCellType = row.RewardCellType;
            _icon.sprite = DungeonHelper.Icon(row);
            _name.SetText(row.Name);
            _bookmarkIcon.sprite = DungeonHelper.BookmarkIcon(row.DungeonType);
            _cardGradient.SetColors(ColorHelper.Parse(row.CardColorLeft), ColorHelper.Parse(row.CardColorRight));
        }

        public void SetStep(string text)
        {
            _step.SetText(text);
        }

        public void SetTickets(int tickets, int max)
        {
            _ticketCount.SetText(tickets + "/" + max);
        }

        public void SetReset(TimeSpan remaining)
        {
            _reset.SetText(Localization.GetString(LocalKey.Dungeon_ResetIn, UIFormat.Clock(remaining)));
        }

        public void SetRewards(IReadOnlyList<DungeonRewardItem> rewards)
        {
            ReleaseRewards();

            var grid = _rewardRoot.GetComponent<GridLayoutGroup>();
            _rewardPanel.sizeDelta = new Vector2(rewards.Count * (grid.cellSize.x + grid.spacing.x) - grid.spacing.x + 24f, _rewardPanel.sizeDelta.y);
            for(int i = 0; i < rewards.Count; ++i)
            {
                var item = ItemComponent.Auto.CreateForUI(_rewardRoot);
                item.SetData(ItemDisplayType.IconAmount, rewards[i].Icon, amount: rewards[i].Amount);
                item.SetStyle(_rewardCellType.ToString());
                if (rewards[i].HasInfo)
                {
                    item.SetInfo(rewards[i].Info);
                }
                _rewardCompList.Add(item);
            }
        }

        public void SetRewardVisible(bool visible)
        {
            _rewardRoot.parent.gameObject.SetActive(visible);
        }

        public void SetLocked(bool locked, string description)
        {
            _lock.SetActive(locked);
            _lockDescription.SetText(description);
        }

        public void Release()
        {
            ReleaseRewards();
            Auto.Release(this);
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
            _dungeonType = DungeonType.None;
        }

        protected override void Awake()
        {
            base.Awake();
            _enterButton.onClick.AddListener(HandleClick);
        }

        private void ReleaseRewards()
        {
            for(int i = 0; i < _rewardCompList.Count; ++i)
            {
                _rewardCompList[i].Release();
            }
            _rewardCompList.Clear();
        }

        private void HandleClick()
        {
            OnClicked?.Invoke(_dungeonType);
        }
    }
}
