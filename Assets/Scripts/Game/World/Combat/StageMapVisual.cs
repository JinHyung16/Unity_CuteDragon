using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.Utility;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.World
{
    public class StageMapVisual : MonoBehaviour
    {
        private struct Slot
        {
            public SpriteRenderer Renderer;

            public Sprite Sprite;

            public float Top;

            public GameObject Deco;

            public SortingGroup DecoGroup;
        }

        private const int PanelCount = 4;

        // 뒤 층일수록 느리게 흘러야 높이 떠 있어 보인다. 앞이 뒤를 덮는 순서다
        private static readonly string[] BackFolderArray = { "Below", "Middle" };

        private static readonly float[] BackScrollArray = { 0.25f, 0.6f };

        // 층마다 두 장. 두 장이면 화면보다 길다
        private readonly SpriteRenderer[] _backArray = new SpriteRenderer[4];

        private readonly float[] _backTopArray = new float[2];

        [Tooltip("맵 판을 그리는 자리. 한 화면에 판이 셋까지 걸친다. 재질 StagePanel, 정렬값은 맨 아래 판이 가장 낮다")]
        [SerializeField] private SpriteRenderer[] _panelArray;

        [Tooltip("정화 잔량만큼 판 전체를 덜 정화된 색으로 가라앉히는 화면 한 장. 정렬값은 병사와 탄보다 아래")]
        [SerializeField] private SpriteRenderer _purifyVeil;

        private readonly List<Slot> _slotList = new List<Slot>(3);

        private readonly Sprite[] _panelSpriteArray = new Sprite[PanelCount];

        private readonly GameObject[] _prefabArray = new GameObject[PanelCount];

        private int _panelCount = PanelCount;

        private bool _prefabMode;

        private Color _unpurifiedTint;

        private StageMapData _data;

        private StageCloudField _clouds;

        private int _nextPanel;

        private GameObject _keypoint;

        private SpriteRenderer _keypointWall;

        private MaterialPropertyBlock _panelBlock;

        private float _panelWidth;

        private static readonly int FadeId = Shader.PropertyToID("_Fade");

        private static readonly int BlurId = Shader.PropertyToID("_Blur");

        private static readonly int BlurCenterId = Shader.PropertyToID("_BlurCenter");

        public StageMapData Data => _data;

        public bool PrefabMode => _prefabMode;

        public void Begin(StageMapData data, int stageIndex)
        {
            _data = data;
            _purifyVeil.sprite = CombatShapes.Solid;

            _unpurifiedTint = StyleColor.Parse(_data.UnpurifiedTintRgba);
            var regions = GameRoot.Instance.StageMapRegionDataContainer;
            var outer = regions.Get(_data.OuterMapRegionType);
            BeginPrefabs(outer, stageIndex);
            _panelBlock = new MaterialPropertyBlock();
            _panelWidth = PanelWidth();
            BeginBack();

            for(int i = 0; i < _slotList.Count; ++i)
            {
                Destroy(_slotList[i].Deco);
            }
            _slotList.Clear();
            for(int i = 0; i < _panelArray.Length; ++i)
            {
                _panelArray[i].gameObject.SetActive(false);
            }
            _nextPanel = _panelCount > 0 ? stageIndex % _panelCount : 0;
            if (_keypoint != null)
            {
                Destroy(_keypoint);
                _keypoint = null;
            }
            var firstIndex = _nextPanel;
            var first = _panelSpriteArray[firstIndex];
            _nextPanel = PanelAbove(_nextPanel);
            _slotList.Add(PanelSlot(firstIndex, first, CombatContext.VisibleHeight + Band(first) - Height(first)));
            Fill();
            _clouds ??= new StageCloudField(transform);
            // 뒤 층이 있는 맵은 구름이 화면을 뿌옇게 덮어 끈다
            if (_backArray[0].sprite == null)
            {
                _clouds.Begin(StyleColor.Parse(_data.CloudTintRgba));
            }
            else
            {
                _clouds.Clear();
            }
        }

        public void ShowKeypoint(bool on, float x, float y)
        {
            if (on == false)
            {
                if (_keypoint != null && _keypoint.activeSelf)
                {
                    _keypoint.SetActive(false);
                }
                return;
            }
            if (_keypoint == null)
            {
                _keypoint = Instantiate(_prefabArray[0], transform, false);
                foreach(Transform child in _keypoint.transform)
                {
                    child.gameObject.SetActive(child.name == "WallSlot");
                }
                _keypointWall = _keypoint.transform.Find("WallSlot/Wall").GetComponent<SpriteRenderer>();
                _keypointWall.gameObject.SetActive(true);
                _keypoint.transform.localScale = CombatWorldSpace.ToWorldLength(_panelWidth)
                    / _panelSpriteArray[0].bounds.size.x * Vector3.one;
                CombatRenderer.SetSorting(_keypoint.GetComponent<SortingGroup>(),
                    _panelArray[0].sortingOrder + _panelArray.Length);
            }
            _keypoint.SetActive(true);
            _keypoint.transform.localPosition = CombatWorldSpace.ToWorld(x, y);
            _keypoint.transform.localPosition -= _keypointWall.bounds.center - _keypoint.transform.position;
        }

        public void Render(float left, float top, float distance, float purifyRemain)
        {
            var combatStageMapStyleData = GameRoot.Instance.CombatStageMapStyleDataContainer.Data;
            Advance(distance);

            var width = CombatContext.VisibleWidth;
            var height = CombatContext.VisibleHeight;

            for(int i = 0; i < _panelArray.Length; ++i)
            {
                var shown = i < _slotList.Count;
                if (_panelArray[i].gameObject.activeSelf != shown)
                {
                    _panelArray[i].gameObject.SetActive(shown);
                }
            }
            var blur = new Vector4(combatStageMapStyleData.BlurClearBottom, combatStageMapStyleData.BlurClearTop,
                combatStageMapStyleData.BlurBottomTexels, combatStageMapStyleData.BlurTopTexels);
            var lowest = _panelArray.Length > 0 ? _panelArray[0].sortingOrder : 0;
            for(int i = 0; i < _slotList.Count && i < _panelArray.Length; ++i)
            {
                var slot = _slotList[i];
                var panel = _panelArray[i];
                panel.sprite = slot.Sprite;
                CombatRenderer.SetSorting(panel, lowest + i);
                if (slot.Deco != null)
                {
                    slot.Deco.transform.localPosition = CombatWorldSpace.ToWorld(left + width * 0.5f,
                        top + slot.Top + Height(slot.Sprite) * 0.5f) + new Vector3(0f, 0f, -0.01f);
                    slot.Deco.transform.localScale = CombatWorldSpace.ToWorldLength(_panelWidth)
                        / slot.Sprite.bounds.size.x * Vector3.one;
                    CombatRenderer.SetSorting(slot.DecoGroup, lowest + i);
                }
                _panelBlock.SetFloat(FadeId, i > 0 ? _data.PanelOverlap : 0f);
                _panelBlock.SetVector(BlurId, blur);
                _panelBlock.SetFloat(BlurCenterId, combatStageMapStyleData.BlurCenterTexels);
                panel.SetPropertyBlock(_panelBlock);
                var panelHeight = Height(slot.Sprite);
                panel.transform.localPosition = CombatWorldSpace.ToWorld(left + width * 0.5f,
                    top + slot.Top + panelHeight * 0.5f);
                var scale = CombatWorldSpace.ToWorldLength(_panelWidth) / slot.Sprite.bounds.size.x;
                panel.transform.localScale = new Vector3(scale, scale, 1f);
            }

            RenderBack(left, top, distance);
            _clouds.Render(left, top, distance, _data.FloorScroll);
            PlaceScreen(_purifyVeil, left, top, width, height);
            var veil = _unpurifiedTint;
            veil.a = purifyRemain * _data.UnpurifiedTintMax;
            _purifyVeil.color = veil;
        }

        // 지역에 뒤 층 그림이 있을 때만 깐다
        private void BeginBack()
        {
            for(int i = 0; i < _backArray.Length; ++i)
            {
                var layer = i / 2;
                if (_backArray[i] == null)
                {
                    _backArray[i] = Instantiate(_panelArray[0], transform, false);
                }
                var sprite = Resources.Load<Sprite>($"Combat/StageMap/{BackFolderArray[layer]}/{_data.OuterMapRegionType}");
                _backArray[i].sprite = sprite;
                _backArray[i].gameObject.SetActive(sprite != null);
                CombatRenderer.SetSorting(_backArray[i], _panelArray[0].sortingOrder - BackFolderArray.Length + layer);
            }
        }

        private void RenderBack(float left, float top, float distance)
        {
            for(int i = 0; i < _backArray.Length; ++i)
            {
                var sprite = _backArray[i].sprite;
                if (sprite == null)
                {
                    continue;
                }
                var layer = i / 2;
                var height = Height(sprite);
                if (i % 2 == 0)
                {
                    _backTopArray[layer] = Mathf.Repeat(_backTopArray[layer] + distance * _data.FloorScroll * BackScrollArray[layer], height);
                }
                _backArray[i].transform.localPosition = CombatWorldSpace.ToWorld(left + CombatContext.VisibleWidth * 0.5f,
                    top + _backTopArray[layer] - height * (i % 2) + height * 0.5f);
                var scale = CombatWorldSpace.ToWorldLength(_panelWidth) / sprite.bounds.size.x;
                _backArray[i].transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void Advance(float distance)
        {
            var floorDistance = distance * _data.FloorScroll;
            for(int i = 0; i < _slotList.Count; ++i)
            {
                var slot = _slotList[i];
                slot.Top += floorDistance;
                _slotList[i] = slot;
            }
            while (_slotList.Count > 1 && _slotList[0].Top > CombatContext.VisibleHeight)
            {
                Destroy(_slotList[0].Deco);
                _slotList.RemoveAt(0);
            }
            Fill();
        }

        private void Fill()
        {
            while (_slotList[_slotList.Count - 1].Top > 0f && _slotList.Count < _panelArray.Length)
            {
                var below = _slotList[_slotList.Count - 1];
                var index = _nextPanel;
                var sprite = _panelSpriteArray[index];
                _nextPanel = PanelAbove(_nextPanel);
                _slotList.Add(PanelSlot(index, sprite, below.Top + Band(sprite) - Height(sprite)));
            }
        }

        private Slot PanelSlot(int index, Sprite sprite, float top)
        {
            var slot = new Slot
            {
                Sprite = sprite,
                Top = top,
            };
            if (_prefabMode)
            {
                slot.Deco = Instantiate(_prefabArray[index], transform, false);
                slot.Deco.transform.Find("Floor").gameObject.SetActive(false);
                slot.Deco.transform.Find("WallSlot/Wall").gameObject.SetActive(false);
                slot.DecoGroup = slot.Deco.GetComponent<SortingGroup>();
            }
            return slot;
        }

        private void BeginPrefabs(StageMapRegionData outer, int stageIndex)
        {
            Log.Assert(string.IsNullOrEmpty(outer.MapPrefabPaths) == false && outer.MapsPerStage > 0,
                $"[StageMapVisual] 지역 {outer.MapRegionType} 에 맵 프리팹이 없다");
            var paths = outer.MapPrefabPaths.Split(';');
            var pick = PickCombination(paths.Length, Mathf.Min(outer.MapsPerStage, PanelCount), stageIndex);
            _prefabMode = true;
            _panelCount = pick.Length;
            for(int i = 0; i < pick.Length; ++i)
            {
                var prefab = Resources.Load<GameObject>(paths[pick[i]]);
                Log.Assert(prefab != null, $"[StageMapVisual] 맵 프리팹이 없다: {paths[pick[i]]}");
                _prefabArray[i] = prefab;
                _panelSpriteArray[i] = prefab.transform.Find("Floor").GetComponent<SpriteRenderer>().sprite;
            }
        }

        private static int[] PickCombination(int total, int count, int index)
        {
            count = Mathf.Min(count, total);
            var pick = new int[count];
            for(int i = 0; i < count; ++i)
            {
                pick[i] = i;
            }
            var combinations = 1;
            for(int i = 0; i < count; ++i)
            {
                combinations = combinations * (total - i) / (i + 1);
            }
            for(int step = index % combinations; step > 0; --step)
            {
                var k = count - 1;
                while (k >= 0 && pick[k] == total - count + k)
                {
                    --k;
                }
                ++pick[k];
                for(int j = k + 1; j < count; ++j)
                {
                    pick[j] = pick[j - 1] + 1;
                }
            }
            return pick;
        }

        private int PanelAbove(int panel)
        {
            return (panel + 1) % _panelCount;
        }

        private float Height(Sprite sprite)
        {
            return _panelWidth * sprite.rect.height / sprite.rect.width;
        }

        private float Band(Sprite sprite)
        {
            return Height(sprite) * _data.PanelOverlap;
        }

        private float PanelWidth()
        {
            return CombatContext.VisibleWidth * _data.MapViewScale;
        }

        private static void PlaceScreen(SpriteRenderer layer, float left, float top, float width, float height)
        {
            if (layer.gameObject.activeSelf == false)
            {
                return;
            }
            layer.transform.localPosition = CombatWorldSpace.ToWorld(left + width * 0.5f, top + height * 0.5f);
            layer.transform.localScale = new Vector3(
                CombatWorldSpace.ToWorldLength(width), CombatWorldSpace.ToWorldLength(height), 1f);
        }
    }
}
