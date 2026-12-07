using UnityEngine;

namespace Game.World
{
    public class EnemyHealthBarVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _frame;

        [SerializeField] private SpriteRenderer _back;

        [SerializeField] private SpriteRenderer _fill;

        [SerializeField] private SpriteRenderer _divisionMark;

        [SerializeField] private SpriteRenderer _legionMark;

        public void SetSortingOrder(int order)
        {
            CombatRenderer.SetSorting(_frame, order);
            CombatRenderer.SetSorting(_back, order);
            CombatRenderer.SetSorting(_fill, order + 1);
            CombatRenderer.SetSorting(_divisionMark, order + 2);
            CombatRenderer.SetSorting(_legionMark, order + 2);
        }

        public void SetFill(float width, float height, float border, float fraction)
        {
            _frame.transform.localPosition = new Vector3(-border, 0f, _frame.transform.localPosition.z);
            _frame.transform.localScale = Fit(_frame, width + border * 2f, height + border * 2f);
            _back.transform.localScale = Fit(_back, width, height);
            _fill.transform.localScale = Fit(_fill, width * fraction, height);
        }

        private static Vector3 Fit(SpriteRenderer renderer, float width, float height)
        {
            var size = renderer.sprite.bounds.size;
            return new Vector3(width / size.x, height / size.y, 1f);
        }

        public void SetMark(bool division, bool legion, float size)
        {
            _divisionMark.gameObject.SetActive(division);
            _legionMark.gameObject.SetActive(legion);
            var mark = division ? _divisionMark : legion ? _legionMark : null;
            if (mark != null)
            {
                var scale = size / mark.sprite.bounds.size.y;
                mark.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
