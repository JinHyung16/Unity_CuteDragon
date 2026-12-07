using Game.Combat;
using UnityEngine;

namespace Game.World
{
    public class PlayerElpisVisual : MonoBehaviour
    {
        [SerializeField] private ElpisVisual _elpis;

        private const float CombatScale = 1.84f;

        private const float CustomBaseWidth = 66f;

        public void SetSortingBase(int order)
        {
            _elpis.SetSortingBase(order);
        }

        public void SetBlink(float alpha)
        {
            _elpis.SetAlpha(alpha);
        }

        public void SetStatus(float amount, Color color)
        {
            _elpis.SetFlash(amount, color);
        }

        public void SetBodyTint(Color color)
        {
            _elpis.SetBodyTint(color);
        }

        public void SetSilhouette(Material material, Color fill)
        {
            _elpis.SetSilhouette(material, fill);
        }

        public void CopyPose(PlayerElpisVisual source)
        {
            _elpis.CopyPose(source._elpis);
        }

        public void SetShake(float offsetX)
        {
            _elpis.transform.localPosition = new Vector3(CombatWorldSpace.ToWorldLength(offsetX), 0f, 0f);
        }

        public static float DisplayWidth(float sizeMultiplier)
        {
            return CustomBaseWidth * CombatScale * (sizeMultiplier > 0f ? sizeMultiplier : 1f);
        }

        public void Bind(string characterPath, float sizeMultiplier)
        {
            var sizeMul = sizeMultiplier > 0f ? sizeMultiplier : 1f;
            _elpis.SetDisplaySize(CombatWorldSpace.ToWorldLength(DisplayWidth(sizeMul)));

            _elpis.SetCharacter(characterPath);
        }

        public void Render(PlayerState player, bool alive, bool flap, float time, float scaleMultiplier = 1f)
        {
            gameObject.SetActive(alive);
            if (alive == false)
            {
                return;
            }

            var scale = scaleMultiplier > 0f ? scaleMultiplier : 1f;
            transform.localScale = new Vector3(scale, scale, 1f);
            transform.localPosition = CombatWorldSpace.ToWorld(player.X, player.Y);
            _elpis.transform.localRotation = Quaternion.Euler(0f, 0f, CombatWorldSpace.ToRotationZ(player.Angle));
            _elpis.SetBank(player.Bank);
            if (flap)
            {
                _elpis.Animate(time);
            }
        }
    }
}
