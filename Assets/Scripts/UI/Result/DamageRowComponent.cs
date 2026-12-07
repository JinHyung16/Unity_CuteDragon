using Game.DataLoader;
using Game.Core;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct DamageRowEntry
    {
        public string Name;
        public string Value;
        public Sprite Icon;
        public float Ratio;
        public bool SkillStage;
        public int Stage;
        public int MaxStage;
        public int Tier;
    }

    public class DamageRowComponent : BaseComponent, IRecyclableItem
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _value;
        [SerializeField] private BreakthroughSigilComponent _sigil;
        [SerializeField] private Image _ratio;
        [SerializeField] private GameObject _separator;

        public void SetData(DamageRowEntry entry)
        {
            _icon.gameObject.SetActive(entry.Icon != null);
            _icon.sprite = entry.Icon;
            _name.text = entry.Name;
            _value.text = entry.Value;
            _ratio.fillAmount = entry.Ratio;
            _sigil.SetTier(entry.SkillStage ? AugmentHelper.SigilIndex(entry.Tier, AugmentHelper.IsGrown(entry.Tier)) : -1);
        }

        public void SetSeparatorVisible(bool visible)
        {
            _separator.SetActive(visible);
        }
    }
}
