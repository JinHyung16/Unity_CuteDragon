using Game.DataLoader;
using System;
using Game.Combat;
using Game.Core;
using Game.System;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class PlayerHealthBarLayer
    {
        private readonly Transform _root;

        private readonly int _sortingOrder;

        private readonly CombatHealthBarStyleData _style;

        private readonly HealthTrail _trail = new HealthTrail();

        private PlayerHealthBarVisual _bar;

        private WorldLabelVisual _number;

        private double _numberHp = -1d;

        private string _numberText;

        private bool _placed;

        private float _x;

        private float _y;

        private float _side = 1f;

        public PlayerHealthBarLayer(Transform root, int sortingOrder, CombatHealthBarStyleData style)
        {
            _root = root;
            _sortingOrder = sortingOrder;
            _style = style;
        }

        public void Render(CombatContext context, float deltaTime)
        {
            var player = context.PlayerState;
            if (context.Over || context.Augment.Downed || player.MaxHp <= 0f
                || GameManager.Instance.SaveMgr.Data.Settings.HealthBarPosition != HealthBarPositionType.Follow)
            {
                context.Fx.PlayerBarShown = false;
                Clear();
                return;
            }

            if (_bar == null)
            {
                _bar = UnityEngine.Object.Instantiate(CombatPrefabs.PlayerHealthBar, _root, false);
                _bar.SetSortingOrder(_sortingOrder);
                _number = UnityEngine.Object.Instantiate(CombatPrefabs.WorldLabel, _root, false);
                _number.name = "PlayerHealthNumber";
                _number.SetSortingOrder(_sortingOrder + PlayerHealthBarVisual.SortingSlots);
            }
            if (_bar.gameObject.activeSelf == false)
            {
                _bar.gameObject.SetActive(true);
                _number.gameObject.SetActive(true);
            }

            var trail = _trail.Update(player.Hp, player.MaxHp, deltaTime, _style);
            var width = _style.FollowWidth;
            var right = context.Field.CamX + CombatContext.ViewW * 0.5f - _style.FollowEdgeMargin;
            var left = context.Field.CamX - CombatContext.ViewW * 0.5f + _style.FollowEdgeMargin;
            var reach = _style.FollowOffsetX + width;
            if (_side > 0f && player.X + reach > right)
            {
                _side = -1f;
            }
            else if (_side < 0f && player.X - reach < left)
            {
                _side = 1f;
            }
            var targetX = player.X + _side * (_style.FollowOffsetX + width * 0.5f);
            var targetY = player.Y + _style.FollowOffsetY;
            var flipping = _placed && Math.Abs(targetX - _x) > reach;
            var k = flipping ? 1f - (float)Math.Exp(-_style.FollowRate * deltaTime) : 1f;
            _placed = true;
            _x += (targetX - _x) * k;
            _y += (targetY - _y) * k;
            var x = _x;
            var y = _y;
            context.Fx.PlayerBarShown = true;
            context.Fx.PlayerBarTop = y - _style.FollowHeight * 0.5f;
            _bar.transform.localPosition = CombatWorldSpace.ToWorld(x - width * 0.5f, y);
            _bar.SetFill(CombatWorldSpace.ToWorldLength(width),
                CombatWorldSpace.ToWorldLength(_style.FollowHeight),
                CombatWorldSpace.ToWorldLength(_style.FollowBorder),
                Mathf.Clamp01(player.Hp / player.MaxHp),
                Mathf.Clamp01(trail / player.MaxHp),
                Mathf.Clamp01(player.Overheal / player.MaxHp));

            var hp = Math.Ceiling((double)player.Hp + player.Overheal);
            if (_numberHp != hp)
            {
                _numberHp = hp;
                _numberText = Format.Compact(hp);
            }
            _number.DrawFit(_numberText, x, y, _style.FollowNumberSize, width,
                _style.FollowNumberColor, _style.FollowNumberOutline);
            _number.SetOutlineColor(_style.FollowNumberOutlineColor);
        }

        public void Clear()
        {
            _placed = false;
            _side = 1f;
            _trail.Reset();
            _numberHp = -1d;
            if (_bar != null && _bar.gameObject.activeSelf)
            {
                _bar.gameObject.SetActive(false);
                _number.gameObject.SetActive(false);
            }
        }
    }
}
