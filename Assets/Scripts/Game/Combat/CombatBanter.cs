using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class CombatBanter
    {
        private const float LowHealthFraction = 0.3f;

        private const int SweepKills = 6;

        private static readonly Dictionary<int, int> _lastVariantDict = new Dictionary<int, int>(8);

        private static readonly List<CombatBanterData> _rowList = new List<CombatBanterData>(8);

        private static readonly List<int> _variantList = new List<int>(4);

        public static void Tick(CombatContext context, float dt)
        {
            var state = context.Banter;
            if (state.Speaking)
            {
                TickSpeaking(context, state, dt);
            }
            if (Enabled(context) == false)
            {
                return;
            }
            Detect(context, state);
            if (state.Pending == false || state.Speaking)
            {
                return;
            }
            state.PendingDelay -= dt;
            if (state.PendingDelay > 0f || Safe(context) == false)
            {
                return;
            }
            Begin(context, state);
        }

        private static bool Enabled(CombatContext context)
        {
            var config = GameRoot.Instance.CombatBanterConfigDataContainer.Data;
            return context.Sandbox == false && context.IsDungeonRun == false && context.Over == false
                && context.SquadList.Count >= config.MinSquadSize
                && GameManager.Instance.ChartMgr.StageId >= config.FirstStageId
                && (context.Banter.Shown < config.MaxPerRun || context.Banter.Speaking);
        }

        private static void Detect(CombatContext context, CombatBanterState state)
        {
            var config = GameRoot.Instance.CombatBanterConfigDataContainer.Data;
            var legionAlive = false;
            var bossAlive = false;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.Dead)
                {
                    continue;
                }
                bossAlive |= e.Elite != null || e.LegionBoss != null;
                legionAlive |= e.LegionBoss != null;
            }
            if (bossAlive && state.BossSeen == false)
            {
                state.BossSeen = true;
                Queue(state, CombatBanterEventType.BossAppear, config.EventDelaySeconds);
            }
            if (state.LegionSeenAlive && legionAlive == false)
            {
                state.LegionSeenAlive = false;
                Queue(state, CombatBanterEventType.LegionBossDefeated, config.EventDelaySeconds);
            }
            state.LegionSeenAlive |= legionAlive;
            var player = context.PlayerState;
            if (state.LowSeen == false && player.MaxHp > 0f && player.Hp > 0f && player.Hp / player.MaxHp <= LowHealthFraction)
            {
                state.LowSeen = true;
                Queue(state, CombatBanterEventType.LowHealth, config.EventDelaySeconds);
            }
            if (state.SubSeen == false && context.Augment.SubPicks >= 1)
            {
                state.SubSeen = true;
                Queue(state, CombatBanterEventType.FirstSubAugment, config.EventDelaySeconds);
            }
            var ultimate = GameManager.Instance.ElpisMgr.Run.ActiveKind.HasValue;
            if (ultimate && state.UltActive == false)
            {
                state.UltStartKills = context.Run.Kills;
            }
            if (ultimate == false && state.UltActive && context.Run.Kills - state.UltStartKills >= SweepKills)
            {
                Queue(state, CombatBanterEventType.UltimateSweep, config.EventDelaySeconds);
            }
            state.UltActive = ultimate;
        }

        private static void Queue(CombatBanterState state, CombatBanterEventType type, float delay)
        {
            if (state.Pending)
            {
                return;
            }
            state.Pending = true;
            state.PendingType = type;
            state.PendingDelay = delay;
        }

        private static bool Safe(CombatContext context)
        {
            if (context.Run.Paused || context.Augment.PendingLevels > 0 || context.Augment.ChoiceList.Count > 0
                || context.EnemyWarnMarkList.Count > 0 || context.DivisionBossTelegraphList.Count > 0
                || context.Fx.CutinElpisId != 0 || context.Field.NoticeList.Count > 0)
            {
                return false;
            }
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.Dead == false && ((e.Elite != null && e.Elite.Busy) || (e.LegionBoss != null && e.LegionBoss.Move.Active)))
                {
                    return false;
                }
            }
            return true;
        }

        private static void Begin(CombatContext context, CombatBanterState state)
        {
            state.Pending = false;
            var rows = GameRoot.Instance.CombatBanterDataContainer.AllValueList;
            var main = context.SquadList[0];
            for(int s = 1; s < context.SquadList.Count; ++s)
            {
                var sub = context.SquadList[s];
                _rowList.Clear();
                _variantList.Clear();
                for(int i = 0; i < rows.Count; ++i)
                {
                    var row = rows[i];
                    if (row.CombatBanterEventType != state.PendingType || row.MainElpisId != main || row.SubElpisId != sub)
                    {
                        continue;
                    }
                    _rowList.Add(row);
                    if (_variantList.Contains(row.Variant) == false)
                    {
                        _variantList.Add(row.Variant);
                    }
                }
                if (_variantList.Count == 0)
                {
                    continue;
                }
                var key = (int)state.PendingType * 100000 + main * 100 + sub;
                _lastVariantDict.TryGetValue(key, out var last);
                var pick = _variantList[RandomUtil.Range(0, _variantList.Count)];
                for(int tries = 0; tries < 3 && pick == last && _variantList.Count > 1; ++tries)
                {
                    pick = _variantList[RandomUtil.Range(0, _variantList.Count)];
                }
                _lastVariantDict[key] = pick;
                _rowList.RemoveAll(row => row.Variant != pick);
                _rowList.Sort((a, b) => a.Order.CompareTo(b.Order));
                state.LineList.Clear();
                state.SpeakerList.Clear();
                for(int i = 0; i < _rowList.Count; ++i)
                {
                    var speaker = GameRoot.Instance.ElpisDataContainer.Get(_rowList[i].SpeakerElpisId);
                    state.LineList.Add(_rowList[i].Text);
                    state.SpeakerList.Add(speaker.Id);
                }
                state.LineIndex = 0;
                state.LineT = 0f;
                state.Speaking = true;
                state.Shown++;
                SetLine(state);
                return;
            }
        }

        private static void TickSpeaking(CombatContext context, CombatBanterState state, float dt)
        {
            var config = GameRoot.Instance.CombatBanterConfigDataContainer.Data;
            state.LineT += dt;
            var interrupted = context.Field.NoticeList.Count > 0 || context.Fx.CutinElpisId != 0;
            if (interrupted == false && state.LineT < config.ShowSeconds)
            {
                return;
            }
            state.LineIndex++;
            state.LineT = 0f;
            if (interrupted || state.LineIndex >= state.LineList.Count)
            {
                state.Speaking = false;
                state.Line = null;
                state.Serial++;
                return;
            }
            SetLine(state);
        }

        private static void SetLine(CombatBanterState state)
        {
            state.Line = state.LineList[state.LineIndex];
            state.SpeakerId = state.SpeakerList[state.LineIndex];
            state.Serial++;
        }
    }
}
