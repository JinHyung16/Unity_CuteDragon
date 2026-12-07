using System;
using System.Collections.Generic;
using Game.Core;
using Game.UIFramework;
using UnityEngine;
using Game.Utility;

namespace Game.UI
{
    public class DamageListPopup : BaseWindow, IRecyclableScrollDataSource
    {
        public static readonly WindowKey<DamageListPopup> Key = new WindowKey<DamageListPopup>("UI/Popup/DamageListPopup");

        [SerializeField] private CButton _closeButton;

        [SerializeField] private RecyclableGrid _scroll;

        [SerializeField] private TMPro.TextMeshProUGUI _maxSweep;

        private readonly List<DamageRowEntry> _entryList = new List<DamageRowEntry>(16);

        private bool _scrollReady;

        private int _sweepValue;

        private IReadOnlyList<Game.Combat.RunDamage> _damageList;

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
        }

        public void Open()
        {
            var result = CombatHelper.GetLastResult();
            Open(result != null ? result.DamageList : null);
        }

        public void Open(IReadOnlyList<Game.Combat.RunDamage> damage)
        {
            _damageList = damage;
            _sweepValue = CombatHelper.GetLastResult()?.MaxSweep ?? CombatHelper.GetMaxSweep();
            OpenInternal(null, Refresh);
        }

        private void Refresh()
        {
            _entryList.Clear();
            if (_maxSweep != null)
            {
                _maxSweep.SetText(Localization.GetString(LocalKey.Result_RowMaxSweep) + "  " + Localization.GetString(LocalKey.Result_MaxSweepValue, _sweepValue));
            }
            var damage = _damageList;
            if (damage != null)
            {
                var total = 0d;
                for(int i = 0; i < damage.Count; ++i)
                {
                    total += damage[i].Damage;
                }
                var every = GameRoot.Instance.AugmentConfigDataContainer.Data.BreakthroughEvery;
                for(int i = 0; i < damage.Count; ++i)
                {
                    var row = damage[i];
                    var fills = Math.Max(1, AugmentHelper.ShownFills(row.Fills));
                    _entryList.Add(new DamageRowEntry
                    {
                        Name = row.Name,
                        Value = Format.Compact(row.Damage),
                        Icon = string.IsNullOrEmpty(row.IconPath) ? null : SpriteLoaders.Instance.Get(row.IconPath),
                        Ratio = total > 0d ? (float)(row.Damage / total) : 0f,
                        SkillStage = row.Fills >= 0,
                        Tier = AugmentHelper.TierOf(fills),
                        Stage = (fills - 1) % every + 1,
                        MaxStage = every,
                    });
                }
            }

            if (_scrollReady == false)
            {
                _scrollReady = true;
                _scroll.Initialize(this);
            }
            else
            {
                _scroll.Reload();
            }
            _scroll.ScrollToIndex(0);
        }

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _entryList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var row = (DamageRowComponent)cell;
            row.SetData(_entryList[index]);
            row.SetSeparatorVisible(index < _entryList.Count - 1);
        }
    }
}
