using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class MonsterCardComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<MonsterCardComponent> Auto =
            PrefabAuto.Get<MonsterCardComponent>("UI/Components/MonsterCardComponent");

        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private ElementIconComponent _element;

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
        }

        public void SetData(MonsterCollectionEntry entry)
        {
            _icon.sprite = entry.Icon;
            _name.SetText(entry.Name);
            _element.Set(entry.ShownElement);
        }
    }
}
