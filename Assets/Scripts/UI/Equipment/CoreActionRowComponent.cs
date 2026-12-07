using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class CoreActionRowComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<CoreActionRowComponent> Auto =
            PrefabAuto.Get<CoreActionRowComponent>("UI/Components/CoreActionRowComponent");

        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _text;

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
        }

        public void SetData(Sprite icon, string text)
        {
            _icon.sprite = icon;
            _text.SetText(text);
        }
    }
}
