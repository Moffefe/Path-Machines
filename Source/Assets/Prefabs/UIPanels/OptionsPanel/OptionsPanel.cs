using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Presents immediate game settings and auxiliary pages in a shared desktop PCB drawer.</summary>
    public class OptionsPanel : Singleton<OptionsPanel>
    {
        public enum Option { Configuration, LanguagePick, About, Credits }
        private enum LocaleStatus { None, Loading, Error, Success }

        public bool Interactable => panelController.Interactable && drawer.Interactable;
        public Option CurrentOption { get; private set; }

        [Header("Shared contracts")]
        [SerializeField] private GameFlowSO gameFlowSO;
        [SerializeField] private GameSettingsSO gameSettingsSO;
        [SerializeField] private AccountStateSO accountSO;
        [SerializeField] private LocalizationSO localizationSO;
        [SerializeField] private PlayerInputSO playerInputSO;
        [Header("Drawer and pages")]
        [SerializeField] private PanelController panelController;
        [SerializeField] private PcbDrawer drawer;
        [SerializeField] private RectTransform body;
        [Tooltip("Top and bottom margins of the full-height settings drawer.")][SerializeField] private Vector2 bodyMargins = new Vector2(190f, 92f);
        [Tooltip("Compact height for the contact-only About page.")][SerializeField, Min(300f)] private float aboutHeight = 360f;
        [SerializeField] private PcbTab[] tabs;
        [SerializeField] private GameObject configuration;
        [SerializeField] private GameObject languagePage;
        [SerializeField] private GameObject about;
        [SerializeField] private GameObject credits;
        [SerializeField] private TMP_Text header;
        [SerializeField] private TMP_Text note;
        [SerializeField] private TMP_Text currentLanguage;
        [SerializeField] private PcbSettingsFader music;
        [SerializeField] private PcbSettingsFader effects;
        [SerializeField] private PcbSettingsSwitch shadows;
        [SerializeField] private PcbSettingsSwitch batterySave;
        [SerializeField] private ButtonController language;
        [SerializeField] private ButtonController email;
        [SerializeField] private ButtonController[] creditLinks;
        [SerializeField] private LanguagePickRow[] languageRows;
        [SerializeField] private CanvasGroup languageList;
        [Header("Language feedback")]
        [SerializeField] private GameObject languageFeedback;
        [SerializeField] private TMP_Text feedbackTitle;
        [SerializeField] private TMP_Text feedbackBody;
        [SerializeField] private GameObject loading;
        [SerializeField] private RectTransform loadingFill;
        [SerializeField] private GameObject error;
        [SerializeField] private ButtonController retry;
        [SerializeField] private ButtonController feedbackBack;
        [Header("Localized dynamic labels")]
        [SerializeField] private LocalizedString localizedTitle;
        [SerializeField] private LocalizedString localizedAbout;
        [SerializeField] private LocalizedString localizedCredits;
        [SerializeField] private LocalizedString localizedChooseLanguage;
        [SerializeField] private LocalizedString localizedCurrentLanguage;
        [SerializeField] private LocalizedString localizedImmediate;
        [SerializeField] private LocalizedString localizedLanguageImmediate;
        [SerializeField] private LocalizedString localizedLoadingTitle;
        [SerializeField] private LocalizedString localizedLoadingBody;
        [SerializeField] private LocalizedString localizedErrorTitle;
        [SerializeField] private LocalizedString localizedErrorBody;
        [SerializeField] private LocalizedString localizedSuccess;
        [SerializeField] private LocalizedString localizedOn;
        [SerializeField] private LocalizedString localizedOff;
        [SerializeField] private LocalizedString localizedSelect;

        private bool savePending;
        private string requestedLocale;
        private LocaleStatus localeStatus;
        private Coroutine localeFeedback;



        #region Event Handlers
        private void OnConfiguration() => ChangePage(Option.Configuration);
        private void OnAbout() => ChangePage(Option.About);
        private void OnCredits() => ChangePage(Option.Credits);
        private void OnLanguage() => ChangePage(Option.LanguagePick);
        private void OnMusic(float value) { gameSettingsSO.Music = value / 10f; }
        private void OnEffects(float value) { gameSettingsSO.SFX = value / 10f; }
        private void OnShadows(bool value) { gameSettingsSO.Shadows = value; }
        private void OnBatterySave(bool value) { gameSettingsSO.BatterySave = value; }
        private void OnEmail() => Application.OpenURL("mailto:azzagaja@gmail.com");
        private void OnSnabisch() => Application.OpenURL("http://snabisch.blogspot.com/");
        private void OnJuhaniJunkala() => Application.OpenURL("https://juhanijunkala.com/");
        private void OnZapSplat() => Application.OpenURL("https://www.zapsplat.com/");
        private void OnRetry() => OnLocaleChosen(requestedLocale);
        private void OnFeedbackBack() => ChangePage(Option.Configuration);

        private void OnSettingsChanged()
        {
            if (!gameFlowSO.WasSaveLoaded) return;
            savePending = true;
            if (drawer.IsOpen) RefreshSettings();
        }

        private void OnLocaleChanged()
        {
            if (drawer.IsOpen && localizationSO.isReady.Value) Refresh();
        }

        private void OnInputContextChanged()
        {
            if (!Interactable || playerInputSO.WasMouseLastUsedInUI()) return;
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return;
            GameObject selected = eventSystem.currentSelectedGameObject;
            bool hasPanelSelection = selected != null && selected.activeInHierarchy && selected.transform.IsChildOf(transform);
            if (!hasPanelSelection) eventSystem.SetSelectedGameObject(FirstControl().gameObject);
        }

        private void OnLocaleChosen(string code)
        {
            if (!Interactable || localizationSO.isChangingLocale.Value) return;
            if (code == localizationSO.currentLocaleCode.Value) return;
            if (localeFeedback != null) StopCoroutine(localeFeedback);
            requestedLocale = code;
            localeStatus = LocaleStatus.Loading;
            Refresh();
            localizationSO.requestLocaleChange.Raise(code);
            localeFeedback = StartCoroutine(ObserveLocaleChange());
        }

        private void OnBack()
        {
            if (!Interactable) return;
            if (CurrentOption == Option.LanguagePick)
                ChangePage(Option.Configuration);
            else
            {
                Show(false, drawer.CloseDuration);
                RootPanel.Instance.ReShow(drawer.CloseDuration);
            }
        }
        #endregion

        #region MonoBehaviour Methods
        protected override void Awake()
        {
            panelController.SetBackAction(OnBack);
            base.Awake();
        }

        private void OnEnable()
        {
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
            gameSettingsSO.changed.OnRaised += OnSettingsChanged;
            playerInputSO.inputContextChanged.OnRaised += OnInputContextChanged;
            tabs[0].ButtonExposed.onClick.AddListener(OnConfiguration);
            tabs[1].ButtonExposed.onClick.AddListener(OnAbout);
            tabs[2].ButtonExposed.onClick.AddListener(OnCredits);
            music.onValueChanged.AddListener(OnMusic);
            effects.onValueChanged.AddListener(OnEffects);
            shadows.onValueChanged.AddListener(OnShadows);
            batterySave.onValueChanged.AddListener(OnBatterySave);
            language.ButtonExposed.onClick.AddListener(OnLanguage);
            email.ButtonExposed.onClick.AddListener(OnEmail);
            creditLinks[0].ButtonExposed.onClick.AddListener(OnSnabisch);
            creditLinks[1].ButtonExposed.onClick.AddListener(OnJuhaniJunkala);
            creditLinks[2].ButtonExposed.onClick.AddListener(OnZapSplat);
            retry.ButtonExposed.onClick.AddListener(OnRetry);
            feedbackBack.ButtonExposed.onClick.AddListener(OnFeedbackBack);
            foreach (var row in languageRows) row.Chosen += OnLocaleChosen;
        }

        private void OnDisable()
        {
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            gameSettingsSO.changed.OnRaised -= OnSettingsChanged;
            playerInputSO.inputContextChanged.OnRaised -= OnInputContextChanged;
            tabs[0].ButtonExposed.onClick.RemoveListener(OnConfiguration);
            tabs[1].ButtonExposed.onClick.RemoveListener(OnAbout);
            tabs[2].ButtonExposed.onClick.RemoveListener(OnCredits);
            music.onValueChanged.RemoveListener(OnMusic);
            effects.onValueChanged.RemoveListener(OnEffects);
            shadows.onValueChanged.RemoveListener(OnShadows);
            batterySave.onValueChanged.RemoveListener(OnBatterySave);
            language.ButtonExposed.onClick.RemoveListener(OnLanguage);
            email.ButtonExposed.onClick.RemoveListener(OnEmail);
            creditLinks[0].ButtonExposed.onClick.RemoveListener(OnSnabisch);
            creditLinks[1].ButtonExposed.onClick.RemoveListener(OnJuhaniJunkala);
            creditLinks[2].ButtonExposed.onClick.RemoveListener(OnZapSplat);
            retry.ButtonExposed.onClick.RemoveListener(OnRetry);
            feedbackBack.ButtonExposed.onClick.RemoveListener(OnFeedbackBack);
            foreach (var row in languageRows) row.Chosen -= OnLocaleChosen;
            Revert();
            if (savePending) accountSO.requestSave.Raise();
            savePending = false;
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime, Option? option = null)
        {
            bool animate = fadeTime > 0f;
            panelController.Show(toggle, toggle ? 0f : animate ? drawer.CloseDuration : 0f);
            if (toggle)
            {
                CurrentOption = option ?? Option.Configuration;
                Revert();
                Refresh();
            }
            drawer.Show(toggle, animate, toggle ? FirstControl() : null);
            if (animate) BlockPanel.Instance.ShowAndHide(toggle ? drawer.OpenDuration : drawer.CloseDuration);
        }

        public void ReShow(float fadeTime) => Show(true, fadeTime, CurrentOption);

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, drawer, body, header, note, currentLanguage, music, effects, shadows, batterySave, language, email, retry, feedbackBack);
            if (tabs.Length != 3 || creditLinks.Length != 3 || languageRows.Length != 10)
                Debug.LogError("Incorrect settings page configuration: " + ToolBox.GetChildPath(root, toValidate, true));
        }
#endif
        #endregion

        private void ChangePage(Option option)
        {
            if (!Interactable) return;
            bool returningFromLanguage = CurrentOption == Option.LanguagePick && option == Option.Configuration;
            Revert();
            CurrentOption = option;
            Refresh();
            Selectable first = returningFromLanguage ? language.ButtonExposed : option == Option.LanguagePick ? FirstControl() : tabs[option == Option.About ? 1 : option == Option.Credits ? 2 : 0].ButtonExposed;
            foreach (var button in drawer.GetComponentsInChildren<ButtonNavigated>(true)) button.isDefault = button.gameObject == tabs[0].gameObject;
            if (!playerInputSO.WasMouseLastUsedInUI()) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private void Revert()
        {
            if (localeFeedback != null) StopCoroutine(localeFeedback);
            localeFeedback = null;
            localeStatus = LocaleStatus.None;
            if (!localizationSO.isChangingLocale.Value) requestedLocale = null;
        }

        private void Refresh()
        {
            bool choosing = CurrentOption == Option.LanguagePick;
            if (choosing && localeStatus == LocaleStatus.None && localizationSO.isChangingLocale.Value)
            {
                localeStatus = LocaleStatus.Loading;
                localeFeedback = StartCoroutine(ObserveLocaleChange());
            }
            configuration.SetActive(CurrentOption == Option.Configuration);
            languagePage.SetActive(choosing);
            about.SetActive(CurrentOption == Option.About);
            credits.SetActive(CurrentOption == Option.Credits);
            RefreshLayout();
            header.text = (choosing ? localizedChooseLanguage : CurrentOption == Option.About ? localizedAbout : CurrentOption == Option.Credits ? localizedCredits : localizedTitle).GetLocalizedString();
            string nativeName = languageRows.First(row => row.LocaleCode == localizationSO.currentLocaleCode.Value).NativeName;
            language.SetText(nativeName + "  ›");
            currentLanguage.text = localizedCurrentLanguage.GetLocalizedString(new { language = nativeName });
            note.gameObject.SetActive(CurrentOption == Option.Configuration || choosing);
            note.text = localeStatus == LocaleStatus.Success ? "✓  " + localizedSuccess.GetLocalizedString() + ": " + nativeName : (choosing ? localizedLanguageImmediate : localizedImmediate).GetLocalizedString();
            note.color = localeStatus == LocaleStatus.Success ? new Color32(112, 232, 208, 255) : new Color32(180, 207, 206, 255);
            for (int i = 0; i < tabs.Length; ++i)
            {
                tabs[i].Controller.Refresh();
                tabs[i].SetActiveTab(i == (CurrentOption == Option.About ? 1 : CurrentOption == Option.Credits ? 2 : 0), drawer.IsOpen);
            }
            foreach (var row in languageRows) row.Refresh(row.LocaleCode == localizationSO.currentLocaleCode.Value);
            RefreshSettings();
            RefreshFeedback();
            RefreshNavigation();
            drawer.SetSubmitHint(localizedSelect);
        }

        private void RefreshLayout()
        {
            bool compact = CurrentOption == Option.About;
            body.anchorMin = new Vector2(body.anchorMin.x, compact ? 1f : 0f);
            body.offsetMin = new Vector2(body.offsetMin.x, compact ? -bodyMargins.x - aboutHeight : bodyMargins.y);
            body.offsetMax = new Vector2(body.offsetMax.x, -bodyMargins.x);
        }

        private void RefreshSettings()
        {
            music.SetValueWithoutNotify(gameSettingsSO.Music * 10f);
            effects.SetValueWithoutNotify(gameSettingsSO.SFX * 10f);
            music.Refresh();
            effects.Refresh();
            shadows.SetValueWithoutNotify(gameSettingsSO.Shadows, localizedOn.GetLocalizedString(), localizedOff.GetLocalizedString());
            batterySave.SetValueWithoutNotify(gameSettingsSO.BatterySave, localizedOn.GetLocalizedString(), localizedOff.GetLocalizedString());
        }

        private void RefreshFeedback()
        {
            bool isLoading = localeStatus == LocaleStatus.Loading;
            bool isError = localeStatus == LocaleStatus.Error;
            languageFeedback.SetActive(CurrentOption == Option.LanguagePick && (isLoading || isError));
            languageList.interactable = !isLoading && !isError;
            languageList.blocksRaycasts = !isLoading && !isError;
            languageList.alpha = isLoading || isError ? 0.18f : 1f;
            loading.SetActive(isLoading);
            error.SetActive(isError);
            feedbackTitle.text = (isLoading ? localizedLoadingTitle : localizedErrorTitle).GetLocalizedString();
            feedbackBody.text = (isLoading ? localizedLoadingBody : localizedErrorBody).GetLocalizedString();
            retry.Refresh();
            feedbackBack.Refresh();
        }

        private void RefreshNavigation()
        {
            Selectable first = FirstControl();
            for (int i = 0; i < tabs.Length; ++i)
                tabs[i].ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = i > 0 ? tabs[i - 1].ButtonExposed : null, selectOnRight = i < tabs.Length - 1 ? tabs[i + 1].ButtonExposed : null, selectOnDown = first };
            Selectable[] rows = CurrentOption == Option.Configuration ? new Selectable[] { music, effects, shadows, batterySave, language.ButtonExposed } : CurrentOption == Option.About ? new Selectable[] { email.ButtonExposed } : CurrentOption == Option.Credits ? creditLinks.Select(link => (Selectable)link.ButtonExposed).ToArray() : localeStatus == LocaleStatus.Error ? new Selectable[] { retry.ButtonExposed, feedbackBack.ButtonExposed } : languageRows.Select(row => (Selectable)row.Button.ButtonExposed).ToArray();
            Selectable activeTab = tabs[CurrentOption == Option.About ? 1 : CurrentOption == Option.Credits ? 2 : 0].ButtonExposed;
            for (int i = 0; i < rows.Length; ++i)
                rows[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = i > 0 ? rows[i - 1] : activeTab, selectOnDown = i < rows.Length - 1 ? rows[i + 1] : null };
            if (CurrentOption == Option.LanguagePick && localeStatus == LocaleStatus.Error)
            {
                retry.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = activeTab, selectOnRight = feedbackBack.ButtonExposed, selectOnDown = feedbackBack.ButtonExposed };
                feedbackBack.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = retry.ButtonExposed, selectOnLeft = retry.ButtonExposed };
            }
        }

        private Selectable FirstControl()
        {
            return CurrentOption == Option.Configuration ? (Selectable)music : CurrentOption == Option.About ? email.ButtonExposed : CurrentOption == Option.Credits ? creditLinks[0].ButtonExposed : localeStatus == LocaleStatus.Error ? retry.ButtonExposed : languageRows.First(row => row.LocaleCode == localizationSO.currentLocaleCode.Value).Button.ButtonExposed;
        }

        private IEnumerator ObserveLocaleChange()
        {
            yield return null;
            while (localizationSO.isChangingLocale.Value)
            {
                float phase = Mathf.PingPong(Time.unscaledTime * 0.8f, 1f);
                loadingFill.anchorMin = new Vector2(phase * 0.65f, 0f);
                loadingFill.anchorMax = new Vector2(0.35f + phase * 0.65f, 1f);
                yield return null;
            }
            localeStatus = localizationSO.currentLocaleCode.Value == requestedLocale && string.IsNullOrEmpty(localizationSO.Error) ? LocaleStatus.Success : LocaleStatus.Error;
            Refresh();
            if (CurrentOption == Option.LanguagePick && !playerInputSO.WasMouseLastUsedInUI() && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(FirstControl().gameObject);
            if (localeStatus == LocaleStatus.Success)
            {
                yield return new WaitForSecondsRealtime(2f);
                localeStatus = LocaleStatus.None;
                Refresh();
            }
            localeFeedback = null;
        }
    }
}
