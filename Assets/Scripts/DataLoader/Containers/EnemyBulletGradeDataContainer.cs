using System.Text;
using Game.Utility;

namespace Game.DataLoader
{
    public class EnemyBulletGradeDataContainer : EnemyBulletGradeDataDictionaryContainer
    {
        public override bool Validate(out string errorMessage)
        {
            var sb = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                sb.AppendLine(baseError);
            }

            var values = AllValueList;
            for(int i = 0; i < values.Count; ++i)
            {
                var row = values[i];
                if (row.SpecialAttackType == EnemySpecialAttackType.None)
                {
                    sb.AppendLine($"탄환 등급 {row.Id} 의 SpecialAttackType 이 None 이다");
                }
                if (row.NormalSpriteType == EnemyShotSpriteType.None
                    || row.SpecialSpriteType == EnemyShotSpriteType.None)
                {
                    sb.AppendLine($"탄환 등급 {row.Id} 의 스프라이트가 None 이다");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        protected override void SubCollectionAdd(int key, EnemyBulletGradeData value)
        {
            base.SubCollectionAdd(key, value);

            value.Bind();
        }
    }
}
