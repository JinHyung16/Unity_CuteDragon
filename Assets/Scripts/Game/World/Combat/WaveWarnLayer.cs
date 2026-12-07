using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class WaveWarnLayer
    {
        private readonly Transform _root;

        private readonly int _sortingOrder;

        private const int MarkCount = 1;

        private readonly SpriteRenderer[] _markArray = new SpriteRenderer[MarkCount];

        private readonly SpriteRenderer[] _bangArray = new SpriteRenderer[MarkCount];

        public WaveWarnLayer(Transform root, int sortingOrder)
        {
            _root = root;
            _sortingOrder = sortingOrder;
        }

        public void Render(CombatContext context)
        {
            if (context == null || context.Over || context.Chart.On == false || StagePurify.Active(context) == false
                || context.Augment.ChoiceList.Count > 0)
            {
                Hide();
                return;
            }
            var stageConfigData = GameRoot.Instance.StageConfigDataContainer.Data;
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var chart = context.Chart;
            var half = combatMotionStyleData.WaveWarnSize * 0.5f;
            var x = context.Field.CamX;
            float left;
            float period;
            if (chart.WarnFlashT > 0f)
            {
                left = chart.WarnFlashT;
                period = stageConfigData.WaveWarnSlowBlinkSeconds;
            }
            else if (chart.AdvanceWave > 0 && chart.RestSeconds > 0f && chart.RestWarn)
            {
                left = chart.AdvanceEnterT;
                period = left <= stageConfigData.WaveWarnFastLastSeconds
                    ? stageConfigData.WaveWarnFastBlinkSeconds
                    : stageConfigData.WaveWarnSlowBlinkSeconds;
            }
            else
            {
                Hide();
                return;
            }
            var pulse = period > 0f ? 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * Mathf.Repeat(left, period) / period) : 1f;
            var size = combatMotionStyleData.WaveWarnSize * Mathf.Lerp(1f, combatMotionStyleData.WaveWarnPulseScale, pulse);
            var alpha = Mathf.Lerp(combatMotionStyleData.WaveWarnMinAlpha, 1f, pulse);
            var y = CombatWorldSpace.CameraY - CombatContext.VisibleHeight * 0.5f + CombatWorldSpace.HudTopInset + half * 2f;
            var color = ColorHelper.Get(ColorType.PublicEnemyWarn);
            color.a *= alpha;
            for(int i = 0; i < MarkCount; ++i)
            {
                var mark = Mark(i);
                mark.transform.localPosition = CombatWorldSpace.ToWorld(x, y);
                var scale = CombatWorldSpace.ToWorldLength(size) / mark.sprite.bounds.size.y;
                mark.transform.localScale = new Vector3(scale, scale, 1f);
                mark.color = color;
                var bangColor = _bangArray[i].color;
                bangColor.a = alpha;
                _bangArray[i].color = bangColor;
                if (mark.gameObject.activeSelf == false)
                {
                    mark.gameObject.SetActive(true);
                }
            }
        }

        private SpriteRenderer Mark(int index)
        {
            if (_markArray[index] == null)
            {
                var mark = Object.Instantiate(CombatPrefabs.WaveWarn, _root, false);
                mark.name = "WaveWarn_" + index;
                CombatRenderer.SetSorting(mark, _sortingOrder);
                mark.sprite = CombatShapes.SolidDisc;
                var bang = mark.transform.GetChild(0).GetComponent<SpriteRenderer>();
                CombatRenderer.SetSorting(bang, _sortingOrder + 1);
                bang.sprite = CombatShapes.WarnBang;
                _markArray[index] = mark;
                _bangArray[index] = bang;
            }
            return _markArray[index];
        }

        private void HideAt(int index)
        {
            if (_markArray[index] != null && _markArray[index].gameObject.activeSelf)
            {
                _markArray[index].gameObject.SetActive(false);
            }
        }

        private void Hide()
        {
            for(int i = 0; i < MarkCount; ++i)
            {
                HideAt(i);
            }
        }

        public void Clear()
        {
            Hide();
        }
    }
}
