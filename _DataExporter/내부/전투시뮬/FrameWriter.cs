using System.Globalization;
using System.IO;
using System.Text;
using Game.Combat;

namespace CuteDragonSim
{
    public sealed class FrameWriter
    {
        private readonly StringBuilder _sb = new StringBuilder();
        private readonly int _every;
        private int _count;
        private long _tick;

        public FrameWriter(int fps)
        {
            _every = System.Math.Max(1, (int)System.Math.Round(60.0 / fps));
            _sb.Append("{\"fps\":").Append(fps).Append(",\"w\":").Append(CombatContext.ViewW.ToString(CultureInfo.InvariantCulture))
                .Append(",\"h\":").Append(CombatContext.ViewH.ToString(CultureInfo.InvariantCulture)).Append(",\"frames\":[");
        }

        private static string N(float v)
        {
            return ((int)System.Math.Round(v)).ToString(CultureInfo.InvariantCulture);
        }

        public void Add(CombatContext c)
        {
            if (_tick++ % _every != 0)
            {
                return;
            }
            var cx = c.Field.CamX - CombatContext.ViewW * 0.5f;
            var cy = c.Field.CamY - CombatContext.ViewH * 0.5f;
            if (_count++ > 0)
            {
                _sb.Append(',');
            }
            _sb.Append("{\"t\":").Append(c.Time.ToString("0.00", CultureInfo.InvariantCulture));
            _sb.Append(",\"p\":[").Append(N(c.PlayerState.X - cx)).Append(',').Append(N(c.PlayerState.Y - cy)).Append(',').Append(N(c.PlayerState.Hp)).Append(',').Append(N(c.PlayerState.MaxHp)).Append(']');
            _sb.Append(",\"e\":[");
            bool first = true;
            for (int i = 0; i < c.EnemyList.Count; i++)
            {
                var e = c.EnemyList[i];
                if (e.Dead)
                {
                    continue;
                }
                if (first == false) _sb.Append(',');
                first = false;
                _sb.Append('[').Append(N(e.X - cx)).Append(',').Append(N(e.Y - cy)).Append(',').Append(N(e.R)).Append(',').Append(N(e.Hp)).Append(',').Append(N(e.MaxHp)).Append(',').Append(e.LegionBoss != null ? 2 : (e.Elite != null ? 1 : 0)).Append(']');
            }
            _sb.Append("],\"s\":[");
            first = true;
            for (int i = 0; i < c.EnemyShotList.Count; i++)
            {
                var s = c.EnemyShotList[i];
                if (s.Removed)
                {
                    continue;
                }
                if (first == false) _sb.Append(',');
                first = false;
                _sb.Append('[').Append(N(s.X - cx)).Append(',').Append(N(s.Y - cy)).Append(',').Append(N(s.R)).Append(']');
            }
            _sb.Append("],\"b\":[");
            first = true;
            for (int i = 0; i < c.ProjectileList.Count; i++)
            {
                var b = c.ProjectileList[i];
                if (first == false) _sb.Append(',');
                first = false;
                _sb.Append('[').Append(N(b.X - cx)).Append(',').Append(N(b.Y - cy)).Append(',').Append(N(b.R)).Append(',').Append(N((float)(System.Math.Atan2(b.Vx, -b.Vy) * 57.29578))).Append(']');
            }
            _sb.Append("],\"k\":[");
            first = true;
            for (int i = 0; i < c.Fx.BeamList.Count; i++)
            {
                var m = c.Fx.BeamList[i];
                if (first == false) _sb.Append(',');
                first = false;
                _sb.Append('[').Append(N(m.X1 - cx)).Append(',').Append(N(m.Y1 - cy)).Append(',').Append(N(m.X2 - cx)).Append(',').Append(N(m.Y2 - cy)).Append(',').Append(N(m.Width)).Append(']');
            }
            _sb.Append("]}");
        }

        public void Save(string path)
        {
            _sb.Append("]}");
            File.WriteAllText(path, _sb.ToString(), new UTF8Encoding(false));
        }
    }
}
