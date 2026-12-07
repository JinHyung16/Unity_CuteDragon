using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class UpgradeBadgeComponent : BaseComponent
    {
        [SerializeField] private GameObject[] _levelArray;

        public void SetLevel(int level)
        {
            gameObject.SetActive(level > 0);
            for(int i = 0; i < _levelArray.Length; ++i)
            {
                _levelArray[i].SetActive(i < level);
            }
        }
    }
}
