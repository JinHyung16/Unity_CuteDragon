using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Utility;

namespace Game.UI
{
    public class ResultPanel : ResultBasePanel, IPoolable, IRecyclableScrollDataSource
    {
        public static readonly PrefabAuto<ResultPanel> Auto =
            PrefabAuto.Get<ResultPanel>("UI/Panel/ResultPanel");

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private CButton _primaryButton;
        [SerializeField] private TextMeshProUGUI _primaryLabel;
        [SerializeField] private CButton _bridgeButton;

        [Header("Stage")]
        [SerializeField] private GameObject _stageBody;
        [SerializeField] private LabelBadgeComponent _difficultyBadge;
        [SerializeField] private TextMeshProUGUI _stageLabel;
        [SerializeField] private GameObject _bossBadge;
        [SerializeField] private GameObject _eliteBadge;
        [SerializeField] private CButton _damageButton;
        [SerializeField] private TextMeshProUGUI _purifiedValue;
        [SerializeField] private TextMeshProUGUI _scoreValue;
        [SerializeField] private TextMeshProUGUI _rewardMultiplier;
        [SerializeField] private CButton _tierButton;
        [SerializeField] private TextMeshProUGUI _killsValue;
        [SerializeField] private TextMeshProUGUI _comboValue;
        [SerializeField] private GameObject _firstClearRow;
        [SerializeField] private TextMeshProUGUI _stageRewardReady;
        [SerializeField] private TextMeshProUGUI _goldValue;
        [SerializeField] private TextMeshProUGUI _baseGold;
        [SerializeField] private GameObject _diamondIcon;
        [SerializeField] private TextMeshProUGUI _diamondValue;
        [SerializeField] private Image _dragonClawShardIcon;
        [SerializeField] private TextMeshProUGUI _dragonClawShardValue;
        [SerializeField] private Image _enhanceShardIcon;
        [SerializeField] private TextMeshProUGUI _enhanceShardValue;
        [SerializeField] private Image _skillIcon;
        [SerializeField] private ItemInfoTap _skillTap;
        [SerializeField] private TextMeshProUGUI _skillValue;
        [SerializeField] private GameObject _recommendRow;
        [SerializeField] private SkillRecommendPanel _recommend;

        [Header("Dungeon")]
        [SerializeField] private GameObject _dungeonBody;
        [SerializeField] private RecyclableGrid _scroll;
        [SerializeField] private GameObject _rewardBox;
        [SerializeField] private RectTransform _rewardRoot;
        [SerializeField] private RectTransform _rewardFloor;

        private List<ResultRowEntry> _entryList = new List<ResultRowEntry>(16);
        private readonly List<RewardCellComponent> _rewardCellList = new List<RewardCellComponent>(6);
        private bool _scrollReady;
        private bool _lobbyOnly;

        public static Color ClearTitle => ColorHelper.Get(ColorType.GoldCoin);

        public static Color FailTitle => ColorHelper.Get(ColorType.Text);

        public event Action OnClickPrimary;

        public event Action OnClickBridge;

        public event Action OnClickDamage;

        public event Action OnClickTier;

        private static string ClearTitleText => Localization.GetString(LocalKey.Result_ClearTitle);

        private static string FailTitleText => Localization.GetString(LocalKey.Result_FailTitle);

        private static string NextStageLabel => Localization.GetString(LocalKey.Result_NextStage);

        private static string RetryLabel => Localization.GetString(LocalKey.Result_Retry);

        protected override void Awake()
        {
            base.Awake();

            _primaryButton.onClick.AddListener(HandlePrimaryClicked);
            _bridgeButton.onClick.AddListener(() => OnClickBridge?.Invoke());
            _damageButton.onClick.AddListener(() => OnClickDamage?.Invoke());
            _tierButton.onClick.AddListener(() => OnClickTier?.Invoke());
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClickPrimary = null;
            OnClickBridge = null;
            OnClickDamage = null;
            OnClickTier = null;
            _recommend.Clear();
            ReleaseRewards();
        }

        public override void Open()
        {
            Show();
            Init();
        }

        public override void Close()
        {
            _entryList.Clear();
            ReleaseRewards();
            ApplyEntries();
            Hide();
        }

        private void Init()
        {
            var result = CombatHelper.GetLastResult();
            _entryList.Clear();
            if (result == null)
            {
                SetTitle(FailTitleText, false);
                SetPrimary(RetryLabel, false);
                ShowBody(false);
                ApplyEntries();
                return;
            }

            SetTitle(result.Dungeon != null && result.Dungeon.Swept ? Localization.GetString(LocalKey.Dungeon_SweepDone) : result.Cleared ? ClearTitleText : FailTitleText, result.Cleared);
            if (result.Dungeon != null)
            {
                SetPrimary(RetryLabel, false);
                ShowBody(false);
                BuildDungeonEntries(result);
                BuildRewards(result.Dungeon);
                ApplyEntries();
                return;
            }

            var hasNext = result.Cleared && result.Stage < DifficultyHelper.GetStageBound();
            SetPrimary(hasNext ? NextStageLabel : RetryLabel, hasNext);
            var canGoOn = result.Cleared == false || result.ModeIndex != 0
                || result.Stage != Game.Combat.CombatTutorials.GuideStage && SystemUnlockHelper.HasRevealDue() == false;
            if (canGoOn == false)
            {
                SetPrimary(Localization.GetString(LocalKey.Chart_ToBridge), false);
                _lobbyOnly = true;
                _bridgeButton.gameObject.SetActive(false);
            }
            ShowBody(true);
            ApplyStage(result);
        }

        private void ShowBody(bool stage)
        {
            _stageBody.SetActive(stage);
            _dungeonBody.SetActive(stage == false);
            _rewardBox.SetActive(stage == false);
        }

        private void BuildRewards(DungeonRunResult dungeon)
        {
            ReleaseRewards();
            if (dungeon.Gold > 0)
            {
                AddReward(CurrencyType.Gold, dungeon.Gold);
            }
            if (dungeon.FirstClearDiamond > 0)
            {
                AddReward(CurrencyType.Diamond, dungeon.FirstClearDiamond);
            }
            if (dungeon.DragonClawShards > 0)
            {
                AddReward(dungeon.DragonClawShardType, dungeon.DragonClawShards);
            }
            foreach (var pair in dungeon.TicketDict)
            {
                AddReward(Game.System.EquipmentManager.TicketOf(pair.Key), pair.Value);
            }
            _rewardBox.SetActive(_rewardCellList.Count > 0);
        }

        private void AddReward(CurrencyType currencyType, double amount)
        {
            var cell = RewardCellComponent.SmallAuto.CreateForUI(_rewardRoot);
            cell.SetData(RewardHelper.Currency(currencyType, amount));
            cell.SetTooltipBelow(_rewardFloor);
            _rewardCellList.Add(cell);
        }

        private void ReleaseRewards()
        {
            for(int i = 0; i < _rewardCellList.Count; ++i)
            {
                RewardCellComponent.SmallAuto.Release(_rewardCellList[i]);
            }
            _rewardCellList.Clear();
        }

        private void ApplyStage(RunResult result)
        {
            var mode = DifficultyHelper.GetDifficulty(result.ModeIndex);
            _difficultyBadge.SetLabel(mode.Label, ColorHelper.Parse(mode.AccentColor));
            _stageLabel.SetText(DifficultyHelper.GetStageLabel(result.Stage));
            var boss = DifficultyHelper.IsBossStage(result.Stage);
            _bossBadge.SetActive(boss);
            _eliteBadge.SetActive(boss == false && DifficultyHelper.IsEliteStage(result.Stage));
            _damageButton.gameObject.SetActive(result.DamageList.Count > 0);

            _purifiedValue.SetText(Localization.GetString(LocalKey.Result_PurifiedValue, result.Purified));
            _scoreValue.SetText(Localization.GetString(LocalKey.Result_PurifyScore, Format.Compact(result.PurifyScore)));
            _rewardMultiplier.SetText(Localization.GetString(LocalKey.Result_RewardMultiplier, result.RewardMultiplier.ToString("0.#", global::System.Globalization.CultureInfo.InvariantCulture)));
            _killsValue.SetText(Format.Compact(result.Kills));
            _comboValue.SetText(Format.Compact(result.MaxCombo));

            var reward = result.StageReward;
            _goldValue.SetText(Localization.GetString(LocalKey.Result_GoldValue, Format.Compact(result.Earned + reward.ReachGold + reward.EnhanceGold)));
            if (_baseGold != null)
            {
                _baseGold.SetText(Localization.GetString(LocalKey.Result_BaseGold, Format.Compact(Math.Round(result.GoldRun + result.ClearBonus))));
            }
            var hasDiamond = result.DiamondRun > 0;
            _diamondIcon.SetActive(hasDiamond);
            _diamondValue.gameObject.SetActive(hasDiamond);
            _diamondValue.SetText(Localization.GetString(LocalKey.Result_DiamondValue, result.DiamondRun));
            var hasDragonClawShard = result.DragonClawShardRun > 0;
            _dragonClawShardIcon.gameObject.SetActive(hasDragonClawShard);
            _dragonClawShardIcon.sprite = CurrencyHelper.GetIcon(result.DragonClawShardType);
            _dragonClawShardValue.gameObject.SetActive(hasDragonClawShard);
            _dragonClawShardValue.SetText("+" + Format.Compact(result.DragonClawShardRun));
            var hasEnhanceShard = reward.EnhanceShards > 0;
            _enhanceShardIcon.gameObject.SetActive(hasEnhanceShard);
            _enhanceShardValue.gameObject.SetActive(hasEnhanceShard);
            if (hasEnhanceShard)
            {
                _enhanceShardIcon.sprite = CurrencyHelper.GetIcon(reward.EnhanceShardType);
                _enhanceShardValue.SetText("+" + Format.Compact(reward.EnhanceShards));
            }

            var skill = reward.ShardCard;
            _skillIcon.gameObject.SetActive(skill != AugmentKindType.None);
            _skillValue.gameObject.SetActive(skill != AugmentKindType.None && reward.Shards > 0);
            if (skill != AugmentKindType.None)
            {
                _skillIcon.sprite = ExclusiveWeapons.IsExclusive(skill) ? ShopHelper.WeaponShardIcon() : ShopHelper.SkillShardIcon();
                _skillTap.SetSkill(skill);
                _skillValue.SetText("+" + Format.Compact(reward.Shards));
            }

            var showRecommend = result.Cleared == false && result.RecommendedList.Count > 0;
            _recommendRow.SetActive(showRecommend);
            if (showRecommend)
            {
                _recommend.SetSkills(result.RecommendedList);
            }

            _firstClearRow.SetActive(result.Cleared && reward.NewMilestones > 0);
            _stageRewardReady.SetText(Localization.GetString(LocalKey.Result_StageRewardReady, reward.NewMilestones));
        }

        private void BuildChallengeEntries(RunResult result)
        {
            var dungeon = result.Dungeon;
            var name = DungeonHelper.Get(dungeon.DungeonType).Name;
            if (dungeon.DungeonType == DungeonType.Element)
            {
                name = name + " " + ElementHelper.Get(dungeon.Element).Name;
            }
            _entryList.Add(new ResultRowEntry
            {
                Label = Localization.GetString(LocalKey.Result_RowDungeon),
                Value = name,
            });
            _entryList.Add(new ResultRowEntry
            {
                Label = Localization.GetString(LocalKey.Result_RowReachedTier),
                Value = Localization.GetString(LocalKey.Dungeon_Step, dungeon.Tier),
                ValueColor = ColorHelper.Get(ColorType.FleetGold),
                Badge = dungeon.NewBestTier ? Localization.GetString(LocalKey.Result_NewRecord) : null,
            });
            switch (dungeon.DungeonType)
            {
                case DungeonType.Gold:
                    _entryList.Add(new ResultRowEntry
                    {
                        Label = Localization.GetString(LocalKey.Result_RowStackedGold),
                        Value = Localization.GetString(LocalKey.Result_GoldValue, Format.Compact(dungeon.Gold)),
                        ValueColor = ResultStatRowComponent.GoldColor,
                        ShowCurrencyIcon = true,
                        Currency = CurrencyType.Gold,
                    });
                    break;
                case DungeonType.Element:
                    _entryList.Add(new ResultRowEntry
                    {
                        Label = Localization.GetString(LocalKey.Result_RowDamageTotal),
                        Value = Format.Compact(dungeon.Score),
                    });
                    break;
                case DungeonType.Equipment:
                    _entryList.Add(new ResultRowEntry
                    {
                        Label = Localization.GetString(LocalKey.Result_RowMeteorBroken),
                        Value = Format.Compact(dungeon.Score),
                    });
                    break;
            }
        }

        private void BuildDungeonEntries(RunResult result)
        {
            BuildChallengeEntries(result);
        }

        private void SetTitle(string text, bool cleared)
        {
            _title.text = text;
            _title.color = cleared ? ClearTitle : FailTitle;
            SoundHelper.Play(cleared ? SoundEffectType.ResultVictory : SoundEffectType.ResultDefeat);
        }

        private void HandlePrimaryClicked()
        {
            if (_lobbyOnly)
            {
                OnClickBridge?.Invoke();
                return;
            }
            OnClickPrimary?.Invoke();
        }

        private void SetPrimary(string label, bool showArrow)
        {
            _lobbyOnly = false;
            _bridgeButton.gameObject.SetActive(true);
            _primaryButton.gameObject.SetActive(true);
            _primaryLabel.text = label;
        }

        private void ApplyEntries()
        {
            if (_dungeonBody.activeSelf == false)
            {
                return;
            }
            if (_scrollReady == false)
            {
                _scrollReady = true;
                _scroll.Initialize(this);
                return;
            }
            _scroll.Reload();
        }

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _entryList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var row = cell as ResultStatRowComponent;
            if (row == null || index < 0 || index >= _entryList.Count)
            {
                return;
            }
            row.SetData(_entryList[index]);
        }
    }
}
