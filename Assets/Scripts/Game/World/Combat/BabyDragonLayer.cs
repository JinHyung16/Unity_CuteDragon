using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEngine;
using Game.Utility;

namespace Game.World
{
    public class BabyDragonLayer
    {
        private PlayerElpisVisual _template;

        private Transform _root;

        private int _sortingBase;

        private List<PlayerElpisVisual> _nodeList = new List<PlayerElpisVisual>(5);

        private PlayerState _proxy = new PlayerState();

        private CombatWorldSetup _setup;

        private bool _bound;

        private int _active;

        public BabyDragonLayer(PlayerElpisVisual template, Transform root, int sortingBase)
        {
            _template = template;
            _root = root;
            _sortingBase = sortingBase;
        }

        public void Bind(CombatWorldSetup setup)
        {
            _setup = setup;
            _bound = true;
            for(int i = 0; i < _nodeList.Count; ++i)
            {
                BindNode(_nodeList[i]);
            }
        }

        public void Render(CombatContext context, float time)
        {
            var ultimateConfigData = GameRoot.Instance.UltimateConfigDataContainer.Data;
            _active = 0;
            var dragons = context.Chart.BabyDragonList;
            if (_template == null || dragons.Count == 0 || SkillEffects.Has(ultimateConfigData.GoldDragonVisualPath))
            {
                Hide();
                return;
            }

            for(int i = 0; i < dragons.Count; ++i)
            {
                var dragon = dragons[i];
                if (dragon.Gone)
                {
                    continue;
                }
                var node = Node(i);
                if (node == null)
                {
                    break;
                }
                _active++;

                _proxy.X = dragon.X;
                _proxy.Y = dragon.Y;
                var leaving = context.Chart.BabyDragonPhase == BabyDragonPhase.Exit;
                _proxy.Angle = leaving ? dragon.ExitAngle : -Mathf.PI * 0.5f;
                _proxy.Bank = leaving ? dragon.Direction : 0f;
                node.Render(_proxy, true, true, time, ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.Scale));
            }

            Hide();
        }

        public void Clear()
        {
            _active = 0;
            Hide();
        }

        private PlayerElpisVisual Node(int index)
        {
            while (_nodeList.Count <= index)
            {
                var node = Object.Instantiate(_template, _root, false);
                node.name = "BabyDragon_" + _nodeList.Count;
                node.SetSortingBase(_sortingBase);
                BindNode(node);
                _nodeList.Add(node);
            }
            return _nodeList[index];
        }

        private void BindNode(PlayerElpisVisual node)
        {
            if (_bound == false)
            {
                return;
            }
            node.Bind(GameRoot.Instance.UltimateDataContainer.Get(ElpisUltimateType.BabyDragon).PrefabPath, _setup.ShipSizeMultiplier);
        }

        private void Hide()
        {
            for(int i = _active; i < _nodeList.Count; ++i)
            {
                if (_nodeList[i].gameObject.activeSelf)
                {
                    _nodeList[i].gameObject.SetActive(false);
                }
            }
        }
    }
}
