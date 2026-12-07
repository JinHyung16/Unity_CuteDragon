using UnityEngine;

namespace Game.DataLoader
{
    public partial class CombatStatusStyleData
    {

        public Color BeamHeatColor => _beamHeatColorCache ??= StyleColor.Parse(BeamHeatColorRgba);

        private Color? _beamHeatColorCache;

        public Vector2 BeamHeatScale => new Vector2(BeamHeatScaleX, BeamHeatScaleY);

        public Color FrozenShellColor => _frozenShellColorCache ??= StyleColor.Parse(FrozenShellColorRgba);

        private Color? _frozenShellColorCache;

        public Color WetTintColor => _wetTintColorCache ??= StyleColor.Parse(WetTintColorRgba);

        private Color? _wetTintColorCache;

        public Color SlowTintColor => _slowTintColorCache ??= StyleColor.Parse(SlowTintColorRgba);

        private Color? _slowTintColorCache;
    }
}
