using Game.DataLoader;
using Game.Core;
using System;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using Game.World;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class PlayerHealthPanel : BasePanel, IUpdate
    {
        [SerializeField] private HealthBarPositionType _position;
        [SerializeField] private GameObject _body;
        [SerializeField] private SlicedFilledImage _trail;
        [SerializeField] private SlicedFilledImage _fill;
        [SerializeField] private SlicedFilledImage _overheal;
        [SerializeField] private TextMeshProUGUI _number;

        private readonly HealthTrail _trailHp = new HealthTrail();
        private double _numberHp = -1d;

        public void Open()
        {
            _trailHp.Reset();
            _numberHp = -1d;
            _body.SetActive(false);
            Show();
        }

        public void Close()
        {
            Hide();
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            var combatHealthBarStyleData = GameRoot.Instance.CombatHealthBarStyleDataContainer.Data;
            var player = CombatHelper.GetShownPlayer();
            var shown = player != null && SettingsHelper.GetHealthBarPosition() == _position;
            if (_body.activeSelf != shown)
            {
                _body.SetActive(shown);
            }
            if (shown == false)
            {
                _trailHp.Reset();
                return;
            }

            var trail = _trailHp.Update(player.Hp, player.MaxHp, deltaTime, combatHealthBarStyleData);
            _fill.fillAmount = Mathf.Clamp01(player.Hp / player.MaxHp);
            _trail.fillAmount = Mathf.Clamp01(trail / player.MaxHp);
            _overheal.fillAmount = Mathf.Clamp01(player.Overheal / player.MaxHp);

            var hp = Math.Ceiling((double)player.Hp + player.Overheal);
            if (_numberHp == hp)
                return; 
            
            _numberHp = hp; 
            _number.SetText(Format.Compact(hp));
        }
    }
}
