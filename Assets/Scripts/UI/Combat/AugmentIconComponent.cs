using Game.Core;
using System;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    public struct AugmentIconEntry
    {
        public string Name;
        public TooltipRowEntry[] RowArray;
        public Sprite Icon;
        public int Stage;
        public int MaxStage;
        public int UpgradeLevel;
        public bool SkillStage;
        public int Tier;
        public bool Pulse;
        public Color IconTint;
        public bool Grown;
        public string SideText;
    }

    public class AugmentIconComponent : BaseComponent, IPoolable, IPointerClickHandler
    {
        public static readonly PrefabAuto<AugmentIconComponent> Auto =
            PrefabAuto.Get<AugmentIconComponent>("UI/Components/AugmentIconComponent");

        [SerializeField] private Image _frame;
        [SerializeField] private Image _icon;
        [SerializeField] private StagePipsComponent _stage;        [SerializeField] private UpgradeBadgeComponent _upgradeBadge;
        [SerializeField] private GameObject _sideTag;
        [SerializeField] private TextMeshProUGUI _sideLabel;

        void IPoolable.OnSpawn()
        {
        }

        private string _nameText;
        private TooltipRowEntry[] _rowArray;
        private bool _tappable;

        public event Action<Vector2, string, TooltipRowEntry[]> OnTapped;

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
            OnTapped?.Invoke(eventData.position, _nameText, _rowArray);
        }

        public void SetData(AugmentIconEntry entry)
        {
            var augmentCardStyleData = GameRoot.Instance.AugmentCardStyleDataContainer.Data;
            _nameText = entry.Name;
            _rowArray = entry.RowArray;
            _tappable = string.IsNullOrEmpty(entry.Name) == false;
            _frame.color = augmentCardStyleData.SlotFilledColor;
            _icon.sprite = entry.Icon;
            _icon.color = entry.IconTint.a > 0f ? entry.IconTint : Color.white;
            _stage.gameObject.SetActive(entry.SkillStage == false);
            if (entry.SkillStage == false)
            {
                _stage.SetType(PipsType.CharacterPip);
                _stage.SetStage(entry.Stage, entry.MaxStage, augmentCardStyleData);
            }
            _upgradeBadge.SetLevel(entry.UpgradeLevel);
            _sideTag.SetActive(string.IsNullOrEmpty(entry.SideText) == false);
            _sideLabel.text = entry.SideText;
        }
    }
}
