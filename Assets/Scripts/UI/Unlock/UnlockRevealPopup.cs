using Game.DataLoader;
using Game.Core;
using System;
using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct UnlockRevealEntry
    {
        public string Name;
        public Sprite Icon;
        public RectTransform Site;
        public string Usage;
    }

    public class UnlockRevealPopup : BaseWindow
    {
        public static readonly WindowKey<UnlockRevealPopup> Key = new WindowKey<UnlockRevealPopup>("UI/Popup/UnlockRevealPopup");

        private const string ShowAlpha = "Show";

        private const string HideAlpha = "Hide";

        [Serializable]
        private class Cell
        {
            public GameObject Root;
            public RectTransform IconRoot;
            public Image Icon;
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Usage;
            [NonSerialized] public Vector2 Home;
        }

        [SerializeField] private TextMeshProUGUI _title;

        [SerializeField] private Cell[] _cellArray;

        [SerializeField] private UIAlphaList _alphaList;

        private readonly List<UnlockRevealEntry> _entryList = new List<UnlockRevealEntry>();

        private int _arriving;

        private Action _onDone;

        protected override void Awake()
        {
            base.Awake();
            for(int i = 0; i < _cellArray.Length; ++i)
            {
                _cellArray[i].Home = _cellArray[i].IconRoot.anchoredPosition;
            }
        }

        public void Open(IReadOnlyList<UnlockRevealEntry> entryList, Action onDone)
        {
            _entryList.Clear();
            for(int i = 0; i < entryList.Count && i < _cellArray.Length; ++i)
            {
                _entryList.Add(entryList[i]);
            }
            _onDone = onDone;
            OpenInternal(null, Play);
        }

        protected override void OnDimClicked()
        {
        }

        protected override void OnClose()
        {
            Tween.Kill(this);
            Tween.Kill(_alphaList);
            _onDone = null;
            base.OnClose();
        }

        private void Play()
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            _alphaList.Set(ShowAlpha);
            _title.SetText(_entryList.Count == 1
                ? Localization.GetString(LocalKey.Unlock_RevealTitle, _entryList[0].Name)
                : Localization.GetString(LocalKey.Unlock_RevealTitleMany));

            for(int i = 0; i < _cellArray.Length; ++i)
            {
                var cell = _cellArray[i];
                cell.Root.SetActive(i < _entryList.Count);
                if (i >= _entryList.Count)
                {
                    continue;
                }
                var entry = _entryList[i];
                cell.Name.SetText(entry.Name);
                cell.Usage.gameObject.SetActive(string.IsNullOrEmpty(entry.Usage) == false);
                cell.Usage.SetText(entry.Usage);
                cell.Icon.gameObject.SetActive(entry.Icon != null);
                cell.Icon.sprite = entry.Icon;
                cell.IconRoot.anchoredPosition = cell.Home;
                cell.IconRoot.localScale = Vector3.zero;
                Tween.Scale(cell.IconRoot, 1f, unlockStyleData.RevealIconPopSeconds)
                    .SetDelay(unlockStyleData.RevealIconDelaySeconds + i * unlockStyleData.StaggerSeconds)
                    .SetEase(EaseType.OutBack)
                    .SetLink(this);
            }
            var last = (_entryList.Count - 1) * unlockStyleData.StaggerSeconds;
            Tween.Delay(unlockStyleData.RevealIconDelaySeconds + last + unlockStyleData.RevealIconPopSeconds + unlockStyleData.RevealHoldSeconds, Leave)
                .SetLink(this);
        }

        private void Leave()
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            _alphaList.Fade(HideAlpha, unlockStyleData.RevealFadeSeconds);
            _arriving = _entryList.Count;
            for(int i = 0; i < _entryList.Count; ++i)
            {
                LeaveCell(_cellArray[i], _entryList[i], unlockStyleData);
            }
        }

        private void LeaveCell(Cell cell, UnlockRevealEntry entry, UnlockStyleData unlockStyleData)
        {
            if (entry.Site == null || entry.Icon == null)
            {
                Tween.Scale(cell.IconRoot, 0f, unlockStyleData.RevealFadeSeconds).SetEase(EaseType.EaseIn).SetLink(this);
                Tween.Delay(unlockStyleData.RevealFadeSeconds, Arrive).SetLink(this);
                return;
            }

            var from = cell.IconRoot.anchoredPosition;
            var fromScale = cell.IconRoot.localScale.x;
            var toScale = SiteScale(cell, entry);
            Tween.Play(unlockStyleData.RevealFlySeconds, t =>
                {
                    var k = Tween.Ease(t, EaseType.InQuad);
                    cell.IconRoot.anchoredPosition = Vector2.LerpUnclamped(from, SiteLocalPoint(cell, entry), k);
                    var scale = Mathf.LerpUnclamped(fromScale, toScale, k);
                    cell.IconRoot.localScale = new Vector3(scale, scale, 1f);
                })
                .SetOnComplete(() =>
                {
                    cell.IconRoot.localScale = Vector3.zero;
                    Arrive();
                })
                .SetLink(this);
        }

        private void Arrive()
        {
            _arriving--;
            if (_arriving <= 0)
            {
                Finish();
            }
        }

        private void Finish()
        {
            var onDone = _onDone;
            _onDone = null;
            ForcedClose();
            onDone?.Invoke();
        }

        private Vector2 SiteLocalPoint(Cell cell, UnlockRevealEntry entry)
        {
            var parent = (RectTransform)cell.IconRoot.parent;
            var camera = _canvas.rootCanvas.worldCamera;
            var site = entry.Site;
            var screen = RectTransformUtility.WorldToScreenPoint(camera, site.TransformPoint(site.rect.center));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, camera, out var local);
            return local;
        }

        private float SiteScale(Cell cell, UnlockRevealEntry entry)
        {
            var siteIcon = FindSiteIcon(entry.Site);
            var size = siteIcon != null ? siteIcon.rect.size : entry.Site.rect.size * 0.5f;
            var own = cell.IconRoot.rect.size;
            return Mathf.Min(size.x / own.x, size.y / own.y);
        }

        private static RectTransform FindSiteIcon(RectTransform site)
        {
            foreach (var image in site.GetComponentsInChildren<Image>(true))
            {
                if (image.name == "Icon")
                {
                    return image.rectTransform;
                }
            }
            return null;
        }
    }
}
