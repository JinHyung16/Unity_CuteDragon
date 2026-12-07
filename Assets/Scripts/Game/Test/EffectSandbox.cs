#if UNITY_EDITOR
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Game.UIFramework;
using Game.World;
using UnityEngine;

namespace Game.Test
{
    public static class EffectSandbox
    {
        public static int BootStage = 1;

        public static int BootElpisId;

        private static readonly List<AugmentKindType> _orderList = new List<AugmentKindType>(32);

        private static readonly Dictionary<AugmentKindType, int> _kindTypeStageDict = new Dictionary<AugmentKindType, int>(32);

        private static readonly List<int> _breakthroughList = new List<int>(32);

        private static readonly Dictionary<int, int> _idUpgradeDict = new Dictionary<int, int>(32);

        public static bool IsReady => Application.isPlaying && GameManager.IsValidInstance && GameManager.Instance.IsBootstrapped;

        public static CombatContext Context => IsReady ? GameManager.Instance.CombatMgr.Context : null;

        public static bool IsRunning
        {
            get
            {
                var context = Context;
                return context != null && context.Sandbox;
            }
        }

        public static bool IsLoading
        {
            get
            {
                var combat = BaseManagement.Get<CombatManagement>();
                return combat != null && combat.IsLoading;
            }
        }

        public static string Start(int stage, int elpisId, bool reload, bool keepSkills = true)
        {
            if (IsReady == false)
            {
                return "Play 로 들어간 뒤 실행한다";
            }
            if (IsLoading)
            {
                return "로딩이 끝난 뒤 다시 누른다";
            }

            var gm = GameManager.Instance;
            var root = GameRoot.Instance;
            if (root.StageDataContainer.GetByNumber(stage) == null)
            {
                return $"스테이지 {stage} 를 찾지 못했다";
            }
            if (elpisId != 0 && root.ElpisDataContainer.Get(elpisId) == null)
            {
                return $"히어로 {elpisId} 를 찾지 못했다";
            }

            var previous = Context;
            var running = previous != null && previous.Sandbox;
            var keep = running && keepSkills;
            var basicAttack = running == false || previous.SandboxBasicAttack;
            if (keep)
            {
                Capture(previous.Augment);
            }

            BaseManagement.Get<ResultManagement>()?.CloseResult();
            var combat = BaseManagement.Get<CombatManagement>();
            combat.LeaveCombat();
            gm.ElpisMgr.SetSandboxElpis(elpisId);
            if (reload)
            {
                combat.DiscardRenderer();
                CombatPrefabs.ClearCache();
            }

            gm.CombatMgr.EnterSandbox(stage);
            var context = Context;
            context.SandboxBasicAttack = basicAttack;
            if (keep)
            {
                Restore(context);
            }
            combat.EnterCombat();
            return $"스테이지 {stage} · {ElpisName(elpisId)} 시작";
        }

        public static string SpawnWave(int phaseNumber)
        {
            if (IsRunning == false)
            {
                return "샌드박스가 돌고 있지 않다";
            }
            var count = GameManager.Instance.CombatMgr.SpawnSandboxWave(phaseNumber);
            return count > 0 ? $"{phaseNumber} 단계 적 {count} 마리" : $"{phaseNumber} 단계에 소환할 적이 없다";
        }

        public static string SpawnElite(int phaseNumber)
        {
            if (IsRunning == false)
            {
                return "샌드박스가 돌고 있지 않다";
            }
            var count = GameManager.Instance.CombatMgr.SpawnSandboxElite(phaseNumber);
            return count > 0 ? $"{phaseNumber} 단계 엘리트 소환" : $"{phaseNumber} 단계에 엘리트가 없다";
        }

        public static string ForceTankTraits(bool roll)
        {
            if (IsRunning == false)
            {
                return "샌드박스가 돌고 있지 않다";
            }
            var list = Context.EnemyList;
            var count = 0;
            for(int i = 0; i < list.Count; ++i)
            {
                var e = list[i];
                if (e.Dead || e.Type != EnemyType.Tank)
                {
                    continue;
                }
                e.WaveMob = true;
                e.VertGroup = 1;
                e.DragonColor = count % 2 == 0 ? DragonColorType.Brown : DragonColorType.Red;
                e.BehaviorOn = true;
                e.Behavior = roll ? EnemyBehaviorType.TankRoll : EnemyBehaviorType.TankAccelerate;
                e.TraitStep = 0;
                e.SlotRow = 0;
                e.SlotColumn = count;
                count++;
            }
            return $"탱커 {count} 마리에 {(roll ? "굴림" : "가속")} 강제";
        }

        public static string SetUltimateGauge(float ratio)
        {
            if (IsRunning == false)
            {
                return "샌드박스가 돌고 있지 않다";
            }
            var full = GameRoot.Instance.UltimateConfigDataContainer.Data.GaugeFull;
            GameManager.Instance.ElpisMgr.Run.Gauge = (float)(full * Mathf.Clamp01(ratio));
            return $"필살기 게이지 {ratio:P0}";
        }

        public static string AddBreakthrough(int breakthroughId)
        {
            if (IsRunning == false)
            {
                return "샌드박스가 돌고 있지 않다";
            }
            Context.Augment.BreakthroughSet.Add(breakthroughId);
            CombatAugmentStats.Refresh(Context);
            return $"돌파 {breakthroughId} 추가";
        }

        public static string SpawnKamikaze(int count)
        {
            if (IsRunning == false)
            {
                return "샌드박스가 돌고 있지 않다";
            }
            return $"자폭병 {GameManager.Instance.CombatMgr.SpawnSandboxKamikaze(count)} 마리 소환 후 폭발 시작";
        }

        public static string ForceKamikaze()
        {
            if (IsRunning == false)
            {
                return "샌드박스가 돌고 있지 않다";
            }
            var list = Context.EnemyList;
            var count = 0;
            for(int i = 0; i < list.Count; ++i)
            {
                var e = list[i];
                if (e.Dead || e.Type != EnemyType.Kamikaze)
                {
                    continue;
                }
                e.BehaviorOn = true;
                e.Behavior = EnemyBehaviorType.KamikazeStraight;
                KamikazeEnemies.Prime(Context, e);
                count++;
            }
            return $"자폭병 {count} 마리 폭발 시작";
        }

        public static string HurtPlayer(float ratio)
        {
            if (IsRunning == false)
            {
                return "샌드박스가 돌고 있지 않다";
            }
            GameManager.Instance.CombatMgr.SandboxHurtPlayer(ratio);
            return $"플레이어 체력 {ratio:P0} 피해";
        }

        public static string SpawnLegion(int variant)
        {
            return IsRunning ? GameManager.Instance.CombatMgr.SpawnSandboxLegion(variant) : "샌드박스가 돌고 있지 않다";
        }

        public static string ClearEnemies()
        {
            if (IsRunning == false)
            {
                return "샌드박스가 돌고 있지 않다";
            }
            GameManager.Instance.CombatMgr.ClearSandboxEnemies();
            return "적을 모두 지웠다";
        }

        public static void SetBasicAttack(bool on)
        {
            if (IsRunning)
            {
                Context.SandboxBasicAttack = on;
            }
        }

        public static bool Has(AugmentKindType kind)
        {
            return IsRunning && CombatAugments.Has(Context, kind);
        }

        public static void Grant(AugmentKindType kind)
        {
            if (IsRunning == false || CombatAugments.Has(Context, kind))
            {
                return;
            }
            CombatAugments.Grant(Context, AugmentChoice.Of(AugmentChoiceType.Skill, kind));
        }

        public static void Revoke(AugmentKindType kind)
        {
            if (IsRunning == false)
            {
                return;
            }
            CombatAugments.Revoke(Context, kind);
        }

        public static int UpgradesOf(int upgradeId)
        {
            return IsRunning ? CombatAugments.UpgradesOf(Context, upgradeId) : 0;
        }

        public static void AddUpgrade(AugmentKindType kind, int upgradeId, int delta)
        {
            if (IsRunning == false)
            {
                return;
            }
            if (delta > 0)
            {
                Grant(kind);
                CombatAugments.Grant(Context, AugmentChoice.OfUpgrade(kind, upgradeId));
                return;
            }
            var upgrades = Context.Augment.IdUpgradeDict;
            if (upgrades.TryGetValue(upgradeId, out var picks) == false)
            {
                return;
            }
            if (picks <= 1)
            {
                upgrades.Remove(upgradeId);
            }
            else
            {
                upgrades[upgradeId] = picks - 1;
            }
            CombatAugmentStats.Refresh(Context);
        }

        public static void Fire(AugmentKindType kind)
        {
            if (IsRunning == false)
            {
                return;
            }
            var skill = CombatSkills.Get(Context, kind);
            if (skill == null)
            {
                return;
            }
            skill.Cooldown = 0f;
            for(int i = 0; i < skill.ModuleList.Count; ++i)
            {
                if (skill.ModuleList[i].Data.SkillTriggerType == SkillTriggerType.Timer)
                {
                    skill.ModuleList[i].Cooldown = 0f;
                }
            }
        }

        private static void Capture(CombatAugmentState state)
        {
            _orderList.Clear();
            _orderList.AddRange(state.OrderList);
            _kindTypeStageDict.Clear();
            foreach (var pair in state.KindTypeStageDict)
            {
                _kindTypeStageDict[pair.Key] = pair.Value;
            }
            _breakthroughList.Clear();
            _breakthroughList.AddRange(state.BreakthroughSet);
            _idUpgradeDict.Clear();
            foreach (var pair in state.IdUpgradeDict)
            {
                _idUpgradeDict[pair.Key] = pair.Value;
            }
        }

        private static void Restore(CombatContext context)
        {
            var state = context.Augment;
            state.OrderList.AddRange(_orderList);
            foreach (var pair in _kindTypeStageDict)
            {
                state.KindTypeStageDict[pair.Key] = pair.Value;
            }
            for(int i = 0; i < _breakthroughList.Count; ++i)
            {
                state.BreakthroughSet.Add(_breakthroughList[i]);
            }
            foreach (var pair in _idUpgradeDict)
            {
                state.IdUpgradeDict[pair.Key] = pair.Value;
            }
            CombatAugmentStats.Refresh(context);
        }

        private static string ElpisName(int elpisId)
        {
            var id = elpisId != 0 ? elpisId : GameManager.Instance.ElpisMgr.EquippedId;
            var elpis = GameRoot.Instance.ElpisDataContainer.Get(id);
            return elpis != null ? elpis.Name : "히어로 없음";
        }
    }
}
#endif
