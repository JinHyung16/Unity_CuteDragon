using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.DataLoader;
using Translation;
using Translation.Unity;

namespace Game.System
{
    public class LocaleManager : BaseManager
    {
        private bool _switching;

        public IReadOnlyList<BundleLanguageInfo> LanguageList => TranslationRuntime.Manifest.Languages;

        public string CurrentId => TranslationRuntime.LanguageId;

        public bool IsSwitching => _switching;

        public int CurrentIndex
        {
            get
            {
                var languages = LanguageList;
                var current = CurrentId;
                for(int i = 0; i < languages.Count; ++i)
                {
                    if (languages[i].Id == current)
                    {
                        return i;
                    }
                }
                return 0;
            }
        }

        public void SetLanguage(int index, Action<bool> done = null)
        {
            var languages = LanguageList;
            if (index < 0 || index >= languages.Count)
            {
                done?.Invoke(false);
                return;
            }
            SetLanguage(languages[index].Id, done);
        }

        public void SetLanguage(string languageId, Action<bool> done = null)
        {
            if (_switching || string.IsNullOrEmpty(languageId) || languageId == CurrentId)
            {
                done?.Invoke(false);
                return;
            }

            _switching = true;
            TranslationRuntime.SetLanguage(languageId, done);
        }

        protected override void OnInitialize()
        {
            TranslationRuntime.RegisterReload(Reload);
        }

        private void Reload(Action<bool> done)
        {
            ReloadAsync(done).Forget();
        }

        private async UniTaskVoid ReloadAsync(Action<bool> done)
        {
            var ok = await DataManager.Instance.ReloadAsync();
            _switching = false;
            done?.Invoke(ok);
        }
    }
}
