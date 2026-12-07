using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct SkillComboEntry
    {
        public string Name;
        public Sprite PartnerIcon;
    }

    public class SkillComboLineComponent : BaseComponent
    {
        [SerializeField] private Image _partnerIcon;
        [SerializeField] private TextMeshProUGUI _name;

        public void SetData(SkillComboEntry entry)
        {
            _partnerIcon.sprite = entry.PartnerIcon;
            _name.text = entry.Name;
        }
    }
}
