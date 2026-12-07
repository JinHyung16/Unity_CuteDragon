using System.Collections.Generic;
using UnityEngine;

namespace Game.UI
{
    public class ItemInfoManagement : GameBaseManagement
    {
        private readonly List<TooltipRowEntry> _rowList = new List<TooltipRowEntry>(2);

        protected override void OnInitialize()
        {
            base.OnInitialize();
            ItemInfoTap.OnTapped += HandleTapped;
            ItemInfoTap.OnSkillTapped += HandleSkillTapped;
            ItemInfoTap.OnCoreTapped += HandleCoreTapped;
        }

        protected override void OnDispose()
        {
            ItemInfoTap.OnTapped -= HandleTapped;
            ItemInfoTap.OnSkillTapped -= HandleSkillTapped;
            ItemInfoTap.OnCoreTapped -= HandleCoreTapped;
            base.OnDispose();
        }

        private void HandleTapped(ItemType itemType, int subId, Vector2 screenPoint)
        {
            ItemInfoHelper.BuildRows(itemType, _rowList);
            ShowTooltip(screenPoint, ItemInfoHelper.Name(itemType, subId), _rowList);
        }

        private void HandleSkillTapped(AugmentKindType skill, Vector2 screenPoint)
        {
            _rowList.Clear();
            _rowList.Add(new TooltipRowEntry(SkillCardHelper.LevelText(skill), string.Empty));
            _rowList.Add(new TooltipRowEntry(SkillCardHelper.Description(skill), string.Empty));
            ShowTooltip(screenPoint, SkillCardHelper.Name(skill), _rowList);
        }

        private void HandleCoreTapped(int coreId, Vector2 screenPoint)
        {
            var core = EquipmentHelper.Detail(coreId).Core;
            _rowList.Clear();
            _rowList.Add(new TooltipRowEntry(Localization.GetString(LocalKey.Tooltip_Grade), core.GradeName));
            _rowList.Add(new TooltipRowEntry(Localization.GetString(LocalKey.Tooltip_Effect), core.Lead));
            _rowList.Add(new TooltipRowEntry(Localization.GetString(LocalKey.Tooltip_Source), Localization.GetString(LocalKey.Tooltip_CoreSource)));
            ShowTooltip(screenPoint, core.Name, _rowList);
        }
    }
}
