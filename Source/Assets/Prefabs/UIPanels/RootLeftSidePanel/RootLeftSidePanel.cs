using UnityEngine.Localization;
using UnityEngine;
using UnityEngine.EventSystems;



namespace CrazePath
{
    /// <summary>Shows the main menu reward shortcuts and their current availability.</summary>
    public class RootLeftSidePanel : Singleton<RootLeftSidePanel>
    {
        public bool Interactable => panelController.Interactable;
        public ButtonExposed WeeklyRewardButton => weeklyReward.ButtonExposed;
        public ButtonExposed AchievementsButton => achievements.ButtonExposed;

        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared AccountState contract.")][SerializeField] private AccountStateSO accountSO;
        [Tooltip("Shared confirmed localization state.")][SerializeField] private LocalizationSO localizationSO;


        [SerializeField] private PanelController panelController;
        [SerializeField] private ButtonController weeklyReward;
        [SerializeField] private ButtonController achievements;
        [SerializeField] private GameObject weeklyRewardAvailable;
        [SerializeField] private DailyRewardsSO dailyRewardsSO;
        [SerializeField] private AchievementStateSO achievementSO;



        #region Event Handlers
        private void OnWeeklyRewardClick()
        {
            if (Interactable)
                dailyRewardsSO.Show();
        }

        private void OnAchievementsClick()
        {
            if (Interactable)
                achievementSO.Show();
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
            weeklyReward.ButtonExposed.onClick.AddListener(OnWeeklyRewardClick);
            achievements.ButtonExposed.onClick.AddListener(OnAchievementsClick);
            accountSO.progressChanged.OnRaised += RefreshIndicators;
        }

        private void OnDisable()
        {
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            weeklyReward.ButtonExposed.onClick.RemoveListener(OnWeeklyRewardClick);
            achievements.ButtonExposed.onClick.RemoveListener(OnAchievementsClick);
            accountSO.progressChanged.OnRaised -= RefreshIndicators;
            Revert();
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime)
        {
            panelController.Show(toggle, fadeTime);
            if (toggle)
                Refresh();
        }

        public void ReShow(float fadeTime)
        {
            Show(true, fadeTime);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, weeklyReward, achievements, weeklyRewardAvailable.transform);
            if (dailyRewardsSO == null || achievementSO == null)
                Debug.LogError($"Missing main menu reward commands: {ToolBox.GetChildPath(root, toValidate, true)}");
        }
#endif
        #endregion

        #region Private Methods
        private void Refresh()
        {
            weeklyReward.Refresh();
            achievements.Refresh();
            dailyRewardsSO.RefreshPrize();
            achievementSO.RefreshAchievements();
            RefreshIndicators();
        }

        private void RefreshIndicators()
        {
            weeklyRewardAvailable.SetActive(accountSO.GetProgressLog(DailyRewardsSO.LogPF) != null);
        }

        private void Revert()
        {
            EventSystem eventSystem = UINavigationManager.EventSystem;
            if (eventSystem != null && eventSystem.currentSelectedGameObject != null && eventSystem.currentSelectedGameObject.transform.IsChildOf(transform))
                eventSystem.SetSelectedGameObject(null);
        }
        #endregion
        private void OnLocaleChanged()
        {
            if (localizationSO.isReady.Value && gameFlowSO.WasSaveLoaded)
                Refresh();
        }

    }
}
