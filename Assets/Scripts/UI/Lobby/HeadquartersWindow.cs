using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class HeadquartersWindow : BaseWindow, ICurrencyBarOwner, ILobbyMenuWindow, IWindowUpdate
    {
        public static readonly WindowKey<HeadquartersWindow> Key = new WindowKey<HeadquartersWindow>("UI/Windows/HeadquartersWindow");

        public interface IListener
        {
            void OnClickHeadquartersCollection();
            void OnClickHeadquartersLocked(SystemUnlockType unlockType);
            void OnClickHeadquartersProduction(HeadquartersProductionData row);
        }


        [SerializeField] private List<CurrencyType> _currencyTypeList = new List<CurrencyType>();
        [SerializeField] private CButton _collectionButton;
        [SerializeField] private GameObject _collectionLock;
        [SerializeField] private RedDotComponent _collectionRedDot;
        [SerializeField] private List<HeadquartersBuildingComponent> _productionList = new List<HeadquartersBuildingComponent>();

        private IListener _listener;
        private float _tick;

        LobbyMenuType ILobbyMenuWindow.MenuType => LobbyMenuType.Headquarters;

        IReadOnlyList<CurrencyType> ICurrencyBarOwner.CurrencyTypeList => _currencyTypeList;

        protected override void Awake()
        {
            base.Awake();
            _collectionButton.onClick.AddListener(() => Click(SystemUnlockType.MonsterCollection, () => _listener?.OnClickHeadquartersCollection()));
            for(int i = 0; i < _productionList.Count; ++i)
            {
                _productionList[i].OnClicked += row => _listener?.OnClickHeadquartersProduction(row);
            }
        }

        public RectTransform CollectionRect => (RectTransform)_collectionButton.transform;

        public RectTransform BuildingRect(SystemUnlockType unlockType)
        {
            for(int i = 0; i < _productionList.Count; ++i)
            {
                if (_productionList[i].Row != null && _productionList[i].Row.SystemUnlockType == unlockType)
                {
                    return (RectTransform)_productionList[i].transform;
                }
            }
            return null;
        }

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, Refresh);
        }

        protected override void OnClose()
        {
            for(int i = 0; i < _productionList.Count; ++i)
            {
                _productionList[i].Stop();
            }
            _listener = null;
            base.OnClose();
        }

        public void Refresh()
        {
            _collectionLock.SetActive(SystemUnlockHelper.IsUnlocked(SystemUnlockType.MonsterCollection) == false);
            _collectionRedDot.SetVisible(NoticeHelper.MonsterCollection());
            var rows = GameRoot.Instance.HeadquartersProductionDataContainer.AllValueList;
            for(int i = 0; i < _productionList.Count; ++i)
            {
                _productionList[i].SetData(rows[i]);
            }
        }

        void IWindowUpdate.OnUpdate(float deltaTime)
        {
            _tick += deltaTime;
            if (_tick < 1f)
            {
                return;
            }
            _tick = 0f;
            for(int i = 0; i < _productionList.Count; ++i)
            {
                _productionList[i].Refresh();
            }
        }

        void IWindowUpdate.OnFixedUpdate(float fixedDeltaTime)
        {
        }

        private void Click(SystemUnlockType unlockType, global::System.Action open)
        {
            if (SystemUnlockHelper.IsUnlocked(unlockType) == false)
            {
                _listener?.OnClickHeadquartersLocked(unlockType);
                return;
            }
            open();
        }
    }
}
