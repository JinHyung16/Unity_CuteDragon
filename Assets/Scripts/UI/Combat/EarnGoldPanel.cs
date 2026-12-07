using Game.UIFramework;
using TMPro;
using UnityEngine;
using Game.Utility;

namespace Game.UI
{
    public class EarnGoldPanel : BasePanel, IUpdate
    {
        [SerializeField] private TextMeshProUGUI _goldTMP;

        private string _goldCache;

        public void Open()
        {
            _goldCache = null;
            _goldTMP.SetText(string.Empty);
            Show();
        }

        public void Close()
        {
            _goldCache = null;
            Hide();
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            var label = Format.Compact(CombatHelper.GetGoldRun());
            if (_goldCache == label)
            {
                return;
            }
            _goldCache = label;
            _goldTMP.SetText(label);
        }
    }
}
