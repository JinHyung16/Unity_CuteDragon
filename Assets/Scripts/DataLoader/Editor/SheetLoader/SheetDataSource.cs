using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Game.DataLoader.Sheet
{
    // 구글 시트 로더. Drive 폴더 트리(파일 하나가 스프레드시트 하나)를 엑셀 트리로 받아 기존 내보내기 파이프라인에 그대로 먹인다.
    // 입력만 다를 뿐 같은 파이프라인이라 JSON 과 C# 이 엑셀 로더와 똑같이 나온다.
    public static class SheetDataSource
    {
        public const string PrefRootUrl = "CuteDragon.SheetLoader.RootUrl";
        public const string PrefClientId = "CuteDragon.SheetLoader.ClientId";
        public const string PrefClientSecret = "CuteDragon.SheetLoader.ClientSecret";

        // 공개 식별자라 기본값으로 둔다. Client Secret 은 저장소에 두지 않고 각자 에디터 설정에 넣는다.
        public const string DefaultClientId = "956973574216-bh0lnqhp4fo6mnklcr1ir60tdeaj20ae.apps.googleusercontent.com";

        public static readonly string CacheDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/GameData_Sheet")); // 저장소 밖 임시 사본. Gen 때마다 Drive 에서 새로 받는다

        public static readonly string TranslationCacheDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/Localization_Sheet"));
        // Drive 루트 아래 구조는 로컬과 같다: GameData(본 DB), Localization(번역).
        private const string DataFolder = "GameData";
        private const string TranslationFolder = "Localization";

        private static bool _busy;

        public static string RootUrl => EditorPrefs.GetString(PrefRootUrl, string.Empty);
        public static string ClientId => EditorPrefs.GetString(PrefClientId, DefaultClientId);
        public static string ClientSecret => EditorPrefs.GetString(PrefClientSecret, string.Empty);

        [MenuItem("Tools/GameData/Generate Code %g")]
        public static void Generate() => Run(GenerateAsync);

        private static async void Run(Func<Task> work)
        {
            if (_busy)
            {
                Debug.LogWarning("[DataGen] 구글 시트 작업이 이미 진행 중이다.");
                return;
            }

            _busy = true;
            try
            {
                await work();
            }
            catch (Exception e)
            {
                Debug.LogError($"[DataGen] 구글 시트 작업 실패: {e.Message}\n{e}");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                _busy = false;
            }
        }

        private static async Task<string> TokenAsync()
        {
            if (SheetOAuthTokenStore.HasRefreshToken() == false)
            {
                throw new InvalidOperationException("구글 인증이 안 돼 있다. Tools/GameData/Google Sheet Settings 에서 먼저 인증한다.");
            }
            return await SheetOAuthAuthenticator.EnsureAccessTokenAsync(ClientId, ClientSecret);
        }

        private static Dictionary<string, string> HashFiles(string root)
        {
            var map = new Dictionary<string, string>();
            using (var md5 = global::System.Security.Cryptography.MD5.Create())
            {
                foreach (string f in Directory.GetFiles(root, "*.xlsx", SearchOption.AllDirectories))
                {
                    map[Path.GetRelativePath(root, f).Replace('\\', '/')] = Convert.ToBase64String(md5.ComputeHash(File.ReadAllBytes(f)));
                }
            }
            return map;
        }

        private static async Task GenerateAsync()
        {
            string rootId = DriveTree.ParseFolderId(RootUrl);
            string token = await TokenAsync();

            string dataId = await DriveTree.FindFolderAsync(rootId, DataFolder, token);
            if (dataId == null)
            {
                throw new InvalidOperationException($"Drive 루트에 {DataFolder} 폴더가 없다. 폴더 URL 과 권한을 확인한다.");
            }
            EditorUtility.DisplayProgressBar("DataLoader", "Drive 에서 시트를 받는다", 0.2f);
            int count = await DriveTree.DownloadAsync(dataId, CacheDir, token);
            EditorUtility.ClearProgressBar();
            Debug.Log($"[DataGen] 시트 로더: 스프레드시트 {count}개 수신");

            var env = new Dictionary<string, string> { { "DG_GAMEDATA_PATH", CacheDir } };

            // 1) 표 JSON (Assets/GameData). 끝에 미사용 JSON 정리까지 돈다. 끝 역슬래시는 따옴표를 깨서 붙이지 않는다.
            if (DataGenRunner.RunBat(DataGenRunner.ExportBat, $"--in \"{CacheDir}\"", null, "시트를 JSON 으로 내보낸다", out var exportLog) == false)
            {
                return;
            }
            Debug.Log($"[DataGen] 시트 로더 JSON 완료\n{exportLog}");

            // 2) C# 과 _Enum
            if (DataGenRunner.RunBat(DataGenRunner.CodegenBat, null, env, "시트를 읽어 C# 을 생성한다", out var codegenLog) == false)
            {
                return;
            }
            Debug.Log($"[DataGen] 시트 로더 코드 생성 완료\n{codegenLog}");

            // 3) 번역 번들. 번역 시트도 Drive 가 원본이다. 받은 사본(Library/Localization_Sheet)을 translation.config.json 이 읽는다.
            string locId = await DriveTree.FindFolderAsync(rootId, TranslationFolder, token);
            if (locId == null)
            {
                Debug.LogWarning($"[DataGen] Drive 루트에 {TranslationFolder} 폴더가 없어 번역은 건너뛴다.");
            }
            else
            {
                await DriveTree.DownloadAsync(locId, TranslationCacheDir, token);
                var before = HashFiles(TranslationCacheDir);
                string bat = Path.Combine(DataGenRunner.ExporterRoot, "번역_내보내기.bat");
                if (DataGenRunner.RunBat(bat, null, null, "번역 번들을 굽는다", out var locLog) == false)
                {
                    return;
                }
                Debug.Log($"[DataGen] 번역 번들 완료\n{locLog}");

                // sync 가 새 글자 행을 채운 시트만 Drive 로 되돌려 올린다.
                var after = HashFiles(TranslationCacheDir);
                var changed = new HashSet<string>();
                foreach (var pair in after)
                {
                    if (before.TryGetValue(pair.Key, out var old) == false || old != pair.Value)
                    {
                        changed.Add(pair.Key);
                    }
                }
                if (changed.Count > 0)
                {
                    await DriveTree.UploadAsync(locId, TranslationCacheDir, token, null, changed);
                    Debug.Log($"[DataGen] 번역 sync 가 채운 시트 {changed.Count}개를 Drive 에 올렸다: {string.Join(", ", changed)}");
                }
            }

            DataGenRunner.FinishGenerate();
        }
    }
}
