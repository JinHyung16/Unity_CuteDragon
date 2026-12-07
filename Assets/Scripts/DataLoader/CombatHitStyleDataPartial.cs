using UnityEngine;

namespace Game.DataLoader
{
    public partial class CombatHitStyleData
    {

        public Color VignetteColor => _vignetteColorCache ??= StyleColor.Parse(VignetteColorRgba);

        private Color? _vignetteColorCache;
    }
}
