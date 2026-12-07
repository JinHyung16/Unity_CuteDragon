using UnityEngine;

namespace Game.World
{
    public sealed class BossGlowFold : MonoBehaviour
    {
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");

        private static readonly int GlowWidthId = Shader.PropertyToID("_GlowWidth");

        private static readonly int CoreWidthId = Shader.PropertyToID("_CoreWidth");

        [Tooltip("한 레이어에 올린 보스 몸만 그려 한 장으로 접는 카메라. 월드 카메라 설정을 따라 쓰고 그림은 _sheet 로 넘긴다")]
        [SerializeField] private Camera _camera;

        [Tooltip("접은 한 장을 몸 뒤에 까는 판. 재질이 몸 밖으로 번지는 빛을 그린다")]
        [SerializeField] private MeshRenderer _sheet;

        [Tooltip("몸에 붙어 진하게 남는 띠 ÷ 빛 두께")]
        [SerializeField] private float _coreRatio;

        private Camera _worldCamera;

        private RenderTexture _target;

        private MaterialPropertyBlock _block;

        public int Layer { get; private set; }

        public void Attach(Camera worldCamera, int sortingOrder, int layer)
        {
            _worldCamera = worldCamera;
            Layer = layer;
            transform.SetParent(worldCamera.transform, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            _camera.cullingMask = 1 << layer;
            worldCamera.cullingMask |= 1 << layer;
            CombatRenderer.SetSorting(_sheet, sortingOrder);
            _block = new MaterialPropertyBlock();
            Show(false, Color.clear, 0f);
        }

        public void Show(bool on, Color color, float width)
        {
            if (_camera.enabled != on)
            {
                _camera.enabled = on;
            }
            if (_sheet.gameObject.activeSelf != on)
            {
                _sheet.gameObject.SetActive(on);
            }
            if (on == false)
            {
                return;
            }
            Fit();
            _block.SetColor(GlowColorId, color);
            _block.SetFloat(GlowWidthId, width);
            _block.SetFloat(CoreWidthId, width * _coreRatio);
            _sheet.SetPropertyBlock(_block);
        }

        private void Fit()
        {
            var width = Mathf.Max(1, _worldCamera.pixelWidth);
            var height = Mathf.Max(1, _worldCamera.pixelHeight);
            if (_target == null || _target.width != width || _target.height != height)
            {
                Release();
                _target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                _target.name = "BossGlowFold";
                _block.SetTexture(MainTexId, _target);
                _camera.targetTexture = _target;
            }
            var active = RenderTexture.active;
            RenderTexture.active = _target;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = active;
            _camera.orthographic = _worldCamera.orthographic;
            _camera.orthographicSize = _worldCamera.orthographicSize;
            _camera.nearClipPlane = _worldCamera.nearClipPlane;
            _camera.farClipPlane = _worldCamera.farClipPlane;
            _camera.depth = _worldCamera.depth - 1f;
            var halfHeight = _worldCamera.orthographicSize;
            _sheet.transform.localPosition = new Vector3(0f, 0f, _worldCamera.nearClipPlane + 1f);
            _sheet.transform.localScale = new Vector3(halfHeight * 2f * _worldCamera.aspect, halfHeight * 2f, 1f);
        }

        private void Release()
        {
            if (_target == null)
            {
                return;
            }
            _camera.targetTexture = null;
            _target.Release();
            Destroy(_target);
            _target = null;
        }

        private void OnDestroy()
        {
            Release();
        }
    }
}
