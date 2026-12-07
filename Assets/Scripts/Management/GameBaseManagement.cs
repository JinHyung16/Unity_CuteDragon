using System;
using System.Collections.Generic;
using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public abstract class GameBaseManagement : BaseManagement
    {
        protected override void AddWindows()
        {
            RegisterWindow(ToastWindow.Key, WindowType.Toast);
            RegisterWindow(TooltipPopup.Key, WindowType.GlobalPopup);
            RegisterWindow(ConfirmPopup.Key, WindowType.GlobalPopup);
        }

        protected void ShowConfirm(ConfirmEntry entry, Action onConfirm)
        {
            GetWindow(ConfirmPopup.Key)?.Open(entry, onConfirm);
        }

        protected void ShowTooltip(Vector2 screenPoint, string nameText, string descText)
        {
            GetWindow(TooltipPopup.Key)?.Open(screenPoint, nameText, descText);
        }

        protected void ShowTooltip(Vector2 screenPoint, Sprite icon, string nameText, string descText)
        {
            GetWindow(TooltipPopup.Key)?.Open(screenPoint, icon, nameText, descText);
        }

        protected void ShowTooltip(Vector2 screenPoint, string titleText, IReadOnlyList<TooltipRowEntry> rows)
        {
            GetWindow(TooltipPopup.Key)?.Open(screenPoint, titleText, rows);
        }

        protected void ShowToast(string message, ColorType colorType)
        {
            GetWindow(ToastWindow.Key)?.Open(message, colorType);
        }

        protected void ShowToast(string message, Color color)
        {
            GetWindow(ToastWindow.Key)?.Open(message, color);
        }

        protected void ShowCostToast(CostText text, ColorType colorType)
        {
            GetWindow(ToastWindow.Key)?.OpenCost(text, colorType);
        }

        protected void ShowLockedToast(SystemUnlockType unlockType)
        {
            ShowToast(SystemUnlockHelper.Description(unlockType), ColorType.Amber);
        }
    }
}
