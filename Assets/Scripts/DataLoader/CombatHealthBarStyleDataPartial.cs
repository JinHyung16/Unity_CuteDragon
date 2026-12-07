using UnityEngine;

namespace Game.DataLoader
{
    public partial class CombatHealthBarStyleData
    {

        public Color FollowNumberColor => _followNumberColorCache ??= StyleColor.Parse(FollowNumberColorRgba);

        private Color? _followNumberColorCache;
        public Color FollowNumberOutlineColor => _followNumberOutlineColorCache ??= StyleColor.Parse(FollowNumberOutlineColorRgba);

        private Color? _followNumberOutlineColorCache;
    }
}
