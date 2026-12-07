using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct SkillRecommendEntry
    {
        public AugmentKindType Kind;
        public Sprite Icon;
        public bool Owned;
        public string Source;
    }

    public class SkillRecommendCellComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<SkillRecommendCellComponent> Auto =
            PrefabAuto.Get<SkillRecommendCellComponent>("UI/Components/SkillRecommendCellComponent");

        [SerializeField] private CButton _button;
        [SerializeField] private ItemInfoTap _tap;
        [SerializeField] private Image _icon;
        [SerializeField] private GameObject _lock;

        protected override void Awake()
        {
            base.Awake();
            _button.enabled = false;
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
        }

        public void SetData(SkillRecommendEntry entry)
        {
            _icon.sprite = entry.Icon;
            _lock.SetActive(entry.Owned == false);
            _tap.SetSkill(entry.Kind);
        }
    }
}
