using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class TooltipRowComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<TooltipRowComponent> Auto =
            PrefabAuto.Get<TooltipRowComponent>("UI/Components/TooltipRowComponent");

        [SerializeField] private TextMeshProUGUI _label;

        [SerializeField] private TextMeshProUGUI _value;

        public void SetData(string label, string value)
        {
            _label.SetText(label);
            _value.SetText(value);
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
