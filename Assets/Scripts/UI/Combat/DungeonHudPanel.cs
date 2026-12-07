using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class DungeonHudPanel : BasePanel, IUpdate
    {
        [SerializeField] private TextMeshProUGUI _tier;
        [SerializeField] private TextMeshProUGUI _value;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private Image _fill;
        [SerializeField] private GameObject _goldIcon;
        [SerializeField] private GameObject _damageIcon;
        [SerializeField] private GameObject _meteorIcon;
        [SerializeField] private GameObject _timerRoot;
        [SerializeField] private TextMeshProUGUI _timer;
        [SerializeField] private GameObject _picksRoot;
        [SerializeField] private TextMeshProUGUI _picks;

        private DungeonType _type;
        private int _shownTier = -1;
        private int _shownPicks = -1;
        private int _shownSecond = -1;
        private double _shownScore = -1d;

        public bool Active { get; private set; }

        public void Open()
        {
            var state = State();
            Active = state != null;
            _shownTier = -1;
            _shownPicks = -1;
            _shownSecond = -1;
            _shownScore = -1d;
            if (Active == false)
            {
                Hide();
                return;
            }
            _type = state.DungeonType;
            _goldIcon.SetActive(_type == DungeonType.Gold);
            _damageIcon.SetActive(_type == DungeonType.Element);
            _meteorIcon.SetActive(_type == DungeonType.Equipment);
            _timerRoot.SetActive(state.Rule != null && state.Rule.TimeLimitSeconds > 0);
            _label.SetText(Localization.GetString(_type == DungeonType.Element ? LocalKey.Dungeon_HudDamage
                : _type == DungeonType.Equipment ? LocalKey.Dungeon_HudMeteor : LocalKey.Result_RowStackedGold));
            Show();
            Apply(state);
        }

        public void Close()
        {
            Active = false;
            Hide();
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            if (Active == false)
            {
                return;
            }
            var state = State();
            if (state != null)
            {
                Apply(state);
            }
        }

        private static CombatDungeonRunState State()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            var run = context != null ? context.DungeonRun : null;
            return run != null && run.Challenge ? run : null;
        }

        private void Apply(CombatDungeonRunState state)
        {
            if (state.Tier != _shownTier)
            {
                _shownTier = state.Tier;
                _tier.SetText(Localization.GetString(LocalKey.Dungeon_Step, state.Tier));
            }
            if (state.Score != _shownScore)
            {
                _shownScore = state.Score;
                var shown = state.DungeonType == DungeonType.Gold
                    ? global::System.Math.Floor(GameRoot.Instance.DungeonRewardTierDataContainer.Interpolated(DungeonType.Gold, state.Score))
                    : state.Score;
                _value.SetText(Format.Compact(shown));
                _fill.fillAmount = TierProgress(state);
            }
            if (state.Rule != null && state.Rule.TimeLimitSeconds > 0)
            {
                var second = Mathf.CeilToInt(state.TimeLeft);
                if (second != _shownSecond)
                {
                    _shownSecond = second;
                    _timer.SetText(UIFormat.Clock(global::System.TimeSpan.FromSeconds(second)));
                }
            }
            var picks = GameManager.Instance.CombatMgr.Context.Augment.PendingLevels;
            if (picks != _shownPicks)
            {
                _shownPicks = picks;
                _picksRoot.SetActive(picks > 0);
                _picks.SetText(Localization.GetString(LocalKey.Dungeon_HudPicks, picks));
            }
        }

        private static float TierProgress(CombatDungeonRunState state)
        {
            var list = GameRoot.Instance.DungeonRewardTierDataContainer.Of(state.DungeonType);
            double floor = 0d;
            for(int i = 0; i < list.Count; ++i)
            {
                if (state.Score < list[i].Threshold)
                {
                    var span = list[i].Threshold - floor;
                    return span > 0d ? Mathf.Clamp01((float)((state.Score - floor) / span)) : 0f;
                }
                floor = list[i].Threshold;
            }
            return 1f;
        }
    }
}
