using UnityEngine;

namespace Game.World
{
    public class CharacterHeldVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _held;

        public void Set(Sprite sprite)
        {
            _held.sprite = sprite;
        }

        public void SetVisible(bool visible)
        {
            if (_held.enabled != visible)
            {
                _held.enabled = visible;
            }
        }
    }
}
