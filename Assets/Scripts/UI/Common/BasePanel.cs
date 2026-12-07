using Game.UIFramework;

namespace Game.UI
{
    public abstract class BasePanel : BaseComponent
    {
        public virtual void Refresh()
        {
        }

        protected void Show()
        {
            gameObject.SetActive(true);
        }
        
        protected void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
