using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class ComboPanel : BasePanel, IUpdate
    {
        [SerializeField] private TextMeshProUGUI _comboTMP;
        [SerializeField] private GameObject _bestRoot;
        [SerializeField] private TextMeshProUGUI _bestTMP;

        private int _shown = -1;
        private int _bestShown = -1;
        private bool _recordShown;

        public void Open()
        {
            _shown = -1;
            _bestShown = -1;
            _comboTMP.SetText(string.Empty);
            _bestRoot.SetActive(false);
            Show();
        }

        public void Close()
        {
            _shown = -1;
            _bestShown = -1;
            Hide();
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            var combo = CombatHelper.GetCombo();
            var best = CombatHelper.GetMaxCombo();
            if (_shown != combo)
            {
                _shown = combo;
                _comboTMP.SetText(Localization.GetString(LocalKey.Combat_ComboValue, combo));
            }
            if (_bestRoot.activeSelf == false && combo < best)
            {
                _bestRoot.SetActive(true);
            }
            var record = combo >= best;
            if (_bestRoot.activeSelf == false || (_bestShown == best && _recordShown == record))
            {
                return;
            }
            _bestShown = best;
            _recordShown = record;
            _bestTMP.SetText(Localization.GetString(LocalKey.Combat_BestCombo, best));
            _bestTMP.color = ColorHelper.Get(record ? ColorType.Amber : ColorType.White);
        }
    }
}
