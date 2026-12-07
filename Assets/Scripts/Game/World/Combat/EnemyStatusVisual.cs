using Game.DataLoader;
using Game.Combat;
using Game.Core;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public sealed class EnemyStatusVisual : MonoBehaviour
    {
        private const int Burn = 0;

        private const int Shock = 1;

        private const int Chill = 2;

        private const int Freeze = 3;

        private const int Wet = 4;

        private const int Count = 5;

        private const int BoltSegments = 7;

        [Tooltip("몸 크기로 늘고 주는 연출 묶음. 입자 모양은 몸 한 변을 1 로 잡고 그렸다")]
        [SerializeField] private Transform _fxRoot;

        [Tooltip("화상 · 감전 · 감속 · 빙결 · 젖음 순서")]
        [SerializeField] private SpriteRenderer[] _iconArray;

        private const float BurnThickBase = 0.5f;

        private const float BurnThickPerStack = 0.25f;

        private const int BurnStackMax = 5;

        private float _burnRate = -1f;

        private float _burnSize;

        [SerializeField] private ParticleSystem _burn;

        [SerializeField] private ParticleSystem _chill;

        [SerializeField] private ParticleSystem _freeze;

        [SerializeField] private ParticleSystem _wet;

        [SerializeField] private LineRenderer[] _boltArray;

        [SerializeField] private SpriteRenderer _beamHeat;

        [SerializeField] private SpriteRenderer _frozenShell;

        [SerializeField] private ParticleSystem _poison;

        [SerializeField] private ParticleSystem _goldDust;

        [Tooltip("화상 겹 표식. 겹 수만큼 왼쪽부터 켠다")]
        [SerializeField] private SpriteRenderer[] _burnStackArray;

        private readonly bool[] _onArray = new bool[Count];

        private float _boltT;

        private const string WeakenIconPath = "UIIcon/ui_icon_status_defense_down";

        private const float WeakenIconSize = 0.5f;

        private const float WeakenIconRise = 0.65f;

        private SpriteRenderer _weakenIcon;

        private const string StunStarPath = "UIIcon/ui_icon_rank_up_star";

        private const int StunStarCount = 3;

        private const float StunStarSize = 0.3f;

        private const float StunStarRise = 0.62f;

        private const float StunStarRadiusX = 0.38f;

        private const float StunStarRadiusY = 0.1f;

        private const float StunStarTurnSeconds = 1.2f;

        private readonly SpriteRenderer[] _stunStarArray = new SpriteRenderer[StunStarCount];

        private float _stunStarT;

        private int _sortingTop;

        public static bool Any(Enemy enemy)
        {
            return enemy.Burn > 0f || enemy.StunT > 0f || enemy.SlowT > 0f || enemy.FreezeT > 0f
                || enemy.WetT > 0f || enemy.PoisonT > 0f || enemy.BeamHeat > 0f || enemy.WeakenT > 0f || Golden(enemy);
        }

        private static bool Golden(Enemy enemy)
        {
            return enemy.Type == EnemyType.SupplySlime || enemy.Type == EnemyType.SupplySlimeGolden;
        }

        public void SetSortingOrder(int order)
        {
            SetOrder(_burn, order);
            SetOrder(_chill, order);
            SetOrder(_freeze, order);
            SetOrder(_wet, order);
            SetOrder(_poison, order);
            SetOrder(_goldDust, order);
            CombatRenderer.SetSorting(_beamHeat, order);
            CombatRenderer.SetSorting(_frozenShell, order);
            for(int i = 0; i < _burnStackArray.Length; ++i)
            {
                CombatRenderer.SetSorting(_burnStackArray[i], order + 2);
            }
            for(int i = 0; i < _boltArray.Length; ++i)
            {
                CombatRenderer.SetSorting(_boltArray[i], order + 1);
            }
            for(int i = 0; i < _iconArray.Length; ++i)
            {
                CombatRenderer.SetSorting(_iconArray[i], order + 2);
            }
            _sortingTop = order + 3;
            for(int i = 0; i < StunStarCount; ++i)
            {
                if (_stunStarArray[i] != null)
                {
                    CombatRenderer.SetSorting(_stunStarArray[i], _sortingTop);
                }
            }
            if (_weakenIcon != null)
            {
                CombatRenderer.SetSorting(_weakenIcon, _sortingTop);
            }
        }

        public void Clear()
        {
            for(int i = 0; i < Count; ++i)
            {
                _onArray[i] = false;
            }
            Halt(_burn);
            Halt(_chill);
            Halt(_freeze);
            Halt(_wet);
            Halt(_poison);
            Halt(_goldDust);
            HideOverlays();
            HideBolts();
            for(int i = 0; i < _iconArray.Length; ++i)
            {
                _iconArray[i].enabled = false;
            }
            if (_weakenIcon != null)
            {
                _weakenIcon.enabled = false;
            }
            HideStunStars();
        }

        public void Off()
        {
            for(int i = 0; i < Count; ++i)
            {
                _onArray[i] = false;
            }
            Toggle(_burn, false);
            Toggle(_chill, false);
            Toggle(_freeze, false);
            Toggle(_wet, false);
            Toggle(_poison, false);
            Toggle(_goldDust, false);
            HideOverlays();
            HideBolts();
            for(int i = 0; i < _iconArray.Length; ++i)
            {
                _iconArray[i].enabled = false;
            }
            if (_weakenIcon != null)
            {
                _weakenIcon.enabled = false;
            }
            HideStunStars();
        }

        public void Apply(Enemy enemy, float body, float fxBody, float deltaTime)
        {
            var frozen = enemy.FreezeT > 0f;
            _onArray[Burn] = enemy.Burn > 0f;
            _onArray[Shock] = enemy.StunT > 0f;
            _onArray[Freeze] = frozen;
            _onArray[Chill] = enemy.SlowT > 0f && frozen == false;
            _onArray[Wet] = enemy.WetT > 0f;

            _fxRoot.localScale = new Vector3(body, body, 1f);
            var shrink = body > fxBody ? fxBody / body : 1f;
            Shrink(_burn, shrink);
            Shrink(_chill, shrink);
            Shrink(_freeze, shrink);
            Shrink(_wet, shrink);
            Shrink(_poison, shrink);
            ApplyWeaken(enemy, body);
            ApplyStunStars(enemy, body, deltaTime);
            ThickenBurn(_onArray[Burn] ? enemy.BurnStacks : 0);
            Toggle(_burn, _onArray[Burn]);
            Toggle(_chill, _onArray[Chill]);
            Toggle(_freeze, _onArray[Freeze]);
            Toggle(_wet, false);
            Toggle(_poison, enemy.PoisonT > 0f);
            if (Golden(enemy) && _goldDust.isEmitting == false)
            {
                ShapeDust();
            }
            Toggle(_goldDust, Golden(enemy));
            ApplyBolts(_onArray[Shock], deltaTime);
            ApplyOverlays(enemy, frozen);
            HideIcons();
        }

        private static void Shrink(ParticleSystem particle, float scale)
        {
            particle.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void HideStunStars()
        {
            for(int i = 0; i < StunStarCount; ++i)
            {
                if (_stunStarArray[i] != null)
                {
                    _stunStarArray[i].enabled = false;
                }
            }
        }

        private void ApplyStunStars(Enemy enemy, float body, float deltaTime)
        {
            if (enemy.StunT <= 0f)
            {
                HideStunStars();
                return;
            }
            _stunStarT += deltaTime;
            for(int i = 0; i < StunStarCount; ++i)
            {
                if (_stunStarArray[i] == null)
                {
                    var go = new GameObject("StunStar", typeof(SpriteRenderer));
                    go.transform.SetParent(transform, false);
                    _stunStarArray[i] = go.GetComponent<SpriteRenderer>();
                    _stunStarArray[i].sprite = Game.Core.SpriteLoaders.Instance.Get(StunStarPath);
                    CombatRenderer.SetSorting(_stunStarArray[i], _sortingTop);
                }
                var star = _stunStarArray[i];
                star.enabled = star.sprite != null;
                var angle = _stunStarT * Mathf.PI * 2f / StunStarTurnSeconds + i * Mathf.PI * 2f / StunStarCount;
                star.transform.localPosition = new Vector3(Mathf.Cos(angle) * StunStarRadiusX * body, (StunStarRise + Mathf.Sin(angle) * StunStarRadiusY) * body, 0f);
                var size = body * StunStarSize;
                star.transform.localScale = new Vector3(size, size, 1f) / Mathf.Max(0.01f, star.sprite != null ? star.sprite.bounds.size.x : 1f);
                star.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            }
        }

        private void ApplyWeaken(Enemy enemy, float body)
        {
            var on = enemy.WeakenT > 0f;
            if (on == false)
            {
                if (_weakenIcon != null)
                {
                    _weakenIcon.enabled = false;
                }
                return;
            }
            if (_weakenIcon == null)
            {
                var go = new GameObject("WeakenIcon", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                _weakenIcon = go.GetComponent<SpriteRenderer>();
                _weakenIcon.sprite = Game.Core.SpriteLoaders.Instance.Get(WeakenIconPath);
                CombatRenderer.SetSorting(_weakenIcon, _sortingTop);
            }
            _weakenIcon.enabled = _weakenIcon.sprite != null;
            var size = body * WeakenIconSize;
            _weakenIcon.transform.localPosition = new Vector3(0f, body * WeakenIconRise, 0f);
            _weakenIcon.transform.localScale = new Vector3(size, size, 1f) / Mathf.Max(0.01f, _weakenIcon.sprite != null ? _weakenIcon.sprite.bounds.size.x : 1f);
        }

        private void ThickenBurn(int stacks)
        {
            if (_burnRate < 0f)
            {
                _burnRate = _burn.emission.rateOverTimeMultiplier;
                _burnSize = _burn.main.startSizeMultiplier;
            }
            var k = BurnThickBase + BurnThickPerStack * Mathf.Clamp(stacks, 1, BurnStackMax);
            var emission = _burn.emission;
            emission.rateOverTimeMultiplier = _burnRate * k;
            var main = _burn.main;
            main.startSizeMultiplier = _burnSize * k;
        }

        private void HideIcons()
        {
            for(int i = 0; i < _iconArray.Length; ++i)
            {
                _iconArray[i].enabled = false;
            }
            for(int i = 0; i < _burnStackArray.Length; ++i)
            {
                _burnStackArray[i].enabled = false;
            }
        }

        private void ApplyOverlays(Enemy enemy, bool frozen)
        {
            var combatStatusStyleData = GameRoot.Instance.CombatStatusStyleDataContainer.Data;
            var beam = enemy.BeamHeat > 0f;
            _beamHeat.enabled = beam;
            if (beam)
            {
                var ratio = Mathf.Clamp01(enemy.BeamHeat);
                var color = combatStatusStyleData.BeamHeatColor;
                color.a *= ratio;
                _beamHeat.color = color;
                var scale = Mathf.Lerp(combatStatusStyleData.BeamHeatScale.x, combatStatusStyleData.BeamHeatScale.y, ratio);
                _beamHeat.transform.localScale = new Vector3(scale, scale, 1f);
            }

            _frozenShell.enabled = frozen;
            if (frozen)
            {
                _frozenShell.color = combatStatusStyleData.FrozenShellColor;
                _frozenShell.transform.localScale = new Vector3(combatStatusStyleData.FrozenShellScale, combatStatusStyleData.FrozenShellScale, 1f);
            }
        }

        private void HideOverlays()
        {
            _beamHeat.enabled = false;
            _frozenShell.enabled = false;
            for(int i = 0; i < _burnStackArray.Length; ++i)
            {
                _burnStackArray[i].enabled = false;
            }
        }

        private void ApplyBolts(bool on, float deltaTime)
        {
            var combatStatusStyleData = GameRoot.Instance.CombatStatusStyleDataContainer.Data;
            if (on == false)
            {
                HideBolts();
                return;
            }
            _boltT -= deltaTime;
            if (_boltT > 0f)
            {
                return;
            }
            _boltT = combatStatusStyleData.ShockFlickerSeconds;
            for(int i = 0; i < _boltArray.Length; ++i)
            {
                var line = _boltArray[i];
                if (Random.value < combatStatusStyleData.ShockGapChance)
                {
                    line.enabled = false;
                    continue;
                }
                line.enabled = true;
                line.positionCount = BoltSegments;
                var a = Random.Range(0f, Mathf.PI * 2f);
                var b = a + Mathf.PI + Random.Range(-0.9f, 0.9f);
                var reach = combatStatusStyleData.ShockReach;
                var from = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * reach;
                var to = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f) * reach;
                var normal = new Vector3(-(to - from).y, (to - from).x, 0f).normalized;
                for(int n = 0; n < BoltSegments; ++n)
                {
                    var u = n / (float)(BoltSegments - 1);
                    var jitter = n == 0 || n == BoltSegments - 1 ? 0f : Random.Range(-1f, 1f) * combatStatusStyleData.ShockJitter;
                    line.SetPosition(n, Vector3.Lerp(from, to, u) + normal * jitter);
                }
            }
        }

        private void HideBolts()
        {
            _boltT = 0f;
            for(int i = 0; i < _boltArray.Length; ++i)
            {
                _boltArray[i].enabled = false;
            }
        }

        private static void Toggle(ParticleSystem system, bool on)
        {
            if (on)
            {
                if (system.isEmitting == false)
                {
                    system.Play(true);
                }
                return;
            }
            if (system.isEmitting)
            {
                system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void ShapeDust()
        {
            var supplySlimeConfigData = GameRoot.Instance.SupplySlimeConfigDataContainer.Data;
            var main = _goldDust.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.startLifetime = supplySlimeConfigData.DustLifeSeconds;
            main.startSize = CombatWorldSpace.ToWorldLength(supplySlimeConfigData.DustSize);
            main.startSpeed = 0f;
            main.startColor = OverlayAlpha.Apply(ColorHelper.Get(supplySlimeConfigData.GlowColorType));
            var emission = _goldDust.emission;
            emission.rateOverTime = supplySlimeConfigData.DustRate;
            var shape = _goldDust.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = supplySlimeConfigData.DustSpread * 0.5f;
            var velocity = _goldDust.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = 0f;
            velocity.y = CombatWorldSpace.ToWorldLength(supplySlimeConfigData.DustRise);
            velocity.z = 0f;
            var inherit = _goldDust.inheritVelocity;
            inherit.enabled = true;
            inherit.mode = ParticleSystemInheritVelocityMode.Initial;
            inherit.curveMultiplier = -supplySlimeConfigData.DustTrail;
            var fade = _goldDust.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
        }

        private static void Halt(ParticleSystem system)
        {
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private static void SetOrder(ParticleSystem system, int order)
        {
            CombatRenderer.SetSorting(system.GetComponent<ParticleSystemRenderer>(), order);
        }
    }
}
