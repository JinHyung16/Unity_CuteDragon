using Game.Combat;
using Game.Core;
using Game.DataLoader;
using UnityEngine;

namespace Game.World
{
    public class VerticalBackgroundVisual : MonoBehaviour
    {
        private StageMapVisual _map;

        public void Bind(int stage)
        {
            ClearMap();

            var root = GameRoot.Instance;
            var chapter = root.ZoneDataContainer.GetByStage(stage);
            _map = Instantiate(CombatPrefabs.StageMap, transform, false);
            _map.Begin(root.StageMapDataContainer.Get(chapter.BackgroundType), stage - chapter.StageNumberFrom);
        }

        public void Render(CombatContext context, float deltaTime)
        {
            if (_map == null)
            {
                return;
            }
            deltaTime = Mathf.Min(deltaTime,
                GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.CombatMaxDeltaTime));

            var active = context != null && context.Chart.On;
            if (_map.gameObject.activeSelf != active)
            {
                _map.gameObject.SetActive(active);
            }
            if (active == false)
            {
                return;
            }

            var config = GameRoot.Instance.MeteorConfigDataContainer.Data;
            var baseSpeed = CombatContext.VisibleHeight / Mathf.Max(0.001f, config.BackgroundFarSeconds)
                * context.Field.EntryBackgroundMultiplier;
            var distance = baseSpeed * deltaTime;
            var keypoint = context.Chart.Keypoint;
            _map.ShowKeypoint(keypoint.Shown, keypoint.CenterX, keypoint.CenterY);
            _map.Render(context.Field.CamX - CombatContext.VisibleWidth * 0.5f,
                context.Field.CamY - CombatContext.VisibleHeight * 0.5f, distance,
                StagePurify.Active(context) ? (float)StagePurify.Of(context) : 0f);
        }

        private void ClearMap()
        {
            if (_map == null)
            {
                return;
            }
            Destroy(_map.gameObject);
            _map = null;
        }
    }
}
