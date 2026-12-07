using System;
using System.Collections.Generic;
using Game;
using Game.Combat;
using Game.Core;

namespace CuteDragonSim
{
    public sealed class BotSettings
    {
        public int SkillBudget = 999;
        public float Control = 1f;
        public string ForceMain;
        public int PreferBreakthrough;
        public bool LockLevel;
        public bool LockHp;
    }

    public sealed class PickRecord
    {
        public float Time;
        public string Kind;
        public string Detail;
    }

    public sealed class Bot
    {
        private readonly BotSettings _cfg;
        private readonly CombatContext _c;
        private readonly List<PickRecord> _picks = new List<PickRecord>();
        private Dictionary<Enemy, float[]> _lastPos = new Dictionary<Enemy, float[]>();
        private float _lastDecideTime = -999f;
        private float _targetX;
        private int _skillPicks;
        private int _otherPicks;
        private string _mainKind;

        public IReadOnlyList<PickRecord> Picks => _picks;
        public int SkillPicks => _skillPicks;
        public int OtherPicks => _otherPicks;

        public Bot(CombatContext context, BotSettings cfg)
        {
            _c = context;
            _cfg = cfg;
        }

        public void Control(float dt, float simTime)
        {
            var gm = GameManager.Instance;
            var c = _c;
            var ps = c.PlayerState;
            var aug = c.Augment;

            if (_cfg.LockLevel)
            {
                aug.NextExperience = 0d;
                aug.PendingLevels = 0;
                aug.BreakthroughWaitingList.Clear();
            }

            if (_cfg.LockHp)
            {
                ps.Hp = ps.MaxHp;
            }

            if (c.Run.Paused || c.Over)
            {
                return;
            }

            MoveBot(c, ps, dt, simTime);
        }

        public bool HandlePrompts()
        {
            var gm = GameManager.Instance;
            var c = _c;
            var aug = c.Augment;
            var combat = gm.CombatMgr;
            if (c.Over)
            {
                return false;
            }

            if (aug.On && aug.RevivePrompt)
            {
                combat.GiveUpRevive();
                return true;
            }

            if (aug.On && aug.PendingLevels > 0)
            {
                combat.SetPaused(true);
                combat.DraftAugments();
                while (c.Over == false && aug.PendingLevels > 0 && aug.ChoiceList.Count > 0)
                {
                    PickOne(aug.Branching != AugmentKindType.None);
                    if (CombatAugments.IsBranching(c) == false && aug.PendingLevels > 0)
                    {
                        combat.DraftAugments();
                    }
                }
                if (aug.PendingSupplies == 0)
                {
                    combat.SetPaused(false);
                }
                return true;
            }

            if (aug.On && aug.PendingSupplies > 0)
            {
                combat.SetPaused(true);
                combat.DraftSupply();
                combat.AcquireSupply();
                if (aug.PendingLevels == 0 && aug.PendingSupplies == 0)
                {
                    combat.SetPaused(false);
                }
                return true;
            }

            return false;
        }

        private void PickOne(bool branching)
        {
            var c = _c;
            var aug = c.Augment;
            var combat = GameManager.Instance.CombatMgr;
            var simT = c.Time;
            if (aug.Branching != AugmentKindType.None && aug.ChoiceList.Count > 0)
            {
                int pb = 0;
                for (int i = 0; i < aug.ChoiceList.Count; i++)
                {
                    if (aug.ChoiceList[i].BreakthroughId == _cfg.PreferBreakthrough)
                    {
                        pb = i;
                    }
                }
                _picks.Add(new PickRecord { Time = simT, Kind = "BRANCH:" + aug.Branching, Detail = aug.ChoiceList[pb].BreakthroughId.ToString() });
                combat.PickAugment(pb);
                return;
            }

            int best = 0;
            int bestScore = -1;
            for (int i = 0; i < aug.ChoiceList.Count; i++)
            {
                var t = aug.ChoiceList[i].ChoiceType;
                bool skillish = IsSkillish(t);
                int s;
                if (_skillPicks < _cfg.SkillBudget)
                {
                    s = t == AugmentChoiceType.Skill ? 100 : (t == AugmentChoiceType.Breakthrough ? 95 : (t == AugmentChoiceType.SkillUpgrade ? 90 : (t == AugmentChoiceType.Attack ? 30 : 20)));
                }
                else
                {
                    s = t == AugmentChoiceType.Attack ? 100 : (t == AugmentChoiceType.Stat ? 90 : (t == AugmentChoiceType.Supplement ? 80 : 10));
                }
                if (skillish && t == AugmentChoiceType.SkillUpgrade && _mainKind != null && aug.ChoiceList[i].Kind.ToString() == _mainKind)
                {
                    s += 3;
                }
                if (skillish && _skillPicks < _cfg.SkillBudget && _cfg.ForceMain != null && aug.ChoiceList[i].Kind.ToString() == _cfg.ForceMain)
                {
                    s += 50;
                }
                if (s > bestScore)
                {
                    bestScore = s;
                    best = i;
                }
            }

            var pk = aug.ChoiceList[best].ChoiceType;
            if (IsSkillish(pk))
            {
                _skillPicks++;
            }
            else
            {
                _otherPicks++;
            }
            if (pk == AugmentChoiceType.Skill && _mainKind == null)
            {
                _mainKind = aug.ChoiceList[best].Kind.ToString();
            }
            _picks.Add(new PickRecord { Time = simT, Kind = pk.ToString(), Detail = aug.ChoiceList[best].Kind.ToString() });
            combat.PickAugment(best);
        }

        private static bool IsSkillish(AugmentChoiceType t)
        {
            return t == AugmentChoiceType.Skill || t == AugmentChoiceType.SkillUpgrade || t == AugmentChoiceType.Breakthrough || t == AugmentChoiceType.BreakthroughBranch;
        }

        private void MoveBot(CombatContext c, PlayerState ps, float dt, float simTime)
        {
            float aimX = c.Field.CamX;
            float bestCost = float.MaxValue;
            for (int i = 0; i < c.EnemyList.Count; i++)
            {
                var e = c.EnemyList[i];
                if (e.Dead || e.Y > ps.Y - 420f || e.Y < c.Field.CamY - 1080f)
                {
                    continue;
                }
                var cost = Math.Abs(e.X - ps.X) + (ps.Y - e.Y) * 0.25f;
                if (cost < bestCost)
                {
                    bestCost = cost;
                    aimX = e.X;
                }
            }

            if (c.DungeonRun != null && c.DungeonRun.DungeonType == DungeonType.Equipment)
            {
                for (int i = 0; i < c.Field.TerrainList.Count; i++)
                {
                    var rk = c.Field.TerrainList[i];
                    if (rk.Dead || rk.Y > ps.Y - 380f || rk.Y < c.Field.CamY - 1080f)
                    {
                        continue;
                    }
                    var rcost = Math.Abs(rk.X - ps.X) + (ps.Y - rk.Y) * 0.25f;
                    if (rcost < bestCost)
                    {
                        bestCost = rcost;
                        aimX = rk.X;
                    }
                }
            }

            for (int i = 0; i < c.Field.PickupList.Count; i++)
            {
                var p = c.Field.PickupList[i];
                if (p.Kind == ArenaPickupType.SupplyMark || p.Kind == ArenaPickupType.SupplyMarkGolden)
                {
                    aimX = p.X;
                }
            }

            var vel = new Dictionary<Enemy, float[]>();
            {
                var seenE = new Dictionary<Enemy, float[]>();
                for (int i = 0; i < c.EnemyList.Count; i++)
                {
                    var e = c.EnemyList[i];
                    if (e.Dead)
                    {
                        continue;
                    }
                    if (_lastPos.TryGetValue(e, out var lp) && dt > 0f)
                    {
                        vel[e] = new[] { (e.X - lp[0]) / dt, (e.Y - lp[1]) / dt };
                    }
                    seenE[e] = new[] { e.X, e.Y };
                }
                _lastPos = seenE;
            }

            float erB = CombatCollision.ElpisRadius(c);
            float ctl = _cfg.Control;
            float la = 0.4f + 0.6f * ctl;
            if (ctl < 1f && simTime - _lastDecideTime < (1f - ctl) * 0.6f)
            {
                c.Input.DragX += Math.Max(-3000f * dt, Math.Min(3000f * dt, _targetX - ps.X));
                return;
            }
            _lastDecideTime = simTime;

            float bestCand = ps.X;
            float candBest = float.MaxValue;
            for (int k = -6; k <= 6; k++)
            {
                float cand = aimX + k * 70f;
                if (Math.Abs(cand - c.Field.CamX) > 560f)
                {
                    continue;
                }
                float danger = 0f;
                for (int i = 0; i < c.EnemyList.Count; i++)
                {
                    var e = c.EnemyList[i];
                    if (e.Dead || e.Y < ps.Y - 480f || e.Y > ps.Y + 80f)
                    {
                        continue;
                    }
                    float near = 1f - Math.Max(0f, ps.Y - e.Y) / 480f;
                    if (Math.Abs(e.X - cand) < e.R + 70f)
                    {
                        danger += 1f + 2f * near;
                    }
                }
                for (int i = 0; i < c.EnemyShotList.Count; i++)
                {
                    var b = c.EnemyShotList[i];
                    if (b.Removed || b.Y < ps.Y - 420f * la || b.Y > ps.Y + 30f || b.Vy <= 0f)
                    {
                        continue;
                    }
                    float tHit = (ps.Y - b.Y) / b.Vy;
                    float bx = b.X + b.Vx * tHit;
                    if (Math.Abs(bx - cand) < 70f)
                    {
                        danger += 1f;
                    }
                }
                for (int i = 0; i < c.DivisionBossTelegraphList.Count; i++)
                {
                    var g = c.DivisionBossTelegraphList[i];
                    if (g.Kind == DivisionBossTelegraphType.Zone)
                    {
                        if (Math.Abs(g.X0 - cand) < g.Radius + 40f && Math.Abs(g.Y0 - ps.Y) < g.Radius + 40f)
                        {
                            danger += 3f;
                        }
                    }
                    else if (CombatCollision.Segment(g.X0, g.Y0, g.X1, g.Y1, g.Width + 60f, cand, ps.Y, 0f))
                    {
                        danger += 3f;
                    }
                }
                foreach (var kv in vel)
                {
                    var e = kv.Key;
                    var v = kv.Value;
                    foreach (var tt in new[] { 0.15f, 0.3f, 0.5f })
                    {
                        float px = e.X + v[0] * tt;
                        float py = e.Y + v[1] * tt;
                        if (py < ps.Y - 120f - e.R || py > ps.Y + 80f + e.R)
                        {
                            continue;
                        }
                        if (Math.Abs(px - cand) < e.R + erB + 45f)
                        {
                            danger += 2f;
                            break;
                        }
                    }
                }
                for (int i = 0; i < c.DivisionBossBeamList.Count; i++)
                {
                    var bm = c.DivisionBossBeamList[i];
                    if (bm.Removed)
                    {
                        continue;
                    }
                    DivisionBossBeams.Geometry(c, bm, DivisionBossBeams.AngleOf(bm), out var bx0, out var by0, out var bx1, out var by1);
                    if (CombatCollision.Segment(bx0, by0, bx1, by1, bm.Width + 60f, cand, ps.Y, 0f))
                    {
                        danger += 3f;
                    }
                }
                for (int i = 0; i < c.EnemyWarnMarkList.Count; i++)
                {
                    var wm = c.EnemyWarnMarkList[i];
                    DivisionBossBeams.Wall(c, wm.X, wm.Y, wm.Angle, 0f, out var wx, out var wy);
                    if (CombatCollision.Segment(wm.X, wm.Y, wx, wy, wm.Radius * 2f + 60f, cand, ps.Y, 0f))
                    {
                        danger += 2f;
                    }
                }
                for (int i = 0; i < c.Field.TerrainNearList.Count; i++)
                {
                    var rk = c.Field.TerrainNearList[i];
                    if (rk.Dead || rk.Falling == false)
                    {
                        continue;
                    }
                    float ty = ps.Y - rk.ImageY;
                    if (ty < -60f || ty > ((c.DungeonRun != null && c.DungeonRun.DungeonType == DungeonType.Equipment) ? 380f : 900f))
                    {
                        continue;
                    }
                    float tt2 = ty / Math.Max(rk.SpeedY, 200f);
                    float rx = rk.ImageX + rk.SpeedX * tt2;
                    if (Math.Abs(rx - cand) < rk.ColliderR + erB + 70f)
                    {
                        danger += rk.Explosive ? 5f : 3f;
                    }
                }
                float score = danger * 1000f + Math.Abs(cand - aimX) * 0.5f + Math.Abs(cand - ps.X) * 0.4f;
                if (score < candBest)
                {
                    candBest = score;
                    bestCand = cand;
                }
            }
            _targetX = bestCand;
            c.Input.DragX += Math.Max(-3000f * dt, Math.Min(3000f * dt, bestCand - ps.X));
        }
    }
}
