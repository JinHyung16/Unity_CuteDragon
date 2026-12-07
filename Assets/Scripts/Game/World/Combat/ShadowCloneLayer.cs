using System.Collections.Generic;
using Game.Combat;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class ShadowCloneLayer
    {
        private PlayerElpisVisual _template;

        private Transform _root;

        private int _sortingBase;

        private List<PlayerElpisVisual> _nodeList = new List<PlayerElpisVisual>(4);

        private PlayerState _proxy = new PlayerState();

        private CombatWorldSetup _setup;

        private bool _bound;

        private int _active;

        private Camera _worldCamera;

        private ShadowCloneFold _fold;

        private const float GuardFlashSeconds = 0.12f;

        public ShadowCloneLayer(PlayerElpisVisual template, Transform root, int sortingBase)
        {
            _template = template;
            _root = root;
            _sortingBase = sortingBase;
        }

        public void Bind(CombatWorldSetup setup, Camera worldCamera)
        {
            _setup = setup;
            _bound = true;
            _worldCamera = worldCamera;
            for(int i = 0; i < _nodeList.Count; ++i)
            {
                BindNode(_nodeList[i]);
            }
        }

        public void Render(CombatContext context, bool shown, float time)
        {
            _active = 0;
            var clones = context.Augment.Skills.CloneList;
            if (_template == null || _worldCamera == null || shown == false || clones.Count == 0)
            {
                Hide();
                return;
            }
            var fold = Fold();
            var layer = fold.Layer;
            var player = context.PlayerState;
            for(int i = 0; i < clones.Count; ++i)
            {
                var clone = clones[i];
                var node = Node(i);
                _active++;
                _proxy.X = clone.X;
                _proxy.Y = clone.Y;
                _proxy.Angle = player.Angle;
                _proxy.Bank = player.Bank;
                node.Render(_proxy, true, false, time);
                node.CopyPose(_template);
                var tint = ColorHelper.Get(clone.Shot.Skill.ColorType);
                if (clone.MaxHp > 0f)
                {
                    tint.a *= Mathf.Clamp01(clone.Hp / clone.MaxHp);
                    var flash = context.Time - clone.GuardHitT;
                    if (flash < GuardFlashSeconds)
                    {
                        tint = Color.Lerp(tint, Color.white, 1f - flash / GuardFlashSeconds);
                    }
                }
                node.SetSilhouette(fold.BodyMaterial, tint);
                SetLayer(node.transform, layer);
            }
            Hide();
            fold.Show(true);
        }

        public void Clear()
        {
            _active = 0;
            Hide();
        }

        private ShadowCloneFold Fold()
        {
            if (_fold == null)
            {
                _fold = Object.Instantiate(CombatPrefabs.ShadowClone);
                _fold.Attach(_worldCamera, _sortingBase);
            }
            return _fold;
        }

        private static void SetLayer(Transform node, int layer)
        {
            if (node.gameObject.layer != layer)
            {
                node.gameObject.layer = layer;
            }
            for(int i = 0; i < node.childCount; ++i)
            {
                SetLayer(node.GetChild(i), layer);
            }
        }

        private PlayerElpisVisual Node(int index)
        {
            while (_nodeList.Count <= index)
            {
                var node = Object.Instantiate(_template, _root, false);
                node.name = "ShadowClone_" + _nodeList.Count;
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
            node.Bind(_setup.PrefabPath, _setup.ShipSizeMultiplier);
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
            if (_active > 0)
            {
                return;
            }
            if (_fold != null)
            {
                _fold.Show(false);
            }
        }
    }
}
