using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class StatRowComponent : BaseComponent, IPoolable
    {
        [SerializeField] private TextMeshProUGUI _label;

        [SerializeField] private TextMeshProUGUI _value;

        public static readonly PrefabAuto<StatRowComponent> Auto =
            PrefabAuto.Get<StatRowComponent>("UI/Components/StatRowComponent");

        public void SetData(string label, string value)
        {
            _label.text = label;
            _value.text = value;
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            SetData(string.Empty, string.Empty);
        }
    }
}
