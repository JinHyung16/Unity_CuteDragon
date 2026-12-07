using System.Collections.Generic;
using System.IO;
using Game.World;
using UnityEditor;
using UnityEngine;

namespace Game.Core
{
    // _Art/Enemy/_enemy_sprite_map.txt (프리팹 경로, 탭, 시트 경로 없는 이름)를 읽어 시트를 슬라이스하고 프리팹을 시트 몬스터로 다시 짠다.
    // 시트: 칸 256, 한 줄 4프레임, 줄마다 상태. 상태와 줄 순서는 같은 이름의 .json 이 든다.
    public static class EnemySpritePrefabBuilder
    {
        private const string MapPath = "Assets/_Art/Enemy/_enemy_sprite_map.txt";
        private const int Frames = 4;

        [global::System.Serializable]
        private class SheetInfo
        {
            public int cell;
            public int fps;
            public List<SheetState> states;
        }

        [global::System.Serializable]
        private class SheetState
        {
            public string name;
            public int row;
        }

        [MenuItem("Tools/Art/Build Enemy Sprite Prefabs")]
        public static void Build()
        {
            var done = new HashSet<string>();
            foreach (var line in File.ReadAllLines(MapPath))
            {
                var part = line.Split('\t');
                if (part.Length < 2 || File.Exists(part[0]) == false)
                {
                    continue;
                }
                var info = JsonUtility.FromJson<SheetInfo>(File.ReadAllText(part[1] + ".json"));
                var sprites = Slice(part[1] + ".png", info);
                Rebuild(part[0], sprites, info);
                done.Add(part[0]);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("EnemySpritePrefabBuilder: " + done.Count + " prefabs");
        }

        private static Sprite[] Slice(string path, SheetInfo info)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var rows = info.states.Count;
            var name = Path.GetFileNameWithoutExtension(path);
            var metas = new SpriteMetaData[rows * Frames];
            for(int r = 0; r < rows; ++r)
            {
                for(int c = 0; c < Frames; ++c)
                {
                    metas[r * Frames + c] = new SpriteMetaData
                    {
                        name = name + "_" + (r * Frames + c),
                        rect = new Rect(c * info.cell, (rows - 1 - r) * info.cell, info.cell, info.cell),
                        alignment = (int)SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                    };
                }
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsToUnits = 100f;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
#pragma warning disable 618
            importer.spritesheet = metas;
#pragma warning restore 618
            importer.SaveAndReimport();
            var all = AssetDatabase.LoadAllAssetsAtPath(path);
            var result = new Sprite[rows * Frames];
            foreach (var asset in all)
            {
                if (asset is Sprite s)
                {
                    var i = int.Parse(s.name.Substring(name.Length + 1));
                    result[i] = s;
                }
            }
            return result;
        }

        // 광선과 입 탄이 나가는 자리. 얼굴 아래쪽(몸 가운데에서 조금 아래)이다
        public static void AddMouth(GameObject root)
        {
            var mouth = new GameObject("mouth");
            mouth.transform.SetParent(root.transform, false);
            mouth.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            var visual = root.AddComponent<CharacterMouthVisual>();
            var so = new SerializedObject(visual);
            so.FindProperty("_mouth").objectReferenceValue = mouth.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 발 아래에 드는 폭탄. 그림은 EnemyVisual.BindHeld 가 폭탄 종류별로 넣는다
        public static void AddHeld(GameObject root, Material material)
        {
            var held = new GameObject("held");
            held.transform.SetParent(root.transform, false);
            held.transform.localPosition = new Vector3(0f, -0.75f, 0f);
            var renderer = held.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 1;
            var visual = root.AddComponent<CharacterHeldVisual>();
            var so = new SerializedObject(visual);
            so.FindProperty("_held").objectReferenceValue = renderer;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Rebuild(string prefabPath, Sprite[] sprites, SheetInfo info)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            var material = root.GetComponentInChildren<SpriteRenderer>(true).sharedMaterial;
            var visual = root.GetComponent<CharacterVisual>();
            var hadMouth = root.GetComponent<CharacterMouthVisual>() != null;
            // 폭탄 박쥐는 폭탄을 따로 든다(그림에 폭탄이 없다). 이미 한 번 짠 프리팹은 held 가 없으니 경로로 안다
            var hadHeld = root.GetComponent<CharacterHeldVisual>() != null || prefabPath.EndsWith("/Boombat.prefab");
            foreach (var behaviour in root.GetComponents<MonoBehaviour>())
            {
                if (behaviour != visual)
                {
                    Object.DestroyImmediate(behaviour);
                }
            }
            for(int i = root.transform.childCount - 1; i >= 0; --i)
            {
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            }
            var child = new GameObject("sprite");
            child.transform.SetParent(root.transform, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = material;
            renderer.sprite = sprites[0];

            if (hadMouth)
            {
                AddMouth(root);
            }
            if (hadHeld)
            {
                AddHeld(root, material);
            }

            var states = new List<EnemySpriteAnim.State>();
            foreach (var s in info.states)
            {
                states.Add(new EnemySpriteAnim.State { Name = s.name, Start = s.row * Frames, Count = Frames });
            }
            var anim = root.AddComponent<EnemySpriteAnim>();
            var so = new SerializedObject(anim);
            so.FindProperty("_renderer").objectReferenceValue = renderer;
            so.FindProperty("_fps").floatValue = info.fps;
            var frames = so.FindProperty("_frameArray");
            frames.arraySize = sprites.Length;
            for(int i = 0; i < sprites.Length; ++i)
            {
                frames.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
            var stateProp = so.FindProperty("_stateArray");
            stateProp.arraySize = states.Count;
            for(int i = 0; i < states.Count; ++i)
            {
                var e = stateProp.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Name").stringValue = states[i].Name;
                e.FindPropertyRelative("Start").intValue = states[i].Start;
                e.FindPropertyRelative("Count").intValue = states[i].Count;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var vso = new SerializedObject(visual);
            vso.FindProperty("_fitScale").floatValue = 1f;
            vso.FindProperty("_unmeasured").arraySize = 0;
            vso.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
