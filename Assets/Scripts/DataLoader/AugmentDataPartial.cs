using Game.Core;
using Newtonsoft.Json;

namespace Game.DataLoader
{
    public partial class AugmentData
    {

        [JsonIgnore] public AugmentSkillData SkillRow => Row(GameRoot.Instance.AugmentSkillDataContainer);

        [JsonIgnore] public AugmentCardData CardRow => Row(GameRoot.Instance.AugmentCardDataContainer);

        [JsonIgnore] public int SkillId => SkillRow != null ? SkillRow.SkillId : 0;

        [JsonIgnore] public bool StartOwned => SkillRow != null && SkillRow.StartOwned;

        [JsonIgnore] public int FirstClearStageNumber => SkillRow != null ? SkillRow.FirstClearStageNumber : 0;

        [JsonIgnore] public string Name => CardRow?.Name;

        [JsonIgnore] public string Description => CardRow?.Description;

        [JsonIgnore] public string IconPath => CardRow?.IconPath;

        [JsonIgnore] public int ElpisId => CardRow != null ? CardRow.ElpisId : 0;

        [JsonIgnore] public SkillData Skill => SkillId != 0 ? GameRoot.Instance.SkillDataContainer.Get(SkillId) : null;

        [JsonIgnore] public string CardName => SkillId != 0 ? Skill.Name : Name;

        [JsonIgnore] public string CardDescription => SkillId != 0 ? Skill.Description : Description;

        [JsonIgnore] public string CardIconPath => SkillId != 0 ? Skill.IconPath : IconPath;

        [JsonIgnore] public ColorType CardColorType => SkillId != 0 ? Skill.ColorType : default;

        [JsonIgnore] public SkillGradeData SkillGrade => SkillId != 0
            ? GameRoot.Instance.SkillGradeDataContainer.Of(Skill.SkillGradeType)
            : null;

        private T Row<T>(DictionaryContainer<int, T> container) where T : class, IDataKey<int>, IData
        {
            return container.TryGet(Id, out var row) ? row : null;
        }
    }
}
