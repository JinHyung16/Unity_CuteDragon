using UnityEngine;

namespace Game.World
{
    public class FxRampRange : MonoBehaviour
    {
        [Tooltip("이 겹이 속성 색 띠에서 지나가는 구간의 시작 (0 이 흰색)")]
        [SerializeField] private float _from;

        [Tooltip("이 겹이 속성 색 띠에서 지나가는 구간의 끝. 시작과 같으면 한 색이다")]
        [SerializeField] private float _to = 1f;

        public float From => _from;

        public float To => _to;
    }
}
