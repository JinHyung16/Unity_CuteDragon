using Game.Core;
using UnityEngine;

namespace Game.DataLoader
{
    public partial class CombatEnemyStyleData
    {
        private Sprite _divisionGlowSpriteCache;

        public Sprite DivisionGlowSprite => _divisionGlowSpriteCache != null
            ? _divisionGlowSpriteCache
            : _divisionGlowSpriteCache = SpriteLoaders.Instance.Get(DivisionGlowSpritePath);

        public Color DivisionGlowColor => _divisionGlowColorCache ??= StyleColor.Parse(DivisionGlowColorRgba);

        private Color? _divisionGlowColorCache;
    }
}
