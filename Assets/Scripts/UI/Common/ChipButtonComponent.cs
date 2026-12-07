using System;
using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class ChipButtonComponent : BaseComponent, IPoolable
    {
        [SerializeField] private CButton _button;

        private string _code;

        public static readonly PrefabAuto<ChipButtonComponent> Auto =
            PrefabAuto.Get<ChipButtonComponent>("UI/Components/ChipButtonComponent");

        public event Action<string> OnClicked;

        public string Code => _code;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            OnClicked?.Invoke(_code);
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
            _code = null;
        }
    }
}
