using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class StageRewardNodeComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<StageRewardNodeComponent> Auto =
            PrefabAuto.Get<StageRewardNodeComponent>("UI/Components/StageRewardNodeComponent");

        [SerializeField] private TextMeshProUGUI _wave;
        [SerializeField] private TextMeshProUGUI _stage;
        [SerializeField] private UIEnableController _focus;
        [SerializeField] private UIEnableController _state;

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
        }

        public void SetEmpty()
        {
            _focus.Set("Empty");
            _state.Set("Empty");
        }

        public void SetData(StageRewardNodeEntry entry, bool center)
        {
            _wave.SetText(StageRewardHelper.WaveText(entry));
            _stage.SetText(Game.System.StageLabel.Of(entry.Stage));
            _focus.Set(center ? "Center" : "Side");
            _state.Set(entry.State.ToString());
        }
    }
}
