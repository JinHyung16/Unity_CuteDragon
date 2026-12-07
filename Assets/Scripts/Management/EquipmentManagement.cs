using Game.Core;
using Game.System;
using Game.UIFramework;
using Game.Utility;

namespace Game.UI
{
    public class EquipmentManagement
        : GameBaseManagement
        , EquipmentPopup.IListener
        , CoreDetailPopup.IListener
    {
        private static EquipmentManager Manager => GameManager.Instance.EquipmentMgr;

        public void OpenEquipment(EquipmentPartType part)
        {
            if (Ready() == false)
            {
                return;
            }
            if (Manager.IsUnlocked == false)
            {
                ShowLockedToast(SystemUnlockType.Equipment);
                return;
            }
            GetWindow(EquipmentPopup.Key).Open(this, part);
        }

        public void OpenCoreDetail(int coreId)
        {
            GetWindow(CoreDetailPopup.Key).Open(this, coreId);
        }

        void EquipmentPopup.IListener.OnClickUpgrade(EquipmentPartType part)
        {
            var gainBefore = StatGainHelper.Capture();
            switch (Manager.Upgrade(part))
            {
                case EquipmentResultType.NotEnoughTicket:
                    ShowToast(CurrencyHelper.GetNotEnoughMessage(EquipmentManager.TicketOf(part)), ColorType.Red);
                    return;
                case EquipmentResultType.NotEnoughGold:
                    ShowToast(CurrencyHelper.GetNotEnoughMessage(CurrencyType.Gold), ColorType.Red);
                    return;
                case EquipmentResultType.Upgraded:
                    RefreshEquipment();
                    StatGainHelper.Play(gainBefore);
                    return;
            }
        }

        void EquipmentPopup.IListener.OnClickUpgradeAll()
        {
            UpgradeAll();
        }

        private void UpgradeAll()
        {
            var gainBefore = StatGainHelper.Capture();
            if (Manager.UpgradeAll() == 0)
            {
                ShowToast(Localization.GetString(LocalKey.Equipment_NothingToUpgrade), ColorType.Amber);
                return;
            }
            RefreshEquipment();
            StatGainHelper.Play(gainBefore);
        }

        void EquipmentPopup.IListener.OnClickMergeAll()
        {
            if (Manager.MergeAll().Count == 0)
            {
                ShowToast(Localization.GetString(LocalKey.Equipment_NothingToMerge), ColorType.Amber);
                return;
            }
            RefreshEquipment();
        }

        void EquipmentPopup.IListener.OnClickInventoryCore(EquipmentPartType part, int coreId)
        {
            GetWindow(CoreDetailPopup.Key).Open(this, coreId);
        }

        void EquipmentPopup.IListener.OnClickSocketCore(int coreId)
        {
            GetWindow(CoreDetailPopup.Key).Open(this, coreId);
        }

        void CoreDetailPopup.IListener.OnClickCoreEquip(int coreId)
        {
            var core = Manager.Find(coreId);
            if (core.Socket > 0)
            {
                Manager.Unequip(coreId);
            }
            else
            {
                var socket = Manager.FirstFreeSocket(core.Part);
                if (socket == 0)
                {
                    ShowToast(Localization.GetString(LocalKey.Equipment_SocketFull), ColorType.Amber);
                    return;
                }
                if (Manager.Equip(coreId, socket) == false)
                {
                    ShowToast(Localization.GetString(LocalKey.Equipment_SameEffect), ColorType.Amber);
                    return;
                }
            }
            GetWindow(CoreDetailPopup.Key).Close();
            RefreshEquipment();
        }

        void EquipmentPopup.IListener.OnClickCoreLock(int coreId)
        {
            Manager.ToggleLock(coreId);
            RefreshEquipment();
        }

        private void RefreshEquipment()
        {
            var popup = GetWindow(EquipmentPopup.Key, false);
            if (popup != null && popup.IsOpen())
            {
                popup.Refresh();
            }
            Get<ElpisManagement>()?.RefreshElpisWindow();
        }

        protected override void AddWindows()
        {
            base.AddWindows();
            RegisterWindow(EquipmentPopup.Key, WindowType.Popup);
            RegisterWindow(CoreDetailPopup.Key, WindowType.Popup);
        }

        private bool Ready()
        {
            return GameManager.Instance.IsBootstrapped;
        }
    }
}
