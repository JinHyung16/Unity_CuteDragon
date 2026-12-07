using Game.Core;

namespace Game.UI
{
    public static class SoundHelper
    {
        public static void Play(SoundEffectType soundEffect)
        {
            GameManager.Instance.SoundMgr.PlaySoundEffect(soundEffect);
        }
    }
}
