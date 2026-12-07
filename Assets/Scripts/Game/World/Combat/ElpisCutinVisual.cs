using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.World
{
    public sealed class ElpisCutinVisual : MonoBehaviour
    {
        [SerializeField] private SortingGroup _sortingGroup;

        [SerializeField] private SpriteRenderer _band;

        [SerializeField] private SpriteRenderer _edgeTop;

        [SerializeField] private SpriteRenderer _edgeBottom;

        [SerializeField] private SpriteRenderer _portrait;

        [SerializeField] private TextMeshPro _elpisName;

        [SerializeField] private TextMeshPro _ultimateName;

        [SerializeField] private TextMeshPro _line;

        public void SetSortingOrder(int sortingOrder)
        {
            CombatRenderer.SetSorting(_sortingGroup, sortingOrder);
        }

        public void Bind(Sprite portrait, string elpisName, string ultimateName, string line)
        {
            _portrait.sprite = portrait;
            _elpisName.SetText(elpisName);
            _ultimateName.SetText(ultimateName);
            _line.SetText(line ?? string.Empty);
        }

        public void Draw(Vector3 localPosition, float pixelScale, Color band, Color edge)
        {
            transform.localPosition = localPosition;
            transform.localScale = new Vector3(pixelScale, pixelScale, 1f);
            _band.color = band;
            _edgeTop.color = edge;
            _edgeBottom.color = edge;
        }
    }
}
