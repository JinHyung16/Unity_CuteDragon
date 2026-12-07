using Game.Core;
using UnityEngine;

namespace Game.DataLoader
{
    public partial class UnlockStyleData
    {
        private Color? _shardColorCache;

        private Color? _shardAccentColorCache;

        private Color? _glowColorCache;

        private Color? _glowGoldColorCache;

        public float[] ShakeDegreeArray => GameRoot.Instance.UnlockStyleShakeDegreeDataContainer.ValueArray;

        public Color ShardColor => _shardColorCache ??= StyleColor.Parse(ShardColorRgba);

        public Color ShardAccentColor => _shardAccentColorCache ??= StyleColor.Parse(ShardAccentColorRgba);

        public Color GlowColor => _glowColorCache ??= StyleColor.Parse(GlowColorRgba);

        public Color GlowGoldColor => _glowGoldColorCache ??= StyleColor.Parse(GlowGoldColorRgba);
    }
}
