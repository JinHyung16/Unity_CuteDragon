using Game.Combat;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public enum SkillEffectShapeType
    {
        LittleFlame,
        ScorchingBreath,
        FreezingBreath,
        GazeBeam,
        ChainLightning,
        Thunderstrike,
        TidalWave,
        ChaseCrescent,
        SharpClaws,
        BabyDragon,
        BladeTornado,
        OrbitingPearl,
        DragonRoar,
        ScaleThrow,
        DragonScales,
        Ascension,
        Pillar,
        Aura,
        Fall,
        Bite,
        Drain,
        Clone,
    }

    public sealed class SkillEffectVisual : MonoBehaviour
    {
        [global::System.Serializable]
        private class BeamLayer
        {
            [Tooltip("겹을 얹을 바탕 선 (_lines 의 번호)")]
            [SerializeField] private int _source;

            [SerializeField] private LineRenderer _line;

            [Tooltip("바탕 선 두께에 곱하는 값")]
            [SerializeField] private float _width;

            [Tooltip("켜면 스킬 색 대신 흰색으로 그린다 (광선 심)")]
            [SerializeField] private bool _white;

            [Tooltip("바탕 선에 더하는 정렬 순서. 심은 위(+1), 바깥 번짐은 아래(-1)")]
            [SerializeField] private int _orderOffset;

            public void Sync(LineRenderer[] sources, Vector3[] buffer)
            {
                var source = _source < sources.Length ? sources[_source] : null;
                if (source == null || source.enabled == false)
                {
                    Hide();
                    return;
                }
                var count = source.GetPositions(buffer);
                _line.enabled = true;
                _line.positionCount = count;
                _line.SetPositions(buffer);
                _line.widthMultiplier = source.widthMultiplier * _width;
                var color = _white ? new Color(1f, 1f, 1f, source.startColor.a) : source.startColor;
                _line.startColor = color;
                _line.endColor = color;
            }

            public void Hide()
            {
                if (_line.enabled)
                {
                    _line.enabled = false;
                }
            }

            public void SetOrder(int order)
            {
                CombatRenderer.SetSorting(_line, order + _orderOffset);
            }
        }

        [global::System.Serializable]
        private class ShellLayer
        {
            [SerializeField] private SpriteRenderer _sprite;

            [Tooltip("연출 지름에 곱하는 그림 지름")]
            [SerializeField] private float _span;

            [Tooltip("그림 불투명도")]
            [Range(0f, 1f)]
            [SerializeField] private float _alpha;

            [Tooltip("켜면 스킬 색 대신 흰색으로 그린다")]
            [SerializeField] private bool _white;

            [Tooltip("켜면 스킬 색 대신 아래 색으로 그린다. 화면을 어둡게 덮는 판에 쓴다")]
            [SerializeField] private bool _useOwnColor;

            [SerializeField] private Color _ownColor = Color.black;

            [Tooltip("연출 바탕 정렬에 더하는 값")]
            [SerializeField] private int _orderOffset;

            public void Show(float radius, float fade, Color tint)
            {
                var t = _sprite.transform;
                var k = radius * 2f * _span / (_sprite.sprite.bounds.size.x * t.parent.lossyScale.x);
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
                t.localScale = new Vector3(k, k, 1f);
                var color = _useOwnColor ? _ownColor : _white ? Color.white : tint;
                color.a = _alpha * fade;
                _sprite.color = color;
                _sprite.enabled = true;
            }

            public void Hide()
            {
                if (_sprite.enabled)
                {
                    _sprite.enabled = false;
                }
            }

            public void SetOrder(int order)
            {
                CombatRenderer.SetSorting(_sprite, order + _orderOffset);
            }
        }

        [global::System.Serializable]
        private class SummonLayer
        {
            [SerializeField] private SpriteRenderer _sprite;

            [Tooltip("0 이면 늘, 1 이면 따라다니는 연출일 때만, 2 이면 한 번 터지는 연출일 때만 그린다")]
            [SerializeField] private int _when;

            [Tooltip("켜면 처음 놓인 자리에 붙어 있다 (투사체를 따라가지 않는다)")]
            [SerializeField] private bool _pinned;

            [Tooltip("켜면 연출 방향으로 돌리지 않고 화면 위쪽을 향한다")]
            [SerializeField] private bool _upright;

            [Tooltip("연출 기준 지름에 곱하는 그림 지름")]
            [SerializeField] private float _span = 1f;

            [Tooltip("앞쪽으로 내미는 거리 (기준 지름 대비)")]
            [SerializeField] private float _lift;

            [Tooltip("나타나는 동안 시작하는 앞쪽 거리 (기준 지름 대비). 끝은 Lift")]
            [SerializeField] private float _liftFrom;

            [SerializeField] private float _scaleFrom = 1f;

            [SerializeField] private float _scaleTo = 1f;

            [Tooltip("사라지는 동안 끝나는 크기")]
            [SerializeField] private float _scaleEnd = 1f;

            [Tooltip("보이기 시작하는 초")]
            [SerializeField] private float _inFrom;

            [Tooltip("다 나타난 초")]
            [SerializeField] private float _inTo = 0.1f;

            [Tooltip("옅어지기 시작하는 초")]
            [SerializeField] private float _outFrom = 0.4f;

            [Tooltip("다 사라진 초")]
            [SerializeField] private float _outTo = 0.6f;

            [Range(0f, 1f)]
            [SerializeField] private float _alpha = 1f;

            [Tooltip("켜면 스킬 색 대신 흰색으로 그린다")]
            [SerializeField] private bool _white;

            [Tooltip("스킬 색을 흰색 쪽으로 이만큼 밝힌다. 어두운 색 몸이 바닥에 묻히지 않게 한다")]
            [Range(0f, 1f)]
            [SerializeField] private float _lighten;

            [Tooltip("켜면 스킬 색 대신 아래 색으로 그린다 (데이터 틴트가 흰색인 그림)")]
            [SerializeField] private bool _useOwnColor;

            [SerializeField] private Color _ownColor = Color.white;

            [Tooltip("그림을 더 돌리는 각도")]
            [SerializeField] private float _turn;

            [SerializeField] private int _orderOffset;

            [Tooltip("비우지 않으면 보이기 시작한 때부터 이 그림들을 차례로 한 번 재생한다 (마지막 그림에서 멈춘다)")]
            [SerializeField] private Sprite[] _frames;

            [Tooltip("그림 한 장이 머무는 초")]
            [SerializeField] private float _frameSeconds = 0.075f;

            private bool _hasPin;

            private Vector3 _pin;

            public void Show(float age, bool timed, float baseSize, Color tint, Quaternion rotation, Vector3 center, Transform space,
                Transform self)
            {
                if ((_when == 1 && timed) || (_when == 2 && timed == false) || age < _inFrom || age >= _outTo)
                {
                    Hide();
                    return;
                }
                var grow = Mathf.Clamp01((age - _inFrom) / Mathf.Max(0.001f, _inTo - _inFrom));
                var ease = 1f - (1f - grow) * (1f - grow);
                var scale = Mathf.Lerp(_scaleFrom, _scaleTo, ease);
                var lift = Mathf.Lerp(_liftFrom, _lift, ease);
                var alpha = _alpha * ease;
                if (age >= _outFrom)
                {
                    var gone = Mathf.Clamp01((age - _outFrom) / Mathf.Max(0.001f, _outTo - _outFrom));
                    scale = Mathf.Lerp(_scaleTo, _scaleEnd, gone);
                    alpha = _alpha * (1f - gone);
                }
                if (_frames != null && _frames.Length > 0)
                {
                    var frame = _frames[Mathf.Clamp((int)((age - _inFrom) / Mathf.Max(0.001f, _frameSeconds)), 0, _frames.Length - 1)];
                    if (_sprite.sprite != frame)
                    {
                        _sprite.sprite = frame;
                    }
                }
                var t = _sprite.transform;
                var offset = (_upright ? Quaternion.identity : rotation) * new Vector3(0f, lift * baseSize, 0f);
                if (_pinned)
                {
                    if (_hasPin == false)
                    {
                        _hasPin = true;
                        _pin = center;
                    }
                    t.position = space.TransformPoint(_pin + offset);
                }
                else
                {
                    t.position = space.TransformPoint(center + offset);
                }
                t.rotation = _upright ? Quaternion.Euler(0f, 0f, _turn) : rotation * Quaternion.Euler(0f, 0f, _turn);
                var k = baseSize * _span * scale / (_sprite.sprite.bounds.size.x * self.lossyScale.x);
                t.localScale = new Vector3(k, k, 1f);
                var color = _white ? Color.white : Color.Lerp(_useOwnColor ? _ownColor : tint, Color.white, _lighten);
                color.a = alpha;
                _sprite.color = color;
                _sprite.enabled = true;
            }

            public void Hide()
            {
                if (_sprite.enabled)
                {
                    _sprite.enabled = false;
                }
            }

            public void Reset()
            {
                _hasPin = false;
                Hide();
            }

            public void SetOrder(int order)
            {
                CombatRenderer.SetSorting(_sprite, order + _orderOffset);
            }
        }

        public const int MaxPoints = 24;

        private const int PathPoints = 64;

        private const float EmitInterval = 0.035f;

        private const float DrainSeconds = 0.85f;

        private const float FadeSeconds = 0.18f;

        private const float BodyFadeSeconds = 0.12f;

        private const int ArcSegments = 32;

        private const int BoltSegments = 17;

        private const int BendSegments = 24;

        private const int ImpactSparks = 4;

        private const float EyeGap = 0.12f;

        private const int ClawLines = 3;

        private const int ClawPoints = 7;

        private const float ClawDraw = 0.07f;

        private const int RoarRings = 3;

        private const float RoarRingGap = 0.45f;

        private const int RoarStreaks = 4;

        private const int WaveSpray = 3;


        private const int LightHitCap = 3;

        private const string TintPrefix = "Tint";

        private const string FlowPrefix = "TintFlow";

        private const float FlowEnd = 0.8f;


        [SerializeField] private SkillEffectShapeType _shape;


        [Tooltip("심 층(이름이 TintFlow 로 시작)이 사라지는 동안 흰색 다음에 차례로 넘어가는 색. 비우면 스킬 색 하나로 넘어간다. 불은 노랑, 주황")]
        [SerializeField, SearchableEnum(typeof(ColorType))] private string[] _flowArray;

        [Tooltip("심 층(이름이 TintFlow 로 시작)을 이 속성의 색 띠로 칠한다. 겹마다 띠 구간은 FxRampRange 가 정한다. None 이면 _flowArray 를 쓴다")]
        [SerializeField, SearchableEnum(typeof(ElementType))] private string _rampElement;

        [SerializeField] private ParticleSystem _body;

        [SerializeField] private ParticleSystem _accents;

        [SerializeField] private ParticleSystem _impact;


        [SerializeField] private LineRenderer[] _lineArray;

        [SerializeField] private TrailRenderer _trail;


        [Tooltip("선에 얹는 겹 (광선의 심 · 바깥 번짐)")]
        [SerializeField] private BeamLayer[] _beamLayerArray;

        [Tooltip("맞은 자리 폭발 시트의 크기 (월드 유닛). 맞은 자리 겹에 시트 재생이 꺼져 있으면 작은 불티 크기다")]
        [SerializeField] private float _impactSize;

        [Tooltip("투사체를 따라가는 몸통 플립북의 지름 (반지름 두 배 대비 배수). 0 이면 몸통을 깔지 않는다")]
        [SerializeField] private float _bodySpan;

        [SerializeField] private float _bodyRewindTurns;

        [Tooltip("켜면 몸통 한 장을 입에서 앞으로 닿는 길이만큼 세로로 늘여 깐다 (브레스). 몸통 겹은 Local 공간, Local 정렬이어야 한다")]
        [SerializeField] private bool _bodyFan;

        [Tooltip("몸 띠 앞에 얹는 머리 그림 (승천)")]
        [SerializeField] private SpriteRenderer _head;

        [Tooltip("머리 높이 (몸 띠 두께 대비 배수)")]
        [SerializeField] private float _headSpan;

        [Tooltip("번개 선 가운데가 옆으로 꺾이는 폭 (월드)")]
        [SerializeField] private float _jitter;

        [Tooltip("몸 띠로 그리는 머리 지난 길의 길이 (월드). 0 이면 판정 몸 길이를 그대로 그린다")]
        [SerializeField] private float _bodyLength;


        [Tooltip("연출 가운데에 깔리는 그림 겹 (용의 비늘 방어막의 막). 지름은 연출 반지름을 따른다")]
        [SerializeField] private ShellLayer[] _shellArray;


        [Tooltip("켜면 터지기 전 기다리는 동안에도 이 연출이 따라다니며 그려진다 (결재 도장의 예고 그림자와 내려오는 도장)")]
        [SerializeField] private bool _warns;

        [Tooltip("켜면 스킬이 나갈 때마다 발사 자리에 이 연출이 한 번 나타난다 (금화 세례의 주머니)")]
        [SerializeField] private bool _casts;

        [Tooltip("소환체 그림 겹 (앞발, 용 머리, 도장, 부채, 자국). 시간표대로 나타났다 사라진다")]
        [SerializeField] private SummonLayer[] _summonArray;

        [Tooltip("소환체 그림 기준 지름 (전투 픽셀). 0 이면 줄로 놓인 연출은 줄 길이, 아니면 반지름의 두 배를 쓴다")]
        [SerializeField] private float _summonBase;

        [Tooltip("손으로 짠 입자 겹. 연출이 켜져 있는 동안 저절로 뿜고, 꺼지면 뿜기만 멈춰 남은 입자가 마저 사라진다. 정렬은 그 겹에 적어 둔 값에 연출 바탕 값을 더한다")]
        [SerializeField] private ParticleSystem[] _layerArray;


        [Tooltip("맞은 자리에서 한 번 터지는 입자 겹. 첫 터뜨림 개수만큼 그 자리에 뿌린다")]
        [SerializeField] private ParticleSystem[] _hitBurstArray;


        [Tooltip("연출이 끝날 때 그 자리에서 한 번 터지는 입자 겹. 첫 터뜨림 개수만큼 뿌린다")]
        [SerializeField] private ParticleSystem[] _endBurstArray;

        [Tooltip("선 기본 두께 (월드 유닛)")]
        [SerializeField] private float _lineWidth;

        [Tooltip("한 번만 나오는 연출(번개 · 낙뢰)이 보이는 시간")]
        [SerializeField] private float _seconds;

        [Tooltip("전투가 길이를 안 넘길 때 쓰는 길이 (낙뢰가 떨어지는 높이, 월드 유닛)")]
        [SerializeField] private float _reach;

        [Tooltip("전투가 넘긴 반지름에 곱하는 값. 고리 · 물결 · 발톱 · 초승달의 크기가 이것을 따른다")]
        [SerializeField] private float _radiusScale;

        [Tooltip("물결 마루 높이 (월드 유닛). 낮을수록 곧은 띠가 된다")]
        [SerializeField] private float _waveHeight = 0.42f;

        [Tooltip("전투가 반지름을 안 넘길 때 쓰는 반지름 (용의 비늘 갑옷, 월드 유닛)")]
        [SerializeField] private float _radius;

        [Tooltip("히어로 가운데에서 나가는 연출을 바라보는 쪽으로 이만큼 앞당겨 그린다(월드 유닛). 입김 · 눈빛이 몸통을 덮지 않고 머리 앞에서 나가게 한다")]
        [SerializeField] private float _originLift;

        [Tooltip("눈빛 줄이 휘는 세기(초). 히어로가 줄을 가로질러 움직이는 빠르기(월드 유닛/초)에 곱한 거리만큼 줄 가운데가 뒤처진다. 두 끝은 눈과 적에 붙어 있고 판정은 곧은 줄 그대로다")]
        [SerializeField] private float _bendPerSpeed;

        [Tooltip("줄 가운데가 뒤처질 수 있는 가장 큰 거리. 줄 길이에 곱한다")]
        [SerializeField] private float _bendMax;

        [Tooltip("움직이는 동안 휨이 따라붙는 빠르기(1/초)")]
        [SerializeField] private float _bendFollow;

        [Tooltip("멈춘 뒤 줄이 곧게 펴지는 빠르기(1/초). 따라붙는 빠르기보다 작으면 천천히 펴진다")]
        [SerializeField] private float _bendRelax;

        [Tooltip("연출 전체의 불투명도. 받은 색의 알파에 곱한다. 히어로를 덮고 늘 켜져 있는 연출(용의 비늘 방어막)은 낮춰 히어로가 비쳐 보이게 한다")]
        [Range(0f, 1f)]
        [SerializeField] private float _opacity = 1f;

        [Tooltip("맞은 자리 겹(터짐 시트 · 타격 입자)의 정렬에 더하는 값. 사망 구름보다 위, 적 탄보다 아래로 올릴 때 쓴다")]
        [SerializeField] private int _hitLift;

        [Tooltip("맞은 자리 시트 지름을 맞은 개체 지름(반지름 두 배)에 곱한 값. 다른 맞은 자리 겹도 같은 비율로 커진다. 0 이면 _impactSize 고정")]
        [SerializeField] private float _impactSpan;

        [Tooltip("이어지는 선(광선)의 끝 점에 맞은 자리 시트를 띄우는 간격(초). 닿아 있는 동안 계속 뜬다. 0 이면 띄우지 않는다")]
        [SerializeField] private float _tipInterval;

        [Tooltip("물기: 이빨이 벌어진 거리 (시트 지름 대비 배수)")]
        [SerializeField] private float _biteGap;

        [Tooltip("물기: 이빨이 닫히는 시간(초). 시트는 닫힌 뒤부터 보인다")]
        [SerializeField] private float _biteClose;

        [Tooltip("물기: 이빨이 맞물린 채 머무는 시간(초). 이빨 겹의 속도 배율 곡선이 닫힘 비율에서 0 으로 떨어져야 한다")]
        [SerializeField] private float _biteHold;

        [Tooltip("흡혈 덩굴: 알갱이가 적에서 엘피스로 흐르는 빠르기 (월드 유닛/초)")]
        [SerializeField] private float _flowSpeed;

        [Tooltip("화면 위쪽에 한 장 까는 후경 그림 (핏빛 달). 같은 연출 여럿 가운데 첫 줄만 그린다")]
        [SerializeField] private SpriteRenderer _backdrop;

        [Tooltip("후경 그림 지름 (보이는 화면 폭 대비)")]
        [SerializeField] private float _backdropSpan;

        [Tooltip("후경 그림 가운데의 높이 (보이는 화면 위 끝에서 화면 높이 대비 거리)")]
        [SerializeField] private float _backdropDrop;

        [Tooltip("후경 그림 정렬. 연출 바탕 값에 더한다. 적보다 아래로 내린다")]
        [SerializeField] private int _backdropOrder;

        [Tooltip("후경 그림 불투명도")]
        [Range(0f, 1f)]
        [SerializeField] private float _backdropAlpha = 1f;

        [Tooltip("분신: 이 빠르기(월드 유닛/초)를 넘겨 움직일 때만 꼬리를 남긴다 (돌진)")]
        [SerializeField] private float _trailSpeed;

        [Tooltip("꼬리 정렬. 연출 바탕 값에 더한다. 몸 뒤로 끄는 꼬리는 적보다 아래로 내린다")]
        [SerializeField] private int _trailOrder;

        private Transform _space;

        private Color _tint;

        private Color _white;

        private Color _hot;

        private GradientColorKey[] _flowKeyArray;

        private Color _flowTint;

        private Vector3 _origin;

        private Quaternion _rotation;

        private float _angleZ;

        private float _radiusNow;

        private float _widthScale = 1f;

        private float _reachNow;

        private float _fade;

        private float _side;

        private int _slot;

        private Vector3 _lastOrigin;

        private bool _hasOrigin;

        private Vector3[] _pointArray = new Vector3[MaxPoints];

        private Vector3[] _layerBufferArray = new Vector3[64];

        private Vector3[] _boltPointArray = new Vector3[BoltSegments];


        private float[] _boltOffsetArray = new float[BoltSegments];

        private ParticleSystem.Particle[] _heldArray = new ParticleSystem.Particle[1];

        private bool _bodyPending;

        private int _pointCount;

        private float _bend;

        private Vector3[] _pathArray = new Vector3[PathPoints];

        private int _pathCount;

        private Vector3 _lastEye;

        private bool _hasEye;

        private float _tickDt;

        private int _lightHits;

        private float _age;

        private float _secondsNow;

        private float _emitTimer;

        private float _tipTimer;

        private float _drain;

        private bool _playing;

        private bool _draining;

        private bool _timed;

        private bool _trailPending;

        private Vector3 _spaceAt;

        private Vector3[] _trailPointArray;

        private int[] _layerOrderArray;

        private float[] _layerRateArray;

        private float[] _layerSpeedArray;

        private float[] _layerSizeArray;

        private int[] _burstOrderArray;

        private int[] _endOrderArray;

        public bool Idle => _playing == false && _draining == false;

        public bool Timed => _timed;

        public bool Warns => _warns;

        private bool WarnOnly => _warns && _timed == false;

        public bool Casts => _casts;

        public float DefaultReach => _reach;

        public void SetSortingBase(int order)
        {
            SetOrder(_body, order);
            SetOrder(_accents, order + 1);
            SetOrder(_impact, order + 2 + _hitLift);
            for(int i = 0; i < _lineArray.Length; ++i)
            {
                CombatRenderer.SetSorting(_lineArray[i], order + 1);
            }
            for(int i = 0; i < BeamLayerCount; ++i)
            {
                _beamLayerArray[i].SetOrder(order + 1);
            }
            if (_head != null)
            {
                CombatRenderer.SetSorting(_head, order + 2);
            }
            if (_backdrop != null)
            {
                CombatRenderer.SetSorting(_backdrop, order + _backdropOrder);
            }
            for(int i = 0; i < ShellCount; ++i)
            {
                _shellArray[i].SetOrder(order);
            }
            for(int i = 0; i < SummonCount; ++i)
            {
                _summonArray[i].SetOrder(order);
            }
            if (_trail != null)
            {
                CombatRenderer.SetSorting(_trail, order + _trailOrder);
            }
            CacheOrders();
            for(int i = 0; i < Length(_layerArray); ++i)
            {
                SetOrder(_layerArray[i], order + _layerOrderArray[i]);
            }
            for(int i = 0; i < Length(_hitBurstArray); ++i)
            {
                SetOrder(_hitBurstArray[i], order + _burstOrderArray[i] + _hitLift);
            }
            for(int i = 0; i < Length(_endBurstArray); ++i)
            {
                SetOrder(_endBurstArray[i], order + _endOrderArray[i]);
            }
        }

        public void Begin(Transform space, Color tint, bool timed)
        {
            Clear();
            _space = space;
            _spaceAt = space.position;
            _tint = new Color(tint.r, tint.g, tint.b, tint.a * _opacity);
            _timed = timed;
            _secondsNow = _seconds;
            _age = 0f;
            _emitTimer = 0f;
            _draining = false;
            _playing = true;
            _bend = 0f;
            _hasEye = false;
            _hasOrigin = false;
            _pathCount = 0;
            var reflow = PrepareFlow(tint);
            TintLayer(_body, tint, reflow);
            TintLayer(_accents, tint, reflow);
            TintLayer(_impact, tint, reflow);
            Bind(_body);
            Bind(_accents);
            Bind(_impact);
            for(int i = 0; i < Length(_layerArray) && WarnOnly == false; ++i)
            {
                TintLayer(_layerArray[i], tint, reflow);
                Bind(_layerArray[i]);
            }
            for(int i = 0; i < Length(_hitBurstArray); ++i)
            {
                TintLayer(_hitBurstArray[i], tint, reflow);
                Bind(_hitBurstArray[i]);
            }
            for(int i = 0; i < Length(_endBurstArray); ++i)
            {
                TintLayer(_endBurstArray[i], tint, reflow);
                Bind(_endBurstArray[i]);
            }
            _trailPending = _trail != null;
            if (_trail != null)
            {
                _trail.startColor = new Color(_tint.r, _tint.g, _tint.b, _trail.startColor.a);
                _trail.endColor = new Color(_tint.r, _tint.g, _tint.b, 0f);
            }
            for(int i = 0; i < SummonCount; ++i)
            {
                _summonArray[i].Reset();
            }
            _bodyPending = _bodySpan > 0f && timed == false;
            if (_shape == SkillEffectShapeType.ScaleThrow)
            {
                ScaleBurst();
            }
        }

        public void SetSeconds(float seconds)
        {
            _secondsNow = seconds;
        }

        public void SetRadius(float worldRadius)
        {
            _radiusNow = Mathf.Max(0.05f, worldRadius);
        }

        public void Place(Vector3 origin, float angle, float radius, float reach, float fade, int slot, float scale = 1f)
        {
            _side = slot % 2 == 0 ? -1f : 1f;
            _slot = slot;
            _origin = origin;
            _angleZ = CombatWorldSpace.ToRotationZ(angle + Mathf.PI * 0.5f);
            _rotation = Quaternion.Euler(0f, 0f, _angleZ);
            _origin += _rotation * new Vector3(0f, _originLift, 0f);
            _radiusNow = Mathf.Max(0.05f, (radius > 0f ? radius * _radiusScale : _radius) * scale);
            _widthScale = scale;
            _reachNow = reach > 0f ? Mathf.Max(0f, reach - _originLift) : _reach;
            _fade = Mathf.Clamp01(fade);
            if (_shape == SkillEffectShapeType.Pillar)
            {
                _reachNow *= _fade;
            }
            transform.localPosition = _origin;
            transform.localRotation = _rotation;
            if (_shape == SkillEffectShapeType.ScorchingBreath)
            {
                Swell();
            }
            if (_trailPending && _playing)
            {
                _trailPending = false;
                _trail.Clear();
                _trail.emitting = true;
            }
            if (_bodySpan > 0f && _playing && _timed == false)
            {
                HoldBody();
            }
        }

        public void SetPoints(Vector3[] points, int count)
        {
            _pointCount = Mathf.Min(count, MaxPoints);
            for(int i = 0; i < _pointCount; ++i)
            {
                _pointArray[i] = points[i];
            }
        }

        public void Hit(Vector3 at, bool light = false)
        {
            if (light == false)
            {
                Impact(at);
                EmitBursts(at);
                return;
            }
            if (++_lightHits > LightHitCap)
            {
                return;
            }
            EmitLight(at);
        }

        public void Stop(bool withImpact, bool silent = false)
        {
            if (_playing == false)
            {
                return;
            }
            _playing = false;
            _draining = true;
            _drain = DrainSeconds;
            HideLines();
            if (_bodySpan > 0f)
            {
                FadeBody();
            }
            if (_trail != null)
            {
                _trail.emitting = false;
            }
            for(int i = 0; i < Length(_layerArray); ++i)
            {
                _layerArray[i].Stop(false, _age > 0f ? ParticleSystemStopBehavior.StopEmitting : ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (withImpact)
            {
                Impact(_origin);
                EmitBursts(_origin);
            }
            if (_age > 0f && silent == false)
            {
                EmitAll(_endBurstArray, _origin);
            }
        }

        public void Release()
        {
            Clear();
            _playing = false;
            _draining = false;
        }

        public void Tick(float dt)
        {
            _lightHits = 0;
            FollowSpace();
            if (_draining)
            {
                _drain -= dt;
                if (_drain <= 0f)
                {
                    Release();
                }
                return;
            }
            if (_playing == false)
            {
                return;
            }
            _age += dt;
            _tickDt = dt;
            if (_timed)
            {
                if (_age >= _secondsNow)
                {
                    Stop(false);
                    return;
                }
                _fade = Mathf.Clamp01((_secondsNow - _age) / FadeSeconds);
            }

            if (_shape == SkillEffectShapeType.Clone)
            {
                Dash(dt);
            }
            HideLines();
            DrawGeometry();
            if (_shape != SkillEffectShapeType.Drain)
            {
                DrawBackdrop();
            }
            for(int i = 0; i < BeamLayerCount; ++i)
            {
                _beamLayerArray[i].Sync(_lineArray, _layerBufferArray);
            }
            _emitTimer += dt;
            if (_emitTimer >= EmitInterval)
            {
                _emitTimer = 0f;
                EmitVisuals();
            }
            EmitTip(dt);
        }

        private void EmitTip(float dt)
        {
            if (_tipInterval <= 0f)
            {
                return;
            }
            var tip = _pointCount > 1 ? _pointArray[_pointCount - 1] : P(0f, _reachNow);
            if (_impact.main.simulationSpace == ParticleSystemSimulationSpace.Local)
            {
                _impact.transform.position = World(tip);
                tip = Vector3.zero;
            }
            _tipTimer += dt;
            if (_tipTimer < _tipInterval)
            {
                return;
            }
            _tipTimer = 0f;
            Impact(tip);
            EmitBursts(_pointCount > 1 ? _pointArray[_pointCount - 1] : P(0f, _reachNow));
        }

        private void Clear()
        {
            Halt(_body);
            Halt(_accents);
            Halt(_impact);
            for(int i = 0; i < Length(_layerArray); ++i)
            {
                Halt(_layerArray[i]);
            }
            for(int i = 0; i < Length(_hitBurstArray); ++i)
            {
                Halt(_hitBurstArray[i]);
            }
            for(int i = 0; i < Length(_endBurstArray); ++i)
            {
                Halt(_endBurstArray[i]);
            }
            HideLines();
            if (_trail != null)
            {
                _trail.emitting = false;
                _trail.Clear();
            }
        }

        private bool PrepareFlow(Color tint)
        {
            _white = ColorHelper.Get(ColorType.SkillWhite);
            var stops = Length(_flowArray);
            _hot = stops > 0 ? ColorHelper.Get(EnumParser<ColorType>.Parse(_flowArray[0])) : _white;
            var count = Mathf.Max(1, stops) + 1;
            if (_flowKeyArray != null && _flowKeyArray.Length == count && _flowTint == tint)
            {
                return false;
            }
            _flowTint = tint;
            _flowKeyArray = new GradientColorKey[count];
            _flowKeyArray[0] = new GradientColorKey(_white, 0f);
            for(int i = 1; i < count; ++i)
            {
                var color = stops > 0 ? ColorHelper.Get(EnumParser<ColorType>.Parse(_flowArray[i - 1])) : new Color(tint.r, tint.g, tint.b, 1f);
                _flowKeyArray[i] = new GradientColorKey(color, FlowEnd * i / (count - 1));
            }
            return true;
        }

        private static int Length(string[] colors)
        {
            return colors != null ? colors.Length : 0;
        }

        private static bool IsFlow(ParticleSystem system)
        {
            return system.name.StartsWith(FlowPrefix, global::System.StringComparison.Ordinal);
        }

        private void TintLayer(ParticleSystem system, Color tint, bool reflow)
        {
            if (system.name.StartsWith(TintPrefix, global::System.StringComparison.Ordinal) == false)
            {
                return;
            }
            var main = system.main;
            if (IsFlow(system) == false)
            {
                main.startColor = new Color(tint.r, tint.g, tint.b, 1f);
                return;
            }
            main.startColor = Color.white;
            if (reflow == false)
            {
                return;
            }
            var over = system.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(RampKeys(system), over.color.gradient != null ? over.color.gradient.alphaKeys : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            over.enabled = true;
            over.color = gradient;
        }

        private GradientColorKey[] RampKeys(ParticleSystem system)
        {
            var element = EnumParser<ElementType>.Parse(_rampElement);
            if (element == ElementType.None)
            {
                return _flowKeyArray;
            }
            var range = system.GetComponent<FxRampRange>();
            return range != null ? FxRamps.Keys(element, range.From, range.To) : FxRamps.Keys(element, 0f, 1f);
        }

        private void EmitLight(Vector3 at)
        {
            CacheOrders();
            for(int i = 0; i < Length(_hitBurstArray); ++i)
            {
                if (_burstOrderArray[i] < 0)
                {
                    continue;
                }
                var system = _hitBurstArray[i];
                var emission = system.emission;
                var count = emission.burstCount > 0 ? (int)emission.GetBurst(0).count.constant : 8;
                system.Emit(new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true }, Mathf.Max(1, count / 2));
            }
        }

        private void EmitBursts(Vector3 at)
        {
            EmitAll(_hitBurstArray, at, HitScale);
        }

        private float HitScale => _impactSpan > 0f && _impactSize > 0f ? _radiusNow * 2f * _impactSpan / _impactSize : 1f;

        private static void EmitAll(ParticleSystem[] systems, Vector3 at, float scale = 1f)
        {
            for(int i = 0; i < Length(systems); ++i)
            {
                var system = systems[i];
                var emission = system.emission;
                var count = emission.burstCount > 0 ? (int)emission.GetBurst(0).count.constant : 8;
                var e = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true };
                if (scale != 1f)
                {
                    var size = system.main.startSize;
                    e.startSize = (size.mode == ParticleSystemCurveMode.TwoConstants ? Rand(size.constantMin, size.constantMax) : size.constant) * scale;
                }
                system.Emit(e, count);
            }
        }

        private void CacheOrders()
        {
            if (_layerOrderArray != null)
            {
                return;
            }
            _layerOrderArray = new int[Length(_layerArray)];
            _layerRateArray = new float[_layerOrderArray.Length];
            _layerSpeedArray = new float[_layerOrderArray.Length];
            _layerSizeArray = new float[_layerOrderArray.Length];
            for(int i = 0; i < _layerOrderArray.Length; ++i)
            {
                _layerOrderArray[i] = _layerArray[i].GetComponent<ParticleSystemRenderer>().sortingOrder;
                _layerRateArray[i] = _layerArray[i].emission.rateOverTimeMultiplier;
                _layerSpeedArray[i] = _layerArray[i].main.startSpeedMultiplier;
                _layerSizeArray[i] = _layerArray[i].main.startSizeMultiplier;
            }
            _burstOrderArray = new int[Length(_hitBurstArray)];
            for(int i = 0; i < _burstOrderArray.Length; ++i)
            {
                _burstOrderArray[i] = _hitBurstArray[i].GetComponent<ParticleSystemRenderer>().sortingOrder;
            }
            _endOrderArray = new int[Length(_endBurstArray)];
            for(int i = 0; i < _endOrderArray.Length; ++i)
            {
                _endOrderArray[i] = _endBurstArray[i].GetComponent<ParticleSystemRenderer>().sortingOrder;
            }
        }

        private void Swell()
        {
            CacheOrders();
            var span = _reach > 0f ? _reachNow / _reach : 1f;
            for(int i = 0; i < _layerOrderArray.Length; ++i)
            {
                var emission = _layerArray[i].emission;
                emission.rateOverTimeMultiplier = _layerRateArray[i] * _fade;
                var main = _layerArray[i].main;
                main.startSpeedMultiplier = _layerSpeedArray[i] * _fade * span * BreathSpeedBoost;
                main.startSizeMultiplier = _layerSizeArray[i] * span;
            }
        }

        private static int Length(ParticleSystem[] systems)
        {
            return systems != null ? systems.Length : 0;
        }

        private void Bind(ParticleSystem system)
        {
            var main = system.main;
            main.customSimulationSpace = _space;
            system.Play(false);
        }

        private void FollowSpace()
        {
            var shift = _space.position - _spaceAt;
            _spaceAt = _space.position;
            if (_trail == null || shift == Vector3.zero || _trail.positionCount == 0)
            {
                return;
            }
            if (_trailPointArray == null || _trailPointArray.Length < _trail.positionCount)
            {
                _trailPointArray = new Vector3[_trail.positionCount * 2];
            }
            var count = _trail.GetPositions(_trailPointArray);
            for(int i = 0; i < count; ++i)
            {
                _trailPointArray[i] += shift;
            }
            _trail.SetPositions(_trailPointArray);
        }

        private static void Halt(ParticleSystem system)
        {
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private static void SetOrder(ParticleSystem system, int order)
        {
            CombatRenderer.SetSorting(system.GetComponent<ParticleSystemRenderer>(), order);
        }

        private int BeamLayerCount => _beamLayerArray != null ? _beamLayerArray.Length : 0;

        private int ShellCount => _shellArray != null ? _shellArray.Length : 0;

        private int SummonCount => _summonArray != null ? _summonArray.Length : 0;

        private void HideLines()
        {
            for(int i = 0; i < _lineArray.Length; ++i)
            {
                if (_lineArray[i].enabled)
                {
                    _lineArray[i].enabled = false;
                }
            }
            for(int i = 0; i < BeamLayerCount; ++i)
            {
                _beamLayerArray[i].Hide();
            }
            if (_head != null && _head.enabled)
            {
                _head.enabled = false;
            }
            if (_backdrop != null && _backdrop.enabled)
            {
                _backdrop.enabled = false;
            }
            for(int i = 0; i < ShellCount; ++i)
            {
                _shellArray[i].Hide();
            }
            for(int i = 0; i < SummonCount; ++i)
            {
                _summonArray[i].Hide();
            }
        }

        private void HoldBody()
        {
            var size = _radiusNow * 2f * _bodySpan;
            var length = _reachNow * _fade;
            var at = _bodyFan ? new Vector3(0f, length * 0.5f, 0f) : Vector3.zero;
            if (_bodyPending)
            {
                _bodyPending = false;
                var e = new ParticleSystem.EmitParams
                {
                    position = at,
                    velocity = Vector3.zero,
                    startLifetime = _body.main.startLifetime.constant,
                    startColor = _body.main.startColor.color,
                };
                if (_bodyFan)
                {
                    e.startSize3D = new Vector3(size * _fade, length, 1f);
                }
                else
                {
                    e.startSize = size;
                }
                _body.Emit(e, 1);
                return;
            }
            if (_body.GetParticles(_heldArray) == 0)
            {
                return;
            }
            if (_bodyFan)
            {
                _heldArray[0].startSize3D = new Vector3(size * _fade, length, 1f);
                _heldArray[0].position = at;
            }
            else if (_bodyRewindTurns != 0f)
            {
                _heldArray[0].startSize = size * _fade;
                _heldArray[0].rotation = (1f - _fade) * _bodyRewindTurns * 360f;
            }
            else
            {
                _heldArray[0].startSize = size;
            }
            _body.SetParticles(_heldArray, 1);
        }

        private void FadeBody()
        {
            if (_body.GetParticles(_heldArray) == 0)
            {
                return;
            }
            _heldArray[0].startLifetime = BodyFadeSeconds;
            _heldArray[0].remainingLifetime = BodyFadeSeconds;
            _body.SetParticles(_heldArray, 1);
        }

        private Vector3 P(float x, float y)
        {
            return _origin + _rotation * new Vector3(x, y, 0f);
        }

        private Vector3 V(float x, float y)
        {
            return _rotation * new Vector3(x, y, 0f);
        }

        private Vector3 World(Vector3 local)
        {
            return _space.TransformPoint(local);
        }

        private static float Rand(float min, float max)
        {
            return Random.Range(min, max);
        }

        private void Particle(ParticleSystem system, Vector3 position, Vector3 velocity, float size, float life, Color color,
            float rotation = 0f)
        {
            var e = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = life,
                startColor = IsFlow(system) ? new Color(1f, 1f, 1f, color.a) : color,
                rotation = rotation - _angleZ,
            };
            system.Emit(e, 1);
        }

        private void Dot(ParticleSystem system, float x, float y, float vx, float vy, float size, float life, Color color,
            float rotation = 0f)
        {
            Particle(system, P(x, y), V(vx, vy), size, life, color, rotation);
        }

        private void Impact(Vector3 at)
        {
            if (_shape == SkillEffectShapeType.Bite)
            {
                Bite(at);
                return;
            }
            if (_impact.textureSheetAnimation.enabled)
            {
                Particle(_impact, at, Vector3.zero, _impactSize * HitScale, _impact.main.startLifetime.constant, ImpactColor, Rand(0f, 360f));
                return;
            }
            for(int i = 0; i < ImpactSparks; ++i)
            {
                var a = (i + Rand(0f, 0.6f)) * Mathf.PI * 2f / ImpactSparks;
                Particle(_impact, at, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Rand(1.5f, 2.5f),
                    _impactSize * Rand(0.7f, 1f), Rand(0.12f, 0.2f), _tint);
            }
        }

        private Color ImpactColor => _impact.name.StartsWith(TintPrefix, global::System.StringComparison.Ordinal)
            ? new Color(_tint.r, _tint.g, _tint.b, 1f)
            : Color.white;

        private void Bite(Vector3 at)
        {
            var size = _impactSize * HitScale;
            var gap = size * _biteGap;
            var close = Mathf.Max(0.01f, _biteClose);
            var speed = gap / close;
            var life = close + _biteHold;
            Particle(_accents, at + Vector3.up * gap, Vector3.down * speed, size, life, _tint, _angleZ);
            Particle(_accents, at + Vector3.down * gap, Vector3.up * speed, size, life, _tint, _angleZ + 180f);
            Particle(_impact, at, Vector3.zero, size, _impact.main.startLifetime.constant, ImpactColor, _angleZ);
        }

        private void Sizzle(Vector3 at, int count, float size)
        {
            for(int i = 0; i < count; ++i)
            {
                var a = Rand(0f, Mathf.PI * 2f);
                Particle(_accents, at, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Rand(0.8f, 2f),
                    size * Rand(0.5f, 1f), Rand(0.1f, 0.22f), _tint);
            }
        }

        private void ScaleBurst()
        {
            for(int i = 0; i < 12; ++i)
            {
                var a = i * Mathf.PI / 6f;
                Dot(_accents, 0f, 0f, Mathf.Cos(a) * 1.5f, Mathf.Sin(a) * 1.5f, 0.12f, 0.35f, Color.white);
            }
        }

        private void EmitVisuals()
        {
            switch (_shape)
            {
                case SkillEffectShapeType.ScorchingBreath:
                    if (Random.value < 0.3f)
                    {
                        var side = Rand(-1f, 1f);
                        Dot(_accents, side * _radiusNow * 0.8f, _reachNow * 0.75f, side * 0.5f, 1.4f, 0.055f, 0.2f, _hot);
                    }
                    break;
                case SkillEffectShapeType.FreezingBreath:
                    Dot(_body, Rand(-0.12f, 0.12f), Rand(0.1f, _reachNow), Rand(-0.4f, 0.4f), Rand(0.2f, 0.6f), Rand(0.05f, 0.1f), 0.3f, _tint,
                        Rand(0f, 360f));
                    break;
                case SkillEffectShapeType.GazeBeam:
                    if (_pointCount > 1)
                    {
                        Sizzle(_pointArray[1], 1, 0.15f);
                    }
                    break;
                case SkillEffectShapeType.ChainLightning:
                case SkillEffectShapeType.Thunderstrike:
                    if (_shape == SkillEffectShapeType.Thunderstrike && WarnOnly)
                    {
                        break;
                    }
                    for(int i = 1; i < _pointCount; ++i)
                    {
                        Sizzle(_pointArray[i], 2, 0.2f);
                    }
                    if (_shape == SkillEffectShapeType.Thunderstrike)
                    {
                        Sizzle(_origin, 2, 0.2f);
                    }
                    break;
                case SkillEffectShapeType.Fall:
                    Dot(_accents, Rand(-0.08f, 0.08f), _reachNow * (1f - FallProgress), Rand(-0.3f, 0.3f), Rand(0.5f, 1.5f),
                        Rand(0.1f, 0.18f), 0.3f, ColorHelper.Get(ColorType.SkillYellow));
                    break;
                case SkillEffectShapeType.Pillar:
                    Dot(_accents, Rand(-_radiusNow, _radiusNow) * 0.8f, Rand(0f, _reachNow), 0f, Rand(4f, 8f), Rand(0.08f, 0.16f), 0.25f, Color.white);
                    break;
                case SkillEffectShapeType.TidalWave:
                    for(int i = 0; i < WaveSpray; ++i)
                    {
                        var u = Rand(-0.95f, 0.95f);
                        var crest = _waveHeight * Mathf.Sqrt(1f - u * u);
                        Dot(_accents, u * _radiusNow, crest + 0.1f, u * Rand(0.3f, 1.2f), Rand(0.6f, 2.2f), Rand(0.14f, 0.26f), Rand(0.2f, 0.32f), Color.white);
                    }
                    break;
                case SkillEffectShapeType.DragonRoar:
                    for(int i = 0; i < RoarStreaks; ++i)
                    {
                        var a = Rand(0f, Mathf.PI * 2f);
                        var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                        Particle(_accents, _origin + dir * _radiusNow, dir * Rand(3f, 5f), Rand(0.22f, 0.36f), Rand(0.14f, 0.2f), _tint);
                    }
                    break;
                case SkillEffectShapeType.Drain:
                    DrainFlow();
                    break;
                case SkillEffectShapeType.Ascension:
                    if (_pointCount > 1)
                    {
                        var at = _pointArray[Random.Range(0, _pointCount)];
                        Particle(_accents, at, new Vector3(Rand(-0.4f, 0.4f), Rand(-0.4f, 0.4f), 0f), Rand(0.08f, 0.16f), Rand(0.25f, 0.45f), _tint);
                    }
                    break;
            }
        }

        private const float BreathSpeedBoost = 2.6f;

        private LineRenderer Line(int index, int count, float width)
        {
            var line = _lineArray[index];
            line.enabled = true;
            line.positionCount = count;
            line.startColor = _tint;
            line.endColor = _tint;
            line.widthMultiplier = width * _fade;
            return line;
        }

        private void Arc(int index, float centerX, float centerY, float rx, float ry, float from, float to, float rotation, float width)
        {
            var line = Line(index, ArcSegments, width);
            var turn = Quaternion.Euler(0f, 0f, rotation);
            for(int i = 0; i < ArcSegments; ++i)
            {
                var a = Mathf.Lerp(from, to, i / (float)(ArcSegments - 1));
                var q = turn * new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry, 0f);
                line.SetPosition(i, World(P(centerX + q.x, centerY + q.y)));
            }
        }

        private static float Hash(int seed)
        {
            var h = (uint)seed * 747796405u + 2891336453u;
            h = ((h >> (int)((h >> 28) + 4u)) ^ h) * 277803737u;
            h = (h >> 22) ^ h;
            return (h & 0xFFFFFF) / 16777215f;
        }

        private void BoltPath(Vector3 from, Vector3 to, int seed, float jag, int count, Vector3[] output)
        {
            var d = to - from;
            var length = d.magnitude;
            var normal = length > 0f ? new Vector3(-d.y, d.x, 0f) / length : Vector3.zero;
            var last = count - 1;
            _boltOffsetArray[0] = 0f;
            _boltOffsetArray[last] = 0f;
            var amp = jag;
            for(int step = last; step > 1; step /= 2)
            {
                var half = step / 2;
                for(int i = half; i < last; i += step)
                {
                    _boltOffsetArray[i] = (_boltOffsetArray[i - half] + _boltOffsetArray[i + half]) * 0.5f + (Hash(seed + i * 13 + step * 101) * 2f - 1f) * amp;
                }
                amp *= 0.55f;
            }
            for(int i = 0; i < count; ++i)
            {
                output[i] = from + d * (i / (float)last) + normal * _boltOffsetArray[i];
            }
        }

        private void Bolt(int index, Vector3 from, Vector3 to)
        {
            var line = Line(index, BoltSegments, _lineWidth);
            var length = (to - from).magnitude;
            var seed = Mathf.FloorToInt(_age * 24f) * 7919 + index * 104729;
            BoltPath(from, to, seed, Mathf.Min(_jitter * 1.4f, length * 0.16f), BoltSegments, _boltPointArray);
            var n = 0;
            for(int i = 0; i < BoltSegments; ++i)
            {
                line.SetPosition(n++, World(_boltPointArray[i]));
            }
            for(; n < line.positionCount; ++n)
            {
                line.SetPosition(n, World(to));
            }
        }

        private void Bend(int index, Vector3 from, Vector3 to)
        {
            var d = to - from;
            var length = d.magnitude;
            var normal = length > 0f ? new Vector3(-d.y, d.x, 0f) / length : Vector3.zero;
            var speed = 0f;
            if (_hasEye && _tickDt > 0f)
            {
                speed = (from.x - _lastEye.x) / _tickDt;
            }
            _lastEye = from;
            _hasEye = true;

            var limit = _bendMax * length;
            var goal = Mathf.Clamp(-speed * normal.x * _bendPerSpeed, -limit, limit);
            var rate = Mathf.Abs(goal) > Mathf.Abs(_bend) ? _bendFollow : _bendRelax;
            _bend += (goal - _bend) * Mathf.Min(1f, rate * _tickDt);

            var control = (from + to) * 0.5f + normal * (_bend * 2f);
            var line = Line(index, BendSegments, _lineWidth);
            for(int i = 0; i < BendSegments; ++i)
            {
                var u = i / (float)(BendSegments - 1);
                var v = 1f - u;
                line.SetPosition(i, World(from * (v * v) + control * (2f * u * v) + to * (u * u)));
            }
        }

        private void DrawRift(float grow)
        {
            var from = _pointArray[0];
            var to = _pointArray[_pointCount - 1];
            var along = to - from;
            var normal = new Vector3(-along.y, along.x, 0f).normalized;
            var count = Mathf.Clamp(_slot, 1, _lineArray.Length);
            for(int i = 0; i < count; ++i)
            {
                var offset = count > 1 ? (i / (float)(count - 1) * 2f - 1f) * _radiusNow : 0f;
                var line = Line(i, ClawPoints, _lineWidth);
                for(int k = 0; k < ClawPoints; ++k)
                {
                    var u = k / (float)(ClawPoints - 1) * grow;
                    var bow = Mathf.Sin(Mathf.PI * u) * _radiusNow * 0.25f;
                    line.SetPosition(k, World(from + along * u + normal * (offset + bow)));
                }
            }
        }

        private void DrawClaws()
        {
            var reach = _radiusNow * 0.85f;
            var grow = Mathf.Clamp01(_age / ClawDraw);
            if (_pointCount >= 2)
            {
                DrawRift(grow);
                return;
            }
            var mirror = -_side;
            for(int i = 0; i < ClawLines && i < _lineArray.Length; ++i)
            {
                var shift = (i - 1) * _radiusNow * 0.3f;
                var line = Line(i, ClawPoints, _lineWidth);
                for(int k = 0; k < ClawPoints; ++k)
                {
                    var u = k / (float)(ClawPoints - 1) * grow;
                    var t = u * 2f - 1f;
                    var bow = Mathf.Sin(Mathf.PI * u) * _radiusNow * 0.14f;
                    var x = mirror * t * reach - bow * 0.707f;
                    var y = shift + t * reach + mirror * bow * 0.707f;
                    line.SetPosition(k, World(P(x, y)));
                }
            }
        }

        private void Straight(int index, Vector3 from, Vector3 to)
        {
            var line = Line(index, 2, _lineWidth);
            line.SetPosition(0, World(from));
            line.SetPosition(1, World(to));
        }

        private void DrawAscension()
        {
            var follow = _pointCount < 2;
            if (follow && _bodyLength <= 0f)
            {
                return;
            }
            var line = _lineArray[0];
            var texture = line.sharedMaterial.mainTexture;
            var width = _radiusNow * 2f;
            line.enabled = true;
            line.startColor = _tint;
            line.endColor = _tint;
            line.widthMultiplier = width * _fade;
            line.textureScale = new Vector2(texture.height / (width * texture.width), 1f);
            if (_bodyLength > 0f)
            {
                RecordPath(follow ? _origin : _pointArray[0]);
                line.positionCount = _pathCount;
                for(int i = 0; i < _pathCount; ++i)
                {
                    line.SetPosition(i, World(_pathArray[i]));
                }
            }
            else
            {
                line.positionCount = _pointCount;
                for(int i = 0; i < _pointCount; ++i)
                {
                    line.SetPosition(i, World(_pointArray[i]));
                }
            }
            if (follow && _pathCount < 2)
            {
                return;
            }
            var head = World(follow ? _origin : _pointArray[0]);
            var facing = head - World(follow ? _pathArray[1] : _pointArray[1]);
            var t = _head.transform;
            t.position = head;
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg - 90f);
            var k = width * _headSpan * _fade / (_head.sprite.bounds.size.y * t.parent.lossyScale.y);
            t.localScale = new Vector3(k, k, 1f);
            _head.enabled = true;
        }

        private void RecordPath(Vector3 head)
        {
            var step = _bodyLength / (PathPoints - 1);
            if (_pathCount > 1 && (head - _pathArray[1]).sqrMagnitude < step * step)
            {
                _pathArray[0] = head;
                return;
            }
            var count = Mathf.Min(_pathCount + 1, PathPoints);
            for(int i = count - 1; i > 0; --i)
            {
                _pathArray[i] = _pathArray[i - 1];
            }
            _pathArray[0] = head;
            _pathCount = count;
        }

        private void DrawFall()
        {
            var t = _head.transform;
            t.position = World(P(0f, _reachNow * (1f - FallProgress)));
            t.rotation = Quaternion.Euler(0f, 0f, _angleZ + 180f);
            var k = _radiusNow * 2f * _headSpan / (_head.sprite.bounds.size.y * t.parent.lossyScale.y);
            t.localScale = new Vector3(k, k, 1f);
            _head.enabled = true;
        }

        private void DrawDrain()
        {
            if (_pointCount > 1)
            {
                var width = _lineWidth * _widthScale;
                var line = Line(0, 2, width);
                line.SetPosition(0, World(_pointArray[0]));
                line.SetPosition(1, World(_pointArray[1]));
                var texture = line.sharedMaterial.mainTexture;
                line.textureScale = new Vector2(texture.height / (width * texture.width), 1f);
            }
            DrawBackdrop();
        }

        private void DrainFlow()
        {
            if (_pointCount < 2 || _flowSpeed <= 0f)
            {
                return;
            }
            var path = _pointArray[0] - _pointArray[1];
            var length = path.magnitude;
            if (length < 0.01f)
            {
                return;
            }
            var along = path / length;
            var normal = new Vector3(-along.y, along.x, 0f);
            var speed = _flowSpeed * Rand(0.85f, 1.15f);
            Particle(_body, _pointArray[1] + normal * (Rand(-0.3f, 0.3f) * _lineWidth), along * speed, Rand(0.6f, 1f) * _lineWidth,
                length / speed, _tint, Rand(0f, 360f));
        }

        private void DrawBackdrop()
        {
            if (_backdrop == null || _slot != 0)
            {
                return;
            }
            var x = CombatWorldSpace.ToWorldLength(CombatWorldSpace.CameraX);
            var y = -CombatWorldSpace.ToWorldLength(CombatWorldSpace.CameraY - CombatContext.VisibleHeight * (0.5f - _backdropDrop));
            var t = _backdrop.transform;
            t.position = World(new Vector3(x, y, 0f));
            t.rotation = Quaternion.identity;
            var k = CombatWorldSpace.ToWorldLength(CombatContext.VisibleWidth) * _backdropSpan
                / (_backdrop.sprite.bounds.size.x * t.parent.lossyScale.x);
            t.localScale = new Vector3(k, k, 1f);
            _backdrop.color = OverlayAlpha.Apply(new Color(_tint.r, _tint.g, _tint.b, _tint.a * _fade * _backdropAlpha));
            _backdrop.enabled = true;
        }

        private void Dash(float dt)
        {
            if (_trail == null)
            {
                return;
            }
            var speed = _hasOrigin && dt > 0f ? (_origin - _lastOrigin).magnitude / dt : 0f;
            _lastOrigin = _origin;
            _hasOrigin = true;
            var dash = speed >= _trailSpeed;
            if (_trail.emitting != dash)
            {
                _trail.emitting = dash;
            }
        }

        private void ShowSummons()
        {
            if (SummonCount == 0)
            {
                return;
            }
            var baseSize = _summonBase > 0f ? CombatWorldSpace.ToWorldLength(_summonBase) : _radiusNow * 2f;
            var center = _origin;
            if (_pointCount >= 2)
            {
                baseSize = _summonBase > 0f ? CombatWorldSpace.ToWorldLength(_summonBase) : (_pointArray[0] - _pointArray[_pointCount - 1]).magnitude;
                center = (_pointArray[0] + _pointArray[_pointCount - 1]) * 0.5f;
            }
            for(int i = 0; i < SummonCount; ++i)
            {
                _summonArray[i].Show(_age, _timed, baseSize, _tint, _rotation, center, _space, transform);
            }
        }

        private void ShowShells()
        {
            for(int i = 0; i < ShellCount; ++i)
            {
                _shellArray[i].Show(_radiusNow, _fade, _tint);
            }
        }

        private float FallProgress => Mathf.Clamp01(_age / Mathf.Max(0.001f, _secondsNow));

        private void DrawGeometry()
        {
            ShowSummons();
            if (_lineArray.Length == 0 && ShellCount == 0 && _head == null)
            {
                return;
            }
            ShowShells();
            switch (_shape)
            {
                case SkillEffectShapeType.Ascension:
                    DrawAscension();
                    break;
                case SkillEffectShapeType.GazeBeam:
                    if (_pointCount > 1)
                    {
                        Bend(0, P(_side * EyeGap, 0f), _pointArray[1]);
                    }
                    break;
                case SkillEffectShapeType.FreezingBreath:
                    Straight(0, P(0f, 0f), P(0f, _reachNow));
                    break;
                case SkillEffectShapeType.ChainLightning:
                    for(int i = 0; i + 1 < _pointCount && i < _lineArray.Length; ++i)
                    {
                        Bolt(i, _pointArray[i], _pointArray[i + 1]);
                    }
                    break;
                case SkillEffectShapeType.Thunderstrike:
                    if (WarnOnly == false)
                    {
                        Bolt(0, _origin + Vector3.up * _reachNow, _origin);
                    }
                    break;
                case SkillEffectShapeType.TidalWave:
                {
                    Arc(0, 0f, 0f, _radiusNow, _waveHeight, 0.12f, Mathf.PI - 0.12f, 0f, _lineWidth * 0.7f);
                    Arc(1, 0f, -0.2f, _radiusNow, _waveHeight, 0.12f, Mathf.PI - 0.12f, 0f, _lineWidth * 1.45f);
                    var foam = new Color(_white.r, _white.g, _white.b, _tint.a);
                    _lineArray[0].startColor = foam;
                    _lineArray[0].endColor = foam;
                    break;
                }
                case SkillEffectShapeType.ChaseCrescent:
                    Arc(0, 0f, 0f, _radiusNow, _radiusNow * 0.55f, 0.1f, Mathf.PI - 0.1f, 0f, _lineWidth);
                    break;
                case SkillEffectShapeType.SharpClaws:
                    DrawClaws();
                    break;
                case SkillEffectShapeType.BladeTornado:
                    for(int i = 0; i < 3; ++i)
                    {
                        Arc(i, 0f, (i - 1) * _radiusNow * 0.3f, _radiusNow * (0.3f + i * 0.2f), _radiusNow * 0.18f,
                            _age * 6f + i, _age * 6f + i + Mathf.PI * 1.6f, 0f, _lineWidth);
                    }
                    break;
                case SkillEffectShapeType.DragonRoar:
                    for(int i = 0; i < RoarRings && i < _lineArray.Length; ++i)
                    {
                        var r = _radiusNow - i * RoarRingGap;
                        if (r > 0.03f)
                        {
                            Arc(i, 0f, 0f, r, r, 0f, Mathf.PI * 2f, 0f, _lineWidth * (1f - i * 0.28f));
                        }
                    }
                    if (_lineArray.Length > 1)
                    {
                        var rim = new Color(_white.r, _white.g, _white.b, _tint.a);
                        _lineArray[1].startColor = rim;
                        _lineArray[1].endColor = rim;
                    }
                    break;
                case SkillEffectShapeType.Fall:
                    DrawFall();
                    break;
                case SkillEffectShapeType.Drain:
                    DrawDrain();
                    break;
                case SkillEffectShapeType.Pillar:
                {
                    var line = Line(0, 2, _radiusNow * 2f);
                    line.SetPosition(0, World(P(0f, 0f)));
                    line.SetPosition(1, World(P(0f, _reachNow)));
                    break;
                }
            }
        }
    }
}
