using System;
using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class StatGainToast : BaseWindow, INonBlockingWindow
    {
        public static readonly WindowKey<StatGainToast> Key = new WindowKey<StatGainToast>("UI/Popup/StatGainToast");

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TextMeshProUGUI[] _rowArray;
        [SerializeField] private TextMeshProUGUI _value;
        [SerializeField] private TextMeshProUGUI _delta;
        [SerializeField] private GameObject _arrow;

        private readonly List<TweenHandle> _tweenList = new List<TweenHandle>(16);

        public void Show(IReadOnlyList<StatGainRow> rows, double powerFrom, double powerTo)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            Kill();
            var count = Math.Min(rows.Count, _rowArray.Length);
            for(int i = 0; i < _rowArray.Length; ++i)
            {
                _rowArray[i].gameObject.SetActive(i < count);
                if (i < count)
                {
                    _rowArray[i].transform.localScale = Vector3.one;
                    _rowArray[i].SetText(Line(rows[i], rows[i].From, false));
                }
            }
            _delta.gameObject.SetActive(false);
            if (_arrow != null)
            {
                _arrow.SetActive(false);
            }
            _value.SetText(CombatPowerHelper.Text(powerFrom));
            if (IsOpen() == false)
            {
                OpenInternal();
                _group.alpha = 0f;
            }
            _tweenList.Add(Tween.Fade(_group, 1f, uiTweenStyleData.CombatPowerToastFadeInSeconds));
            for(int i = 0; i < count; ++i)
            {
                var row = rows[i];
                var text = _rowArray[i];
                var start = uiTweenStyleData.CombatPowerToastFadeInSeconds + i * (uiTweenStyleData.StatGainRowRollSeconds + uiTweenStyleData.StatGainRowGapSeconds);
                _tweenList.Add(Tween.Delay(start, () =>
                {
                    _tweenList.Add(Tween.Value(0f, 1f, uiTweenStyleData.StatGainRowRollSeconds, t =>
                    {
                        text.SetText(Line(row, row.From + (row.To - row.From) * t, t >= 1f));
                        text.transform.localScale = Vector3.one * (1f + uiTweenStyleData.StatGainRowBump * (float)Math.Sin(Math.PI * t));
                    }).SetEase(EaseType.OutCubic));
                }));
            }
            var powerStart = uiTweenStyleData.CombatPowerToastFadeInSeconds + count * (uiTweenStyleData.StatGainRowRollSeconds + uiTweenStyleData.StatGainRowGapSeconds);
            _tweenList.Add(Tween.Delay(powerStart, () => PlayPower(powerFrom, powerTo)));
            _tweenList.Add(Tween.Delay(powerStart + uiTweenStyleData.CombatPowerToastCountSeconds + uiTweenStyleData.CombatPowerToastHoldSeconds,
                () => _tweenList.Add(Tween.Fade(_group, 0f, uiTweenStyleData.CombatPowerToastFadeOutSeconds).SetOnComplete(ForcedClose))));
        }

        private void PlayPower(double powerFrom, double powerTo)
        {
            if (powerTo - powerFrom <= 0d)
            {
                return;
            }
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            if (_arrow != null)
            {
                _arrow.SetActive(true);
            }
            _delta.gameObject.SetActive(true);
            _delta.SetText("+" + CombatPowerHelper.Text(powerTo - powerFrom));
            _delta.alpha = 1f;
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_delta.transform.parent);
            var rect = _delta.rectTransform;
            var home = rect.anchoredPosition;
            var rise = uiTweenStyleData.CombatPowerToastCountSeconds + uiTweenStyleData.CombatPowerToastHoldSeconds;
            _tweenList.Add(Tween.Value(0f, 1f, rise, t =>
            {
                rect.anchoredPosition = home + new Vector2(0f, uiTweenStyleData.StatGainDeltaRisePixels * t);
                _delta.alpha = 1f - t * t;
            }).SetEase(EaseType.OutCubic));
            _tweenList.Add(Tween.Value(0f, 1f, uiTweenStyleData.CombatPowerToastCountSeconds,
                t => _value.SetText(CombatPowerHelper.Text(Math.Round(powerFrom + (powerTo - powerFrom) * t)))).SetEase(EaseType.OutCubic));
        }

        private static string Line(StatGainRow row, double value, bool done)
        {
            var number = Number(row, value);
            return done ? $"{row.Label}  <color={ColorHelper.Hex(ColorType.SkillGreen)}>{number} ↑</color>" : $"{row.Label}  {number}";
        }

        private static string Number(StatGainRow row, double value)
        {
            switch (row.Format)
            {
                case StatGainFormat.Percent:
                    return value.ToString("0.#") + "%";
                case StatGainFormat.Multiplier:
                    return "×" + value.ToString("0.00");
            }
            return Format.Compact(Math.Round(value));
        }

        protected override void OnClose()
        {
            Kill();
            base.OnClose();
        }

        private void Kill()
        {
            for(int i = 0; i < _tweenList.Count; ++i)
            {
                _tweenList[i]?.Kill();
            }
            _tweenList.Clear();
        }
    }
}
