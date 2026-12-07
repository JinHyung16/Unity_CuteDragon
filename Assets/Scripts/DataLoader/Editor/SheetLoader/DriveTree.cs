using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Game.DataLoader.Sheet
{
    // Drive 폴더 트리와 로컬 엑셀 트리(_DataExporter/GameData) 사이를 오간다.
    // 파일 하나가 구글 스프레드시트 하나이고 폴더 구조는 그대로다. 엑셀 내보내기는 파일 경로가 행의 FilePath 가 되므로 이름과 구조를 바꾸지 않는다.
    public static class DriveTree
    {
        private const string DriveApi = "https://www.googleapis.com/drive/v3/files";
        private const string UploadApi = "https://www.googleapis.com/upload/drive/v3/files";
        private const string FolderMime = "application/vnd.google-apps.folder";
        private const string SheetMime = "application/vnd.google-apps.spreadsheet";
        private const string XlsxMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private const int Parallel = 8;

        public static string ParseFolderId(string url)
        {
            Match m = Regex.Match(url ?? string.Empty, @"/folders/([A-Za-z0-9_-]+)");
            if (m.Success == false)
            {
                throw new ArgumentException("Drive 폴더 URL(/folders/..)이 아니다");
            }
            return m.Groups[1].Value;
        }

        // ---------- 업로드 ----------

        // only 가 있으면 그 상대 경로(슬래시 구분)의 파일만 올린다. 번역 sync 가 바꾼 시트만 되돌려 올릴 때 쓴다.
        public static async Task<int> UploadAsync(string rootFolderId, string localRoot, string token, Action<float, string> progress, ISet<string> only = null)
        {
            string[] files = Directory.GetFiles(localRoot, "*.xlsx", SearchOption.AllDirectories);
            var relFiles = files
                .Select(f => (full: f, rel: Path.GetRelativePath(localRoot, f).Replace('\\', '/')))
                .Where(x => only == null || only.Contains(x.rel))
                .OrderBy(x => x.rel, StringComparer.Ordinal)
                .ToList();

            // 폴더를 먼저 순서대로 만든다. 파일 업로드는 폴더가 다 있어야 병렬로 돌릴 수 있다.
            var folderIds = new Dictionary<string, string> { { string.Empty, rootFolderId } };
            foreach (string dir in relFiles.Select(x => Path.GetDirectoryName(x.rel).Replace('\\', '/')).Distinct())
            {
                await EnsureFolderAsync(dir, folderIds, token);
            }

            int done = 0;
            for (int i = 0; i < relFiles.Count; i += Parallel)
            {
                var batch = relFiles.Skip(i).Take(Parallel).Select(x =>
                {
                    string dir = Path.GetDirectoryName(x.rel).Replace('\\', '/');
                    string name = Path.GetFileNameWithoutExtension(x.rel);
                    return UploadOneAsync(x.full, name, folderIds[dir], token);
                });
                await Task.WhenAll(batch);
                done += Math.Min(Parallel, relFiles.Count - i);
                progress?.Invoke((float)done / relFiles.Count, relFiles[Math.Min(i, relFiles.Count - 1)].rel);
            }
            return relFiles.Count;
        }

        // 루트 아래 이름 하나짜리 폴더를 찾고 없으면 만든다. 번역 폴더처럼 데이터 트리와 따로 두는 폴더에 쓴다.
        public static async Task<string> EnsureChildFolderAsync(string parentId, string name, string token)
        {
            var cache = new Dictionary<string, string> { { string.Empty, parentId } };
            await EnsureFolderAsync(name, cache, token);
            return cache[name];
        }

        public static Task<string> FindFolderAsync(string parentId, string name, string token) => FindAsync(name, parentId, FolderMime, token);

        private static async Task EnsureFolderAsync(string relDir, Dictionary<string, string> cache, string token)
        {
            if (cache.ContainsKey(relDir))
            {
                return;
            }
            int slash = relDir.LastIndexOf('/');
            string parentRel = slash < 0 ? string.Empty : relDir.Substring(0, slash);
            string name = slash < 0 ? relDir : relDir.Substring(slash + 1);
            await EnsureFolderAsync(parentRel, cache, token);

            string parentId = cache[parentRel];
            string id = await FindAsync(name, parentId, FolderMime, token);
            if (id == null)
            {
                string json = $"{{\"name\":\"{Esc(name)}\",\"mimeType\":\"{FolderMime}\",\"parents\":[\"{parentId}\"]}}";
                id = Id(await SendAsync("POST", $"{DriveApi}?fields=id", token, Encoding.UTF8.GetBytes(json), "application/json"));
            }
            cache[relDir] = id;
        }

        // xlsx 를 올리면서 구글 스프레드시트로 바꾼다. 시트(탭) 이름은 엑셀 시트 이름을 그대로 가져가므로 기본 「시트1」 이 남지 않는다.
        private static async Task UploadOneAsync(string path, string name, string parentId, string token)
        {
            byte[] content = File.ReadAllBytes(path);
            string existing = await FindAsync(name, parentId, SheetMime, token);
            if (existing != null)
            {
                // 같은 이름이 있으면 지우고(휴지통) 다시 만든다. 네이티브 시트에 xlsx 를 덮어쓰면 변환이 안 되는 경우가 있어서다.
                await SendAsync("PATCH", $"{DriveApi}/{existing}", token, Encoding.UTF8.GetBytes("{\"trashed\":true}"), "application/json");
            }

            const string boundary = "dgboundary7f3a";
            string meta = $"{{\"name\":\"{Esc(name)}\",\"mimeType\":\"{SheetMime}\",\"parents\":[\"{parentId}\"]}}";
            var body = new List<byte>();
            body.AddRange(Encoding.UTF8.GetBytes($"--{boundary}\r\nContent-Type: application/json; charset=UTF-8\r\n\r\n{meta}\r\n"));
            body.AddRange(Encoding.UTF8.GetBytes($"--{boundary}\r\nContent-Type: {XlsxMime}\r\n\r\n"));
            body.AddRange(content);
            body.AddRange(Encoding.UTF8.GetBytes($"\r\n--{boundary}--"));
            await SendAsync("POST", $"{UploadApi}?uploadType=multipart&fields=id", token, body.ToArray(), $"multipart/related; boundary={boundary}");
        }

        // ---------- 다운로드 ----------

        public static async Task<int> DownloadAsync(string rootFolderId, string outputDir, string token)
        {
            string tempDir = outputDir + ".tmp";
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
            Directory.CreateDirectory(tempDir);

            try
            {
                var jobs = new List<(string id, string path, bool sheet)>();
                await CollectAsync(rootFolderId, tempDir, token, jobs);
                if (jobs.Count == 0)
                {
                    throw new Exception("받을 스프레드시트가 0개다. 폴더 URL 과 권한을 확인한다.");
                }

                for (int i = 0; i < jobs.Count; i += Parallel)
                {
                    await Task.WhenAll(jobs.Skip(i).Take(Parallel).Select(j => SaveAsync(j.id, j.path, j.sheet, token)));
                }

                // 다 받은 뒤에 바꿔 끼운다. 중간에 실패해도 직전 사본이 남는다.
                if (Directory.Exists(outputDir))
                {
                    Directory.Delete(outputDir, true);
                }
                Directory.Move(tempDir, outputDir);
                return jobs.Count;
            }
            catch
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
                throw;
            }
        }

        private static async Task CollectAsync(string folderId, string dir, string token, List<(string, string, bool)> jobs)
        {
            foreach (DriveFile child in await ListChildrenAsync(folderId, token))
            {
                string safe = Safe(child.name);
                if (child.mimeType == FolderMime)
                {
                    string sub = Path.Combine(dir, safe);
                    Directory.CreateDirectory(sub);
                    await CollectAsync(child.id, sub, token, jobs);
                }
                else if (child.mimeType == SheetMime || child.mimeType == XlsxMime)
                {
                    string file = safe.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) ? safe : safe + ".xlsx";
                    jobs.Add((child.id, Path.Combine(dir, file), child.mimeType == SheetMime));
                }
            }
        }

        private static async Task SaveAsync(string id, string path, bool isSheet, string token)
        {
            string url = isSheet
                ? $"{DriveApi}/{id}/export?mimeType={UnityWebRequest.EscapeURL(XlsxMime)}"
                : $"{DriveApi}/{id}?alt=media";
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                req.downloadHandler = new DownloadHandlerFile(path) { removeFileOnAbort = true };
                req.SetRequestHeader("Authorization", $"Bearer {token}");
                req.timeout = 120;
                await WaitAsync(req, path);
            }
        }

        // ---------- 공통 ----------

        private static async Task<List<DriveFile>> ListChildrenAsync(string folderId, string token)
        {
            var all = new List<DriveFile>();
            string pageToken = null;
            do
            {
                string q = UnityWebRequest.EscapeURL($"'{folderId}' in parents and trashed=false");
                string url = $"{DriveApi}?q={q}&fields=nextPageToken,files(id,name,mimeType)&pageSize=1000&orderBy=name";
                if (pageToken != null)
                {
                    url += "&pageToken=" + UnityWebRequest.EscapeURL(pageToken);
                }
                DriveList page = JsonUtility.FromJson<DriveList>(await SendAsync("GET", url, token, null, null));
                if (page?.files != null)
                {
                    all.AddRange(page.files);
                }
                pageToken = page?.nextPageToken;
            }
            while (string.IsNullOrEmpty(pageToken) == false);
            return all;
        }

        private static async Task<string> FindAsync(string name, string parentId, string mime, string token)
        {
            string q = $"name='{name.Replace("\\", "\\\\").Replace("'", "\\'")}' and '{parentId}' in parents and mimeType='{mime}' and trashed=false";
            string json = await SendAsync("GET", $"{DriveApi}?q={UnityWebRequest.EscapeURL(q)}&fields=files(id)", token, null, null);
            DriveList list = JsonUtility.FromJson<DriveList>(json);
            return list?.files != null && list.files.Length > 0 ? list.files[0].id : null;
        }

        private static async Task<string> SendAsync(string method, string url, string token, byte[] body, string contentType)
        {
            using (var req = new UnityWebRequest(url, method))
            {
                if (body != null)
                {
                    req.uploadHandler = new UploadHandlerRaw(body);
                    req.SetRequestHeader("Content-Type", contentType);
                }
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Authorization", $"Bearer {token}");
                req.timeout = 180;
                await WaitAsync(req, url);
                return req.downloadHandler.text;
            }
        }

        private static async Task WaitAsync(UnityWebRequest req, string what)
        {
            UnityWebRequestAsyncOperation op = req.SendWebRequest();
            while (op.isDone == false)
            {
                await Task.Yield();
            }
            if (req.result != UnityWebRequest.Result.Success)
            {
                string text = req.downloadHandler is DownloadHandlerBuffer b ? b.text : string.Empty;
                throw new Exception($"Drive 요청 실패 ({req.responseCode}) {what}: {req.error} {text}");
            }
        }

        private static string Id(string json) => JsonUtility.FromJson<DriveFile>(json).id;
        private static string Esc(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");

        private static string Safe(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }
            return name;
        }

        [Serializable]
        private class DriveFile
        {
            public string id;
            public string name;
            public string mimeType;
        }

        [Serializable]
        private class DriveList
        {
            public string nextPageToken;
            public DriveFile[] files;
        }
    }
}
