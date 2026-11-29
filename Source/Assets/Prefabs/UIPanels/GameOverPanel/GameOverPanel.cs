using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Presents the completed run and keeps reward collection separate from finalizing its statistics.</summary>
    public class GameOverPanel : Singleton<GameOverPanel>
    {
        public bool Interactable => panelController.Interactable && modal.Interactable && !exitPending;

        [Header("Shared contracts")]
        [SerializeField] private RunSessionSO runSessionSO;
        [SerializeField] private PresentationSO presentationSO;
        [SerializeField] private CameraStateSO cameraSO;
        [SerializeField] private GameFlowSO gameFlowSO;
        [SerializeField] private AccountStateSO accountSO;
        [SerializeField] private LocalizationSO localizationSO;
        [Header("Result modal")]
        [SerializeField] private PanelController panelController;
        [SerializeField] private PcbModal modal;
        [SerializeField] private TMP_Text headerText;
        [SerializeField] private TMP_Text verdictText;
        [SerializeField] private TMP_Text distanceValue;
        [SerializeField] private TMP_Text fruitsValue;
        [SerializeField] private TMP_Text prizeDistanceValue;
        [SerializeField] private TMP_Text prizeFruitsValue;
        [SerializeField] private TMP_Text totalValue;
        [SerializeField] private ButtonController collect;
        [SerializeField] private ButtonController menu;
        [SerializeField] private ButtonController retry;
        [Header("Reward counter")]
        [SerializeField] private GameObject rewardCounter;
        [SerializeField] private AnimationClip claimMotion;
        [Header("Machine preview")]
        [SerializeField] private RawImage preview;
        [SerializeField] private Image plinth;
        [Tooltip("Contact point on the pedestal sprite, measured from its bottom-left corner.")][SerializeField] private Vector2 plinthContactPoint = new Vector2(.5f, .61f);
        [Tooltip("Viewing elevation matching the ellipse of the pedestal surface.")][SerializeField, Range(0f, 60f)] private float previewElevation = 13f;
        [Header("Localized labels")]
        [SerializeField] private LocalizedString localizedGameOver;
        [SerializeField] private LocalizedString localizedGameOverPanelVerdict0;
        [SerializeField] private LocalizedString localizedGameOverPanelVerdict1;
        [SerializeField] private LocalizedString localizedGameOverPanelVerdict2;
        [SerializeField] private LocalizedString localizedCollect;
        [SerializeField] private LocalizedString localizedClaimed;
        [SerializeField] private LocalizedString localizedNoReward;
        [SerializeField] private LocalizedString localizedConfirm;

        private UI3DRender render;
        private AvatarController model;
        private string previewAvatarID;
        private bool previewPlacementPending;
        private bool focusRetryPending;
        private bool claimPending;
        private bool exitPending;
        private Tween claimTween;



        #region Event Handlers
        public void OnCollectClick()
        {
            bool canClaim = Interactable && !claimPending && runSessionSO.isFinished.Value && !runSessionSO.PrizeClaimed && (long)runSessionSO.PrizeFromDistance + runSessionSO.PrizeFromFruits > 0;
            if (!canClaim) return;

            claimPending = true;
            RefreshActions();
            try
            {
                runSessionSO.requestClaimPrize.Raise();
                if (runSessionSO.PrizeClaimed && panelController.Interactable)
                {
                    claimTween = DOVirtual.Float(0f, claimMotion.length, claimMotion.length, time => claimMotion.SampleAnimation(rewardCounter, time))
                        .SetEase(Ease.Linear).SetUpdate(true).OnComplete(() =>
                        {
                            claimTween = null;
                            if (!panelController.Interactable) return;
                            RefreshActions();
                            modal.SetInteractable(true);
                            focusRetryPending = true;
                        });
                    modal.SetInteractable(false);
                    presentationSO.PlaySound(SoundCue.CoinTick);
                }
            }
            finally
            {
                claimPending = false;
                Refresh();
            }
        }

        public void OnMenuClick()
        {
            if (!Interactable || claimPending || !runSessionSO.isFinished.Value) return;
            exitPending = true;
            modal.SetInteractable(false);
            RefreshActions();
            runSessionSO.requestFinalize.Raise();
            gameFlowSO.ReturnToMenu();
        }

        public void OnRetryClick()
        {
            if (!Interactable || claimPending || !runSessionSO.isFinished.Value) return;
            LevelRequest context = runSessionSO.Context;
            exitPending = true;
            modal.SetInteractable(false);
            RefreshActions();
            runSessionSO.requestFinalize.Raise();
            gameFlowSO.RestartLevel(context.setID, context.levelID, context.Seed);
        }

        private void OnViewChanged(CameraStateSO _)
        {
            if (panelController.Interactable) ReShow(0f);
        }

        private void OnLocaleChanged()
        {
            if (localizationSO.isReady.Value && gameFlowSO.WasSaveLoaded && panelController.Interactable) Refresh();
        }

        private void OnRunChanged()
        {
            if (panelController.Interactable) Refresh();
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            collect.ButtonExposed.onClick.AddListener(OnCollectClick);
            menu.ButtonExposed.onClick.AddListener(OnMenuClick);
            retry.ButtonExposed.onClick.AddListener(OnRetryClick);
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
            cameraSO.screenSizeChanged.OnRaised += OnViewChanged;
            runSessionSO.changed.OnRaised += OnRunChanged;
        }

        private void OnDisable()
        {
            collect.ButtonExposed.onClick.RemoveListener(OnCollectClick);
            menu.ButtonExposed.onClick.RemoveListener(OnMenuClick);
            retry.ButtonExposed.onClick.RemoveListener(OnRetryClick);
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            cameraSO.screenSizeChanged.OnRaised -= OnViewChanged;
            runSessionSO.changed.OnRaised -= OnRunChanged;
            Revert();
        }

        private void OnRectTransformDimensionsChange() => previewPlacementPending = true;

        private void LateUpdate()
        {
            if (previewPlacementPending && model != null && render.Model == model.transform)
            {
                Canvas.ForceUpdateCanvases();
                render.FitModelOnSurface(preview, plinth, plinthContactPoint, .045f);
                previewPlacementPending = false;
            }
            if (focusRetryPending && Interactable && EventSystem.current != null && EventSystem.current.enabled)
            {
                focusRetryPending = false;
                EventSystem.current.SetSelectedGameObject(retry.gameObject);
            }
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime)
        {
            if (toggle)
            {
                bool wasVisible = panelController.Interactable;
                panelController.Show(true, fadeTime);
                HUDPanel.Instance.Show(false, 0f);
                Refresh();
                Selectable focus = !runSessionSO.PrizeClaimed && (long)runSessionSO.PrizeFromDistance + runSessionSO.PrizeFromFruits > 0 ? collect.ButtonExposed : retry.ButtonExposed;
                GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                Selectable current = selected != null && selected.transform.IsChildOf(transform) ? selected.GetComponent<Selectable>() : null;
                if (wasVisible && current != null && current.IsInteractable()) focus = current;
                modal.Show(true, fadeTime, focus);
                if (exitPending || claimTween != null) modal.SetInteractable(false);
                if (!wasVisible) presentationSO.PlaySound(SoundCue.GameOver);
            }
            else
            {
                modal.Show(false, fadeTime);
                panelController.Show(false, fadeTime);
            }
        }

        public void ReShow(float fadeTime) => Show(true, fadeTime);

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, panelController, modal, headerText, verdictText, distanceValue, fruitsValue, prizeDistanceValue, prizeFruitsValue, totalValue, preview, plinth, collect, menu, retry, rewardCounter.transform);
            if (claimMotion == null) Debug.LogError($"Missing reward counter clip: {ToolBox.GetChildPath(root, toValidate, true)}");
        }
#endif
        #endregion

        private void Revert()
        {
            claimTween?.Kill();
            claimTween = null;
            claimMotion.SampleAnimation(rewardCounter, 0f);
            if (render != null && model != null && render.Model == model.transform) render.UnsetModel();
            preview.texture = null;
            render = null;
            model = null;
            previewAvatarID = null;
            previewPlacementPending = false;
            focusRetryPending = false;
            claimPending = false;
            exitPending = false;
        }

        private void Refresh()
        {
            if (!gameObject.activeInHierarchy || !runSessionSO.isFinished.Value) return;
            var culture = localizationSO.Culture;
            headerText.text = localizedGameOver.GetLocalizedString();
            verdictText.gameObject.SetActive(false);
            distanceValue.text = (runSessionSO.Distance / 1000f).ToString("N2", culture) + " km";
            fruitsValue.text = runSessionSO.Fruits.ToString("N0", culture);
            prizeDistanceValue.text = runSessionSO.PrizeFromDistance.ToString("N0", culture) + " mAh";
            prizeFruitsValue.text = runSessionSO.PrizeFromFruits.ToString("N0", culture) + " mAh";
            totalValue.text = ((long)runSessionSO.PrizeFromDistance + runSessionSO.PrizeFromFruits).ToString("N0", culture) + " mAh";
            if (!claimPending && claimTween == null) claimMotion.SampleAnimation(rewardCounter, runSessionSO.PrizeClaimed ? claimMotion.length : 0f);
            modal.SetSubmitHint(localizedConfirm);
            modal.SetCancelHint(null);
            RefreshActions();
            RefreshPreview();
        }

        private void RefreshActions()
        {
            bool hasReward = (long)runSessionSO.PrizeFromDistance + runSessionSO.PrizeFromFruits > 0;
            bool canAct = runSessionSO.isFinished.Value && !claimPending && claimTween == null && !exitPending;
            collect.Refresh();
            menu.Refresh();
            retry.Refresh();
            collect.SetText((runSessionSO.PrizeClaimed && claimTween == null ? localizedClaimed : hasReward ? localizedCollect : localizedNoReward).GetLocalizedString());
            collect.SetInteractable(canAct && hasReward && !runSessionSO.PrizeClaimed);
            menu.SetInteractable(canAct);
            retry.SetInteractable(canAct);
        }

        private void RefreshPreview()
        {
            string avatarID = runSessionSO.AvatarID;
            if (string.IsNullOrEmpty(avatarID)) return;
            render = UI3DRender.Instances["UI3DRender_1"];
            if (model == null || previewAvatarID != avatarID || render.Model != model.transform)
            {
                if (model != null && render.Model == model.transform) render.UnsetModel();
                SpawnLink spawn = PoolController.Instances["MenuPool"].Spawn(avatarID);
                model = spawn.S.GetComponent<AvatarController>();
                model.Begin(accountSO.GetEquippedAvatarUpgrades(avatarID));
                model.Idle();
                render.SetModel(spawn, 2, AvatarLibrary.Instance.GetAvatar(avatarID).positionCorrection, null, Vector3.one * .8f);
                previewAvatarID = avatarID;
            }
            render.Rotate(false);
            render.SetViewRotation(160f, previewElevation);
            preview.texture = render.RenderTexture;
            previewPlacementPending = true;
        }
    }
}
