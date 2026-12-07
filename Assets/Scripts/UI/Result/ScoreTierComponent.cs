using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class ScoreTierComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<ScoreTierComponent> Auto =
            PrefabAuto.Get<ScoreTierComponent>("UI/Components/ScoreTierComponent");

        [SerializeField] private TextMeshProUGUI _multiplierTmp;

        [SerializeField] private TextMeshProUGUI _scoreTmp;

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
        }

        public void SetData(string multiplier, string score, Color color)
        {
            _multiplierTmp.SetText(multiplier);
            _scoreTmp.SetText(score);
            _multiplierTmp.color = color;
            _scoreTmp.color = color;
        }

        public void Release()
        {
            Auto.Release(this);
        }
    }
}
