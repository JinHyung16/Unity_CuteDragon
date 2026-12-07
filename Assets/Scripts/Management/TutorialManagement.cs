using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public class TutorialManagement
        : GameBaseManagement
        , IUpdate
        , DialogueWindow.IListener
        , OpeningWindow.IListener
    {
        private enum GuideStepType
        {
            None,
            Talking,
            BloodlineMenu,
            SkillTab,
            SkillAcquire,
            Acquired,
            EquipCard,
            TraitTab,
            Back,
            Sortie,
            SkillAuto,
            SkillCards,
        }

        private readonly HashSet<AugmentKindType> _cardGuided = new HashSet<AugmentKindType>();

        private const float SkillAutoSeconds = 3.5f;

        private float _skillAutoAt;

        private enum SkillStepType
        {
            None,
            Talking,
            Row,
            Card,
            LevelUp,
        }

        private enum UnlockStepType
        {
            None,
            Talking,
            Menu,
            Target,
            Close,
        }

        private static readonly TutorialType[] UnlockGuideArray =
        {
            TutorialType.ElpisJoinGuide, TutorialType.ElpisLevelGuide, TutorialType.MissionGuide, TutorialType.RecruitGuide,
            TutorialType.ExclusiveWeaponGuide, TutorialType.SupplyGuide, TutorialType.EquipmentGuide,
            TutorialType.HeadquartersGuide, TutorialType.ProductionGuide, TutorialType.CoreGachaGuide,
            TutorialType.DungeonGuide, TutorialType.DifficultyGuide,
        };

        private int _guideBefore;

        private TutorialType _chainDone;

        private int _chainRun = -1;

        private Action _dialogueDone;

        private Action _openingDone;
        private GuideStepType _guideStep;
        private SkillStepType _skillStep;
        private UnlockStepType _unlockStep;
        private TutorialType _unlockGuide;

        private int _guideRun = -1;
        private AugmentKindType _skillGuideKind;
        private int _skillLevelBefore;
        private int _furyBefore;
        private bool _acquireSeen;
        private GuideStepType _traitStep;
        private readonly List<DialogueLineEntry> _guideLineList = new List<DialogueLineEntry>(1);

        public bool IsTalking => IsWindowOpen(DialogueWindow.Key);

        public bool GuidesSkillTab => _skillStep == SkillStepType.Row;

        public bool OpensSkillTab => GuidesSkillTab || _guideStep == GuideStepType.SkillCards || (_guideStep != GuideStepType.None && (GuideAcquireKind() != AugmentKindType.None || GuideEquipKind() != AugmentKindType.None));

        public bool QuickEquips(AugmentKindType kind)
        {
            return false;
        }

        public bool AutoClosesAcquire => _guideStep == GuideStepType.SkillAcquire;

        public bool HoldsSortie => _guideStep != GuideStepType.Sortie && TutorialHelper.IsPending(TutorialType.ResearchGuide)
            && GameManager.Instance.UnlockMgr.IsUnlocked(SystemUnlockType.Research);

        protected override void AddWindows()
        {
            base.AddWindows();
            RegisterWindow(DialogueWindow.Key, WindowType.GlobalPopup);
            RegisterWindow(FingerGuideWindow.Key, WindowType.Toast);
            RegisterWindow(OpeningWindow.Key, WindowType.GlobalPopup);
        }

        public bool TryPlayOpening(Action onDone)
        {
            if (TutorialHelper.IsPending(TutorialType.Opening) == false)
            {
                return false;
            }
            _openingDone = onDone;
            GetWindow(OpeningWindow.Key).Open(this);
            return true;
        }

        public void CompleteOpening()
        {
            if (TutorialHelper.IsPending(TutorialType.Opening))
            {
                Complete(TutorialType.Opening);
            }
        }

        bool OpeningWindow.IListener.CanEndOpening => true;

        void OpeningWindow.IListener.OnOpeningEnd()
        {
            Complete(TutorialType.Opening);
            var done = _openingDone;
            _openingDone = null;
            done?.Invoke();
        }

        public void Talk(TutorialType tutorialType, Action onDone, bool passThrough = false)
        {
            _closingTalk = false;
            _dialogueDone = onDone;
            Metrics.LastTutorialStep = tutorialType.ToString();
            Metrics.Log(Metrics.TutorialStepStart, tutorialType.ToString());
            GetWindow(DialogueWindow.Key).Open(tutorialType, this, null, passThrough);
        }

        public void EndTalk()
        {
            GetWindow(DialogueWindow.Key, false)?.End();
        }

        private const float ClosingSettleSeconds = 0.8f;
        private float _closingReadyAt = -1f;
        private bool _closingTalk;
        private bool _unlockClosing;
        private bool _skillClosing;
        private bool _researchClosed;
        private UnlockStepType _unlockPrev;

        private void TalkClosing(TutorialType tutorialType, Action onDone)
        {
            _closingTalk = true;
            _dialogueDone = onDone;
            GetWindow(DialogueWindow.Key).Open(tutorialType, this, TutorialHelper.IsClosingLine);
        }

        private bool CloseWindowOpen()
        {
            if (GameManager.Instance.DifficultyMgr.GetClearedStage(0) >= 7)
            {
                return false;
            }
            return IsWindowOpen(ElpisCinemaWindow.Key);
        }

        private void PointAtOpenClose()
        {
            var cinema = GetWindow(ElpisCinemaWindow.Key, false);
            if (cinema != null && cinema.IsOpen())
            {
                PointAt(cinema.OkRect);
                return;
            }
            var mission = GetWindow(MissionWindow.Key, false);
            if (mission != null && mission.IsOpen())
            {
                PointAt(IsAnyPopupOpen(mission) ? null : mission.CloseRect, LocalKey.Guide_Close);
                return;
            }
            var detail = GetWindow(SkillCardDetailPopup.Key, false);
            if (detail != null && detail.IsOpen())
            {
                PointAt(IsTopPopup(detail) ? detail.CloseRect : null, LocalKey.Guide_Close);
                return;
            }
            var difficulty = GetWindow(DifficultySelectPopup.Key, false);
            if (difficulty != null && difficulty.IsOpen())
            {
                PointAt(IsTopPopup(difficulty) ? difficulty.CloseRect : null, LocalKey.Guide_Close);
                return;
            }
            HidePointer();
        }

        private bool TryClosing(bool waitPopup)
        {
            if (_unlockClosing == false || TutorialHelper.HasClosing(_unlockGuide) == false)
            {
                return false;
            }
            if (waitPopup && IsAnyPopupOpen())
            {
                _closingReadyAt = -1f;
                PointAtOpenClose();
                return true;
            }
            var bloodline = GetWindow(BloodlineWindow.Key, false);
            if (bloodline != null && bloodline.IsOpen())
            {
                _closingReadyAt = -1f;
                var menu = GetWindow(LobbyMenuWindow.Key, false);
                PointAt(menu != null ? menu.GetRevealSite(SystemUnlockType.Lobby) : null);
                return true;
            }
            HidePointer();
            if (_closingReadyAt < 0f)
            {
                _closingReadyAt = Time.unscaledTime + ClosingSettleSeconds;
            }
            if (Time.unscaledTime < _closingReadyAt)
            {
                return true;
            }
            _closingReadyAt = -1f;
            _unlockClosing = false;
            _unlockPrev = _unlockStep;
            _unlockStep = UnlockStepType.Talking;
            TalkClosing(_unlockGuide, () => _unlockStep = _unlockPrev);
            return true;
        }

        void DialogueWindow.IListener.OnDialogueEnd(TutorialType tutorialType)
        {
            if (_closingTalk)
            {
                _closingTalk = false;
            }
            else if (_unlockStep == UnlockStepType.Talking && (tutorialType == TutorialType.RecruitGuide || tutorialType == TutorialType.ElpisJoinGuide))
            {
            }
            else
            {
                Complete(tutorialType);
            }
            var done = _dialogueDone;
            _dialogueDone = null;
            done?.Invoke();
            Get<LobbyManagement>()?.ShowLobbyQueue();
        }

        public void PointAt(RectTransform target, LocalKey hintKey = LocalKey.None, string hintText = null)
        {
            if (target == null)
            {
                HidePointer();
                return;
            }
            var owner = target.GetComponentInParent<BaseWindow>();
            if (owner != null && owner.OpenMotionDone == false)
            {
                HidePointer();
                return;
            }
            var finger = GetWindow(FingerGuideWindow.Key);
            finger.Point(target, hintText != null ? hintText : hintKey == LocalKey.None ? null : Localization.GetString(hintKey));
        }

        public int PointerDepth()
        {
            var finger = GetWindow(FingerGuideWindow.Key, false);
            return finger != null && finger.IsOpen() ? finger.GetDepth() : -1;
        }

        public void HidePointer()
        {
            ForceCloseWindow(FingerGuideWindow.Key);
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            var gm = GameManager.Instance;
            if (gm.IsBootstrapped == false)
            {
                return;
            }
            if (_guideStep == GuideStepType.None && IsTalking == false && CloseWindowOpen())
            {
                PointAtOpenClose();
                return;
            }
            if (_guideStep != GuideStepType.None || TutorialHelper.IsPending(TutorialType.ResearchGuide))
            {
                if (_guideStep == GuideStepType.None)
                {
                    TryBeginGuide();
                    return;
                }
                UpdateGuide();
                return;
            }
            if (_skillStep != SkillStepType.None || TryBeginSkillGuide())
            {
                UpdateSkillGuide();
                return;
            }
            if (_unlockStep != UnlockStepType.None || TryBeginUnlockGuide())
            {
                _looseAcquire = false;
                UpdateUnlockGuide();
                return;
            }
            if (TryBeginEquipGuide() || UpdateDefeatSortie())
            {
                return;
            }
            UpdateLooseAcquire();
        }

        private bool _defeatSortie;

        private bool UpdateDefeatSortie()
        {
            if (_defeatSortie == false)
            {
                return false;
            }
            var lobby = GetWindow(LobbyWindow.Key, false);
            if (Get<CombatManagement>().IsLoading || lobby == null || lobby.IsOpen() == false)
            {
                _defeatSortie = false;
                HidePointer();
                return false;
            }
            if (IsTalking || IsAnyPopupOpen() || Get<UnlockManagement>().IsBusy)
            {
                HidePointer();
                return true;
            }
            PointAt(lobby.SortieRect);
            return true;
        }

        private bool TryBeginEquipGuide()
        {
            var lobby = GetWindow(LobbyWindow.Key, false);
            if (_defeatRun != GameManager.Instance.CombatMgr.RunCount || lobby == null || lobby.IsOpen() == false || IsTalking || IsAnyPopupOpen()
                || Get<UnlockManagement>().IsBusy || Get<LobbyManagement>().HasQueued || GuideEquipKind() == AugmentKindType.None
                || GameManager.Instance.UnlockMgr.IsUnlocked(SystemUnlockType.Research) == false)
            {
                return false;
            }
            _defeatRun = -1;
            _equipOnly = true;
            _guideStep = GuideStepType.BloodlineMenu;
            return true;
        }

        private bool _looseAcquire;

        private bool _equipOnly;

        private int _defeatRun = -1;

        private void UpdateLooseAcquire()
        {
            var cinema = GetWindow(ElpisCinemaWindow.Key, false);
            if (cinema != null && cinema.IsOpen() && cinema.OkRect != null)
            {
                _looseAcquire = true;
                PointAt(cinema.OkRect);
                return;
            }
            var elpis = GetWindow(ElpisWindow.Key, false);
            var joiner = GameManager.Instance.ElpisMgr.FirstPending();
            var show = joiner != 0 && elpis != null && elpis.IsOpen() && IsAnyPopupOpen() == false && IsTalking == false;
            if (show)
            {
                _looseAcquire = true;
                PointAt(ElpisRect(elpis, joiner, detail => detail.AcquireRect));
                return;
            }
            if (_looseAcquire)
            {
                _looseAcquire = false;
                HidePointer();
            }
        }

        private static SystemUnlockType UnlockOf(TutorialType tutorialType)
        {
            switch (tutorialType)
            {
                case TutorialType.MissionGuide:
                    return SystemUnlockType.Mission;
                case TutorialType.ShopGuide:
                    return SystemUnlockType.Shop;
                case TutorialType.SupplyGuide:
                    return SystemUnlockType.Supply;
                case TutorialType.EquipmentGuide:
                    return SystemUnlockType.Equipment;
                case TutorialType.ElpisJoinGuide:
                case TutorialType.ElpisLevelGuide:
                    return SystemUnlockType.Formation;
                case TutorialType.RecruitGuide:
                    return SystemUnlockType.ElpisRecruit;
                case TutorialType.HeadquartersGuide:
                    return SystemUnlockType.MonsterCollection;
                case TutorialType.ProductionGuide:
                    return SystemUnlockType.WingProduction;
                case TutorialType.CoreGachaGuide:
                    return SystemUnlockType.CoreGacha;
                case TutorialType.DungeonGuide:
                    return SystemUnlockType.Dungeon;
                case TutorialType.DifficultyGuide:
                    return SystemUnlockType.DifficultySelect;
                case TutorialType.ExclusiveWeaponGuide:
                    return SystemUnlockType.ExclusiveWeapon;
            }
            return SystemUnlockType.None;
        }

        private bool TryBeginUnlockGuide()
        {
            var lobby = GetWindow(LobbyWindow.Key, false);
            if (lobby == null || lobby.IsOpen() == false || Get<UnlockManagement>().IsBusy || IsAnyPopupOpen() || IsTalking)
            {
                return false;
            }
            for(int i = 0; i < UnlockGuideArray.Length; ++i)
            {
                var type = UnlockGuideArray[i];
                if (TutorialHelper.IsPending(type) == false
                    || GameManager.Instance.UnlockMgr.IsUnlocked(UnlockOf(type)) == false
                    || (GuideTurnUsed() && Chains(type) == false)
                    || (type == TutorialType.ElpisJoinGuide && GameManager.Instance.ElpisMgr.FirstPending() == 0 && NeedsSeat() == false)
                    || (type == TutorialType.ElpisLevelGuide && TutorialHelper.IsPending(TutorialType.ElpisJoinGuide) && Chains(type) == false)
                    || (type == TutorialType.MissionGuide && TutorialHelper.IsPending(TutorialType.SkillLevelGuide) && SkillLevelable())
                    || (type == TutorialType.ExclusiveWeaponGuide
                        && GameManager.Instance.SkillCardMgr.CanLevelUp(ExclusiveWeapons.SkillOf(ElpisHelper.GetEquippedId())) == false)
                    || (type == TutorialType.ElpisLevelGuide && BloodlineHelper.CanAwaken() == false))
                {
                    continue;
                }
                TakeGuideTurn();
                _unlockGuide = type;
                if (type == TutorialType.ElpisJoinGuide)
                {
                    var pending = GameManager.Instance.ElpisMgr.FirstPending();
                    GuideJoiner = pending != 0 ? pending : Newcomer();
                }
                else
                {
                    GuideJoiner = 0;
                }
                _unlockClosing = true;
                _guideBefore = GuideValue(type);
                _furyBefore = BloodlineHelper.Level();
                _traitStep = type == TutorialType.ElpisLevelGuide
                    ? GuideStepType.TraitTab
                    : GuideStepType.None;
                TutorialHelper.BuildLines(type, _guideLineList);
                if (_talkedGuideSet.Contains(type))
                {
                    _guideLineList.Clear();
                }
                _talkedGuideSet.Add(type);
                if (_guideLineList.Count > 0)
                {
                    _unlockStep = UnlockStepType.Talking;
                    Talk(type, () => _unlockStep = UnlockStepType.Menu);
                    return true;
                }
                _unlockStep = UnlockStepType.Menu;
                return true;
            }
            return false;
        }

        private void BeginCloseStep()
        {
            if (TutorialHelper.IsPending(_unlockGuide) && (_unlockGuide != TutorialType.ElpisJoinGuide || JoinDone()))
            {
                Complete(_unlockGuide);
            }
            MarkChain(_unlockGuide);
            _unlockStep = UnlockStepType.Close;
        }

        private bool HasWindowToClose()
        {
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            if (menu == null || menu.IsOpen() == false)
            {
                return false;
            }
            return IsOpenWindow(EquipmentPopup.Key) || IsOpenWindow(CoreDetailPopup.Key) || IsOpenWindow(MissionWindow.Key)
                || IsOpenWindow(ElpisWindow.Key) || IsOpenWindow(ElpisDetailWindow.Key) || IsOpenWindow(BloodlineWindow.Key) || IsOpenWindow(ShopWindow.Key)
                || IsOpenWindow(HeadquartersWindow.Key) || IsOpenWindow(DungeonWindow.Key) || IsOpenWindow(DungeonChallengePopup.Key)
                || IsOpenWindow(DifficultySelectPopup.Key) || IsOpenWindow(MonsterCollectionWindow.Key);
        }

        private bool IsOpenWindow<T>(WindowKey<T> key) where T : BaseWindow
        {
            var window = GetWindow(key, false);
            return window != null && window.IsOpen();
        }

        private void UpdateCloseStep()
        {
            var coreDetail = GetWindow(CoreDetailPopup.Key, false);
            if (coreDetail != null && coreDetail.IsOpen())
            {
                PointAt(IsTopPopup(coreDetail) ? coreDetail.CloseRect : null, LocalKey.Guide_Close);
                return;
            }
            var enhance = GetWindow(ElementEnhancePopup.Key, false);
            if (enhance != null && enhance.IsOpen())
            {
                PointAt(IsTopPopup(enhance) ? enhance.CloseRect : null, LocalKey.Guide_Close);
                return;
            }
            var skillDetail = GetWindow(SkillCardDetailPopup.Key, false);
            if (skillDetail != null && skillDetail.IsOpen())
            {
                PointAt(IsTopPopup(skillDetail) ? skillDetail.CloseRect : null, LocalKey.Guide_Close);
                return;
            }
            var equipment = GetWindow(EquipmentPopup.Key, false);
            if (equipment != null && equipment.IsOpen())
            {
                PointAt(IsTopPopup(equipment) ? equipment.CloseRect : null, LocalKey.Guide_Close);
                return;
            }
            var mission = GetWindow(MissionWindow.Key, false);
            if (mission != null && mission.IsOpen())
            {
                PointAt(IsAnyPopupOpen(mission) ? null : mission.CloseRect, LocalKey.Guide_Close);
                return;
            }
            var dungeonStage = GetWindow(DungeonChallengePopup.Key, false);
            if (dungeonStage != null && dungeonStage.IsOpen())
            {
                PointAt(IsTopPopup(dungeonStage) ? dungeonStage.CloseRect : null, LocalKey.Guide_Close);
                return;
            }
            var difficulty = GetWindow(DifficultySelectPopup.Key, false);
            if (difficulty != null && difficulty.IsOpen())
            {
                PointAt(IsTopPopup(difficulty) ? difficulty.CloseRect : null, LocalKey.Guide_Close);
                return;
            }
            var collection = GetWindow(MonsterCollectionWindow.Key, false);
            if (collection != null && collection.IsOpen())
            {
                PointAt(IsAnyPopupOpen(collection) ? null : collection.CloseRect, LocalKey.Guide_Close);
                return;
            }
            if (IsAnyPopupOpen())
            {
                HidePointer();
                return;
            }
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            if (menu != null && menu.IsOpen() && HasWindowToClose())
            {
                PointAt(menu.CloseRect, LocalKey.Guide_Close);
                return;
            }
            EndUnlockGuide();
        }

        private void EndUnlockGuide()
        {
            if (_unlockStep != UnlockStepType.Close && Get<CombatManagement>().IsLoading == false && HasWindowToClose())
            {
                BeginCloseStep();
                return;
            }
            HidePointer();
            _unlockStep = UnlockStepType.None;
            if (TutorialHelper.IsPending(_unlockGuide) && (_unlockGuide != TutorialType.ElpisJoinGuide || JoinDone()))
            {
                Complete(_unlockGuide);
            }
            MarkChain(_unlockGuide);
        }

        private void MarkChain(TutorialType done)
        {
            _chainDone = done;
            _chainRun = GameManager.Instance.CombatMgr.RunCount;
        }

        private bool Chains(TutorialType type)
        {
            return _chainRun == GameManager.Instance.CombatMgr.RunCount
                && ((type == TutorialType.ElpisLevelGuide && _chainDone == TutorialType.ElpisJoinGuide)
                    || (type == TutorialType.MissionGuide && _chainDone == TutorialType.SkillLevelGuide));
        }

        private void UpdateUnlockGuide()
        {
            if (_unlockStep == UnlockStepType.Talking)
            {
                return;
            }
            if (Get<CombatManagement>().IsLoading)
            {
                if (_unlockGuide == TutorialType.DungeonGuide)
                {
                    EndUnlockGuide();
                    return;
                }
                HidePointer();
                _unlockStep = UnlockStepType.None;
                return;
            }
            if (IsTalking)
            {
                HidePointer();
                return;
            }
            if (_unlockStep == UnlockStepType.Close)
            {
                UpdateCloseStep();
                return;
            }
            switch (_unlockGuide)
            {
                case TutorialType.MissionGuide:
                    UpdateMissionGuide();
                    return;
                case TutorialType.SupplyGuide:
                    UpdateSupplyGuide();
                    return;
                case TutorialType.EquipmentGuide:
                    UpdateEquipmentGuide();
                    return;
                case TutorialType.ElpisJoinGuide:
                    UpdateElpisJoinGuide();
                    return;
                case TutorialType.RecruitGuide:
                    if (GameManager.Instance.SaveMgr.Data.ElpisRecruitPulls > 0)
                    {
                        if (TryClosing(true))
                        {
                            return;
                        }
                        UpdateElpisGuide(true);
                        return;
                    }
                    UpdateElpisRecruitGuide();
                    return;
                case TutorialType.CoreGachaGuide:
                    UpdateGachaGuide(ShopGachaType.Core, ShopGacha.IsFreeReady(ShopGachaType.Core) == false);
                    return;
                case TutorialType.ElpisLevelGuide:
                    if (UpdateTraitGuide() == false)
                    {
                        EndUnlockGuide();
                    }
                    return;
                case TutorialType.ExclusiveWeaponGuide:
                    UpdateWeaponGuide();
                    return;
                case TutorialType.HeadquartersGuide:
                case TutorialType.ProductionGuide:
                    UpdateHeadquartersGuide();
                    return;
                case TutorialType.DungeonGuide:
                    UpdateDungeonGuide();
                    return;
                case TutorialType.DifficultyGuide:
                    UpdateDifficultyGuide();
                    return;
            }
            EndUnlockGuide();
        }

        private static int GuideValue(TutorialType type)
        {
            var gm = GameManager.Instance;
            switch (type)
            {
                case TutorialType.ElpisEquipGuide:
                    return ElpisHelper.GetEquippedId();
                case TutorialType.ExclusiveWeaponGuide:
                    return gm.SkillCardMgr.LevelOf(ExclusiveWeapons.SkillOf(ElpisHelper.GetEquippedId()));
            }
            return 0;
        }

        private void UpdateElpisJoinGuide()
        {
            var joiner = GameManager.Instance.ElpisMgr.FirstPending();
            if (joiner == 0)
            {
                UpdateElpisGuide(true);
                return;
            }
            var joinGacha = GetWindow(ElpisGachaWindow.Key, false);
            if (joinGacha != null && joinGacha.IsOpen())
            {
                HidePointer();
                if (IsAnyPopupOpen() == false)
                {
                    Get<ElpisManagement>()?.CloseElpisGachaWindow();
                }
                return;
            }
            var elpis = GetWindow(ElpisWindow.Key, false);
            if (elpis == null || elpis.IsOpen() == false)
            {
                PointAtMenu(SystemUnlockType.Elpis);
                return;
            }
            if (IsAnyPopupOpen())
            {
                HidePointer();
                return;
            }
            PointAt(ElpisRect(elpis, joiner, detail => detail.AcquireRect));
        }

        private void UpdateElpisGuide(bool equip)
        {
            if (GuideValue(_unlockGuide) != _guideBefore)
            {
                if (TryClosing(false))
                {
                    return;
                }
                EndUnlockGuide();
                return;
            }
            var gacha = GetWindow(ElpisGachaWindow.Key, false);
            if (equip && gacha != null && gacha.IsOpen())
            {
                HidePointer();
                if (IsAnyPopupOpen() == false)
                {
                    Get<ElpisManagement>()?.CloseElpisGachaWindow();
                }
                return;
            }
            var elpis = GetWindow(ElpisWindow.Key, false);
            if (elpis == null || elpis.IsOpen() == false)
            {
                PointAtMenu(SystemUnlockType.Elpis);
                return;
            }
            if (IsAnyPopupOpen())
            {
                HidePointer();
                return;
            }
            if (equip == false)
            {
                PointAt(ElpisRect(elpis, ElpisHelper.GetEquippedId(), detail => detail.LevelUpRect));
                return;
            }
            var newcomer = GuideJoiner != 0 ? GuideJoiner : Newcomer();
            var elpisMgr = GameManager.Instance.ElpisMgr;
            if (newcomer == 0 || (elpisMgr.SquadOpen && (elpisMgr.SubAt(0) == newcomer || elpisMgr.SubAt(1) == newcomer)))
            {
                if (newcomer != 0 && TryClosing(false))
                {
                    return;
                }
                BeginCloseStep();
                return;
            }
            PointAt(ElpisRect(elpis, newcomer, detail => detail.SlotPickerOpen
                ? (elpisMgr.SubAt(1) == 0 ? detail.SlotRightRect : detail.SlotLeftRect)
                : detail.EquipRect));
        }

        private RectTransform ElpisRect(ElpisWindow list, int id, Func<ElpisDetailWindow, RectTransform> rectOf)
        {
            var detail = GetWindow(ElpisDetailWindow.Key, false);
            if (detail == null || detail.IsOpen() == false)
            {
                return list.CardRect(id);
            }
            return detail.ElpisId == id ? rectOf(detail) : null;
        }

        private void UpdateWeaponGuide()
        {
            if (GuideValue(_unlockGuide) != _guideBefore)
            {
                if (TryClosing(false))
                {
                    return;
                }
                EndUnlockGuide();
                return;
            }
            var elpis = GetWindow(ElpisWindow.Key, false);
            if (elpis == null || elpis.IsOpen() == false)
            {
                PointAtMenu(SystemUnlockType.Elpis);
                return;
            }
            var detail = GetWindow(SkillCardDetailPopup.Key, false);
            if (detail != null && detail.IsOpen())
            {
                PointAt(detail.LevelUpRect);
                return;
            }
            if (IsAnyPopupOpen())
            {
                HidePointer();
                return;
            }
            PointAt(ElpisRect(elpis, ElpisHelper.GetEquippedId(), weaponDetail => weaponDetail.WeaponRect));
        }

        private readonly HashSet<TutorialType> _talkedGuideSet = new HashSet<TutorialType>();

        private static bool NeedsSeat()
        {
            var elpisMgr = GameManager.Instance.ElpisMgr;
            var newcomer = GuideJoiner != 0 ? GuideJoiner : Newcomer();
            return elpisMgr.SquadOpen && (elpisMgr.SubAt(0) == 0 || elpisMgr.SubAt(1) == 0) && newcomer != 0
                && elpisMgr.SubAt(0) != newcomer && elpisMgr.SubAt(1) != newcomer;
        }

        private static bool JoinDone()
        {
            var elpisMgr = GameManager.Instance.ElpisMgr;
            return (elpisMgr.SubAt(0) != 0 && elpisMgr.SubAt(1) != 0) || GameManager.Instance.DifficultyMgr.GetClearedStage(0) >= 4;
        }

        public static int GuideJoiner { get; private set; }

        public static int Newcomer()
        {
            var elpisMgr = GameManager.Instance.ElpisMgr;
            if (elpisMgr.LastRecruitedId != 0 && elpisMgr.LastRecruitedId != elpisMgr.EquippedId)
            {
                return elpisMgr.LastRecruitedId;
            }
            var rows = GameRoot.Instance.ElpisDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (elpisMgr.IsOwned(rows[i].Id) && rows[i].Id != elpisMgr.EquippedId)
                {
                    return rows[i].Id;
                }
            }
            return 0;
        }

        private void UpdateHeadquartersGuide()
        {
            var production = _unlockGuide == TutorialType.ProductionGuide;
            var collection = GetWindow(MonsterCollectionWindow.Key, false);
            if (production == false && collection != null && collection.IsOpen())
            {
                if (TryClosing(false))
                {
                    return;
                }
                EndUnlockGuide();
                return;
            }
            var row = WingRow();
            if (production && (row == null || GameManager.Instance.ProductionMgr.IsBuilt(row)))
            {
                if (row != null && TryClosing(false))
                {
                    return;
                }
                EndUnlockGuide();
                return;
            }
            var headquarters = GetWindow(HeadquartersWindow.Key, false);
            if (headquarters == null || headquarters.IsOpen() == false)
            {
                PointAtMenu(SystemUnlockType.MonsterCollection);
                return;
            }
            if (IsAnyPopupOpen())
            {
                HidePointer();
                return;
            }
            PointAt(production ? headquarters.BuildingRect(SystemUnlockType.WingProduction) : headquarters.CollectionRect);
        }

        private static HeadquartersProductionData WingRow()
        {
            var rows = GameRoot.Instance.HeadquartersProductionDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].SystemUnlockType == SystemUnlockType.WingProduction)
                {
                    return rows[i];
                }
            }
            return null;
        }

        private void UpdateDungeonGuide()
        {
            if (Get<CombatManagement>().IsLoading)
            {
                EndUnlockGuide();
                return;
            }
            var stage = GetWindow(DungeonChallengePopup.Key, false);
            if (stage != null && stage.IsOpen())
            {
                if (TryClosing(false))
                {
                    return;
                }
                PointAt(IsTopPopup(stage) ? stage.EnterRect : null);
                return;
            }
            var dungeon = GetWindow(DungeonWindow.Key, false);
            if (dungeon == null || dungeon.IsOpen() == false)
            {
                PointAtMenu(SystemUnlockType.Dungeon);
                return;
            }
            PointAt(IsAnyPopupOpen() ? null : dungeon.SlotRect(DungeonType.Gold));
        }

        private void UpdateDifficultyGuide()
        {
            if (GameManager.Instance.DifficultyMgr.CurDifficulty >= 1)
            {
                if (TryClosing(true))
                {
                    return;
                }
                EndUnlockGuide();
                return;
            }
            var popup = GetWindow(DifficultySelectPopup.Key, false);
            if (popup != null && popup.IsOpen())
            {
                if (IsTopPopup(popup))
                {
                    PointAt(popup.CardRect(1));
                }
                else
                {
                    HidePointer();
                }
                return;
            }
            PointAtMenu(SystemUnlockType.DifficultySelect);
        }

        private void PointAtMenu(SystemUnlockType unlockType)
        {
            if (IsAnyPopupOpen())
            {
                HidePointer();
                return;
            }
            var lobby = GetWindow(LobbyWindow.Key, false);
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            var site = lobby != null && lobby.IsOpen() ? lobby.GetRevealSite(unlockType) : null;
            PointAt(site != null ? site : menu != null && menu.IsOpen() ? menu.GetRevealSite(unlockType) : null);
        }

        private void UpdateMissionGuide()
        {
            if (GameManager.Instance.MissionMgr.AttendanceReady == false)
            {
                if (TryClosing(true))
                {
                    return;
                }
                EndUnlockGuide();
                return;
            }
            var mission = GetWindow(MissionWindow.Key, false);
            if (mission == null || mission.IsOpen() == false)
            {
                PointAtMenu(SystemUnlockType.Mission);
                return;
            }
            PointAt(IsAnyPopupOpen(mission) ? null : mission.ReadyDayRect);
        }

        private void UpdateElpisRecruitGuide()
        {
            var gacha = GetWindow(ElpisGachaWindow.Key, false);
            if (gacha != null && gacha.IsOpen())
            {
                PointAt(IsAnyPopupOpen() ? null : gacha.PullOneRect);
                return;
            }
            var elpis = GetWindow(ElpisWindow.Key, false);
            if (elpis == null || elpis.IsOpen() == false)
            {
                PointAtMenu(SystemUnlockType.Elpis);
                return;
            }
            PointAt(IsAnyPopupOpen() ? null : elpis.RecruitRect);
        }

        private void UpdateGachaGuide(ShopGachaType gachaType, bool done)
        {
            if (done)
            {
                if (TryClosing(true))
                {
                    return;
                }
                EndUnlockGuide();
                return;
            }
            var shop = GetWindow(ShopWindow.Key, false);
            if (shop == null || shop.IsOpen() == false)
            {
                PointAtMenu(SystemUnlockType.Shop);
                return;
            }
            var gacha = gachaType == ShopGachaType.Elpis ? GetWindow(ElpisGachaWindow.Key, false) : null;
            if (gacha != null && gacha.IsOpen())
            {
                PointAt(IsAnyPopupOpen() ? null : gacha.PullOneRect);
                return;
            }
            PointAt(IsAnyPopupOpen() ? null : shop.PullOneRect(gachaType));
        }

        private void UpdateSupplyGuide()
        {
            var offline = GetWindow(OfflineRewardPopup.Key, false);
            if (offline != null && offline.IsOpen())
            {
                _unlockStep = UnlockStepType.Target;
                PointAt(IsAnyPopupOpen(offline) ? null : offline.CollectRect);
                return;
            }
            if (_unlockStep == UnlockStepType.Target)
            {
                if (TryClosing(false))
                {
                    return;
                }
                EndUnlockGuide();
                return;
            }
            PointAtMenu(SystemUnlockType.Supply);
        }

        private bool IsTopPopup(IBaseWindow window)
        {
            var popups = _windowManagement.GetOpenedWindows(WindowType.Popup);
            for(int i = popups.Count - 1; i >= 0; --i)
            {
                if (popups[i] != null && popups[i].IsOpen() && popups[i] is INonBlockingWindow == false)
                {
                    if (ReferenceEquals(popups[i], window) == false)
                    {
                        return false;
                    }
                    break;
                }
            }
            var types = new[] { WindowType.Modal, WindowType.GlobalPopup };
            for(int t = 0; t < types.Length; ++t)
            {
                var windows = _windowManagement.GetOpenedWindows(types[t]);
                for(int i = 0; i < windows.Count; ++i)
                {
                    if (windows[i] != null && windows[i].IsOpen() && windows[i] is INonBlockingWindow == false)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private void UpdateEquipmentGuide()
        {
            var cores = GameManager.Instance.EquipmentMgr.CoreList;
            if (cores.Count == 0)
            {
                EndUnlockGuide();
                return;
            }
            for(int i = 0; i < cores.Count; ++i)
            {
                if (cores[i].Socket != 0)
                {
                    if (_unlockClosing)
                    {
                        ShowToast(Localization.GetString(LocalKey.Tutorial_PowerToast), ColorType.Amber);
                    }
                    if (TryClosing(false))
                    {
                        return;
                    }
                    BeginCloseStep();
                    return;
                }
            }
            var detail = GetWindow(CoreDetailPopup.Key, false);
            if (detail != null && detail.IsOpen())
            {
                PointAt(IsTopPopup(detail) ? detail.EquipRect : null);
                return;
            }
            var popup = GetWindow(EquipmentPopup.Key, false);
            if (popup != null && popup.IsOpen())
            {
                if (_unlockStep != UnlockStepType.Target)
                {
                    _unlockStep = UnlockStepType.Target;
                    for(int i = 0; i < cores.Count; ++i)
                    {
                        if (cores[i].Part == popup.Selected)
                        {
                            HidePointer();
                            Get<EquipmentManagement>().OpenCoreDetail(cores[i].Id);
                            return;
                        }
                    }
                }
                PointAt(IsAnyPopupOpen(popup) ? null : popup.FirstCoreRect);
                return;
            }
            var elpis = GetWindow(ElpisWindow.Key, false);
            if (elpis != null && elpis.IsOpen())
            {
                PointAt(IsAnyPopupOpen() ? null : ElpisRect(elpis, ElpisHelper.GetEquippedId(), elpisDetail => elpisDetail.PartRect(cores[0].Part)));
                return;
            }
            PointAtMenu(SystemUnlockType.Elpis);
        }

        private bool TryBeginSkillGuide()
        {
            var lobby = GetWindow(LobbyWindow.Key, false);
            if (lobby == null || lobby.IsOpen() == false || Get<UnlockManagement>().IsBusy || IsAnyPopupOpen() || IsTalking
                || GameManager.Instance.UnlockMgr.IsUnlocked(SystemUnlockType.Skill) == false || GuideTurnUsed()
                || GameManager.Instance.DifficultyMgr.GetClearedStage(0) < GameRoot.Instance.StageRewardConfigDataContainer.Data.SkillGuideStageNumber)
            {
                return false;
            }
            var cards = GameManager.Instance.SkillCardMgr;
            var all = GameRoot.Instance.AugmentDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                if (all[i].AugmentType == AugmentType.Skill && cards.IsOwned(all[i].AugmentKindType) && cards.LevelOf(all[i].AugmentKindType) > 1)
                {
                    return false;
                }
            }
            if (BeginSkillRow() == false || TakeGuideTurn() == false)
            {
                return false;
            }
            _skillClosing = TutorialHelper.IsPending(TutorialType.SkillLevelGuide);
            if (_skillClosing)
            {
                _skillStep = SkillStepType.Talking;
                Talk(TutorialType.SkillLevelGuide, () => _skillStep = SkillStepType.Row);
            }
            return true;
        }

        private bool GuideTurnUsed()
        {
            return _guideRun == GameManager.Instance.CombatMgr.RunCount;
        }

        private bool TakeGuideTurn()
        {
            if (GuideTurnUsed())
            {
                return false;
            }
            _guideRun = GameManager.Instance.CombatMgr.RunCount;
            return true;
        }

        private static bool SkillLevelable()
        {
            var cards = GameManager.Instance.SkillCardMgr;
            var all = GameRoot.Instance.AugmentDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                var kind = all[i].AugmentKindType;
                if (all[i].AugmentType == AugmentType.Skill && ExclusiveWeapons.IsExclusive(kind) == false && cards.IsOwned(kind) && cards.CanLevelUp(kind))
                {
                    return true;
                }
            }
            return false;
        }

        private bool BeginSkillRow()
        {
            var cards = GameManager.Instance.SkillCardMgr;
            var picked = GameManager.Instance.CombatMgr.LastResult?.StageReward?.ShardCard ?? AugmentKindType.None;
            if (picked != AugmentKindType.None && ExclusiveWeapons.IsExclusive(picked) == false && cards.CanLevelUp(picked))
            {
                _skillGuideKind = picked;
                _skillLevelBefore = cards.LevelOf(picked);
                _skillStep = SkillStepType.Row;
                return true;
            }
            var all = GameRoot.Instance.AugmentDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                var kind = all[i].AugmentKindType;
                if (all[i].AugmentType == AugmentType.Skill && ExclusiveWeapons.IsExclusive(kind) == false && cards.IsOwned(kind)
                    && cards.CanLevelUp(kind))
                {
                    _skillGuideKind = kind;
                    _skillLevelBefore = cards.LevelOf(kind);
                    _skillStep = SkillStepType.Row;
                    return true;
                }
            }
            _skillStep = SkillStepType.None;
            return false;
        }

        private void UpdateSkillGuide()
        {
            var research = GetWindow(BloodlineWindow.Key, false);
            var detail = GetWindow(SkillCardDetailPopup.Key, false);
            var skillOpen = research != null && research.IsOpen() && research.SkillPanel.IsShown;
            var detailOpen = detail != null && detail.IsOpen();
            var leveled = GameManager.Instance.SkillCardMgr.LevelOf(_skillGuideKind) > _skillLevelBefore;
            if (Get<CombatManagement>().IsLoading)
            {
                _skillStep = SkillStepType.None;
                HidePointer();
                return;
            }
            switch (_skillStep)
            {
                case SkillStepType.Talking:
                    return;
                case SkillStepType.Row:
                    if (skillOpen)
                    {
                        _skillStep = SkillStepType.Card;
                        return;
                    }
                    if (research != null && research.IsOpen())
                    {
                        PointAt(IsAnyPopupOpen() == false ? research.SkillTabRect : null);
                        return;
                    }
                    var bottomMenu = GetWindow(LobbyMenuWindow.Key, false);
                    PointAt(bottomMenu != null && bottomMenu.IsOpen() && IsAnyPopupOpen() == false ? bottomMenu.GetRevealSite(SystemUnlockType.Research) : null);
                    return;
                case SkillStepType.Card:
                    if (skillOpen == false)
                    {
                        _skillStep = SkillStepType.Row;
                        return;
                    }
                    if (detailOpen)
                    {
                        _skillStep = SkillStepType.LevelUp;
                        return;
                    }
                    PointAt(research.SkillPanel.CardRect(_skillGuideKind));
                    return;
                case SkillStepType.LevelUp:
                    if (leveled)
                    {
                        var node = GetWindow(SkillNodePopup.Key, false);
                        if (node != null && node.IsOpen())
                        {
                            PointAt(IsTopPopup(node) ? node.TapToCloseRect : null, LocalKey.Guide_Close);
                            return;
                        }
                        HidePointer();
                        if (_skillClosing && TutorialHelper.HasClosing(TutorialType.SkillLevelGuide))
                        {
                            _skillClosing = false;
                            _skillStep = SkillStepType.Talking;
                            TalkClosing(TutorialType.SkillLevelGuide, () =>
                            {
                                _skillStep = SkillStepType.None;
                                MarkChain(TutorialType.SkillLevelGuide);
                            });
                            return;
                        }
                        _skillStep = SkillStepType.None;
                        MarkChain(TutorialType.SkillLevelGuide);
                        return;
                    }
                    if (detailOpen == false)
                    {
                        _skillStep = SkillStepType.Card;
                        return;
                    }
                    PointAt(detail.LevelUpRect);
                    return;
            }
        }

        private void TryBeginGuide()
        {
            var lobby = GetWindow(LobbyWindow.Key, false);
            if (lobby == null || lobby.IsOpen() == false || Get<UnlockManagement>().IsBusy || IsAnyPopupOpen() || IsTalking
                || Get<LobbyManagement>().HasQueued || TutorialHelper.IsPending(TutorialType.LobbyTalk)
                || GameManager.Instance.UnlockMgr.IsUnlocked(SystemUnlockType.Research) == false || TakeGuideTurn() == false)
            {
                return;
            }
            _guideStep = GuideStepType.BloodlineMenu;
        }

        public bool TryFirstDefeatToast()
        {
            var result = GameManager.Instance.CombatMgr.LastResult;
            if (TutorialHelper.IsPending(TutorialType.FirstDefeatLobby) == false || result == null || result.Cleared || result.Stage < 2
                || IsTalking || _guideStep != GuideStepType.None || _skillStep != SkillStepType.None || _unlockStep != UnlockStepType.None
                || _traitStep != GuideStepType.None || Get<UnlockManagement>().IsBusy
                || GameManager.Instance.UnlockMgr.CollectOpened().Count > 0)
            {
                return false;
            }
            Complete(TutorialType.FirstDefeatLobby);
            _defeatRun = GameManager.Instance.CombatMgr.RunCount;
            _defeatSortie = true;
            ShowToast(Localization.GetString(LocalKey.Tutorial_FirstDefeatLobby), ColorType.Amber);
            return true;
        }

        public bool TryLobbyTalk()
        {
            if (TutorialHelper.IsPending(TutorialType.LobbyTalk) == false || IsTalking || Get<UnlockManagement>().IsBusy
                || GameManager.Instance.UnlockMgr.CollectOpened().Count > 0
                || GameManager.Instance.DifficultyMgr.GetClearedStage(0) < Game.Combat.CombatTutorials.GuideStage)
            {
                return false;
            }
            Complete(TutorialType.LobbyTalk);
            Talk(TutorialType.LobbyTalk, null);
            return true;
        }

        private void TalkAfterDraw()
        {
            var style = GameRoot.Instance.BloodlineStyleDataContainer.Data;
            _traitStep = GuideStepType.Talking;
            HidePointer();
            Tween.Delay(style.CardFlipSeconds + style.CardGlowSeconds, () =>
            {
                if (_unlockClosing && TutorialHelper.HasClosing(TutorialType.ElpisLevelGuide))
                {
                    _unlockClosing = false;
                    TalkClosing(TutorialType.ElpisLevelGuide, () => _traitStep = GuideStepType.None);
                    return;
                }
                _traitStep = GuideStepType.None;
            });
        }

        private static AugmentKindType GuideAcquireKind()
        {
            var rows = GameRoot.Instance.TutorialFirstChoiceDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                var kind = rows[i].AugmentKindType;
                if (ExclusiveWeapons.IsExclusive(kind) == false && GameManager.Instance.SkillCardMgr.IsPending(kind))
                {
                    return kind;
                }
            }
            return AugmentKindType.None;
        }

        private AugmentKindType NextGuideCard()
        {
            if (_equipOnly || _researchClosed || TutorialHelper.IsPending(TutorialType.ResearchGuide) == false)
            {
                return AugmentKindType.None;
            }
            var list = GameManager.Instance.StageRewardMgr.ClearSkillCards(0, Game.Combat.CombatTutorials.GuideStage);
            for(int i = 0; i < list.Count; ++i)
            {
                if (GameManager.Instance.SkillCardMgr.IsOwned(list[i]) && _cardGuided.Contains(list[i]) == false)
                {
                    return list[i];
                }
            }
            return AugmentKindType.None;
        }

        private static AugmentKindType GuideEquipKind()
        {
            return AugmentKindType.None;
        }

        private void UpdateGuide()
        {
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            var bloodline = GetWindow(BloodlineWindow.Key, false);
            var lobby = GetWindow(LobbyWindow.Key, false);
            var detail = GetWindow(SkillCardDetailPopup.Key, false);
            var detailOpen = detail != null && detail.IsOpen();
            if ((_guideStep == GuideStepType.SkillAcquire || _guideStep == GuideStepType.Acquired) && IsWindowOpen(SkillAcquirePopup.Key))
            {
                _acquireSeen = true;
            }
            if (_guideStep == GuideStepType.SkillCards && detailOpen)
            {
                _cardGuided.Add(detail.Kind);
            }
            var detailGuide = _guideStep == GuideStepType.EquipCard && detailOpen && IsAnyPopupOpen(detail) == false;
            if (_guideStep != GuideStepType.None && detailGuide == false && IsAnyPopupOpen())
            {
                PointAtOpenClose();
                return;
            }
            switch (_guideStep)
            {
                case GuideStepType.BloodlineMenu:
                    if (bloodline != null && bloodline.IsOpen())
                    {
                        _guideStep = GameManager.Instance.SkillCardMgr.HasPending ? GuideStepType.SkillTab
                            : NextGuideCard() != AugmentKindType.None ? GuideStepType.SkillCards : GuideStepType.EquipCard;
                        return;
                    }
                    PointAt(menu != null && menu.IsOpen() ? menu.GetRevealSite(SystemUnlockType.Research) : null);
                    return;
                case GuideStepType.SkillTab:
                    if (bloodline == null || bloodline.IsOpen() == false)
                    {
                        _guideStep = GuideStepType.BloodlineMenu;
                        return;
                    }
                    if (bloodline.SkillShown)
                    {
                        _acquireSeen = false;
                        _guideStep = GuideStepType.SkillAcquire;
                        return;
                    }
                    PointAt(bloodline.SkillTabRect);
                    return;
                case GuideStepType.SkillAcquire:
                    if (bloodline == null || bloodline.IsOpen() == false)
                    {
                        _guideStep = GuideStepType.BloodlineMenu;
                        return;
                    }
                    if (GameManager.Instance.SkillCardMgr.HasPending == false)
                    {
                        _guideStep = GuideStepType.Acquired;
                        HidePointer();
                        return;
                    }
                    if (bloodline.SkillShown == false)
                    {
                        PointAt(bloodline.SkillTabRect);
                        return;
                    }
                    PointAt(bloodline.SkillPanel.AcquireRect(GuideAcquireKind()) ?? bloodline.SkillPanel.PendingAcquireRect());
                    return;
                case GuideStepType.Acquired:
                    HidePointer();
                    if (_acquireSeen)
                    {
                        _skillAutoAt = Time.unscaledTime;
                        _guideStep = GuideStepType.SkillAuto;
                    }
                    return;
                case GuideStepType.SkillCards:
                    if (bloodline == null || bloodline.IsOpen() == false)
                    {
                        _guideStep = GuideStepType.BloodlineMenu;
                        return;
                    }
                    if (bloodline.SkillShown == false)
                    {
                        PointAt(bloodline.SkillTabRect);
                        return;
                    }
                    var nextCard = NextGuideCard();
                    if (nextCard == AugmentKindType.None)
                    {
                        HidePointer();
                        _skillAutoAt = Time.unscaledTime;
                        _guideStep = GuideStepType.SkillAuto;
                        return;
                    }
                    PointAt(bloodline.SkillPanel.CardRect(nextCard), LocalKey.None, string.Format(Localization.GetString(LocalKey.Guide_SkillOwned), SkillCardHelper.Name(nextCard)));
                    return;
                case GuideStepType.SkillAuto:
                    if (bloodline == null || bloodline.IsOpen() == false || Time.unscaledTime - _skillAutoAt >= SkillAutoSeconds)
                    {
                        HidePointer();
                        _guideStep = GuideStepType.EquipCard;
                        return;
                    }
                    PointAt(bloodline.SkillTabRect, LocalKey.Guide_SkillAuto);
                    return;
                case GuideStepType.EquipCard:
                    UpdateEquipCard(bloodline, detail, detailOpen);
                    return;
                case GuideStepType.Back:
                    if (lobby != null && lobby.IsOpen() && (bloodline == null || bloodline.IsOpen() == false))
                    {
                        if (_equipOnly)
                        {
                            _equipOnly = false;
                            _guideStep = GuideStepType.None;
                            HidePointer();
                            return;
                        }
                        _guideStep = GuideStepType.Sortie;
                        return;
                    }
                    PointAt(menu != null && menu.IsOpen() ? menu.CloseRect : null, LocalKey.Guide_Close);
                    return;
                case GuideStepType.Sortie:
                    if (Get<CombatManagement>().IsLoading || lobby == null || lobby.IsOpen() == false)
                    {
                        _guideStep = GuideStepType.None;
                        HidePointer();
                        Complete(TutorialType.ResearchGuide);
                        return;
                    }
                    PointAt(lobby.SortieRect);
                    return;
            }
        }

        private void UpdateEquipCard(BloodlineWindow bloodline, SkillCardDetailPopup detail, bool detailOpen)
        {
            var kind = GuideEquipKind();
            if (kind == AugmentKindType.None && GuideAcquireKind() != AugmentKindType.None)
            {
                HidePointer();
                _guideStep = GuideStepType.BloodlineMenu;
                return;
            }
            if (kind == AugmentKindType.None)
            {
                HidePointer();
                if (detailOpen)
                {
                    ForceCloseWindow(SkillCardDetailPopup.Key);
                }
                if (_equipOnly == false && _researchClosed == false && TutorialHelper.HasClosing(TutorialType.LobbyTalk))
                {
                    _researchClosed = true;
                    _guideStep = GuideStepType.Talking;
                    TalkClosing(TutorialType.LobbyTalk, () => _guideStep = GuideStepType.Back);
                    return;
                }
                _guideStep = GuideStepType.Back;
                return;
            }
            if (bloodline == null || bloodline.IsOpen() == false)
            {
                _guideStep = GuideStepType.BloodlineMenu;
                return;
            }
            if (detailOpen)
            {
                PointAt(detail.Kind == kind ? detail.EquipRect : detail.CloseRect, detail.Kind == kind ? LocalKey.None : LocalKey.Guide_Close);
                return;
            }
            if (bloodline.SkillShown == false)
            {
                PointAt(bloodline.SkillTabRect);
                return;
            }
            var panel = bloodline.SkillPanel;
            PointAt(panel.CardRect(kind));
        }

        private bool UpdateTraitGuide()
        {
            if (_traitStep == GuideStepType.None)
            {
                return false;
            }
            if (_traitStep == GuideStepType.Talking)
            {
                return true;
            }
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            var bloodline = GetWindow(BloodlineWindow.Key, false);
            var compare = GetWindow(BloodlineCompareWindow.Key, false);
            if (compare != null && compare.IsOpen())
            {
                PointAt(IsTopPopup(compare) ? compare.ConfirmRect : null);
                return true;
            }
            if (IsAnyPopupOpen())
            {
                HidePointer();
                return true;
            }
            if (bloodline == null || bloodline.IsOpen() == false)
            {
                if (BloodlineHelper.Level() > _furyBefore)
                {
                    _traitStep = GuideStepType.None;
                    HidePointer();
                    return false;
                }
                PointAt(menu != null && menu.IsOpen() ? menu.GetRevealSite(SystemUnlockType.Research) : null);
                return true;
            }
            if (BloodlineHelper.Level() > _furyBefore)
            {
                TalkAfterDraw();
                return true;
            }
            if (BloodlineHelper.CanAwaken() == false)
            {
                _traitStep = GuideStepType.None;
                return false;
            }
            PointAt(bloodline.TraitShown ? bloodline.UpgradeRect : bloodline.TraitTabRect);
            return true;
        }

        private static void Complete(TutorialType tutorialType)
        {
            var save = GameManager.Instance.SaveMgr;
            Metrics.LastTutorialStep = string.Empty;
            Metrics.Log(Metrics.TutorialStepDone, tutorialType.ToString());
            if (tutorialType == TutorialType.StageOneTalk || tutorialType == TutorialType.FirstLevelUp)
            {
                save.HoldRunTutorial(tutorialType);
                return;
            }
            save.CompleteTutorial(tutorialType);
            save.Save();
        }
    }
}
