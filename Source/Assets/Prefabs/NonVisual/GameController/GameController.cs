using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;



namespace CrazePath
{
    public class GameController : MonoBehaviour
    {
        public event Action<string> StartupFailed;

        public void BeginStartup()
        {
            if (startupBegun)
                return;

            startupBegun = true;
            bool hasGameScene = gameSceneHandle.IsValid() && gameSceneHandle.Status == AsyncOperationStatus.Succeeded && gameSceneHandle.Result.Scene.isLoaded;
            SwitchState(hasGameScene ? GameFlowSO.State.GameBegin : GameFlowSO.State.SplashBegin);
        }

        public void StartLevel(string setID, string levelID, int? seed)
        {
            if (gameFlowSO.ActualState != GameFlowSO.State.Menu || gameFlowSO.isLoading.Value)
                return;
            SwitchState(GameFlowSO.State.Level, setID, levelID, seed);
        }

        public void RestartLevel(string setID, string levelID, int? seed)
        {
            if (gameFlowSO.ActualState != GameFlowSO.State.Level || gameFlowSO.isLoading.Value)
                return;
            runSessionSO.requestFinalize.Raise();
            SwitchState(GameFlowSO.State.Level, setID, levelID, seed);
        }

        public void ReturnToMenu()
        {
            if (gameFlowSO.ActualState != GameFlowSO.State.Level || gameFlowSO.isLoading.Value)
                return;
            runSessionSO.requestFinalize.Raise();
            SwitchState(GameFlowSO.State.Menu);
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Tooltip("Shared RunSession contract.")][SerializeField] private RunSessionSO runSessionSO;
        [Tooltip("Shared MenuState contract.")][SerializeField] private MenuStateSO menuStateSO;
        [Tooltip("Shared CameraState contract.")][SerializeField] private CameraStateSO cameraSO;
        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared AccountState contract.")][SerializeField] private AccountStateSO accountSO;
        [SerializeField] private VisualEnvironmentProfile menuVisualEnvironment;
        [SerializeField] [Tooltip("Persistent audio prefab created before the splash screen and account initialization.")] private SoundController soundControllerPrefab;
        [Tooltip("Shared pause command for the current gameplay session.")][SerializeField] private PlayerInputSO playerInputSO;

        [Tooltip("Shared localization initialization and language selection.")][SerializeField] private LocalizationSO localizationSO;
        [Tooltip("Addressable main scene loaded after the runtime splash is ready.")][SerializeField] private AssetReference gameScene;

        private Coroutine actualStateCoroutine;
        private AsyncOperationHandle<SceneInstance> gameSceneHandle;
        private SoundController soundController;
        private bool startupBegun;
        private bool applicationQuitting;
        private bool shuttingDown;



        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            gameFlowSO.ResetRuntime();
        }

        private void OnStartLevel(LevelRequest request) => StartLevel(request.setID, request.levelID, request.Seed);
        private void OnRestartLevel(LevelRequest request) => RestartLevel(request.setID, request.levelID, request.Seed);

        private void OnApplicationQuit()
        {
            applicationQuitting = true;
            RuntimeShutdown();
        }

        private void OnDestroy()
        {
            RuntimeShutdown();
            if (applicationQuitting)
                return;
            if (soundController != null)
            {
                DestroyImmediate(soundController.gameObject);
                soundController = null;
            }
            if (gameSceneHandle.IsValid())
            {
                AsyncOperationHandle<SceneInstance> handle = gameSceneHandle;
                gameSceneHandle = default;
                if (handle.IsDone)
                    ReleaseGameScene(handle);
                else
                    handle.Completed += ReleaseGameScene;
            }
        }

        private void OnEnable()
        {
            playerInputSO.pause.OnRaised += OnPauseRequested;
            gameFlowSO.startLevel.OnRaised += OnStartLevel;
            gameFlowSO.restartLevel.OnRaised += OnRestartLevel;
            gameFlowSO.returnToMenu.OnRaised += ReturnToMenu;
        }

        private void OnDisable()
        {
            playerInputSO.pause.OnRaised -= OnPauseRequested;
            gameFlowSO.startLevel.OnRaised -= OnStartLevel;
            gameFlowSO.restartLevel.OnRaised -= OnRestartLevel;
            gameFlowSO.returnToMenu.OnRaised -= ReturnToMenu;
        }

        private void OnPauseRequested()
        {
            menuStateSO.RequestPause(!menuStateSO.isWorldPaused.Value);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                PauseOnFocusLoss();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
                PauseOnFocusLoss();
        }

        private void PauseOnFocusLoss()
        {
            menuStateSO.RequestPause(true, 0f);
        }

        private void SwitchState(GameFlowSO.State newState, params object[] args)
        {
            playerInputSO.ResetGameplay();
            if (actualStateCoroutine != null)
                StopCoroutine(actualStateCoroutine);
            gameFlowSO.isLoading.SetValueWithoutNotify(true);
            gameFlowSO.ActualState = newState;
            if (newState == GameFlowSO.State.Level) gameFlowSO.Level = new LevelRequest(args[0] as string, args[1] as string, args[2] as int?);
            gameFlowSO.ActualLevelID = newState == GameFlowSO.State.Level ? args[1] as string : null;
            gameFlowSO.changed.Raise();

            switch (newState)
            {
                case GameFlowSO.State.SplashBegin:
                    actualStateCoroutine = StartCoroutine(SplashBeginCoroutine());
                    break;

                case GameFlowSO.State.GameBegin:
                    actualStateCoroutine = StartCoroutine(GameBeginCoroutine());
                    break;

                case GameFlowSO.State.Menu:
                    actualStateCoroutine = StartCoroutine(MenuCoroutine());
                    break;

                case GameFlowSO.State.Level:
                    actualStateCoroutine = StartCoroutine(LevelCoroutine(args[0] as string, args[1] as string, args[2] as int?));
                    break;
            }
        }

        private IEnumerator FadeOutAmbientAll()
        {
            IEnumerator FadeOutAmbient(AmbientController ac)
            {
                if (ac && ac.CurrentIndex != -1)
                {
                    float fadeOut = ac.Clips[ac.CurrentIndex].fadeOut;
                    ac.Stop();
                    yield return new WaitForSeconds(fadeOut);
                }
            }

            if (AmbientController.Instances == null) yield break;
            var acMenu  = AmbientController.Instances.FirstOrDefault(element => element.Key == "MenuAmbient").Value;
            var acLevel = AmbientController.Instances.FirstOrDefault(element => element.Key != "MenuAmbient").Value;
            yield return FadeOutAmbient(acMenu);
            yield return FadeOutAmbient(acLevel);
        }

        private IEnumerator FinishPlayerRide()
        {
            cameraSO.Follow(null, false);

            bool pass = false;
            DynamicRoad.Instance.End(() => pass = true);
            yield return new WaitUntil(() => pass);

            PlayerController player = GameObject.Find("Player").GetComponent<PlayerController>();
            if (player && player.DamageController)
                player.End();

            if (!PoolController.Instances["LevelPool"].IsDespawned)
            {
                pass = false;
                PoolController.Instances["LevelPool"].Despawn(() => pass = true);
                yield return new WaitUntil(() => pass);
            }
        }

        private IEnumerator MenuPoolLoad()
        {
            if (PoolController.Instances["MenuPool"].LoadedSet != "Menu")
            {
                bool? loadResult = default;
                PoolController.Instances["MenuPool"].Load("Menu", null, 0, (result) => loadResult = result);
                yield return new WaitUntil(() => loadResult.HasValue);

                if (!loadResult.Value)
                    FailStartup("Cannot initialize the menu pool: " + PoolController.Instances["MenuPool"].LastError);
            }
        }

        private IEnumerator AccountInit()
        {
            if (!gameFlowSO.WasSaveLoaded)
            {
                bool? loadResult = default;
                accountSO.LoadAsync((result) => loadResult = result);
                yield return new WaitUntil(() => loadResult.HasValue);

                if (!loadResult.Value)
                {
                    FailStartup("Cannot initialize the account.");
                    yield break;
                }

                localizationSO.requestLocaleChange.Raise(accountSO.Language);
                yield return new WaitUntil(() => !localizationSO.isChangingLocale.Value);
                if (!localizationSO.isReady.Value)
                {
                    FailStartup(localizationSO.Error);
                    yield break;
                }

                accountSO.requestSave.Raise();
                gameFlowSO.WasSaveLoaded = true;
            }
        }

        private IEnumerator SplashBeginCoroutine()
        {
            gameFlowSO.splashBegun.Raise(gameFlowSO);
            yield return null;

            gameFlowSO.PerformancePoints = ToolBox.BenchmarkDevice();
            gameFlowSO.QualityIndex      = ToolBox.GetQualityIndex(gameFlowSO.PerformancePoints);

#if !UNITY_EDITOR
            QualitySettings.SetQualityLevel(gameFlowSO.QualityIndex, true);
#endif

            UnityEngine.Random.InitState(Environment.TickCount);
            Application.targetFrameRate = 60;
            yield return new WaitForSeconds(0.5f);

            if (soundController == null)
            {
                soundController = Instantiate(soundControllerPrefab);
                soundController.name = soundControllerPrefab.name;
            }

            SplashPanel.Instance.Show(true, 0f);
            gameSceneHandle = Addressables.LoadSceneAsync(gameScene.RuntimeKey, LoadSceneMode.Single, true);
            float revealUntil = Time.realtimeSinceStartup + 1.2f;
            yield return gameSceneHandle;
            if (gameSceneHandle.Status != AsyncOperationStatus.Succeeded)
            {
                string error = "Unable to load the Game scene: " + gameSceneHandle.OperationException;
                Addressables.Release(gameSceneHandle);
                gameSceneHandle = default;
                FailStartup(error);
                yield break;
            }
            while (Time.realtimeSinceStartup < revealUntil)
                yield return null;
            SwitchState(GameFlowSO.State.GameBegin);
        }

        private IEnumerator GameBeginCoroutine()
        {
            gameFlowSO.gameBegun.Raise(gameFlowSO);
            yield return null;

            yield return MenuPoolLoad();
            if (PoolController.Instances["MenuPool"].LoadedSet != "Menu")
                yield break;
            yield return AccountInit();
            if (!gameFlowSO.WasSaveLoaded)
                yield break;
            CanvasController.Instance.HideAllPanels(0f, SplashPanel.Instance.gameObject);
            SwitchState(GameFlowSO.State.Menu);
        }

        private IEnumerator MenuCoroutine()
        {
            gameFlowSO.menuEntered.Raise(gameFlowSO);

            if (!PoolController.Instances["LevelPool"].IsDespawned)
            {
                LoadingPanel.Instance.Show(true, 0.15f);
                yield return new WaitForSeconds(0.15f);
                CanvasController.Instance.HideAllPanels(0f, LoadingPanel.Instance.gameObject);

                VisualEnvironmentController.Instance.Release();
                yield return FinishPlayerRide();
            }
            else
                VisualEnvironmentController.Instance.Release();

            yield return FadeOutAmbientAll();
            if (!AmbientController.InstanceExists("MenuAmbient"))
                PoolController.Instances["MenuPool"].Spawn("MenuAmbient");
            AmbientController.Instances["MenuAmbient"].Play(0);

            MenuBackground.Instance.Begin();
            VisualEnvironmentController.Instance.Prepare(menuVisualEnvironment, MenuBackground.Instance.AvatarPointMain, cameraSO.Rig.GetChild(0));

            RootPanel.Instance.Show(true, 0f);
            UpperPanelMenu.Instance.Show(true, 0f);

            GameObject.Find("Player").transform.position = Vector3.zero;
            yield return new WaitForSeconds(1.3f);

            VisualEnvironmentController.Instance.Activate();
            LoadingPanel.Instance.Show(false, 0.05f);
            SplashPanel.Instance.Show(false, 0.05f);
            gameFlowSO.isLoading.Value = false;
            gameFlowSO.changed.Raise();

        }

        private IEnumerator LevelCoroutine(string setID, string levelID, int? seed)
        {
            gameFlowSO.levelEntered.Raise(new LevelRequest(setID, levelID, seed));
            Level level = LevelLibrary.Instance.GetLevel(levelID);

            LoadingPanel.Instance.Show(true, 0.15f);
            yield return new WaitForSeconds(0.15f);
            CanvasController.Instance.HideAllPanels(0f, LoadingPanel.Instance.gameObject);

            VisualEnvironmentController.Instance.Release();
            MenuBackground.Instance.End();

            yield return FinishPlayerRide();
            yield return FadeOutAmbientAll();

            if (PoolController.Instances["LevelPool"].LoadedSet != setID || PoolController.Instances["LevelPool"].LoadedLevel != level.nameShort)
            {
                bool? loadResult = default;
                PoolController.Instances["LevelPool"].Load(setID, level.nameShort, 3, (result) => loadResult = result);
                yield return new WaitUntil(() => loadResult.HasValue);

                if (!loadResult.Value)
                {
                    Debug.LogError("Cannot initialize the level pool: " + PoolController.Instances["LevelPool"].LastError, this);
                    SwitchState(GameFlowSO.State.Menu);
                    yield break;
                }
            }

            bool pass = false;
            DynamicRoad.Instance.Begin(level.nameShort, seed, () => pass = true);
            yield return new WaitUntil(() => pass);

            PlayerController player = GameObject.Find("Player").GetComponent<PlayerController>();
            player.Begin(AvatarLibrary.Instance.GetAvatar(accountSO.SelectedAvatar),
                         accountSO.GetAvatarUpgrades(accountSO.SelectedAvatar).Where(element => element.equipped).ToList());
            runSessionSO.Begin(new LevelRequest(setID, levelID, seed), accountSO.SelectedAvatar);

            StartSegment startSegment = StartSegment.Instances[$"{level.nameShort}Floor_Start"];
            pass = false;
            startSegment.Set(() => pass = true);
            yield return new WaitUntil(() => pass);

            cameraSO.Follow(player.transform, true);
            DynamicRoad.Instance.Follow(player.PathFollower);
            VisualEnvironmentController.Instance.Prepare(level.visualEnvironment, player.transform, null, player.PathFollower, player.transform);

            HUDPanel.Instance.Show(true, 0.15f, player.PathFollower);
            UpperPanel.Instance.Show(true, 0.15f, player.PathFollower);
            yield return new WaitForSeconds(0.5f);

            VisualEnvironmentController.Instance.Activate();
            LoadingPanel.Instance.Show(false, 0.05f);
            foreach (var render in UI3DRender.Instances)
                render.Value.UnsetModel();


            startSegment.Go(null);
            gameFlowSO.isLoading.Value = false;
            gameFlowSO.changed.Raise();
        }

        private void FailStartup(string error)
        {
            startupBegun = false;
            actualStateCoroutine = null;
            StartupFailed?.Invoke(error);
        }

        public void RuntimeShutdown(bool isApplicationQuitting = false)
        {
            applicationQuitting |= isApplicationQuitting;
            if (shuttingDown)
                return;

            shuttingDown = true;
            if (actualStateCoroutine != null)
            {
                StopCoroutine(actualStateCoroutine);
                actualStateCoroutine = null;
            }
            playerInputSO.ResetGameplay();
            if (UI3DRender.Instances != null)
            {
                foreach (UI3DRender render in UI3DRender.Instances.Values.ToArray())
                    if (render != null)
                        render.UnsetModel();
            }
            if (MenuBackground.InstanceExists)
                MenuBackground.Instance.End();
            if (gameSceneHandle.IsValid() && gameSceneHandle.Status == AsyncOperationStatus.Succeeded && gameSceneHandle.Result.Scene.isLoaded)
            {
                foreach (GameObject root in gameSceneHandle.Result.Scene.GetRootGameObjects())
                    if (root != null)
                        root.SetActive(false);
            }
            if (PoolController.Instances != null)
            {
                foreach (PoolController pool in PoolController.Instances.Values.ToArray())
                    if (pool != null)
                        pool.Shutdown();
            }
            if (soundController != null)
                soundController.gameObject.SetActive(false);
        }

        private static void ReleaseGameScene(AsyncOperationHandle<SceneInstance> handle)
        {
            if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result.Scene.isLoaded)
            {
                foreach (GameObject root in handle.Result.Scene.GetRootGameObjects())
                    if (root != null)
                        root.SetActive(false);
                Addressables.UnloadSceneAsync(handle);
            }
            else
                Addressables.Release(handle);
        }
    }
}
