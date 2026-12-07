using Game.Combat;
using Game.Core;
using System.Collections.Generic;
using UnityEngine;

namespace Game.UI
{
    public static class CombatHelper
    {
        public static bool IsRunning
        {
            get
            {
                return GameManager.Instance.CombatMgr.IsRunning;
            }
        }

        public static double GetPurifyRemain()
        {
            var ctx = GetContext();
            return ctx != null && StagePurify.Active(ctx) ? StagePurify.Of(ctx) : -1d;
        }

        public static void GetWaveProgress(out int wave, out int total)
        {
            wave = 0;
            total = 0;
            var ctx = GetContext();
            if (ctx == null || StagePurify.Active(ctx) == false)
            {
                return;
            }
            total = GameManager.Instance.ChartMgr.NodeList.Count;
            var stage = StagePurify.StageOf();
            if (stage.FinalPhaseNumber > 0
                && GameRoot.Instance.StagePhaseDataContainer.Get(stage.Id, stage.FinalPhaseNumber).PhaseType != ChartNodeType.Battle)
            {
                total++;
            }
            wave = Mathf.Clamp(ctx.Chart.WaveNumber, 1, total);
        }

        public static double GetLegionSeconds()
        {
            var ctx = GetContext();
            if (ctx == null || LegionBossCombat.TimeLimit(ctx) <= 0d)
            {
                return -1d;
            }
            var list = ctx.EnemyList;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].Dead == false && list[i].LegionBoss != null)
                {
                    return Mathf.Max(0f, (float)LegionBossCombat.TimeLeft(ctx, list[i].LegionBoss));
                }
            }
            return -1d;
        }

        public static WaveMarkType GetWaveMark(int wave, bool withSupply)
        {
            var ctx = GetContext();
            var nodes = GameManager.Instance.ChartMgr.NodeList;
            if (ctx == null || nodes == null || wave < 1 || wave > nodes.Count)
            {
                return WaveMarkType.None;
            }
            var root = GameRoot.Instance;
            var node = nodes[wave - 1];
            if (node.Type == ChartNodeType.Legion)
            {
                return WaveMarkType.LegionBoss;
            }
            var phase = root.StagePhaseDataContainer.Get(GameManager.Instance.ChartMgr.StageId, node.Floor + 1);
            if ((phase != null && phase.DivisionBossCount > 0) || root.StagePhaseTypeDataContainer.Get(node.Type).EliteCount > 0)
            {
                return WaveMarkType.DivisionBoss;
            }
            var chart = ctx.Chart;
            if (chart.BackDivisionWave > 0 && chart.BackDivisionWave == wave)
            {
                return WaveMarkType.DivisionBoss;
            }
            if (withSupply && (chart.SupplySlimeWave == wave || chart.SupplySlimeSecondWave == wave || chart.SupplySlimeExtraWave == wave))
            {
                return WaveMarkType.Supply;
            }
            return WaveMarkType.None;
        }

        public static PlayerState GetShownPlayer()
        {
            var ctx = GetContext();
            if (ctx == null || ctx.Over || ctx.Augment.Downed)
            {
                return null;
            }
            var player = ctx.PlayerState;
            return player != null && player.MaxHp > 0f ? player : null;
        }

        public static double GetGoldRun()
        {
            var ctx = GetContext();
            return ctx != null ? ctx.Run.Gold : 0;
        }

        public static int GetMaxSweep()
        {
            var ctx = GetContext();
            return ctx != null ? ctx.Run.MaxSweep : 0;
        }

        public static int GetKills()
        {
            var ctx = GetContext();
            return ctx != null ? ctx.Run.Kills : 0;
        }

        public static bool UltimateShown()
        {
            var ctx = GetContext();
            return ctx == null || Game.Combat.CombatTutorials.UltimateShown(ctx);
        }

        public static bool IsUltimateGuided()
        {
            var ctx = GetContext();
            return ctx != null && ctx.Field.UltimateGuided;
        }

        public static string GetNotice(out float age)
        {
            var ctx = GetContext();
            if (ctx == null || ctx.Over || ctx.Field.NoticeHold || ctx.Field.BannerHold || ctx.Field.NoticeList.Count == 0
                || (Game.UIFramework.BaseManagement.Get<Game.UI.TutorialManagement>()?.IsTalking ?? false))
            {
                age = 0f;
                return null;
            }
            age = ctx.Field.NoticeAge;
            return ctx.Field.NoticeList[0];
        }

        public static int GetCombo()
        {
            var ctx = GetContext();
            return ctx != null ? ctx.Run.Combo : 0;
        }

        public static int GetMaxCombo()
        {
            var ctx = GetContext();
            return ctx != null ? ctx.Run.MaxCombo : 0;
        }

        public static void CollectLiveDamage(List<RunDamage> into)
        {
            into.Clear();
            var ctx = GetContext();
            if (ctx != null)
            {
                ctx.DamageLog.CollectRun(ctx, into);
            }
        }

        public static RunResult GetLastResult()
        {
            var combat = GetCombat();
            return combat != null ? combat.LastResult : null;
        }

        private static CombatManager GetCombat()
        {
            var gm = GameManager.Instance;
            return gm.CombatMgr;
        }

        public static Sprite GetSkillIcon(CombatSkillType skillType)
        {
            var skills = GameRoot.Instance.CombatSkillDataContainer;
            var row = skillType == CombatSkillType.ElpisUltimate
                ? skills.Get(ElpisHelper.CombatSkillIdOf(ElpisHelper.GetEquippedId()))
                : skills.GetByType(skillType);
            return SpriteLoaders.Instance.Get(row.IconPath);
        }

        private static readonly Vector3[] _cornerArray = new Vector3[4];

        public static bool ElpisOverlaps(RectTransform area, Camera uiCamera)
        {
            var ctx = GetContext();
            if (ctx == null || ctx.Field.On == false)
            {
                return false;
            }
            area.GetWorldCorners(_cornerArray);
            var a = Game.World.CombatWorldSpace.FromScreen(RectTransformUtility.WorldToScreenPoint(uiCamera, _cornerArray[0]), Screen.width, Screen.height);
            var b = Game.World.CombatWorldSpace.FromScreen(RectTransformUtility.WorldToScreenPoint(uiCamera, _cornerArray[2]), Screen.width, Screen.height);
            var half = GameRoot.Instance.CombatConfigDataContainer.Data.BattleEdgeMargin;
            var p = ctx.PlayerState;
            return p.X + half > Mathf.Min(a.x, b.x) && p.X - half < Mathf.Max(a.x, b.x)
                && p.Y + half > Mathf.Min(a.y, b.y) && p.Y - half < Mathf.Max(a.y, b.y);
        }

        public static void PublishHudTop(RectTransform band, Camera uiCamera)
        {
            band.GetWorldCorners(_cornerArray);
            var bottom = Game.World.CombatWorldSpace.FromScreen(RectTransformUtility.WorldToScreenPoint(uiCamera, _cornerArray[0]), Screen.width, Screen.height);
            var top = Game.World.CombatWorldSpace.CameraY - CombatContext.VisibleHeight * 0.5f;
            Game.World.CombatWorldSpace.HudTopInset = Mathf.Max(0f, bottom.y - top);
        }

        private static CombatContext GetContext()
        {
            return GameManager.Instance.CombatMgr.Context;
        }
    }
}
