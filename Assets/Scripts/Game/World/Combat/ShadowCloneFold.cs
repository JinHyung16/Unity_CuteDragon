using UnityEngine;

namespace Game.World
{
    public sealed class ShadowCloneFold : MonoBehaviour
    {
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        [Tooltip("분신 리그만 그려 한 장으로 접는 카메라. 월드 카메라 설정을 따라 쓰고 그림은 _sheet 로 넘긴다")]
        [SerializeField] private Camera _camera;

        [Tooltip("접은 한 장을 화면에 얹는 판. 재질이 밝은 외곽선 · 어두운 테 색과 두께를 든다")]
        [SerializeField] private MeshRenderer _sheet;

        [Tooltip("분신 리그 파츠를 스킬 색으로 채워 그리는 재질")]
        [SerializeField] private Material _bodyMaterial;

        [Tooltip("분신 리그만 담는 레이어")]
        [SerializeField] private LayerMask _cloneLayer;

        private Camera _worldCamera;

        private RenderTexture _target;

        private MaterialPropertyBlock _block;

        public Material BodyMaterial => _bodyMaterial;

        public int Layer
        {
            get
            {
                var mask = _cloneLayer.value;
                var index = 0;
                while (mask > 1)
                {
                    mask >>= 1;
                    index++;
                }
                return index;
            }
        }

        public void Attach(Camera worldCamera, int sortingOrder)
        {
            _worldCamera = worldCamera;
            transform.SetParent(worldCamera.transform, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            CombatRenderer.SetSorting(_sheet, sortingOrder);
            worldCamera.cullingMask &= ~_cloneLayer.value;
            Show(false);
        }

        public void Show(bool on)
        {
            if (_camera.enabled != on)
            {
                _camera.enabled = on;
            }
            if (_sheet.gameObject.activeSelf != on)
            {
                _sheet.gameObject.SetActive(on);
            }
            if (on)
            {
                Fit();
            }
        }

        private void Fit()
        {
            var width = Mathf.Max(1, _worldCamera.pixelWidth);
            var height = Mathf.Max(1, _worldCamera.pixelHeight);
            if (_target == null || _target.width != width || _target.height != height)
            {
                Release();
                _target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                _target.name = "ShadowCloneFold";
                _block ??= new MaterialPropertyBlock();
                _block.SetTexture(MainTexId, _target);
                _sheet.SetPropertyBlock(_block);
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
