using UnityEngine;

namespace Game.DataLoader
{
    public partial class AugmentCardStyleData
    {

        public Color StageFilledColor => _stageFilledColorCache ??= StyleColor.Parse(StageFilledColorRgba);

        private Color? _stageFilledColorCache;
        public Color StageEmptyColor => _stageEmptyColorCache ??= StyleColor.Parse(StageEmptyColorRgba);

        private Color? _stageEmptyColorCache;
        public Color CardStageFilledColor => _cardStageFilledColorCache ??= StyleColor.Parse(CardStageFilledColorRgba);

        private Color? _cardStageFilledColorCache;
        public Color CardStageEmptyColor => _cardStageEmptyColorCache ??= StyleColor.Parse(CardStageEmptyColorRgba);

        private Color? _cardStageEmptyColorCache;
        public Color SlotFilledColor => _slotFilledColorCache ??= StyleColor.Parse(SlotFilledColorRgba);

        private Color? _slotFilledColorCache;
        public Color SlotEmptyColor => _slotEmptyColorCache ??= StyleColor.Parse(SlotEmptyColorRgba);

        private Color? _slotEmptyColorCache;
    }
}
