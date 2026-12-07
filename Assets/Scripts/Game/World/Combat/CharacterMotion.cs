using System;
using UnityEngine;

namespace Game.World
{
    public enum BoneChannelType
    {
        Rotation,
        PositionX,
        PositionY,
        ScaleX,
        ScaleY,
        ColorRed,
        ColorGreen,
        ColorBlue,
        SortingOrder,
    }

    [CreateAssetMenu(fileName = "CharacterMotion", menuName = "Custom/Combat/Character Motion")]
    public class CharacterMotion : ScriptableObject
    {
        [Header("본 애니 — Tools/Art/Spine Animation Tool 이 녹화 클립에서 굽는다. 손으로 고치지 않는다")]
        [Tooltip("한 바퀴 도는 초")]
        [SerializeField] private float _motionSeconds;


        [SerializeField] private BoneTrack[] _trackArray;

        public float MotionSeconds => _motionSeconds;
        public int TrackCount => _trackArray.Length;

        private const string WingBone = "/left_bone";

        [NonSerialized] private int _wing = -2;

        [NonSerialized] private float _wingMin;

        [NonSerialized] private float _wingMax;

        public BoneTrack Track(int index)
        {
            return _trackArray[index];
        }

        public bool TryWingDown(float time, out float down)
        {
            if (_wing == -2)
            {
                FindWing();
            }
            if (_wing < 0 || _wingMax <= _wingMin)
            {
                down = 0f;
                return false;
            }
            down = (_trackArray[_wing].Evaluate(time) - _wingMin) / (_wingMax - _wingMin);
            return true;
        }

        private void FindWing()
        {
            _wing = -1;
            for(int i = 0; i < _trackArray.Length; ++i)
            {
                var track = _trackArray[i];
                if (track.Channel != BoneChannelType.Rotation || track.Path.EndsWith(WingBone, StringComparison.Ordinal) == false)
                {
                    continue;
                }
                _wing = i;
                _wingMin = float.MaxValue;
                _wingMax = float.MinValue;
                var keys = track.Curve.keys;
                for(int k = 0; k < keys.Length; ++k)
                {
                    _wingMin = Math.Min(_wingMin, keys[k].value);
                    _wingMax = Math.Max(_wingMax, keys[k].value);
                }
                return;
            }
        }

        [Serializable]
        public class BoneTrack
        {
            [Tooltip("캐릭터 프리팹 루트에서 본까지의 경로. 비면 루트다")]
            [SerializeField] private string _path;

            [SerializeField] private BoneChannelType _channel;

            [Tooltip("쉬는 자세에서 벗어난 양. 회전은 더하는 각도, 위치는 더하는 거리(프리팹 유닛), 크기와 색은 곱하는 배율이다")]
            [SerializeField] private AnimationCurve _curve;

            public string Path => _path;
            public BoneChannelType Channel => _channel;
            public AnimationCurve Curve => _curve;

            public float Evaluate(float time)
            {
                return _curve.Evaluate(time);
            }

            public BoneTrack(string path, BoneChannelType channel, AnimationCurve curve)
            {
                _path = path;
                _channel = channel;
                _curve = curve;
            }
        }
    }
}
