using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ElpisSummaryComponent : BaseComponent
    {
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _level;
        [SerializeField] private GradeStars _stars;
        [SerializeField] private ElementIconComponent _elementIcon;
        [SerializeField] private TextMeshProUGUI _powerCaption;
        [SerializeField] private TextMeshProUGUI _powerValue;
        [SerializeField] private TextMeshProUGUI _attack;
        [SerializeField] private TextMeshProUGUI _health;
        [SerializeField] private TextMeshProUGUI _ultimate;

        public void SetData(ElpisData elpis)
        {
            _name.SetText(elpis.Name);
            _level.SetText(Localization.GetString(LocalKey.Elpis_Level, ElpisHelper.GetLevel(elpis.Id), ElpisHelper.GetLevelCap(elpis.Id)));
            _stars.SetStars(ElpisHelper.GetStars(elpis.Id), ElpisHelper.GetMaxStars());
            _elementIcon.Set(ElementHelper.ElpisElement(elpis.Id));
            _powerCaption.SetText(Localization.GetString(LocalKey.Elpis_SoloPower, CombatPowerHelper.Text(GameManager.Instance.StatMgr.CombatPowerOf(elpis))));
            _powerValue.SetText(string.Empty);
            _attack.SetText(ElpisHelper.AttackText(elpis));
            _health.SetText(ElpisHelper.HealthText(elpis));
            _ultimate.SetText(elpis.UltimateName);
        }
    }
}
