using Game.UIFramework;

namespace Game.UI
{
    public class RedDotComponent : BaseComponent
    {
        public static readonly PrefabAuto<RedDotComponent> PrefabAuto = new PrefabAuto<RedDotComponent>("UI/Common/RedDot");

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
            }
        }
    }
}
