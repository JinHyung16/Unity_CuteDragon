using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ElementEnhancePanel : BasePanel
    {
        public interface IListener
        {
            void OnClickStar(ElementType elementType);
        }

        [SerializeField] private ElementStarComponent[] _starArray;
        [SerializeField] private ElementTotalRowComponent[] _totalArray;

        private IListener _listener;
        private int _tab;

        protected override void Awake()
        {
            base.Awake();
            for(int i = 0; i < _starArray.Length; ++i)
            {
                _starArray[i].OnClicked += HandleStarClicked;
            }
        }

        public RectTransform StarRect(ElementType elementType)
        {
            return (RectTransform)_starArray[ElementEnhanceHelper.TabOf(elementType)].transform;
        }

        public void Open(IListener listener, int tab)
        {
            _listener = listener;
            _tab = tab;
            Show();
            Refresh();
        }

        public void Close()
        {
            _listener = null;
            Hide();
        }

        public override void Refresh()
        {
            RefreshElement();
        }

        public void RefreshElement()
        {
            for(int i = 0; i < _starArray.Length; ++i)
            {
                _starArray[i].SetSelected(i == _tab);
                _starArray[i].SetData(ElementEnhanceHelper.TabArray[i], ElementEnhanceHelper.StarName(ElementEnhanceHelper.TabArray[i]));
            }
            for(int i = 0; i < _totalArray.Length; ++i)
            {
                var element = ElementEnhanceHelper.TabArray[i];
                _totalArray[i].SetData(element, ElementEnhanceHelper.TotalText(element),
                    i == _tab ? ElementEnhanceHelper.GainText(element) : null);
            }
        }

        private void HandleStarClicked(ElementType elementType)
        {
            _tab = ElementEnhanceHelper.TabOf(elementType);
            RefreshElement();
            _listener?.OnClickStar(elementType);
        }
    }
}
