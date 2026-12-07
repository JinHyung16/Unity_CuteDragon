using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class EnemyVisual : MonoBehaviour
    {
        [SerializeField] private Transform _healthBarRoot;

        [SerializeField] private Transform _bank;
        private Vector3 _bankRest;
        private bool _bankRestSet;

        private EnemyRankType _rank;

        private bool _showHealthBar;

        private float _flashT;

        private float _flashCooldownT;
        private float _squashT;
        private float _squashGapT;

        private int _lastHitCount;

        private int _lastShotCount;

        private int _lastStrikeCount;

        private float _time;

        private float _stunPrev;

        private float _shockFlashT;
        private float _wingTime;

        private Color _flashColor;

        private Color _baseTint;

        private float _faceDegrees;

        private bool _faceSet;

        private bool _faceHolding;

        private float _faceFrom;

        private float _faceTo;

        private float _faceTurnT;

        private CharacterVisual _character;

        private EnemySpriteAnim _spriteAnim;

        private CharacterHeldVisual _held;

        private EnemyHealthBarVisual _healthBar;

        private EnemyStatusVisual _status;

        private string _characterPath;

        private int _sortingBase;

        public const int SortingOffsetBody = 1;

        public const int SortingOffsetHealthBar = 2;

        public const int SortingOffsetStatus = 3;

        private const float CharacterFacesDownDegrees = 90f;

        public string PoolKey;

        public bool DivisionGlowing { get; private set; }

        public bool LegionGlowing { get; private set; }

        public bool SupplyGlowing { get; private set; }

        public Color GlowColor { get; private set; }

        public void SetCharacterLayer(int layer)
        {
            if (_character != null)
            {
                SetLayer(_character.transform, layer);
            }
        }

        private static void SetLayer(Transform node, int layer)
        {
            if (node.gameObject.layer != layer)
            {
                node.gameObject.layer = layer;
            }
            for(int i = 0; i < node.childCount; ++i)
            {
                SetLayer(node.GetChild(i), layer);
            }
        }

        public void SetSortingBase(int order)
        {
            _sortingBase = order;
            if (_healthBar != null)
            {
                _healthBar.SetSortingOrder(order + SortingOffsetHealthBar);
            }
            if (_character != null)
            {
                _character.SetSortingBase(order + SortingOffsetBody);
            }
            if (_status != null)
            {
                _status.SetSortingOrder(order + SortingOffsetStatus);
            }
        }

        public void Bind(Enemy enemy)
        {
            _rank = enemy.Rank;
            _showHealthBar = enemy.ShowHealthBar || enemy.Elite != null || enemy.LegionBoss != null;
            _flashT = 0f;
            _flashCooldownT = 0f;
            _squashT = 0f;
            _squashGapT = 0f;
            _lastHitCount = enemy.HitCount;
            _lastShotCount = enemy.ShotCount;
            _lastStrikeCount = enemy.StrikeCount;
            _time = 0f;
            _faceSet = false;
            DivisionGlowing = false;
            LegionGlowing = false;
            SupplyGlowing = false;

            BindCharacter(enemy.PrefabPath);
            BindHealthBar();
            var hasColor = GameRoot.Instance.EnemyColorDataContainer.TryGet(enemy.Type, enemy.DragonColor, out var color);
            _baseTint = enemy.Elite != null && enemy.Elite.Row.ElementType != ElementType.None
                ? ColorHelper.Parse(enemy.Elite.Row.BodyColor)
                : hasColor ? ColorHelper.Parse(color.Color) : Color.white;
            if (_status != null)
            {
                _status.Clear();
            }
            if (_character != null)
            {
                BindHeld(enemy);
                _character.SetTint(_baseTint);
                BindMouth(enemy);
                BindHitShape(enemy);
            }
        }

        public void Ghost(Color tint)
        {
            if (_character != null)
            {
                _character.SetTint(tint);
            }
        }

        private void BindMouth(Enemy enemy)
        {
            if (_character.TryMouth(out var mouth) == false)
            {
                return;
            }
            var size = _character.Size;
            var span = BodyRatio() * Mathf.Max(size.x, size.y);
            EnemyMouths.Set(enemy.PrefabPath, mouth.x / span, -mouth.y / span);
        }

        private void BindHitShape(Enemy enemy)
        {
            var size = _character.Size;
            var span = BodyRatio() * Mathf.Max(size.x, size.y);
            if (span <= 0f)
            {
                return;
            }
            var circles = _character.HitCircles();
            var shape = new float[circles.Length * 3];
            for(int i = 0; i < circles.Length; ++i)
            {
                shape[i * 3] = circles[i].x / span;
                shape[i * 3 + 1] = -circles[i].y / span;
                shape[i * 3 + 2] = circles[i].z / span;
            }
            EnemyHitShapes.Set(enemy.PrefabPath, shape);
        }

        private float BodyRatio()
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            return _rank == EnemyRankType.Normal ? combatEnemyStyleData.RadiusPerBodyWidth : combatEnemyStyleData.BossRadiusPerBodyWidth;
        }

        public void Render(Enemy enemy, float deltaTime)
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            _time += deltaTime;
            _wingTime += deltaTime * Mathf.Lerp(1f, GameRoot.Instance.EnemyConfigDataContainer.Data.ColorSignalWingBeatScale, enemy.ColorSignal);
            _shockFlashT -= deltaTime;
            if (enemy.HitCount != _lastHitCount && _flashCooldownT <= 0f)
            {
                _flashT = combatEnemyStyleData.FlashDuration;
                _flashCooldownT = combatEnemyStyleData.FlashRetriggerSeconds;
                _flashColor = Color.white;
            }
            var combat = combatEnemyStyleData;
            _squashGapT -= deltaTime;
            if (enemy.HitCount != _lastHitCount && _squashGapT <= 0f && enemy.Dead == false)
            {
                _squashT = combat.HitFlinchSeconds;
                _squashGapT = combat.HitFlinchRetriggerSeconds;
            }
            _lastHitCount = enemy.HitCount;
            if (_squashT > 0f)
            {
                _squashT -= deltaTime;
            }
            if (_flashT > 0f)
            {
                _flashT -= deltaTime;
            }
            if (_flashCooldownT > 0f)
            {
                _flashCooldownT -= deltaTime;
            }

            transform.localPosition = CombatWorldSpace.ToWorld(enemy.X, enemy.Y);

            if (_character != null)
            {
                var box = CombatWorldSpace.ToWorldLength(enemy.R / BodyRatio());
                _character.FitWithin(box, box);
                _character.SetDropped(enemy.Dead, null);
                ApplyStatus(enemy, box, deltaTime);
                ApplyBossGlow(enemy);
                var hit = HitFlash();
                var tint = StatusTint(enemy, out var tintColor);
                if (enemy.KamikazeT >= 0f)
                {
                    var blink = 0.5f + 0.5f * Mathf.Sin(enemy.KamikazeT * Mathf.PI * 14f);
                    _character.SetFlash(Mathf.Lerp(0.4f, 1f, blink), Color.white);
                }
                else if (enemy.DeathWhite >= hit && enemy.DeathWhite >= tint)
                {
                    _character.SetFlash(enemy.DeathWhite, Color.white);
                }
                else if (hit >= tint)
                {
                    _character.SetFlash(hit, _flashColor);
                }
                else
                {
                    _character.SetFlash(tint, tintColor);
                }
                if (_spriteAnim != null)
                {
                    AnimateSprite(enemy);
                }
                if (enemy.ShotCount != _lastShotCount)
                {
                    _character.PlayAttack(_wingTime);
                    if (_held != null)
                    {
                        _held.SetVisible(false);
                    }
                }
                if (enemy.StrikeCount != _lastStrikeCount)
                {
                    _character.PlayStrike(_wingTime);
                }
                _character.SetFold(Fold(enemy));
                _character.Animate(_wingTime);
            }
            transform.localPosition = CombatWorldSpace.ToWorld(enemy.X, enemy.Y - Breath(enemy));
            _lastShotCount = enemy.ShotCount;
            _lastStrikeCount = enemy.StrikeCount;
            ApplyBank(enemy, deltaTime);
            ApplyColorSignal(enemy);
            ApplyExplode(enemy);
            ApplySquash(combat, enemy);
            ApplyHealthBar(enemy);
            ApplyDeathWhite(enemy);
            ApplyWindupShake(GameManager.Instance.CombatMgr.Context, enemy);
        }

        private static readonly string[] StrikeStates = { "dash", "slam", "swipe", "breath" };

        // 시트 몬스터: 쏘면 shoot, 몸 공격이면 dash, slam, swipe, breath 가운데 그 몬스터가 가진 것, 병사 신호와 자폭 점화에는 windup 을 붙든다
        private void AnimateSprite(Enemy enemy)
        {
            if (enemy.ShotCount != _lastShotCount)
            {
                _spriteAnim.Play("shoot", _wingTime);
            }
            if (enemy.StrikeCount != _lastStrikeCount)
            {
                for(int i = 0; i < StrikeStates.Length; ++i)
                {
                    if (_spriteAnim.Has(StrikeStates[i]))
                    {
                        _spriteAnim.Play(StrikeStates[i], _wingTime);
                        break;
                    }
                }
            }
            var winding = enemy.KamikazeT >= 0f || (_rank == EnemyRankType.Normal && enemy.ColorSignal > 0f);
            _spriteAnim.Hold(winding ? "windup" : null);
            _spriteAnim.Apply(_wingTime);
        }

        private void ApplySquash(DataLoader.CombatEnemyStyleData combat, Enemy enemy)
        {
            if (_squashT <= 0f || combat.HitFlinchSeconds <= 0f)
            {
                return;
            }
            var f = Mathf.Sin(Mathf.Clamp01(1f - _squashT / combat.HitFlinchSeconds) * Mathf.PI);
            _bank.localScale = Vector3.Scale(_bank.localScale, new Vector3(
                Mathf.Lerp(1f, combat.HitFlinchScaleX, f), Mathf.Lerp(1f, combat.HitFlinchScaleY, f), 1f));
        }

        private void ApplyColorSignal(Enemy enemy)
        {
            if (enemy.ColorSignal <= 0f || _rank != EnemyRankType.Normal)
            {
                return;
            }
            var degrees = GameRoot.Instance.EnemyConfigDataContainer.Data.ColorSignalTiltDegrees;
            var side = enemy.TraitT != 0f ? enemy.TraitT : (enemy.Id % 2 == 0 ? 1f : -1f);
            _bank.localRotation *= Quaternion.Euler(0f, 0f, -side * degrees * enemy.ColorSignal);
            if (enemy.Behavior == EnemyBehaviorType.TankRoll || enemy.Behavior == EnemyBehaviorType.TankAccelerate)
            {
                var shake = GameRoot.Instance.ChargeEnemyConfigDataContainer.Data;
                var hz = enemy.ColorSignal >= 1f - shake.WindupShakeFinalSeconds ? shake.WindupShakeFinalHz : shake.WindupShakeHz;
                transform.localPosition += new Vector3(
                    Mathf.Sin(Time.time * hz * Mathf.PI * 2f + enemy.Id) * shake.WindupShakeAmplitude * CombatWorldSpace.ToWorldLength(enemy.R * 2f), 0f, 0f);
            }
        }

        private void ApplyExplode(Enemy enemy)
        {
            if (enemy.KamikazeT < 0f)
            {
                return;
            }
            var config = GameRoot.Instance.KamikazeEnemyConfigDataContainer.Data;
            var t = Mathf.Clamp01(enemy.KamikazeT / Mathf.Max(0.01f, config.BurstDelaySeconds));
            _bank.localScale *= Mathf.Lerp(1f, config.BurstScale, t * t);
        }

        private float Breath(Enemy enemy)
        {
            if ((enemy.LegionBoss == null && enemy.Elite == null) || enemy.Dead)
            {
                return 0f;
            }
            var row = BossHover.Row(enemy);
            if (_character != null && _character.TryWingDown(out var down))
            {
                return row.BreathY * (down * 2f - 1f);
            }
            return row.BreathSeconds > 0f ? Mathf.Sin(_time * Mathf.PI * 2f / row.BreathSeconds) * row.BreathY : 0f;
        }

        private void ApplyBossGlow(Enemy enemy)
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            var alive = enemy.DeathWhite <= 0f;
            LegionGlowing = alive && enemy.LegionBoss != null;
            DivisionGlowing = alive && LegionGlowing == false && enemy.Elite != null;
            SupplyGlowing = alive && (enemy.Type == EnemyType.SupplySlime || enemy.Type == EnemyType.SupplySlimeGolden);
            if (SupplyGlowing)
            {
                var supplySlimeConfigData = GameRoot.Instance.SupplySlimeConfigDataContainer.Data;
                var wave = 0.5f + 0.5f * Mathf.Sin(_time * Mathf.PI * 2f / Mathf.Max(0.01f, supplySlimeConfigData.GlowPulseSeconds));
                var color = ColorHelper.Get(supplySlimeConfigData.GlowColorType);
                color.a = Mathf.Lerp(supplySlimeConfigData.GlowAlphaMin, supplySlimeConfigData.GlowAlphaMax, wave);
                GlowColor = OverlayAlpha.Apply(color);
            }
            else if (LegionGlowing)
            {
                GlowColor = Breathe(combatEnemyStyleData.LegionGlowPulseSeconds, combatEnemyStyleData.LegionGlowPulseAmount);
            }
            else if (DivisionGlowing)
            {
                GlowColor = Breathe(combatEnemyStyleData.DivisionGlowPulseSeconds, combatEnemyStyleData.DivisionGlowPulseAmount);
            }
        }

        private Color Breathe(float seconds, float amount)
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            var breath = 0.5f + 0.5f * Mathf.Sin(_time * Mathf.PI * 2f / Mathf.Max(0.01f, seconds));
            var color = combatEnemyStyleData.DivisionGlowColor;
            color.a *= 1f - amount * breath;
            return OverlayAlpha.Apply(color);
        }

        private void ApplyStatus(Enemy enemy, float box, float deltaTime)
        {
            if (enemy.DeathWhite > 0f || EnemyStatusVisual.Any(enemy) == false)
            {
                if (_status != null)
                {
                    _status.Off();
                }
                return;
            }
            if (_status == null)
            {
                _status = Instantiate(CombatPrefabs.EnemyStatus, transform, false);
                _status.SetSortingOrder(_sortingBase + SortingOffsetStatus);
            }
            var root = GameRoot.Instance;
            var cap = CombatWorldSpace.ToWorldLength(root.EnemyStatDataContainer.Get(EnemyType.Tank).Radius
                / root.CombatEnemyStyleDataContainer.Data.RadiusPerBodyWidth);
            _status.Apply(enemy, box, Mathf.Min(box, cap), deltaTime);
        }

        private void BindHealthBar()
        {
            if (_showHealthBar == false || _healthBar != null)
            {
                return;
            }
            _healthBar = Instantiate(CombatPrefabs.EnemyHealthBar, _healthBarRoot, false);
            _healthBar.SetSortingOrder(_sortingBase + SortingOffsetHealthBar);
        }

        private void BindCharacter(string characterPath)
        {
            if (_character != null && _characterPath == characterPath)
            {
                return;
            }
            ReleaseCharacter();
            if (string.IsNullOrEmpty(characterPath))
            {
                return;
            }

            var prefab = CharacterLoader.Instance.Get(characterPath);
            if (prefab == null)
            {
                return;
            }
            _character = Instantiate(prefab, _bank, false);
            _characterPath = characterPath;
            _spriteAnim = _character.GetComponent<EnemySpriteAnim>();
            _character.SetSortingBase(_sortingBase + SortingOffsetBody);
        }

        private void BindHeld(Enemy enemy)
        {
            _held = _character.GetComponent<CharacterHeldVisual>();
            if (_held == null)
            {
                return;
            }
            _held.Set(SpriteLoaders.Instance.Get(GameRoot.Instance.BombDataContainer.Get(enemy.BombType).SpritePath));
            _held.SetVisible(true);
        }

        private void ReleaseCharacter()
        {
            if (_character == null)
            {
                return;
            }
            _character.gameObject.SetActive(false);
            Destroy(_character.gameObject);
            _character = null;
            _spriteAnim = null;
            _held = null;
            _characterPath = null;
        }

        private float StatusTint(Enemy enemy, out Color color)
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            if (enemy.FreezeT > 0f)
            {
                color = ColorHelper.Get(ColorType.FreezeBlue);
                return combatEnemyStyleData.FreezeTint;
            }
            if (enemy.StunT > _stunPrev)
            {
                _shockFlashT = combatEnemyStyleData.ShockFlashSeconds;
            }
            _stunPrev = enemy.StunT;
            if (enemy.SlowT > 0f)
            {
                var slow = GameRoot.Instance.CombatStatusStyleDataContainer.Data.SlowTintColor;
                color = new Color(slow.r, slow.g, slow.b, 1f);
                return slow.a;
            }
            if (enemy.StunT > 0f)
            {
                color = ColorHelper.Get(ColorType.SkillYellow);
                return _shockFlashT > 0f ? combatEnemyStyleData.ShockFlashTint : combatEnemyStyleData.ShockTint;
            }
            if (enemy.Burn > 0f)
            {
                color = ColorHelper.Get(ColorType.SkillOrange);
                var wave = 0.5f + 0.5f * Mathf.Sin(_time * Mathf.PI * 2f / Mathf.Max(0.01f, combatEnemyStyleData.BurnPulseSeconds));
                return Mathf.Lerp(combatEnemyStyleData.BurnTintMinimum, combatEnemyStyleData.BurnTintMax, wave);
            }
            if (enemy.PoisonT > 0f)
            {
                color = ColorHelper.Get(ColorType.SkillGreen);
                return combatEnemyStyleData.PoisonTint;
            }
            if (enemy.WetT > 0f)
            {
                var wet = GameRoot.Instance.CombatStatusStyleDataContainer.Data.WetTintColor;
                color = new Color(wet.r, wet.g, wet.b, 1f);
                return wet.a;
            }
            color = Color.white;
            return 0f;
        }

        private float HitFlash()
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            if (_flashT <= 0f || combatEnemyStyleData.FlashDuration <= 0f)
            {
                return 0f;
            }
            var remaining = _flashT / combatEnemyStyleData.FlashDuration;
            var fade = 1f - combatEnemyStyleData.FlashHoldFraction;
            return combatEnemyStyleData.FlashStrength * (fade <= 0f ? 1f : Mathf.Clamp01(remaining / fade));
        }

        private void ApplyWindupShake(Game.Combat.CombatContext combat, Enemy enemy)
        {
            if (enemy.Type != EnemyType.Bomber || VerticalCharge.Winding(combat, enemy, out var remaining) == false)
            {
                return;
            }
            var config = GameRoot.Instance.ChargeEnemyConfigDataContainer.Data;
            var hz = remaining <= config.WindupShakeFinalSeconds ? config.WindupShakeFinalHz : config.WindupShakeHz;
            var phase = Time.time * hz * Mathf.PI * 2f + enemy.Id;
            transform.localPosition += new Vector3(
                Mathf.Sin(phase) * config.WindupShakeAmplitude * CombatWorldSpace.ToWorldLength(enemy.R * 2f), 0f, 0f);
        }

        private void ApplyDeathWhite(Enemy enemy)
        {
            var white = enemy.DeathWhite;
            if (white <= 0f)
            {
                return;
            }

            _healthBarRoot.gameObject.SetActive(false);

            var jitter = CombatWorldSpace.ToWorldLength(12f * white);
            transform.localPosition += new Vector3(
                UnityEngine.Random.Range(-0.5f, 0.5f) * jitter,
                UnityEngine.Random.Range(-0.5f, 0.5f) * jitter, 0f);
        }

        private void BarGeometry(Enemy enemy, out float width, out float below)
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            width = CombatWorldSpace.ToWorldLength(enemy.R * combatEnemyStyleData.HealthBarWidthMultiplier);
            var body = _character != null ? -_character.DrawnBottom : CombatWorldSpace.ToWorldLength(enemy.R);
            below = body + CombatWorldSpace.ToWorldLength(combatEnemyStyleData.HealthBarGap + BarHeightPixels(enemy) * 0.5f);
        }

        private static float BarHeightPixels(Enemy enemy)
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            return enemy.Rank == EnemyRankType.Normal ? combatEnemyStyleData.HealthBarHeight * combatEnemyStyleData.HealthBarNormalHeightMultiplier : combatEnemyStyleData.HealthBarHeight;
        }

        private void ApplyHealthBar(Enemy enemy)
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            var bossBar = enemy.Elite != null || enemy.LegionBoss != null;
            if (_showHealthBar == false || enemy.MaxHp <= 0f || (enemy.Hp >= enemy.MaxHp && bossBar == false))
            {
                _healthBarRoot.gameObject.SetActive(false);
                return;
            }
            _healthBarRoot.gameObject.SetActive(true);

            BarGeometry(enemy, out var width, out var below);
            var height = CombatWorldSpace.ToWorldLength(BarHeightPixels(enemy));

            _healthBarRoot.localPosition = new Vector3(-width * 0.5f, bossBar ? CombatWorldSpace.ToWorldLength(enemy.R + combatEnemyStyleData.HealthBarGap) + height * 0.5f : -below, 0f);
            _healthBarRoot.localRotation = Quaternion.identity;

            _healthBar.SetFill(width, height, CombatWorldSpace.ToWorldLength(combatEnemyStyleData.HealthBarBorder), Mathf.Clamp01(enemy.Hp / enemy.MaxHp));
            _healthBar.SetMark(enemy.Elite != null, enemy.LegionBoss != null, CombatWorldSpace.ToWorldLength(combatEnemyStyleData.HealthBarMarkSize));
        }

        private void ApplyFace(Enemy enemy, float deltaTime)
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            var aim = Mathf.Clamp(Mathf.DeltaAngle(CharacterFacesDownDegrees, enemy.Facing * Mathf.Rad2Deg),
                -combatEnemyStyleData.FaceMaxDegrees, combatEnemyStyleData.FaceMaxDegrees);
            var turnSeconds = combatEnemyStyleData.FaceTurnSeconds;
            if (_faceSet == false)
            {
                _faceSet = true;
                _faceDegrees = 0f;
                _faceTurnT = 0f;
                _faceHolding = false;
            }
            if (enemy.FormationHold && _faceHolding == false)
            {
                _faceFrom = _faceDegrees;
                _faceTo = aim;
                _faceTurnT = turnSeconds;
            }
            _faceHolding = enemy.FormationHold;

            if (enemy.Shoot && enemy.FireCooldown <= turnSeconds)
            {
                _faceTurnT = 0f;
                var remaining = Mathf.Max(enemy.FireCooldown, deltaTime);
                _faceDegrees += (aim - _faceDegrees) * Mathf.Clamp01(deltaTime / remaining);
                return;
            }
            if (_faceTurnT <= 0f)
            {
                return;
            }
            _faceTurnT = Mathf.Max(0f, _faceTurnT - deltaTime);
            var t = turnSeconds > 0f ? 1f - _faceTurnT / turnSeconds : 1f;
            _faceDegrees = Mathf.Lerp(_faceFrom, _faceTo, t * t * (3f - 2f * t));
        }

        private float Fold(Enemy enemy)
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            if (enemy.MoveType != EnemyMoveType.Assassin)
            {
                return 0f;
            }
            var t = (enemy.VertFlyS - combatEnemyStyleData.AssassinFoldStartSeconds) / Mathf.Max(0.001f, combatEnemyStyleData.AssassinFoldSeconds);
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private void ApplyBank(Enemy enemy, float deltaTime)
        {
            var combatEnemyStyleData = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            if (_bankRestSet == false)
            {
                _bankRest = _bank.localPosition;
                _bankRestSet = true;
            }
            _bank.localPosition = _bankRest;
            if (_rank != EnemyRankType.Normal)
            {
                _bank.localRotation = Quaternion.identity;
                _bank.localScale = Vector3.one;
                return;
            }

            ApplyFace(enemy, deltaTime);
            _bank.localRotation = Quaternion.Euler(0f, 0f, -_faceDegrees);
            var bank = enemy.Bank;
            if (Mathf.Abs(bank) <= combatEnemyStyleData.BankThreshold)
            {
                _bank.localScale = Vector3.one;
                return;
            }
            BankRoll.Enemy(bank, combatEnemyStyleData.BankSqueeze, combatEnemyStyleData.BankShear, out _, out var scaleX, out var scaleY, out _);
            var fold = Fold(enemy);
            _bank.localScale = new Vector3(Mathf.Lerp(scaleX, 1f, fold), Mathf.Lerp(scaleY, 1f, fold), 1f);
        }
    }
}
