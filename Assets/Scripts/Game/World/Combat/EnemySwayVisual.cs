using Game.Core;
using Game.DataLoader;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class EnemySwayVisual : CharacterSwayVisual
    {
        [SerializeField, SearchableEnum(typeof(EnemySwayType))] private string _swayType;

        private float _attackStart = float.MinValue;

        private float _strikeStart = float.MinValue;

        private float _attack;

        private float _strike;

        private float _fold;

        public void PlayAttack(float time)
        {
            _attackStart = time;
        }

        public void PlayStrike(float time)
        {
            _strikeStart = time;
        }

        public void SetFold(float fold)
        {
            _fold = fold;
        }

        protected override void Prepare(float time, float dt)
        {
            var enemySwayStyleData = GameRoot.Instance.EnemySwayStyleDataContainer.Of(EnumParser<EnemySwayType>.Parse(_swayType));
            _attack = enemySwayStyleData.AttackWeight(time - _attackStart);
            _strike = enemySwayStyleData.StrikeWeight(time - _strikeStart);
        }

        protected override float ChainAmplitude(int chain)
        {
            var enemySwayStyleData = GameRoot.Instance.EnemySwayStyleDataContainer.Of(EnumParser<EnemySwayType>.Parse(_swayType));
            return 1f - enemySwayStyleData.Wave(chain).FoldDamp * _fold;
        }

        protected override float BoneDegrees(int chain, int bone)
        {
            var enemySwayStyleData = GameRoot.Instance.EnemySwayStyleDataContainer.Of(EnumParser<EnemySwayType>.Parse(_swayType));
            var wave = enemySwayStyleData.Wave(chain);
            var degrees = wave.AttackDegrees * _attack + wave.StrikeDegrees * _strike;
            return bone == 0 ? degrees + wave.FoldDegrees * _fold : degrees;
        }

        protected override Vector2 RootOffset(int chain)
        {
            var enemySwayStyleData = GameRoot.Instance.EnemySwayStyleDataContainer.Of(EnumParser<EnemySwayType>.Parse(_swayType));
            return enemySwayStyleData.Wave(chain).StrikeOffset * _strike;
        }

        protected override float Width(int chain, float pivotWidth)
        {
            var enemySwayStyleData = GameRoot.Instance.EnemySwayStyleDataContainer.Of(EnumParser<EnemySwayType>.Parse(_swayType));
            var wave = enemySwayStyleData.Wave(chain);
            return (pivotWidth + wave.AttackScale * _attack + wave.StrikeScale * _strike)
                * Mathf.Lerp(1f, wave.FoldScale, _fold);
        }
    }
}
