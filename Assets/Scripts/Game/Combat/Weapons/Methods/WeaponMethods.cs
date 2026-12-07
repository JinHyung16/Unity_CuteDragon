using System;
using System.Collections.Generic;
using Game.Core;
using Game.Utility;

namespace Game.Combat
{
    public static class WeaponMethods
    {
        private static WeaponMethodStraight _straight = new WeaponMethodStraight();

        private static WeaponMethodSpread _spread = new WeaponMethodSpread();

        private static WeaponMethodRadial _radial = new WeaponMethodRadial();

        private static WeaponMethodBounce _bounce = new WeaponMethodBounce();

        private static WeaponMethodCone _cone = new WeaponMethodCone();

        private static WeaponMethodHoming _homing = new WeaponMethodHoming();

        private static WeaponMethodWave _wave = new WeaponMethodWave();

        private static WeaponMethodLance _lance = new WeaponMethodLance();

        private static WeaponMethodLob _lob = new WeaponMethodLob();
        private static WeaponMethodBoomerang _boomerang = new WeaponMethodBoomerang();

        private static WeaponMethodBeamHold _beamHold = new WeaponMethodBeamHold();

        private static WeaponMethodLockBeam _lockBeam = new WeaponMethodLockBeam();

        private static WeaponMethodOrbit _orbit = new WeaponMethodOrbit();

        private static WeaponMethodDrop _drop = new WeaponMethodDrop();

        private static WeaponMethodScript _script = new WeaponMethodScript();

        private static WeaponMethodPullBall _pullBall = new WeaponMethodPullBall();

        private static WeaponMethodClone _clone = new WeaponMethodClone();

        private static WeaponMethodDiagonal _diagonal = new WeaponMethodDiagonal();



        private static List<IWeaponMethod> _methodList = new List<IWeaponMethod>
        {
            _straight,
            _spread,
            _radial,
            _bounce,
            _cone,
            _homing,
            _wave,
            _lance,
            _lob,
            _boomerang,
            _beamHold,
            _lockBeam,
            _orbit,
            _drop,
            _script,
            _pullBall,
            _clone,
            _diagonal,
        };

        public const int MaxPatternDepth = 2;

        private static Dictionary<string, IWeaponMethod> _methodPathDict = new Dictionary<string, IWeaponMethod>(64);

        private static Dictionary<string, string> _pathNameDict = new Dictionary<string, string>(64);

        private static List<IWeaponMethodRenderSource> _renderSourceList = BuildRenderSources();

        public static void Setup(CombatContext context)
        {
            BuildPathMap();
            for(int i = 0; i < _methodList.Count; ++i)
            {
                _methodList[i].Setup(context);
            }
        }

        public static void Tick(CombatContext context, DamageSystem damage, float dt)
        {
            for(int i = 0; i < _methodList.Count; ++i)
            {
                _methodList[i].Tick(context, damage, dt);
            }
        }


        public static bool FireMethod(CombatContext context, DamageSystem damage, string methodPath,
            string visualPath, WeaponFireRequest req)
        {
            var handler = Get(methodPath);
            if (handler == null)
            {
                return false;
            }

            req.MethodPath = methodPath;
            req.VisualPath = visualPath;
            handler.Fire(context, damage, req);
            return true;
        }

        public static void FireChildPattern(CombatContext context, DamageSystem damage, string patternPath,
            float x, float y, float angle, float dmg, string source, int depth)
        {
            if (depth > MaxPatternDepth)
            {
                return;
            }
            var req = new WeaponFireRequest();
            req.X = x;
            req.Y = y;
            req.Angle = angle;
            req.Dmg = dmg;
            req.Count = 1;
            req.Source = source;
            req.Level = 1;
            req.Depth = depth;
            if (ContainsMethodPath(patternPath) == false)
            {
                req.MasterCode = patternPath;
                ((IWeaponMethod)_script).Fire(context, damage, req);
                return;
            }
            req.MethodPath = patternPath;
            Get(patternPath).Fire(context, damage, req);
        }

        public static bool ApplyMotionStage(Projectile projectile)
        {
            return _script.ApplyStage(projectile);
        }

        public static void CollectRenderables(List<MethodRenderItem> output)
        {
            if (output == null)
            {
                return;
            }
            output.Clear();
            for(int i = 0; i < _renderSourceList.Count; ++i)
            {
                _renderSourceList[i].Collect(output);
            }
        }

        public static Enemy BeamHeld(CombatSkill skill)
        {
            return _beamHold.Held(skill);
        }

        public static void Bolts(CombatSkill skill, List<HomingBolt> output)
        {
            _homing.Bolts(skill, output);
        }

        public static IWeaponMethod Get(string methodPath)
        {
            if (string.IsNullOrEmpty(methodPath))
            {
                return null;
            }
            if (_methodPathDict.Count == 0)
            {
                BuildPathMap();
            }
            if (_methodPathDict.TryGetValue(methodPath, out var method))
            {
                return method;
            }
            Log.Error($"[WeaponMethods] 어느 WeaponMethod 표에도 없는 MethodPath 다: {methodPath}");
            return null;
        }

        public static string NameOf(string methodPath)
        {
            if (_methodPathDict.Count == 0)
            {
                BuildPathMap();
            }
            return _pathNameDict.TryGetValue(methodPath, out var name) ? name : methodPath;
        }

        public static bool ContainsMethodPath(string methodPath)
        {
            if (string.IsNullOrEmpty(methodPath))
            {
                return false;
            }
            if (_methodPathDict.Count == 0)
            {
                BuildPathMap();
            }
            return _methodPathDict.ContainsKey(methodPath);
        }

        private static void BuildPathMap()
        {
            var root = GameRoot.Instance;
            if (root == null)
            {
                return;
            }

            _methodPathDict.Clear();
            _pathNameDict.Clear();

            Map(root.WeaponMethodStraightDataContainer.AllValueList, row => row.FilePath, row => row.Name, _straight);
            Map(root.WeaponMethodSpreadDataContainer.AllValueList, row => row.FilePath, row => row.Name, _spread);
            Map(root.WeaponMethodRadialDataContainer.AllValueList, row => row.FilePath, row => row.Name, _radial);
            Map(root.WeaponMethodBounceDataContainer.AllValueList, row => row.FilePath, row => row.Name, _bounce);
            Map(root.WeaponMethodConeDataContainer.AllValueList, row => row.FilePath, row => row.Name, _cone);
            Map(root.WeaponMethodHomingDataContainer.AllValueList, row => row.FilePath, row => row.Name, _homing);
            Map(root.WeaponMethodWaveDataContainer.AllValueList, row => row.FilePath, row => row.Name, _wave);
            Map(root.WeaponMethodLanceDataContainer.AllValueList, row => row.FilePath, row => row.Name, _lance);
            Map(root.WeaponMethodLobDataContainer.AllValueList, row => row.FilePath, row => row.Name, _lob);
            Map(root.WeaponMethodBoomerangDataContainer.AllValueList, row => row.FilePath, row => row.Name, _boomerang);
            Map(root.WeaponMethodBeamHoldDataContainer.AllValueList, row => row.FilePath, row => row.Name, _beamHold);
            Map(root.WeaponMethodLockBeamDataContainer.AllValueList, row => row.FilePath, row => row.Name, _lockBeam);
            Map(root.WeaponMethodOrbitDataContainer.AllValueList, row => row.FilePath, row => row.Name, _orbit);
            Map(root.WeaponMethodDropDataContainer.AllValueList, row => row.FilePath, row => row.Name, _drop);
            Map(root.WeaponMethodPullBallDataContainer.AllValueList, row => row.FilePath, row => row.Name, _pullBall);
            Map(root.WeaponMethodCloneDataContainer.AllValueList, row => row.FilePath, row => row.Name, _clone);
            Map(root.WeaponMethodDiagonalDataContainer.AllValueList, row => row.FilePath, row => row.Name, _diagonal);

        }

        private static void Map<TData>(IReadOnlyList<TData> rows, Func<TData, string> filePathOf,
            Func<TData, string> nameOf, IWeaponMethod method)
        {
            if (rows == null)
            {
                return;
            }
            for(int i = 0; i < rows.Count; ++i)
            {
                var filePath = filePathOf(rows[i]);
                if (string.IsNullOrEmpty(filePath))
                {
                    continue;
                }
                if (_methodPathDict.TryGetValue(filePath, out var existing))
                {
                    if (existing != method)
                    {
                        Log.Error($"[WeaponMethods] MethodPath '{filePath}' 가 표 두 곳에 있다");
                    }
                    continue;
                }
                _methodPathDict.Add(filePath, method);
                _pathNameDict[filePath] = nameOf(rows[i]);
            }
        }

        private static List<IWeaponMethodRenderSource> BuildRenderSources()
        {
            var list = new List<IWeaponMethodRenderSource>(_methodList.Count);
            for(int i = 0; i < _methodList.Count; ++i)
            {
                if (_methodList[i] is IWeaponMethodRenderSource source)
                {
                    list.Add(source);
                }
            }
            return list;
        }
    }
}
