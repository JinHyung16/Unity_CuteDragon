using System;
using System.Collections.Generic;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ShopPackageComponent : BaseComponent, IRecyclableItem
    {
        [SerializeField] private CButton _button;
        [SerializeField] private Image _art;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private GameObject _benefitRibbon;
        [SerializeField] private TextMeshProUGUI _benefit;
        [SerializeField] private RectTransform _rewardRoot;
        [SerializeField] private Image _priceIcon;
        [SerializeField] private ItemInfoTap _priceTap;
        [SerializeField] private TextMeshProUGUI _priceLabel;
        [SerializeField] private TextMeshProUGUI _limit;

        private List<ShopRewardComponent> _rewardList = new List<ShopRewardComponent>(6);
        private int _id;

        public event Action<int> OnClicked;

        public int Id => _id;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        public void SetData(ShopPackageEntry entry)
        {
            _id = entry.Id;
            SetArt(entry.Art);
            SetTitle(entry.Title);
            SetBenefit(entry.BenefitText);
            SetRewards(entry.RewardList);
            SetPrice(entry);
            SetLimit(entry.LimitText);
        }

        public void ClearRewards()
        {
            for(int i = 0; i < _rewardList.Count; ++i)
            {
                ShopRewardComponent.Auto.Release(_rewardList[i]);
            }
            _rewardList.Clear();
        }

        private void SetArt(Sprite sprite)
        {
            _art.sprite = sprite;
        }

        private void SetTitle(string text)
        {
            _title.SetText(text);
        }

        private void SetBenefit(string text)
        {
            _benefit.SetText(text);
            _benefitRibbon.SetActive(string.IsNullOrEmpty(text) == false);
        }

        private void SetPrice(ShopPackageEntry entry)
        {
            _priceLabel.SetText(entry.PriceText);
            _priceLabel.color = entry.PriceTextColor;
            _priceIcon.sprite = entry.PriceIcon;
            _priceIcon.color = entry.PriceIconTint;
            _priceIcon.gameObject.SetActive(entry.ShowPriceIcon);
            _priceTap.Set(ItemInfoHelper.Of(entry.PriceCurrency));
            _button.interactable = true;
            _button.SetLooksDisabled(entry.Affordable == false);
        }

        private void SetLimit(string text)
        {
            _limit.SetText(text);
            _limit.gameObject.SetActive(string.IsNullOrEmpty(text) == false);
        }

        private void SetRewards(IReadOnlyList<ShopRewardEntry> rewards)
        {
            ClearRewards();
            if (rewards == null)
            {
                return;
            }

            for(int i = 0; i < rewards.Count; ++i)
            {
                var reward = ShopRewardComponent.Auto.CreateForUI(_rewardRoot);
                if (reward == null)
                {
                    continue;
                }
                reward.SetData(rewards[i]);
                _rewardList.Add(reward);
            }

            var needed = _rewardList.Count > 0 ? (_rewardList.Count - 1) * _rewardRoot.GetComponent<HorizontalLayoutGroup>().spacing : 0f;
            for(int i = 0; i < _rewardList.Count; ++i)
            {
                needed += ((RectTransform)_rewardList[i].transform).rect.width;
            }
            var scale = needed > _rewardRoot.rect.width && needed > 0f ? _rewardRoot.rect.width / needed : 1f;
            _rewardRoot.localScale = new Vector3(scale, scale, 1f);
        }

        private void HandleClick()
        {
            OnClicked?.Invoke(_id);
        }
    }
}
