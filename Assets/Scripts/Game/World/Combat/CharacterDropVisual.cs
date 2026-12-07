using UnityEngine;

namespace Game.World
{
    public class CharacterDropVisual : MonoBehaviour
    {
        [SerializeField] private GameObject _dropped;

        private SpriteRenderer _mark;

        private Sprite _markSprite;

        public void SetDropped(bool dropped, Sprite carried)
        {
            if (_mark == null)
            {
                _mark = _dropped.GetComponent<SpriteRenderer>();
                _markSprite = _mark.sprite;
            }
            var sprite = carried != null ? carried : _markSprite;
            if (_mark.sprite != sprite)
            {
                _mark.sprite = sprite;
            }
            if (_dropped.activeSelf == dropped)
            {
                _dropped.SetActive(dropped == false);
            }
        }
    }
}
