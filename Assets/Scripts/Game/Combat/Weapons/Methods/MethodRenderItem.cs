using System.Collections.Generic;

namespace Game.Combat
{
    public struct MethodRenderItem
    {
        public float X;
        public float Y;
        public float Angle;
        public float Radius;
        public string VisualPath;
        public string SpritePath;
        public float Width;
        public float Height;
        public float Length;
        public float WidthScale;

        public object Owner;

        public int Slot;

        public float Reach;

        public bool HasEnd;

        public float EndX;

        public float EndY;

        public float Fade;

        public bool Glow;

        public bool Tinted;

        public bool Ground;

        public ColorType Color;

        public List<CombatSpinePoint> SpineList;
    }

    public interface IWeaponMethodRenderSource
    {
        void Collect(List<MethodRenderItem> output);
    }
}
