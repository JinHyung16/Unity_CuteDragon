#if UNITY_EDITOR
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Core
{
    [InitializeOnLoad]
    public static class StageMapPrefabTools
    {
        public const string MapFolder = "Assets/Resources/Combat/StageMap/Maps";

        public const float CenterClear = 0.34f;

        private const string SortingLayerName = "Background";

        private const string OverlapDataPath = "Assets/GameData/StageMapData.json";

        private const string RegionDataPath = "Assets/GameData/StageMapRegionData.json";

        private const int PoisonOrder = 1;

        private const int ShadeOrder = 5;

        private const int DecoOrderStart = 10;

        private const int WallOrder = 1000;

        // 그림자 위치: 소품 높이 기준 오른쪽 12%, 아래 9% (StageMapPrefabBuilder 와 같은 규칙)
        private const float ShadeOffsetX = 0.12f;

        private const float ShadeOffsetY = -0.09f;

        private static readonly global::System.Text.RegularExpressions.Regex NumberedName =
            new global::System.Text.RegularExpressions.Regex(@"^([A-Za-z]+)(\d+)$");

        // 유니티 복사 이름: tree008 (1), tree008_1, tree008.1
        private static readonly global::System.Text.RegularExpressions.Regex CopyName =
            new global::System.Text.RegularExpressions.Regex(@"^([A-Za-z]+)(\d+)(?:\s*\(\d+\)|[._]\d+)$");

        private static float _overlap = -1f;

        static StageMapPrefabTools()
        {
            PrefabStage.prefabSaving += HandleSaving;
            SceneView.duringSceneGui += DrawGuide;
        }

        public static void Sort(Transform root)
        {
            var group = root.GetComponent<SortingGroup>();
            if (group == null)
            {
                group = root.gameObject.AddComponent<SortingGroup>();
            }
            if (group.sortingLayerName != SortingLayerName)
            {
                group.sortingLayerName = SortingLayerName;
            }

            var floor = root.Find("Floor");
            if (floor != null)
            {
                Apply(floor.GetComponent<SpriteRenderer>(), 0);
            }

            var poison = root.Find("Poison");
            if (poison != null)
            {
                var list = new List<SpriteRenderer>(poison.GetComponentsInChildren<SpriteRenderer>(true));
                list.Sort((a, b) => string.CompareOrdinal(a.sprite != null ? a.sprite.name : "", b.sprite != null ? b.sprite.name : ""));
                var rank = -1;
                string last = null;
                for(int i = 0; i < list.Count; ++i)
                {
                    var name = list[i].sprite != null ? list[i].sprite.name : "";
                    if (name != last)
                    {
                        ++rank;
                        last = name;
                    }
                    Apply(list[i], PoisonOrder + rank);
                }
            }

            var shade = root.Find("Shade");
            if (shade != null)
            {
                var shades = shade.GetComponentsInChildren<SpriteRenderer>(true);
                for(int i = 0; i < shades.Length; ++i)
                {
                    Apply(shades[i], ShadeOrder);
                }
            }

            var deco = root.Find("Deco");
            if (deco != null)
            {
                var list = new List<KeyValuePair<float, SpriteRenderer>>();
                var all = deco.GetComponentsInChildren<SpriteRenderer>(true);
                for(int i = 0; i < all.Length; ++i)
                {
                    if (all[i].sprite == null)
                    {
                        continue;
                    }
                    var baseY = all[i].transform.TransformPoint(new Vector3(0f, all[i].sprite.bounds.min.y, 0f)).y;
                    list.Add(new KeyValuePair<float, SpriteRenderer>(baseY, all[i]));
                }
                list.Sort((a, b) => b.Key.CompareTo(a.Key));
                for(int i = 0; i < list.Count; ++i)
                {
                    Apply(list[i].Value, DecoOrderStart + i);
                }
            }

            var wall = root.Find("WallSlot/Wall");
            if (wall != null)
            {
                Apply(wall.GetComponent<SpriteRenderer>(), WallOrder);
            }
        }

        /// <summary>복사해서 생긴 소품(tree008 (1) 등)에 다음 빈 번호를 붙이고, 원본에 그림자가 있으면 그림자도 하나 만든다.</summary>
        public static void RenameCopies(Transform root)
        {
            var deco = root.Find("Deco");
            if (deco == null)
            {
                return;
            }
            var shade = root.Find("Shade");
            var used = new HashSet<int>();
            var max = 0;
            var all = root.GetComponentsInChildren<Transform>(true);
            for(int i = 0; i < all.Length; ++i)
            {
                var match = NumberedName.Match(all[i].name);
                if (match.Success)
                {
                    var number = int.Parse(match.Groups[2].Value);
                    used.Add(number);
                    max = Mathf.Max(max, number);
                }
            }
            for(int i = 0; i < deco.childCount; ++i)
            {
                var child = deco.GetChild(i);
                var match = CopyName.Match(child.name);
                if (match.Success == false)
                {
                    continue;
                }
                var source = int.Parse(match.Groups[2].Value);
                // 그림자 번호(소품 번호 - 1)도 비어 있어야 한다
                var number = max + 1;
                while (used.Contains(number) || used.Contains(number - 1))
                {
                    ++number;
                }
                used.Add(number);
                used.Add(number - 1);
                max = number;
                child.name = $"{match.Groups[1].Value}{number:000}";
                var sourceShade = shade != null ? shade.Find($"shade{source - 1:000}") : null;
                if (sourceShade != null)
                {
                    var copy = Object.Instantiate(sourceShade.gameObject, shade, false);
                    copy.name = $"shade{number - 1:000}";
                }
            }
        }

        /// <summary>그림자(shadeN)를 짝 소품(N+1)의 그림, 크기, 방향, 위치에 맞춘다.</summary>
        public static void SyncShades(Transform root)
        {
            var deco = root.Find("Deco");
            var shade = root.Find("Shade");
            if (deco == null || shade == null)
            {
                return;
            }
            var byNumber = new Dictionary<int, Transform>();
            for(int i = 0; i < deco.childCount; ++i)
            {
                var match = NumberedName.Match(deco.GetChild(i).name);
                if (match.Success)
                {
                    byNumber[int.Parse(match.Groups[2].Value)] = deco.GetChild(i);
                }
            }
            for(int i = 0; i < shade.childCount; ++i)
            {
                var shadow = shade.GetChild(i);
                var match = NumberedName.Match(shadow.name);
                if (match.Success == false || match.Groups[1].Value != "shade")
                {
                    continue;
                }
                Transform owner;
                if (byNumber.TryGetValue(int.Parse(match.Groups[2].Value) + 1, out owner) == false)
                {
                    Debug.LogWarning($"[StageMapPrefabTools] 짝이 되는 소품이 없는 그림자: {shadow.name}", shadow);
                    continue;
                }
                var ownerRenderer = owner.GetComponent<SpriteRenderer>();
                var shadowRenderer = shadow.GetComponent<SpriteRenderer>();
                if (ownerRenderer == null || ownerRenderer.sprite == null || shadowRenderer == null)
                {
                    continue;
                }
                if (shadowRenderer.sprite != ownerRenderer.sprite)
                {
                    shadowRenderer.sprite = ownerRenderer.sprite;
                }
                var height = ownerRenderer.sprite.bounds.size.y * Mathf.Abs(owner.localScale.y);
                var position = owner.localPosition + new Vector3(height * ShadeOffsetX, height * ShadeOffsetY, 0f);
                var scale = new Vector3(owner.localScale.x, owner.localScale.y, 1f);
                if ((shadow.localPosition - position).sqrMagnitude > 1e-8f)
                {
                    shadow.localPosition = position;
                }
                if ((shadow.localScale - scale).sqrMagnitude > 1e-8f)
                {
                    shadow.localScale = scale;
                }
                if (shadow.localRotation != owner.localRotation)
                {
                    shadow.localRotation = owner.localRotation;
                }
            }
        }

        private static void Apply(SpriteRenderer renderer, int order)
        {
            if (renderer == null)
            {
                return;
            }
            if (renderer.sortingLayerName != SortingLayerName)
            {
                renderer.sortingLayerName = SortingLayerName;
            }
            if (renderer.sortingOrder != order)
            {
                renderer.sortingOrder = order;
            }
        }

        private static bool IsMapStage(PrefabStage stage)
        {
            return stage != null && stage.assetPath.StartsWith(MapFolder);
        }

        private static void HandleSaving(GameObject root)
        {
            if (IsMapStage(PrefabStageUtility.GetCurrentPrefabStage()))
            {
                RenameCopies(root.transform);
                SyncShades(root.transform);
                Sort(root.transform);
            }
        }

        public static string FolderOf(string theme)
        {
            var regions = JArray.Parse(global::System.IO.File.ReadAllText(RegionDataPath));
            var maps = JArray.Parse(global::System.IO.File.ReadAllText(OverlapDataPath));
            foreach(var region in regions)
            {
                var paths = (string)region["MapPrefabPaths"];
                if (string.IsNullOrEmpty(paths) || paths.Contains($"Map_{theme}_") == false)
                {
                    continue;
                }
                foreach(var map in maps)
                {
                    if ((string)map["OuterMapRegionType"] == (string)region["MapRegionType"])
                    {
                        return $"{MapFolder}/Chapter{(int)map["Id"]:00}";
                    }
                }
            }
            return MapFolder;
        }

        public static float Overlap()
        {
            if (_overlap < 0f)
            {
                var rows = JArray.Parse(global::System.IO.File.ReadAllText(OverlapDataPath));
                _overlap = (float)rows[0]["PanelOverlap"];
            }
            return _overlap;
        }

        private static void DrawGuide(SceneView view)
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (IsMapStage(stage) == false || Event.current.type != EventType.Repaint)
            {
                return;
            }
            var root = stage.prefabContentsRoot.transform;
            var floorTransform = root.Find("Floor");
            var floor = floorTransform != null ? floorTransform.GetComponent<SpriteRenderer>() : null;
            if (floor == null || floor.sprite == null)
            {
                return;
            }

            var size = Vector2.Scale(floor.sprite.bounds.size, floor.transform.lossyScale);
            var halfW = size.x * 0.5f;
            var halfH = size.y * 0.5f;
            var band = size.y * Overlap();
            DrawBox(-halfW, -halfH, halfW, -halfH + band, new Color(1f, 0.2f, 0.2f, 0.25f), "겹침 띠: 소품 금지");
            DrawBox(-halfW, halfH - band, halfW, halfH, new Color(1f, 0.2f, 0.2f, 0.25f), "겹침 띠: 소품 금지");
            DrawBox(-halfW * CenterClear, -halfH, halfW * CenterClear, halfH, new Color(0.2f, 1f, 0.3f, 0.12f), "가운데 레인: 비움");

            var wall = root.Find("WallSlot/Wall");
            var wallRenderer = wall != null ? wall.GetComponent<SpriteRenderer>() : null;
            if (wallRenderer != null && wallRenderer.sprite != null)
            {
                var wallHeight = wallRenderer.sprite.bounds.size.y * wallRenderer.transform.lossyScale.y;
                DrawBox(-halfW, halfH - wallHeight, halfW, halfH, new Color(0.3f, 0.5f, 1f, 0.18f), "벽 자리");
            }
        }

        private static void DrawBox(float left, float bottom, float right, float top, Color color, string label)
        {
            var corners = new[]
            {
                new Vector3(left, bottom, 0f), new Vector3(left, top, 0f),
                new Vector3(right, top, 0f), new Vector3(right, bottom, 0f),
            };
            Handles.DrawSolidRectangleWithOutline(corners, color, new Color(color.r, color.g, color.b, 0.9f));
            Handles.Label(new Vector3(left, top, 0f), label);
        }
    }
}
#endif
