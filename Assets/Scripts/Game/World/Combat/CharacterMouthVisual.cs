using UnityEngine;

namespace Game.World
{
    public class CharacterMouthVisual : MonoBehaviour
    {
        [SerializeField] private Transform _mouth;

        public Vector2 Local(Transform root)
        {
            return root.InverseTransformPoint(_mouth.position);
        }
    }
}
