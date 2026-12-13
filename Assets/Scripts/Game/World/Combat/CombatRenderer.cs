using Game.DataLoader;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using UnityEngine.Rendering;
using Game.Core;
using Game.Utility;

namespace Game.World
{
    public class CombatRenderer : MonoBehaviour
    {
        [SerializeField] private VerticalBackgroundVisual _verticalBackground;

        [SerializeField] private PlayerElpisVisual _playerElpis;

        [SerializeField] private DeployedVisual _deployed;

        [SerializeField] private BeamVisual _beams;

        [Tooltip("사단장 몸을 올려 금빛 외곽선을 뜨는 레이어")]
        [SerializeField] private LayerMask _divisionGlowLayer;

        [Tooltip("군단장 몸을 올려 금빛 외곽선을 뜨는 레이어")]
        [SerializeField] private LayerMask _legionGlowLayer;

        [Tooltip("보급 슬라임 몸을 올려 황금빛 외곽선을 뜨는 레이어")]
        [SerializeField] private LayerMask _supplyGlowLayer;

        private FxBurstLayer _deathClouds;

        private FxBurstLayer _touches;

        private int _hapticSerial = -1;

        private int _beamHapticSerial = -1;

        private int _shakeSerial = -1;

        private float _elpisShakeT;

        [SerializeField] private FieldTerrainVisual _fieldTerrain;

        [SerializeField] private Transform _enemyRoot;

        [SerializeField] private Transform _bulletRoot;

        [SerializeField] private Transform _skillEffectRoot;

        [SerializeField] private MeshFilter _hitBoxMesh;

        private const float WorldCameraDistance = 10f;

        private const float ViewScale = 1.1f;

        private const float SwipeSpriteWidthRatio = 256f / 231f;

        private const float SwipeSpriteHeightRatio = 0.5f;

        // 사거리가 짧으면 손톱이 몸에 묻힌다. 그림만 머리 위까지 키운다
        private const float SwipeMinDrawReach = 200f;

        // 손에서 앞으로 더 띄우는 거리
        private const float SwipeForwardOffset = 100f;

        private const float SwipeFadeFrom = 0.5f;

        private const int SortingStride = 4;

        private const int EnemySortingSlots = 8;

        private readonly Dictionary<string, VisualPool<EnemyVisual>> _enemyPoolDict = new Dictionary<string, VisualPool<EnemyVisual>>(32);

        private int _enemyCreated;

        private VisualPool<BulletVisual> _bulletPool;

        private Dictionary<int, EnemyVisual> _idEnemyVisualDict = new Dictionary<int, EnemyVisual>(128);

        private List<BulletVisual> _bulletVisualList = new List<BulletVisual>(256);

        private List<int> _staleEnemyList = new List<int>(32);

        private float _time;

        private int _bulletCursor;

        private int _bulletShown;

        private bool _ready;

        private Camera _worldCamera;

        private readonly HitBoxOverlay _hitBoxes = new HitBoxOverlay();

        private float _fitAspect;

        private Vector3 _cameraAnchor;

        private float _cameraSize;

        private float _baseCameraSize;

        private float _zoom = 1f;

        private bool _shakeApplied;

        private Vector3 _shakeOrigin;

        private Vector3 _shakeOffset;

        private HashSet<int> _aliveEnemyIdSet = new HashSet<int>();

        private WeaponProjectileLayer _weaponProjectiles;

        private ZoneLayer _zone;

        private WeaponProjectileLayer _flipbookFront;

        private WeaponProjectileLayer _flipbookGround;

        private readonly List<MethodRenderItem> _flipbookFrontList = new List<MethodRenderItem>(16);

        private readonly List<MethodRenderItem> _flipbookGroundList = new List<MethodRenderItem>(16);

        private ShieldLayer _shield;

        private SkillEffectLayer _skillEffects;

        private SkillEffectLayer _foeEffects;

        private SkillEffectLayer _groundEffects;

        private PickupLayer _pickups;

        private CombatWorldSetup _mainSetup;

        private string _boundMainCharacter;

        private BabyDragonLayer _babyDragons;

        private ShadowCloneLayer _clones;

        private BossGlowFold _divisionGlow;

        private BossGlowFold _legionGlow;

        private BossGlowFold _supplyGlow;


        private ScreenFxLayer _screenFx;

        private DivisionBossVisual _guardians;

        private TelegraphVisual _telegraphs;

        private DamageTextLayer _damageTexts;

        private ElpisShoutLayer _elpisShout;

        private WaveWarnLayer _waveWarn;
        private CorruptedCoreLayer _corruptedCore;
        private WhiteBurstLayer _whiteBurst;

        private ElpisCutinLayer _elpisCutin;

        private SquadLayer _squad;

        private PlayerHealthBarLayer _playerHealthBar;

        private List<MethodRenderItem> _renderItemList = new List<MethodRenderItem>(128);

        public const int SortingPlayer = 50;

        public const int SortingSpirit = SortingPlayer - SortingStride * 2;

        public const int SortingEnemy = 100;

        public const int SortingBullet = 200;

        private const int FoeSortingSlots = 8;

        private const int FoeSortingStride = 5;

        public const int SortingDangerSpot = 30;

        public const int SortingGroundEffect = 0;

        public const int SortingPlayerBullet = 170;

        public const int SortingWeaponProjectile = 175;

        public const int SortingSkillEffect = 166;

        public const int SortingFoeEffect = SortingBullet - 6;

        public const int SortingDeathCloud = SortingBullet - 10;

        public const int SortingPickup = 240;

        public const int SortingDivisionBossBeam = SortingEnemy - 3;

        public const int SortingDamageText = 290;

        public const int SortingElpisShout = 291;

        public const int SortingElpisCutin = SortingPlayer - 10;

        public const int SortingPlayerHealthBar = 280;

        public const int SortingGroundEffectFloor = -20;

        public const int SortingFrontFloor = 160;

        public static int LayerGround => SortingLayer.NameToID("Ground");

        public static int LayerVfxGround => SortingLayer.NameToID("VFX_Ground");

        public static int LayerUnit => SortingLayer.NameToID("Unit");

        public static int LayerVfxFront => SortingLayer.NameToID("VFX_Front");

        public static int LayerVfxTop => SortingLayer.NameToID("VFX_Top");

        public static int LayerWorldUi => SortingLayer.NameToID("WorldUI");

        public static int LayerOf(int order)
        {
            if (order < SortingGroundEffectFloor)
            {
                return LayerGround;
            }
            if (order < SortingSpirit - 2)
            {
                return LayerVfxGround;
            }
            if (order < SortingFrontFloor)
            {
                return LayerUnit;
            }
            return order < SortingPlayerHealthBar ? LayerVfxFront : LayerWorldUi;
        }

        public static void SetSorting(Renderer renderer, int order)
        {
            renderer.sortingLayerID = LayerOf(order);
            renderer.sortingOrder = order;
        }

        public static void SetSorting(SortingGroup group, int order)
        {
            group.sortingLayerID = LayerOf(order);
            group.sortingOrder = order;
        }

        public int WeaponProjectileCount => _weaponProjectiles != null ? _weaponProjectiles.ActiveCount : 0;

        public Vector3 ShakeOffset => _shakeOffset;

        public void Begin(CombatWorldSetup setup, Camera worldCamera)
        {
            gameObject.SetActive(true);
            _worldCamera = worldCamera;
            _fitAspect = 0f;
            AnchorWorldCamera();
            FitCamera();
            _time = 0f;
            ReleaseAll();

            _verticalBackground.Bind(setup.Stage);
            _mainSetup = setup;
            _boundMainCharacter = setup.PrefabPath;
            _playerElpis.Bind(setup.PrefabPath, setup.ShipSizeMultiplier);
            _playerElpis.SetBodyTint(setup.BodyTint);
            _babyDragons?.Bind(setup);
            _clones?.Bind(setup, _worldCamera);
        }

        private void AnchorWorldCamera()
        {
            if (_worldCamera == null)
            {
                return;
            }
            _cameraAnchor = transform.position + Vector3.back * WorldCameraDistance;
            if (_baseCameraSize <= 0f)
            {
                _baseCameraSize = _worldCamera.orthographicSize;
            }
            _cameraSize = _baseCameraSize * ViewScale;
            _worldCamera.orthographicSize = _cameraSize;
            _zoom = 1f;
            _worldCamera.transform.position = _cameraAnchor;
            _worldCamera.transform.rotation = transform.rotation;
        }

        private void FitCamera()
        {
            if (_worldCamera == null || Mathf.Approximately(_worldCamera.aspect, _fitAspect))
            {
                return;
            }
            _fitAspect = _worldCamera.aspect;
            CombatWorldSpace.FitToCamera(_worldCamera, ViewScale);
        }

        private void Zoom(float zoom, float focusX, float focusY)
        {
            if (_worldCamera == null || Mathf.Approximately(zoom, _zoom))
            {
                return;
            }
            _zoom = zoom;
            var focus = transform.TransformVector(CombatWorldSpace.ToWorld(focusX, focusY));
            _worldCamera.orthographicSize = _cameraSize / zoom;
            _worldCamera.transform.position = _cameraAnchor + focus * (1f - 1f / zoom);
        }

        public void End()
        {
            Zoom(1f, 0f, 0f);
            if (_worldCamera != null && _baseCameraSize > 0f)
            {
                _worldCamera.orthographicSize = _baseCameraSize;
            }
            _baseCameraSize = 0f;
            ReleaseAll();
            gameObject.SetActive(false);
        }

        public void Render(CombatContext context, float deltaTime)
        {
            var combatGlowStyleData = GameRoot.Instance.CombatGlowStyleDataContainer.Data;
            var combatHitStyleData = GameRoot.Instance.CombatHitStyleDataContainer.Data;
            if (_ready == false || context == null || context.PlayerState == null)
            {
                return;
            }
            _time += deltaTime;
            FitCamera();

            var player = context.PlayerState;

            if (context.Field.On)
            {
                CombatWorldSpace.SetCamera(context.Field.CamX, context.Field.CamY);
            }
            else
            {
                CombatWorldSpace.ResetCamera();
            }

            Zoom(context.Field.ArriveZoom, player.X, context.Field.IntroY1);

            _verticalBackground.Render(context, deltaTime);

            _fieldTerrain.Render(context, _time, combatGlowStyleData);

            _babyDragons?.Render(context, _time);
            _screenFx?.Render(context, deltaTime, combatHitStyleData);
            _deathClouds?.Render(context.Fx.DeathCloudList);
            _touches?.Render(context.Fx.TouchList);
            Vibrate(context);
            if (_mainSetup.PrefabPath != _boundMainCharacter)
            {
                _boundMainCharacter = _mainSetup.PrefabPath;
                _playerElpis.Bind(_mainSetup.PrefabPath, _mainSetup.ShipSizeMultiplier);
                _playerElpis.SetBodyTint(_mainSetup.BodyTint);
                _clones?.Bind(_mainSetup, _worldCamera);
            }
            var augment = context.Augment;
            _playerElpis.SetBlink(BlinkAlpha(context));
            var status = StatusTint(player, out var statusColor);
            _playerElpis.SetStatus(status, statusColor);
            _playerElpis.Render(player,
                (context.Over && player.Hp <= 0f) == false
                && (augment.Downed == false || augment.Falling || augment.Rising),
                augment.Falling == false, _time, player.BodyScale);
            _playerElpis.SetShake(ElpisShake(context, deltaTime));
            _clones?.Render(context, (context.Over && player.Hp <= 0f) == false && augment.Downed == false, _time);
            _squad?.Render(context, (context.Over && player.Hp <= 0f) == false && augment.Downed == false, _time);
            _guardians?.Render(context, _time);
            _telegraphs?.Render(context);
            _damageTexts?.Render(context);
            _elpisShout?.Render(context);
            _waveWarn?.Render(context);
            _corruptedCore?.Render(context);
            _whiteBurst?.Render(context);
            _elpisCutin?.Render(context);
            _playerHealthBar?.Render(context, deltaTime);

            _zone?.Render(context);
            _shield?.Render(context, deltaTime);
            RenderEnemies(context, deltaTime);
            _deployed.Render(context, _time);
            RenderBullets(context);
            RenderWeaponProjectiles(context, deltaTime);

            if (_pickups != null)
            {
                _pickups.Render(context, _time);
            }

            _beams.Render(context);
            _hitBoxes.Render(context, _hitBoxMesh);

            ApplyShake(context, deltaTime);
        }

        private float StatusTint(PlayerState player, out Color color)
        {
            var combatHitStyleData = GameRoot.Instance.CombatHitStyleDataContainer.Data;
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            if (player.BeamHurtT > 0f)
            {
                var motion = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
                color = ColorHelper.Get(ColorType.DamageTextElpis);
                var period = Mathf.Max(0.01f, motion.BeamHurtBlinkSeconds);
                return Mathf.Repeat(_time, period) < period * 0.5f ? motion.BeamHurtTint : 0f;
            }
            if (GameManager.Instance.ElpisMgr.Run.IsInvulnerable)
            {
                color = Color.white;
                return Mathf.Repeat(_time, combatHitStyleData.BlinkPeriod) < combatHitStyleData.BlinkPeriod * 0.5f ? 1f : 0f;
            }
            if (player.StunT > 0f || player.FaintT > 0f)
            {
                color = ColorHelper.Get(ColorType.SkillYellow);
                return combatEnemyStyleData.ShockTint;
            }
            if (player.BurnT > 0f)
            {
                color = ColorHelper.Get(ColorType.SkillOrange);
                var wave = 0.5f + 0.5f * Mathf.Sin(_time * Mathf.PI * 2f / Mathf.Max(0.01f, combatEnemyStyleData.BurnPulseSeconds));
                return Mathf.Lerp(combatEnemyStyleData.BurnTintMinimum, combatEnemyStyleData.BurnTintMax, wave);
            }
            if (player.PoisonT > 0f)
            {
                color = ColorHelper.Get(ColorType.SkillGreen);
                return combatEnemyStyleData.PoisonTint;
            }
            if (player.SlowT > 0f)
            {
                color = ColorHelper.Get(ColorType.FreezeBlue);
                return combatEnemyStyleData.ChillTint;
            }
            color = Color.white;
            return 0f;
        }

        private float BlinkAlpha(CombatContext context)
        {
            var combatHitStyleData = GameRoot.Instance.CombatHitStyleDataContainer.Data;
            if (context.Field.ReviveInvulnT <= 0f)
            {
                return 1f;
            }
            return Mathf.Repeat(_time, combatHitStyleData.BlinkPeriod) < combatHitStyleData.BlinkPeriod * 0.5f ? combatHitStyleData.BlinkAlpha : 1f;
        }

        private float ElpisShake(CombatContext context, float deltaTime)
        {
            var combatHitStyleData = GameRoot.Instance.CombatHitStyleDataContainer.Data;
            var serial = context.Fx.PlayerHitSerial;
            if (_shakeSerial < 0 || serial < _shakeSerial)
            {
                _shakeSerial = serial;
            }
            else if (serial != _shakeSerial)
            {
                _shakeSerial = serial;
                _elpisShakeT = combatHitStyleData.ShakeSeconds;
            }
            if (_elpisShakeT <= 0f || combatHitStyleData.ShakeSeconds <= 0f)
            {
                return 0f;
            }
            _elpisShakeT = Mathf.Max(0f, _elpisShakeT - deltaTime);
            var left = _elpisShakeT / combatHitStyleData.ShakeSeconds;
            var phase = (1f - left) * combatHitStyleData.ShakeCycles * Mathf.PI * 2f;
            return Mathf.Sin(phase) * combatHitStyleData.ShakeAmplitude * left;
        }

        private void Vibrate(CombatContext context)
        {
            var combatHitStyleData = GameRoot.Instance.CombatHitStyleDataContainer.Data;
            var serial = context.Fx.PlayerHitSerial;
            var beamSerial = context.Fx.BeamContactSerial;
            if (_hapticSerial < 0 || serial < _hapticSerial || _beamHapticSerial < 0 || beamSerial < _beamHapticSerial)
            {
                _hapticSerial = serial;
                _beamHapticSerial = beamSerial;
                return;
            }
            if (serial == _hapticSerial && beamSerial == _beamHapticSerial)
            {
                return;
            }
            _hapticSerial = serial;
            _beamHapticSerial = beamSerial;
            var strength = GameManager.Instance.SaveMgr.Data.Settings.VibrationStrength;
            if (strength > 0)
            {
                Haptics.Light(combatHitStyleData.VibrationMilliseconds, combatHitStyleData.VibrationAmplitude, strength);
            }
        }

        private void ApplyShake(CombatContext context, float deltaTime)
        {
            var requests = context.Fx.ShakeRequestList;
            for(int i = 0; i < requests.Count; ++i)
            {
                CombatFx.Shake(context, GameRoot.Instance.CombatShakeStyleEntryDataContainer.Amount(requests[i].Type, requests[i].Value));
            }
            requests.Clear();

            var shake = context.Fx.Shake;
            if (shake <= 0.01f)
            {
                if (_shakeApplied)
                {
                    _shakeApplied = false;
                    _shakeOffset = Vector3.zero;
                    transform.localPosition = _shakeOrigin;
                }
                return;
            }

            if (_shakeApplied == false)
            {
                _shakeApplied = true;
                _shakeOrigin = transform.localPosition;
            }

            var amp = CombatWorldSpace.ToWorldLength(shake);
            _shakeOffset = new Vector3(
                (Random.value - 0.5f) * amp,
                (Random.value - 0.5f) * amp,
                0f);
            transform.localPosition = _shakeOrigin + _shakeOffset;
        }

        private void Awake()
        {
            var combatDivisionBossStyleData = GameRoot.Instance.CombatDivisionBossStyleDataContainer.Data;
            var combatShotStyleData = GameRoot.Instance.CombatShotStyleDataContainer.Data;
            var combatGlowStyleData = GameRoot.Instance.CombatGlowStyleDataContainer.Data;
            var combatDeathCloudStyleData = GameRoot.Instance.CombatDeathCloudStyleDataContainer.Data;
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            var combatHealthBarStyleData = GameRoot.Instance.CombatHealthBarStyleDataContainer.Data;
            EnemyBodies.Set(combatEnemyStyleData.RadiusPerBodyWidth, combatEnemyStyleData.BossRadiusPerBodyWidth);
            var prewarmBullets = GameRoot.Instance.ConstantDataContainer.GetInt(ConstantType.RendererPrewarmBullets);
            _ready = CombatPrefabs.Enemy != null && CombatPrefabs.Bullet != null;

            _playerElpis.SetSortingBase(SortingPlayer);

            _enemyPoolDict.Clear();
            _enemyCreated = 0;

            _bulletPool = new VisualPool<BulletVisual>(_bulletRoot, CombatPrefabs.Bullet, prewarmBullets,
                (visual, _) => visual.SetSortingBase(SortingBullet));

            _zone = new ZoneLayer(_bulletRoot, SortingEnemy - 2);
            _flipbookFront = new WeaponProjectileLayer(_bulletRoot, SortingFoeEffect, combatShotStyleData, combatGlowStyleData);
            _flipbookGround = new WeaponProjectileLayer(_bulletRoot, SortingDangerSpot, combatShotStyleData, combatGlowStyleData);
            _shield = new ShieldLayer(_bulletRoot, SortingPlayer + 8);
            _weaponProjectiles = new WeaponProjectileLayer(_bulletRoot, SortingWeaponProjectile, combatShotStyleData, combatGlowStyleData);
            _skillEffects = new SkillEffectLayer(_skillEffectRoot, SortingSkillEffect, false);
            _foeEffects = new SkillEffectLayer(_skillEffectRoot, SortingFoeEffect, true);
            _groundEffects = new SkillEffectLayer(_skillEffectRoot, SortingGroundEffect, false, true);

            _pickups = new PickupLayer(_bulletRoot, SortingPickup, combatGlowStyleData);
            _babyDragons = new BabyDragonLayer(_playerElpis, _playerElpis.transform.parent, SortingPlayer - 2);
            _clones = new ShadowCloneLayer(_playerElpis, _playerElpis.transform.parent, SortingPlayer - 1);
            _squad = new SquadLayer(_playerElpis, _playerElpis.transform.parent, SortingPlayer - SortingStride);
            _screenFx = new ScreenFxLayer(_playerElpis.transform.parent, SortingPlayer + 40);
            _deathClouds = new FxBurstLayer(_playerElpis.transform.parent, SortingDeathCloud, "Fx/DeathCloud", combatDeathCloudStyleData.ScalePerRadius);
            _touches = new FxBurstLayer(_playerElpis.transform.parent, SortingDeathCloud, "Fx/TouchPaw", 1f);
            _guardians = new DivisionBossVisual(_bulletRoot, SortingDivisionBossBeam, combatDivisionBossStyleData);
            _telegraphs = new TelegraphVisual(_bulletRoot, combatDivisionBossStyleData, combatShotStyleData);
            _damageTexts = new DamageTextLayer(_bulletRoot, SortingDamageText);
            _elpisShout = new ElpisShoutLayer(_bulletRoot, SortingElpisShout);
            _waveWarn = new WaveWarnLayer(_bulletRoot, SortingElpisShout);
            _corruptedCore = new CorruptedCoreLayer(_bulletRoot, SortingBullet + 10);
            _whiteBurst = new WhiteBurstLayer(_bulletRoot, SortingBullet + 20);
            _elpisCutin = new ElpisCutinLayer(_bulletRoot, SortingElpisCutin);
            _playerHealthBar = new PlayerHealthBarLayer(_bulletRoot, SortingPlayerHealthBar, combatHealthBarStyleData);
        }

        private void ReleaseAll()
        {
            if (_weaponProjectiles != null)
            {
                _weaponProjectiles.Clear();
            }
            _skillEffects?.Clear();
            _flipbookFront?.Clear();
            _flipbookGround?.Clear();
            _foeEffects?.Clear();
            _groundEffects?.Clear();
            _babyDragons?.Clear();
            _clones?.Clear();
            _squad?.Clear();
            _divisionGlow?.Show(false, Color.clear, 0f);
            _legionGlow?.Show(false, Color.clear, 0f);
            _supplyGlow?.Show(false, Color.clear, 0f);
            _screenFx?.Clear();
            _deathClouds?.Clear();
            _touches?.Clear();
            _guardians?.Clear();
            _telegraphs?.Clear();
            _damageTexts?.Clear();
            _elpisShout?.Clear();
            _waveWarn?.Clear();
            _corruptedCore?.Clear();
            _whiteBurst?.Clear();
            _elpisCutin?.Clear();
            _playerHealthBar?.Clear();
            if (_pickups != null)
            {
                _pickups.Clear();
            }
            _renderItemList.Clear();

            foreach (var pair in _idEnemyVisualDict)
            {
                ReleaseEnemy(pair.Value);
            }
            _idEnemyVisualDict.Clear();
            foreach (var pair in _phantomDict)
            {
                ReleaseEnemy(pair.Value.Visual);
            }
            _phantomDict.Clear();

            for(int i = 0; i < _bulletVisualList.Count; ++i)
            {
                _bulletVisualList[i].gameObject.SetActive(false);
            }
            _bulletCursor = 0;
            _bulletShown = 0;

            _deployed.ReleaseAll();
            _beams.ReleaseAll();
            _fieldTerrain.ReleaseAll();

            if (_shakeApplied)
            {
                _shakeApplied = false;
                transform.localPosition = _shakeOrigin;
            }
        }

        #region 적

        private void RenderBossGlow()
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            var division = Color.clear;
            var legion = Color.clear;
            var supply = Color.clear;
            foreach (var pair in _idEnemyVisualDict)
            {
                var visual = pair.Value;
                if (visual.LegionGlowing)
                {
                    legion = visual.GlowColor;
                    visual.SetCharacterLayer(GlowFold(ref _legionGlow, _legionGlowLayer).Layer);
                }
                else if (visual.DivisionGlowing)
                {
                    division = visual.GlowColor;
                    visual.SetCharacterLayer(GlowFold(ref _divisionGlow, _divisionGlowLayer).Layer);
                }
                else if (visual.SupplyGlowing)
                {
                    supply = visual.GlowColor;
                    visual.SetCharacterLayer(GlowFold(ref _supplyGlow, _supplyGlowLayer).Layer);
                }
                else
                {
                    visual.SetCharacterLayer(visual.gameObject.layer);
                }
            }
            _divisionGlow?.Show(division.a > 0f, division, combatEnemyStyleData.DivisionGlowWidth);
            _legionGlow?.Show(legion.a > 0f, legion, combatEnemyStyleData.LegionGlowWidth);
            _supplyGlow?.Show(supply.a > 0f, supply, GameRoot.Instance.SupplySlimeConfigDataContainer.Data.GlowWidth);
        }

        private BossGlowFold GlowFold(ref BossGlowFold fold, LayerMask layer)
        {
            if (fold == null)
            {
                fold = Instantiate(CombatPrefabs.BossGlow);
                var index = 0;
                for(int mask = layer.value; mask > 1; mask >>= 1)
                {
                    index++;
                }
                fold.Attach(_worldCamera, SortingEnemy - 1, index);
            }
            return fold;
        }

        private EnemyVisual GetEnemy(string key)
        {
            if (_enemyPoolDict.TryGetValue(key, out var pool) == false)
            {
                pool = new VisualPool<EnemyVisual>(_enemyRoot, CombatPrefabs.Enemy, 0,
                    (visual, _) => visual.SetSortingBase(SortingEnemy + _enemyCreated++ % EnemySortingSlots * SortingStride));
                _enemyPoolDict.Add(key, pool);
            }
            var enemyVisual = pool.Get();
            enemyVisual.PoolKey = key;
            return enemyVisual;
        }

        private void ReleaseEnemy(EnemyVisual visual)
        {
            _enemyPoolDict[visual.PoolKey].Release(visual);
        }

        private void RenderEnemies(CombatContext context, float deltaTime)
        {
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var enemy = enemies[i];

                if (enemy.Dead && enemy.Dying == false)
                {
                    continue;
                }

                if (_idEnemyVisualDict.TryGetValue(enemy.Id, out var visual) == false)
                {
                    visual = GetEnemy(enemy.PrefabPath ?? string.Empty);
                    visual.Bind(enemy);
                    _idEnemyVisualDict.Add(enemy.Id, visual);
                }
                visual.Render(enemy, deltaTime);
                _aliveEnemyIdSet.Add(enemy.Id);
            }

            foreach (var pair in _idEnemyVisualDict)
            {
                if (_aliveEnemyIdSet.Contains(pair.Key) == false)
                {
                    _staleEnemyList.Add(pair.Key);
                }
            }
            for(int i = 0; i < _staleEnemyList.Count; ++i)
            {
                var id = _staleEnemyList[i];
                ReleaseEnemy(_idEnemyVisualDict[id]);
                _idEnemyVisualDict.Remove(id);
            }
            RenderBossGlow();
            _staleEnemyList.Clear();
            _aliveEnemyIdSet.Clear();
            RenderPhantoms(context, deltaTime);
        }

        private sealed class PhantomBody
        {
            public EnemyVisual Visual;

            public Enemy Proxy;
        }

        private readonly Dictionary<EnemyShot, PhantomBody> _phantomDict = new Dictionary<EnemyShot, PhantomBody>(4);

        private readonly HashSet<EnemyShot> _phantomAliveSet = new HashSet<EnemyShot>();

        private readonly List<EnemyShot> _phantomStaleList = new List<EnemyShot>(4);

        private void RenderPhantoms(CombatContext context, float deltaTime)
        {
            var dream = GameRoot.Instance.LegionBossPatternDataContainer.Of(LegionBossPatternType.FalseDream);
            var tint = Color.Lerp(Color.white, ColorHelper.Get(ColorType.Pink), dream.PhantomTintBlend);
            tint.a = dream.PhantomAlpha;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var boss = enemies[i];
                if (boss.LegionBoss == null || boss.Dead)
                {
                    continue;
                }
                var dreams = boss.LegionBoss.DreamList;
                for(int d = 0; d < dreams.Count; ++d)
                {
                    var shot = dreams[d];
                    if (shot.Removed)
                    {
                        continue;
                    }
                    if (_phantomDict.TryGetValue(shot, out var body) == false)
                    {
                        body = new PhantomBody { Proxy = new Enemy(), Visual = GetEnemy(boss.PrefabPath ?? string.Empty) };
                        CopyBody(boss, body.Proxy);
                        body.Visual.Bind(body.Proxy);
                        _phantomDict.Add(shot, body);
                    }
                    CopyBody(boss, body.Proxy);
                    body.Proxy.X = shot.X;
                    body.Proxy.Y = shot.Y;
                    body.Visual.Render(body.Proxy, deltaTime);
                    body.Visual.Ghost(tint);
                    _phantomAliveSet.Add(shot);
                }
            }
            foreach (var pair in _phantomDict)
            {
                if (_phantomAliveSet.Contains(pair.Key) == false)
                {
                    _phantomStaleList.Add(pair.Key);
                }
            }
            for(int i = 0; i < _phantomStaleList.Count; ++i)
            {
                ReleaseEnemy(_phantomDict[_phantomStaleList[i]].Visual);
                _phantomDict.Remove(_phantomStaleList[i]);
            }
            _phantomStaleList.Clear();
            _phantomAliveSet.Clear();
        }

        private static void CopyBody(Enemy boss, Enemy proxy)
        {
            proxy.PrefabPath = boss.PrefabPath;
            proxy.Type = boss.Type;
            proxy.Rank = boss.Rank;
            proxy.DragonColor = boss.DragonColor;
            proxy.R = boss.R;
            proxy.Facing = boss.Facing;
            proxy.ShotCount = boss.ShotCount;
            proxy.StrikeCount = boss.StrikeCount;
            proxy.Dead = false;
        }

        #endregion

        #region 탄환

        private void RenderBullets(CombatContext context)
        {
            var combatShotStyleData = GameRoot.Instance.CombatShotStyleDataContainer.Data;
            var combatGlowStyleData = GameRoot.Instance.CombatGlowStyleDataContainer.Data;
            _bulletCursor = 0;

            var projectiles = context.ProjectileList;
            for(int i = 0; i < projectiles.Count; ++i)
            {
                var p = projectiles[i];
                if (p.Removed)
                {
                    continue;
                }
                var bullet = NextBullet();
                bullet.SetSortingBase(SortingPlayerBullet);
                if (p.SpriteShot)
                {
                    bullet.RenderSpriteShot(p.X, p.Y, p.Vx, p.Vy, p.SpritePath, p.R, p.SpriteWidth, combatGlowStyleData, p.SpriteTint);
                    bullet.SetBodyAlpha(p.Alpha);
                    continue;
                }
                if (bullet.RenderBolt(p, combatShotStyleData))
                {
                    bullet.SetBodyAlpha(p.Alpha);
                    continue;
                }
                bullet.RenderProjectile(p.X, p.Y, p.Vx, p.Vy, p.R, combatGlowStyleData);
            }

            var shots = context.EnemyShotList;
            for(int i = 0; i < shots.Count; ++i)
            {
                var s = shots[i];
                if (s.Removed || s.Hidden)
                {
                    continue;
                }
                var foe = NextBullet();
                foe.SetSortingBase(SortingBullet + s.Serial % FoeSortingSlots * FoeSortingStride);
                foe.RenderFoeShot(s, _time, combatShotStyleData, combatGlowStyleData);
            }

            for(int i = _bulletCursor; i < _bulletShown; ++i)
            {
                _bulletVisualList[i].gameObject.SetActive(false);
            }
            _bulletShown = _bulletCursor;
        }

        private BulletVisual NextBullet()
        {
            if (_bulletCursor < _bulletVisualList.Count)
            {
                var existing = _bulletVisualList[_bulletCursor];
                if (_bulletCursor >= _bulletShown)
                {
                    existing.gameObject.SetActive(true);
                }
                _bulletCursor++;
                return existing;
            }

            var visual = _bulletPool.Get();
            _bulletVisualList.Add(visual);
            _bulletCursor++;
            return visual;
        }

        #endregion

        #region 발사 방식 개체

        private void CollectSwipes(CombatContext context)
        {
            var swipes = context.Fx.SwipeList;
            for(int i = 0; i < swipes.Count; ++i)
            {
                var swipe = swipes[i];
                var t = 1f - swipe.Life / swipe.Max;
                var turn = swipe.Sweep * (2f * t - 1f);
                var dir = -Mathf.PI * 0.5f + turn;
                var width = Mathf.Max(swipe.Reach, SwipeMinDrawReach) * 2f * SwipeSpriteWidthRatio;
                // 그림의 아래 가운데가 손이다
                var distance = width * SwipeSpriteHeightRatio * 0.5f + SwipeForwardOffset;
                var x = swipe.Follow ? context.PlayerState.X : swipe.X;
                var y = swipe.Follow ? context.PlayerState.Y : swipe.Y;
                var item = new MethodRenderItem();
                item.X = x + Mathf.Cos(dir) * distance;
                item.Y = y + Mathf.Sin(dir) * distance;
                item.Angle = dir;
                item.SpritePath = swipe.SpritePath;
                item.Width = width;
                item.Height = width * SwipeSpriteHeightRatio;
                item.Fade = t < SwipeFadeFrom ? 1f : Mathf.Clamp01((1f - t) / (1f - SwipeFadeFrom));
                _renderItemList.Add(item);
            }
        }

        private void CollectPops(CombatContext context)
        {
            var pops = context.Fx.PopList;
            if (pops.Count == 0)
            {
                return;
            }
            var curve = GameRoot.Instance.SkillConfigDataContainer.Data.BurstScaleCurveArray;
            for(int i = 0; i < pops.Count; ++i)
            {
                var pop = pops[i];
                if (pop.Glow)
                {
                    var glow = new MethodRenderItem();
                    glow.X = pop.X;
                    glow.Y = pop.Y;
                    glow.Radius = pop.Radius;
                    glow.Glow = true;
                    glow.Tinted = true;
                    glow.Color = pop.Color;
                    glow.Fade = Mathf.Clamp01(pop.Life / pop.Max);
                    _renderItemList.Add(glow);
                    continue;
                }
                var size = pop.Radius * 2f * CurveTable.Sample(curve, 1f - pop.Life / pop.Max);
                if (size <= 0f)
                {
                    continue;
                }
                var item = new MethodRenderItem();
                item.X = pop.X;
                item.Y = pop.Y;
                item.Angle = pop.Angle;
                item.SpritePath = pop.SpritePath;
                item.Width = size;
                item.Height = size;
                _renderItemList.Add(item);
            }
        }

        private void RenderWeaponProjectiles(CombatContext context, float deltaTime)
        {
            if (_weaponProjectiles == null)
            {
                return;
            }
            WeaponMethods.CollectRenderables(_renderItemList);
            CollectPops(context);
            CollectSwipes(context);
            SkillFields.Collect(context, _renderItemList);
            SkillTriggers.CollectStacks(context, _renderItemList);
            SkillTriggers.CollectWeakens(context, _renderItemList);
            ElpisUltimateBabyDragons.Collect(context, GameManager.Instance.ElpisMgr.Run.ActiveColor, _renderItemList);
            CollectShotEffects(context);
            _renderItemList.AddRange(context.Fx.UltimateItemList);
            _weaponProjectiles.Render(_renderItemList, _time);
            _skillEffects.Render(context, _renderItemList, deltaTime);
            _foeEffects.Render(context, context.Fx.FoeItemList, deltaTime);
            _groundEffects.Render(context, _renderItemList, deltaTime);
            RenderFlipbooks(context);
        }

        private void RenderFlipbooks(CombatContext context)
        {
            _flipbookFrontList.Clear();
            _flipbookGroundList.Clear();
            var books = context.Fx.FlipbookList;
            for(int i = 0; i < books.Count; ++i)
            {
                var book = books[i];
                var local = book.Age - book.Delay;
                if (local < 0f)
                {
                    continue;
                }
                var frame = book.Fps > 0f ? (int)((local + book.Phase) * book.Fps) : 0;
                var count = book.FrameArray.Length;
                var item = new MethodRenderItem();
                item.X = book.X;
                item.Y = book.Y;
                item.Angle = -Mathf.PI * 0.5f;
                item.SpritePath = book.FrameArray[book.Loop ? frame % count : Mathf.Min(frame, count - 1)];
                item.Width = book.Size;
                item.Height = book.Size;
                item.Fade = book.Fade;
                item.Tinted = true;
                item.Color = book.Color;
                (book.Ground ? _flipbookGroundList : _flipbookFrontList).Add(item);
            }
            _flipbookFront.Render(_flipbookFrontList, _time);
            _flipbookGround.Render(_flipbookGroundList, _time);
        }

        private void CollectShotEffects(CombatContext context)
        {
            var projectiles = context.ProjectileList;
            for(int i = 0; i < projectiles.Count; ++i)
            {
                var p = projectiles[i];
                if (p.Removed || p.SpriteShot == false || p.Shot == null)
                {
                    continue;
                }
                SkillEffects.Track(_renderItemList, p, 0, p.Shot, SkillEffects.VisualOf(p.Shot), p.X, p.Y,
                    Mathf.Atan2(p.Vy, p.Vx), p.SpriteWidth > 0f ? p.SpriteWidth * 0.5f : p.R, 0f, p.Alpha);
            }
        }

        #endregion
    }
}
