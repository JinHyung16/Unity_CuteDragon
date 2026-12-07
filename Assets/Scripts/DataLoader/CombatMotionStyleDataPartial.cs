using Game.Core;
using UnityEngine;

namespace Game.DataLoader
{
    public partial class CombatMotionStyleData
    {
        private Color? _speedLineColorCache;

        public Vector2 ElpisDamageTextOffset => new Vector2(ElpisDamageTextOffsetX, ElpisDamageTextOffsetY);

        public Vector2 HealTextOffset => new Vector2(HealTextOffsetX, HealTextOffsetY);

        public Color SpeedLineColor => _speedLineColorCache ??= StyleColor.Parse(SpeedLineColorRgba);

        public float[] StageEntryRiseCurveArray => GameRoot.Instance.StageEntryRiseCurveDataContainer.ValueArray;

        public float[] StageEntrySettleCurveArray => GameRoot.Instance.StageEntrySettleCurveDataContainer.ValueArray;
    }
}
