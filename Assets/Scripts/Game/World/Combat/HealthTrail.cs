using Game.DataLoader;
using UnityEngine;

namespace Game.World
{
    public class HealthTrail
    {
        private float _trailHp = -1f;
        private float _lastHp = -1f;
        private float _holdT;

        public void Reset()
        {
            _trailHp = -1f;
            _lastHp = -1f;
            _holdT = 0f;
        }

        public float Update(float hp, float maxHp, float deltaTime, CombatHealthBarStyleData style)
        {
            if (_trailHp < 0f || hp >= _trailHp)
            {
                _trailHp = hp;
                _lastHp = hp;
                _holdT = 0f;
                return _trailHp;
            }
            if (hp < _lastHp)
            {
                _holdT = style.TrailHoldSeconds;
            }
            _lastHp = hp;
            if (_holdT > 0f)
            {
                _holdT -= deltaTime;
                return _trailHp;
            }
            _trailHp = Mathf.Max(hp, _trailHp - maxHp * style.TrailDrainPerSecond * deltaTime);
            return _trailHp;
        }
    }
}
