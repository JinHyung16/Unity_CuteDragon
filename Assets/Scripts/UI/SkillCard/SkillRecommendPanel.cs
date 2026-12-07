using System;
using System.Collections.Generic;
using Game.Combat;
using Game.UIFramework;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game.UI
{
    public class SkillRecommendPanel : BaseComponent
    {
        [FormerlySerializedAs("_ownedRow")] [SerializeField] private GameObject _row;
        [FormerlySerializedAs("_ownedRoot")] [SerializeField] private RectTransform _root;

        private readonly List<AugmentKindType> _kindList = new List<AugmentKindType>(3);
        private readonly List<SkillRecommendCellComponent> _cellList = new List<SkillRecommendCellComponent>(3);

        public void SetStage(int stage)
        {
            RunRecommend.Build(stage, _kindList);
            SetSkills(_kindList);
        }

        public void SetSkills(IReadOnlyList<AugmentKindType> kinds)
        {
            Clear();
            for(int i = 0; i < kinds.Count; ++i)
            {
                var cell = SkillRecommendCellComponent.Auto.CreateForUI(_root);
                cell.SetData(SkillRecommendHelper.Entry(kinds[i]));
                _cellList.Add(cell);
            }
            _row.SetActive(kinds.Count > 0);
        }

        public void Clear()
        {
            for(int i = 0; i < _cellList.Count; ++i)
            {
                SkillRecommendCellComponent.Auto.Release(_cellList[i]);
            }
            _cellList.Clear();
        }
    }
}
