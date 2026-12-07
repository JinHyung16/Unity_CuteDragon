using Game.Core;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class CombatBanterPanel : BasePanel, IUpdate
    {
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Image _picture;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _line;
        [SerializeField] private float _fadeSeconds = 0.2f;

        private int _serial;
        private float _target;

        public void Open()
        {
            _serial = 0;
            _target = 0f;
            _canvasGroup.alpha = 0f;
            Show();
        }

        public void Close()
        {
            _canvasGroup.alpha = 0f;
            Hide();
        }

        public void Show(Sprite face, string nameText, string lineText)
        {
            _picture.sprite = face;
            _name.text = nameText;
            _line.text = lineText;
            _target = 1f;
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            var context = GameManager.Instance.CombatMgr.Context;
            if (context != null && context.Banter.Serial != _serial)
            {
                _serial = context.Banter.Serial;
                var banter = context.Banter;
                if (banter.Line == null)
                {
                    _target = 0f;
                }
                else
                {
                    var elpis = GameRoot.Instance.ElpisDataContainer.Get(banter.SpeakerId);
                    Show(ElpisHelper.UpperBodyIllustrationOf(banter.SpeakerId), elpis != null ? elpis.Name : string.Empty, banter.Line);
                }
            }
            _canvasGroup.alpha = Mathf.MoveTowards(_canvasGroup.alpha, _target, deltaTime / Mathf.Max(0.01f, _fadeSeconds));
        }
    }
}
