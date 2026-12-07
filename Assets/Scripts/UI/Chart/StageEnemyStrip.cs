using System.Collections.Generic;
using Game.UIFramework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class StageEnemyStrip : BaseComponent
    {
        [SerializeField] private GameObject _bossRow;
        [SerializeField] private Image _bossIcon;
        [SerializeField] private ElementIconComponent _bossElement;
        [SerializeField] private List<ElementIconComponent> _counterList = new List<ElementIconComponent>(2);
        [SerializeField] private List<ElementIconComponent> _soldierChipList = new List<ElementIconComponent>(3);
        [SerializeField] private List<ElementIconComponent> _recommendList = new List<ElementIconComponent>(2);

        private readonly List<ElementType> _elementList = new List<ElementType>(3);

        public void SetStage(int stage)
        {
            var boss = StageInfoHelper.Boss(stage);
            _bossRow.SetActive(boss.Has);
            if (boss.Has)
            {
                _bossIcon.sprite = boss.Icon;
                _bossElement.Set(boss.Element);
                StageInfoHelper.BuildCounters(boss.Element, _elementList);
                Fill(_counterList, _elementList);
            }
            else
            {
                _elementList.Clear();
            }
            Fill(_recommendList, _elementList);
            StageInfoHelper.BuildSoldierElements(stage, _elementList);
            Fill(_soldierChipList, _elementList);
        }

        private static void Fill(List<ElementIconComponent> icons, List<ElementType> elements)
        {
            for(int i = 0; i < icons.Count; ++i)
            {
                icons[i].Set(i < elements.Count ? elements[i] : ElementType.None);
            }
        }
    }
}
