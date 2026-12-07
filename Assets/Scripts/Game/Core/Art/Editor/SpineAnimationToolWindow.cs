using System.Collections.Generic;
using System.Linq;
using Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    public class SpineAnimationToolWindow : EditorWindow
    {
        private enum BoneHandleType
        {
            Move,
            Rotate,
            Scale,
        }

        private const string StageName = "[Spine Animation] ";

        private const float SideWidth = 430f;

        private const float HeaderHeight = 124f;

        private const float HandleRadius = 7f;

        private const float RowHeight = 18f;

        private const float Indent = 12f;

        private const float ValueLabelWidth = 28f;

        private static readonly Vector3 StagePosition = new Vector3(10000f, 10000f, 0f);

        private static readonly Color SelectedRowColor = new Color(0.2f, 0.65f, 0.25f, 0.55f);

        private static readonly Color SelectedHandleColor = new Color(0.3f, 1f, 0.35f);

        private static readonly Color[] PartColorArray =
        {
            new Color(1f, 0.3f, 0.3f),
            new Color(1f, 0.65f, 0.2f),
            new Color(1f, 0.95f, 0.3f),
            new Color(0.3f, 0.9f, 1f),
             new Color(0.35f, 0.5f, 1f),
            new Color(0.7f, 0.4f, 1f),
            new Color(1f, 0.4f, 0.85f),
            new Color(1f, 1f, 1f),
            new Color(0.65f, 0.45f, 0.3f),
            new Color(1f, 0.75f, 0.75f),
            new Color(1f, 0.6f, 1f),
        };

        private static readonly string[] HandleLabelArray = { "이동 W", "회전 E", "크기 R" };

        private const global::System.Reflection.BindingFlags AnyMember =
            global::System.Reflection.BindingFlags.Instance | global::System.Reflection.BindingFlags.NonPublic | global::System.Reflection.BindingFlags.Public;

        [MenuItem("Tools/Art/Spine Animation Tool")]
        public static void Open()
        {
            var window = GetWindow<SpineAnimationToolWindow>();
            window.titleContent = new GUIContent("Spine Animation");
            window.minSize = new Vector2(980f, 560f);
            window.Show();
        }

        [SerializeField] private GameObject _prefab;

        private Scene _previewScene;

        private GameObject _holder;

        private GameObject _stage;

        private Camera _camera;

        private RenderTexture _target;

        private Component[] _skinArray;

        private global::System.Reflection.MethodInfo _deform;

        private readonly List<Transform> _boneList = new List<Transform>();

        private readonly Dictionary<Transform, Color> _transformBoneColorDict = new Dictionary<Transform, Color>();

        private readonly Dictionary<Transform, float> _transformBoneLengthDict = new Dictionary<Transform, float>();

        private readonly List<SpriteRenderer> _tintedList = new List<SpriteRenderer>();

        private readonly Dictionary<SpriteRenderer, Color> _spriteRendererRestColorDict = new Dictionary<SpriteRenderer, Color>();

        private readonly HashSet<Transform> _collapsedSet = new HashSet<Transform>();

        private BoneHandleType _handle = BoneHandleType.Rotate;

        private float _zoom = 1f;

        private float _frameSize = 1f;

        private Transform _dragBone;

        private Vector2 _dragStart;

        private float _dragStartAngle;

        private Vector3 _dragStartPosition;

        private Vector3 _dragStartScale;

        private float _dragStartDistance;

        private Transform _selectedBone;

        private string _report = string.Empty;

        private bool _revealSelected;

        private Vector2 _sideScroll;

        private void OnEnable()
        {
            EditorApplication.update += Tick;
        }

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
            Unstage();
        }

        private void OnDestroy()
        {
            foreach (var animationWindow in Resources.FindObjectsOfTypeAll<AnimationWindow>())
            {
                animationWindow.Close();
            }
        }

        private void OnFocus()
        {
            if (_stage != null)
            {
                SelectBone();
            }
        }

        private void Tick()
        {
            if (_stage == null)
            {
                TryStage();
                return;
            }
            FollowSelection();
            Repaint();
        }

        private void FollowSelection()
        {
            var picked = Selection.activeTransform;
            if (picked == null || picked == _selectedBone || _transformBoneColorDict.ContainsKey(picked) == false)
            {
                return;
            }
            Reveal(picked);
        }

        private void Reveal(Transform bone)
        {
            _selectedBone = bone;
            _revealSelected = true;
            for(Transform parent = bone.parent; parent != null; parent = parent.parent)
            {
                _collapsedSet.Remove(parent);
            }
        }

        private void SelectBone()
        {
            var target = _selectedBone != null ? _selectedBone : _stage.transform;
            Selection.activeGameObject = target.gameObject;
            SelectInAnimationWindow(AnimationUtility.CalculateTransformPath(target, _stage.transform));
        }

        private static void SelectInAnimationWindow(string path)
        {
            var window = FindAnimationWindow();
            if (window == null)
            {
                return;
            }
            var editor = typeof(AnimationWindow).GetField("m_AnimEditor", AnyMember).GetValue(window);
            var state = editor.GetType().GetProperty("state", AnyMember).GetValue(editor, null);
            var ids = new List<int>();
            foreach (var line in (global::System.Collections.IList)state.GetType().GetProperty("dopelines", AnyMember).GetValue(state, null))
            {
                var curves = (global::System.Array)line.GetType().GetProperty("curves", AnyMember).GetValue(line, null);
                if (curves.Length == 0)
                {
                    continue;
                }
                var curve = curves.GetValue(0);
                if ((string)curve.GetType().GetProperty("path", AnyMember).GetValue(curve, null) == path)
                {
                    ids.Add((int)line.GetType().GetProperty("hierarchyNodeID", AnyMember).GetValue(line, null));
                }
            }
            if (ids.Count == 0)
            {
                return;
            }
            state.GetType().GetMethod("SelectHierarchyItems", AnyMember).Invoke(state, new object[] { ids, false, false });
            window.Repaint();
        }

        private void OnGUI()
        {
            HandleShortcut();
            GUILayout.BeginArea(new Rect(6f, 0f, position.width - 12f, HeaderHeight));
            DrawHeader();
            GUILayout.EndArea();
            if (_prefab == null || BoneMotionBaker.MotionOf(_prefab) == null)
            {
                return;
            }
            var body = new Rect(0f, HeaderHeight, position.width, position.height - HeaderHeight);
            var preview = new Rect(body.x + 6f, body.y, body.width - SideWidth - 18f, body.height - 6f);
            var side = new Rect(preview.xMax + 6f, body.y, SideWidth, body.height - 6f);
            DrawPreview(preview);
            DrawSide(side);
        }

        private void HandleShortcut()
        {
            var e = Event.current;
            if (_stage == null || e.type != EventType.KeyDown || GUIUtility.keyboardControl != 0)
            {
                return;
            }
            switch (e.keyCode)
            {
                case KeyCode.W:
                    _handle = BoneHandleType.Move;
                    e.Use();
                    break;
                case KeyCode.E:
                    _handle = BoneHandleType.Rotate;
                    e.Use();
                    break;
                case KeyCode.R:
                    _handle = BoneHandleType.Scale;
                    e.Use();
                    break;
            }
        }

        private void DrawHeader()
        {
            GUILayout.Space(4f);
            var prefab = (GameObject)EditorGUILayout.ObjectField("캐릭터 프리팹", _prefab, typeof(GameObject), false);
            if (prefab != _prefab)
            {
                Unstage();
                _prefab = prefab;
                _report = string.Empty;
                TryStage();
            }
            if (_prefab == null)
            {
                EditorGUILayout.HelpBox("루트에 EnemySwayVisual 과 본 애니 SO 가 물린 캐릭터 프리팹을 고른다", MessageType.None);
                return;
            }
            var motion = BoneMotionBaker.MotionOf(_prefab);
            if (motion == null)
            {
                EditorGUILayout.HelpBox("루트에 EnemySwayVisual 과 본 애니 SO 가 물린 프리팹이어야 한다", MessageType.Warning);
                return;
            }
            var clipPath = BoneMotionBaker.ClipPath(_prefab);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField("본 애니 SO", motion, typeof(CharacterMotion), false);
                EditorGUILayout.ObjectField("녹화 클립", clip, typeof(AnimationClip), false);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(_stage == null))
                {
                    if (GUILayout.Button("애니메이션 창 열기", GUILayout.Height(24f)))
                    {
                        OpenAnimationWindow();
                    }
                }
                using (new EditorGUI.DisabledScope(clip == null))
                {
                    if (GUILayout.Button("SO 저장", GUILayout.Height(24f)))
                    {
                        _report = BoneMotionBaker.Bake(_prefab, clip);
                    }
                }
                if (GUILayout.Button("초기화", GUILayout.Height(24f))
                    && EditorUtility.DisplayDialog("초기화", clipPath + " 를 SO 에 저장된 값으로 되돌린다", "되돌리기", "그만두기"))
                {
                    Rebuild(clip, clipPath);
                    GUIUtility.ExitGUI();
                }
            }
            EditorGUILayout.LabelField("SO 에 든 값", "트랙 " + motion.TrackCount + "개 · 한 바퀴 " + motion.MotionSeconds.ToString("F3") + "초");
        }

        private void DrawPreview(Rect rect)
        {
            EditorGUI.DrawRect(rect, new Color(0.24f, 0.26f, 0.29f));
            if (_stage == null)
            {
                GUI.Label(rect, "프리팹을 올리면 여기에 캐릭터가 보인다", EditorStyles.centeredGreyMiniLabel);
                return;
            }
            if (Event.current.type == EventType.Repaint)
            {
                Render(rect);
                GUI.DrawTexture(rect, _target, ScaleMode.StretchToFill, false);
                DrawHandles(rect);
            }
            _handle = (BoneHandleType)GUI.Toolbar(new Rect(rect.x + 6f, rect.y + 6f, 210f, 20f), (int)_handle, HandleLabelArray);
            HandleInput(rect);
            GUI.Label(new Rect(rect.x + 6f, rect.yMax - 20f, rect.width - 12f, 18f),
                "노드 끌기 · W 이동 · E 회전 · R 크기 · 휠 확대", EditorStyles.whiteMiniLabel);
        }

        private void Render(Rect rect)
        {
            var width = Mathf.Max(64, (int)rect.width);
            var height = Mathf.Max(64, (int)rect.height);
            if (_target == null || _target.width != width || _target.height != height)
            {
                ReleaseTarget();
                _target = new RenderTexture(width, height, 24) { hideFlags = HideFlags.HideAndDontSave };
            }
            foreach (var skin in _skinArray)
            {
                _deform.Invoke(skin, null);
            }
            _camera.orthographicSize = _frameSize / _zoom;
            _camera.aspect = rect.width / rect.height;
            _camera.targetTexture = _target;
            _camera.Render();
        }

        private Vector2 ToScreen(Rect rect, Vector3 world)
        {
            var viewport = _camera.WorldToViewportPoint(world);
            return new Vector2(rect.x + viewport.x * rect.width, rect.y + (1f - viewport.y) * rect.height);
        }

        private Vector3 ToWorld(Rect rect, Vector2 screen)
        {
            var viewport = new Vector3((screen.x - rect.x) / rect.width, 1f - (screen.y - rect.y) / rect.height, 10f);
            var world = _camera.ViewportToWorldPoint(viewport);
            world.z = 0f;
            return world;
        }

        private void DrawHandles(Rect area)
        {
            GUI.BeginClip(area);
            var rect = new Rect(0f, 0f, area.width, area.height);
            Handles.BeginGUI();
            foreach (var bone in _boneList)
            {
                var tip = BoneTip(rect, bone);
                for(int i = 0; i < bone.childCount; ++i)
                {
                    var child = bone.GetChild(i);
                    var childOrigin = ToScreen(rect, child.position);
                    if (_transformBoneColorDict.TryGetValue(child, out var lineColor) && Vector2.Distance(tip, childOrigin) > HandleRadius)
                    {
                        Handles.color = new Color(lineColor.r, lineColor.g, lineColor.b, 0.35f);
                        Handles.DrawDottedLine(tip, childOrigin, 3f);
                    }
                }
            }
            foreach (var bone in _boneList)
            {
                DrawBone(rect, bone);
            }
            Handles.EndGUI();
            GUI.EndClip();
        }

        private Vector2 BoneTip(Rect rect, Transform bone)
        {
            return _transformBoneLengthDict.TryGetValue(bone, out var length)
                ? ToScreen(rect, bone.TransformPoint(new Vector3(length, 0f, 0f)))
                : ToScreen(rect, bone.position);
        }

        private float BoneWidth(float length)
        {
            return Mathf.Clamp(length * 0.1f, 3f, HandleRadius);
        }

        private void DrawBone(Rect rect, Transform bone)
        {
            var origin = ToScreen(rect, bone.position);
            var tip = BoneTip(rect, bone);
            var selected = bone == _selectedBone;
            var color = selected ? SelectedHandleColor : _transformBoneColorDict[bone];
            var outline = selected ? Color.white : new Color(0f, 0f, 0f, 0.85f);
            var length = Vector2.Distance(origin, tip);
            var width = BoneWidth(length);
            if (length > width * 2f)
            {
                var direction = (tip - origin) / length;
                var side = new Vector2(-direction.y, direction.x);
                var shoulder = origin + direction * Mathf.Min(length * 0.2f, width * 2.5f);
                var outlineShape = new Vector3[]
                {
                    origin + side * (width + 1f),
                    shoulder + side * (width + 1f),
                    tip + direction * 1.5f,
                    shoulder - side * (width + 1f),
                    origin - side * (width + 1f),
                };
                var shape = new Vector3[]
                {
                    origin + side * width,
                    shoulder + side * width,
                    tip,
                    shoulder - side * width,
                    origin - side * width,
                };
                Handles.color = outline;
                Handles.DrawAAConvexPolygon(outlineShape);
                Handles.color = new Color(color.r, color.g, color.b, selected ? 0.9f : 0.75f);
                Handles.DrawAAConvexPolygon(shape);
            }
            Handles.color = outline;
            Handles.DrawSolidDisc(origin, Vector3.forward, width + 2f);
            Handles.color = color;
            Handles.DrawSolidDisc(origin, Vector3.forward, width + 0.5f);
            Handles.color = outline;
            Handles.DrawSolidDisc(origin, Vector3.forward, Mathf.Max(1f, width * 0.35f));
        }

        private void HandleInput(Rect rect)
        {
            var e = Event.current;
            if (rect.Contains(e.mousePosition) == false && _dragBone == null)
            {
                return;
            }
            switch (e.type)
            {
                case EventType.ScrollWheel:
                    _zoom = Mathf.Clamp(_zoom * (e.delta.y > 0f ? 0.9f : 1.1f), 0.3f, 6f);
                    e.Use();
                    break;
                case EventType.MouseDown when e.button == 0:
                    _dragBone = Pick(rect, e.mousePosition);
                    if (_dragBone != null)
                    {
                        Reveal(_dragBone);
                        _dragStart = e.mousePosition;
                        _dragStartAngle = AngleTo(rect, _dragBone, e.mousePosition);
                        _dragStartPosition = _dragBone.localPosition;
                        _dragStartScale = _dragBone.localScale;
                        _dragStartDistance = Vector2.Distance(ToScreen(rect, _dragBone.position), e.mousePosition);
                        SelectBone();
                        GUIUtility.keyboardControl = 0;
                        e.Use();
                    }
                    break;
                case EventType.MouseDrag when _dragBone != null:
                    Undo.RecordObject(_dragBone, "Spine Animation");
                    Drag(rect, e.mousePosition);
                    e.Use();
                    break;
                case EventType.MouseUp when _dragBone != null:
                    _dragBone = null;
                    e.Use();
                    break;
            }
        }

        private void Drag(Rect rect, Vector2 mouse)
        {
            switch (_handle)
            {
                case BoneHandleType.Move:
                    var delta = ToWorld(rect, mouse) - ToWorld(rect, _dragStart);
                    var parent = _dragBone.parent;
                    var local = parent != null ? parent.InverseTransformVector(delta) : delta;
                    _dragBone.localPosition = _dragStartPosition + new Vector3(local.x, local.y, 0f);
                    break;
                case BoneHandleType.Rotate:
                    var angle = AngleTo(rect, _dragBone, mouse);
                    _dragBone.Rotate(0f, 0f, Mathf.DeltaAngle(_dragStartAngle, angle), Space.World);
                    _dragStartAngle = angle;
                    break;
                case BoneHandleType.Scale:
                    var distance = Vector2.Distance(ToScreen(rect, _dragBone.position), mouse);
                    var ratio = Mathf.Clamp(distance / Mathf.Max(_dragStartDistance, HandleRadius * 2f), 0.05f, 4f);
                    _dragBone.localScale = new Vector3(_dragStartScale.x * ratio, _dragStartScale.y * ratio, _dragStartScale.z);
                    break;
            }
        }

        private Transform Pick(Rect rect, Vector2 mouse)
        {
            Transform best = null;
            var bestDistance = HandleRadius * 2f;
            foreach (var bone in _boneList)
            {
                var distance = Vector2.Distance(ToScreen(rect, bone.position), mouse);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = bone;
                }
            }
            if (best != null)
            {
                return best;
            }
            var bestBody = HandleRadius;
            foreach (var bone in _boneList)
            {
                var origin = ToScreen(rect, bone.position);
                var tip = BoneTip(rect, bone);
                var distance = HandleUtility.DistancePointLine(mouse, origin, tip) - BoneWidth(Vector2.Distance(origin, tip));
                if (distance < bestBody)
                {
                    bestBody = distance;
                    best = bone;
                }
            }
            return best;
        }

        private float AngleTo(Rect rect, Transform bone, Vector2 mouse)
        {
            var direction = ToWorld(rect, mouse) - bone.position;
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        private void DrawSide(Rect rect)
        {
            GUILayout.BeginArea(rect);
            if (_stage == null)
            {
                DrawReport();
                GUILayout.EndArea();
                return;
            }
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BoneMotionBaker.ClipPath(_prefab));
            if (clip != null)
            {
                var window = FindAnimationWindow();
                var time = EditorGUILayout.Slider("시각(초)", window != null ? window.time : 0f, 0f, clip.length);
                if (window != null && Mathf.Approximately(time, window.time) == false)
                {
                    SelectBone();
                    window.previewing = true;
                    window.time = time;
                }
            }
            _sideScroll = EditorGUILayout.BeginScrollView(_sideScroll);
            DrawNode(_stage.transform, 0);
            EditorGUILayout.EndScrollView();
            DrawReport();
            GUILayout.EndArea();
        }

        private void DrawNode(Transform node, int depth)
        {
            var row = GUILayoutUtility.GetRect(0f, RowHeight, GUILayout.ExpandWidth(true));
            var selected = node == _selectedBone;
            var editable = node == _stage.transform || _transformBoneColorDict.ContainsKey(node);
            if (selected)
            {
                EditorGUI.DrawRect(row, SelectedRowColor);
                if (_revealSelected && Event.current.type == EventType.Repaint)
                {
                    _sideScroll.y = Mathf.Max(0f, row.y - RowHeight * 4f);
                    _revealSelected = false;
                }
            }
            var x = row.x + depth * Indent;
            var open = _collapsedSet.Contains(node) == false;
            if (node.childCount > 0)
            {
                var next = EditorGUI.Foldout(new Rect(x, row.y, 14f, row.height), open, GUIContent.none, true);
                if (next != open)
                {
                    if (next)
                    {
                        _collapsedSet.Remove(node);
                    }
                    else
                    {
                        _collapsedSet.Add(node);
                    }
                    open = next;
                }
            }
            x += 14f;
            if (_transformBoneColorDict.TryGetValue(node, out var color))
            {
                EditorGUI.DrawRect(new Rect(x, row.y + 4f, 10f, 10f), color);
            }
            x += 14f;
            var name = node == _stage.transform ? _prefab.name : node.name;
            if (GUI.Button(new Rect(x, row.y, row.xMax - x, row.height), name, editable ? EditorStyles.boldLabel : EditorStyles.label) && editable)
            {
                _selectedBone = node;
                SelectBone();
            }
            if (editable)
            {
                DrawValues(node, depth, selected);
            }
            var renderer = node.GetComponent<SpriteRenderer>();
            if (renderer != null && _spriteRendererRestColorDict.ContainsKey(renderer))
            {
                DrawTint(renderer, depth);
            }
            if (open == false)
            {
                return;
            }
            for(int i = 0; i < node.childCount; ++i)
            {
                DrawNode(node.GetChild(i), depth + 1);
            }
        }

        private void DrawValues(Transform node, int depth, bool selected)
        {
            var row = GUILayoutUtility.GetRect(0f, RowHeight, GUILayout.ExpandWidth(true));
            if (selected)
            {
                EditorGUI.DrawRect(row, SelectedRowColor);
            }
            var x = row.x + depth * Indent + 28f;
            var field = Mathf.Max(30f, (row.xMax - x - ValueLabelWidth * 3f - 4f) / 5f);
            var localPosition = node.localPosition;
            var angle = Mathf.DeltaAngle(0f, node.localEulerAngles.z);
            var scale = node.localScale;
            EditorGUI.BeginChangeCheck();
            ValueLabel(row, ref x, "위치");
            var positionX = ValueField(row, ref x, field, localPosition.x);
            var positionY = ValueField(row, ref x, field, localPosition.y);
            ValueLabel(row, ref x, "회전");
            var nextAngle = ValueField(row, ref x, field, angle);
            ValueLabel(row, ref x, "크기");
            var scaleX = ValueField(row, ref x, field, scale.x);
            var scaleY = ValueField(row, ref x, field, scale.y);
            if (EditorGUI.EndChangeCheck() == false)
            {
                return;
            }
            SelectBone();
            Undo.RecordObject(node, "Spine Animation");
            node.localPosition = new Vector3(positionX, positionY, localPosition.z);
            var euler = node.localEulerAngles;
            node.localEulerAngles = new Vector3(euler.x, euler.y, nextAngle);
            node.localScale = new Vector3(scaleX, scaleY, scale.z);
        }

        private void DrawTint(SpriteRenderer renderer, int depth)
        {
            var row = GUILayoutUtility.GetRect(0f, RowHeight, GUILayout.ExpandWidth(true));
            var x = row.x + depth * Indent + 28f;
            ValueLabel(row, ref x, "밝기");
            var rest = _spriteRendererRestColorDict[renderer];
            var light = rest.r > 0f ? renderer.color.r / rest.r : 1f;
            var next = EditorGUI.Slider(new Rect(x, row.y + 1f, row.xMax - x, row.height - 2f), light, 0f, 1.5f);
            if (Mathf.Approximately(light, next))
            {
                return;
            }
            SelectBone();
            Undo.RecordObject(renderer, "Spine Animation");
            renderer.color = new Color(rest.r * next, rest.g * next, rest.b * next, renderer.color.a);
        }

        private static void ValueLabel(Rect row, ref float x, string label)
        {
            GUI.Label(new Rect(x, row.y, ValueLabelWidth, row.height), label, EditorStyles.miniLabel);
            x += ValueLabelWidth;
        }

        private static float ValueField(Rect row, ref float x, float width, float value)
        {
            var next = EditorGUI.FloatField(new Rect(x, row.y + 1f, width - 2f, row.height - 2f), (float)global::System.Math.Round(value, 3), EditorStyles.miniTextField);
            x += width;
            return Mathf.Approximately(next, (float)global::System.Math.Round(value, 3)) ? value : next;
        }

        private void DrawReport()
        {
            if (string.IsNullOrEmpty(_report))
            {
                return;
            }
            EditorGUILayout.HelpBox(_report, MessageType.Info);
        }

        private AnimationClip CreateClip(string clipPath)
        {
            if (AssetDatabase.IsValidFolder(BoneMotionBaker.ClipFolder) == false)
            {
                AssetDatabase.CreateFolder("Assets/_Art/Characters", "Motion");
            }
            var clip = BoneMotionBaker.ClipFromMotion(_prefab);
            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        private void Rebuild(AnimationClip clip, string clipPath)
        {
            Unstage();
            var rebuilt = BoneMotionBaker.ClipFromMotion(_prefab);
            if (clip != null)
            {
                EditorUtility.CopySerialized(rebuilt, clip);
                AssetDatabase.SaveAssets();
            }
            else
            {
                AssetDatabase.CreateAsset(rebuilt, clipPath);
                clip = rebuilt;
            }
            _report = clipPath + " 를 SO 에 저장된 값으로 되돌렸다";
            TryStage();
        }

        private void TryStage()
        {
            if (_prefab == null || BoneMotionBaker.MotionOf(_prefab) == null)
            {
                return;
            }
            var clipPath = BoneMotionBaker.ClipPath(_prefab);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            Stage(clip != null ? clip : CreateClip(clipPath));
        }

        private static AnimationWindow FindAnimationWindow()
        {
            var windows = Resources.FindObjectsOfTypeAll<AnimationWindow>();
            return windows.Length > 0 ? windows[0] : null;
        }

        private void OpenAnimationWindow()
        {
            SelectBone();
            var window = GetWindow<AnimationWindow>(false, null, true);
            window.Show();
        }

        private void Stage(AnimationClip clip)
        {
            Unstage();
            _previewScene = EditorSceneManager.NewPreviewScene();
            _holder = new GameObject(StageName + "Holder") { hideFlags = HideFlags.DontSaveInEditor | HideFlags.HideInHierarchy };
            SceneManager.MoveGameObjectToScene(_holder, _previewScene);
            _holder.transform.position = StagePosition;
            _stage = (GameObject)Instantiate(_prefab, _holder.transform, false);
            _stage.name = StageName + _prefab.name;
            _stage.hideFlags = HideFlags.DontSaveInEditor | HideFlags.HideInHierarchy;
            var animation = _stage.AddComponent<Animation>();
            animation.playAutomatically = false;
            animation.AddClip(clip, clip.name);
            animation.clip = clip;

            var cameraObject = new GameObject(StageName + "Camera") { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(cameraObject, _previewScene);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.scene = _previewScene;
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.24f, 0.26f, 0.29f);
            _camera.nearClipPlane = 0.01f;
            _camera.farClipPlane = 100f;

            var bounds = new Bounds(StagePosition, Vector3.zero);
            foreach (var renderer in _stage.GetComponentsInChildren<SpriteRenderer>(true))
            {
                bounds.Encapsulate(renderer.bounds);
            }
            _frameSize = Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.15f;
            _zoom = 1f;
            _camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, StagePosition.z - 10f);

            var skinType = global::System.Type.GetType("UnityEngine.U2D.Animation.SpriteSkin, Unity.2D.Animation.Runtime");
            _skinArray = _stage.GetComponentsInChildren(skinType, true);
            _deform = skinType.GetMethod("DeformForPreviewUpdate",
                global::System.Reflection.BindingFlags.Instance | global::System.Reflection.BindingFlags.NonPublic | global::System.Reflection.BindingFlags.Public);
            CollectBoneLengths(skinType);

            CollectBones(clip);
            ColorBones();
            SelectBone();
        }

        private void CollectBoneLengths(global::System.Type skinType)
        {
            _transformBoneLengthDict.Clear();
            var boneTransforms = skinType.GetProperty("boneTransforms");
            foreach (var skin in _skinArray)
            {
                var sprite = skin.GetComponent<SpriteRenderer>().sprite;
                if (sprite == null)
                {
                    continue;
                }
                var transforms = (Transform[])boneTransforms.GetValue(skin, null);
                var spriteBones = UnityEngine.U2D.SpriteDataAccessExtensions.GetBones(sprite);
                for(int i = 0; i < transforms.Length && i < spriteBones.Length; ++i)
                {
                    if (transforms[i] != null)
                    {
                        _transformBoneLengthDict[transforms[i]] = spriteBones[i].length;
                    }
                }
            }
        }

        private void CollectBones(AnimationClip clip)
        {
            _boneList.Clear();
            _tintedList.Clear();
            _spriteRendererRestColorDict.Clear();
            _collapsedSet.Clear();
            _selectedBone = null;
            var paths = new HashSet<string>();
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                var bone = string.IsNullOrEmpty(binding.path) ? _stage.transform : _stage.transform.Find(binding.path);
                if (bone == null)
                {
                    continue;
                }
                if (binding.type == typeof(SpriteRenderer))
                {
                    var renderer = bone.GetComponent<SpriteRenderer>();
                    if (_spriteRendererRestColorDict.ContainsKey(renderer) == false)
                    {
                        _spriteRendererRestColorDict.Add(renderer, renderer.color);
                        _tintedList.Add(renderer);
                    }
                    continue;
                }
                if (bone != _stage.transform && paths.Add(binding.path))
                {
                    _boneList.Add(bone);
                }
            }
            var sway = new SerializedObject(_stage.GetComponent<CharacterSwayVisual>());
            var chains = sway.FindProperty("_chains");
            for(int c = 0; c < chains.arraySize; ++c)
            {
                var list = chains.GetArrayElementAtIndex(c).FindPropertyRelative("_bones");
                for(int i = 0; i < list.arraySize; ++i)
                {
                    var bone = (Transform)list.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (_boneList.Contains(bone) == false)
                    {
                        _boneList.Add(bone);
                    }
                }
            }
        }

        private void ColorBones()
        {
            _transformBoneColorDict.Clear();
            var keys = new Dictionary<Transform, string>();
            foreach (var bone in _boneList)
            {
                keys.Add(bone, PartKey(ChainRoot(bone).name));
            }
            var parts = keys.Values.Distinct().OrderBy(key => key).ToList();
            foreach (var bone in _boneList)
            {
                _transformBoneColorDict.Add(bone, PartColorArray[parts.IndexOf(keys[bone]) % PartColorArray.Length]);
            }
        }

        private Transform ChainRoot(Transform bone)
        {
            var current = bone;
            while (current.parent != null && _boneList.Contains(current.parent) && BoneChildCount(current.parent) == 1)
            {
                current = current.parent;
            }
            return current;
        }

        private int BoneChildCount(Transform node)
        {
            var count = 0;
            for(int i = 0; i < node.childCount; ++i)
            {
                if (_boneList.Contains(node.GetChild(i)))
                {
                    count++;
                }
            }
            return count;
        }

        private static string PartKey(string name)
        {
            var words = name.ToLowerInvariant().Split('_')
                .Where(word => word != "left" && word != "right" && word != "l" && word != "r" && word.All(char.IsDigit) == false);
            return string.Join("_", words);
        }

        private void Unstage()
        {
            if (_stage != null)
            {
                var window = Resources.FindObjectsOfTypeAll<AnimationWindow>();
                foreach (var animationWindow in window)
                {
                    animationWindow.recording = false;
                    animationWindow.previewing = false;
                }
                _stage = null;
            }
            if (_holder != null)
            {
                DestroyImmediate(_holder);
                _holder = null;
            }
            if (_camera != null)
            {
                DestroyImmediate(_camera.gameObject);
                _camera = null;
            }
            if (_previewScene.IsValid())
            {
                EditorSceneManager.ClosePreviewScene(_previewScene);
                _previewScene = default;
            }
            ReleaseTarget();
            _boneList.Clear();
            _transformBoneColorDict.Clear();
            _tintedList.Clear();
            _spriteRendererRestColorDict.Clear();
            _collapsedSet.Clear();
            _selectedBone = null;
        }

        private void ReleaseTarget()
        {
            if (_target == null)
            {
                return;
            }
            _target.Release();
            DestroyImmediate(_target);
            _target = null;
        }
    }
}
