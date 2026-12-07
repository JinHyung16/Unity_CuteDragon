using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class EnemyShotSprites
    {
        public static EnemyShotSpriteType Foe(Enemy e)
        {
            if (e == null)
            {
                return EnemyShotSpriteType.None;
            }
            if (e.Type == EnemyType.LegionBoss || e.Type == EnemyType.Boss)
            {
                return EnemyShotSpriteType.None;
            }
            var grade = EnemyBulletV2.SpiritGradeData(e);
            if (grade != null)
            {
                return grade.NormalSpriteType;
            }
            return EnemyShotSpriteType.CommonSphere;
        }

        public static EnemyShotSpriteData Data(EnemyShotSpriteType sprite)
        {
            if (sprite == EnemyShotSpriteType.None)
            {
                return null;
            }
            GameRoot.Instance.EnemyShotSpriteDataContainer.TryGet(sprite, out var data);
            Log.Assert(data != null,
                $"[EnemyShotSprites] '{sprite}' 행이 없다 — EnemyShotSpriteData 시트에 추가해야 한다");
            return data;
        }

        public static void Apply(EnemyShot shot, EnemyShotSpriteType sprite)
        {
            shot.Sprite = sprite;
            if (sprite == EnemyShotSpriteType.None)
            {
                return;
            }
            var data = Data(sprite);
            if (data == null)
            {
                return;
            }
            ColorHelper.ToRgb(data.Color, out var r, out var g, out var b);
            shot.ColorR = r;
            shot.ColorG = g;
            shot.ColorB = b;
            shot.HitRotates = data.RotationType == EnemyShotRotationType.Direction;
            shot.HitShape = data.RotationType == EnemyShotRotationType.Spin ? null : EnemyShotHitShapes.For(data.ArtPath);
        }
    }
}
