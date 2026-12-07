using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.U2D;
using UnityEngine;

namespace Game.Core
{
    public static class ArtBuildValidator
    {
        private const string AtlasFolder = "Assets/_Art/_Atlas";

        private const string DataFolder = "Assets/GameData";

        private const string ArtFolder = "Assets/_Art/";

        private const string CodeKeyPrefix = "Weapon/";

        private const int MaxShown = 40;

        private static readonly HashSet<string> SkipColumnSet = new HashSet<string>
        {
            "FilePath", "FolderPath", "AndroidProductPath", "IosProductPath",
        };

        private class AtlasInfo
        {
            public string Name;

            public string Path;

            public bool Bind;

            public AddressableAssetEntry Entry;

            public readonly HashSet<string> Members = new HashSet<string>();

            public readonly HashSet<string> SpriteNames = new HashSet<string>();
        }

        [MenuItem("Tools/Art/Validate Art Setup")]
        private static void Run()
        {
            var errors = Validate(out var warnings);
            if (warnings.Count > 0)
            {
                Debug.LogWarning(Format(warnings));
            }
            if (errors.Count == 0)
            {
                Debug.Log("[ArtBuildValidator] 막을 문제 없음");
                return;
            }
            Debug.LogError(Format(errors));
        }

        public static void ThrowIfInvalid()
        {
            var errors = Validate(out var warnings);
            if (warnings.Count > 0)
            {
                Debug.LogWarning(Format(warnings));
            }
            if (errors.Count > 0)
            {
                throw new Exception(Format(errors));
            }
        }

        public static List<string> Validate()
        {
            return Validate(out _);
        }

        public static List<string> Validate(out List<string> warnings)
        {
            warnings = new List<string>();
            var errors = new List<string>();
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                errors.Add("AddressableAssetSettings 를 못 찾았다");
                return errors;
            }

            var atlases = LoadAtlases(settings);
            var addresses = CollectAddresses(settings);
            CheckAtlases(atlases, errors, warnings);
            CheckResourcesPrefabs(settings, atlases, warnings);
            CheckTablePaths(atlases, addresses, errors);
            return errors;
        }

        private static string Format(List<string> errors)
        {
            var shown = errors.Count > MaxShown ? errors.GetRange(0, MaxShown) : errors;
            var text = $"[ArtBuildValidator] 문제 {errors.Count}건\n" + string.Join("\n", shown);
            return errors.Count > MaxShown ? text + $"\n... 외 {errors.Count - MaxShown}건 (Tools/Art/Validate Art Setup 으로 전체 확인)" : text;
        }

        private static List<AtlasInfo> LoadAtlases(AddressableAssetSettings settings)
        {
            var list = new List<AtlasInfo>(48);
            var files = Directory.GetFiles(AtlasFolder, "*.spriteatlasv2");
            Array.Sort(files, string.CompareOrdinal);
            for(int i = 0; i < files.Length; ++i)
            {
                var path = files[i].Replace('\\', '/');
                var info = new AtlasInfo
                {
                    Name = Path.GetFileNameWithoutExtension(path),
                    Path = path,
                    Bind = Regex.IsMatch(File.ReadAllText(path + ".meta"), @"bindAsDefault:\s*1"),
                    Entry = settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path)),
                };
                var packables = AssetDatabase.LoadAssetAtPath<UnityEngine.U2D.SpriteAtlas>(path).GetPackables();
                for(int j = 0; j < packables.Length; ++j)
                {
                    var packablePath = AssetDatabase.GetAssetPath(packables[j]);
                    if (AssetDatabase.IsValidFolder(packablePath))
                    {
                        var guids = AssetDatabase.FindAssets("t:Sprite", new[] { packablePath });
                        for(int k = 0; k < guids.Length; ++k)
                        {
                            AddMember(info, AssetDatabase.GUIDToAssetPath(guids[k]));
                        }
                    }
                    else
                    {
                        AddMember(info, packablePath);
                    }
                }
                list.Add(info);
            }
            return list;
        }

        private static void AddMember(AtlasInfo info, string assetPath)
        {
            info.Members.Add(assetPath);
            info.SpriteNames.Add(Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant());
            var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for(int i = 0; i < assets.Length; ++i)
            {
                if (assets[i] is Sprite sprite)
                {
                    info.SpriteNames.Add(sprite.name.ToLowerInvariant());
                }
            }
        }

        private static HashSet<string> CollectAddresses(AddressableAssetSettings settings)
        {
            var set = new HashSet<string>();
            var gathered = new List<AddressableAssetEntry>();
            foreach (var group in settings.groups)
            {
                if (group == null)
                {
                    continue;
                }
                foreach (var entry in group.entries)
                {
                    set.Add(entry.address);
                    if (entry.IsFolder)
                    {
                        gathered.Clear();
                        entry.GatherAllAssets(gathered, false, true, true);
                        for(int i = 0; i < gathered.Count; ++i)
                        {
                            set.Add(gathered[i].address);
                        }
                    }
                }
            }
            return set;
        }

        private static void CheckAtlases(List<AtlasInfo> atlases, List<string> errors, List<string> warnings)
        {
            for(int i = 0; i < atlases.Count; ++i)
            {
                var atlas = atlases[i];
                if (atlas.Members.Count == 0)
                {
                    warnings.Add($"[아틀라스] {atlas.Name}: 묶는 그림이 하나도 없다. 안 쓰면 지운다");
                }
                CheckRegistration(atlas.Name, atlas.Bind, atlas.Entry, errors);
            }
        }

        public static List<string> ValidateAtlasRegistration()
        {
            var errors = new List<string>();
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null || Directory.Exists(AtlasFolder) == false)
            {
                return errors;
            }
            var files = Directory.GetFiles(AtlasFolder, "*.spriteatlasv2");
            Array.Sort(files, string.CompareOrdinal);
            for(int i = 0; i < files.Length; ++i)
            {
                var path = files[i].Replace('\\', '/');
                CheckRegistration(Path.GetFileNameWithoutExtension(path),
                    Regex.IsMatch(File.ReadAllText(path + ".meta"), @"bindAsDefault:\s*1"),
                    settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(path)), errors);
            }
            return errors;
        }

        private static void CheckRegistration(string name, bool bind, AddressableAssetEntry entry, List<string> errors)
        {
            if (entry != null)
            {
                var expected = ArtAddress.AtlasAddress(name);
                if (entry.address != expected)
                {
                    errors.Add($"[아틀라스] {name}: 어드레서블 주소가 {entry.address} 인데 로더는 {expected} 를 찾는다");
                }
                if (entry.labels.Contains(ArtAddress.AtlasLabel) == false)
                {
                    errors.Add($"[아틀라스] {name}: 라벨 {ArtAddress.AtlasLabel} 이 없다. 로더가 못 집는다");
                }
            }
            else if (bind == false)
            {
                errors.Add($"[아틀라스] {name}: 어드레서블에도 없고 빌드 포함(bindAsDefault)도 꺼져 있어 어디서도 못 쓴다");
            }
        }

        private static void CheckResourcesPrefabs(AddressableAssetSettings settings, List<AtlasInfo> atlases, List<string> warnings)
        {
            var memberAtlas = new Dictionary<string, List<AtlasInfo>>();
            for(int i = 0; i < atlases.Count; ++i)
            {
                foreach (var member in atlases[i].Members)
                {
                    if (memberAtlas.TryGetValue(member, out var list) == false)
                    {
                        list = new List<AtlasInfo>(1);
                        memberAtlas[member] = list;
                    }
                    list.Add(atlases[i]);
                }
            }

            var directCache = new Dictionary<string, string[]>();
            var doubled = new Dictionary<string, List<string>>();
            var assetPaths = AssetDatabase.GetAllAssetPaths();
            for(int i = 0; i < assetPaths.Length; ++i)
            {
                var path = assetPaths[i];
                if (path.StartsWith("Assets/") == false || path.Contains("/Resources/") == false || path.EndsWith(".prefab") == false)
                {
                    continue;
                }
                var deps = Dependencies(path, directCache);
                for(int j = 0; j < deps.Count; ++j)
                {
                    if (memberAtlas.TryGetValue(deps[j], out var owners))
                    {
                        for(int k = 0; k < owners.Count; ++k)
                        {
                            if (owners[k].Bind && owners[k].Entry != null)
                            {
                                Add(doubled, owners[k].Name, path);
                            }
                        }
                    }
                    else if (deps[j].StartsWith(ArtFolder) && settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(deps[j])) != null)
                    {
                        Add(doubled, deps[j], path);
                    }
                }
            }

            foreach (var pair in doubled)
            {
                warnings.Add($"[Resources 프리팹] {pair.Key}: Resources 와 어드레서블이 같이 물어 빌드에 한 벌 더 실린다. {Describe(pair.Value)}");
            }
        }

        private static List<string> Dependencies(string root, Dictionary<string, string[]> directCache)
        {
            var result = new List<string>();
            var seen = new HashSet<string> { root };
            var stack = new Stack<string>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var current = stack.Pop();
                if (directCache.TryGetValue(current, out var direct) == false)
                {
                    direct = AssetDatabase.GetDependencies(current, false);
                    directCache[current] = direct;
                }
                for(int i = 0; i < direct.Length; ++i)
                {
                    if (seen.Add(direct[i]) == false)
                    {
                        continue;
                    }
                    result.Add(direct[i]);
                    if (direct[i].EndsWith(".prefab"))
                    {
                        stack.Push(direct[i]);
                    }
                }
            }
            return result;
        }

        private static void Add(Dictionary<string, List<string>> dict, string key, string prefab)
        {
            if (dict.TryGetValue(key, out var list) == false)
            {
                list = new List<string>(4);
                dict[key] = list;
            }
            if (list.Contains(prefab) == false)
            {
                list.Add(prefab);
            }
        }

        private static string Describe(List<string> prefabs)
        {
            var shown = prefabs.Count > 3 ? prefabs.GetRange(0, 3) : prefabs;
            return $"프리팹 {prefabs.Count}개: " + string.Join(", ", shown);
        }

        private static void CheckTablePaths(List<AtlasInfo> atlases, HashSet<string> addresses, List<string> errors)
        {
            var atlasByName = new Dictionary<string, AtlasInfo>(StringComparer.OrdinalIgnoreCase);
            for(int i = 0; i < atlases.Count; ++i)
            {
                atlasByName[atlases[i].Name] = atlases[i];
            }

            var resourcesSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var artSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var assetPaths = AssetDatabase.GetAllAssetPaths();
            for(int i = 0; i < assetPaths.Length; ++i)
            {
                var path = assetPaths[i];
                var dot = path.LastIndexOf('.');
                if (path.StartsWith("Assets/") == false || dot < 0)
                {
                    continue;
                }
                var bare = path.Substring(0, dot);
                var marker = bare.LastIndexOf("/Resources/", StringComparison.Ordinal);
                if (marker >= 0)
                {
                    resourcesSet.Add(bare.Substring(marker + "/Resources/".Length));
                }
                if (path.StartsWith(ArtFolder))
                {
                    artSet.Add(bare.Substring(ArtFolder.Length));
                }
            }

            var files = Directory.GetFiles(DataFolder, "*.json");
            Array.Sort(files, string.CompareOrdinal);
            var missing = new Dictionary<string, int>();
            for(int i = 0; i < files.Length; ++i)
            {
                JToken root;
                try
                {
                    root = JToken.Parse(File.ReadAllText(files[i]));
                }
                catch (Exception)
                {
                    continue;
                }
                if (root is JArray rows == false)
                {
                    continue;
                }
                var table = Path.GetFileNameWithoutExtension(files[i]);
                foreach (var row in rows)
                {
                    if (row is JObject obj == false)
                    {
                        continue;
                    }
                    foreach (var property in obj.Properties())
                    {
                        var column = property.Name;
                        if ((column.EndsWith("Path") == false && column.EndsWith("Paths") == false) || SkipColumnSet.Contains(column)
                            || property.Value.Type != JTokenType.String)
                        {
                            continue;
                        }
                        var parts = ((string)property.Value).Split(';');
                        for(int p = 0; p < parts.Length; ++p)
                        {
                            var value = parts[p].Trim();
                            if (value.Length == 0)
                            {
                                continue;
                            }
                            var problem = Resolve(value, atlasByName, addresses, resourcesSet, artSet);
                            if (problem != null)
                            {
                                var key = $"[표 경로] {table}.{column} = {value} : {problem}";
                                missing[key] = missing.TryGetValue(key, out var count) ? count + 1 : 1;
                            }
                        }
                    }
                }
            }
            foreach (var pair in missing)
            {
                errors.Add(pair.Value > 1 ? $"{pair.Key} ({pair.Value}행)" : pair.Key);
            }
        }

        private static string Resolve(string value, Dictionary<string, AtlasInfo> atlasByName, HashSet<string> addresses,
            HashSet<string> resourcesSet, HashSet<string> artSet)
        {
            if (value.StartsWith(CodeKeyPrefix, StringComparison.Ordinal))
            {
                return null;
            }
            var slash = value.IndexOf('/');
            if (slash > 0 && atlasByName.TryGetValue(value.Substring(0, slash), out var atlas))
            {
                var spriteName = value.Substring(value.LastIndexOf('/') + 1).ToLowerInvariant();
                if (atlas.SpriteNames.Contains(spriteName) == false)
                {
                    return $"아틀라스 {atlas.Name} 에 {spriteName} 가 없다";
                }
                if (atlas.Entry == null || atlas.Entry.labels.Contains(ArtAddress.AtlasLabel) == false)
                {
                    return $"표가 부르는 아틀라스 {atlas.Name} 에 어드레서블 등록 또는 {ArtAddress.AtlasLabel} 라벨이 없다. 로더가 못 집는다";
                }
                return null;
            }
            var flat = ArtAddress.Flatten(value);
            if (addresses.Contains(ArtAddress.AddressPrefix + flat) || addresses.Contains("prefab_" + flat))
            {
                return null;
            }
            if (resourcesSet.Contains(value) || resourcesSet.Contains("Combat/" + value) || artSet.Contains(value))
            {
                return null;
            }
            return "어드레서블 주소, Resources, 아트 폴더 어디에도 없다";
        }
    }
}
