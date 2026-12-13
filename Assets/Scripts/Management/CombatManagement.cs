using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Combat;
using Game.Core;
using Game.System;
using Game.Utility;
using Game.UIFramework;
using Game.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.UI
{
    public class CombatManagement
        : GameBaseManagement
        , IUpdate
        , ILateUpdate
        , CombatWindow.IListener
        , PausePopup.IListener
        , LevelUpPopup.IListener
        , RevivePopup.IListener
        , SupplyRoulettePopup.IListener
    {
        private static Color BannerClear => ColorHelper.Get(ColorType.CombatBannerClear);

        private static Color BannerLost => ColorHelper.Get(ColorType.CombatBannerLost);

        private Transform _objectRoot;

        private bool _inCombat;

        private bool _paused;
        private double _resumeLeft;

        private bool _supplyFlightSet;

        private bool _loading;

        private bool _covered;

        private bool _prefabsReady;

        private int _loadSerial;

        private int _bannerSerial;

        private int _warnBandSerial;

        private bool _overBannerShown;

        private bool _revealing;

        private bool _revealDone;

        private const float EndBannerSeconds = 1.2f;

        private bool _bannerAfterReveal;

        private float _endBannerAt;

        private bool _guidePending;
        private float _guideOpenedAt;

        private bool _guiding;

        private int _idleKills = -1;

        private float _idleAt;

        private bool _cardGuiding;

        private bool _cardTalkWait;

        private float _cardTalkReadyAt = -1f;

        private bool _cardDoneTalk;



        private bool _crowdPending;

        private bool _crowdFilled;

        private bool _introPending;

        private bool _crowdGuiding;
        private bool _slimeGuiding;
        private bool _slimeTalking;
        private RectTransform _slimeAnchor;
        private Enemy _slimeGuideEnemy;
        private float _slimeGuideAt;

        private bool _talkPending;


        private JoystickWindow _joystick;

        private CombatRenderer _renderer;

        public bool IsLoading => _loading;

        public bool InCombat => _inCombat;


        public void OpenCombatWindow()
        {
            _paused = false;
            _resumeLeft = 0d;

            var window = GetWindow(CombatWindow.Key);
            if (window != null && window.IsOpen() == false)
            {
                window.Open(this);
            }

            _joystick = GetWindow(JoystickWindow.Key);
            if (_joystick != null && _joystick.IsOpen() == false)
            {
                _joystick.Open();
            }
        }

        public void OpenPausePopup()
        {
            _paused = true;
            if (_resumeLeft > 0d)
            {
                _resumeLeft = 0d;
                GetWindow(CombatWindow.Key).SetCountdown(0);
            }
            GameManager.Instance.CombatMgr.SetPaused(true);
            if (_joystick != null)
            {
                _joystick.ResetStick();
            }

            var popup = GetWindow(PausePopup.Key);
            if (popup == null || popup.IsOpen())
            {
                return;
            }
            popup.Open(this);
        }

        public void OpenLevelUpPopup()
        {
            _paused = true;
            var combatMgr = GameManager.Instance.CombatMgr;
            combatMgr.SetPaused(true);
            if (_joystick != null)
            {
                _joystick.ResetStick();
            }
            combatMgr.DraftAugments();

            var popup = GetWindow(LevelUpPopup.Key);
            if (popup.IsOpen())
            {
                popup.Refresh();
                return;
            }
            SoundHelper.Play(SoundEffectType.LevelUp);
            if (AugmentHelper.GuideHint() == LocalKey.Guide_PickCard && TutorialHelper.IsPending(TutorialType.FirstLevelUpPickTalk))
            {
                if (_guiding)
                {
                    EndControlGuide();
                }
                popup.Open(this);
                _cardTalkWait = true;
                combatMgr.Context.Field.NoticeHold = true;
                return;
            }
            popup.Open(this);
            if (AugmentHelper.GuideHint() == LocalKey.Guide_PickCard)
            {
                PointGuideCard();
            }
        }

        private void PointGuideCard()
        {
            if (_guiding)
            {
                EndControlGuide();
            }
            _cardGuiding = true;
            if (TutorialHelper.IsPending(TutorialType.FirstLevelUpPickTalk))
            {
                Get<TutorialManagement>().Talk(TutorialType.FirstLevelUpPickTalk, null, true);
            }
        }

        private void PointGuidedCard()
        {
            var index = CombatTutorials.GuidedCardIndex(GameManager.Instance.CombatMgr.Context);
            Get<TutorialManagement>().PointAt(GetWindow(LevelUpPopup.Key).CardRect(index));
        }

        private static void HoldGuideHint(LocalKey hint)
        {
            var save = GameManager.Instance.SaveMgr;
            switch (hint)
            {
                case LocalKey.Guide_PickCard:
                    save.HoldRunTutorial(TutorialType.FirstLevelUp);
                    return;
                case LocalKey.Guide_SameSkill:
                    save.HoldRunTutorial(TutorialType.SameSkillRepick);
                    return;
                case LocalKey.Guide_Breakthrough:
                    save.HoldRunTutorial(TutorialType.FirstBreakthroughCard);
                    return;
            }
        }

        void LevelUpPopup.IListener.OnPickAugment(int index)
        {
            HoldGuideHint(AugmentHelper.GuideHint());
            GameManager.Instance.CombatMgr.Context.Field.NoticeHold = false;
            GameManager.Instance.CombatMgr.Context.Field.NoticeAge = 0f;
            GameManager.Instance.CombatMgr.Context.Field.LevelUpPickedAt = Time.unscaledTime;
            if (_cardGuiding)
            {
                _cardGuiding = false;
                _cardDoneTalk = true;
                Get<TutorialManagement>().EndTalk();
                Get<TutorialManagement>().HidePointer();
            }
            var combatMgr = GameManager.Instance.CombatMgr;
            combatMgr.PickAugment(index);
            AfterPick(combatMgr);
        }

        void LevelUpPopup.IListener.OnPickPair(int first, int second)
        {
            var field = GameManager.Instance.CombatMgr.Context.Field;
            field.NoticeHold = false;
            field.NoticeAge = 0f;
            field.LevelUpPickedAt = Time.unscaledTime;
            var combatMgr = GameManager.Instance.CombatMgr;
            combatMgr.PickPair(first, second);
            AfterPick(combatMgr);
        }

        private void AfterPick(CombatManager combatMgr)
        {
            if (AugmentHelper.IsBranching())
            {
                GetWindow(LevelUpPopup.Key).Refresh();
                return;
            }
            if (AugmentHelper.HasPendingLevelUp() && LevelUpAllowed(combatMgr.Context))
            {
                combatMgr.DraftAugments();
                GetWindow(LevelUpPopup.Key).Refresh();
                return;
            }
            GetWindow(LevelUpPopup.Key).ForcedClose();
            if (AugmentHelper.HasPendingSupply())
            {
                OpenSupplyRoulette();
                return;
            }
            if (_cardDoneTalk)
            {
                _cardDoneTalk = false;
                CombatTutorials.Notice(combatMgr.Context, CombatNoticeType.LevelUpDone);
            }
            _paused = false;
            combatMgr.SetPaused(false);
        }

        private void OpenSupplyRoulette()
        {
            _paused = true;
            var combatMgr = GameManager.Instance.CombatMgr;
            combatMgr.SetPaused(true);
            if (_joystick != null)
            {
                _joystick.ResetStick();
            }
            combatMgr.DraftSupply();
            if (AugmentHelper.GetSupplyCount() == 0)
            {
                combatMgr.AcquireSupply();
                _paused = false;
                combatMgr.SetPaused(false);
                return;
            }
            GetWindow(SupplyRoulettePopup.Key).Open(this);
        }

        bool SupplyRoulettePopup.IListener.OnCardsLaid(Action onDone)
        {
            var field = GameManager.Instance.CombatMgr.Context.Field;
            if (field.SupplyGuide == false || TutorialHelper.IsPending(TutorialType.FirstSupplyPickTalk) == false)
            {
                return false;
            }
            field.SupplyGuide = false;
            Get<TutorialManagement>().Talk(TutorialType.FirstSupplyPickTalk, onDone);
            return true;
        }

        void SupplyRoulettePopup.IListener.OnAcquire()
        {
            var combatMgr = GameManager.Instance.CombatMgr;
            combatMgr.AcquireSupply();
            var popup = GetWindow(SupplyRoulettePopup.Key);
            if (AugmentHelper.HasPendingLevelUp() && LevelUpAllowed(combatMgr.Context))
            {
                popup.ForcedClose();
                OpenLevelUpPopup();
                return;
            }
            if (AugmentHelper.HasPendingSupply())
            {
                popup.CloseImmediate();
                OpenSupplyRoulette();
                return;
            }
            popup.ForcedClose();
            _paused = false;
            combatMgr.SetPaused(false);
        }

        void LevelUpPopup.IListener.OnTapAugment(Vector2 screenPoint, string nameText, TooltipRowEntry[] rows)
        {
            ShowTooltip(screenPoint, nameText, rows);
        }

        void LevelUpPopup.IListener.OnTapSkill(Vector2 screenPoint, string nameText, string descriptionText)
        {
            ShowTooltip(screenPoint, nameText, descriptionText);
        }

        void LevelUpPopup.IListener.OnReroll()
        {
            var combatMgr = GameManager.Instance.CombatMgr;
            if (combatMgr.RerollAdsLeft > 0)
            {
                GameManager.Instance.AdMgr.ShowRewarded(HandleRerollAd);
                return;
            }
            var popup = GetWindow(LevelUpPopup.Key);
            if (combatMgr.RerollWithTicket(popup.PairKeepRow))
            {
                popup.Refresh(true);
            }
        }

        private void HandleRerollAd(bool watched)
        {
            var popup = GetWindow(LevelUpPopup.Key);
            if (watched == false || popup.IsOpen() == false)
            {
                return;
            }
            if (GameManager.Instance.CombatMgr.RerollWithAd(popup.PairKeepRow))
            {
                popup.Refresh(true);
            }
        }

        private void OpenRevivePopup()
        {
            if (AugmentHelper.CanAdRevive() == false && AugmentHelper.CanDiamondRevive() == false)
            {
                GameManager.Instance.CombatMgr.GiveUpRevive();
                return;
            }
            _paused = true;
            GameManager.Instance.CombatMgr.SetPaused(true);
            if (_joystick != null)
            {
                _joystick.ResetStick();
            }
            GetWindow(RevivePopup.Key).Open(this);
        }

        void RevivePopup.IListener.OnClickAdRevive()
        {
            var popup = GetWindow(RevivePopup.Key);
            popup.SetWaiting(true);
            GameManager.Instance.AdMgr.ShowRewarded(HandleReviveAdResult);
        }

        void RevivePopup.IListener.OnClickDiamondRevive()
        {
            var popup = GetWindow(RevivePopup.Key);
            if (AugmentHelper.HasDiamondForRevive() == false)
            {
                popup.ShowDiamondShort();
                return;
            }
            var combatMgr = GameManager.Instance.CombatMgr;
            if (combatMgr.DiamondRevive() == false)
            {
                return;
            }
            popup.ForcedClose();
            _paused = false;
            combatMgr.SetPaused(false);
        }

        void RevivePopup.IListener.OnClickGiveUpRevive()
        {
            GetWindow(RevivePopup.Key).ForcedClose();
            _paused = false;
            var combatMgr = GameManager.Instance.CombatMgr;
            combatMgr.SetPaused(false);
            combatMgr.GiveUpRevive();
        }

        private void HandleReviveAdResult(bool rewarded)
        {
            var popup = GetWindow(RevivePopup.Key);
            if (rewarded == false)
            {
                popup.SetWaiting(false);
                popup.ShowAdFailed();
                return;
            }
            popup.ForcedClose();
            _paused = false;
            var combatMgr = GameManager.Instance.CombatMgr;
            combatMgr.SetPaused(false);
            combatMgr.AdRevive();
        }

        protected override void OnDispose()
        {
            if (_renderer != null)
            {
                Destroy(_renderer.gameObject);
                _renderer = null;
            }
        }

        protected override void AddWindows()
        {
            base.AddWindows();
            RegisterWindow(CombatWindow.Key, WindowType.Normal);
            RegisterWindow(JoystickWindow.Key, WindowType.Joystick);
            RegisterWindow(PausePopup.Key, WindowType.Modal);
            RegisterWindow(ElementMatchupPopup.Key, WindowType.Modal);
            RegisterWindow(LevelUpPopup.Key, WindowType.Modal);
            RegisterWindow(RevivePopup.Key, WindowType.Modal);
            RegisterWindow(SupplyRoulettePopup.Key, WindowType.Modal);
            RegisterWindow(LoadingWindow.Key, WindowType.GlobalPopup);
            RegisterWindow(CombatWarnBandWindow.Key, WindowType.Toast);
            RegisterWindow(CombatBannerWindow.Key, WindowType.Toast);
            RegisterWindow(GuideWindow.Key, WindowType.Toast);
        }

        public void EnterCombat()
        {
            if (_inCombat || _loading)
            {
                return;
            }
            GameManager.Instance.SoundMgr.PlayBgm(BackgroundMusicType.Battle);
            OpenLoadingWindow();
        }

        private void BeginCombat()
        {
            _inCombat = true;
            _overBannerShown = false;
            _revealing = false;
            _revealDone = false;
            _bannerAfterReveal = false;
            _endBannerAt = 0f;

            Get<LobbyManagement>()?.CloseLobbyContents();
            OpenCombatWindow();
            BeginRendering();
        }

        public void LeaveCombat()
        {
            if (_inCombat == false)
            {
                return;
            }
            _inCombat = false;

            EndRendering();
            ForceCloseWindow(CombatWarnBandWindow.Key);
            ForceCloseWindow(CombatBannerWindow.Key);
            ForceCloseWindow(GuideWindow.Key);
            ForceCloseWindow(ElementMatchupPopup.Key);
            _guidePending = false;
            _guiding = false;
            _idleKills = -1;
            _cardGuiding = false;
            _cardTalkWait = false;
            _cardTalkReadyAt = -1f;
            _cardDoneTalk = false;
            var holdContext = GameManager.Instance.CombatMgr.Context;
            if (holdContext != null)
            {
                holdContext.Field.NoticeHold = false;
            }
            _crowdPending = false;
            _introPending = false;
            _crowdGuiding = false;
            _slimeGuiding = false;
            GetWindow(CombatWindow.Key).SetGuideAbove(-1);
            _talkPending = false;
            Get<TutorialManagement>().HidePointer();
            CloseWindow(PausePopup.Key);
            GetWindow(LevelUpPopup.Key).ForcedClose();
            GetWindow(RevivePopup.Key).ForcedClose();
            GetWindow(SupplyRoulettePopup.Key).ForcedClose();
            CloseWindow(CombatWindow.Key);

            ForceCloseWindow(JoystickWindow.Key);
            _joystick = null;
            EndLoading();
            GameManager.Instance.CombatMgr.ExitCombat();
        }

        private void UpdateRequestedBanner(CombatContext context)
        {
            var fx = context.Fx;
            if (_loading || fx.BannerSerial == _bannerSerial)
            {
                return;
            }
            _bannerSerial = fx.BannerSerial;
            if (string.IsNullOrEmpty(fx.BannerText))
            {
                return;
            }
            GetWindow(CombatBannerWindow.Key)?
                .Play(fx.BannerText, fx.BannerColor, fx.BannerSeconds, fx.BannerAlert);
            if (_inCombat)
            {
                GetWindow(CombatWindow.Key).RefreshWave();
            }
        }

        private void UpdateRequestedWarnBand(CombatContext context)
        {
            var fx = context.Fx;
            if (fx.WarnBandSerial == _warnBandSerial)
            {
                return;
            }
            _warnBandSerial = fx.WarnBandSerial;
            GetWindow(CombatWarnBandWindow.Key)?
                .Play(fx.WarnBandSeconds);
        }

        private static bool LevelUpAllowed(CombatContext ctx)
        {
            var chart = ctx.Chart;
            if (ctx.Sandbox || chart.WaveNumber <= 1 || chart.BattleClock >= 0f || CombatTutorials.IsGuideStage(ctx) || ChartNodeRunner.IsWaveKind(chart.NodeKind) == false)
            {
                return true;
            }
            return ctx.Augment.SubDue > 0 || ChartNodeRunner.WaveRemaining(ctx) <= 0;
        }

        private void PlayOverBanner(CombatContext ctx)
        {
            GetWindow(CombatBannerWindow.Key)?.Play(
                Localization.GetString(ctx.Run.Cleared ? LocalKey.CombatUi_StageClearBanner : LocalKey.CombatUi_StageLostBanner),
                ctx.Run.Cleared ? BannerClear : BannerLost, 0f, false);
        }

        private static bool RevealWanted(CombatContext ctx)
        {
            return ctx.Run.Cleared && ctx.IsDungeonRun == false && ctx.Sandbox == false && GameManager.Instance.SkillCardMgr.HasAcquired;
        }

        private readonly List<AugmentKindType> _revealList = new List<AugmentKindType>(4);

        private void PlayCardReveal(CombatContext ctx)
        {
            var cards = GameManager.Instance.SkillCardMgr;
            _revealList.Clear();
            while (cards.TakeAcquired(out var kind))
            {
                _revealList.Add(kind);
            }
            Get<LobbyManagement>().ShowSkillAcquire(_revealList, () => _revealDone = true);
            GetWindow(SkillAcquirePopup.Key).AutoClose(GameRoot.Instance.StageRewardConfigDataContainer.Data.CorruptedCoreAcquirePopupSeconds);
        }

        public void PreviewCardReveal(AugmentKindType kind)
        {
            var ctx = GameManager.Instance.CombatMgr.Context;
            if (_inCombat == false || ctx == null)
            {
                return;
            }
            _revealList.Clear();
            _revealList.Add(kind);
            StartReveal(ctx, null);
        }

        private void StartReveal(CombatContext ctx, Action onClosed)
        {
            var hud = GetWindow(CombatWindow.Key);
            var style = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var fx = Game.UI.CardRevealFxComponent.Auto.CreateForUI(hud.RectTransform);
            fx.RectTransform.SetAsLastSibling();
            fx.Play(SkillCardHelper.Icon(_revealList[0]), () =>
            {
                var from = ctx.PlayerState.Y;
                var anchor = GameRoot.Instance.ElpisConfigDataContainer.Data.ElpisScreenPositionY * CombatContext.ViewH;
                Tween.Value(from, anchor, style.RevealElpisDropSeconds, y => ctx.PlayerState.Y = y).SetEase(EaseType.OutCubic);
            }, () =>
            {
                Game.UI.CardRevealFxComponent.Auto.Release(fx);
                Get<LobbyManagement>().ShowSkillAcquire(_revealList, onClosed);
            });
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            var gm = GameManager.Instance;
            if (gm.IsBootstrapped == false)
            {
                return;
            }

            var ctx = gm.CombatMgr.Context;
            if (ctx == null)
            {
                return;
            }

            if (_inCombat)
            {
                var hudWindow = GetWindow(CombatWindow.Key);
                if (hudWindow != null)
                {
                    hudWindow.SetSkillHudHidden(ctx.Run.Paused && _crowdGuiding == false && _slimeGuiding == false);
                }
            }

            var bannerWindow = GetWindow(CombatBannerWindow.Key, false);
            ctx.Field.BannerHold = bannerWindow != null && bannerWindow.IsOpen() && bannerWindow.Showing;

            if (ctx.Over && _inCombat)
            {
                if (_overBannerShown == false)
                {
                    _overBannerShown = true;
                    if (ctx.IsDungeonRun == false)
                    {
                        if (ctx.Run.Cleared && ctx.Sandbox == false && ctx.Chart.Core.Needed)
                        {
                            _bannerAfterReveal = true;
                        }
                        else
                        {
                            PlayOverBanner(ctx);
                        }
                    }
                }
            }
            else
            {
                UpdateRequestedBanner(ctx);
                UpdateRequestedWarnBand(ctx);
            }

            if (ctx.Run.Finished && _inCombat)
            {
                if (_revealDone == false && (_revealing || RevealWanted(ctx)))
                {
                    if (_revealing == false)
                    {
                        _revealing = true;
                        PlayCardReveal(ctx);
                    }
                    return;
                }
                if (_bannerAfterReveal)
                {
                    _bannerAfterReveal = false;
                    _endBannerAt = Time.unscaledTime;
                    PlayOverBanner(ctx);
                }
                if (_endBannerAt > 0f && Time.unscaledTime - _endBannerAt < EndBannerSeconds)
                {
                    return;
                }
                Get<ResultManagement>()?.OpenResult();
                LeaveCombat();
                return;
            }

            if (_resumeLeft > 0d)
            {
                UpdateResumeCountdown(deltaTime);
                return;
            }

            if (_talkPending && _paused == false && CombatTutorials.EnemyArrived(ctx))
            {
                _talkPending = false;
                CombatTutorials.Notice(ctx, CombatNoticeType.FirstEnemy);
            }

            if (ctx.Field.MoveGuideHold && _guidePending == false && _guiding == false)
            {
                ctx.Field.MoveGuideHold = false;
            }

            if (_guidePending && _paused == false && ctx.Field.IntroT <= 0f && ctx.Field.BannerHold == false)
            {
                _guidePending = false;
                _guiding = true;
                _guideOpenedAt = Time.unscaledTime;
                GetWindow(GuideWindow.Key).Open(Localization.GetString(LocalKey.Guide_Move));
            }

            if (_guiding)
            {
                AimControlGuide();
                if (Time.unscaledTime - _guideOpenedAt >= GameRoot.Instance.UITweenStyleDataContainer.Data.GuideMoveTimeoutSeconds)
                {
                    EndControlGuide();
                }
            }

            if (_guiding == false && _guidePending == false && _paused == false && _loading == false && ctx.Field.IntroT <= 0f
                && CombatTutorials.IsGuideStage(ctx))
            {
                if (ctx.Run.Kills != _idleKills || _crowdPending || _crowdGuiding || _slimeGuiding || _cardGuiding || ctx.Run.Paused || ctx.Field.BannerHold || ctx.Over)
                {
                    _idleKills = ctx.Run.Kills;
                    _idleAt = Time.unscaledTime;
                }
                else if (Time.unscaledTime - _idleAt >= GameRoot.Instance.UITweenStyleDataContainer.Data.GuideMoveRepeatIdleSeconds)
                {
                    _idleAt = Time.unscaledTime;
                    _guiding = true;
                    _guideOpenedAt = Time.unscaledTime;
                    GetWindow(GuideWindow.Key).Open(Localization.GetString(LocalKey.Guide_Move));
                }
            }

            if (_cardTalkWait && GetWindow(LevelUpPopup.Key).OpenMotionDone)
            {
                if (_cardTalkReadyAt < 0f)
                {
                    _cardTalkReadyAt = Time.unscaledTime + GameRoot.Instance.UITweenStyleDataContainer.Data.CardGuideTalkDelaySeconds;
                }
                if (Time.unscaledTime >= _cardTalkReadyAt)
                {
                    _cardTalkWait = false;
                    _cardTalkReadyAt = -1f;
                    PointGuideCard();
                }
            }

            if (_cardGuiding)
            {
                PointGuidedCard();
            }

            if (_introPending && _paused == false && _loading == false && GameManager.Instance.ElpisMgr.IsReady)
            {
                _introPending = false;
            }

            if (_introPending && _paused == false && _loading == false && CombatTutorials.IntroDue(ctx))
            {
                _introPending = false;
                ctx.Field.UltimateRevealed = true;
                CombatTutorials.Notice(ctx, Localization.GetString(LocalKey.Guide_UltimateIntro));
                _crowdFilled = true;
                GameManager.Instance.ElpisMgr.FillGauge();
            }

            if (_crowdPending && _paused == false && _loading == false && ctx.IsDungeonRun == false && GameManager.Instance.ElpisMgr.IsReady
                && (CombatTutorials.IsGuideStage(ctx) == false || CombatTutorials.CrowdArrived(ctx)))
            {
                GameManager.Instance.ElpisMgr.FillGauge();
                _crowdPending = false;
                _crowdGuiding = true;
                PauseForTutorial();
                ctx.Field.UltimateRevealed = true;
                ctx.Field.UltimateGuided = true;
                ctx.Field.NoticeList.Clear();
                CombatTutorials.Notice(ctx, Localization.GetString(LocalKey.Guide_Ultimate));
            }

            if (ctx.Field.SlimeGuideEnemy != null && _slimeGuiding == false && _paused == false && _loading == false)
            {
                BeginSlimeGuide(ctx);
            }

            if (_slimeGuiding)
            {
                UpdateSlimeGuide(ctx);
            }

            GetWindow(CombatWindow.Key).SetUltimateBlink(_inCombat && _crowdFilled && _crowdGuiding == false
                && _paused == false && GameManager.Instance.ElpisMgr.IsReady);

            if (_crowdGuiding)
            {
                var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
                ctx.Field.NoticeAge = Mathf.Min(ctx.Field.NoticeAge + Time.unscaledDeltaTime, uiTweenStyleData.GuidePanelSlideSeconds);
                PointUltimate();
            }

            if (_inCombat && _paused == false && _loading == false && AugmentHelper.HasRevivePrompt())
            {
                OpenRevivePopup();
            }
            else if (_inCombat && _paused == false && _loading == false && AugmentHelper.HasPendingLevelUp() && LevelUpAllowed(ctx))
            {
                OpenLevelUpPopup();
            }
            else if (_inCombat && _paused == false && _loading == false && AugmentHelper.HasPendingSupply())
            {
                OpenSupplyRoulette();
            }

            if (gm.CombatMgr.IsRunning == false || _paused || _loading)
            {
                _joystick?.ConsumeDrag();
                _joystick?.ConsumeTap(out _);
                return;
            }

            var move = ReadKeyboard();
            gm.CombatMgr.SetMoveInput(move.x, -move.y);
            if (_guiding && move != Vector2.zero)
            {
                EndControlGuide();
            }

            if (_joystick != null)
            {
                var drag = _joystick.ConsumeDrag();
                if (_guiding && drag != Vector2.zero)
                {
                    EndControlGuide();
                }
                if (_joystick.ConsumeTap(out var tap))
                {
                    var point = CombatWorldSpace.FromScreen(tap, Screen.width, Screen.height);
                    gm.CombatMgr.AddTouch(point.x, point.y);
                }
                var pixelsToCombat = CombatContext.VisibleHeight / Screen.height;
                gm.CombatMgr.AddDragInput(drag.x * pixelsToCombat, -drag.y * pixelsToCombat);
            }
        }

        private void BeginSlimeGuide(CombatContext ctx)
        {
            var enemy = ctx.Field.SlimeGuideEnemy;
            ctx.Field.SlimeGuideEnemy = null;
            if (enemy.Dead || ctx.Sandbox || GameManager.Instance.SaveMgr.IsTutorialPending(TutorialType.FirstSupplySlimeTalk) == false)
            {
                return;
            }
            _slimeGuiding = true;
            _slimeTalking = true;
            _slimeGuideEnemy = enemy;
            _slimeGuideAt = Time.unscaledTime;
            ctx.Field.SupplyGuide = true;
            PauseForTutorial();
            ctx.Field.NoticeList.Clear();
            Get<TutorialManagement>().Talk(TutorialType.FirstSupplySlimeTalk, () =>
            {
                _slimeTalking = false;
                _slimeGuideAt = Time.unscaledTime;
                ctx.Field.SlimeGuardT = GameRoot.Instance.SupplySlimeConfigDataContainer.Data.TutorialGuideInvincibleSeconds;
                ResumeFromTutorial();
                if (_slimeGuiding && _slimeGuideEnemy != null && _slimeGuideEnemy.Dead == false)
                {
                    CombatTutorials.Notice(ctx, Localization.GetString(LocalKey.Guide_SlimeTap));
                }
            });
        }

        private void UpdateSlimeGuide(CombatContext ctx)
        {
            var timeout = GameRoot.Instance.UITweenStyleDataContainer.Data.GuideSlimeTimeoutSeconds;
            var expired = Time.unscaledTime - _slimeGuideAt >= timeout;
            if (_slimeTalking)
            {
                if (expired)
                {
                    Get<TutorialManagement>().EndTalk();
                }
                return;
            }
            if (expired)
            {
                _slimeGuiding = false;
                _slimeGuideEnemy = null;
                Get<TutorialManagement>().HidePointer();
                return;
            }
            if (_slimeGuideEnemy.Dead)
            {
                _slimeGuiding = false;
                _slimeGuideEnemy = null;
                Get<TutorialManagement>().HidePointer();
                ResumeFromTutorial();
                return;
            }
            if (_slimeAnchor == null)
            {
                var anchor = new GameObject("SlimeAnchor", typeof(RectTransform));
                _slimeAnchor = (RectTransform)anchor.transform;
                _slimeAnchor.SetParent(GetWindow(CombatWindow.Key).transform, false);
                _slimeAnchor.sizeDelta = new Vector2(220f, 220f);
            }
            var window = GetWindow(CombatWindow.Key);
            var screen = Game.World.CombatWorldSpace.ToScreen(_slimeGuideEnemy.X, _slimeGuideEnemy.Y, Screen.width, Screen.height);
            var space = (RectTransform)window.transform;
            var canvas = space.GetComponentInParent<Canvas>(true).rootCanvas;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var local);
            _slimeAnchor.anchorMin = _slimeAnchor.anchorMax = space.pivot;
            _slimeAnchor.anchoredPosition = local;
            Get<TutorialManagement>().PointAt(_slimeAnchor);
        }

        private void PauseForTutorial()
        {
            _paused = true;
            GameManager.Instance.CombatMgr.SetPaused(true);
            if (_joystick != null)
            {
                _joystick.ResetStick();
            }
        }

        private void ResumeFromTutorial()
        {
            _paused = false;
            GameManager.Instance.CombatMgr.SetPaused(false);
        }

        private void AimControlGuide()
        {
            GetWindow(GuideWindow.Key).Around(AugmentHelper.GetElpisScreenPoint());
        }

        private void EndControlGuide()
        {
            _guiding = false;
            ForceCloseWindow(GuideWindow.Key);

            var gm = GameManager.Instance;
            gm.CombatMgr.Context.Field.MoveGuideHold = false;
            gm.SaveMgr.MarkControlGuideSeen();
            gm.SaveMgr.Save();
        }

        private Vector2 ReadKeyboard()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            var move = Vector2.zero;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) { move.x -= 1f; }
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) { move.x += 1f; }
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) { move.y -= 1f; }
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) { move.y += 1f; }

            return move == Vector2.zero ? Vector2.zero : move.normalized;
        }

        private bool Ready()
        {
            return GameManager.Instance.IsBootstrapped;
        }

        #region 로딩 전환

        private void OpenLoadingWindow()
        {
            var gm = GameManager.Instance;
            _loading = true;
            _covered = false;
            _prefabsReady = false;
            gm.CombatMgr.SetPaused(true);

            GetWindow(LoadingWindow.Key).Play(LoadingType.Common, false, HandleLoadingCovered, null, HandleLoadingHidden);
            LoadPrefabsAsync(++_loadSerial).Forget();
        }

        private async UniTaskVoid LoadPrefabsAsync(int serial)
        {
            try
            {
                var paths = SortiePrefabs.Collect(GameManager.Instance.CombatMgr.Context);
                await CharacterLoader.Instance.LoadAsync(paths);
            }
            catch (Exception exception) when (exception is OperationCanceledException == false)
            {
                Log.Error($"[CombatManagement] 출격 프리팹 로드 중 예외: {exception}");
            }
            if (serial != _loadSerial || _loading == false)
            {
                return;
            }
            _prefabsReady = true;
            TryBeginCombat();
        }

        private void HandleLoadingCovered()
        {
            _covered = true;
            TryBeginCombat();
        }

        private void TryBeginCombat()
        {
            if (_covered == false || _prefabsReady == false)
            {
                return;
            }
            BeginCombat();
            GetWindow(LoadingWindow.Key).CompleteTask();
        }

        private void HandleLoadingHidden()
        {
            if (_loading == false)
            {
                return;
            }
            _loading = false;

            var gm = GameManager.Instance;
            _guidePending = gm.CombatMgr.Context.Sandbox == false && gm.SaveMgr.ControlGuideSeen == false;
            gm.CombatMgr.Context.Field.MoveGuideHold = _guidePending;
            _talkPending = CombatTutorials.IsGuideStage(gm.CombatMgr.Context) && TutorialHelper.IsPending(TutorialType.StageOneTalk);
            _crowdPending = gm.CombatMgr.Context.Sandbox == false && TutorialHelper.IsPending(TutorialType.LastCrowdUltimate);
            _introPending = _crowdPending && CombatTutorials.IsGuideStage(gm.CombatMgr.Context);
            _crowdFilled = false;

            if (_paused == false)
            {
                GameManager.Instance.CombatMgr.SetPaused(false);
            }
        }

        private void EndLoading()
        {
            _loading = false;
            _loadSerial++;
            ForceCloseWindow(LoadingWindow.Key);
        }

        #endregion

        #region 전투 HUD · 일시정지

        void CombatWindow.IListener.OnClickRetreat()
        {
            OpenPausePopup();
        }

        private void PointUltimate()
        {
            var tutorial = Get<TutorialManagement>();
            var window = GetWindow(CombatWindow.Key);
            tutorial.PointAt(window.UltimateRect);
            var depth = tutorial.PointerDepth();
            window.SetGuideAbove(depth >= 0 ? depth + 1 : -1);
        }

        void CombatWindow.IListener.OnClickMatchup()
        {
            if (_inCombat == false || _paused || _loading)
            {
                return;
            }
            _paused = true;
            GameManager.Instance.CombatMgr.SetPaused(true);
            if (_joystick != null)
            {
                _joystick.ResetStick();
            }
            ForceCloseWindow(CombatBannerWindow.Key);
            ForceCloseWindow(CombatWarnBandWindow.Key);
            GetWindow(ElementMatchupPopup.Key).Open(HandleMatchupClosed);
        }

        private void HandleMatchupClosed()
        {
            _paused = false;
            GameManager.Instance.CombatMgr.SetPaused(false);
        }

        void CombatWindow.IListener.OnClickElpisCast()
        {
            if (_crowdGuiding)
            {
                _crowdGuiding = false;
                Get<TutorialManagement>().HidePointer();
                GetWindow(CombatWindow.Key).SetGuideAbove(-1);
                GameManager.Instance.CombatMgr.Context.Field.UltimateGuided = false;
                GameManager.Instance.SaveMgr.HoldRunTutorial(TutorialType.LastCrowdUltimate);
                ResumeFromTutorial();
            }
            if (Ready() == false)
            {
                return;
            }
            GameManager.Instance.CombatMgr.TryCastElpisUltimate();
        }

        private readonly List<RunDamage> _liveDamageList = new List<RunDamage>(16);

        void PausePopup.IListener.OnClickDamage()
        {
            CombatHelper.CollectLiveDamage(_liveDamageList);
            Get<ResultManagement>()?.ShowDamage(_liveDamageList);
        }

        void PausePopup.IListener.OnClickResume()
        {
            CloseWindow(PausePopup.Key);
            _resumeLeft = GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.ResumeCountdownSeconds);
            GetWindow(CombatWindow.Key).SetCountdown((int)Math.Ceiling(_resumeLeft));
        }

        private void UpdateResumeCountdown(float deltaTime)
        {
            _resumeLeft -= deltaTime;
            if (_resumeLeft > 0d)
            {
                GetWindow(CombatWindow.Key).SetCountdown((int)Math.Ceiling(_resumeLeft));
                return;
            }
            _resumeLeft = 0d;
            GetWindow(CombatWindow.Key).SetCountdown(0);
            _paused = false;
            GameManager.Instance.CombatMgr.SetPaused(false);
        }

        void PausePopup.IListener.OnClickRetreat()
        {
            _paused = false;
            GameManager.Instance.CombatMgr.SetPaused(false);
            CloseWindow(PausePopup.Key);
            GameManager.Instance.CombatMgr.EndRun(false);
        }

        #endregion

        #region 전투 월드 렌더링

        public void BindObjectRoot(Transform objectRoot)
        {
            _objectRoot = objectRoot;
        }

        private CombatRenderer Renderer
        {
            get
            {
                if (_renderer != null)
                {
                    return _renderer;
                }

                var prefab = CombatPrefabs.World;
                if (prefab == null)
                {
                    return null;
                }

                _renderer = Instantiate(prefab, _objectRoot, false);
                _renderer.name = "CombatRenderer";
                return _renderer;
            }
        }

        private void BeginRendering()
        {
            var renderer = Renderer;
            if (renderer == null)
            {
                return;
            }

            renderer.Begin(BuildWorldSetup(), Camera.main);
        }

        private CombatWorldSetup BuildWorldSetup()
        {
            var gm = GameManager.Instance;
            var context = gm.CombatMgr.Context;

            return new CombatWorldSetup
            {
                Stage = context.Sandbox ? context.Field.Stage : gm.DifficultyMgr.GetSelectedStage(),
                PrefabPath = ElpisHelper.Get(ElpisHelper.GetEquippedId()).PrefabPath,
                BodyTint = ElpisHelper.BorrowedBodyTint(ElpisHelper.GetEquippedId()),
                ShipSizeMultiplier = GameRoot.Instance.ElpisConfigDataContainer.Data.ElpisScale,
            };
        }

        public void DiscardRenderer()
        {
            if (_inCombat || _renderer == null)
            {
                return;
            }
            Destroy(_renderer.gameObject);
            _renderer = null;
        }

        private void EndRendering()
        {
            if (_renderer != null)
            {
                _renderer.End();
            }
        }

        void ILateUpdate.OnLateUpdate(float deltaTime)
        {
            if (_renderer == null)
            {
                return;
            }

            var gm = GameManager.Instance;
            if (gm.IsBootstrapped == false || _inCombat == false)
            {
                return;
            }
            if (_supplyFlightSet == false)
            {
                var style = GameRoot.Instance.SupplyStyleDataContainer.Data;
                gm.CombatMgr.SetSupplyFlight(style.FlySeconds, style.FlyEase);
                _supplyFlightSet = true;
            }
            _renderer.Render(gm.CombatMgr.Context, _paused ? 0f : deltaTime);
        }

        #endregion
    }
}
