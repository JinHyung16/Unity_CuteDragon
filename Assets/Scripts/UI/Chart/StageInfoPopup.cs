using System;
using System.Collections.Generic;
using Game.System;
using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class StageInfoPopup : BaseWindow
    {
        public static readonly WindowKey<StageInfoPopup> Key = new WindowKey<StageInfoPopup>("UI/Popup/StageInfoPopup");

        [SerializeField] private CButton _closeButton;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private CButton _sortieButton;
        [SerializeField] private MonsterPreviewPanel _preview;
        [SerializeField] private SkillRecommendPanel _recommend;
        [SerializeField] private RectTransform _dropRoot;
        [SerializeField] private FormationComponent _formation;
        [SerializeField] private CButton _powerButton;
        [SerializeField] private TextMeshProUGUI _powerLabel;

        private readonly List<CurrencyType> _dropList = new List<CurrencyType>(4);
        private readonly List<ItemComponent> _dropItemList = new List<ItemComponent>(4);

        public event Action OnSortieClicked;

        public event Action OnFormationClicked;

        public event Action<Vector2> OnPowerClicked;

        private int _stage;

        public void Open(int stage)
        {
            _stage = stage;
            OpenInternal(null, () =>
            {
                _title.SetText(StageLabel.Of(_stage));
                _recommend.SetStage(_stage);
                _preview.SetStage(_stage);
                SetDrops();
                _formation.Refresh(0);
                _powerLabel.SetText(Localization.GetString(LocalKey.Formation_Power, CombatPowerHelper.Text(CombatPowerHelper.Current())));
            });
        }

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            _sortieButton.onClick.AddListener(() => OnSortieClicked?.Invoke());
            _formation.OnSlotClicked += _ => OnFormationClicked?.Invoke();
            _powerButton.onClick.AddListener(() => OnPowerClicked?.Invoke(
                RectTransformUtility.WorldToScreenPoint(null, _powerButton.transform.position)));
        }

        protected override void OnClose()
        {
            _preview.Clear();
            _recommend.Clear();
            ReleaseDrops();
            base.OnClose();
        }

        private void SetDrops()
        {
            ReleaseDrops();
            StageInfoHelper.BuildDrops(_stage, _dropList);
            for(int i = 0; i < _dropList.Count; ++i)
            {
                var item = ItemComponent.IconAuto.CreateForUI(_dropRoot);
                item.SetData(ItemDisplayType.Icon, CurrencyHelper.GetIcon(_dropList[i]));
                item.SetInfo(ItemInfoHelper.Of(_dropList[i]));
                item.SetStyle(ItemComponent.DarkStyleKey);
                _dropItemList.Add(item);
            }
        }

        private void ReleaseDrops()
        {
            for(int i = 0; i < _dropItemList.Count; ++i)
            {
                _dropItemList[i].Release();
            }
            _dropItemList.Clear();
        }
    }
}
