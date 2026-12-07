using Game.Core;
using Game.DataLoader;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public static class ElementHelper
    {
        public static ElementData Get(ElementType elementType)
        {
            return GameRoot.Instance.ElementDataContainer.Get(elementType);
        }

        public static Sprite Icon(ElementData element)
        {
            return SpriteLoaders.Instance.Get(element.IconPath);
        }

        public static Color Tint(ElementData element)
        {
            return ColorHelper.Get(element.ColorType);
        }

        public static Color CardBackground(ElementType elementType)
        {
            switch (elementType)
            {
                case ElementType.Fire: return ColorHelper.Get(ColorType.CardBackgroundFire);
                case ElementType.Water: return ColorHelper.Get(ColorType.CardBackgroundWater);
                case ElementType.Grass: return ColorHelper.Get(ColorType.CardBackgroundGrass);
                case ElementType.Earth: return ColorHelper.Get(ColorType.CardBackgroundEarth);
                case ElementType.Lightning: return ColorHelper.Get(ColorType.CardBackgroundLightning);
                case ElementType.Dark: return ColorHelper.Get(ColorType.CardBackgroundDark);
                case ElementType.Light: return ColorHelper.Get(ColorType.CardBackgroundLight);
                default: return ColorHelper.Get(ColorType.CardBackgroundNeutral);
            }
        }

        public static ElementType ElpisElement(int elpisId)
        {
            return GameManager.Instance.ElpisMgr.ElementOf(elpisId);
        }

        public static ElementType StageEnemyElement(int stage)
        {
            return DifficultyHelper.GetChapter(stage).EnemyElementType;
        }
    }
}
