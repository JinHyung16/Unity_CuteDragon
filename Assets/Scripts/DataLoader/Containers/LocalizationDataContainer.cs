using System.Collections.Generic;
using Game.Utility;
using Translation;
using Translation.Unity;

namespace Game.DataLoader
{
    public class LocalizationDataContainer : DataContainer, IMultiJsonContainer
    {
        private TranslationCatalog _catalog;

        public override string Name => "LocalizationManifest";

        public override int Count => _catalog == null ? 0 : _catalog.Count;

        public void LoadJsonSet(IReadOnlyDictionary<string, string> jsonByName)
        {
            if (jsonByName.TryGetValue(Name, out var manifestText) == false)
            {
                Log.Warning($"[{Name}] 매니페스트 JSON 이 없다 — 데이터_내보내기.bat 을 돌려야 한다");
                Clear();
                return;
            }

            var manifest = BundleManifest.FromJson(manifestText);
            var languageId = ResolveLanguage(manifest);
            if (jsonByName.TryGetValue(languageId, out var bundleText) == false)
            {
                Log.Error($"[{Name}] 언어 '{languageId}' 번들 JSON 이 없다");
                Clear();
                return;
            }

            Apply(new TranslationCatalog(LanguageBundle.FromJson(bundleText), manifest));
        }

        public override void LoadJson(string text)
        {
            Apply(new TranslationCatalog(LanguageBundle.FromJson(text)));
        }

        public override void Clear()
        {
            _catalog = null;
            TranslationRuntime.Unload();
            base.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }

            var builder = StringBuilderPool.Get();
            foreach (var key in LocalKeys.All)
            {
                var name = LocalKeys.Name(key);
                if (_catalog.TryGet(name, out _) == false)
                {
                    builder.AppendLine($"'{name}' 이 번들에 없다 (LocalKey.cs 만 최신이다)");
                }
            }

            foreach (var key in _catalog.Keys)
            {
                if (key.IndexOf(BundleKey.Separator) >= 0)
                {
                    continue;
                }
                if (LocalKeys.TryParse(key, out _) == false)
                {
                    builder.AppendLine($"'{key}' 가 LocalKey 에 없다 (C# 이름으로 못 써서 빠졌다 — export 경고를 본다)");
                }
            }

            errorMessage = StringBuilderPool.Restore(builder);
            return errorMessage.Length == 0;
        }

        private string ResolveLanguage(BundleManifest manifest)
        {
            var saved = TranslationRuntime.LoadSavedLanguage();
            var chosen = saved == null ? null : manifest.Find(saved);
            return chosen != null ? chosen.Id : manifest.SourceLanguage;
        }

        private void Apply(TranslationCatalog catalog)
        {
            _catalog = catalog;
            TranslationRuntime.LogMissingKeys = true;
            TranslationRuntime.Apply(catalog);
            SetLoaded(true);
        }
    }
}
