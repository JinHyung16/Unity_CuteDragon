#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.UI;
using Game.UIFramework;
using Game.Utility;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Test
{
    [ExecuteAlways]
    public class UITestScene : MonoBehaviour
    {
        private static readonly Type SimulatorWindowType = Type.GetType("UnityEditor.DeviceSimulation.SimulatorWindow, UnityEditor.DeviceSimulatorModule");

        [SerializeField] private Camera _uiCamera;
        [SerializeField] private bool _autoOrder = true;
        [SerializeField] private bool _autoSafeArea = true;

        private Dictionary<Type, WindowType> _registeredTypeDict;
        private Dictionary<WindowType, Vector2Int> _windowTypeBandDict;
        private Dictionary<BaseWindow, List<int>> _baseWindowHierarchyKeyDict = new Dictionary<BaseWindow, List<int>>();
        private Dictionary<WindowType, List<BaseWindow>> _windowTypeGroupDict = new Dictionary<WindowType, List<BaseWindow>>();
        private List<BaseWindow> _windowList = new List<BaseWindow>();
        private List<BaseWindow> _unregisteredList = new List<BaseWindow>();
        private FieldInfo _safeAreaRectField;
        private ScriptableObject _simulatorWindow;
        private Vector2Int _appliedScreenSize;
        private Rect _appliedSafeArea;
        private bool _screenApplied;
        private bool _dirty;
        private bool _applying;

        [ContextMenu("Apply Layout")]
        public void Apply()
        {
            if (Application.isPlaying || _applying)
            {
                return;
            }

            _applying = true;
            try
            {
                ApplySafeAreas();
                ApplyOrder();
                FlushDirty();
            }
            finally
            {
                _applying = false;
            }
        }

        private void FlushDirty()
        {
            if (_dirty == false)
            {
                return;
            }
            _dirty = false;
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }

        #region 에디터 감지

        private void OnEnable()
        {
            ObjectChangeEvents.changesPublished += HandleChangesPublished;
            EditorApplication.hierarchyChanged += HandleHierarchyChanged;
            EditorApplication.update += HandleEditorUpdate;
            _screenApplied = false;
            Apply();
        }

        private void OnDisable()
        {
            ObjectChangeEvents.changesPublished -= HandleChangesPublished;
            EditorApplication.hierarchyChanged -= HandleHierarchyChanged;
            EditorApplication.update -= HandleEditorUpdate;
        }

        private void HandleEditorUpdate()
        {
            if (Application.isPlaying || _autoSafeArea == false || IsScreenApplied())
            {
                return;
            }
            ApplySafeAreas();
            FlushDirty();
        }

        private bool IsScreenApplied()
        {
            GetTargetScreen(out var size, out var safeArea);
            return _screenApplied && _appliedScreenSize == size && _appliedSafeArea == safeArea;
        }

        private void GetTargetScreen(out Vector2Int size, out Rect safeArea)
        {
            if (TryGetSimulatorScreen(out size, out safeArea))
            {
                return;
            }
            size = new Vector2Int(Screen.width, Screen.height);
            safeArea = Screen.safeArea;
        }

        private bool IsScreenDrawnBySimulator()
        {
            if (TryGetSimulatorScreen(out var size, out var safeArea) == false)
            {
                return true;
            }
            return Screen.width == size.x && Screen.height == size.y && Screen.safeArea == safeArea;
        }

        private bool TryGetSimulatorScreen(out Vector2Int size, out Rect safeArea)
        {
            size = Vector2Int.zero;
            safeArea = Rect.zero;

            var screenSimulation = GetScreenSimulation();
            if (screenSimulation == null)
            {
                return false;
            }

            var simulationType = screenSimulation.GetType();
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            size = new Vector2Int
            (
                (int)simulationType.GetProperty("width", flags).GetValue(screenSimulation, null),
                (int)simulationType.GetProperty("height", flags).GetValue(screenSimulation, null)
            );
            safeArea = (Rect)simulationType.GetProperty("safeArea", flags).GetValue(screenSimulation, null);
            return true;
        }

        private object GetScreenSimulation()
        {
            if (SimulatorWindowType == null)
            {
                return null;
            }
            if (_simulatorWindow == null)
            {
                var windows = Resources.FindObjectsOfTypeAll(SimulatorWindowType);
                if (windows.Length == 0)
                {
                    return null;
                }
                _simulatorWindow = windows[0] as ScriptableObject;
            }

            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var main = SimulatorWindowType.GetField("m_Main", flags).GetValue(_simulatorWindow);
            if (main == null)
            {
                return null;
            }
            return main.GetType().GetProperty("ScreenSimulation", flags).GetValue(main, null);
        }

        private void HandleChangesPublished(ref ObjectChangeEventStream stream)
        {
            for(int i = 0; i < stream.length; ++i)
            {
                if (IsHierarchyChange(stream.GetEventType(i)) == false)
                {
                    continue;
                }
                Apply();
                return;
            }
        }

        private void HandleHierarchyChanged()
        {
            Apply();
        }

        private bool IsHierarchyChange(ObjectChangeKind kind)
        {
            return kind == ObjectChangeKind.CreateGameObjectHierarchy
                || kind == ObjectChangeKind.DestroyGameObjectHierarchy
                || kind == ObjectChangeKind.ChangeGameObjectParent
                || kind == ObjectChangeKind.ChangeGameObjectStructure
                || kind == ObjectChangeKind.ChangeGameObjectStructureHierarchy
                || kind == ObjectChangeKind.ChangeGameObjectOrComponentProperties;
        }

        #endregion

        private void ApplySafeAreas()
        {
            if (_autoSafeArea == false || IsScreenDrawnBySimulator() == false)
            {
                return;
            }

            EnsureSafeAreaRectField();
            if (_safeAreaRectField == null)
            {
                return;
            }

            GetTargetScreen(out _appliedScreenSize, out _appliedSafeArea);
            _screenApplied = true;

            var targets = FindObjectsByType<SafeArea>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (targets.Length == 0)
            {
                return;
            }

            var scratch = new GameObject("UITestSceneSafeAreaProbe", typeof(RectTransform));
            scratch.hideFlags = HideFlags.HideAndDontSave;
            var probe = scratch.GetComponent<RectTransform>();
            SafeAreaHelper.ApplySafeArea(probe, SafeAreaHelper.ApplySideType.Vertical);
            var anchorMin = probe.anchorMin;
            var anchorMax = probe.anchorMax;
            DestroyImmediate(scratch);

            for(int i = 0; i < targets.Length; ++i)
            {
                if (targets[i].gameObject.scene != gameObject.scene)
                {
                    continue;
                }

                var rect = _safeAreaRectField.GetValue(targets[i]) as RectTransform;
                if (rect == null)
                {
                    Log.Warning($"[UITestScene] {targets[i].name} 의 SafeArea 에 RectTF 가 안 물렸다");
                    continue;
                }
                if (rect.anchorMin == anchorMin && rect.anchorMax == anchorMax)
                {
                    continue;
                }

                SafeAreaHelper.ApplySafeArea(rect, SafeAreaHelper.ApplySideType.Vertical);
                EditorUtility.SetDirty(rect);
                _dirty = true;
            }
        }

        private void ApplyOrder()
        {
            if (_autoOrder == false)
            {
                return;
            }

            EnsureBands();
            EnsureRegisteredTypes();
            CollectWindows();

            if (_windowList.Count == 0)
            {
                return;
            }

            _windowTypeGroupDict.Clear();
            _baseWindowHierarchyKeyDict.Clear();
            _unregisteredList.Clear();

            for(int i = 0; i < _windowList.Count; ++i)
            {
                var window = _windowList[i];
                var windowType = ResolveWindowType(window);
                if (_windowTypeGroupDict.TryGetValue(windowType, out var group) == false)
                {
                    group = new List<BaseWindow>();
                    _windowTypeGroupDict[windowType] = group;
                }
                group.Add(window);
                _baseWindowHierarchyKeyDict[window] = BuildHierarchyKey(window.transform);
            }

            foreach (var pair in _windowTypeGroupDict)
            {
                var group = pair.Value;
                group.Sort(CompareHierarchy);

                if (_windowTypeBandDict.TryGetValue(pair.Key, out var band) == false)
                {
                    continue;
                }

                for(int i = 0; i < group.Count; ++i)
                {
                    var window = group[i];
                    var depth = band.x + band.y * i;
                    if (window.GetDepth() == depth && window.GetWindowType() == pair.Key && IsCameraBound(window))
                    {
                        continue;
                    }

                    window.WindowType = pair.Key;
                    window.BindCamera(_uiCamera);
                    window.SetDepth(depth);
                    EditorUtility.SetDirty(window);
                    var canvas = window.GetComponent<Canvas>();
                    if (canvas != null)
                    {
                        EditorUtility.SetDirty(canvas);
                    }
                    _dirty = true;
                }
            }

            for(int i = 0; i < _unregisteredList.Count; ++i)
            {
                Log.Warning($"[UITestScene] {_unregisteredList[i].name} 은 Management 의 AddWindows 에 없다 — 프리팹의 Window Type 으로 정렬했다");
            }
        }

        private void CollectWindows()
        {
            _windowList.Clear();
            var found = FindObjectsByType<BaseWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            for(int i = 0; i < found.Length; ++i)
            {
                var window = found[i];
                if (window.gameObject.scene != gameObject.scene)
                {
                    continue;
                }
                if (window.gameObject.activeInHierarchy == false)
                {
                    continue;
                }
                if (HasWindowParent(window.transform))
                {
                    continue;
                }
                _windowList.Add(window);
            }
        }

        private bool HasWindowParent(Transform target)
        {
            var parent = target.parent;
            while (parent != null)
            {
                if (parent.GetComponent<BaseWindow>() != null)
                {
                    return true;
                }
                parent = parent.parent;
            }
            return false;
        }

        private WindowType ResolveWindowType(BaseWindow window)
        {
            if (_registeredTypeDict.TryGetValue(window.GetType(), out var windowType))
            {
                return windowType;
            }
            _unregisteredList.Add(window);
            return window.GetWindowType();
        }

        private bool IsCameraBound(BaseWindow window)
        {
            var canvas = window.GetComponent<Canvas>();
            if (canvas == null)
            {
                return true;
            }
            return canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == _uiCamera;
        }

        #region 리플렉션 진입 — 런타임 코드는 고치지 않는다

        private void EnsureSafeAreaRectField()
        {
            if (_safeAreaRectField != null)
            {
                return;
            }
            _safeAreaRectField = typeof(SafeArea).GetField("_rectTF", BindingFlags.Instance | BindingFlags.NonPublic);
            if (_safeAreaRectField == null)
            {
                Log.Error("[UITestScene] SafeArea 의 _rectTF 를 찾지 못했다");
            }
        }

        private void EnsureBands()
        {
            if (_windowTypeBandDict != null)
            {
                return;
            }

            _windowTypeBandDict = new Dictionary<WindowType, Vector2Int>(8);
            var managementType = typeof(WindowManagement);
            var initialize = managementType.GetMethod("InitializeDepthInfo", BindingFlags.Instance | BindingFlags.NonPublic);
            var depthField = managementType.GetField("_depthInfos", BindingFlags.Instance | BindingFlags.NonPublic);
            if (initialize == null || depthField == null)
            {
                Log.Error("[UITestScene] WindowManagement 의 깊이 표를 찾지 못했다");
                return;
            }

            var host = new GameObject("UITestSceneBandProbe");
            host.hideFlags = HideFlags.HideAndDontSave;
            var probe = host.AddComponent<WindowManagement>();
            initialize.Invoke(probe, null);

            var depthInfos = depthField.GetValue(probe) as IDictionary;
            foreach (DictionaryEntry entry in depthInfos)
            {
                var infoType = entry.Value.GetType();
                var minDepth = (int)infoType.GetProperty("MinDepth").GetValue(entry.Value, null);
                var interval = (int)infoType.GetProperty("DepthInterval").GetValue(entry.Value, null);
                _windowTypeBandDict[(WindowType)entry.Key] = new Vector2Int(minDepth, interval);
            }

            DestroyImmediate(host);
        }

        private void EnsureRegisteredTypes()
        {
            if (_registeredTypeDict != null)
            {
                return;
            }

            _registeredTypeDict = new Dictionary<Type, WindowType>(64);
            var registryField = typeof(BaseManagement).GetField("_windowRegistry", BindingFlags.Instance | BindingFlags.NonPublic);
            var addWindows = typeof(BaseManagement).GetMethod("AddWindows", BindingFlags.Instance | BindingFlags.NonPublic);
            if (registryField == null || addWindows == null)
            {
                Log.Error("[UITestScene] BaseManagement 의 _windowRegistry · AddWindows 를 찾지 못했다");
                return;
            }

            var registry = new RegistryProbe(_registeredTypeDict);
            var host = new GameObject("UITestSceneRegistryProbe");
            host.hideFlags = HideFlags.HideAndDontSave;
            var managementTypes = TypeCache.GetTypesDerivedFrom<BaseManagement>();

            for(int i = 0; i < managementTypes.Count; ++i)
            {
                if (managementTypes[i].IsAbstract)
                {
                    continue;
                }
                var management = host.AddComponent(managementTypes[i]) as BaseManagement;
                if (management == null)
                {
                    continue;
                }
                registryField.SetValue(management, registry);
                addWindows.Invoke(management, null);
            }

            DestroyImmediate(host);
        }

        #endregion

        private int CompareHierarchy(BaseWindow left, BaseWindow right)
        {
            var leftKey = _baseWindowHierarchyKeyDict[left];
            var rightKey = _baseWindowHierarchyKeyDict[right];
            var count = leftKey.Count < rightKey.Count ? leftKey.Count : rightKey.Count;

            for(int i = 0; i < count; ++i)
            {
                if (leftKey[i] != rightKey[i])
                {
                    return leftKey[i] - rightKey[i];
                }
            }
            return leftKey.Count - rightKey.Count;
        }

        private List<int> BuildHierarchyKey(Transform target)
        {
            var key = new List<int>(4);
            var current = target;
            while (current != null)
            {
                key.Add(current.GetSiblingIndex());
                current = current.parent;
            }
            key.Reverse();
            return key;
        }

        private class RegistryProbe : IWindowRegistry
        {
            private Dictionary<Type, WindowType> _typeDict;

            public RegistryProbe(Dictionary<Type, WindowType> types)
            {
                _typeDict = types;
            }

            public void AddWindow<T>(WindowKey<T> key, WindowType windowType = WindowType.Normal) where T : BaseWindow
            {
                _typeDict[typeof(T)] = windowType;
            }

            public void RegisterWindow<T>(WindowKey<T> key, WindowType windowType = WindowType.Normal) where T : BaseWindow
            {
                AddWindow(key, windowType);
            }
        }
    }
}
#endif
