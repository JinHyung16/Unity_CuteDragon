using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class SkillEffectLayer
    {
        private struct Key : IEquatable<Key>
        {
            public object Owner;

            public int Slot;

            public bool Equals(Key other)
            {
                return ReferenceEquals(Owner, other.Owner) && Slot == other.Slot;
            }

            public override bool Equals(object obj)
            {
                return obj is Key other && Equals(other);
            }

            public override int GetHashCode()
            {
                return (Owner != null ? global::System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Owner) : 0) * 31 + Slot;
            }
        }

        private class Live
        {
            public SkillEffectVisual Visual;

            public string Path;

            public bool Seen;
        }

        private Transform _space;

        private int _sortingBase;

        private bool _ground;

        private bool _foe;

        private Dictionary<Key, Live> _keyTrackedDict = new Dictionary<Key, Live>(64);

        private List<Live> _looseList = new List<Live>(32);

        private Dictionary<string, Stack<SkillEffectVisual>> _keyIdleDict = new Dictionary<string, Stack<SkillEffectVisual>>(16);

        private List<Key> _goneList = new List<Key>(16);

        private Vector3[] _pointArray = new Vector3[SkillEffectVisual.MaxPoints];

        private int _handledSerial = -1;

        public SkillEffectLayer(Transform space, int sortingBase, bool foe, bool ground = false)
        {
            _space = space;
            _sortingBase = sortingBase;
            _foe = foe;
            _ground = ground;
        }

        public void Render(CombatContext context, List<MethodRenderItem> items, float deltaTime)
        {
            OverlayAlpha.Sync();
            _space.localPosition = CombatWorldSpace.ToWorld(0f, 0f);

            foreach (var pair in _keyTrackedDict)
            {
                pair.Value.Seen = false;
            }

            for(int i = 0; i < items.Count; ++i)
            {
                var item = items[i];
                if (item.Owner == null || item.Ground != _ground)
                {
                    continue;
                }
                var key = new Key { Owner = item.Owner, Slot = item.Slot };
                if (_keyTrackedDict.TryGetValue(key, out var live) == false)
                {
                    live = Acquire(item.VisualPath, item.Color, false);
                    if (live == null)
                    {
                        continue;
                    }
                    _keyTrackedDict.Add(key, live);
                }
                live.Seen = true;
                Place(live.Visual, item);
            }

            HandleEvents(context);

            foreach (var pair in _keyTrackedDict)
            {
                if (pair.Value.Seen == false)
                {
                    pair.Value.Visual.Stop(false, pair.Value.Visual.Warns);
                    _looseList.Add(pair.Value);
                    _goneList.Add(pair.Key);
                }
            }
            for(int i = 0; i < _goneList.Count; ++i)
            {
                _keyTrackedDict.Remove(_goneList[i]);
            }
            _goneList.Clear();

            foreach (var pair in _keyTrackedDict)
            {
                pair.Value.Visual.Tick(deltaTime);
            }
            for(int i = _looseList.Count - 1; i >= 0; --i)
            {
                var live = _looseList[i];
                live.Visual.Tick(deltaTime);
                if (live.Visual.Idle)
                {
                    Return(live);
                    _looseList.RemoveAt(i);
                }
            }
        }

        public void Clear()
        {
            foreach (var pair in _keyTrackedDict)
            {
                Return(pair.Value);
            }
            _keyTrackedDict.Clear();
            for(int i = 0; i < _looseList.Count; ++i)
            {
                Return(_looseList[i]);
            }
            _looseList.Clear();
            _handledSerial = -1;
        }

        public bool HasLive(object owner, int slot)
        {
            return _keyTrackedDict.ContainsKey(new Key { Owner = owner, Slot = slot });
        }

        public void HitTracked(object owner, int slot, float x, float y)
        {
            if (_keyTrackedDict.TryGetValue(new Key { Owner = owner, Slot = slot }, out var live))
            {
                live.Visual.Hit(Local(x, y));
            }
        }

        private void HandleEvents(CombatContext context)
        {
            var fx = context.Fx;
            if (fx.EffectSerial == _handledSerial)
            {
                return;
            }
            _handledSerial = fx.EffectSerial;

            var events = fx.EffectList;
            for(int i = 0; i < events.Count; ++i)
            {
                var e = events[i];
                if (e.Foe != _foe || e.Ground != _ground)
                {
                    continue;
                }
                if (e.Hit)
                {
                    if (e.Owner != null && _keyTrackedDict.TryGetValue(new Key { Owner = e.Owner, Slot = e.Slot }, out var owned))
                    {
                        owned.Visual.Hit(Local(e.X, e.Y), e.Light);
                        continue;
                    }
                    var burst = Acquire(e.VisualPath, e.Color, true);
                    if (burst == null)
                    {
                        continue;
                    }
                    burst.Visual.Place(Local(e.X, e.Y), e.Angle, 0f, 0f, 1f, 0);
                    if (e.Radius > 0f)
                    {
                        burst.Visual.SetRadius(CombatWorldSpace.ToWorldLength(e.Radius));
                    }
                    burst.Visual.Hit(Local(e.X, e.Y), e.Light);
                    burst.Visual.Stop(false);
                    _looseList.Add(burst);
                    continue;
                }

                var spawned = Acquire(e.VisualPath, e.Color, true);
                if (spawned == null)
                {
                    continue;
                }
                var count = Math.Min(e.PointCount, _pointArray.Length);
                for(int p = 0; p < count; ++p)
                {
                    var point = fx.EffectPointList[e.PointStart + p];
                    _pointArray[p] = Local(point.X, point.Y);
                }
                spawned.Visual.Place(Local(e.X, e.Y), e.Angle, 0f, 0f, 1f, e.Slot);
                if (e.Radius > 0f)
                {
                    spawned.Visual.SetRadius(CombatWorldSpace.ToWorldLength(e.Radius));
                }
                if (e.Seconds > 0f)
                {
                    spawned.Visual.SetSeconds(e.Seconds);
                }
                spawned.Visual.SetPoints(_pointArray, count);
                _looseList.Add(spawned);
            }
        }

        private void Place(SkillEffectVisual visual, MethodRenderItem item)
        {
            visual.Place(Local(item.X, item.Y), item.Angle, CombatWorldSpace.ToWorldLength(item.Radius),
                CombatWorldSpace.ToWorldLength(item.Reach), item.Fade, item.Slot, item.WidthScale > 0f ? item.WidthScale : 1f);
            if (item.HasEnd)
            {
                _pointArray[0] = Local(item.X, item.Y);
                _pointArray[1] = Local(item.EndX, item.EndY);
                visual.SetPoints(_pointArray, 2);
            }
            if (item.SpineList != null)
            {
                var count = Math.Min(item.SpineList.Count, _pointArray.Length);
                for(int p = 0; p < count; ++p)
                {
                    var index = count > 1 ? p * (item.SpineList.Count - 1) / (count - 1) : 0;
                    var point = item.SpineList[index];
                    _pointArray[p] = Local(point.X, point.Y);
                }
                visual.SetPoints(_pointArray, count);
            }
        }

        private static Vector3 Local(float x, float y)
        {
            return new Vector3(CombatWorldSpace.ToWorldLength(x), -CombatWorldSpace.ToWorldLength(y), 0f);
        }

        private Live Acquire(string visualPath, ColorType color, bool timed)
        {
            var path = SkillEffects.PathOf(visualPath);
            if (path == null)
            {
                return null;
            }
            SkillEffectVisual visual = null;
            if (_keyIdleDict.TryGetValue(path, out var stack) && stack.Count > 0)
            {
                visual = stack.Pop();
            }
            else
            {
                var prefab = CombatPrefabs.Get<SkillEffectVisual>(path);
                if (prefab == null)
                {
                    return null;
                }
                visual = UnityEngine.Object.Instantiate(prefab, _space, false);
                visual.SetSortingBase(_sortingBase);
            }
            visual.gameObject.SetActive(true);
            visual.Begin(_space, WeaponVisualResolver.EffectTint(visualPath, ColorHelper.Get(color)), timed);
            return new Live { Visual = visual, Path = path };
        }

        private void Return(Live live)
        {
            live.Visual.Release();
            live.Visual.gameObject.SetActive(false);
            if (_keyIdleDict.TryGetValue(live.Path, out var stack) == false)
            {
                stack = new Stack<SkillEffectVisual>(4);
                _keyIdleDict.Add(live.Path, stack);
            }
            stack.Push(live.Visual);
        }
    }
}
