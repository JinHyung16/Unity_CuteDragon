using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    public abstract class CharacterSwayVisual : MonoBehaviour
    {
        [SerializeField] private CharacterMotion _motion;


        [SerializeField] private BoneChain[] _chainArray;

        private float _clock;

        private float _lastTime;

        private bool _started;

        private Vector3 _restPosition;

        private Vector2 _rootScale = Vector2.one;

        private BoneTarget _root;

        private BoneTarget[] _targetArray;

        private int[] _trackTargetArray;

        private float[] _chainAmplitudeArray;

        protected int ChainCount => _chainArray.Length;

        public bool TryWingDown(out float down)
        {
            return _motion.TryWingDown(Mathf.Repeat(_clock, _motion.MotionSeconds), out down);
        }

        public void Apply(float time)
        {
            var dt = Step(time);
            if (_targetArray == null)
            {
                Bind();
            }
            Prepare(time, dt);
            _clock += dt * Speed();
            var sway = Sway();

            for(int i = 0; i < _chainArray.Length; ++i)
            {
                _chainAmplitudeArray[i] = sway * ChainAmplitude(i);
            }
            for(int i = 0; i < _targetArray.Length; ++i)
            {
                _targetArray[i].Reset();
            }
            var motionTime = Mathf.Repeat(_clock, _motion.MotionSeconds);
            for(int i = 0; i < _trackTargetArray.Length; ++i)
            {
                if (_trackTargetArray[i] < 0)
                {
                    continue;
                }
                var target = _targetArray[_trackTargetArray[i]];
                var track = _motion.Track(i);
                var amplitude = target.Chain >= 0 ? _chainAmplitudeArray[target.Chain] : sway;
                target.Set(track.Channel, track.Evaluate(motionTime), amplitude);
            }

            for(int i = 0; i < _chainArray.Length; ++i)
            {
                _chainArray[i].Apply(this, i);
            }
            for(int i = 0; i < _targetArray.Length; ++i)
            {
                var target = _targetArray[i];
                if (target.Chain < 0 && target != _root)
                {
                    target.ApplyTransform();
                }
                target.ApplyColor();
            }
            if (_root != null)
            {
                ApplyRoot();
            }
        }

        public void SetRest(Transform bone, Vector3 position)
        {
            if (_targetArray == null)
            {
                Bind();
            }
            for(int i = 0; i < _targetArray.Length; ++i)
            {
                if (_targetArray[i].Transform == bone)
                {
                    _targetArray[i].RestPosition = position;
                    return;
                }
            }
            bone.localPosition = position;
        }

        protected int BoneCount(int chain)
        {
            return _chainArray[chain].BoneCount;
        }

        protected abstract void Prepare(float time, float dt);

        protected virtual float Speed()
        {
            return 1f;
        }

        protected virtual float Sway()
        {
            return 1f;
        }

        protected abstract float ChainAmplitude(int chain);

        protected abstract float BoneDegrees(int chain, int bone);

        protected virtual Vector2 RootOffset(int chain)
        {
            return Vector2.zero;
        }

        protected abstract float Width(int chain, float pivotWidth);

        private void Bind()
        {
            var byTransform = new Dictionary<Transform, int>();
            var targets = new List<BoneTarget>();
            _trackTargetArray = new int[_motion.TrackCount];
            for(int i = 0; i < _trackTargetArray.Length; ++i)
            {
                var track = _motion.Track(i);
                var bone = string.IsNullOrEmpty(track.Path) ? transform : transform.Find(track.Path);
                if (bone == null)
                {
                    _trackTargetArray[i] = -1;
                    continue;
                }
                if (byTransform.TryGetValue(bone, out var index) == false)
                {
                    index = targets.Count;
                    byTransform.Add(bone, index);
                    targets.Add(new BoneTarget(bone));
                }
                _trackTargetArray[i] = index;
            }
            _targetArray = targets.ToArray();
            _chainAmplitudeArray = new float[_chainArray.Length];
            for(int i = 0; i < _chainArray.Length; ++i)
            {
                _chainArray[i].Bind(i, byTransform, _targetArray);
            }
            if (byTransform.TryGetValue(transform, out var rootIndex))
            {
                _root = _targetArray[rootIndex];
            }
        }

        private void ApplyRoot()
        {
            var scale = transform.localScale;
            var baseScale = new Vector3(scale.x / _rootScale.x, scale.y / _rootScale.y, scale.z);
            _rootScale = _root.Scale;
            transform.localScale = new Vector3(baseScale.x * _rootScale.x, baseScale.y * _rootScale.y, baseScale.z);
            transform.localPosition = _restPosition
                + new Vector3(_root.Offset.x * baseScale.x, _root.Offset.y * baseScale.y, 0f);
        }

        private float Step(float time)
        {
            if (_started == false)
            {
                _started = true;
                _restPosition = transform.localPosition;
                _lastTime = time;
                return 0f;
            }
            var dt = time - _lastTime;
            _lastTime = time;
            if (dt <= 0f)
            {
                return 0f;
            }
            var maxDeltaTime = GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.CombatMaxDeltaTime);
            return Mathf.Min(dt, maxDeltaTime);
        }

        private class BoneTarget
        {
            public readonly Transform Transform;

            public readonly Quaternion RestRotation;

            public Vector3 RestPosition;

            public readonly Vector3 RestScale;

            public int Chain = -1;

            public float Rotation;

            public Vector2 Offset;

            public Vector2 Scale;

            private readonly SpriteRenderer _renderer;

            private readonly Color _restColor;

            private readonly int _restOrder;

            private int _order;

            private bool _sorted;

            private Vector3 _tint;

            private bool _tinted;

            public BoneTarget(Transform bone)
            {
                Transform = bone;
                RestRotation = bone.localRotation;
                RestPosition = bone.localPosition;
                RestScale = bone.localScale;
                _renderer = bone.GetComponent<SpriteRenderer>();
                if (_renderer != null)
                {
                    _restColor = _renderer.color;
                    _restOrder = _renderer.sortingOrder;
                }
            }

            public void Reset()
            {
                Rotation = 0f;
                Offset = Vector2.zero;
                Scale = Vector2.one;
                _tint = Vector3.one;
            }

            public void Set(BoneChannelType channel, float value, float amplitude)
            {
                switch (channel)
                {
                    case BoneChannelType.Rotation:
                        Rotation = value * amplitude;
                        break;
                    case BoneChannelType.PositionX:
                        Offset.x = value * amplitude;
                        break;
                    case BoneChannelType.PositionY:
                        Offset.y = value * amplitude;
                        break;
                    case BoneChannelType.ScaleX:
                        Scale.x = 1f + (value - 1f) * amplitude;
                        break;
                    case BoneChannelType.ScaleY:
                        Scale.y = 1f + (value - 1f) * amplitude;
                        break;
                    case BoneChannelType.ColorRed:
                        _tint.x = 1f + (value - 1f) * amplitude;
                        _tinted = true;
                        break;
                    case BoneChannelType.ColorGreen:
                        _tint.y = 1f + (value - 1f) * amplitude;
                        _tinted = true;
                        break;
                    case BoneChannelType.ColorBlue:
                        _tint.z = 1f + (value - 1f) * amplitude;
                        _tinted = true;
                        break;
                    case BoneChannelType.SortingOrder:
                        _order = Mathf.RoundToInt(value);
                        _sorted = true;
                        break;
                }
            }

            public void ApplyTransform()
            {
                Transform.localRotation = RestRotation * Quaternion.Euler(0f, 0f, Rotation);
                Transform.localPosition = RestPosition + (Vector3)Offset;
                Transform.localScale = new Vector3(RestScale.x * Scale.x, RestScale.y * Scale.y, RestScale.z);
            }

            public void ApplyColor()
            {
                if (_sorted)
                {
                    _renderer.sortingOrder = _restOrder + _order;
                }
                if (_tinted == false)
                {
                    return;
                }
                _renderer.color = new Color(_restColor.r * _tint.x, _restColor.g * _tint.y, _restColor.b * _tint.z,
                    _renderer.color.a);
            }
        }

        [Serializable]
        private class BoneChain
        {
            private const float MinWidth = 0.05f;


            [SerializeField] private Transform[] _boneArray;

            [Tooltip("공격 · 강타 · 기울기로 가로 폭을 줄였다 펴는 축. 비우면 첫 본이다. 첫 본이 비스듬히 놓인 사슬은 뿌리에 회전 없는 축을 따로 둔다")]
            [SerializeField] private Transform _pivot;

            private BoneTarget[] _boneTargetArray;

            private BoneTarget _pivotTarget;

            public int BoneCount => _boneArray.Length;

            public void Bind(int chain, Dictionary<Transform, int> byTransform, BoneTarget[] targets)
            {
                _boneTargetArray = new BoneTarget[_boneArray.Length];
                for(int i = 0; i < _boneArray.Length; ++i)
                {
                    _boneTargetArray[i] = TargetOf(_boneArray[i], chain, byTransform, targets);
                }
                var pivot = _pivot != null ? _pivot : _boneArray[0];
                _pivotTarget = TargetOf(pivot, chain, byTransform, targets);
            }

            private static BoneTarget TargetOf(Transform bone, int chain, Dictionary<Transform, int> byTransform,
                BoneTarget[] targets)
            {
                if (byTransform.TryGetValue(bone, out var index))
                {
                    targets[index].Chain = chain;
                    return targets[index];
                }
                var target = new BoneTarget(bone);
                target.Reset();
                return target;
            }

            public void Apply(CharacterSwayVisual owner, int chain)
            {
                for(int i = 0; i < _boneArray.Length; ++i)
                {
                    var target = _boneTargetArray[i];
                    var degrees = target.Rotation + owner.BoneDegrees(chain, i);
                    var offset = i == 0 ? target.Offset + owner.RootOffset(chain) : target.Offset;
                    _boneArray[i].localRotation = target.RestRotation * Quaternion.Euler(0f, 0f, degrees);
                    _boneArray[i].localPosition = target.RestPosition + (Vector3)offset;
                    if (_boneArray[i] != _pivotTarget.Transform)
                    {
                        _boneArray[i].localScale = new Vector3(target.RestScale.x * target.Scale.x,
                            target.RestScale.y * target.Scale.y, target.RestScale.z);
                    }
                }

                var width = owner.Width(chain, _pivotTarget.Scale.x);
                var pivot = _pivotTarget.Transform;
                var rest = _pivotTarget.RestScale;
                pivot.localScale = new Vector3(rest.x * Mathf.Max(MinWidth, width), rest.y * _pivotTarget.Scale.y,
                    rest.z);
                if (pivot != _boneArray[0])
                {
                    pivot.localRotation = _pivotTarget.RestRotation * Quaternion.Euler(0f, 0f, _pivotTarget.Rotation);
                    pivot.localPosition = _pivotTarget.RestPosition + (Vector3)_pivotTarget.Offset;
                }
            }
        }
    }
}
