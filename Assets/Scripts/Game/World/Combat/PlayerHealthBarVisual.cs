using UnityEngine;

namespace Game.World
{
    public class PlayerHealthBarVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _frame;

        [SerializeField] private SpriteRenderer _back;

        [SerializeField] private SpriteRenderer _trail;

        [SerializeField] private SpriteRenderer _fill;

        [SerializeField] private SpriteRenderer _overheal;

        public const int SortingSlots = 5;

        public void SetSortingOrder(int order)
        {
            CombatRenderer.SetSorting(_frame, order);
            CombatRenderer.SetSorting(_back, order + 1);
            CombatRenderer.SetSorting(_trail, order + 2);
            CombatRenderer.SetSorting(_fill, order + 3);
            CombatRenderer.SetSorting(_overheal, order + 4);
        }

        public void SetFill(float width, float height, float border, float fill, float trail, float overheal)
        {
            _frame.transform.localPosition = new Vector3(-border, 0f, 0f);
            _frame.transform.localScale = Fit(_frame, width + border * 2f, height + border * 2f);
            _back.transform.localScale = Fit(_back, width, height);
            _trail.transform.localScale = Fit(_trail, width * trail, height);
            _fill.transform.localScale = Fit(_fill, width * fill, height);
            _overheal.transform.localPosition = new Vector3(width * (1f - overheal), 0f, 0f);
            _overheal.transform.localScale = Fit(_overheal, width * overheal, height);
        }

        private static Vector3 Fit(SpriteRenderer renderer, float width, float height)
        {
            var size = renderer.sprite.bounds.size;
            return new Vector3(width / size.x, height / size.y, 1f);
        }
    }
}
