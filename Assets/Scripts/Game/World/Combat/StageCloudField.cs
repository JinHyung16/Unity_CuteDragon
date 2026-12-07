using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class StageCloudField
    {
        private sealed class Cloud
        {
            public float X;

            public float Y;

            public float Width;

            public float Speed;

            public bool Flip;

            public SpriteRenderer[] Body;

            public SpriteRenderer[] Shadow;
        }

        private sealed class Layer
        {
            public StageMapCloudLayerData Data;

            public int Order;

            public float Scroll;

            public readonly List<Cloud> CloudList = new List<Cloud>();
        }

        private const int SortingBase = -200;

        private readonly Transform _root;

        private readonly List<Layer> _layerList = new List<Layer>();

        private readonly List<GameObject> _objectList = new List<GameObject>();

        public StageCloudField(Transform parent)
        {
            _root = new GameObject("Clouds").transform;
            _root.SetParent(parent, false);
        }

        public void Begin(Color tint)
        {
            Clear();
            var root = GameRoot.Instance;
            var layers = root.StageMapCloudLayerDataContainer.AllValueList;
            var shapes = root.StageMapCloudShapeDataContainer.AllValueList;
            for(int i = 0; i < layers.Count; ++i)
            {
                var data = layers[i];
                var layer = new Layer { Data = data, Order = SortingBase + i };
                BuildLayer(layer, shapes, tint);
                _layerList.Add(layer);
            }
        }

        public void Render(float left, float top, float distance, float floorScroll)
        {
            var width = CombatContext.VisibleWidth;
            var height = CombatContext.VisibleHeight;
            for(int i = 0; i < _layerList.Count; ++i)
            {
                var layer = _layerList[i];
                var data = layer.Data;
                layer.Scroll += distance * floorScroll;
                var section = Mathf.Max(0.01f, data.SectionScreens) * height;
                for(int r = 0; r < layer.CloudList.Count; ++r)
                {
                    var cloud = layer.CloudList[r];
                    Place(cloud, cloud.Body, layer.Scroll * cloud.Speed, section, left, top, width, height);
                    if (cloud.Shadow.Length > 0)
                    {
                        Place(cloud, cloud.Shadow, layer.Scroll * (1f + cloud.Speed) * 0.5f + data.ShadowOffsetScreens * height,
                            section, left, top, width, height);
                    }
                }
            }
        }

        public void Clear()
        {
            _layerList.Clear();
            for(int i = 0; i < _objectList.Count; ++i)
            {
                Object.Destroy(_objectList[i]);
            }
            _objectList.Clear();
        }

        private void BuildLayer(Layer layer, IReadOnlyList<StageMapCloudShapeData> shapes, Color tint)
        {
            var data = layer.Data;
            var count = data.CountPerSection;
            var centerLeft = Mathf.Min(data.CenterCloudMax, count);
            var order = new List<int>(count);
            for(int i = 0; i < count; ++i)
            {
                order.Add(i);
            }
            for(int i = count - 1; i > 0; --i)
            {
                var k = RandomUtil.Range(0, i + 1);
                (order[i], order[k]) = (order[k], order[i]);
            }
            var left = true;
            for(int slot = 0; slot < count; ++slot)
            {
                var shape = shapes[RandomUtil.Range(0, shapes.Count)];
                var min = Mathf.Max(data.WidthMinScreens, shape.MinWidthScreens);
                var max = Mathf.Min(data.WidthMaxScreens, shape.MaxWidthScreens);
                Log.Assert(min <= max, $"[StageCloudField] 층 {data.Name} 과 모양 {shape.Name} 의 폭 범위가 겹치지 않는다");
                var width = (float)RandomUtil.Range(min, max);
                var cloud = new Cloud
                {
                    Width = width,
                    Speed = Mathf.Round((float)RandomUtil.Range(data.ScrollSpeedMin, data.ScrollSpeedMax) * 100f) / 100f,
                    Flip = RandomUtil.Chance(data.FlipChance),
                };
                if (centerLeft > 0)
                {
                    centerLeft--;
                    cloud.X = 0.5f;
                }
                else
                {
                    var inset = (float)RandomUtil.Range(data.SideInsetMinScreens, data.SideInsetMaxScreens);
                    cloud.X = left ? inset : 1f - inset;
                    left = !left;
                }
                var sprite = Resources.Load<Sprite>(CombatPrefabs.Directory + shape.SpritePath);
                Log.Assert(sprite != null, $"[StageCloudField] 구름 그림이 없다: {shape.SpritePath}");
                var aspect = sprite.bounds.size.y / sprite.bounds.size.x;
                var half = width * CombatContext.VisibleWidth * aspect * 0.5f / (Mathf.Max(0.01f, data.SectionScreens) * CombatContext.VisibleHeight);
                var cell = 1f / count;
                var low = Mathf.Max(order[slot] * cell, half);
                var high = Mathf.Min((order[slot] + 1) * cell, 1f - half);
                cloud.Y = high > low ? (float)RandomUtil.Range(low, high) : (order[slot] + 0.5f) * cell;
                cloud.Body = Renderers("Cloud", sprite, tint, data.Alpha, layer.Order);
                cloud.Shadow = data.ShadowAlpha > 0f
                    ? Renderers("Shadow", sprite, Color.black, data.ShadowAlpha, SortingBase - 5)
                    : new SpriteRenderer[0];
                layer.CloudList.Add(cloud);
            }
        }

        private SpriteRenderer[] Renderers(string name, Sprite sprite, Color tint, float alpha, int order)
        {
            var array = new SpriteRenderer[2];
            for(int k = 0; k < 2; ++k)
            {
                var go = new GameObject(name);
                go.transform.SetParent(_root, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = new Color(tint.r, tint.g, tint.b, alpha);
                CombatRenderer.SetSorting(renderer, order);
                go.SetActive(false);
                _objectList.Add(go);
                array[k] = renderer;
            }
            return array;
        }

        private static void Place(Cloud cloud, SpriteRenderer[] array, float scroll, float section,
            float left, float top, float width, float height)
        {
            var size = cloud.Width * width;
            var half = size * 0.5f;
            var wrapped = Mathf.Repeat(scroll + cloud.Y * section, section);
            for(int k = 0; k < array.Length; ++k)
            {
                var renderer = array[k];
                var y = wrapped - k * section;
                var visible = y - half < height && y + half > 0f;
                if (renderer.gameObject.activeSelf != visible)
                {
                    renderer.gameObject.SetActive(visible);
                }
                if (visible == false)
                {
                    continue;
                }
                var t = renderer.transform;
                t.localPosition = CombatWorldSpace.ToWorld(left + cloud.X * width, top + y);
                var scale = CombatWorldSpace.ToWorldLength(size) / renderer.sprite.bounds.size.x;
                t.localScale = new Vector3(cloud.Flip ? -scale : scale, scale, 1f);
            }
        }
    }
}
