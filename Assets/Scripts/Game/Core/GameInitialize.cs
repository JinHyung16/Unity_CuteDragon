using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Game.Combat;
using Game.DataLoader;
using Game.System;
using Game.UI;
using Game.UIFramework;

namespace Game.Core
{
    public class GameInitialize : MonoBehaviour
        , OpeningWindow.IListener
    {
        [Header("Camera")]
        [SerializeField] protected Camera _mainCamera;
        [SerializeField] protected Camera _uiCamera;

        [Header("Root")]
        [SerializeField] protected Transform _uiRoot;
        [SerializeField] protected Transform _objectRoot;
        [SerializeField] protected Transform _managerRoot;
        [SerializeField] protected Transform _managementRoot;

        [Header("Loading")]
        [SerializeField] protected LoadingWindow _loadingWindow;

        [Header("Frame")]
        [SerializeField] protected int _targetFrameRate = 60;

        private CancellationTokenSource _cts = null;
        private bool _openingPlaying;
        private bool _openingPlayed;
        private bool _firstScreenDue;
        
        public bool IsInitComplete { get; private set; }

        private async void Awake()
        {
            try
            {
                ApplyFrameSettings();
                _cts = new CancellationTokenSource();
                GameEvents.OnRebootRequested += HandleRebootRequested;
                await InitAsync(_cts.Token);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private async void HandleRebootRequested(bool wipeAccount)
        {
            try
            {
                await RebootAsync(wipeAccount, _cts.Token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Debug.LogError(e);
            }
        }

        private async Task RebootAsync(bool wipeAccount, CancellationToken cancellationToken)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();

            IsInitComplete = false;
            _loadingWindow.Play(LoadingType.Start, false, null, EnterFirstScreen);

            BaseManagement.DisposeAll();
            DestroyManagements();
            WindowManagement.Instance.DestroyAllWindows();
            GameManager.Instance.Shutdown();

            SaveManager.WipeFile();
            if (wipeAccount)
            {
                LoginManager.WipeFile();
            }

            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();

            CreateManagers();
            CreateManagements();

            await Task.Yield();

            IsInitComplete = true;
            _loadingWindow.CompleteTask();
        }

        private void DestroyManagements()
        {
            for(int i = _managementRoot.childCount - 1; i >= 0; --i)
            {
                Destroy(_managementRoot.GetChild(i).gameObject);
            }
        }

        private void ApplyFrameSettings()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = _targetFrameRate;
        }

        private void OnDestroy()
        {
            GameEvents.OnRebootRequested -= HandleRebootRequested;
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        private async Task InitAsync(CancellationToken cancellationToken)
        {
            WindowManagement.Instance.Init(_uiRoot, _uiCamera);
            
            _loadingWindow.BindCamera(_uiCamera);
            _loadingWindow.Play(LoadingType.Start, false, null, HandleLoadingRevealed, HandleLoadingHidden);

            DataManager.Instance.OnLocalizationLoaded += _loadingWindow.RefreshText;
            if (SaveManager.IsFirstLaunch)
            {
                DataManager.Instance.OnLocalizationLoaded += PlayOpening;
            }
            await DataManager.Instance.InitializeAsync(cancellationToken);
            DataManager.Instance.OnLocalizationLoaded -= _loadingWindow.RefreshText;
            DataManager.Instance.OnLocalizationLoaded -= PlayOpening;

            cancellationToken.ThrowIfCancellationRequested();
            await ActionScript.ActionScriptReader.PreloadAsync(cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();
            World.CombatWorldSpace.Initialize();
            await AtlasProvider.Instance.LoadAllAsync(cancellationToken);
            await SpriteLoaders.Instance.LoadImmediateAsync(cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();
            CreateManagers();
            CreateManagements();

            await Task.Yield();

            IsInitComplete = true;
            _loadingWindow.CompleteTask();
        }

        private void PlayOpening()
        {
            _openingPlaying = true;
            _openingPlayed = true;
            _loadingWindow.CanvasEnable = false;
            WindowManagement.Instance.AddWindow(OpeningWindow.Key, WindowType.GlobalPopup);
            WindowManagement.Instance.GetWindow(OpeningWindow.Key).Open(this);
        }

        bool OpeningWindow.IListener.CanEndOpening => IsInitComplete;

        void OpeningWindow.IListener.OnOpeningEnd()
        {
            _openingPlaying = false;
            if (_firstScreenDue)
            {
                _firstScreenDue = false;
                HandleLoadingRevealed();
            }
        }

        private void HandleLoadingHidden()
        {
            _loadingWindow.CanvasEnable = true;
        }

        private void HandleLoadingRevealed()
        {
            if (_openingPlaying)
            {
                _firstScreenDue = true;
                return;
            }
            if (_openingPlayed)
            {
                _openingPlayed = false;
                BaseManagement.Get<TutorialManagement>().CompleteOpening();
            }
            try
            {
                EnterFirstScreen();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        protected virtual void EnterFirstScreen()
        {
            BaseManagement.Get<LobbyManagement>().EnterFirstScreen();
        }

        private void CreateManagers()
        {
            var gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.transform.SetParent(_managerRoot);
            }
            gameManager.Bootstrap();
        }

        private void CreateManagements()
        {
            AddManagement<LobbyManagement>();
            AddManagement<ShopManagement>();
            AddManagement<ElpisManagement>();
            AddManagement<SkillCardManagement>();
            AddManagement<BloodlineManagement>();
            AddManagement<EquipmentManagement>();
            AddManagement<DungeonManagement>();
            AddManagement<CombatManagement>().BindObjectRoot(_objectRoot);
            AddManagement<ResultManagement>();
            AddManagement<UnlockManagement>();
            AddManagement<ItemInfoManagement>();
            AddManagement<MissionManagement>();
            AddManagement<TutorialManagement>();
        }

        private T AddManagement<T>() where T : BaseManagement
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(_managementRoot);

            var management = go.AddComponent<T>();
            management.Initialize();
            return management;
        }
    }
}
