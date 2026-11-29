using UnityEngine.Localization;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Presents achievement categories in the shared left drawer using the existing virtualized list.</summary>
    public class AchievementPanel : Singleton<AchievementPanel>
    {
        public string LogPF => AchievementStateSO.LogPF;
        public bool Interactable => panelController.Interactable && drawer.Interactable;
        public Achievement.Section Section { get; private set; }

        [Tooltip("Shared AchievementState contract.")][SerializeField] private AchievementStateSO achievementSO;
        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared AccountState contract.")][SerializeField] private AccountStateSO accountSO;
        [Tooltip("Shared confirmed localization state.")][SerializeField] private LocalizationSO localizationSO;
        [Tooltip("Localized text: Achievements.Footer.")][SerializeField] private LocalizedString localizedAchievementsFooter;
        [Tooltip("Localized text: Achievements.Header.")][SerializeField] private LocalizedString localizedAchievementsHeader;
        [Tooltip("Localized text: UI.Claim.")][SerializeField] private LocalizedString localizedUIClaim;
        [Tooltip("Localized text: MainMenu.Confirm.")][SerializeField] private LocalizedString localizedMainMenuConfirm;

        [SerializeField] private PanelController panelController;
        [SerializeField] private PcbDrawer drawer;
        [SerializeField] private ScrollRectController scrollRect;
        [SerializeField] private TMP_Text header;
        [SerializeField] private TMP_Text textFooter;
        [SerializeField] private List<PcbTab> sections;



        #region Event Handlers
        public void Open()
        {
            RootPanel.Instance.Show(false, 0.05f);
            Show(true, drawer.OpenDuration);
        }

        private void OnBack()
        {
            Show(false, drawer.CloseDuration);
            RootPanel.Instance.ReShow(drawer.CloseDuration);
        }

        private void OnGeneral()
        {
            SetSection(Achievement.Section.General);
        }

        private void OnLevel()
        {
            SetSection(Achievement.Section.Level);
        }

        private void OnAvatar()
        {
            SetSection(Achievement.Section.Avatar);
        }

        private void RefreshSubmitHint()
        {
            var row = scrollRect.ScrollRectRows.OfType<AchievementRow>().FirstOrDefault(element => element.IsSelected);
            drawer.SetSubmitHint(row != null && row.HasPendingPrize ? localizedUIClaim : localizedMainMenuConfirm);
            textFooter.text = row != null ? row.Description : localizedAchievementsFooter.GetLocalizedString();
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
            sections[0].ButtonExposed.onClick.AddListener(OnGeneral);
            sections[1].ButtonExposed.onClick.AddListener(OnLevel);
            sections[2].ButtonExposed.onClick.AddListener(OnAvatar);
            AchievementRow.OnSelect += RefreshSubmitHint;
            achievementSO.changed.OnRaised += RefreshSubmitHint;
        }

        private void OnDisable()
        {
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            sections[0].ButtonExposed.onClick.RemoveListener(OnGeneral);
            sections[1].ButtonExposed.onClick.RemoveListener(OnLevel);
            sections[2].ButtonExposed.onClick.RemoveListener(OnAvatar);
            AchievementRow.OnSelect -= RefreshSubmitHint;
            achievementSO.changed.OnRaised -= RefreshSubmitHint;
            Revert();
        }

        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime, Achievement.Section section = Achievement.Section.General)
        {
            bool animate = fadeTime > 0f;
            panelController.Show(toggle, toggle ? 0f : animate ? drawer.CloseDuration : 0f);
            if (toggle)
            {
                Section = section;
                Refresh();
            }
            drawer.Show(toggle, animate, sections[(int)Section].ButtonExposed);
            if (animate)
                BlockPanel.Instance.ShowAndHide(toggle ? drawer.OpenDuration : drawer.CloseDuration);
        }

        public void ReShow(float fadeTime)
        {
            Show(true, fadeTime, Section);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, drawer, scrollRect, header, textFooter);
            if (sections.Count != 3 || sections.Any(element => element == null))
                Debug.LogError("Achievement drawer requires its three category tabs.");
        }
#endif
        #endregion

        private void SetSection(Achievement.Section section)
        {
            if (!Interactable)
                return;
            Section = section;
            Refresh();
            EventSystem.current.SetSelectedGameObject(sections[(int)Section].gameObject);
        }

        private void Revert()
        {
            AchievementRow.SelectedAchievementID = null;
        }

        private void Refresh()
        {
            accountSO.RemoveProgressLogs(LogPF);
            header.text = localizedAchievementsHeader.GetLocalizedString();
            textFooter.text = localizedAchievementsFooter.GetLocalizedString();
            for (int i = 0; i < sections.Count; i++)
            {
                sections[i].Controller.Refresh();
                sections[i].SetActiveTab(i == (int)Section, drawer.IsOpen);
                sections[i].GetComponent<ButtonNavigated>().isDefault = i == (int)Section;
            }

            var rowsData = achievementSO.GetAchievementArbiterIDs(Section).Select(id => new object[] { id, scrollRect, sections[(int)Section].ButtonExposed }).ToList();
            scrollRect.FillScrollRect(rowsData);
            ButtonExposed firstRow = scrollRect.ScrollRectRows.Count > 0 ? scrollRect.ScrollRectRows[0].GetComponent<ButtonExposed>() : drawer.CloseButton.ButtonExposed;
            for (int i = 0; i < sections.Count; i++)
                sections[i].ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = i > 0 ? sections[i - 1].ButtonExposed : null, selectOnRight = i < 2 ? sections[i + 1].ButtonExposed : drawer.CloseButton.ButtonExposed, selectOnDown = firstRow };
            drawer.CloseButton.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = sections[(int)Section].ButtonExposed, selectOnUp = sections[2].ButtonExposed, selectOnDown = firstRow };
            RefreshSubmitHint();
        }

        private void RefreshPlayerFocus() => achievementSO.RefreshAchievements();
        private void OnLocaleChanged()
        {
            if (localizationSO.isReady.Value && gameFlowSO.WasSaveLoaded)
                Refresh();
        }

    }
}
