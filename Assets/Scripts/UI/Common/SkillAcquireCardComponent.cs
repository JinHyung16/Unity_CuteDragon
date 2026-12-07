using Game.Core;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class SkillAcquireCardComponent : BaseComponent
    {
        public static readonly PrefabAuto<SkillAcquireCardComponent> Auto =
            PrefabAuto.Get<SkillAcquireCardComponent>("UI/Components/SkillAcquireCardComponent");

        private const float PaperTint = 0.2f;

        [SerializeField] private Image _bg;
        [SerializeField] private Image _band;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private SkillKeywordChipComponent[] _chips;

        public void SetData(AugmentKindType kind)
        {
            var data = GameRoot.Instance.AugmentDataContainer.Get(kind);
            var grade = SkillCardHelper.GradeColor(kind);
            _icon.sprite = SkillCardHelper.Icon(kind);
            _name.SetText(data.CardName);
            _band.color = grade;
            _bg.color = Color.Lerp(Color.white, grade, PaperTint);
            var rows = data.Skill != null ? GameRoot.Instance.SkillKeywordDataContainer.OfSkill(data.Skill.Id) : null;
            for(int i = 0; i < _chips.Length; ++i)
            {
                var shown = rows != null && i < rows.Count;
                _chips[i].gameObject.SetActive(shown);
                if (shown)
                {
                    _chips[i].SetData(new KeywordChip { Text = rows[i].Keyword });
                }
            }
        }
    }
}
