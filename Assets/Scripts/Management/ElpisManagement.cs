using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public class ElpisManagement
        : GameBaseManagement
        , ElpisWindow.IListener
        , ElpisDetailWindow.IListener
        , ElpisGachaWindow.IListener
        , ElpisCinemaWindow.IListener
    {


        public void OpenElpisWindow()
        {
            var window = GetWindow(ElpisWindow.Key);
            if (window == null || window.IsOpen())
            {
                return;
            }

            GameManager.Instance.ElpisMgr.ClearNew();
            window.Open(this);
            Get<LobbyManagement>()?.ShowCurrencies(window);
        }

        public void CloseElpisWindow()
        {
            CloseWindow(ElpisDetailPopup.Key);
            CloseWindow(ElpisGachaWindow.Key);
            CloseWindow(ElpisDetailWindow.Key);
            CloseWindow(ElpisWindow.Key);
        }

        public void OpenElpisGachaWindow()
        {
            var window = GetWindow(ElpisGachaWindow.Key);
            if (window == null || window.IsOpen())
            {
                return;
            }

            GameManager.Instance.ElpisMgr.SetFirstPickup();
            window.Open(this);
        }

        public bool CloseElpisGachaWindow()
        {
            var window = GetWindow(ElpisGachaWindow.Key, false);
            if (window == null || window.IsOpen() == false)
            {
                return false;
            }
            window.Close();
            return true;
        }

        public bool CloseElpisDetailWindow()
        {
            var window = GetWindow(ElpisDetailWindow.Key, false);
            if (window == null || window.IsOpen() == false)
            {
                return false;
            }
            window.Close();
            return true;
        }

        public void OpenElpisDetailWindow(int id)
        {
            if (ElpisHelper.Get(id) == null)
            {
                return;
            }
            GetWindow(ElpisDetailWindow.Key)?.Open(this, id);
        }

        public void RefreshElpisCurrency()
        {
            var window = GetWindow(ElpisWindow.Key, false);
            if (window != null && window.IsOpen())
            {
                window.RefreshCurrency();
            }
            var detail = GetWindow(ElpisDetailWindow.Key, false);
            if (detail != null && detail.IsOpen())
            {
                detail.RefreshCurrency();
            }
        }

        protected override void AddWindows()
        {
            base.AddWindows();
            RegisterWindow(ElpisWindow.Key, WindowType.Normal);
            RegisterWindow(ElpisGachaWindow.Key, WindowType.Normal);
            RegisterWindow(ElpisDetailWindow.Key, WindowType.Normal);
            RegisterWindow(ElpisDetailPopup.Key, WindowType.Popup);
            RegisterWindow(ElpisCinemaWindow.Key, WindowType.GlobalPopup);
            RegisterWindow(RecruitRatesPopup.Key, WindowType.Popup);
        }

        public void RefreshElpisWindow()
        {
            var window = GetWindow(ElpisWindow.Key, false);
            if (window != null && window.IsOpen())
            {
                window.Refresh();
            }

            var detail = GetWindow(ElpisDetailWindow.Key, false);
            if (detail != null && detail.IsOpen())
            {
                detail.Refresh();
            }

            var popup = GetWindow(ElpisDetailPopup.Key, false);
            if (popup != null && popup.IsOpen())
            {
                popup.Refresh();
            }

            var gacha = GetWindow(ElpisGachaWindow.Key, false);
            if (gacha == null || gacha.IsOpen() == false)
            {
                return;
            }
            gacha.Refresh();
        }

        void ElpisDetailWindow.IListener.OnClickEquip(int id)
        {
            if (Ready() == false || id == 0)
            {
                return;
            }
            Equip(id);
        }

        void ElpisDetailWindow.IListener.OnClickAcquire(int id)
        {
            var elpisManager = GameManager.Instance.ElpisMgr;
            if (Ready() == false || elpisManager.AcquirePending(id) == false)
            {
                return;
            }
            elpisManager.DropAcquired(id);
            RefreshElpisWindow();
            Get<LobbyManagement>().ShowElpisAcquire(id);
        }

        private void Equip(int id)
        {
            if (ElpisHelper.IsOwned(id) == false)
            {
                ShowToast(ElpisHelper.ZoneSourceText(id), ColorType.Red);
                return;
            }

            if (GameManager.Instance.ElpisMgr.EquippedId == id)
            {
                ShowAlreadyPlaced();
                return;
            }

            if (GameManager.Instance.ElpisMgr.Equip(id) == false)
            {
                ShowToast(Localization.GetString(LocalKey.Elpis_EquipFailed), ColorType.Red);
                return;
            }

            RefreshElpisWindow();
            ShowPlaced(FormationComponent.MainSlot);
        }

        private void ShowAlreadyPlaced()
        {
            ShowToast(Localization.GetString(LocalKey.Formation_AlreadyPlacedToast), ColorType.Amber);
        }

        private void ShowPlaced(int slot)
        {
            var key = slot == FormationComponent.MainSlot ? LocalKey.Formation_Main
                : slot == 0 ? LocalKey.Formation_SlotLeft : LocalKey.Formation_SlotRight;
            ShowToast(Localization.GetString(LocalKey.Formation_PlacedToast, Localization.GetString(key)), ColorType.ElpisEquip);
        }

        void ElpisDetailWindow.IListener.OnClickLevelUp(int id)
        {
            if (Ready() == false || ElpisHelper.IsOwned(id) == false)
            {
                return;
            }

            var gainBefore = StatGainHelper.CaptureElpis(id, false);
            if (GameManager.Instance.ElpisMgr.LevelUp(id) == false)
            {
                ShowCostToast(CostText.Cost(LocalKey.Toast_NotEnoughGoldPrice, CurrencyType.Gold,
                    Format.Compact(ElpisHelper.GetLevelUpCost(id))), ColorType.Red);
                return;
            }

            RefreshElpisWindow();
            StatGainHelper.Play(gainBefore);
        }

        void ElpisDetailWindow.IListener.OnClickEquipment(EquipmentPartType part)
        {
            Get<EquipmentManagement>()?.OpenEquipment(part);
        }

        void ElpisWindow.IListener.OnClickFormation(int slot)
        {
            var elpis = GameManager.Instance.ElpisMgr;
            if (Ready() == false)
            {
                return;
            }
            if (slot != FormationComponent.MainSlot && elpis.SquadOpen == false)
            {
                ShowLockedToast(SystemUnlockType.Formation);
                return;
            }
            var seated = slot == FormationComponent.MainSlot ? elpis.EquippedId : elpis.SubAt(slot);
            if (seated == 0)
            {
                ShowToast(Localization.GetString(LocalKey.Formation_EmptyHint), ColorType.Amber);
                return;
            }
            OpenElpisDetailWindow(seated);
        }

        void ElpisDetailWindow.IListener.OnClickUnequipAt(int slot)
        {
            UnequipAt(slot);
        }

        void ElpisWindow.IListener.OnClickUnequipAt(int slot)
        {
            UnequipAt(slot);
        }

        private void UnequipAt(int slot)
        {
            if (Ready() == false || slot < 0 || GameManager.Instance.ElpisMgr.SetSub(slot, 0) == false)
            {
                return;
            }
            RefreshElpisWindow();
        }

        void ElpisWindow.IListener.OnClickEquipAt(int slot, int id)
        {
            EquipAt(slot, id);
        }

        private void EquipAt(int slot, int id)
        {
            var elpis = GameManager.Instance.ElpisMgr;
            if (Ready() == false || id == 0)
            {
                return;
            }
            if (slot == FormationComponent.MainSlot)
            {
                Equip(id);
                return;
            }
            if (id == elpis.EquippedId)
            {
                var seated = elpis.SubAt(slot);
                if (seated != 0)
                {
                    Equip(seated);
                }
                return;
            }
            if (elpis.SubAt(slot) == id)
            {
                ShowAlreadyPlaced();
                return;
            }
            if (elpis.SetSub(slot, id))
            {
                RefreshElpisWindow();
                ShowPlaced(slot);
            }
        }

        void ElpisDetailWindow.IListener.OnClickWeapon(int id)
        {
            Get<SkillCardManagement>()?.OpenDetail(ExclusiveWeapons.SkillOf(id));
        }

        void ElpisDetailWindow.IListener.OnClickWeaponNode(Vector2 screenPoint, Sprite icon, string nameText, string descText)
        {
            ShowTooltip(screenPoint, icon, nameText, descText);
        }

        void ElpisDetailWindow.IListener.OnClickStarUp(int id)
        {
            if (Ready() == false)
            {
                return;
            }
            var gainBefore = StatGainHelper.CaptureElpis(id, true);
            if (GameManager.Instance.ElpisMgr.StarUp(id) == false)
            {
                return;
            }

            GameEvents.RaiseCurrencyChanged();
            RefreshElpisWindow();
            StatGainHelper.Play(gainBefore);
        }

        public void OpenProfile(int id)
        {
            if (GameManager.Instance.ElpisMgr.ProfileOf(id) == null)
            {
                return;
            }
            var popup = GetWindow(ElpisDetailPopup.Key);
            if (popup == null)
            {
                return;
            }
            popup.Open(id, ElpisDetailPopup.ProfileTab);
        }

        void ElpisDetailWindow.IListener.OnClickInfo(int id)
        {
            if (ElpisHelper.Get(id) == null)
            {
                return;
            }

            var popup = GetWindow(ElpisDetailPopup.Key);
            if (popup == null)
            {
                return;
            }
            if (popup.IsOpen())
            {
                popup.Close();
            }
            popup.Open(id);
        }

        void ElpisWindow.IListener.OnClickRecruit()
        {
            if (SystemUnlockHelper.IsUnlocked(SystemUnlockType.ElpisRecruit) == false)
            {
                ShowLockedToast(SystemUnlockType.ElpisRecruit);
                return;
            }
            OpenElpisGachaWindow();
        }

        void ElpisWindow.IListener.OnClickCard(int id)
        {
            OpenElpisDetailWindow(id);
        }

        void ElpisDetailWindow.IListener.OnClickNeighbor(int id, int direction)
        {
            var window = GetWindow(ElpisWindow.Key, false);
            if (window != null)
            {
                OpenElpisDetailWindow(window.Neighbor(id, direction));
            }
        }

        void ElpisWindow.IListener.OnClickLocked(SystemUnlockType unlockType)
        {
            ShowLockedToast(unlockType);
        }

        void ElpisDetailWindow.IListener.OnClickLocked(SystemUnlockType unlockType)
        {
            ShowLockedToast(unlockType);
        }

        void ElpisDetailWindow.IListener.OnClickEquipAt(int slot, int id)
        {
            EquipAt(slot, id);
        }

        void ElpisGachaWindow.IListener.OnClickRates()
        {
            OpenRates(LocalKey.Recruit_RatesTitle, ElpisHelper.RateNotes(), ElpisHelper.RateEntries());
        }

        public void OpenRates(LocalKey title, string notes, IReadOnlyList<RecruitRateEntry> entries, string subtitle = null)
        {
            var popup = GetWindow(RecruitRatesPopup.Key);
            if (popup == null || popup.IsOpen())
            {
                return;
            }
            popup.Open(title, notes, entries, subtitle);
        }

        public void OpenLeveledRates(LocalKey title, string notes, int maxLevel, int level,
            global::System.Func<int, IReadOnlyList<RecruitRateEntry>> entriesOf)
        {
            var popup = GetWindow(RecruitRatesPopup.Key);
            if (popup == null || popup.IsOpen())
            {
                return;
            }
            popup.OpenLeveled(title, notes, maxLevel, level, entriesOf);
        }

        void ElpisGachaWindow.IListener.OnChangePick(int id)
        {
            if (Ready() == false)
            {
                return;
            }

            if (GameManager.Instance.ElpisMgr.SetPick(id) == false)
            {
                ShowToast(Localization.GetString(LocalKey.Elpis_CannotChangePick), ColorType.Amber);
                return;
            }
            RefreshElpisWindow();
        }

        void ElpisGachaWindow.IListener.OnClickPull(int count)
        {
            Pull(count);
        }

        void ElpisCinemaWindow.IListener.OnCineFinished()
        {
            CloseWindow(ElpisCinemaWindow.Key);
            RefreshElpisWindow();
        }

        CurrencyType ElpisCinemaWindow.IListener.AgainCurrency(int pullCount)
        {
            return CurrencyType.Diamond;
        }

        int ElpisCinemaWindow.IListener.AgainCost(int pullCount)
        {
            return ShopGacha.PullCost(ShopGachaType.Elpis, pullCount);
        }

        void ElpisCinemaWindow.IListener.OnClickAgain(int pullCount)
        {
            Pull(pullCount);
        }

        private void Pull(int count)
        {
            if (Ready() == false)
            {
                return;
            }

            var cost = ElpisHelper.GetPullCost(count);
            if (ElpisHelper.UsesFreeRecruit(count) == false && GameManager.Instance.EconomyMgr.Diamond < cost)
            {
                ShowToast(CurrencyHelper.GetNotEnoughMessage(CurrencyType.Diamond), ColorType.Red);
                return;
            }

            var results = ShopGacha.Pull(ShopGachaType.Elpis, count, false, out _);
            if (results == null || results.Count == 0)
            {
                ShowToast(Localization.GetString(LocalKey.Elpis_RecruitFailed), ColorType.Red);
                return;
            }

            ShowRecruitResults(results, count);
        }

        public void ShowCinema(ElpisCinemaWindow.IListener listener, List<ElpisCinemaEntry> entries, int count)
        {
            GetWindow(ElpisCinemaWindow.Key)?.Open(listener, entries, count, false);
        }

        public void CloseCinema()
        {
            CloseWindow(ElpisCinemaWindow.Key);
        }

        public void ShowRecruitResults(List<GrantResult> results, int count)
        {
            for(int i = 0; i < results.Count; ++i)
            {
                GameManager.Instance.ElpisMgr.DropAcquired(results[i].Id);
            }
            GameEvents.RaiseCurrencyChanged();
            OpenCinePopup(results, count);
        }

        private void OpenCinePopup(List<GrantResult> results, int pullCount)
        {
            var popup = GetWindow(ElpisCinemaWindow.Key);
            if (popup == null)
            {
                return;
            }
            popup.Open(this, BuildCineEntries(results), pullCount, true);
        }

        private List<ElpisCinemaEntry> BuildCineEntries(List<GrantResult> results)
        {
            var entries = new List<ElpisCinemaEntry>(results.Count);
            for(int i = 0; i < results.Count; ++i)
            {
                var result = results[i];
                var elpis = ElpisHelper.Get(result.Id);
                var name = elpis != null ? elpis.Name : string.Empty;
                entries.Add(new ElpisCinemaEntry
                {
                    Id = result.Id,
                    Name = name,
                    FrameColor = elpis != null
                        ? ColorHelper.Get(GameRoot.Instance.ElementDataContainer.Get(elpis.ElementType).ColorType)
                        : Color.white,
                    Line = result.Shards > 0 ? Localization.GetString(LocalKey.Gacha_ShardLine, name, result.Shards) : null,
                    Progress = ElpisCinemaWindow.ProgressText(result.Progress, result.ProgressMax, LocalKey.Gacha_StarUpReady),
                    Guaranteed = result.Guaranteed,
                    Art = ElpisHelper.UpperBodyIllustrationOf(result.Id),
                    FullArt = ElpisHelper.IllustrationOf(result.Id),
                    Card = true,
                    IsNew = result.IsNew,
                    Stars = result.Stars,
                    Overflow = result.Overflow,
                    RefundDiamond = result.RefundDiamond,
                    Shards = result.Shards,
                });
            }
            return entries;
        }

        private bool Ready()
        {
            return GameManager.Instance.IsBootstrapped;
        }
    }
}
