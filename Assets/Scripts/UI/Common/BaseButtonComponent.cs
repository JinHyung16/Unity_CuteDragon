using System;
using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public abstract class BaseButtonComponent : BaseComponent, IPoolable
    {
        [SerializeField] private CButton _button;

        public event Action OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        protected virtual void OnSpawn()
        {
        }

        protected virtual void OnDespawn()
        {
        }

        void IPoolable.OnSpawn()
        {
            OnSpawn();
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
            OnDespawn();
        }

        private void HandleClick()
        {
            OnClicked?.Invoke();
        }
    }
}
