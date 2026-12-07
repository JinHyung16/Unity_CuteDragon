using System;
using Game.Core;
using Game.System;
using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class FormationComponent : BaseComponent
    {
        public const int MainSlot = -1;
        public const int NoSlot = -2;

        [SerializeField] private ElpisPickChipComponent _sub1;
        [SerializeField] private ElpisPickChipComponent _main;
        [SerializeField] private ElpisPickChipComponent _sub2;
        [SerializeField] private TextMeshProUGUI _lockNote;
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _noticeLabel;

        public event Action<int> OnSlotClicked;

        public event Action<int> OnSlotRemoved;

        protected override void Awake()
        {
            base.Awake();
            _main.OnClicked += _ => OnSlotClicked?.Invoke(MainSlot);
            _sub1.OnClicked += _ => OnSlotClicked?.Invoke(0);
            _sub2.OnClicked += _ => OnSlotClicked?.Invoke(1);
            _sub1.OnRemoveClicked += _ => OnSlotRemoved?.Invoke(0);
            _sub2.OnRemoveClicked += _ => OnSlotRemoved?.Invoke(1);
        }

        public RectTransform SlotRect(int slot)
        {
            return (RectTransform)(slot == MainSlot ? _main : slot == 0 ? _sub1 : _sub2).transform;
        }

        public int SlotAt(Vector2 screenPoint, Camera camera)
        {
            if (Contains(_main, screenPoint, camera))
            {
                return MainSlot;
            }
            if (Contains(_sub1, screenPoint, camera))
            {
                return 0;
            }
            return Contains(_sub2, screenPoint, camera) ? 1 : NoSlot;
        }

        public void SetDropTarget(bool active, int hoverSlot)
        {
            var open = GameManager.Instance.ElpisMgr.SquadOpen;
            _main.SetDropState(active, active && hoverSlot == MainSlot);
            _sub1.SetDropState(active && open, active && open && hoverSlot == 0);
            _sub2.SetDropState(active && open, active && open && hoverSlot == 1);
        }

        private static bool Contains(ElpisPickChipComponent chip, Vector2 screenPoint, Camera camera)
        {
            return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)chip.transform, screenPoint, camera);
        }

        public void Refresh(int selectedId)
        {
            var elpis = GameManager.Instance.ElpisMgr;
            _titleLabel.SetText(Localization.GetString(LocalKey.Formation_Title));
            if (_noticeLabel != null)
            {
                _noticeLabel.SetText(Localization.GetString(LocalKey.Formation_SubRateNotice, SubRatePercent(elpis)));
            }
            var mainId = elpis.EquippedId;
            _main.SetData(mainId, Localization.GetString(LocalKey.Formation_SlotCenter));
            _main.SetRemovable(false);
            _main.SetSelected(mainId == selectedId);
            ApplySub(_sub1, LocalKey.Formation_SlotLeft, 0, selectedId);
            ApplySub(_sub2, LocalKey.Formation_SlotRight, 1, selectedId);
            if (_lockNote != null)
            {
                _lockNote.SetText(Localization.GetString(elpis.SquadOpen ? LocalKey.Formation_DragHint : LocalKey.Formation_Locked));
            }
        }

        private static double SubRatePercent(ElpisManager elpis)
        {
            var rate = double.MaxValue;
            for(int slot = 0; slot < ElpisManager.SubSlotCount; ++slot)
            {
                var id = elpis.SubAt(slot);
                if (id != 0)
                {
                    rate = Math.Min(rate, elpis.SubRate(id));
                }
            }
            return Math.Round((rate == double.MaxValue ? GameRoot.Instance.GrowthStarDataContainer.Get(0).SubRate : rate) * 100.0);
        }

        private void ApplySub(ElpisPickChipComponent chip, LocalKey label, int slot, int selectedId)
        {
            var elpis = GameManager.Instance.ElpisMgr;
            var open = elpis.SquadOpen;
            var id = open ? elpis.SubAt(slot) : 0;
            var slotName = Localization.GetString(label);
            if (id != 0)
            {
                chip.SetData(id, slotName);
            }
            else
            {
                chip.SetEmpty(slotName);
            }
            chip.SetLocked(open == false);
            chip.SetRemovable(id != 0);
            chip.SetSelected(id != 0 && id == selectedId);
        }
    }
}
