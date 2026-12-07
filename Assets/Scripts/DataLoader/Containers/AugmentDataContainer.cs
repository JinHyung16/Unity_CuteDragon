using System.Collections.Generic;
using System.Text;
using Game.Core;
using Game.Utility;

namespace Game.DataLoader
{
    public class AugmentDataContainer : AugmentDataDictionaryContainer
    {
        private Dictionary<AugmentKindType, AugmentData> _kindTypeDict = new Dictionary<AugmentKindType, AugmentData>();

        private Dictionary<int, AugmentData> _skillDict = new Dictionary<int, AugmentData>();

        public override bool Validate(out string errorMessage)
        {
            var sb = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                sb.AppendLine(baseError);
            }

            var kindTypeSet = new HashSet<AugmentKindType>(EnumParser<AugmentKindType>.Count);
            var skills = GameRoot.Instance.SkillDataContainer;
            var values = AllValueList;
            for(int i = 0; i < values.Count; ++i)
            {
                var augmentData = values[i];
                if (augmentData.MaxStage < 1)
                {
                    sb.AppendLine($"{augmentData.AugmentKindType} 의 MaxStage 가 {augmentData.MaxStage} 다");
                }
                
                var pointsSkill = augmentData.AugmentType == AugmentType.Skill;
                if (pointsSkill && skills.ContainsKey(augmentData.SkillId) == false)
                {
                    sb.AppendLine($"{augmentData.AugmentKindType} 의 SkillId {augmentData.SkillId} 가 스킬 표에 없다");
                }
                if (pointsSkill == false && augmentData.SkillId != 0)
                {
                    sb.AppendLine($"{augmentData.AugmentKindType} 는 {augmentData.AugmentType} 카드인데 SkillId 를 든다");
                }
                if (pointsSkill == false && augmentData.CardRow == null)
                {
                    sb.AppendLine($"{augmentData.AugmentKindType} 는 {augmentData.AugmentType} 카드인데 AugmentCardData 에 줄이 없다");
                }

                if (kindTypeSet.Contains(augmentData.AugmentKindType))
                {
                    sb.AppendLine($"{augmentData.AugmentKindType} 이 중복되어 들어와있다");
                }
                else
                {
                    kindTypeSet.Add(augmentData.AugmentKindType);
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _kindTypeDict = new Dictionary<AugmentKindType, AugmentData>(count);
            _skillDict = new Dictionary<int, AugmentData>(count);
        }

        protected override void SubCollectionAdd(int key, AugmentData data)
        {
            base.SubCollectionAdd(key, data);
            _kindTypeDict[data.AugmentKindType] = data;
            _skillDict.Clear();
        }
        
        public AugmentData BySkill(int skillId)
        {
            if (_skillDict.Count == 0)
            {
                var values = AllValueList;
                for(int i = 0; i < values.Count; ++i)
                {
                    if (values[i].AugmentType == AugmentType.Skill)
                    {
                        _skillDict[values[i].SkillId] = values[i];
                    }
                }
            }
            return _skillDict.TryGetValue(skillId, out var data) ? data : null;
        }

        public AugmentData Get(AugmentKindType kindType)
        {
            return _kindTypeDict.TryGetValue(kindType, out var data) ? data : null;
        }
    }
}
