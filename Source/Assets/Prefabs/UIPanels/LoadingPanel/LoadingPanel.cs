using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Shows falling electronics and the equipped player's running avatar while the next view is prepared.</summary>
    public class LoadingPanel : Singleton<LoadingPanel>
    {
        public bool Interactable => panelController.Interactable;

        [Header("Shared contracts")]
        [SerializeField] private PresentationSO presentationSO;
        [SerializeField] private AccountStateSO accountSO;
        [SerializeField] private LocalizationSO localizationSO;
        [Tooltip("Localized loading label; dots are animated independently.")][SerializeField] private LocalizedString localizedLoadingPanelLoading;

        [Header("Loading presentation")]
        [SerializeField] private PanelController panelController;
        [SerializeField] private RawImage robotImage;
        [SerializeField] private TMP_Text loadingText;

        private UI3DRender render;
        private AvatarController model;
        private Animator[] animators;
        private AnimatorUpdateMode[] animationModes;
        private bool previewPlacementPending;
        private float elapsed;
        private int labelLength;



        #region Event Handlers
        private void OnLocaleChanged()
        {
            if (localizationSO.isReady.Value) RefreshLabel();
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable() => localizationSO.localeChanged.OnRaised += OnLocaleChanged;

        private void OnDisable()
        {
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            presentationSO.sfxMuted.Value = false;
            Revert();
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            loadingText.maxVisibleCharacters = labelLength + (int)(elapsed * 2f) % 4;
        }

        private void LateUpdate()
        {
            if (previewPlacementPending && model != null && render.Model == model.transform)
            {
                render.FitModel(.14f);
                previewPlacementPending = false;
            }
        }

        private void OnRectTransformDimensionsChange() => previewPlacementPending = true;
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime)
        {
            panelController.Show(toggle, fadeTime);
            presentationSO.sfxMuted.Value = toggle;
            if (toggle) Refresh();
        }

        public void ReShow(float fadeTime) => Show(true, fadeTime);

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, robotImage, loadingText);
        }
#endif
        #endregion

        private void Refresh()
        {
            Revert();
            elapsed = 0f;
            RefreshLabel();
            Avatar avatar = AvatarLibrary.Instance.GetAvatar(accountSO.SelectedAvatar);
            SpawnLink avatarSpawn = PoolController.Instances["MenuPool"].Spawn(avatar.name);
            model = avatarSpawn.S.GetComponent<AvatarController>();
            model.Begin(accountSO.GetEquippedAvatarUpgrades(avatar.name).ToList());
            animators = model.GetComponentsInChildren<Animator>(true);
            animationModes = new AnimatorUpdateMode[animators.Length];
            for (int i = 0; i < animators.Length; i++)
            {
                animationModes[i] = animators[i].updateMode;
                animators[i].updateMode = AnimatorUpdateMode.UnscaledTime;
            }
            model.Run();
            render = UI3DRender.Instances["UI3DRender_0"];
            render.SetModel(avatarSpawn, 2, avatar.positionCorrection, null, Vector3.one * .8f);
            render.Rotate(false);
            render.SetViewRotation(160f, 13f);
            robotImage.texture = render.RenderTexture;
            previewPlacementPending = true;
        }

        private void RefreshLabel()
        {
            string label = localizedLoadingPanelLoading.GetLocalizedString().TrimEnd('.', '…', ' ');
            labelLength = label.Length;
            loadingText.text = label + "...";
            loadingText.maxVisibleCharacters = labelLength;
        }

        private void Revert()
        {
            if (animators != null)
                for (int i = 0; i < animators.Length; i++)
                    if (animators[i] != null) animators[i].updateMode = animationModes[i];
            if (model != null && render != null && render.Model == model.transform) render.UnsetModel();
            model = null;
            render = null;
            animators = null;
            animationModes = null;
            robotImage.texture = null;
            previewPlacementPending = false;
        }
    }
}
