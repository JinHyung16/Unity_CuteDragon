using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;

namespace Game.Core
{
    public enum AssetReferenceChannelType
    {
        Direct,
        Atlas,
        Text,
    }

    public enum AssetReferenceMatchType
    {
        Reference,
        Packed,
        ExactKey,
        PrefixKey,
        FolderKey,
        StemKey,
        StemPrefix,
        LabelLoad,
    }

    public class AssetReference
    {
        public string ConsumerPath;

        public AssetReferenceChannelType Channel;

        public AssetReferenceMatchType Match;

        public string Detail;

        public int Line;
    }

    public class ArtAsset
    {
        public string AssetPath;

        public string Guid;

        public string FileName;

        public string Extension;

        public string Group;

        public string Key;

        public string SlashKey;

        public string FolderKey;

        public string Address;

        public string Label;

        public long ByteSize;

        public List<AssetReference> ReferenceList = new List<AssetReference>();

        public int CountOf(AssetReferenceChannelType channel)
        {
            var count = 0;
            for(int i = 0; i < ReferenceList.Count; ++i)
            {
                if (ReferenceList[i].Channel == channel)
                {
                    count++;
                }
            }
            return count;
        }
    }

    public static class AssetReferenceIndex
    {
        public const string ArtRoot = "Assets/_Art";

        private static readonly string[] ConsumerExtensionArray =
        {
            ".prefab", ".unity", ".asset", ".mat", ".controller", ".overrideController",
            ".anim", ".spriteatlasv2", ".spriteatlas", ".playable", ".shadergraph",
        };

        private static readonly string[] TextRootArray =
        {
            "Assets/GameData", "Assets/Resources", "Assets/Scripts", "Assets/Scriptables",
        };

        private static readonly string[] TextExtensionArray =
        {
            ".json", ".js", ".act", ".cs", ".asset", ".txt",
        };

        private static readonly string[] SkipRootArray =
        {
            "Assets/AddressableAssetsData",
        };

        private static readonly Regex TokenPattern =
            new Regex(@"[A-Za-z0-9_][A-Za-z0-9_/\.\-]{2,159}", RegexOptions.Compiled);

        private static readonly Regex QuotedPattern =
            new Regex("\"((?:[^\"\\\\\r\n]|\\\\.){2,160})\"", RegexOptions.Compiled);

        private static readonly Regex JsonPairPattern =
            new Regex("\"([A-Za-z0-9_]+)\"\\s*:\\s*(\"(?:[^\"\\\\]|\\\\.)*\"|\\[[^\\]]*\\])", RegexOptions.Compiled);

        private static readonly string[] ArtKeyHintArray =
        {
            "path", "sprite", "icon", "art", "image", "texture",
            "video", "audio", "clip", "anim", "bg", "prefix", "suffix",
        };

        private static List<ArtAsset> _assetList = new List<ArtAsset>();

        private static Dictionary<string, ArtAsset> _pathDict =
            new Dictionary<string, ArtAsset>(1024, StringComparer.OrdinalIgnoreCase);

        private static Dictionary<string, List<ArtAsset>> _keyDict =
            new Dictionary<string, List<ArtAsset>>(1024, StringComparer.OrdinalIgnoreCase);

        private static Dictionary<string, List<ArtAsset>> _folderDict =
            new Dictionary<string, List<ArtAsset>>(128, StringComparer.OrdinalIgnoreCase);

        private static Dictionary<string, List<ArtAsset>> _consumerDict =
            new Dictionary<string, List<ArtAsset>>(512, StringComparer.OrdinalIgnoreCase);

        private static Dictionary<string, List<ArtAsset>> _stemDict =
            new Dictionary<string, List<ArtAsset>>(1024, StringComparer.OrdinalIgnoreCase);

        private static List<string> _labelLoaderList = new List<string>();

        private static string[] _sortedKeyArray = new string[0];

        private static string[] _sortedStemArray = new string[0];

        private static List<string> _groupList = new List<string>();

        public static double BuildSeconds;

        public static int ConsumerFileCount;

        public static int TextFileCount;

        public static int ReferenceCount;

        public static bool IsBuilt => _assetList.Count > 0;

        public static IReadOnlyList<ArtAsset> AssetList => _assetList;

        public static IReadOnlyList<string> GroupList => _groupList;

        public static List<string> Consumers()
        {
            var list = new List<string>(_consumerDict.Keys);
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        public static List<ArtAsset> ArtOf(string consumerPath)
        {
            if (string.IsNullOrEmpty(consumerPath) == false
                && _consumerDict.TryGetValue(consumerPath, out var list))
            {
                return list;
            }
            return new List<ArtAsset>();
        }

        public static void Build()
        {
            var watch = Stopwatch.StartNew();

            _assetList.Clear();
            _pathDict.Clear();
            _keyDict.Clear();
            _folderDict.Clear();
            _consumerDict.Clear();
            _stemDict.Clear();
            _labelLoaderList.Clear();
            _groupList.Clear();
            ReferenceCount = 0;
            ConsumerFileCount = 0;
            TextFileCount = 0;

            try
            {
                CollectArt();
                ApplyAddressables();
                BuildLookups();
                ScanReferences();
                ScanText();
                ScanLabelLoads();
                SortReferences();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            watch.Stop();
            BuildSeconds = watch.Elapsed.TotalSeconds;
        }

        public static string Report()
        {
            var direct = 0;
            var atlas = 0;
            var text = 0;
            var unused = 0;
            for(int i = 0; i < _assetList.Count; ++i)
            {
                var asset = _assetList[i];
                direct += asset.CountOf(AssetReferenceChannelType.Direct);
                atlas += asset.CountOf(AssetReferenceChannelType.Atlas);
                text += asset.CountOf(AssetReferenceChannelType.Text);
                if (asset.ReferenceList.Count == 0)
                {
                    unused++;
                }
            }
            return $"아트 {_assetList.Count} · 참조 {ReferenceCount} (직접 {direct} / 아틀라스 {atlas} / 문자열 {text})"
                   + $" · 미사용 {unused} · 사용처 {_consumerDict.Count}"
                   + $" · 스캔 {ConsumerFileCount + TextFileCount} · {BuildSeconds:0.00}s";
        }

        public static string ToCsv(IReadOnlyList<ArtAsset> assets)
        {
            var builder = new StringBuilder(1 << 16);
            builder.AppendLine("ArtPath,Key,Address,ReferenceCount,Consumer,Channel,Match,Detail,Line");
            for(int i = 0; i < assets.Count; ++i)
            {
                var asset = assets[i];
                if (asset.ReferenceList.Count == 0)
                {
                    builder.AppendLine(string.Join(",", Escape(asset.AssetPath), Escape(asset.Key),
                        Escape(asset.Address), "0", string.Empty, string.Empty, string.Empty,
                        string.Empty, string.Empty));
                    continue;
                }
                for(int j = 0; j < asset.ReferenceList.Count; ++j)
                {
                    var reference = asset.ReferenceList[j];
                    builder.AppendLine(string.Join(",", Escape(asset.AssetPath), Escape(asset.Key),
                        Escape(asset.Address), asset.ReferenceList.Count.ToString(CultureInfo.InvariantCulture),
                        Escape(reference.ConsumerPath), reference.Channel.ToString(), reference.Match.ToString(),
                        Escape(reference.Detail), reference.Line.ToString(CultureInfo.InvariantCulture)));
                }
            }
            return builder.ToString();
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            if (value.IndexOf(',') < 0 && value.IndexOf('"') < 0)
            {
                return value;
            }
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static void CollectArt()
        {
            if (Directory.Exists(ArtRoot) == false)
            {
                return;
            }

            var files = Directory.GetFiles(ArtRoot, "*", SearchOption.AllDirectories);
            for(int i = 0; i < files.Length; ++i)
            {
                var path = files[i].Replace('\\', '/');
                if (path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var asset = new ArtAsset
                {
                    AssetPath = path,
                    Guid = AssetDatabase.AssetPathToGUID(path),
                    FileName = Path.GetFileNameWithoutExtension(path),
                    Extension = Path.GetExtension(path).ToLowerInvariant(),
                    ByteSize = new FileInfo(path).Length,
                };

                var relative = path.Substring(ArtRoot.Length + 1);
                var directory = Path.GetDirectoryName(relative);
                directory = string.IsNullOrEmpty(directory) ? string.Empty : directory.Replace('\\', '/');

                asset.Group = directory.Length == 0 ? "(root)" : directory;
                asset.FolderKey = directory.Length == 0
                    ? string.Empty
                    : directory.Substring(directory.LastIndexOf('/') + 1).ToLowerInvariant();

                var keyPath = directory.Length == 0 ? asset.FileName : directory + "/" + asset.FileName;
                if (keyPath.StartsWith("Game/", StringComparison.OrdinalIgnoreCase))
                {
                    keyPath = keyPath.Substring(5);
                }
                asset.SlashKey = keyPath.ToLowerInvariant();
                asset.Key = asset.SlashKey.Replace('/', '_');

                _assetList.Add(asset);
                _pathDict[path] = asset;
            }

            _assetList.Sort((a, b) => string.Compare(a.AssetPath, b.AssetPath, StringComparison.OrdinalIgnoreCase));

            var groups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for(int i = 0; i < _assetList.Count; ++i)
            {
                groups.Add(_assetList[i].Group);
            }
            _groupList.AddRange(groups);
            _groupList.Sort(StringComparer.OrdinalIgnoreCase);
        }

        private static void ApplyAddressables()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                return;
            }

            var entries = new List<AddressableAssetEntry>(4096);
            settings.GetAllAssets(entries, false);
            for(int i = 0; i < entries.Count; ++i)
            {
                var entry = entries[i];
                if (entry == null || string.IsNullOrEmpty(entry.AssetPath))
                {
                    continue;
                }
                if (_pathDict.TryGetValue(entry.AssetPath, out var asset) == false)
                {
                    continue;
                }

                asset.Address = entry.address;
                if (string.IsNullOrEmpty(entry.address) == false
                    && entry.address.StartsWith(ArtAddress.AddressPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    asset.Key = entry.address.Substring(ArtAddress.AddressPrefix.Length).ToLowerInvariant();
                }

                var labels = new List<string>(entry.labels);
                asset.Label = labels.Count == 0 ? string.Empty : string.Join(" ", labels);
            }
        }

        private static void BuildLookups()
        {
            for(int i = 0; i < _assetList.Count; ++i)
            {
                var asset = _assetList[i];
                Add(_keyDict, asset.Key, asset);
                Add(_keyDict, asset.SlashKey.Replace('/', '_'), asset);
                Add(_folderDict, asset.FolderKey, asset);
                Add(_stemDict, asset.FileName.ToLowerInvariant(), asset);
            }

            var keys = new List<string>(_keyDict.Keys);
            keys.Sort(StringComparer.OrdinalIgnoreCase);
            _sortedKeyArray = keys.ToArray();

            var stems = new List<string>(_stemDict.Keys);
            stems.Sort(StringComparer.OrdinalIgnoreCase);
            _sortedStemArray = stems.ToArray();
        }

        private static void Add(Dictionary<string, List<ArtAsset>> map, string key, ArtAsset asset)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            if (map.TryGetValue(key, out var list) == false)
            {
                list = new List<ArtAsset>(4);
                map[key] = list;
            }
            if (list.Contains(asset) == false)
            {
                list.Add(asset);
            }
        }

        private static void ScanReferences()
        {
            var files = CollectFiles("Assets", ConsumerExtensionArray);
            for(int i = 0; i < files.Count; ++i)
            {
                var path = files[i];
                if (i % 32 == 0)
                {
                    EditorUtility.DisplayProgressBar("에셋 참조 스캔", "참조 스캔 " + path, (float)i / files.Count);
                }
                ConsumerFileCount++;

                var isAtlas = path.EndsWith(".spriteatlasv2", StringComparison.OrdinalIgnoreCase)
                              || path.EndsWith(".spriteatlas", StringComparison.OrdinalIgnoreCase);

                var dependencies = AssetDatabase.GetDependencies(path, false);
                for(int j = 0; j < dependencies.Length; ++j)
                {
                    var dependency = dependencies[j].Replace('\\', '/');
                    if (string.Equals(dependency, path, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (AssetDatabase.IsValidFolder(dependency))
                    {
                        if (isAtlas)
                        {
                            AddFolderPack(path, dependency);
                        }
                        continue;
                    }

                    if (_pathDict.TryGetValue(dependency, out var asset) == false)
                    {
                        continue;
                    }
                    AddReference(asset, path, isAtlas ? AssetReferenceChannelType.Atlas : AssetReferenceChannelType.Direct,
                        isAtlas ? AssetReferenceMatchType.Packed : AssetReferenceMatchType.Reference, string.Empty, 0);
                }
            }
        }

        private static void AddFolderPack(string atlasPath, string folder)
        {
            for(int i = 0; i < _assetList.Count; ++i)
            {
                var asset = _assetList[i];
                if (asset.AssetPath.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase) == false)
                {
                    continue;
                }
                if (asset.Extension != ".png" && asset.Extension != ".jpg" && asset.Extension != ".psd")
                {
                    continue;
                }
                AddReference(asset, atlasPath, AssetReferenceChannelType.Atlas, AssetReferenceMatchType.Packed, folder, 0);
            }
        }

        private static void ScanText()
        {
            var files = new List<string>(2048);
            for(int i = 0; i < TextRootArray.Length; ++i)
            {
                files.AddRange(CollectFiles(TextRootArray[i], TextExtensionArray));
            }

            for(int i = 0; i < files.Count; ++i)
            {
                var path = files[i];
                if (i % 64 == 0)
                {
                    EditorUtility.DisplayProgressBar("에셋 참조 스캔", "문자열 스캔 " + path, (float)i / files.Count);
                }
                TextFileCount++;
                ScanTextFile(path);
            }
        }

        private static void ScanTextFile(string path)
        {
            string text;
            try
            {
                text = File.ReadAllText(path);
            }
            catch (IOException)
            {
                return;
            }

            var lines = LineStarts(text);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var extension = Path.GetExtension(path).ToLowerInvariant();

            if (extension == ".json")
            {
                var pairs = JsonPairPattern.Matches(text);
                for(int i = 0; i < pairs.Count; ++i)
                {
                    var artish = IsArtKey(pairs[i].Groups[1].Value);
                    var value = pairs[i].Groups[2];
                    var quoted = QuotedPattern.Matches(value.Value);
                    for(int j = 0; j < quoted.Count; ++j)
                    {
                        Consider(path, quoted[j].Groups[1].Value,
                            LineOf(lines, value.Index + quoted[j].Index), artish, artish, seen);
                    }
                }
                return;
            }

            if (extension == ".cs")
            {
                if (text.IndexOf("AtlasLabel", StringComparison.Ordinal) >= 0)
                {
                    _labelLoaderList.Add(path);
                }

                var quoted = QuotedPattern.Matches(text);
                for(int i = 0; i < quoted.Count; ++i)
                {
                    Consider(path, quoted[i].Groups[1].Value, LineOf(lines, quoted[i].Index), true, false, seen);
                }
                return;
            }

            var allowFolder = extension == ".js" || extension == ".act";
            var tokens = TokenPattern.Matches(text);
            for(int i = 0; i < tokens.Count; ++i)
            {
                Consider(path, tokens[i].Value, LineOf(lines, tokens[i].Index), true, allowFolder, seen);
            }
        }

        private static void Consider(string path, string raw, int line, bool allowPrefix, bool allowFolder,
            HashSet<string> seen)
        {
            var token = Normalize(raw);
            if (token.Length < 3 || seen.Add(token) == false)
            {
                return;
            }

            if (_keyDict.TryGetValue(token, out var exact))
            {
                for(int i = 0; i < exact.Count; ++i)
                {
                    AddReference(exact[i], path, AssetReferenceChannelType.Text, AssetReferenceMatchType.ExactKey, raw, line);
                }
                return;
            }

            if (allowPrefix && AddPrefixMatches(path, token, raw, line))
            {
                return;
            }

            if (allowFolder == false)
            {
                return;
            }

            if (AddStemMatches(path, token, raw, line))
            {
                return;
            }

            if (token.IndexOf('_') >= 0)
            {
                return;
            }
            if (_folderDict.TryGetValue(token, out var folder) == false || folder.Count > 64)
            {
                return;
            }
            for(int i = 0; i < folder.Count; ++i)
            {
                if (IsDeepGroup(folder[i]) == false)
                {
                    continue;
                }
                AddReference(folder[i], path, AssetReferenceChannelType.Text, AssetReferenceMatchType.FolderKey, raw, line);
            }
        }

        private static bool IsArtKey(string key)
        {
            for(int i = 0; i < ArtKeyHintArray.Length; ++i)
            {
                if (key.IndexOf(ArtKeyHintArray[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsDeepGroup(ArtAsset asset)
        {
            var depth = 0;
            for(int i = 0; i < asset.Group.Length; ++i)
            {
                if (asset.Group[i] == '/')
                {
                    depth++;
                }
            }
            return depth >= 2;
        }

        private static bool AddPrefixMatches(string path, string token, string raw, int line)
        {
            if (token.Length < 6)
            {
                return false;
            }

            var index = LowerBound(token);
            var hits = 0;
            for(int i = index; i < _sortedKeyArray.Length; ++i)
            {
                if (_sortedKeyArray[i].StartsWith(token, StringComparison.OrdinalIgnoreCase) == false)
                {
                    break;
                }
                hits++;
                if (hits > 64)
                {
                    return false;
                }
            }
            if (hits == 0)
            {
                return false;
            }

            for(int i = index; i < index + hits; ++i)
            {
                var list = _keyDict[_sortedKeyArray[i]];
                for(int j = 0; j < list.Count; ++j)
                {
                    AddReference(list[j], path, AssetReferenceChannelType.Text, AssetReferenceMatchType.PrefixKey, raw, line);
                }
            }
            return true;
        }

        private static bool AddStemMatches(string path, string token, string raw, int line)
        {
            var hit = false;

            if (_stemDict.TryGetValue(token, out var exact))
            {
                for(int i = 0; i < exact.Count; ++i)
                {
                    AddReference(exact[i], path, AssetReferenceChannelType.Text, AssetReferenceMatchType.StemKey, raw, line);
                }
                hit = true;
            }

            var stemPrefix = token + "_";
            var index = LowerBound(_sortedStemArray, stemPrefix);
            var hits = 0;
            for(int i = index; i < _sortedStemArray.Length; ++i)
            {
                if (_sortedStemArray[i].StartsWith(stemPrefix, StringComparison.OrdinalIgnoreCase) == false)
                {
                    break;
                }
                hits++;
                if (hits > 128)
                {
                    return hit;
                }
            }

            for(int i = index; i < index + hits; ++i)
            {
                var list = _stemDict[_sortedStemArray[i]];
                for(int j = 0; j < list.Count; ++j)
                {
                    AddReference(list[j], path, AssetReferenceChannelType.Text, AssetReferenceMatchType.StemPrefix, raw, line);
                }
                hit = true;
            }
            return hit;
        }

        private static void ScanLabelLoads()
        {
            if (_labelLoaderList.Count == 0)
            {
                return;
            }

            for(int i = 0; i < _assetList.Count; ++i)
            {
                var asset = _assetList[i];
                if (asset.Extension != ".spriteatlasv2" && asset.Extension != ".spriteatlas")
                {
                    continue;
                }
                if (string.IsNullOrEmpty(asset.Label)
                    || asset.Label.IndexOf(ArtAddress.AtlasLabel, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }
                for(int j = 0; j < _labelLoaderList.Count; ++j)
                {
                    AddReference(asset, _labelLoaderList[j], AssetReferenceChannelType.Text, AssetReferenceMatchType.LabelLoad,
                        ArtAddress.AtlasLabel, 0);
                }
            }
        }

        private static int LowerBound(string token)
        {
            return LowerBound(_sortedKeyArray, token);
        }

        private static int LowerBound(string[] sorted, string token)
        {
            var low = 0;
            var high = sorted.Length;
            while (low < high)
            {
                var mid = (low + high) / 2;
                if (string.Compare(sorted[mid], token, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    low = mid + 1;
                }
                else
                {
                    high = mid;
                }
            }
            return low;
        }

        private static string Normalize(string raw)
        {
            var token = raw.ToLowerInvariant();
            if (token.StartsWith(ArtAddress.AddressPrefix, StringComparison.Ordinal))
            {
                token = token.Substring(ArtAddress.AddressPrefix.Length);
            }
            var dot = token.LastIndexOf('.');
            if (dot > 0 && token.Length - dot <= 5)
            {
                token = token.Substring(0, dot);
            }
            return token.Replace('/', '_').Replace('\\', '_').Trim('_');
        }

        private static List<int> LineStarts(string text)
        {
            var starts = new List<int>(1024);
            starts.Add(0);
            for(int i = 0; i < text.Length; ++i)
            {
                if (text[i] == '\n')
                {
                    starts.Add(i + 1);
                }
            }
            return starts;
        }

        private static int LineOf(List<int> starts, int index)
        {
            var low = 0;
            var high = starts.Count - 1;
            while (low < high)
            {
                var mid = (low + high + 1) / 2;
                if (starts[mid] <= index)
                {
                    low = mid;
                }
                else
                {
                    high = mid - 1;
                }
            }
            return low + 1;
        }

        private static void AddReference(ArtAsset asset, string consumerPath, AssetReferenceChannelType channel,
            AssetReferenceMatchType match, string detail, int line)
        {
            for(int i = 0; i < asset.ReferenceList.Count; ++i)
            {
                var exist = asset.ReferenceList[i];
                if (exist.Channel != channel
                    || string.Equals(exist.ConsumerPath, consumerPath, StringComparison.OrdinalIgnoreCase) == false)
                {
                    continue;
                }
                if (channel == AssetReferenceChannelType.Atlas)
                {
                    return;
                }
                if (exist.Match == match && string.Equals(exist.Detail, detail, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            asset.ReferenceList.Add(new AssetReference
            {
                ConsumerPath = consumerPath,
                Channel = channel,
                Match = match,
                Detail = detail,
                Line = line,
            });
            ReferenceCount++;
            Add(_consumerDict, consumerPath, asset);
        }

        private static void SortReferences()
        {
            for(int i = 0; i < _assetList.Count; ++i)
            {
                _assetList[i].ReferenceList.Sort(CompareReference);
            }
        }

        private static int CompareReference(AssetReference a, AssetReference b)
        {
            if (a.Channel != b.Channel)
            {
                return a.Channel.CompareTo(b.Channel);
            }
            return string.Compare(a.ConsumerPath, b.ConsumerPath, StringComparison.OrdinalIgnoreCase);
        }

        private static List<string> CollectFiles(string root, string[] extensions)
        {
            var result = new List<string>(1024);
            if (Directory.Exists(root) == false)
            {
                return result;
            }

            var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
            for(int i = 0; i < files.Length; ++i)
            {
                var path = files[i].Replace('\\', '/');
                if (path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (IsSkipped(path))
                {
                    continue;
                }

                var extension = Path.GetExtension(path).ToLowerInvariant();
                for(int j = 0; j < extensions.Length; ++j)
                {
                    if (extension == extensions[j])
                    {
                        result.Add(path);
                        break;
                    }
                }
            }
            return result;
        }

        private static bool IsSkipped(string path)
        {
            for(int i = 0; i < SkipRootArray.Length; ++i)
            {
                if (path.StartsWith(SkipRootArray[i] + "/", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
