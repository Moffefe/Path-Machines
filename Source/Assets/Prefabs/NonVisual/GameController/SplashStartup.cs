using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Loads the startup dependency graph while the built-in splash stays independent of game state.</summary>
    [DisallowMultipleComponent]
    public sealed class SplashStartup : MonoBehaviour
    {
        public string Error { get; private set; }

        [Tooltip("Addressable startup data; the built-in scene must not directly reference its runtime assets.")][SerializeField] private AssetReferenceT<StartupContentSO> startupContent;
        [Tooltip("State-free artwork displayed until the runtime splash is ready.")][SerializeField] private GameObject initialArtwork;
        [Tooltip("State-free startup error controls, separate from the initial artwork.")][SerializeField] private GameObject failurePanel;
        [Tooltip("Generic startup failure message. Diagnostic details stay in the log.")][SerializeField] private Text failureMessage;

        private AsyncOperationHandle<StartupContentSO> startupHandle;
        private Coroutine initialization;
        private Coroutine shutdown;
        private GameController gameController;
        private readonly List<GameObject> runtimeRoots = new();
        private bool applicationQuitting;
        private bool shuttingDown;



        #region Event Handlers
        private void OnStartupFailed(string error)
        {
            Error = error;
            failureMessage.text = "Unable to start the game.";
            failurePanel.SetActive(true);
            Button button = failurePanel.GetComponentInChildren<Button>();
            if (button != null)
                button.Select();
            Debug.LogError(error, this);
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            Retry();
        }

        private void OnDestroy()
        {
            if (applicationQuitting)
                return;

            PrepareRuntimeShutdown();
            // A removed lifetime owner must finish subscriber destruction before releasing their assets.
            foreach (GameObject root in runtimeRoots)
                if (root != null)
                    DestroyImmediate(root);
            runtimeRoots.Clear();
            gameController = null;
            ReleaseStartupContent();
        }

        private void OnApplicationQuit()
        {
            applicationQuitting = true;
            PrepareRuntimeShutdown();
        }
        #endregion

        #region Public Methods
        public void Retry()
        {
            if (!shuttingDown && initialization == null)
                initialization = StartCoroutine(Initialize());
        }

        public void Quit()
        {
            Application.Quit();
        }

        /// <summary>Destroys owned runtime objects before releasing the dependencies used by their event handlers.</summary>
        public void Shutdown()
        {
            if (!shuttingDown && shutdown == null)
                shutdown = StartCoroutine(ShutdownCoroutine());
        }
        #endregion

        private IEnumerator Initialize()
        {
            Error = null;
            failurePanel.SetActive(false);
            initialArtwork.SetActive(gameController == null);
            yield return null;

            if (gameController == null)
            {
                startupHandle = Addressables.LoadAssetAsync<StartupContentSO>(startupContent.RuntimeKey);
                yield return startupHandle;
                if (startupHandle.Status != AsyncOperationStatus.Succeeded)
                {
                    string error = "Unable to load startup content: " + startupHandle.OperationException;
                    Addressables.Release(startupHandle);
                    startupHandle = default;
                    initialization = null;
                    OnStartupFailed(error);
                    yield break;
                }

                GameObject sourceRoot = startupHandle.Result != null ? startupHandle.Result.RuntimeRoot : null;
                GameController[] controllers = sourceRoot != null ? sourceRoot.GetComponentsInChildren<GameController>(true) : System.Array.Empty<GameController>();
                if (sourceRoot == null || sourceRoot.activeSelf || controllers.Length != 1)
                {
                    Addressables.Release(startupHandle);
                    startupHandle = default;
                    initialization = null;
                    OnStartupFailed("Startup content must contain one GameController under an inactive root.");
                    yield break;
                }

                GameObject container = Instantiate(sourceRoot);
                int rootCount = container.transform.childCount;
                Transform[] roots = new Transform[rootCount];
                bool[] activeRoots = new bool[rootCount];
                gameController = container.GetComponentInChildren<GameController>(true);
                gameController.StartupFailed += OnStartupFailed;

                for (int i = 0; i < rootCount; ++i)
                {
                    roots[i] = container.transform.GetChild(i);
                    runtimeRoots.Add(roots[i].gameObject);
                    activeRoots[i] = roots[i].gameObject.activeSelf;
                    roots[i].gameObject.SetActive(false);
                }
                for (int i = 0; i < rootCount; ++i)
                    roots[i].SetParent(null, true);
                initialArtwork.SetActive(false);
                for (int i = 0; i < rootCount; ++i)
                    roots[i].gameObject.SetActive(activeRoots[i]);
                Destroy(container);
                yield return null;
            }

            initialArtwork.SetActive(false);
            initialization = null;
            gameController.BeginStartup();
        }

        private IEnumerator ShutdownCoroutine()
        {
            PrepareRuntimeShutdown();
            foreach (GameObject root in runtimeRoots)
                if (root != null)
                    Destroy(root);
            yield return null;
            runtimeRoots.Clear();
            gameController = null;
            ReleaseStartupContent();
            shutdown = null;
        }

        private void PrepareRuntimeShutdown()
        {
            shuttingDown = true;
            if (initialization != null)
            {
                StopCoroutine(initialization);
                initialization = null;
            }
            if (gameController != null)
            {
                gameController.StartupFailed -= OnStartupFailed;
                gameController.RuntimeShutdown(applicationQuitting);
            }
            foreach (GameObject root in runtimeRoots)
                if (root != null)
                    root.SetActive(false);
        }

        private void ReleaseStartupContent()
        {
            if (startupHandle.IsValid())
            {
                Addressables.Release(startupHandle);
                startupHandle = default;
            }
        }
    }
}
