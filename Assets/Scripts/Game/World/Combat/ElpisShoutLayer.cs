using Game.DataLoader;
using Game.Combat;
using Game.Core;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.World
{
    public class ElpisShoutLayer
    {
        private readonly Transform _root;

        private readonly int _sortingOrder;

        private WorldLabelVisual _label;

        public ElpisShoutLayer(Transform root, int sortingOrder)
        {
            _root = root;
            _sortingOrder = sortingOrder;
        }

        public void Render(CombatContext context)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var fx = context != null ? context.Fx : null;
            if (fx == null || context.Over || fx.ShoutText == null)
            {
                Hide(_label);
                return;
            }

            var player = context.PlayerState;
            var outline = ColorHelper.Get(ColorType.ElpisShoutOutline);
            _label = Show(_label, "HeroShout");

            var age = fx.ShoutAge;
            var pop = age < combatMotionStyleData.ElpisShoutPopSeconds
                ? Mathf.Lerp(combatMotionStyleData.ElpisShoutPopScale, 1f, age / combatMotionStyleData.ElpisShoutPopSeconds)
                : 1f;
            var fadeStart = combatMotionStyleData.ElpisShoutSeconds - combatMotionStyleData.ElpisShoutFadeSeconds;
            var alpha = age > fadeStart ? Mathf.Clamp01((combatMotionStyleData.ElpisShoutSeconds - age) / combatMotionStyleData.ElpisShoutFadeSeconds) : 1f;
            var rise = combatMotionStyleData.ElpisShoutRise * Mathf.Clamp01(age / combatMotionStyleData.ElpisShoutSeconds);

            var color = ColorHelper.Get(fx.ShoutColor);
            color.a *= alpha;
            outline.a *= alpha;

            var size = combatMotionStyleData.ElpisShoutFontSize * pop;
            var bar = GameRoot.Instance.CombatHealthBarStyleDataContainer.Data;
            var y = player.Y - combatMotionStyleData.ElpisShoutOffsetY - rise;
            if (fx.PlayerBarShown)
            {
                var maxSize = combatMotionStyleData.ElpisShoutFontSize * combatMotionStyleData.ElpisShoutPopScale;
                y = Mathf.Min(y, fx.PlayerBarTop - maxSize - bar.FollowBorder);
            }
            _label.DrawText(fx.ShoutText, player.X, y,
                size, color, combatMotionStyleData.ElpisShoutOutline, TextAlignmentOptions.Center);
            _label.SetOutlineColor(outline);
        }

        private WorldLabelVisual Show(WorldLabelVisual label, string name)
        {
            if (label == null)
            {
                label = Object.Instantiate(CombatPrefabs.WorldLabel, _root, false);
                label.name = name;
                label.SetSortingOrder(_sortingOrder);
            }
            if (label.gameObject.activeSelf == false)
            {
                label.gameObject.SetActive(true);
            }
            return label;
        }

        private static void Hide(WorldLabelVisual label)
        {
            if (label != null && label.gameObject.activeSelf)
            {
                label.gameObject.SetActive(false);
            }
        }

        public void Clear()
        {
            Hide(_label);
        }
    }
}
