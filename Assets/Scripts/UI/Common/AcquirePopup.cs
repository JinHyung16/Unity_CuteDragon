using System;
using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct AcquireEntry
    {
        public string Name;
        public Sprite Art;
        public bool Hero;
        public string Line;
        public Color Tint;
        public List<Sprite> ArtList;
    }

    public class AcquirePopup : BaseWindow
    {
        public static readonly WindowKey<AcquirePopup> Key = new WindowKey<AcquirePopup>("UI/Popup/AcquirePopup");

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private Image _elpisArt;
        [SerializeField] private Image _skillArt;
        [SerializeField] private Image[] _skillArtArray;
        [SerializeField] private GameObject _lineRoot;
        [SerializeField] private TextMeshProUGUI _line;

        private AcquireEntry _entry;

        private Action _onClosed;

        public void Open(AcquireEntry entry, Action onClosed = null)
        {
            _entry = entry;
            _onClosed = onClosed;
            OpenInternal(null, Refresh);
        }

        protected override void OnClose()
        {
            var onClosed = _onClosed;
            _onClosed = null;
            base.OnClose();
            if (onClosed != null)
            {
                Tween.Delay(0f, onClosed);
            }
        }

        private void Refresh()
        {
            _title.SetText(Localization.GetString(LocalKey.Acquire_Title, _entry.Name));
            var many = _entry.ArtList != null && _entry.ArtList.Count > 1;
            _elpisArt.gameObject.SetActive(_entry.Hero);
            _skillArt.gameObject.SetActive(_entry.Hero == false && many == false);
            for(int i = 0; i < _skillArtArray.Length; ++i)
            {
                var shown = many && i < _entry.ArtList.Count;
                _skillArtArray[i].gameObject.SetActive(shown);
                if (shown)
                {
                    _skillArtArray[i].sprite = _entry.ArtList[i];
                }
            }
            var art = _entry.Hero ? _elpisArt : _skillArt;
            art.sprite = _entry.Art;
            art.color = _entry.Tint.a > 0f ? _entry.Tint : Color.white;
            _lineRoot.SetActive(string.IsNullOrEmpty(_entry.Line) == false);
            _line.SetText(_entry.Line);
        }
    }
}
