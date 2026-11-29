using UnityEngine.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Presents the desktop main menu and restores its navigation context after closing a panel.</summary>
    public class RootPanel : Singleton<RootPanel>
    {
        public bool Interactable => panelController.Interactable;

        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared confirmed localization state.")][SerializeField] private LocalizationSO localizationSO;
        [Tooltip("Localized text: MainMenu.Navigate.")][SerializeField] private LocalizedString localizedMainMenuNavigate;
        [Tooltip("Localized text: MainMenu.Select.")][SerializeField] private LocalizedString localizedMainMenuSelect;
        [Tooltip("Localized text: MainMenu.Confirm.")][SerializeField] private LocalizedString localizedMainMenuConfirm;

        [SerializeField] private PanelController panelController;
        [SerializeField] private ButtonController level;
        [SerializeField] private ButtonController avatar;
        [SerializeField] private ButtonController options;
        [SerializeField] private PlayerInputSO playerInputSO;
        [SerializeField] private InputPrompt submitPrompt;
        [SerializeField] private TMP_Text submitHint;
        [SerializeField] private InputPrompt navigationPrompt;
        [SerializeField] private TMP_Text navigationHint;
        [SerializeField] private GameObject navigationHints;

        private GameObject rememberedSelection;



        #region Event Handlers
        public void OnLevelClick()
        {
            if (!Interactable)
                return;

            Show(false, 0.05f);
            LevelPickPanel.Instance.Show(true, 0.15f);
        }

        public void OnAvatarClick()
        {
            if (!Interactable)
                return;

            Show(false, 0.05f);
            AvatarPickPanel.Instance.Show(true, 0.15f);
        }

        public void OnOptionsClick()
        {
            if (!Interactable)
                return;

            Show(false, 0.05f);
            OptionsPanel.Instance.Show(true, 0.15f);
        }

        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
            level.ButtonExposed.onClick.AddListener(OnLevelClick);
            avatar.ButtonExposed.onClick.AddListener(OnAvatarClick);
            options.ButtonExposed.onClick.AddListener(OnOptionsClick);
            playerInputSO.inputContextChanged.OnRaised += RefreshHints;
        }

        private void OnDisable()
        {
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            level.ButtonExposed.onClick.RemoveListener(OnLevelClick);
            avatar.ButtonExposed.onClick.RemoveListener(OnAvatarClick);
            options.ButtonExposed.onClick.RemoveListener(OnOptionsClick);
            playerInputSO.inputContextChanged.OnRaised -= RefreshHints;
            Revert();
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime)
        {
            EventSystem eventSystem = UINavigationManager.EventSystem;
            if (!toggle && eventSystem != null)
            {
                GameObject selected = eventSystem.currentSelectedGameObject;
                bool isMainMenuSelection = selected != null && (selected.transform.IsChildOf(transform) || selected.transform.IsChildOf(RootLeftSidePanel.Instance.transform));
                if (isMainMenuSelection)
                    rememberedSelection = selected;
            }

            panelController.Show(toggle, fadeTime);
            RootLeftSidePanel.Instance.Show(toggle, fadeTime);
            if (toggle)
            {
                Refresh();
                ConfigureNavigation();
                if (eventSystem != null && !playerInputSO.WasMouseLastUsedInUI())
                    eventSystem.SetSelectedGameObject(rememberedSelection != null && rememberedSelection.activeInHierarchy ? rememberedSelection : level.gameObject);
            }
        }

        public void ReShow(float fadeTime)
        {
            Show(true, fadeTime);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, level, avatar, options, submitPrompt, submitHint, navigationPrompt, navigationHint, navigationHints.transform);
            if (playerInputSO == null)
                Debug.LogError($"Missing main menu input: {ToolBox.GetChildPath(root, toValidate, true)}");
        }
#endif
        #endregion

        #region Private Methods
        private void Refresh()
        {
            level.Refresh();
            avatar.Refresh();
            options.Refresh();
            RefreshHints();
        }

        private void RefreshHints()
        {
            bool isMouse = playerInputSO.WasMouseLastUsedInUI();
            submitPrompt.Refresh();
            submitHint.text = (isMouse ? localizedMainMenuSelect : localizedMainMenuConfirm).GetLocalizedString();
            navigationPrompt.Refresh();
            navigationHint.text = localizedMainMenuNavigate.GetLocalizedString();
            navigationHints.SetActive(!isMouse);
        }

        private void ConfigureNavigation()
        {
            ButtonExposed play = level.ButtonExposed;
            ButtonExposed machines = avatar.ButtonExposed;
            ButtonExposed settings = options.ButtonExposed;
            ButtonExposed weekly = RootLeftSidePanel.Instance.WeeklyRewardButton;
            ButtonExposed achievements = RootLeftSidePanel.Instance.AchievementsButton;
            SetNavigation(play, null, machines, achievements, null);
            SetNavigation(machines, play, settings, achievements, null);
            SetNavigation(settings, machines, null, achievements, null);
            SetNavigation(weekly, null, play, null, achievements);
            SetNavigation(achievements, null, play, weekly, play);
        }

        private void Revert()
        {
            EventSystem eventSystem = UINavigationManager.EventSystem;
            if (eventSystem != null && eventSystem.currentSelectedGameObject != null && eventSystem.currentSelectedGameObject.transform.IsChildOf(transform))
                eventSystem.SetSelectedGameObject(null);
        }

        private static void SetNavigation(Selectable button, Selectable left, Selectable right, Selectable up, Selectable down)
        {
            button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right, selectOnUp = up, selectOnDown = down };
        }
        #endregion
        private void OnLocaleChanged()
        {
            if (localizationSO.isReady.Value && gameFlowSO.WasSaveLoaded)
                Refresh();
        }

    }
}
