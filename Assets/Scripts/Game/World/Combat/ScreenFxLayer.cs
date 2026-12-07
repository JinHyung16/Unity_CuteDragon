using Game.DataLoader;
using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class ScreenFxLayer
    {
        private Transform _root;

        private int _sortingBase;

        private List<ShapeVisual> _lineList = new List<ShapeVisual>(128);

        private List<ShapeVisual> _flashList = new List<ShapeVisual>(1);

        private List<ShapeVisual> _hitList = new List<ShapeVisual>(1);

        private int _hitSerial = -1;

        private float _hitT;

        private float _lineFitWidth;

        private float _lineFitHeight;

        private float[] _lineXArray;

        private float[] _lineYArray;

        private float[] _lineLengthArray;

        private int _lineActive;

        public ScreenFxLayer(Transform root, int sortingBase)
        {
            _root = root;
            _sortingBase = sortingBase;
        }

        public void Render(CombatContext context, float deltaTime, CombatHitStyleData hitStyle)
        {
            RenderSpeedLines(context, deltaTime);
            RenderFlash(context);
            RenderHit(context, deltaTime, hitStyle);
        }

        private void RenderHit(CombatContext context, float deltaTime, CombatHitStyleData style)
        {
            var serial = context.Fx.PlayerHitSerial;
            if (_hitSerial < 0)
            {
                _hitSerial = serial;
            }
            if (serial != _hitSerial)
            {
                _hitSerial = serial;
                _hitT = style.VignetteSeconds;
            }
            if (_hitT <= 0f)
            {
                HideFrom(_hitList, 0);
                return;
            }
            var fade = _hitT / style.VignetteSeconds;
            _hitT -= deltaTime;

            var color = style.VignetteColor;
            color.a = OverlayAlpha.Apply(style.VignettePeak * fade);
            var field = context.Field;
            Node(_hitList, 0).DrawImage(CombatShotShapes.EdgeVignette(style.VignetteInner),
                field.On ? field.CamX : CombatContext.ViewW * 0.5f, field.On ? field.CamY : CombatContext.ViewH * 0.5f,
                CombatContext.VisibleWidth * 0.5f, CombatContext.VisibleHeight * 0.5f, 0f, color);
        }

        private void RenderFlash(CombatContext context)
        {
            var intensity = context.Fx.Flash;
            if (intensity <= 0.001f)
            {
                HideFrom(_flashList, 0);
                return;
            }

            var field = context.Field;
            var node = Node(_flashList, 0);
            node.DrawImage(CombatShapes.Solid,
                field.On ? field.CamX : CombatContext.ViewW * 0.5f, field.On ? field.CamY : CombatContext.ViewH * 0.5f,
                CombatContext.VisibleWidth * 0.5f, CombatContext.VisibleHeight * 0.5f, 0f,
                new Color(1f, 1f, 1f, intensity));
        }

        public void Clear()
        {
            _lineActive = 0;
            HideFrom(_lineList, 0);
            HideFrom(_flashList, 0);
            HideFrom(_hitList, 0);
            _hitT = 0f;
            _hitSerial = -1;
            _lineXArray = null;
        }

        private void RenderSpeedLines(CombatContext context, float deltaTime)
        {
            var intensity = context.Fx.SpeedLineIntensity;
            if (intensity <= 0.01f)
            {
                _lineActive = 0;
                HideFrom(_lineList, 0);
                return;
            }

            var style = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var count = style.SpeedLineCount;
            EnsureLines(count, style);

            var color = style.SpeedLineColor;
            color.a = style.SpeedLineAlpha * intensity;

            var travel = style.SpeedLineSpeed * deltaTime;
            _lineActive = 0;
            for(int i = 0; i < count; ++i)
            {
                _lineYArray[i] += travel;
                if (_lineYArray[i] - _lineLengthArray[i] > CombatContext.VisibleBottom)
                {
                    _lineYArray[i] = CombatContext.VisibleTop - _lineLengthArray[i];
                }
                var node = Node(_lineList, _lineActive++);
                node.DrawLine(_lineXArray[i], _lineYArray[i] - _lineLengthArray[i], _lineXArray[i], _lineYArray[i],
                    style.SpeedLineWidth, color);
            }
            HideFrom(_lineList, _lineActive);
        }

        private static float Noise(int col, int row)
        {
            var h = (col * 73856093) ^ (row * 19349663);
            return ((h & 0xffff) / 65535f);
        }

        private void EnsureLines(int count, CombatMotionStyleData style)
        {
            if (_lineXArray != null && _lineXArray.Length == count
                && _lineFitWidth == CombatContext.VisibleWidth
                && _lineFitHeight == CombatContext.VisibleHeight)
            {
                return;
            }
            _lineFitWidth = CombatContext.VisibleWidth;
            _lineFitHeight = CombatContext.VisibleHeight;
            _lineXArray = new float[count];
            _lineYArray = new float[count];
            _lineLengthArray = new float[count];
            for(int i = 0; i < count; ++i)
            {
                var t = count > 1 ? i / (float)(count - 1) : 0.5f;
                var biased = t < 0.5f
                    ? Mathf.Lerp(t, 0f, style.SpeedLineEdgeBias)
                    : Mathf.Lerp(t, 1f, style.SpeedLineEdgeBias);
                _lineXArray[i] = CombatContext.VisibleLeft + biased * CombatContext.VisibleWidth;
                _lineLengthArray[i] = Mathf.Lerp(style.SpeedLineLengthMinimum, style.SpeedLineLengthMax, Noise(i, 7));
                _lineYArray[i] = CombatContext.VisibleTop + Noise(i, 13) * CombatContext.VisibleHeight;
            }
        }

        private ShapeVisual Node(List<ShapeVisual> pool, int index)
        {
            while (pool.Count <= index)
            {
                var made = UnityEngine.Object.Instantiate(CombatPrefabs.Shape, _root, false);
                made.name = "ScreenFx_" + pool.Count;
                made.SetSortingOrder(_sortingBase);
                if (pool != _lineList)
                {
                    made.SetSortingLayer(CombatRenderer.LayerVfxTop);
                }
                pool.Add(made);
            }
            var node = pool[index];
            if (node.gameObject.activeSelf == false)
            {
                node.gameObject.SetActive(true);
            }
            return node;
        }

        private static void HideFrom(List<ShapeVisual> pool, int from)
        {
            for(int i = from; i < pool.Count; ++i)
            {
                if (pool[i].gameObject.activeSelf)
                {
                    pool[i].gameObject.SetActive(false);
                }
            }
        }
    }
}
