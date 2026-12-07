using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Utility;

namespace Game.World
{
    public class VisualPool<T> where T : MonoBehaviour
    {
        private Transform _root;
        private T _prefab;
        private Action<T, int> _onCreated;
        private Stack<T> _idleStack;
        private int _created;

        public VisualPool(Transform root, T prefab, int prewarm = 0, Action<T, int> onCreated = null)
        {
            _root = root;
            _prefab = prefab;
            _onCreated = onCreated;
            _idleStack = new Stack<T>(Mathf.Max(4, prewarm));

            if (prefab == null)
            {
                Log.Error($"[VisualPool] {typeof(T).Name} 프리팹이 null입니다 — 풀이 비어 있는 상태로 돕니다");
                return;
            }

            for(int i = 0; i < prewarm; ++i)
            {
                var visual = Create();
                visual.gameObject.SetActive(false);
                _idleStack.Push(visual);
            }
        }

        public T Get()
        {
            var visual = _idleStack.Count > 0 ? _idleStack.Pop() : Create();
            if (visual == null)
            {
                return null;
            }
            visual.gameObject.SetActive(true);
            return visual;
        }

        public void Release(T visual)
        {
            if (visual == null)
            {
                return;
            }
            visual.gameObject.SetActive(false);
            _idleStack.Push(visual);
        }

        private T Create()
        {
            if (_prefab == null)
            {
                return null;
            }

            var visual = UnityEngine.Object.Instantiate(_prefab, _root, false);
            visual.name = _prefab.name + _created;
            _onCreated?.Invoke(visual, _created);
            _created++;
            return visual;
        }
    }
}
