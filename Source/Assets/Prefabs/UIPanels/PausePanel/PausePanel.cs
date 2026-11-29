using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;



namespace CrazePath
{
    /// <summary>Presents the paused run and its active challenge in the shared desktop modal.</summary>
    public class PausePanel : Singleton<PausePanel>
    {
        public bool Interactable => panelController.Interactable && modal.Interactable;
        public bool CanPause => menuStateSO.canPause.Value;

        [Tooltip("Shared ChallengeState contract.")][SerializeField] private ChallengeStateSO challengeSO;
        [Tooltip("Shared MenuState contract.")][SerializeField] private MenuStateSO menuStateSO;
        [Tooltip("Shared Presentation contract.")][SerializeField] private PresentationSO presentationSO;
        [Tooltip("Shared CameraState contract.")][SerializeField] private CameraStateSO cameraSO;
        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared confirmed localization state.")][SerializeField] private LocalizationSO localizationSO;
        [Tooltip("Localized text: Pause.")][SerializeField] private LocalizedString localizedPause;
        [Tooltip("Localized text: NoActiveChallenge.")][SerializeField] private LocalizedString localizedNoActiveChallenge;
        [Tooltip("Localized text: PausePanel.Resume.")][SerializeField] private LocalizedString localizedResume;

        [SerializeField] private PanelController panelController;
        [SerializeField] private PcbModal modal;
        [SerializeField] private TMP_Text headerText;
        [SerializeField] private TMP_Text challengeDescText;
        [SerializeField] private ButtonController resume;
        [Header("Microswitch")]
        [SerializeField] private GameObject microswitch;
        [SerializeField] private AnimationClip resumeMotion;

        private Tween resumeTween;



        #region Event Handlers
        public void OnResumeClick()
        {
            if (!panelController.Interactable || resumeTween != null || !menuStateSO.isWorldPaused.Value) return;

            modal.SetInteractable(false);
            resumeTween = DOVirtual.Float(0f, resumeMotion.length, resumeMotion.length, time => resumeMotion.SampleAnimation(microswitch, time))
                .SetEase(Ease.Linear).SetUpdate(true).OnComplete(() =>
                {
                    resumeTween = null;
                    menuStateSO.RequestPause(false, 0.05f);
                });
        }

        private void OnViewChanged(CameraStateSO _)
        {
            if (CanPause) menuStateSO.RequestPause(true, 0f);
            if (Interactable) ReShow(0f);
        }

        private void OnLocaleChanged()
        {
            if (localizationSO.isReady.Value && gameFlowSO.WasSaveLoaded)
                Refresh();
        }
        #endregion

        #region MonoBehaviour Methods
        protected override void Awake()
        {
            panelController.SetBackAction(OnResumeClick);
            base.Awake();
        }

        private void OnEnable()
        {
            resume.ButtonExposed.onClick.AddListener(OnResumeClick);
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
            cameraSO.screenSizeChanged.OnRaised += OnViewChanged;
        }

        private void OnDisable()
        {
            resume.ButtonExposed.onClick.RemoveListener(OnResumeClick);
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            cameraSO.screenSizeChanged.OnRaised -= OnViewChanged;
            Revert();
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime)
        {
            if (!toggle) Revert();
            panelController.Show(toggle, toggle ? 0f : fadeTime);

            if (toggle)
            {
                HUDPanel.Instance.Show(false, 0f);
                UpperPanel.Instance.Show(false, 0f);
                if (fadeTime > 0f)
                    presentationSO.PlaySound(SoundCue.PauseIn);
                Refresh();
            }
            else if (gameFlowSO.ActualState == GameFlowSO.State.Level && HUDPanel.Instance.PathFollower && UpperPanel.Instance.PathFollower)
            {
                HUDPanel.Instance.Show(true, 0.15f, HUDPanel.Instance.PathFollower);
                UpperPanel.Instance.Show(true, 0.15f, UpperPanel.Instance.PathFollower);
            }

            modal.Show(toggle, fadeTime, resume.ButtonExposed);
            if (resumeTween != null) modal.SetInteractable(false);
        }

        public void ReShow(float fadeTime) => Show(true, fadeTime);

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, panelController, modal, headerText, challengeDescText, resume, microswitch.transform);
            if (resumeMotion == null) Debug.LogError($"Missing microswitch clip: {ToolBox.GetChildPath(root, toValidate, true)}");
        }
#endif
        #endregion

        private void Revert()
        {
            resumeTween?.Kill();
            resumeTween = null;
            resumeMotion.SampleAnimation(microswitch, 0f);
            modal.SetInteractable(false);
        }

        private void Refresh()
        {
            headerText.text = localizedPause.GetLocalizedString();
            resume.Refresh();
            modal.SetSubmitHint(localizedResume);
            modal.SetCancelHint(localizedResume);
            challengeDescText.text = challengeSO.Arbiter != null && challengeSO.Arbiter.IsLevelCompatible(gameFlowSO.ActualLevelID) ? challengeSO.Arbiter.GetCompleteDescription() : localizedNoActiveChallenge.GetLocalizedString();
        }
    }
}
