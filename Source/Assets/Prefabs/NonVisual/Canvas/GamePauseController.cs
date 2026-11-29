using UnityEngine;



namespace CrazePath
{
    /// <summary>Owns the world clock and derives input availability from game and menu state.</summary>
    [DisallowMultipleComponent]
    public class GamePauseController : MonoBehaviour
    {
        [SerializeField] private MenuStateSO menuStateSO;
        [SerializeField] private GameFlowSO gameFlowSO;
        [SerializeField] private RunSessionSO runSessionSO;
        [SerializeField] private PlayerInputSO playerInputSO;

        private float timeScaleBeforePause = 1f;
        private bool ownsPause;



        #region Event Handlers
        private void OnPauseRequested(PauseRequest request)
        {
            Refresh();
            if (request.paused && !menuStateSO.canPause.Value) return;
            if (request.paused == menuStateSO.isWorldPaused.Value) return;
            if (request.paused)
            {
                timeScaleBeforePause = Time.timeScale;
                ownsPause = true;
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
            else
                ReleaseClock();
            playerInputSO.ResetGameplay();
            menuStateSO.isWorldPaused.SetValueWithoutNotify(request.paused);
            Refresh();
            menuStateSO.pauseApplied.Raise(request);
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake()
        {
            menuStateSO.ResetRuntime();
        }

        private void OnEnable()
        {
            menuStateSO.requestPause.OnRaised += OnPauseRequested;
            menuStateSO.changed.OnRaised += Refresh;
            gameFlowSO.changed.OnRaised += Refresh;
            runSessionSO.changed.OnRaised += Refresh;
        }

        private void OnDisable()
        {
            menuStateSO.requestPause.OnRaised -= OnPauseRequested;
            menuStateSO.changed.OnRaised -= Refresh;
            gameFlowSO.changed.OnRaised -= Refresh;
            runSessionSO.changed.OnRaised -= Refresh;
            ReleaseClock();
            menuStateSO.ResetRuntime();
        }
        #endregion

        private void Refresh()
        {
            bool inRun = gameFlowSO.ActualState == GameFlowSO.State.Level && !gameFlowSO.isLoading.Value && runSessionSO.isActive.Value;
            bool canControl = inRun && runSessionSO.hasStarted.Value && runSessionSO.isAlive.Value && !runSessionSO.isFinished.Value;
            if (!inRun && ownsPause)
            {
                ReleaseClock();
                menuStateSO.isWorldPaused.SetValueWithoutNotify(false);
                menuStateSO.pauseApplied.Raise(new PauseRequest { paused = false, fadeTime = 0f });
            }
            menuStateSO.canPause.SetValueWithoutNotify(canControl && !menuStateSO.isWorldPaused.Value && !menuStateSO.IsBlocked);
            menuStateSO.gameplayAllowed.Value = canControl && !menuStateSO.isWorldPaused.Value && !menuStateSO.IsBlocked;
        }

        private void ReleaseClock()
        {
            if (ownsPause)
            {
                Time.timeScale = timeScaleBeforePause;
                AudioListener.pause = false;
                ownsPause = false;
            }
        }
    }
}
