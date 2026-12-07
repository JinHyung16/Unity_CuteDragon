using System;

namespace Game.Core
{
    public static class GameEvents
    {
        public static event Action OnSaveLoaded;
        public static event Action OnStatsInvalidated;
        public static event Action OnCurrencyChanged;
        public static event Action<bool> OnRebootRequested;

        public static void RaiseSaveLoaded()
        {
            OnSaveLoaded?.Invoke();
        }

        public static void RaiseStatsInvalidated()
        {
            OnStatsInvalidated?.Invoke();
        }

        public static void RaiseCurrencyChanged()
        {
            OnCurrencyChanged?.Invoke();
        }

        public static void RaiseRebootRequested(bool wipeAccount)
        {
            OnRebootRequested?.Invoke(wipeAccount);
        }
    }
}
