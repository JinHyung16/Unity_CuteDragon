using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    public class SquadLayer
    {
        private readonly PlayerElpisVisual _template;

        private readonly Transform _root;

        private readonly int _sortingBase;

        private readonly List<PlayerElpisVisual> _nodeList = new List<PlayerElpisVisual>(2);

        private readonly List<int> _boundIdList = new List<int>(2);

        private readonly PlayerState _proxy = new PlayerState();

        public SquadLayer(PlayerElpisVisual template, Transform root, int sortingBase)
        {
            _template = template;
            _root = root;
            _sortingBase = sortingBase;
        }

        public void Render(CombatContext context, bool shown, float time)
        {
            var subs = context.SubList;
            var count = shown ? subs.Count : 0;
            var player = context.PlayerState;
            var config = GameRoot.Instance.SquadConfigDataContainer.Data;
            for(int i = 0; i < count; ++i)
            {
                var node = Node(i, subs[i].Id);
                var scale = player.BodyScale * config.SubScale;
                _proxy.X = subs[i].X;
                _proxy.Y = subs[i].Y;
                _proxy.Angle = player.Angle;
                _proxy.Bank = player.Bank;
                node.Render(_proxy, true, true, time, scale);
            }
            for(int i = count; i < _nodeList.Count; ++i)
            {
                if (_nodeList[i].gameObject.activeSelf)
                {
                    _nodeList[i].gameObject.SetActive(false);
                }
            }
        }

        public void Clear()
        {
            for(int i = 0; i < _nodeList.Count; ++i)
            {
                _nodeList[i].gameObject.SetActive(false);
            }
        }

        private PlayerElpisVisual Node(int index, int elpisId)
        {
            while (_nodeList.Count <= index)
            {
                var node = Object.Instantiate(_template, _root, false);
                node.name = "Squad_" + _nodeList.Count;
                node.SetSortingBase(_sortingBase);
                _nodeList.Add(node);
                _boundIdList.Add(0);
            }
            if (_boundIdList[index] != elpisId)
            {
                _boundIdList[index] = elpisId;
                var root = GameRoot.Instance;
                _nodeList[index].Bind(root.ElpisDataContainer.Get(elpisId).PrefabPath, root.ElpisConfigDataContainer.Data.ElpisScale);
                _nodeList[index].SetBodyTint(Color.white);
            }
            return _nodeList[index];
        }
    }
}
