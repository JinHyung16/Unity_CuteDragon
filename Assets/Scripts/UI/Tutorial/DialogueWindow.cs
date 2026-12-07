using System;
using System.Collections.Generic;
using Game.DataLoader;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct DialogueLineEntry
    {
        public string Name;
        public Sprite Portrait;
        public string Text;
    }

    public class DialogueWindow : BaseWindow
    {
        public static readonly WindowKey<DialogueWindow> Key = new WindowKey<DialogueWindow>("UI/Windows/DialogueWindow");

        public interface IListener
        {
            void OnDialogueEnd(TutorialType tutorialType);
        }

        [SerializeField] private CButton _nextButton;
        [SerializeField] private CButton _skipButton;
        [SerializeField] private GameObject _portraitRoot;
        [SerializeField] private Image _portrait;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _text;

        private readonly List<DialogueLineEntry> _lineList = new List<DialogueLineEntry>(4);
        private TutorialType _tutorialType;
        private int _index;
        private IListener _listener;

        protected override void Awake()
        {
            base.Awake();
            _nextButton.onClick.AddListener(HandleNext);
            _skipButton.onClick.AddListener(Finish);
        }

        protected override void OnClose()
        {
            _listener = null;
            SetInputBlocked(true);
            base.OnClose();
        }

        protected override void OnDimClicked()
        {
        }

        protected override bool HandleCanClose()
        {
            return false;
        }

        public void Open(TutorialType tutorialType, IListener listener, Func<DialogueData, bool> keep = null, bool passThrough = false)
        {
            _tutorialType = tutorialType;
            _listener = listener;
            TutorialHelper.BuildLines(tutorialType, _lineList, keep);
            _index = 0;
            if (_lineList.Count == 0)
            {
                _listener = null;
                listener?.OnDialogueEnd(tutorialType);
                return;
            }
            OpenInternal(null, Show);
            SetInputBlocked(passThrough);
        }

        public void End()
        {
            if (IsOpen())
            {
                Finish();
            }
        }

        private void Show()
        {
            if (_index >= _lineList.Count)
            {
                Finish();
                return;
            }
            var line = _lineList[_index];
            _portraitRoot.SetActive(line.Portrait != null);
            _portrait.sprite = line.Portrait;
            _name.SetText(line.Name);
            _text.SetText(line.Text);
        }

        private void HandleNext()
        {
            if (IsOpen() == false)
            {
                return;
            }
            _index++;
            Show();
        }

        private void Finish()
        {
            var listener = _listener;
            ForcedClose();
            listener?.OnDialogueEnd(_tutorialType);
        }
    }
}
