using System.Collections.Generic;
using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class StageRewardPopup : BaseWindow, ILanguageRefresh
    {
        public static readonly WindowKey<StageRewardPopup> Key = new WindowKey<StageRewardPopup>("UI/Popup/StageRewardPopup");

        public interface IListener
        {
            void OnClaimStageReward(int key);
        }

        private const int SideCount = 1;

        [SerializeField] private RectTransform _nodeRoot;
        [SerializeField] private RectTransform _cellRoot;
        [SerializeField] private CButton _closeButton;
        [SerializeField] private CButton _claimButton;
        [SerializeField] private TextMeshProUGUI _claimAfter;
        [SerializeField] private GameObject _claimed;

        private readonly List<StageRewardNodeEntry> _nodeList = new List<StageRewardNodeEntry>(64);
        private readonly List<StageRewardCellEntry> _cellList = new List<StageRewardCellEntry>(4);
        private readonly List<StageRewardNodeComponent> _nodeViewList = new List<StageRewardNodeComponent>(5);
        private readonly List<StageRewardCellComponent> _cellViewList = new List<StageRewardCellComponent>(4);
        private IListener _listener;
        private int _center;

        public RectTransform ClaimRect => (RectTransform)_claimButton.transform;

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            _claimButton.onClick.AddListener(HandleClaim);
        }

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, Init);
        }

        protected override void OnClose()
        {
            ReleaseViews();
            _listener = null;
            base.OnClose();
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Show();
        }

        public void Refresh()
        {
            StageRewardHelper.BuildNodes(_nodeList);
            _center = StageRewardHelper.OpeningCenter(_nodeList);
            Show();
        }

        private void Init()
        {
            StageRewardHelper.BuildNodes(_nodeList);
            _center = StageRewardHelper.OpeningCenter(_nodeList);
            Show();
        }

        private void Show()
        {
            ReleaseViews();
            for(int offset = -SideCount; offset <= SideCount; ++offset)
            {
                var index = _center + offset;
                if ((index < 0 || index >= _nodeList.Count) && _nodeList.Count <= 2)
                {
                    continue;
                }
                var view = StageRewardNodeComponent.Auto.CreateForUI(_nodeRoot);
                if (index < 0 || index >= _nodeList.Count)
                {
                    view.SetEmpty();
                    _nodeViewList.Add(view);
                    continue;
                }
                view.SetData(_nodeList[index], offset == 0);
                _nodeViewList.Add(view);
            }
            var node = _nodeList[_center];
            StageRewardHelper.BuildRewards(node, _cellList);
            for(int i = 0; i < _cellList.Count; ++i)
            {
                var cell = StageRewardCellComponent.Auto.CreateForUI(_cellRoot);
                cell.SetData(_cellList[i]);
                _cellViewList.Add(cell);
            }
            _claimButton.gameObject.SetActive(node.State == StageRewardNodeStateType.Pending);
            _claimAfter.gameObject.SetActive(node.State == StageRewardNodeStateType.Locked);
            _claimAfter.SetText(StageRewardHelper.ClaimAfterText(node));
            _claimed.SetActive(node.State == StageRewardNodeStateType.Claimed);
        }

        private void HandleClaim()
        {
            _listener?.OnClaimStageReward(_nodeList[_center].Key);
        }

        private void ReleaseViews()
        {
            for(int i = 0; i < _nodeViewList.Count; ++i)
            {
                StageRewardNodeComponent.Auto.Release(_nodeViewList[i]);
            }
            _nodeViewList.Clear();
            for(int i = 0; i < _cellViewList.Count; ++i)
            {
                StageRewardCellComponent.Auto.Release(_cellViewList[i]);
            }
            _cellViewList.Clear();
        }
    }
}
