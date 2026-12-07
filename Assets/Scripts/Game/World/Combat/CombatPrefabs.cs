using System.Collections.Generic;
using UnityEngine;
using Game.Utility;

namespace Game.World
{
    public static class CombatPrefabs
    {
        private static readonly Dictionary<string, Component> _keyCacheDict = new Dictionary<string, Component>(8);

        public const string Directory = "Combat/";

        public static CombatRenderer World => Get<CombatRenderer>("CombatWorld");

        public static EnemyVisual Enemy => Get<EnemyVisual>("Enemy");

        public static EnemyHealthBarVisual EnemyHealthBar => Get<EnemyHealthBarVisual>("EnemyHealthBar");

        public static PlayerHealthBarVisual PlayerHealthBar => Get<PlayerHealthBarVisual>("PlayerHealthBar");

        public static EnemyStatusVisual EnemyStatus => Get<EnemyStatusVisual>("EnemyStatus");

        public static ShadowCloneFold ShadowClone => Get<ShadowCloneFold>("ShadowClone");

        public static BossGlowFold BossGlow => Get<BossGlowFold>("BossGlow");

        public static BulletVisual Bullet => Get<BulletVisual>("Bullet");

        public static ShapeVisual Shape => Get<ShapeVisual>("Shape");

        public static PolylineVisual Polyline => Get<PolylineVisual>("Polyline");

        public static LineBatchVisual LineBatch => Get<LineBatchVisual>("LineBatch");

        public static SpriteBatchVisual SpriteBatch => Get<SpriteBatchVisual>("SpriteBatch");

        public static ElpisCutinVisual ElpisCutin => Get<ElpisCutinVisual>("ElpisCutin");

        public static WorldLabelVisual WorldLabel => Get<WorldLabelVisual>("WorldLabel");

        public static SpriteRenderer SpriteNode => Get<SpriteRenderer>("CombatSpriteNode");

        public static SpriteRenderer WaveWarn => Get<SpriteRenderer>("WaveWarn");

        public static StageMapVisual StageMap => Get<StageMapVisual>("StageMap/StageMap");

        public static Transform IndicatorCircle => Get<Transform>("Indicator/IndicatorCircle");

        public static Transform IndicatorArc => Get<Transform>("Indicator/IndicatorArc");

        public static Transform IndicatorRect => Get<Transform>("Indicator/IndicatorRect");

        public static void ClearCache()
        {
            _keyCacheDict.Clear();
        }

        public static T Get<T>(string name) where T : Component
        {
            if (_keyCacheDict.TryGetValue(name, out var cached))
            {
                return cached as T;
            }

            var prefab = Resources.Load<GameObject>(Directory + name);
            var component = prefab != null ? prefab.GetComponent<T>() : null;

            if (prefab == null)
            {
                Log.Error($"[CombatPrefabs] 프리팹이 없습니다: Resources/{Directory}{name}"
                             + " — Tools/BC Combat/Build Combat Prefabs를 실행하세요");
            }
            else if (component == null)
            {
                Log.Error($"[CombatPrefabs] '{name}' 프리팹 루트에 {typeof(T).Name}가 없습니다");
            }

            _keyCacheDict[name] = component;
            return component;
        }

    }
}
