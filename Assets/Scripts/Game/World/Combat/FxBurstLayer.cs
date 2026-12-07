using System.Collections.Generic;
using Game;
using Game.Combat;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class FxBurstLayer
    {
        private class Live
        {
            public Transform Root;
            public ParticleSystem[] SystemArray;

            public ParticleSystem.MinMaxGradient[] StartColorArray;
        }

        private readonly Transform _root;

        private readonly int _sortingBase;

        private readonly string _prefabName;

        private readonly float _scalePerRadius;

        private readonly List<Live> _activeList = new List<Live>(16);

        private readonly Stack<Live> _idleStack = new Stack<Live>(16);

        public int ActiveCount => _activeList.Count;

        public FxBurstLayer(Transform root, int sortingBase, string prefabName, float scalePerRadius)
        {
            _root = root;
            _sortingBase = sortingBase;
            _prefabName = prefabName;
            _scalePerRadius = scalePerRadius;
        }

        public void Render(List<CombatBurst> bursts)
        {
            for(int i = 0; i < bursts.Count; ++i)
            {
                Play(bursts[i]);
            }
            bursts.Clear();

            for(int i = _activeList.Count - 1; i >= 0; --i)
            {
                var live = _activeList[i];
                if (Alive(live))
                {
                    continue;
                }
                Return(live);
                _activeList.RemoveAt(i);
            }
        }

        public void Clear()
        {
            for(int i = 0; i < _activeList.Count; ++i)
            {
                Return(_activeList[i]);
            }
            _activeList.Clear();
        }

        private void Play(CombatBurst burst)
        {
            var live = Acquire();
            if (live == null)
            {
                return;
            }
            var transform = live.Root;
            transform.localPosition = CombatWorldSpace.ToWorld(burst.X, burst.Y);
            var scale = burst.Radius * _scalePerRadius;
            transform.localScale = new Vector3(scale, scale, 1f);
            live.Root.gameObject.SetActive(true);
            var tint = burst.Tinted ? new ParticleSystem.MinMaxGradient(ColorHelper.Get(burst.Tint)) : default;
            for(int i = 0; i < live.SystemArray.Length; ++i)
            {
                var main = live.SystemArray[i].main;
                main.startColor = burst.Tinted ? tint : live.StartColorArray[i];
                live.SystemArray[i].Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            for(int i = 0; i < live.SystemArray.Length; ++i)
            {
                live.SystemArray[i].Play(false);
            }
            _activeList.Add(live);
        }

        private Live Acquire()
        {
            if (_idleStack.Count > 0)
            {
                return _idleStack.Pop();
            }
            var prefab = CombatPrefabs.Get<Transform>(_prefabName);
            if (prefab == null)
            {
                return null;
            }
            var made = Object.Instantiate(prefab, _root, false);
            made.name = _prefabName + "_" + (_activeList.Count + _idleStack.Count);
            var systems = made.GetComponentsInChildren<ParticleSystem>(true);
            var renderers = made.GetComponentsInChildren<ParticleSystemRenderer>(true);
            for(int i = 0; i < renderers.Length; ++i)
            {
                CombatRenderer.SetSorting(renderers[i], renderers[i].sortingOrder + _sortingBase);
            }
            var startColors = new ParticleSystem.MinMaxGradient[systems.Length];
            for(int i = 0; i < systems.Length; ++i)
            {
                startColors[i] = systems[i].main.startColor;
            }
            return new Live { Root = made, SystemArray = systems, StartColorArray = startColors };
        }

        private static bool Alive(Live live)
        {
            for(int i = 0; i < live.SystemArray.Length; ++i)
            {
                if (live.SystemArray[i].IsAlive(false))
                {
                    return true;
                }
            }
            return false;
        }

        private void Return(Live live)
        {
            for(int i = 0; i < live.SystemArray.Length; ++i)
            {
                live.SystemArray[i].Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            live.Root.gameObject.SetActive(false);
            _idleStack.Push(live);
        }
    }
}
