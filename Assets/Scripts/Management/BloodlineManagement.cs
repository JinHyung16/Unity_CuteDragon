using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public class BloodlineManagement
        : GameBaseManagement
        , BloodlineWindow.IListener
        , ElementEnhancePopup.IListener
    {
        private readonly List<TooltipRowEntry> _totalList = new List<TooltipRowEntry>(6);

        private readonly List<TooltipRowEntry> _rateList = new List<TooltipRowEntry>(16);

        public void OpenBloodlineWindow(int tab)
        {
            var window = GetWindow(BloodlineWindow.Key);
            if (window.IsOpen())
            {
                window.SelectTab(tab);
                return;
            }

            window.Open(this, tab);
            Get<LobbyManagement>()?.ShowCurrencies(window);
        }

        public void CloseBloodlineWindow()
        {
            CloseWindow(ElementEnhancePopup.Key);
            CloseWindow(BloodlineWindow.Key);
        }

        void BloodlineWindow.IListener.OnClickAwaken(BloodlineAwakenType awakenType)
        {
            if (Ready() == false)
            {
                return;
            }
            var attackBefore = GameManager.Instance.StatMgr.Compute().BaseShotDamage;
            var gainBefore = StatGainHelper.Capture();
            var firstAwaken = GameManager.Instance.SaveMgr.Data.BloodlineAwakenCount == 0;
            var result = GameManager.Instance.BloodlineMgr.Awaken(awakenType);
            switch (result.Result)
            {
                case BloodlineResultType.NotEnoughGold:
                    ShowToast(CurrencyHelper.GetNotEnoughMessage(CurrencyType.Gold), ColorType.Red);
                    return;
                case BloodlineResultType.NotEnoughStone:
                    ShowToast(CurrencyHelper.GetNotEnoughMessage(CurrencyType.DragonBloodStone), ColorType.Red);
                    return;
                case BloodlineResultType.Maxed:
                    return;
            }
            var window = GetWindow(BloodlineWindow.Key);
            window.Refresh();
            window.PlayAwaken(result);
            if (firstAwaken && result.Result == BloodlineResultType.Awakened)
            {
                var attackAfter = GameManager.Instance.StatMgr.Compute().BaseShotDamage;
                GetWindow(BloodlineCompareWindow.Key)?.Open(attackBefore, attackAfter, null);
            }
            else if (result.Result == BloodlineResultType.Awakened)
            {
                var style = GameRoot.Instance.BloodlineStyleDataContainer.Data;
                Tween.Delay(style.CardFlipSeconds + style.CardGlowSeconds, () => StatGainHelper.Play(gainBefore));
            }
        }

        void BloodlineWindow.IListener.OnClickCard(int index, Vector2 screenPoint)
        {
            var cards = BloodlineHelper.Cards();
            if (index < 0 || index >= cards.Count)
            {
                return;
            }
            ShowTooltip(screenPoint, BloodlineHelper.CardName(cards[index]), BloodlineHelper.CardDetail(cards[index]));
        }

        void BloodlineWindow.IListener.OnClickRates(Vector2 screenPoint)
        {
            BloodlineHelper.BuildRates(_rateList);
            ShowTooltip(screenPoint, Localization.GetString(LocalKey.Bloodline_RateTitle), _rateList);
        }

        void BloodlineWindow.IListener.OnClickTotal(Vector2 screenPoint)
        {
            BloodlineHelper.BuildTotals(_totalList);
            ShowTooltip(screenPoint, Localization.GetString(LocalKey.Bloodline_Total), _totalList);
        }

        void BloodlineWindow.IListener.OnShowSkillPanel(SkillCardPanel panel)
        {
            Get<SkillCardManagement>().ShowSkillPanel(panel);
        }

        void BloodlineWindow.IListener.OnHideSkillPanel(SkillCardPanel panel)
        {
            Get<SkillCardManagement>().HideSkillPanel(panel);
        }

        void BloodlineWindow.IListener.OnClickLocked(SystemUnlockType unlockType)
        {
            ShowLockedToast(unlockType);
        }

        void BloodlineWindow.IListener.OnClickElementStar(ElementType elementType)
        {
            var popup = GetWindow(ElementEnhancePopup.Key);
            if (popup.IsOpen())
            {
                popup.Close();
            }
            popup.Open(this, elementType);
        }

        void ElementEnhancePopup.IListener.OnClickLevelUp(ElementType elementType)
        {
            if (Ready() == false)
            {
                return;
            }
            var gainBefore = StatGainHelper.CaptureElement(elementType);
            switch (GameManager.Instance.ElementEnhanceMgr.Upgrade(elementType))
            {
                case ElementEnhanceResultType.NotEnoughShards:
                    ShowToast(CurrencyHelper.GetNotEnoughMessage(EconomyManager.ClawShardOf(elementType)), ColorType.Red);
                    return;
                case ElementEnhanceResultType.NotEnoughGold:
                    ShowToast(CurrencyHelper.GetNotEnoughMessage(CurrencyType.Gold), ColorType.Red);
                    return;
            }
            GetWindow(BloodlineWindow.Key).RefreshElement();
            StatGainHelper.Play(gainBefore);
        }

        protected override void AddWindows()
        {
            base.AddWindows();
            RegisterWindow(BloodlineWindow.Key, WindowType.Normal);
            RegisterWindow(ElementEnhancePopup.Key, WindowType.Popup);
            RegisterWindow(BloodlineCompareWindow.Key, WindowType.Popup);
        }

        private bool Ready()
        {
            return GameManager.Instance.IsBootstrapped;
        }
    }
}
