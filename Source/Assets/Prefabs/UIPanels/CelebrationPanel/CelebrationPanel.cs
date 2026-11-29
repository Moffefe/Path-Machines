using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Presents an already completed unlock and returns to its caller exactly once.</summary>
    public class CelebrationPanel : Singleton<CelebrationPanel>
    {
        public enum Option { Avatar, Level, Upgrade }

        public bool Interactable => isOpen && revealFinished && panelController.Interactable && modal.Interactable;
        public string AvatarID { get; private set; }
        public string LevelID { get; private set; }
        public Action OnResult { get; private set; }
        public Option CurrentOption { get; private set; }

        [Header("Shared contracts")]
        [SerializeField] private PresentationSO presentationSO;
        [SerializeField] private CameraStateSO cameraSO;
        [SerializeField] private AccountStateSO accountSO;
        [SerializeField] private LocalizationSO localizationSO;
        [Header("Dialog")]
        [SerializeField] private PanelController panelController;
        [SerializeField] private PcbModal modal;
        [SerializeField] private TMP_Text header;
        [SerializeField] private TMP_Text itemName;
        [SerializeField] private ButtonController continueButton;
        [SerializeField] private Image backdrop;
        [SerializeField] private CanvasGroup details;
        [SerializeField] private CanvasGroup hints;
        [Header("Preview")]
        [SerializeField] private RectTransform preview;
        [SerializeField] private RawImage image3D;
        [SerializeField] private Image plinth;
        [Tooltip("Normalized model contact point on the aspect-preserved plinth.")][SerializeField] private Vector2 plinthContactPoint = new Vector2(.5f, .61f);
        [Header("Unlock sequence")]
        [SerializeField] private ParticleSystem scanPrefab;
        [SerializeField] private ParticleSystem steamPrefab;
        [Tooltip("Width of the plinth in the particle prefabs' local units.")][SerializeField, Min(.1f)] private float effectSurfaceWidth = 4.1f;
        [SerializeField, Min(1f)] private float closeUpScale = 1.5f;
        [Tooltip("Time from the first scan to opening the two steam valves.")][SerializeField, Min(0f)] private float steamDelay = .48f;
        [Tooltip("Time for the steam to clear before the plinth starts moving.")][SerializeField, Min(.01f)] private float steamDuration = 1.48f;
        [SerializeField, Min(.01f)] private float slideDuration = .56f;
        [Header("Localization")]
        [SerializeField] private LocalizedString localizedUnlocked;
        [SerializeField] private LocalizedString localizedContinue;

        private Avatar avatar;
        private Level level;
        private Upgrade upgrade;
        private LocalizedString upgradeLabel;
        private UI3DRender render;
        private Transform previewModel;
        private Color restingBackdrop;
        private Vector2 contentsCenter;
        private float slideProgress;
        private bool isOpen;
        private bool completed;
        private bool revealFinished;
        private bool previewPlacementPending;
        private Coroutine revealCoroutine;



        #region Event Handlers
        public void OnContinueClick()
        {
            if (!Interactable || completed) return;
            completed = true;
            Action callback = OnResult;
            OnResult = null;
            Show(false, 0f);
            callback?.Invoke();
        }

        private void OnLocaleChanged()
        {
            if (isOpen && localizationSO.isReady.Value) Refresh();
        }

        private void OnViewChanged(CameraStateSO _) { if (isOpen) ReShow(0f); }
        #endregion

        #region MonoBehaviour Methods
        protected override void Awake()
        {
            restingBackdrop = backdrop.color;
            panelController.SetBackAction(OnContinueClick);
            base.Awake();
        }

        private void OnEnable()
        {
            continueButton.ButtonExposed.onClick.AddListener(OnContinueClick);
            cameraSO.screenSizeChanged.OnRaised += OnViewChanged;
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
        }

        private void Start()
        {
            if (!isOpen) Show(false, 0f);
        }

        private void OnDisable()
        {
            continueButton.ButtonExposed.onClick.RemoveListener(OnContinueClick);
            cameraSO.screenSizeChanged.OnRaised -= OnViewChanged;
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            isOpen = false;
            Revert();
        }

        private void OnRectTransformDimensionsChange() { if (isOpen) previewPlacementPending = true; }

        private void LateUpdate()
        {
            if (!previewPlacementPending || previewModel == null || render.Model != previewModel) return;
            Canvas.ForceUpdateCanvases();
            RefreshPlacement();
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime, List<object> parameters = null, Option? option = null)
        {
            if (toggle)
            {
                Revert();
                CurrentOption = option.Value;
                AvatarID = CurrentOption != Option.Level ? (string)parameters[0] : null;
                LevelID = CurrentOption == Option.Level ? (string)parameters[0] : null;
                OnResult = (Action)parameters[1];
                upgrade = CurrentOption == Option.Upgrade ? (Upgrade)parameters[2] : null;
                upgradeLabel = CurrentOption == Option.Upgrade ? (LocalizedString)parameters[3] : null;
                bool showAvatar = CurrentOption == Option.Avatar || (upgrade != null && (upgrade.menuPreview == null || upgrade.hook == "Face"));
                avatar = showAvatar ? AvatarLibrary.Instance.Avatars.First(item => item.name == AvatarID) : null;
                level = CurrentOption == Option.Level ? LevelLibrary.Instance.Levels.First(item => item.name == LevelID) : null;
                isOpen = true;
                completed = revealFinished = false;
                panelController.Show(true, 0f);
                Refresh();
                modal.Show(true, fadeTime, continueButton.ButtonExposed);
                modal.SetInteractable(false);
                RefreshRevealPose(0f);
                revealCoroutine = StartCoroutine(RevealCoroutine());
            }
            else
            {
                if (!gameObject.activeSelf) return;
                if (isOpen) modal.Show(false, fadeTime);
                isOpen = false;
                if (revealCoroutine != null) StopCoroutine(revealCoroutine);
                revealCoroutine = null;
                panelController.Show(false, fadeTime);
                if (fadeTime <= 0f) Revert();
            }
        }

        public void ReShow(float fadeTime)
        {
            if (!isOpen) return;
            Refresh();
            if (revealFinished) modal.Show(true, fadeTime, continueButton.ButtonExposed);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                panelController = GetComponent<PanelController>();
                ToolBox.CheckPanelReferences(transform, panelController, modal, header, itemName, continueButton, backdrop, details, hints, preview, image3D, plinth);
                if (presentationSO == null || cameraSO == null || accountSO == null || localizationSO == null || scanPrefab == null || steamPrefab == null) throw new Exception();
            }
            catch (Exception exception) { Debug.LogError($"Incorrect CelebrationPanel: {ToolBox.GetChildPath(root, toValidate, true)}. {exception.Message}"); }
        }
#endif
        #endregion

        private void Refresh()
        {
            modal.SetAlternateDecoration(CurrentOption != Option.Level);
            header.text = localizedUnlocked.GetLocalizedString();
            itemName.text = CurrentOption == Option.Avatar ? avatar.Name : CurrentOption == Option.Level ? level.Name : upgradeLabel.GetLocalizedString();
            continueButton.SetText(localizedContinue.GetLocalizedString());
            continueButton.SetInteractable(revealFinished);
            continueButton.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.None };
            modal.SetSubmitHint(localizedContinue);
            modal.SetCancelHint(localizedContinue);
            RefreshPreview();
        }

        private void RefreshPreview()
        {
            render = UI3DRender.Instances["UI3DRender_0"];
            if (previewModel == null || render.Model != previewModel)
            {
                string modelID = avatar != null ? AvatarID : level != null ? level.miniature : upgrade.name;
                SpawnLink spawn = PoolController.Instances["MenuPool"].Spawn(modelID);
                previewModel = spawn.S.transform;
                if (avatar != null) spawn.S.GetComponent<AvatarController>().Begin(accountSO.GetEquippedAvatarUpgrades(AvatarID).ToList());
                render.SetModel(spawn, avatar != null ? 2 : 1, avatar != null ? avatar.positionCorrection : Vector3.zero);
                render.Rotate(false);
                render.SetViewRotation(avatar == null && upgrade != null ? 200f : 160f, 13f);
                image3D.texture = render.RenderTexture;
            }
            previewPlacementPending = true;
        }

        private void Revert()
        {
            if (revealCoroutine != null) StopCoroutine(revealCoroutine);
            revealCoroutine = null;
            if (render != null && previewModel != null && render.Model == previewModel) render.UnsetModel();
            previewModel = null;
            previewPlacementPending = false;
            image3D.texture = null;
            OnResult = null;
        }

        private IEnumerator RevealCoroutine()
        {
            var scan = render.PrepareSurfaceEffect(scanPrefab, effectSurfaceWidth);
            var steam = render.PrepareSurfaceEffect(steamPrefab, effectSurfaceWidth);
            Canvas.ForceUpdateCanvases();
            RefreshPlacement();
            scan.Play(true);
            presentationSO.PlaySound(SoundCue.BuyRobot_0);
            yield return new WaitForSecondsRealtime(steamDelay);
            if (steam != null && render.Model == previewModel) steam.Play(true);
            presentationSO.PlaySound(SoundCue.UnlockSteam);
            yield return new WaitForSecondsRealtime(steamDuration);
            float elapsed = 0f;
            while (elapsed < slideDuration)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                RefreshRevealPose(Mathf.Clamp01(elapsed / slideDuration));
            }
            revealFinished = true;
            revealCoroutine = null;
            hints.blocksRaycasts = hints.interactable = true;
            continueButton.SetInteractable(true);
            modal.SetInteractable(true);
        }

        private void RefreshPlacement()
        {
            contentsCenter = render.FitModelOnSurface(image3D, plinth, plinthContactPoint).center;
            RefreshRevealPose(slideProgress);
            previewPlacementPending = false;
        }

        private void RefreshRevealPose(float progress)
        {
            slideProgress = progress;
            Rect window = ((RectTransform)preview.parent).rect;
            Vector2 dock = (preview.anchorMin + preview.anchorMax) * .5f;
            float travel = Mathf.SmoothStep(0f, 1f, progress);
            float fit = Mathf.Min(window.height / Mathf.Max(1f, preview.rect.height), window.width / Mathf.Max(1f, preview.rect.width));
            float zoom = Mathf.Min(closeUpScale, .94f * fit);
            preview.anchoredPosition = (Vector2.Scale(window.size, Vector2.one * .5f - dock) - contentsCenter * zoom) * (1f - travel);
            preview.localScale = Vector3.one * Mathf.Lerp(zoom, 1f, travel);
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, 1f, progress));
            details.alpha = hints.alpha = fade;
            hints.blocksRaycasts = hints.interactable = revealFinished;
            backdrop.color = Color.Lerp(new Color(.027f, .059f, .098f, 1f), restingBackdrop, fade);
        }
    }
}
