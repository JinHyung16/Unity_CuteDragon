using Game.DataLoader;
using Game.Core;
using System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    public struct AugmentSlotEntry
    {
        public string Name;
        public string Description;
        public Sprite Icon;
        public int Upgrades;
        public bool Filled;
        public int UnlockLevel;
        public int Tier;
        public int Stage;
        public int MaxStage;
        public Sprite OwnerPortrait;
    }

    public class AugmentSlotComponent : BaseComponent, IPoolable, IPointerClickHandler
    {
        public static readonly PrefabAuto<AugmentSlotComponent> Auto =
            PrefabAuto.Get<AugmentSlotComponent>("UI/Components/AugmentSlotComponent");

        [SerializeField] private Image _frame;
        [SerializeField] private Image _icon;
        [SerializeField] private UpgradeBadgeComponent _upgradeBadge;
        [SerializeField] private GameObject _lock;
        [SerializeField] private TextMeshProUGUI _lockLevel;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private float _emptyAlpha;
        [SerializeField] private GameObject _owner;
        [SerializeField] private Image _ownerPortrait;

        void IPoolable.OnSpawn()
        {
        }

        private string _nameText;
        private string _descriptionText;
        private bool _tappable;

        public event Action<Vector2, string, string> OnTapped;

        void IPoolable.OnDespawn()
        {
            OnTapped = null;
        }

        void IPointerClickHandler.OnPointerClick(PointerEventData eventData)
        {
            if (_tappable == false)
            {
                return;
            }
            OnTapped?.Invoke(eventData.position, _nameText, _descriptionText);
        }

        public void SetData(AugmentSlotEntry entry)
        {
            var augmentCardStyleData = GameRoot.Instance.AugmentCardStyleDataContainer.Data;
            _nameText = entry.Name;
            _descriptionText = entry.Description;
            _tappable = entry.Filled;
            _icon.sprite = entry.Icon;
            _icon.gameObject.SetActive(entry.Filled);
            _icon.color = Color.white;
            _upgradeBadge.SetLevel(entry.Filled ? entry.Upgrades : 0);
            _owner.SetActive(entry.Filled && entry.OwnerPortrait != null);
            _ownerPortrait.sprite = entry.OwnerPortrait;
            _frame.color = entry.Filled ? augmentCardStyleData.SlotFilledColor : augmentCardStyleData.SlotEmptyColor;
            _group.alpha = entry.Filled || entry.UnlockLevel > 0 ? 1f : _emptyAlpha;
            _lock.SetActive(entry.UnlockLevel > 0);
            _lockLevel.gameObject.SetActive(entry.UnlockLevel > 0);
            _lockLevel.SetText(entry.UnlockLevel > 0 ? Localization.GetString(LocalKey.Public_Level, entry.UnlockLevel) : string.Empty);
        }
    }
}
