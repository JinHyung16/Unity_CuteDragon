using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Game.Core;
using Game.DataLoader;
using Newtonsoft.Json;
using UnityEngine;
using Game.Utility;

namespace Game.System
{
    public class SaveManager : BaseManager
    {
        private static readonly JsonSerializerSettings LoadSettings = new JsonSerializerSettings
        {
            ObjectCreationHandling = ObjectCreationHandling.Replace,
        };

        private static readonly string[] LegacyUnlockKeyArray =
        {
            "\"SecondStarSystem\"", "\"SecondChapter\"",
            "\"SupportWing\"", "\"Bond\"",
            "\"Hero\"", "\"Elpis\"",
            "\"ModeSelect\"", "\"DifficultySelect\"",
            "\"Pet\"", "\"Spirit\"",
            "\"Dna\"", "\"Bloodline\"",
            "\"Bloodline\"", "\"Research\"",
            "\"BloodlineEnhance\"", "\"BloodlineAwaken\"",
        };

        private static readonly string[] BeforeHellUnlockKeyArray =
        {
            "\"HardDifficulty\"", "\"HellDifficulty\"",
            "\"HellGalaxy\"", "\"HellDifficulty\"",
            "\"NormalDifficulty\"", "\"HardDifficulty\"",
            "\"HardGalaxy\"", "\"HardDifficulty\"",
        };

        private static readonly Regex SaveVersion = new Regex(@"""Version""\s*:\s*(\d+)");

        private const int HellVersion = 5;

        private static readonly string[] RenamedTokenArray =
        {
            "HornOrnament", "Horn",
            "ClawGlove", "DragonHeart",
            "Dress", "DragonEye",
            "WingRibbon", "Wing",
            "Boots", "Tail",
            "ScaleNecklace", "Scale",
            "DragonClawShard", "FireClawShard",
            "GemGacha", "CoreGacha",
        };

        private static readonly Regex[] DroppedUnlockKeyArray =
        {
            new Regex(@",\s*""(SkillGate|Ship|Squad|Core|Collection|Event|CoreDungeon|SkillDungeon)""\s*:\s*-?\d+"),
            new Regex(@"""(SkillGate|Ship|Squad|Core|Collection|Event|CoreDungeon|SkillDungeon)""\s*:\s*-?\d+\s*,?"),
        };

        private static readonly Regex DungeonBookmarkBlock = new Regex(@"""DungeonBookmarks""\s*:\s*\{[^}]*\}");

        private static readonly Regex DroppedSkillBookmark = new Regex(@",\s*""Skill""\s*:\s*-?\d+|""Skill""\s*:\s*-?\d+\s*,?");

        public const string LocalDataFolder = "LocalData";

        public const string SaveFileName = "save.json";

        public const string BackupFileName = "save.bak.json";

        public const string SignatureExtension = ".sig";

        private const string SignedPrefsKey = "SaveSigned";

        private static readonly byte[] SignatureKeyArray = Convert.FromBase64String("U/YRIQNdqyHzjAZeEfHNwzATZFS1IC+/huH34Da+nOo=");

        public static string DirectoryPath => Path.Combine(Application.persistentDataPath, LocalDataFolder);

        public static string SaveFilePath => Path.Combine(DirectoryPath, SaveFileName);

        public static string BackupFilePath => Path.Combine(DirectoryPath, BackupFileName);

        public static bool IsFirstLaunch => File.Exists(SaveFilePath) == false && File.Exists(BackupFilePath) == false;

        private readonly HashSet<TutorialType> _runTutorialSet = new HashSet<TutorialType>();

        public SaveData Data { get; private set; }

        public bool SaveReady { get; private set; }

        public bool LoadedFromFile { get; private set; }

        public void SeedNewAccount()
        {
            var constants = GameRoot.Instance.ConstantDataContainer;
            Data.Gold = constants.GetDouble(ConstantType.AccountInitialGold);
            Data.Diamond = constants.GetInt(ConstantType.AccountInitialDiamond);
            Data.RerollTickets = 0;
            Data.DragonClawShards = 0;
            Data.LastSeen = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            Data.IdPackagePurchaseDict.Clear();
            Data.IdCurrencyProductPurchaseDict.Clear();
            Data.ShopPurchaseResetUtcTicks = 0L;
            Data.PendingGold = 0.0;
            Data.AccountLevel = 1;
            Data.AccountExperience = 0;
            Data.Nickname = null;
            Data.NicknameChangeCount = 0;
            Data.BloodlineTypeLevelDict.Clear();
            Data.BloodlineNodeSet.Clear();
            Data.BloodlineAwakenCount = 0;
            Data.BloodlineSpecialSinceLegendary = 0;
            Data.PartTypeEquipmentLevelDict.Clear();
            Data.CurrencyTypeEquipmentTicketDict.Clear();
            Data.CoreList.Clear();
            Data.CoreSerial = 0;
            Data.CurrencyTypeWalletDict.Clear();
            Data.IdleTicketAccrued = 0d;
            Data.IdleCoreAccrued = 0d;
            Data.Wings = GameRoot.Instance.WingConfigDataContainer.Data.WingStartMax;
            Data.WingRegenUtcTicks = DateTime.UtcNow.Ticks;
            Data.WingDailyResetUtcTicks = 0L;
            Data.AdWingCount = 0;
            Data.BestScore = 0;
            Data.ControlGuideSeen = false;
            Data.TutorialPendingSet = new HashSet<TutorialType>((TutorialType[])Enum.GetValues(typeof(TutorialType)));
            Data.TutorialKnownSet = new HashSet<TutorialType>(Data.TutorialPendingSet);
            Data.ElpisFreeRecruits = 0;
            Data.ElpisIdDict.Clear();
            Data.IdElpisLevelDict.Clear();
            Data.ElpisEquippedId = 0;
            Data.SpiritIdDict.Clear();
            Data.IdSpiritLevelDict.Clear();
            Data.SpiritEquippedArray = new int[2];
            Data.SpiritPulls = 0;
            Data.UnlockTypeUnlockRevealedDict = new Dictionary<SystemUnlockType, int>();
            Data.UnlockTypeUnlockNewDict.Clear();
            Data.UnlockTypeUnlockForcedDict.Clear();

            var difficultyCount = GameRoot.Instance.DifficultyDataContainer.Count;
            Data.CurDifficulty = 0;
            Data.SbStageArrArray = new int[difficultyCount];
            Data.SelStageArrArray = new int[difficultyCount];
            for(int i = 0; i < difficultyCount; ++i)
            {
                Data.SbStageArrArray[i] = 1;
                Data.SelStageArrArray[i] = 1;
            }
        }

        public static void WipeFile()
        {
            try
            {
                DeleteIfExists(SaveFilePath);
                DeleteIfExists(SaveFilePath + SignatureExtension);
                DeleteIfExists(BackupFilePath);
                DeleteIfExists(BackupFilePath + SignatureExtension);
            }
            catch (Exception e)
            {
                Log.Error($"[SaveManager] 세이브 삭제 실패: {e.GetType().Name} {e.Message}");
            }
        }

        public void Save()
        {
            if (SaveReady == false || Data == null)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(DirectoryPath);
                var json = JsonConvert.SerializeObject(Data, Formatting.Indented);
                if (File.Exists(SaveFilePath) && IsSigned(SaveFilePath, File.ReadAllText(SaveFilePath)))
                {
                    File.Copy(SaveFilePath, BackupFilePath, true);
                    File.Copy(SaveFilePath + SignatureExtension, BackupFilePath + SignatureExtension, true);
                }
                File.WriteAllText(SaveFilePath, json);
                File.WriteAllText(SaveFilePath + SignatureExtension, Sign(json));
                if (PlayerPrefs.GetInt(SignedPrefsKey, 0) == 0)
                {
                    PlayerPrefs.SetInt(SignedPrefsKey, 1);
                    PlayerPrefs.Save();
                }
            }
            catch (Exception e)
            {
                Log.Error($"[SaveManager] 세이브 저장 실패: {e.GetType().Name} {e.Message}");
            }
        }

        public void MarkReady()
        {
            SaveReady = true;
        }

        public bool ControlGuideSeen => Data.ControlGuideSeen;

        public void MarkControlGuideSeen()
        {
            Data.ControlGuideSeen = true;
        }

        public bool IsTutorialPending(TutorialType tutorialType)
        {
            return Data.TutorialPendingSet.Contains(tutorialType) && _runTutorialSet.Contains(tutorialType) == false;
        }

        public void HoldRunTutorial(TutorialType tutorialType)
        {
            _runTutorialSet.Add(tutorialType);
        }

        public void CommitRunTutorials()
        {
            Data.TutorialPendingSet.ExceptWith(_runTutorialSet);
            _runTutorialSet.Clear();
        }

        public void DropRunTutorials()
        {
            _runTutorialSet.Clear();
        }

        public void CompleteTutorial(TutorialType tutorialType)
        {
            Data.TutorialPendingSet.Remove(tutorialType);
        }

        public bool IsUnlockLegacy => Data.UnlockTypeUnlockRevealedDict == null;

        public bool IsUnlockRevealed(SystemUnlockType unlockType)
        {
            return Data.UnlockTypeUnlockRevealedDict != null && Data.UnlockTypeUnlockRevealedDict.ContainsKey(unlockType);
        }

        public void MarkUnlockRevealed(SystemUnlockType unlockType)
        {
            if (Data.UnlockTypeUnlockRevealedDict == null)
            {
                Data.UnlockTypeUnlockRevealedDict = new Dictionary<SystemUnlockType, int>();
            }
            Data.UnlockTypeUnlockRevealedDict[unlockType] = 1;
        }

        public void EndUnlockLegacy()
        {
            if (Data.UnlockTypeUnlockRevealedDict == null)
            {
                Data.UnlockTypeUnlockRevealedDict = new Dictionary<SystemUnlockType, int>();
            }
        }

        public bool IsUnlockForced(SystemUnlockType unlockType)
        {
            return Data.UnlockTypeUnlockForcedDict.ContainsKey(unlockType);
        }

        public void ForceUnlock(SystemUnlockType unlockType)
        {
            Data.UnlockTypeUnlockForcedDict[unlockType] = 1;
        }

        public List<SystemUnlockType> TakeUnlockForced()
        {
            var forced = new List<SystemUnlockType>(Data.UnlockTypeUnlockForcedDict.Keys);
            Data.UnlockTypeUnlockForcedDict.Clear();
            return forced;
        }

        public void ForgetUnlock(SystemUnlockType unlockType)
        {
            Data.UnlockTypeUnlockRevealedDict?.Remove(unlockType);
            Data.UnlockTypeUnlockNewDict.Remove(unlockType);
        }

        public bool IsUnlockNew(SystemUnlockType unlockType)
        {
            return Data.UnlockTypeUnlockNewDict.ContainsKey(unlockType);
        }

        public bool SetUnlockNew(SystemUnlockType unlockType, bool isNew)
        {
            if (isNew)
            {
                if (Data.UnlockTypeUnlockNewDict.ContainsKey(unlockType))
                {
                    return false;
                }
                Data.UnlockTypeUnlockNewDict[unlockType] = 1;
                return true;
            }
            return Data.UnlockTypeUnlockNewDict.Remove(unlockType);
        }

        protected override void OnInitialize()
        {
            Load();
            MarkReady();
            if (LoadedFromFile == false)
            {
                SeedNewAccount();
                Save();
            }
            Save();
            GameEvents.RaiseSaveLoaded();
        }

        private void Load()
        {
            Data = null;
            LoadedFromFile = false;

            try
            {
                if (File.Exists(SaveFilePath))
                {
                    var json = File.ReadAllText(SaveFilePath);
                    if (IsTrusted(json) == false)
                    {
                        Log.Error("[SaveManager] 세이브 서명 불일치, 직전 정상 세이브로 되돌린다");
                        KeepTamperedFile();
                        json = File.Exists(BackupFilePath) ? File.ReadAllText(BackupFilePath) : null;
                        if (json != null && IsSigned(BackupFilePath, json) == false)
                        {
                            json = null;
                        }
                    }
                    if (json != null)
                    {
                        Data = JsonConvert.DeserializeObject<SaveData>(UpgradeLegacyUnlockKeys(json), LoadSettings);
                        LoadedFromFile = Data != null;
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error($"[SaveManager] 세이브 로드 실패, 새 데이터로 시작: {e.GetType().Name} {e.Message}");
                BackupCorruptedFile();
            }

            if (Data == null)
            {
                Data = new SaveData();
            }
            EquipmentManager.MigrateLegacy(Data);
            Data.Settings.SkillPositionList.RemoveAll(p => p.SkillType != CombatSkillType.ElpisUltimate);
            StageRewardManager.MigrateLegacy(Data);
            EquipmentManager.FillSets(Data);
            AddNewTutorials(Data);
            if (Data.DragonClawShards > 0)
            {
                Data.CurrencyTypeWalletDict.TryGetValue(CurrencyType.FireClawShard, out var fire);
                Data.CurrencyTypeWalletDict[CurrencyType.FireClawShard] = fire + Data.DragonClawShards;
                Data.DragonClawShards = 0;
            }
        }

        private static void AddNewTutorials(SaveData data)
        {
            var all = (TutorialType[])Enum.GetValues(typeof(TutorialType));
            if (data.TutorialKnownSet.Count == 0)
            {
                data.TutorialKnownSet.UnionWith(all);
                data.TutorialKnownSet.Remove(TutorialType.FirstSeenGraze);
            }
            for(int i = 0; i < all.Length; ++i)
            {
                if (data.TutorialKnownSet.Add(all[i]))
                {
                    data.TutorialPendingSet.Add(all[i]);
                }
            }
        }

        private static string UpgradeLegacyUnlockKeys(string json)
        {
            var version = SaveVersion.Match(json);
            if (version.Success == false || int.Parse(version.Groups[1].Value) < HellVersion)
            {
                for(int i = 0; i < BeforeHellUnlockKeyArray.Length; i += 2)
                {
                    json = json.Replace(BeforeHellUnlockKeyArray[i], BeforeHellUnlockKeyArray[i + 1]);
                }
                json = SaveVersion.Replace(json, "\"Version\": " + HellVersion, 1);
            }
            for(int i = 0; i < LegacyUnlockKeyArray.Length; i += 2)
            {
                json = json.Replace(LegacyUnlockKeyArray[i], LegacyUnlockKeyArray[i + 1]);
            }
            for(int i = 0; i < DroppedUnlockKeyArray.Length; ++i)
            {
                json = DroppedUnlockKeyArray[i].Replace(json, string.Empty);
            }
            json = DungeonBookmarkBlock.Replace(json, match => DroppedSkillBookmark.Replace(match.Value, string.Empty));
            for(int i = 0; i < RenamedTokenArray.Length; i += 2)
            {
                json = Regex.Replace(json, "\"" + RenamedTokenArray[i] + "(Ticket)?\"", "\"" + RenamedTokenArray[i + 1] + "$1\"");
            }
            return json;
        }

        private static bool IsTrusted(string json)
        {
            if (File.Exists(SaveFilePath + SignatureExtension))
            {
                return IsSigned(SaveFilePath, json);
            }
            return PlayerPrefs.GetInt(SignedPrefsKey, 0) == 0;
        }

        private static bool IsSigned(string path, string json)
        {
            var signaturePath = path + SignatureExtension;
            return File.Exists(signaturePath) && File.ReadAllText(signaturePath).Trim() == Sign(json);
        }

        private static string Sign(string json)
        {
            using (var hmac = new HMACSHA256(SignatureKeyArray))
            {
                return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(json)));
            }
        }

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private static void KeepTamperedFile()
        {
            try
            {
                var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                File.Move(SaveFilePath, SaveFilePath + ".tampered_" + stamp);
                DeleteIfExists(SaveFilePath + SignatureExtension);
            }
            catch (Exception e)
            {
                Log.Error($"[SaveManager] 변조 세이브 보관 실패: {e.GetType().Name} {e.Message}");
            }
        }

        private void BackupCorruptedFile()
        {
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    var backupPath = SaveFilePath + ".corrupt_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    File.Copy(SaveFilePath, backupPath, true);
                }
            }
            catch
            {
            }
        }
    }
}
