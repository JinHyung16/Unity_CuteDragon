using Game.Utility;

namespace Game.DataLoader
{
    public partial class EnemyBulletGradeData
    {
        public byte ColorR { get; private set; }

        public byte ColorG { get; private set; }

        public byte ColorB { get; private set; }

        public void Bind()
        {
            ColorHelper.ToRgb(Color, out var r, out var g, out var b);
            ColorR = r;
            ColorG = g;
            ColorB = b;
        }
    }
}
