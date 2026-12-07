using System;
using System.Globalization;
using System.IO;
using Game.Core;
using Game.Utility;
using Newtonsoft.Json;
using UnityEngine;

namespace Game.System
{
    public class LoginManager : BaseManager
    {
        public const string LoginFileName = "login.json";

        private const int RandomDigits = 6;
        private const long DeviceSpan = 9000000L;
        private const long DeviceFloor = 1000000L;
        private const long RandomSpan = 1000000L;
        private const ulong FnvOffset = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        public static string LoginFilePath => Path.Combine(SaveManager.DirectoryPath, LoginFileName);

        public AccountData Account { get; private set; }

        public string Uid => Account != null ? Account.Uid : null;

        public bool IsNewAccount { get; private set; }

        public AccountData Issue()
        {
            var deviceId = DeviceId();
            var account = new AccountData
            {
                Uid = IssueUid(deviceId),
                DeviceId = deviceId,
                CreatedUtcTicks = DateTime.UtcNow.Ticks,
            };
            return account;
        }

        public void DeleteAccount()
        {
            Log.LogInfo($"[LoginManager] 계정을 지우고 재부팅한다 — uid {Uid}");
            GameEvents.RaiseRebootRequested(true);
        }

        public static void WipeFile()
        {
            try
            {
                if (File.Exists(LoginFilePath))
                {
                    File.Delete(LoginFilePath);
                }
            }
            catch (Exception e)
            {
                Log.Error($"[LoginManager] 로그인 정보 삭제 실패: {e.GetType().Name} {e.Message}");
            }
        }

        public void Write()
        {
            if (Account == null)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(SaveManager.DirectoryPath);
                File.WriteAllText(LoginFilePath, JsonConvert.SerializeObject(Account, Formatting.Indented));
            }
            catch (Exception e)
            {
                Log.Error($"[LoginManager] 로그인 정보 저장 실패: {e.GetType().Name} {e.Message}");
            }
        }

        protected override void OnInitialize()
        {
            var account = Read();
            IsNewAccount = account == null || string.IsNullOrEmpty(account.Uid);
            if (IsNewAccount)
            {
                account = Issue();
            }

            account.LastLoginUtcTicks = DateTime.UtcNow.Ticks;
            account.LoginCount++;
            Account = account;
            Write();

            Log.LogInfo(IsNewAccount
                ? $"[LoginManager] 새 계정 발급 — uid {Account.Uid}"
                : $"[LoginManager] 이어서 진행 — uid {Account.Uid} · {Account.LoginCount}번째 접속");
        }

        private AccountData Read()
        {
            try
            {
                if (File.Exists(LoginFilePath) == false)
                {
                    return null;
                }
                return JsonConvert.DeserializeObject<AccountData>(File.ReadAllText(LoginFilePath));
            }
            catch (Exception e)
            {
                Log.Error($"[LoginManager] 로그인 정보 로드 실패, 새로 발급한다: {e.GetType().Name} {e.Message}");
                return null;
            }
        }

        private static string IssueUid(string deviceId)
        {
            var device = DeviceFloor + (long)(Hash(deviceId) % (ulong)DeviceSpan);
            var random = (long)(Hash(Guid.NewGuid().ToString("N")) % (ulong)RandomSpan);
            return device.ToString(CultureInfo.InvariantCulture)
                + random.ToString("D" + RandomDigits, CultureInfo.InvariantCulture);
        }

        private static string DeviceId()
        {
            var id = SystemInfo.deviceUniqueIdentifier;
            return id == SystemInfo.unsupportedIdentifier ? Guid.NewGuid().ToString("N") : id;
        }

        private static ulong Hash(string text)
        {
            var hash = FnvOffset;
            for(int i = 0; i < text.Length; ++i)
            {
                hash ^= text[i];
                hash *= FnvPrime;
            }
            return hash;
        }
    }
}
