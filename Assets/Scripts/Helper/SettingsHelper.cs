using Game.Core;
using Game.System;

namespace Game.UI
{
    public static class SettingsHelper
    {
        public static int GetBgm()
        {
            var s = GetGameSettings();
            return s != null ? s.Bgm : 70;
        }

        public static int GetSfx()
        {
            var s = GetGameSettings();
            return s != null ? s.Sfx : 80;
        }

        public static bool IsBgmMuted()
        {
            var s = GetGameSettings();
            return s != null && s.BgmMute;
        }

        public static bool IsSfxMuted()
        {
            var s = GetGameSettings();
            return s != null && s.SfxMute;
        }

        public static int GetFx()
        {
            var s = GetGameSettings();
            if (s == null)
            {
                return SettingsPopup.FxMax;
            }
            if (s.FxPercentMigrated == false)
            {
                s.Fx = UnityEngine.Mathf.Clamp(s.Fx, 1, 5) * (SettingsPopup.FxMax / 5);
                s.FxPercentMigrated = true;
            }
            return UnityEngine.Mathf.Clamp(s.Fx, 0, SettingsPopup.FxMax);
        }

        public static bool IsDamageNumbersOn()
        {
            var s = GetGameSettings();
            return s == null || s.DamageNumbers;
        }

        public static HealthBarPositionType GetHealthBarPosition()
        {
            var s = GetGameSettings();
            return s != null ? s.HealthBarPosition : HealthBarPositionType.Follow;
        }

        public static string[] GetHealthBarPositionNames()
        {
            return new[]
            {
                Localization.GetString(LocalKey.Settings_HealthBarFollow),
                Localization.GetString(LocalKey.Settings_HealthBarTopLeft),
                Localization.GetString(LocalKey.Settings_HealthBarBottomCenter),
            };
        }

        public static UnityEngine.Vector2 SkillAnchor(CombatSkillType skillType, UnityEngine.Vector2 defaultAnchor)
        {
            var s = GetGameSettings();
            for(int i = 0; s != null && i < s.SkillPositionList.Count; ++i)
            {
                if (s.SkillPositionList[i].SkillType == skillType)
                {
                    return new UnityEngine.Vector2(s.SkillPositionList[i].X, s.SkillPositionList[i].Y);
                }
            }
            return defaultAnchor;
        }

        public static int GetVibration()
        {
            var s = GetGameSettings();
            return s != null ? UnityEngine.Mathf.Clamp(s.VibrationStrength, 0, SettingsPopup.VibrationMax) : SettingsPopup.VibrationMax;
        }


        public static string[] GetLanguageNames()
        {
            var languages = GameManager.Instance.LocaleMgr.LanguageList;
            var names = new string[languages.Count];
            for(int i = 0; i < languages.Count; ++i)
            {
                names[i] = GetLanguageName(i);
            }
            return names;
        }

        public static string GetLanguageName(int index)
        {
            if (index < 0)
                return string.Empty;

            var languages = GameManager.Instance.LocaleMgr.LanguageList;
            if (index >= languages.Count)
                return string.Empty;

            var isEmptyDisplay = string.IsNullOrEmpty(languages[index].DisplayName);
            return isEmptyDisplay ? languages[index].Id : languages[index].DisplayName;
        }

        public static int GetLanguageIndex()
        {
            return GameManager.Instance.LocaleMgr.CurrentIndex;
        }

        private static GameSettings GetGameSettings()
        {
            return GameManager.Instance?.SaveMgr?.Data?.Settings;
        }
    }
}
