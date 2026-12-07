using Game.Core;
using UnityEngine;

namespace Game.DataLoader
{
    public partial class EnemySwayStyleData
    {
        public EnemySwayStyleWaveData Wave(int index)
        {
            return GameRoot.Instance.EnemySwayStyleWaveDataContainer.Of(Id)[index];
        }

        public float AttackWeight(float elapsed)
        {
            if (AttackSeconds <= 0f || elapsed < 0f || elapsed >= AttackSeconds)
            {
                return 0f;
            }
            return Mathf.Sin(elapsed / AttackSeconds * Mathf.PI);
        }

        public float StrikeWeight(float elapsed)
        {
            if (StrikeRiseSeconds <= 0f || elapsed < 0f)
            {
                return 0f;
            }
            if (elapsed < StrikeRiseSeconds)
            {
                var k = elapsed / StrikeRiseSeconds;
                return 1f - (1f - k) * (1f - k);
            }
            elapsed -= StrikeRiseSeconds;
            if (elapsed < StrikeHoldSeconds)
            {
                return 1f;
            }
            elapsed -= StrikeHoldSeconds;
            if (StrikeReturnSeconds <= 0f || elapsed >= StrikeReturnSeconds)
            {
                return 0f;
            }
            var r = elapsed / StrikeReturnSeconds;
            return 1f - r * r * (3f - 2f * r);
        }
    }
}
