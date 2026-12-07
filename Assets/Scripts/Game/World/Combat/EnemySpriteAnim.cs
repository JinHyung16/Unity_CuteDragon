using UnityEngine;

namespace Game.World
{
    // 몬스터 스프라이트 시트 재생. 상태(idle, windup, shoot, dash, slam, swipe, breath, shake)마다 프레임 구간이 있다. 첫 상태가 idle 이다.
    public class EnemySpriteAnim : MonoBehaviour
    {
        [global::System.Serializable]
        public struct State
        {
            public string Name;
            public int Start;
            public int Count;
        }

        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Sprite[] _frameArray;
        [SerializeField] private State[] _stateArray;
        [SerializeField] private float _fps = 8f;

        private int _shot = -1;
        private float _shotStart;
        private int _hold = -1;

        public void Play(string stateName, float time)
        {
            var index = Find(stateName);
            if (index > 0)
            {
                _shot = index;
                _shotStart = time;
            }
        }

        public void Hold(string stateName)
        {
            _hold = stateName == null ? -1 : Find(stateName);
        }

        public bool Has(string stateName)
        {
            return Find(stateName) > 0;
        }

        public void Apply(float time)
        {
            if (_shot >= 0)
            {
                var s = _stateArray[_shot];
                var f = Mathf.FloorToInt((time - _shotStart) * _fps);
                if (f < s.Count)
                {
                    _renderer.sprite = _frameArray[s.Start + f];
                    return;
                }
                _shot = -1;
            }
            var state = _hold > 0 ? _stateArray[_hold] : _stateArray[0];
            _renderer.sprite = _frameArray[state.Start + Mathf.FloorToInt(time * _fps) % state.Count];
        }

        private int Find(string stateName)
        {
            for(int i = 0; i < _stateArray.Length; ++i)
            {
                if (_stateArray[i].Name == stateName)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
