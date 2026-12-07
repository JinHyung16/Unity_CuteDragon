using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct ShopGachaEntry
    {
        public ShopGachaType GachaType;
        public string Name;
        public Sprite Art;
        public string PityText;
        public string FreeText;
        public string PullOneText;
        public string PullTenText;
        public string PullOneCost;
        public string PullTenCost;
        public Sprite CostIcon;
        public Color CostTint;
        public Sprite TenCostIcon;
        public Color TenCostTint;
        public bool Free;
        public bool Notice;
        public bool Locked;
        public string LockText;
        public bool HasLevel;
        public string LevelText;
        public float LevelGauge;
        public string NextText;
    }

    public class ShopGachaComponent : BaseComponent, IRecyclableItem
    {
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private Image _art;
        [SerializeField] private TextMeshProUGUI _pity;
        [SerializeField] private TextMeshProUGUI _free;
        [SerializeField] private CButton _pullOneButton;
        [SerializeField] private TextMeshProUGUI _pullOneLabel;
        [SerializeField] private GameObject _pullOneCostRow;
        [SerializeField] private GameObject _pullOneFreeFace;
        [SerializeField] private Image _pullOneCostIcon;
        [SerializeField] private TextMeshProUGUI _pullOneCost;
        [SerializeField] private CButton _pullTenButton;
        [SerializeField] private TextMeshProUGUI _pullTenLabel;
        [SerializeField] private Image _pullTenCostIcon;
        [SerializeField] private TextMeshProUGUI _pullTenCost;
        [SerializeField] private GameObject _lock;
        [SerializeField] private TextMeshProUGUI _lockText;
        [SerializeField] private CButton _ratesButton;
        [SerializeField] private GameObject _levelRoot;
        [SerializeField] private TextMeshProUGUI _level;
        [SerializeField] private Image _levelGauge;
        [SerializeField] private TextMeshProUGUI _next;
        [SerializeField] private RedDotComponent _freeRedDot;

        private ShopGachaEntry _entry;

        public ShopGachaType GachaType => _entry.GachaType;

        public RectTransform PullOneRect => (RectTransform)_pullOneButton.transform;

        public event Action<ShopGachaType, int, bool> OnPull;

        public event Action<ShopGachaType> OnRates;

        protected override void Awake()
        {
            base.Awake();
            _pullOneButton.onClick.AddListener(() => OnPull?.Invoke(_entry.GachaType, 1, _entry.Free));
            _pullTenButton.onClick.AddListener(() => OnPull?.Invoke(_entry.GachaType, 10, false));
            _ratesButton.onClick.AddListener(() => OnRates?.Invoke(_entry.GachaType));
        }

        public void SetData(ShopGachaEntry entry)
        {
            _entry = entry;
            _name.SetText(entry.Name);
            _art.sprite = entry.Art;
            _pity.SetText(entry.PityText);
            _free.SetText(entry.FreeText);
            _pullOneLabel.SetText(entry.PullOneText);
            _pullTenLabel.SetText(entry.PullTenText);
            _pullOneCostRow.SetActive(entry.Free == false);
            _pullOneFreeFace.SetActive(entry.Free);
            _pullOneCostIcon.sprite = entry.CostIcon;
            _pullOneCostIcon.color = entry.CostTint;
            _pullOneCost.SetText(entry.PullOneCost);
            _pullTenCostIcon.sprite = entry.TenCostIcon;
            _pullTenCostIcon.color = entry.TenCostTint;
            _pullTenCost.SetText(entry.PullTenCost);
            _lock.SetActive(entry.Locked);
            _lockText.SetText(entry.LockText);
            _pity.gameObject.SetActive(entry.Locked == false);
            _levelRoot.SetActive(entry.HasLevel && entry.Locked == false);
            _level.SetText(entry.LevelText);
            _levelGauge.fillAmount = entry.LevelGauge;
            _next.SetText(entry.NextText);
            _next.gameObject.SetActive(entry.Locked == false);
            _freeRedDot.SetVisible(entry.Notice && entry.Locked == false);
        }
    }
}
