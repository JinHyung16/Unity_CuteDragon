#if UNITY_EDITOR
using Game.Core;

namespace Game.Test
{
    public class EffectTestInitialize : GameInitialize
    {
        private bool _pending;

        protected override void EnterFirstScreen()
        {
            _pending = true;
        }

        private void Update()
        {
            if (_pending == false || IsInitComplete == false || _loadingWindow.IsOpen())
            {
                return;
            }
            _pending = false;
            EffectSandbox.Start(EffectSandbox.BootStage, EffectSandbox.BootElpisId, false);
        }
    }
}
#endif
