using Game.DataLoader;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using TMPro;
using UnityEngine;
using Game.Utility;

namespace Game.World
{
    public class DamageTextLayer
    {
        private Transform _root;

        private int _sortingBase;

        private List<WorldLabelVisual> _nodeList = new List<WorldLabelVisual>(48);

        private int _active;

        private int _created;

        public DamageTextLayer(Transform root, int sortingBase)
        {
            _root = root;
            _sortingBase = sortingBase;
        }

        public void Render(CombatContext context)
        {
            _active = 0;
            var list = context != null ? context.Fx.DamageTextList : null;
            if (_root == null || list == null || list.Count == 0)
            {
                Hide(0);
                return;
            }

            var plain = ColorHelper.Get(ColorType.DamageText);
            var critical = ColorHelper.Get(ColorType.DamageTextCritical);
            var strong = ColorHelper.Get(ColorType.DamageTextStrong);
            var outline = ColorHelper.Get(ColorType.DamageTextOutline);
            var motion = GameRoot.Instance.CombatMotionStyleDataContainer.Data;

            for(int i = 0; i < list.Count; ++i)
            {
                var entry = list[i];
                var half = entry.Text.Length * motion.DamageTextFontSizeCritical * DamageTexts.Scale(entry) * 0.3f;
                var reach = CombatContext.VisibleWidth * 0.5f - half;
                entry.X = Mathf.Clamp(entry.X, context.Field.CamX - reach, context.Field.CamX + reach);
                var node = Node(_active++);
                if (node == null)
                {
                    break;
                }
                if (entry.Kind != DamageTextKindType.Enemy)
                {
                    DrawPlayerText(node, entry, motion);
                    node.SetOutlineColor(outline);
                    continue;
                }
                var size = (entry.Critical ? motion.DamageTextFontSizeCritical : motion.DamageTextFontSize) * DamageTexts.Scale(entry);
                var strongOnly = entry.Strong && entry.Critical == false && entry.Immune == false;
                node.DrawText(entry.Text, entry.X, entry.Y - DamageTexts.Rise(entry), size,
                    entry.Immune ? ColorHelper.Get(ImmuneColor(entry.Effect)) : entry.Critical ? critical : strongOnly ? strong : plain,
                    motion.DamageTextOutline, TextAlignmentOptions.Center);
                node.SetOutlineColor(outline);
            }

            Hide(_active);
        }

        private static void DrawPlayerText(WorldLabelVisual node, DamageText entry, CombatMotionStyleData motion)
        {
            switch (entry.Kind)
            {
                case DamageTextKindType.Elpis:
                    node.DrawText(entry.Text, entry.X, entry.Y - DamageTexts.Rise(entry), motion.ElpisDamageTextFontSize * DamageTexts.Scale(entry),
                        ColorHelper.Get(ColorType.DamageTextElpis), motion.DamageTextOutline, TextAlignmentOptions.Center);
                    return;
                case DamageTextKindType.Gold:
                    node.DrawText(entry.Text, entry.X, entry.Y - DamageTexts.Rise(entry), motion.HealTextFontSize * DamageTexts.Scale(entry),
                        ColorHelper.Get(ColorType.GoldText), motion.DamageTextOutline, TextAlignmentOptions.Center);
                    return;
                default:
                    node.DrawText(entry.Text, entry.X, entry.Y - DamageTexts.Rise(entry), motion.HealTextFontSize * DamageTexts.Scale(entry),
                        ColorHelper.Get(ColorType.HealText), motion.DamageTextOutline, TextAlignmentOptions.Center);
                    return;
            }
        }

        private static ColorType ImmuneColor(SkillEffectType effectType)
        {
            switch (effectType)
            {
                case SkillEffectType.Burn:
                    return ColorType.SkillOrange;
                case SkillEffectType.Poison:
                    return ColorType.SkillGreen;
                case SkillEffectType.Stun:
                    return ColorType.SkillYellow;
                case SkillEffectType.Slow:
                case SkillEffectType.Freeze:
                    return ColorType.FreezeBlue;
                case SkillEffectType.Wet:
                    return ColorType.SkillBlue;
                default:
                    return ColorType.SkillWhite;
            }
        }

        public void Clear()
        {
            _active = 0;
            Hide(0);
        }

        private WorldLabelVisual Node(int index)
        {
            while (_nodeList.Count <= index)
            {
                var prefab = CombatPrefabs.WorldLabel;
                if (prefab == null)
                {
                    return null;
                }
                var made = Object.Instantiate(prefab, _root, false);
                made.name = "DamageText_" + _created++;
                made.SetSortingOrder(_sortingBase);
                _nodeList.Add(made);
            }
            var node = _nodeList[index];
            if (node.gameObject.activeSelf == false)
            {
                node.gameObject.SetActive(true);
            }
            return node;
        }

        private void Hide(int from)
        {
            for(int i = from; i < _nodeList.Count; ++i)
            {
                if (_nodeList[i].gameObject.activeSelf)
                {
                    _nodeList[i].gameObject.SetActive(false);
                }
            }
        }
    }
}
