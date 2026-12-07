using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using UnityEngine;
using Game.Utility;

namespace Game.System
{
    public class ElpisManager : BaseManager
    {
        private List<ElpisData> _recruitPoolList = new List<ElpisData>(12);

        private List<ElpisData> _unownedList = new List<ElpisData>(12);

        public event Action OnElpisChanged;

        public event Action<ElpisData, float> OnUltimateExecute;

        public ElpisRunState Run { get; } = new ElpisRunState();

        private int _sandboxElpisId;

        public int EquippedId => _sandboxElpisId != 0 ? _sandboxElpisId : CurrentSave().ElpisEquippedId;

        public void SetSandboxElpis(int id)
        {
            if (_sandboxElpisId == id)
            {
                return;
            }
            _sandboxElpisId = id;
            GameEvents.RaiseStatsInvalidated();
        }

        public int LastRecruitedId { get; private set; }

        public int FreeRecruits => CurrentSave().ElpisFreeRecruits;

        public const int NotOwned = -1;

        public ElpisData Equipped
        {
            get
            {
                var id = EquippedId;
                return id == 0 ? null : GameRoot.Instance.ElpisDataContainer.Get(id);
            }
        }

        public int PickId
        {
            get
            {
                var pick = CurrentSave().ElpisPickId;
                var elpis = GameRoot.Instance.ElpisDataContainer.Get(pick);
                if (elpis == null || IsPickable(elpis) == false)
                {
                    return DefaultPickId();
                }
                return pick;
            }
        }

        public bool IsPickable(ElpisData elpis)
        {
            return IsJoinElpis(elpis.Id) == false || IsOwned(elpis.Id) || IsFirstPickup(elpis.Id);
        }

        private bool IsFirstPickup(int id)
        {
            var save = CurrentSave();
            return save.ElpisRecruitPulls == 0 && save.ElpisPickId == id
                && GameRoot.Instance.ElpisRecruitConfigDataContainer.Data.FirstRecruitNewElpis;
        }

        public int ShardsOf(int id)
        {
            return CurrentSave().IdElpisShardDict.TryGetValue(id, out var shards) ? shards : 0;
        }

        public int StarUpCost(int id)
        {
            var elpisStarCostDataContainer = GameRoot.Instance.ElpisStarCostDataContainer;
            var stars = StarsOf(id);
            if (stars < 0 || stars >= elpisStarCostDataContainer.MaxStar)
            {
                return 0;
            }
            return GameRoot.Instance.ElpisStarCostDataContainer.CostToReach(stars + 1);
        }

        public long StarUpGold(int id)
        {
            var elpisStarCostDataContainer = GameRoot.Instance.ElpisStarCostDataContainer;
            var stars = StarsOf(id);
            if (stars < 0 || stars >= elpisStarCostDataContainer.MaxStar)
            {
                return 0;
            }
            return GameRoot.Instance.ElpisStarCostDataContainer.GoldToReach(stars + 1);
        }

        public bool CanStarUp(int id)
        {
            var cost = StarUpCost(id);
            return cost > 0 && ShardsOf(id) >= cost && GameManager.Instance.EconomyMgr.Gold >= StarUpGold(id);
        }

        public bool StarUp(int id)
        {
            var elpisStarCostDataContainer = GameRoot.Instance.ElpisStarCostDataContainer;
            if (CanStarUp(id) == false)
            {
                return false;
            }

            var save = CurrentSave();
            GameManager.Instance.EconomyMgr.TrySpendGold(StarUpGold(id));
            save.IdElpisShardDict[id] = ShardsOf(id) - StarUpCost(id);
            save.ElpisIdDict[id] = StarsOf(id) + 1;
            if (StarsOf(id) >= elpisStarCostDataContainer.MaxStar)
            {
                RefundShards(id, ShardsOf(id));
                save.IdElpisShardDict.Remove(id);
            }

            GameEvents.RaiseStatsInvalidated();
            OnElpisChanged?.Invoke();
            SaveNow();
            return true;
        }

        public double RecruitChance(ElpisData elpis)
        {
            var elpisRecruitConfigData = GameRoot.Instance.ElpisRecruitConfigDataContainer.Data;
            if (IsPickable(elpis) == false)
            {
                return 0.0;
            }

            BuildRecruitPool();
            var pickupChance = (double)elpisRecruitConfigData.PickupChance;
            var share = (1.0 - pickupChance) / _recruitPoolList.Count;
            return elpis.Id == PickId ? pickupChance + share : share;
        }

        public bool UsesFreeRecruit(int count)
        {
            return count == 1 && FreeRecruits > 0;
        }

        public void AddFreeRecruits(int count)
        {
            if (count <= 0)
            {
                return;
            }
            CurrentSave().ElpisFreeRecruits += count;
            OnElpisChanged?.Invoke();
            SaveNow();
        }

        public int PullCost(int count)
        {
            var elpisRecruitConfigData = GameRoot.Instance.ElpisRecruitConfigDataContainer.Data;
            return count == 10 ? elpisRecruitConfigData.Pull10Cost : elpisRecruitConfigData.PullCost;
        }

        public int StarsOf(int id)
        {
            var elpisStarCostDataContainer = GameRoot.Instance.ElpisStarCostDataContainer;
            if (CurrentSave().ElpisIdDict.TryGetValue(id, out var stars) == false)
            {
                return NotOwned;
            }
            return Mathf.Clamp(stars, 0, elpisStarCostDataContainer.MaxStar);
        }

        private readonly List<int> _acquiredList = new List<int>(4);

        public bool HasNew => CurrentSave().ElpisNewSet.Count > 0;

        public bool HasAcquired => _acquiredList.Count > 0;

        public bool TakeAcquired(out int id)
        {
            id = 0;
            if (_acquiredList.Count == 0)
            {
                return false;
            }
            id = _acquiredList[0];
            _acquiredList.RemoveAt(0);
            return true;
        }

        public void DropAcquired(int id)
        {
            _acquiredList.Remove(id);
        }

        public bool HasPending => CurrentSave().ElpisPendingSet.Count > 0;

        public int FirstPending()
        {
            foreach (var id in CurrentSave().ElpisPendingSet)
            {
                return id;
            }
            return 0;
        }

        public bool IsPending(int id)
        {
            return CurrentSave().ElpisPendingSet.Contains(id);
        }

        public void Hold(int id)
        {
            if (IsOwned(id) || CurrentSave().ElpisPendingSet.Add(id) == false)
            {
                return;
            }
            SaveNow();
            OnElpisChanged?.Invoke();
        }

        public bool AcquirePending(int id)
        {
            if (CurrentSave().ElpisPendingSet.Remove(id) == false)
            {
                return false;
            }
            Grant(id);
            SaveNow();
            return true;
        }

        public void ClearNew()
        {
            var save = CurrentSave();
            if (save.ElpisNewSet.Count == 0)
            {
                return;
            }
            save.ElpisNewSet.Clear();
            SaveNow();
        }

        public bool HasAnyOwned()
        {
            var elpisDataContainer = GameRoot.Instance.ElpisDataContainer;
            var roster = elpisDataContainer.AllValueList;
            for(int i = 0; i < roster.Count; ++i)
            {
                if (IsOwned(roster[i].Id))
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsOwned(int id)
        {
            return StarsOf(id) >= 0;
        }

        public int EffectiveStars(int id)
        {
            return Math.Max(0, StarsOf(id));
        }

        public int LevelOf(int id)
        {
            if (IsOwned(id) == false)
            {
                return 1;
            }
            return CurrentSave().IdElpisLevelDict.TryGetValue(id, out var level) ? Math.Max(1, level) : 1;
        }

        public int HighestLevel()
        {
            var best = 1;
            foreach (var id in CurrentSave().ElpisIdDict.Keys)
            {
                best = Math.Max(best, LevelOf(id));
            }
            return best;
        }

        public ElementType ElementOf(int id)
        {
            return GameRoot.Instance.ElpisDataContainer.Get(id).ElementType;
        }

        public int LevelCapOf(int id)
        {
            return LevelCapAt(EffectiveStars(id));
        }

        public int LevelCapAt(int stars)
        {
            return GrowthRules.LevelCapAt(stars);
        }

        public int LevelUpCost(int id)
        {
            return GrowthRules.LevelUpCost(LevelOf(id));
        }

        public bool CanLevelUp(int id)
        {
            if (IsOwned(id) == false || LevelOf(id) >= LevelCapOf(id))
            {
                return false;
            }
            return GameManager.Instance.EconomyMgr.Amount(CurrencyType.Gold) >= LevelUpCost(id);
        }

        public bool LevelUp(int id)
        {
            if (CanLevelUp(id) == false)
            {
                return false;
            }
            if (GameManager.Instance.EconomyMgr.TrySpendGold(LevelUpCost(id)) == false)
            {
                return false;
            }
            CurrentSave().IdElpisLevelDict[id] = LevelOf(id) + 1;
            GameManager.Instance.MissionMgr.Record(MissionGoalType.ElpisLevelUp);
            GameEvents.RaiseStatsInvalidated();
            OnElpisChanged?.Invoke();
            SaveNow();
            return true;
        }

        public double GrowthMultiplier(int id)
        {
            return GrowthRules.Multiplier(LevelOf(id), EffectiveStars(id));
        }

        public double Firepower(ElpisData elpis)
        {
            return GameRoot.Instance.ElpisStatConfigDataContainer.Data.BaseFirepower * GrowthMultiplier(elpis.Id);
        }

        public double MaxHp(ElpisData elpis)
        {
            return GameRoot.Instance.ElpisStatConfigDataContainer.Data.BaseMaxHp * GrowthMultiplier(elpis.Id);
        }

        public float UltimatePower(ElpisData elpis)
        {
            return (float)GrowthMultiplier(elpis.Id);
        }

        public static float UtilityPower(float power)
        {
            var ultimateConfigData = GameRoot.Instance.UltimateConfigDataContainer.Data;
            var fraction = ultimateConfigData.UtilityPowerFraction;
            return 1f + (power - 1f) * fraction;
        }

        public List<string> LinesOf(int id, ElpisLineType lineType)
        {
            var result = new List<string>(4);
            var rows = GameRoot.Instance.ElpisLineDataContainer.GetElpis(id);
            for(int i = 0; rows != null && i < rows.Count; ++i)
            {
                if (rows[i].LineType == lineType)
                {
                    result.Add(rows[i].Text);
                }
            }
            return result;
        }

        public ElpisProfileData ProfileOf(int id)
        {
            return GameRoot.Instance.ElpisProfileDataContainer.GetElpis(id);
        }

        public IReadOnlyList<ElpisBondData> BondsOf(int id)
        {
            return GameRoot.Instance.ElpisBondDataContainer.GetElpis(id);
        }

        public int BondOpenStar(int id)
        {
            return IsOwned(id) ? StarsOf(id) : 0;
        }

        public bool HasUnreadBond(int id)
        {
            var rows = BondsOf(id);
            if (rows == null || IsOwned(id) == false)
            {
                return false;
            }
            CurrentSave().ElpisBondReadDict.TryGetValue(id, out var read);
            var open = StarsOf(id);
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].Star <= open && rows[i].Star > read)
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasUnreadBondAny()
        {
            var all = GameRoot.Instance.ElpisDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                if (HasUnreadBond(all[i].Id))
                {
                    return true;
                }
            }
            return false;
        }

        public void MarkBondsRead(int id)
        {
            if (HasUnreadBond(id) == false)
            {
                return;
            }
            CurrentSave().ElpisBondReadDict[id] = StarsOf(id);
            SaveNow();
            OnElpisChanged?.Invoke();
        }

        public const int SubSlotCount = 2;

        private readonly List<int> _squadList = new List<int>(SubSlotCount + 1);

        public bool SquadOpen => GameManager.Instance.UnlockMgr.IsUnlocked(SystemUnlockType.Formation);

        public int SquadRuns(int id)
        {
            return CurrentSave().SquadRunDict.TryGetValue(id, out var runs) ? runs : 0;
        }

        public void CountSquadRun(int id)
        {
            var dict = CurrentSave().SquadRunDict;
            dict.TryGetValue(id, out var runs);
            dict[id] = runs + 1;
            SaveNow();
        }

        public int SubAt(int slot)
        {
            var subs = CurrentSave().SquadSubIdList;
            return slot >= 0 && slot < subs.Count ? subs[slot] : 0;
        }

        public IReadOnlyList<int> Squad()
        {
            _squadList.Clear();
            _squadList.Add(EquippedId);
            for(int slot = 0; SquadOpen && _sandboxElpisId == 0 && slot < SubSlotCount; ++slot)
            {
                if (SubAt(slot) != 0)
                {
                    _squadList.Add(SubAt(slot));
                }
            }
            return _squadList;
        }

        public double SubRate(int id)
        {
            return GameRoot.Instance.GrowthStarDataContainer.Get(Math.Max(0, StarsOf(id))).SubRate;
        }

        public bool SetSub(int slot, int id)
        {
            var save = CurrentSave();
            if (slot < 0 || slot >= SubSlotCount || (id != 0 && IsOwned(id) == false))
            {
                return false;
            }
            if (id == save.ElpisEquippedId)
            {
                return false;
            }
            var other = save.SquadSubIdList.IndexOf(id);
            if (id != 0 && other >= 0)
            {
                save.SquadSubIdList[other] = SubAt(slot);
            }
            save.SquadSubIdList[slot] = id;
            SquadChanged();
            return true;
        }

        private void SquadChanged()
        {
            GameEvents.RaiseStatsInvalidated();
            OnElpisChanged?.Invoke();
            SaveNow();
        }

        public bool Equip(int id)
        {
            if (IsOwned(id) == false)
            {
                return false;
            }

            var save = CurrentSave();
            if (save.ElpisEquippedId == id)
            {
                return false;
            }

            var sub = save.SquadSubIdList.IndexOf(id);
            if (sub >= 0)
            {
                save.SquadSubIdList[sub] = save.ElpisEquippedId;
            }
            save.ElpisEquippedId = id;
            GameEvents.RaiseStatsInvalidated();
            OnElpisChanged?.Invoke();
            SaveNow();
            return true;
        }

        public bool SetPick(int id)
        {
            var elpis = GameRoot.Instance.ElpisDataContainer.Get(id);
            if (elpis == null || IsPickable(elpis) == false)
            {
                return false;
            }

            var save = CurrentSave();
            if (save.ElpisPickId == id)
            {
                return false;
            }

            save.ElpisPickId = id;
            OnElpisChanged?.Invoke();
            SaveNow();
            return true;
        }

        public GrantResult Grant(int id)
        {
            var elpisRecruitConfigData = GameRoot.Instance.ElpisRecruitConfigDataContainer.Data;
            var result = new GrantResult { Id = id };
            if (GameRoot.Instance.ElpisDataContainer.Get(id) == null)
            {
                return result;
            }

            if (IsOwned(id))
            {
                result.IsDuplicate = true;
                AddShards(id, elpisRecruitConfigData.DuplicateShard, result);
            }
            else
            {
                Own(id, result);
            }

            result.Stars = EffectiveStars(id);
            GameEvents.RaiseStatsInvalidated();
            OnElpisChanged?.Invoke();
            return result;
        }

        public GrantResult GrantShards(int id, int amount)
        {
            var result = new GrantResult { Id = id, IsShardBundle = true };
            if (GameRoot.Instance.ElpisDataContainer.Get(id) == null || amount <= 0)
            {
                return result;
            }

            AddShards(id, amount, result);
            result.Stars = EffectiveStars(id);
            GameEvents.RaiseStatsInvalidated();
            OnElpisChanged?.Invoke();
            return result;
        }

        private void Own(int id, GrantResult result)
        {
            var save = CurrentSave();
            save.ElpisIdDict[id] = 0;
            save.IdElpisLevelDict[id] = 1;
            save.ElpisNewSet.Add(id);
            _acquiredList.Add(id);
            result.IsNew = true;
        }

        private void AddShards(int id, int amount, GrantResult result)
        {
            var elpisStarCostDataContainer = GameRoot.Instance.ElpisStarCostDataContainer;
            var elpisRecruitConfigData = GameRoot.Instance.ElpisRecruitConfigDataContainer.Data;
            result.Shards += amount;
            if (IsOwned(id) && StarsOf(id) >= elpisStarCostDataContainer.MaxStar)
            {
                result.Overflow = true;
                result.RefundDiamond += RefundShards(id, amount);
                return;
            }

            var save = CurrentSave();
            var shards = ShardsOf(id) + amount;
            var toOwn = elpisRecruitConfigData.ShardToOwn;
            if (IsOwned(id) == false && shards >= toOwn)
            {
                shards -= toOwn;
                Own(id, result);
            }
            save.IdElpisShardDict[id] = shards;
        }

        private int RefundShards(int id, int amount)
        {
            var elpisRecruitConfigData = GameRoot.Instance.ElpisRecruitConfigDataContainer.Data;
            if (amount <= 0)
            {
                return 0;
            }
            var diamond = amount * elpisRecruitConfigData.OverflowDiamondPerShard;
            GameManager.Instance.EconomyMgr.AddDiamond(diamond);
            return diamond;
        }

        private void SetProgress(GrantResult result)
        {
            var elpisRecruitConfigData = GameRoot.Instance.ElpisRecruitConfigDataContainer.Data;
            result.Progress = ShardsOf(result.Id);
            result.ProgressMax = IsOwned(result.Id) ? StarUpCost(result.Id) : elpisRecruitConfigData.ShardToOwn;
        }

        public List<GrantResult> PullGacha(int count, bool free = false, bool forceTop = false)
        {
            var elpisRecruitConfigData = GameRoot.Instance.ElpisRecruitConfigDataContainer.Data;
            if (count <= 0)
            {
                return null;
            }

            var save = CurrentSave();
            if (free == false && UsesFreeRecruit(count))
            {
                save.ElpisFreeRecruits--;
            }
            else if (free == false && GameManager.Instance.EconomyMgr.TrySpendDiamond(PullCost(count)) == false)
            {
                return null;
            }

            var pick = PickId;
            BuildRecruitPool();
            var shardRows = GameRoot.Instance.ElpisRecruitShardDataContainer.AllValueList;
            var elpisChance = elpisRecruitConfigData.RecruitElpisChance;
            var results = new List<GrantResult>(count);
            var gotElpis = false;
            var firstNew = 0;
            if (elpisRecruitConfigData.FirstRecruitNewElpis && save.ElpisRecruitPulls <= 1)
            {
                var fixedId = save.ElpisRecruitPulls == 0 ? elpisRecruitConfigData.FirstRecruitElpisId : 0;
                firstNew = fixedId != 0 && IsOwned(fixedId) == false ? fixedId : UnownedRecruit(pick);
            }
            save.ElpisRecruitPulls++;

            for(int i = 0; i < count; ++i)
            {
                var guarantee = i == count - 1 && gotElpis == false && (count == 10 || forceTop);
                if (i == 0 && firstNew != 0)
                {
                    gotElpis = true;
                    var first = Grant(firstNew);
                    first.Guaranteed = true;
                    SetProgress(first);
                    results.Add(first);
                    LastRecruitedId = firstNew;
                    continue;
                }
                if (guarantee || RandomUtil.Chance(elpisChance))
                {
                    var elpisId = guarantee ? pick : RollRecruit(pick);
                    gotElpis = true;
                    var granted = Grant(elpisId);
                    granted.Guaranteed = guarantee;
                    SetProgress(granted);
                    results.Add(granted);
                    LastRecruitedId = elpisId;
                    continue;
                }

                var owner = RollRecruit(pick);
                var amount = RandomUtil.PickWeighted(shardRows, row => row.Weight).Amount;
                var shards = GrantShards(owner, amount);
                SetProgress(shards);
                results.Add(shards);
                LastRecruitedId = owner;
            }

            SaveNow();
            return results;
        }

        public bool IsReady
        {
            get
            {
                var ultimateConfigData = GameRoot.Instance.UltimateConfigDataContainer.Data;
                return Equipped != null && Run.Gauge >= ultimateConfigData.GaugeFull;
            }
        }

        public float ChargeRatio
        {
            get
            {
                var ultimateConfigData = GameRoot.Instance.UltimateConfigDataContainer.Data;
                if (Equipped == null)
                {
                    return 0f;
                }
                return Mathf.Clamp01(Run.Gauge / ultimateConfigData.GaugeFull);
            }
        }

        public void BeginRun()
        {
            Run.Reset();
        }

        public void EndRun()
        {
            var hadBuff = Run.HasBuff;
            Run.Reset();
            if (hadBuff)
            {
                GameEvents.RaiseStatsInvalidated();
            }
        }

        public void TickRun(float dt)
        {
            var ultimateConfigData = GameRoot.Instance.UltimateConfigDataContainer.Data;
            var eq = Equipped;
            if (eq == null)
            {
                return;
            }

            if (Run.BuffRemain > 0f)
            {
                Run.BuffRemain -= dt;
                if (Run.BuffRemain <= 0f)
                {
                    Run.ClearBuff();
                    GameEvents.RaiseStatsInvalidated();
                }
            }

            AddGauge((float)(ultimateConfigData.GaugeFull / ultimateConfigData.ChargeSeconds * ChargeMultiplier() * dt));
            if (Run.Invuln > 0f)
            {
                Run.Invuln -= dt;
            }
        }

        public void FillGauge()
        {
            var ultimateConfigData = GameRoot.Instance.UltimateConfigDataContainer.Data;
            Run.Gauge = Math.Max(Run.Gauge, ultimateConfigData.GaugeFull);
        }

        public bool TryCast()
        {
            var eq = Equipped;
            if (eq == null || IsReady == false)
            {
                return false;
            }

            Run.Gauge = 0f;
            ExecuteUltimate(eq, UltimatePower(eq));
            return true;
        }

        public void ApplyRunBuff(StatSnapshot s)
        {
            if (Run.BuffFire > 0f)
            {
                s.FireMultiplier *= Run.BuffFire;
            }
            if (Run.BuffSpeed > 0f)
            {
                s.MoveSpeed = JsMath.Round(s.MoveSpeed * Run.BuffSpeed);
            }
        }

        protected override void OnInitialize()
        {
            EnsureDefaults();
            GameEvents.OnSaveLoaded += HandleSaveLoaded;
        }

        protected override void OnDispose()
        {
            GameEvents.OnSaveLoaded -= HandleSaveLoaded;
            _sandboxElpisId = 0;
            OnElpisChanged = null;
            OnUltimateExecute = null;
        }

        public void AddGaugeFlat(float amount)
        {
            AddGauge(amount);
        }

        private void AddGauge(float amount)
        {
            var ultimateConfigData = GameRoot.Instance.UltimateConfigDataContainer.Data;
            var full = ultimateConfigData.GaugeFull;
            if (amount <= 0f || Run.Gauge >= full)
            {
                return;
            }
            Run.Gauge = Math.Min(full, Run.Gauge + amount);
        }

        private void HandleSaveLoaded()
        {
            EnsureDefaults();
            Run.Reset();
            OnElpisChanged?.Invoke();
        }

        private void EnsureDefaults()
        {
            var elpisRecruitConfigData = GameRoot.Instance.ElpisRecruitConfigDataContainer.Data;
            var save = CurrentSave();
            if (save.ElpisIdDict == null)
            {
                save.ElpisIdDict = new Dictionary<int, int>();
            }
            if (save.IdElpisLevelDict == null)
            {
                save.IdElpisLevelDict = new Dictionary<int, int>();
            }
            if (save.IdElpisShardDict == null)
            {
                save.IdElpisShardDict = new Dictionary<int, int>();
            }

            var elpisDataContainer = GameRoot.Instance.ElpisDataContainer;
            DropRemoved(save.ElpisIdDict, elpisDataContainer);
            DropRemoved(save.IdElpisLevelDict, elpisDataContainer);
            DropRemoved(save.IdElpisShardDict, elpisDataContainer);
            save.ElpisPendingSet?.RemoveWhere(id => elpisDataContainer.ContainsKey(id) == false);
            if (save.ElpisEquippedId != 0 && elpisDataContainer.ContainsKey(save.ElpisEquippedId) == false)
            {
                save.ElpisEquippedId = 0;
            }
            if (save.ElpisPickId != 0 && elpisDataContainer.ContainsKey(save.ElpisPickId) == false)
            {
                save.ElpisPickId = 0;
            }
            if (save.SquadSubIdList != null)
            {
                for(int i = 0; i < save.SquadSubIdList.Count; ++i)
                {
                    if (save.SquadSubIdList[i] != 0 && elpisDataContainer.ContainsKey(save.SquadSubIdList[i]) == false)
                    {
                        save.SquadSubIdList[i] = 0;
                    }
                }
            }

            var startId = elpisRecruitConfigData.StartElpisId;
            if (IsOwned(startId) == false)
            {
                save.ElpisIdDict[startId] = 0;
                save.IdElpisLevelDict[startId] = 1;
            }
            if (save.ElpisEquippedId == 0 || IsOwned(save.ElpisEquippedId) == false)
            {
                save.ElpisEquippedId = startId;
            }
            if (save.SquadSubIdList == null)
            {
                save.SquadSubIdList = new List<int>(SubSlotCount);
            }
            while (save.SquadSubIdList.Count < SubSlotCount)
            {
                save.SquadSubIdList.Add(0);
            }
            for(int slot = 0; slot < save.SquadSubIdList.Count; ++slot)
            {
                var id = save.SquadSubIdList[slot];
                if (id != 0 && (IsOwned(id) == false || id == save.ElpisEquippedId || save.SquadSubIdList.IndexOf(id) != slot))
                {
                    save.SquadSubIdList[slot] = 0;
                }
            }
            if (save.ElpisPickId == 0)
            {
                save.ElpisPickId = DefaultPickId();
            }
        }

        private static void DropRemoved(Dictionary<int, int> dict, ElpisDataContainer container)
        {
            var gone = new List<int>(2);
            foreach (var id in dict.Keys)
            {
                if (container.ContainsKey(id) == false)
                {
                    gone.Add(id);
                }
            }
            for(int i = 0; i < gone.Count; ++i)
            {
                dict.Remove(gone[i]);
            }
        }

        private int DefaultPickId()
        {
            var elpisDataContainer = GameRoot.Instance.ElpisDataContainer;
            var all = elpisDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                if (IsPickable(all[i]))
                {
                    return all[i].Id;
                }
            }
            return 0;
        }

        private bool IsJoinElpis(int id)
        {
            var stages = GameRoot.Instance.StageDataContainer.AllValueList;
            for(int i = 0; i < stages.Count; ++i)
            {
                if (stages[i].JoinElpisId == id)
                {
                    return true;
                }
            }
            return false;
        }

        private void BuildRecruitPool()
        {
            var elpisDataContainer = GameRoot.Instance.ElpisDataContainer;
            _recruitPoolList.Clear();
            var all = elpisDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                if (IsPickable(all[i]))
                {
                    _recruitPoolList.Add(all[i]);
                }
            }
        }

        public void SetFirstPickup()
        {
            var save = CurrentSave();
            if (save.ElpisRecruitPulls != 0 || GameRoot.Instance.ElpisRecruitConfigDataContainer.Data.FirstRecruitNewElpis == false)
            {
                return;
            }
            var pick = PickId;
            if (IsOwned(pick) == false)
            {
                return;
            }
            var fresh = UnownedRecruit(pick);
            if (fresh != 0)
            {
                save.ElpisPickId = fresh;
                OnElpisChanged?.Invoke();
                SaveNow();
            }
        }

        private int UnownedRecruit(int pickId)
        {
            if (IsOwned(pickId) == false)
            {
                return pickId;
            }
            _unownedList.Clear();
            var all = GameRoot.Instance.ElpisDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                if (IsOwned(all[i].Id) == false && IsPending(all[i].Id) == false)
                {
                    _unownedList.Add(all[i]);
                }
            }
            return _unownedList.Count > 0 ? RandomUtil.Pick(_unownedList).Id : 0;
        }

        private int RollRecruit(int pickId)
        {
            var elpisRecruitConfigData = GameRoot.Instance.ElpisRecruitConfigDataContainer.Data;
            var pickupChance = elpisRecruitConfigData.PickupChance;
            if (RandomUtil.Chance(pickupChance))
            {
                return pickId;
            }
            return RandomUtil.Pick(_recruitPoolList).Id;
        }

        private double ChargeMultiplier()
        {
            var gem = GameManager.Instance.EquipmentMgr.Rate(CoreEffectType.UltimateCharge);
            return (1.0 + gem) * (1.0 + Run.ChargeBonus);
        }

        private void ExecuteUltimate(ElpisData elpis, float power)
        {
            OnUltimateExecute?.Invoke(elpis, power);
        }

        private SaveData CurrentSave()
        {
            return GameManager.Instance.SaveMgr.Data;
        }

        private void SaveNow()
        {
            GameManager.Instance.SaveMgr.Save();
        }
    }
}
