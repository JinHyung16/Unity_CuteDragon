using UnityEngine;

namespace Game.World
{
    public class CharacterSpriteAnim : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Sprite[] _frameArray;
        [SerializeField] private float _fps = 8f;

        public void Apply(float time)
        {
            var frame = Mathf.FloorToInt(time * _fps) % _frameArray.Length;
            _renderer.sprite = _frameArray[frame];
        }
    }
}
