using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class ResultWindow : BaseWindow
    {
        public static readonly WindowKey<ResultWindow> Key = new WindowKey<ResultWindow>("UI/Windows/ResultWindow");

        public interface IListener
        {
            void OnResultPanelCreated(ResultPanel panel);
        }

        [SerializeField] private RectTransform _panelRoot;

        private ResultPanel _panel;
        private IListener _listener;

        protected override void OnClose()
        {
            ReleasePanel();
            _listener = null;
            base.OnClose();
        }

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, ShowPanel);
        }

        private void ShowPanel()
        {
            ReleasePanel();
            _panel = ResultPanel.Auto.CreateForUI(_panelRoot);
            _listener.OnResultPanelCreated(_panel);
            _panel.Open();
        }

        private void ReleasePanel()
        {
            if (_panel == null)
            {
                return;
            }
            _panel.Close();
            PrefabLoader.Release(_panel);
            _panel = null;
        }
    }
}
