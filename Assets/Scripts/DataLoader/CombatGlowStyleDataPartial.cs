using Game.Core;
using UnityEngine;

namespace Game.DataLoader
{
    public partial class CombatGlowStyleData
    {
        public float ShotDrawScale(Game.Combat.EnemyShot shot) => shot.FromBoss ? EnemyShotDrawScale : NormalEnemyShotDrawScale;

        private Sprite[] _enemyCacheArray;

        private Sprite _enemyGlowCircleCache;

        private Sprite _enemyGlowEllipseCache;

        private Sprite _playerAllyCache;

        public Color EnemyGlowColor => _enemyGlowColorCache ??= StyleColor.Parse(EnemyGlowColorRgba);

        private Color? _enemyGlowColorCache;

        public Color EnemyTailColor => _enemyTailColorCache ??= StyleColor.Parse(EnemyTailColorRgba);

        private Color? _enemyTailColorCache;

        public Color MeteorGlowColor => _meteorGlowColorCache ??= StyleColor.Parse(MeteorGlowColorRgba);

        private Color? _meteorGlowColorCache;

        public const int MeteorFlameFrameCount = 16;

        private Sprite[] _meteorFlameFrameArray;

        public Sprite MeteorFlameFrame(int index)
        {
            if (_meteorFlameFrameArray == null)
            {
                _meteorFlameFrameArray = new Sprite[MeteorFlameFrameCount];
            }
            index = ((index % MeteorFlameFrameCount) + MeteorFlameFrameCount) % MeteorFlameFrameCount;
            if (_meteorFlameFrameArray[index] == null)
            {
                var directory = MeteorFlamePath.Substring(0, MeteorFlamePath.LastIndexOf('/') + 1);
                _meteorFlameFrameArray[index] = SpriteLoaders.Instance.Get(directory + "meteor_fire_" + index.ToString("00"));
            }
            return _meteorFlameFrameArray[index];
        }

        public Color MeteorFlameColor => _meteorFlameColorCache ??= StyleColor.Parse(MeteorFlameColorRgba);

        private Color? _meteorFlameColorCache;

        public Color MeteorEmberColor => _meteorEmberColorCache ??= StyleColor.Parse(MeteorEmberColorRgba);

        private Color? _meteorEmberColorCache;

        public Color MeteorFlameCoreColor => _meteorFlameCoreColorCache ??= StyleColor.Parse(MeteorFlameCoreColorRgba);

        private Color? _meteorFlameCoreColorCache;

        public Color SkillRangeGlowColor => _skillRangeGlowColorCache ??= StyleColor.Parse(SkillRangeGlowColorRgba);

        private Color? _skillRangeGlowColorCache;

        public Sprite GlowCircle => EnemyGlow(EnemyShotShapeType.Ball);

        public Color PickupStreakColor => _pickupStreakColorCache ??= StyleColor.Parse(PickupStreakColorRgba);

        private Color? _pickupStreakColorCache;

        public Sprite PlayerAllyShot => _playerAllyCache != null
            ? _playerAllyCache
            : _playerAllyCache = SpriteLoaders.Instance.Get(PlayerAllyShotPath);

        public Sprite EnemyShot(EnemyShotShapeType shape)
        {
            if (_enemyCacheArray == null)
            {
                _enemyCacheArray = new Sprite[5];
            }
            var index = (int)shape;
            if (_enemyCacheArray[index] == null)
            {
                _enemyCacheArray[index] = SpriteLoaders.Instance.Get(PathOf(shape));
            }
            return _enemyCacheArray[index];
        }

        public Sprite EnemyGlow(EnemyShotShapeType shape)
        {
            if (shape == EnemyShotShapeType.Ball || shape == EnemyShotShapeType.Diamond)
            {
                return _enemyGlowCircleCache != null
                    ? _enemyGlowCircleCache
                    : _enemyGlowCircleCache = SpriteLoaders.Instance.Get(EnemyGlowCirclePath);
            }
            return _enemyGlowEllipseCache != null
                ? _enemyGlowEllipseCache
                : _enemyGlowEllipseCache = SpriteLoaders.Instance.Get(EnemyGlowEllipsePath);
        }

        public float EnemyGlowDegrees(EnemyShotShapeType shape)
        {
            return shape == EnemyShotShapeType.Wave ? 90f : 0f;
        }

        private string PathOf(EnemyShotShapeType shape)
        {
            switch (shape)
            {
                case EnemyShotShapeType.Needle:
                    return EnemyNeedlePath;
                case EnemyShotShapeType.Capsule:
                    return EnemyCapsulePath;
                case EnemyShotShapeType.Diamond:
                    return EnemyDiamondPath;
                case EnemyShotShapeType.Wave:
                    return EnemyWavePath;
                default:
                    return EnemyOrbPath;
            }
        }
    }
}
