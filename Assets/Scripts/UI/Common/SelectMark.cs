using UnityEngine;

namespace Game.UI
{
    public class SelectMark : MonoBehaviour
    {
        public void Enable(bool enable)
        {
            gameObject.SetActive(enable);
        }
    }
}
