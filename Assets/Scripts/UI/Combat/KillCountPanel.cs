using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class KillCountPanel : BasePanel, IUpdate
    {
        [SerializeField] private TextMeshProUGUI _countTMP;

        private int _shown = -1;

        public void Open()
        {
            _shown = -1;
            _countTMP.SetText(string.Empty);
            Show();
        }

        public void Close()
        {
            _shown = -1;
            Hide();
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            var kills = CombatHelper.GetKills();
            if (_shown == kills)
            {
                return;
            }
            _shown = kills;
            _countTMP.SetText(Format.Compact(kills));
        }
    }
}
