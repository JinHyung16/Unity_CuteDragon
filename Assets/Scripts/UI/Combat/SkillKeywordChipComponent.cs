using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public struct KeywordChip
    {
        public string Text;
        public bool Held;
        public int Count;
    }

    public class SkillKeywordChipComponent : BaseComponent
    {
        private const string HELD = "Held";
        private const string NORMAL = "Normal";

        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private UIColorList _state;

        public void SetData(KeywordChip chip)
        {
            _label.text = chip.Count > 0 ? chip.Text + " x" + chip.Count : chip.Text;
            _state.Set(chip.Held ? HELD : NORMAL);
        }
    }
}
