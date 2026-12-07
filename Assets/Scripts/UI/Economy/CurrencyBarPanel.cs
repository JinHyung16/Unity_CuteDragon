using Game.Core;
using System.Collections.Generic;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public class CurrencyBarPanel : BasePanel
    {
        public interface IListener
        {
            void OnClickPlus(CurrencyType currencyType);
        }
        
        public static readonly PrefabAuto<CurrencyBarPanel> PrefabAuto = new PrefabAuto<CurrencyBarPanel>("UI/Panel/CurrencyBarPanel");
        [SerializeField] private Transform _itemRoot;

        private Dictionary<CurrencyType, CurrencyComponent> _currencyTypeItemDict =
            new Dictionary<CurrencyType, CurrencyComponent>();

        private List<CurrencyType> _requestedTypeList = new List<CurrencyType>(5);

        private readonly Dictionary<CurrencyType, double> _currencyTypeHeldDict = new Dictionary<CurrencyType, double>();

        private IListener _listener;

        public void Open(IListener listener)
        {
            _listener = listener;
            Show();
        }

        public void Close()
        {
            _listener = null;
            Hide();
        }

        public void Open(IReadOnlyList<CurrencyType> currencyTypes)
        {
            if (HasItems() && IsSameRequest(currencyTypes))
            {
                ApplyAmounts();
                return;
            }

            _requestedTypeList.Clear();
            if (currencyTypes != null)
            {
                for(int i = 0; i < currencyTypes.Count; ++i)
                {
                    _requestedTypeList.Add(currencyTypes[i]);
                }
            }
            Rebuild();
        }

        private bool IsSameRequest(IReadOnlyList<CurrencyType> currencyTypes)
        {
            var count = currencyTypes.COUNTREADONLY();
            if (count != _requestedTypeList.Count)
            {
                return false;
            }

            for(int i = 0; i < count; ++i)
            {
                if (currencyTypes[i] != _requestedTypeList[i])
                {
                    return false;
                }
            }
            return true;
        }

        private void Rebuild()
        {
            SetCurrencies(CurrencyHelper.InRequestedOrder(_requestedTypeList));
            ApplyAmounts();
        }

        private void SetCurrencies(IReadOnlyList<CurrencyData> rows)
        {
            Clear();

            if (rows == null)
            {
                return;
            }

            var root = _itemRoot;
            for(int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                if (row == null || _currencyTypeItemDict.ContainsKey(row.CurrencyType))
                {
                    continue;
                }

                var item = CurrencyComponent.Auto.CreateForUI(root);
                if (item == null)
                {
                    continue;
                }

                item.SetData(row.CurrencyType);
                item.OnPlusClicked += HandlePlusClicked;
                _currencyTypeItemDict[row.CurrencyType] = item;
            }
        }

        public override void Refresh()
        {
            if (HasItems() == false)
            {
                Rebuild();
                return;
            }
            ApplyAmounts();
        }

        private void ApplyAmounts()
        {
            foreach (var pair in _currencyTypeItemDict)
            {
                _currencyTypeHeldDict.TryGetValue(pair.Key, out var held);
                pair.Value.SetAmount(global::System.Math.Max(0d, CurrencyHelper.GetAmount(pair.Key) - held));
            }
        }

        public void Hold(CurrencyType currencyType, double amount)
        {
            if (_currencyTypeItemDict.ContainsKey(currencyType) == false)
            {
                return;
            }
            _currencyTypeHeldDict.TryGetValue(currencyType, out var held);
            _currencyTypeHeldDict[currencyType] = held + amount;
            ApplyAmounts();
        }

        public void Release(CurrencyType currencyType, double amount)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            if (_currencyTypeItemDict.TryGetValue(currencyType, out var item) == false)
            {
                return;
            }
            _currencyTypeHeldDict.TryGetValue(currencyType, out var held);
            _currencyTypeHeldDict[currencyType] = global::System.Math.Max(0d, held - amount);
            ApplyAmounts();
            var rect = (RectTransform)item.transform;
            Tween.Kill(rect);
            rect.localScale = Vector3.one;
            Tween.Scale(rect, uiTweenStyleData.CurrencyBarPulseScale, uiTweenStyleData.CurrencyBarPulseSeconds)
                .SetOnComplete(() => Tween.Scale(rect, 1f, uiTweenStyleData.CurrencyBarPulseSeconds));
        }

        public void ReleaseAll()
        {
            _currencyTypeHeldDict.Clear();
            ApplyAmounts();
        }

        public RectTransform SlotOf(CurrencyType currencyType)
        {
            return _currencyTypeItemDict.TryGetValue(currencyType, out var item) ? (RectTransform)item.transform : null;
        }

        public bool HasItems()
        {
            return _currencyTypeItemDict.Count > 0;
        }

        private void HandlePlusClicked(CurrencyType currencyType)
        {
            _listener?.OnClickPlus(currencyType);
        }

        protected override void OnDestroy()
        {
            _currencyTypeItemDict.Clear();
            _requestedTypeList.Clear();
            base.OnDestroy();
        }

        private void Clear()
        {
            foreach (var pair in _currencyTypeItemDict)
            {
                pair.Value.OnPlusClicked -= HandlePlusClicked;
                CurrencyComponent.Auto.Release(pair.Value);
            }
            _currencyTypeItemDict.Clear();
        }
    }
}
