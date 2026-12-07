using Game.Core;
using Game.Utility;
using Game.DataLoader;

namespace Game.System
{
    public enum NicknameResultType
    {
        Changed,
        InvalidLength,
        InvalidCharacter,
        Forbidden,
        Same,
        NotEnoughDiamond,
    }

    public class NicknameManager : BaseManager
    {
        public bool Customized => CurrentSave().NicknameChangeCount > 0;

        public string Nickname => Customized
            ? CurrentSave().Nickname
            : Localization.GetString(LocalKey.Settings_DefaultNickname, DefaultNumber());

        public int ChangeCost
        {
            get
            {
                var accountConfigData = GameRoot.Instance.AccountConfigDataContainer.Data;
                return Customized ? accountConfigData.NicknameChangeDiamond : 0;
            }
        }

        public NicknameResultType Check(string candidate)
        {
            var accountConfigData = GameRoot.Instance.AccountConfigDataContainer.Data;
            if (candidate.Length < accountConfigData.NicknameMinLength || candidate.Length > accountConfigData.NicknameMaxLength)
            {
                return NicknameResultType.InvalidLength;
            }
            for(int i = 0; i < candidate.Length; ++i)
            {
                if (Allowed(candidate[i]) == false)
                {
                    return NicknameResultType.InvalidCharacter;
                }
            }
            if (GameRoot.Instance.ForbiddenWordDataContainer.AnyIn(candidate))
            {
                return NicknameResultType.Forbidden;
            }
            if (candidate == Nickname)
            {
                return NicknameResultType.Same;
            }
            return NicknameResultType.Changed;
        }

        public NicknameResultType Change(string candidate)
        {
            var result = Check(candidate);
            if (result != NicknameResultType.Changed)
            {
                return result;
            }
            if (GameManager.Instance.EconomyMgr.TrySpendDiamond(ChangeCost) == false)
            {
                return NicknameResultType.NotEnoughDiamond;
            }
            var save = CurrentSave();
            save.Nickname = candidate;
            save.NicknameChangeCount++;
            GameManager.Instance.SaveMgr.Save();
            return NicknameResultType.Changed;
        }

        private static string DefaultNumber()
        {
            var accountConfigData = GameRoot.Instance.AccountConfigDataContainer.Data;
            var uid = GameManager.Instance.LoginMgr.Uid;
            var digits = accountConfigData.NicknameDefaultDigits;
            Log.Assert(uid.Length >= digits, $"[NicknameManager] uid {uid} 가 {digits} 자리보다 짧다");
            return uid.Substring(uid.Length - digits);
        }

        private static bool Allowed(char c)
        {
            return (c >= '가' && c <= '힣') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
        }

        private static SaveData CurrentSave()
        {
            return GameManager.Instance.SaveMgr.Data;
        }
    }
}
