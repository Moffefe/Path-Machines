using UnityEngine;



namespace CrazePath
{
    /// <summary>Receives domain notifications while screens are inactive and presents game UI.</summary>
    [DisallowMultipleComponent]
    public class GameUIPresenter : MonoBehaviour
    {
        [SerializeField] private MenuStateSO menuStateSO;
        [SerializeField] private RunSessionSO runSessionSO;
        [SerializeField] private AchievementStateSO achievementSO;
        [SerializeField] private DailyRewardsSO dailyRewardsSO;
        [SerializeField] private AchievementPanel achievementPanel;
        [SerializeField] private CalendarBonusPanel calendarBonusPanel;
        [SerializeField] private PausePanel pausePanel;
        [SerializeField] private GameOverPanel gameOverPanel;



        #region Event Handlers
        private void OnPauseApplied(PauseRequest request) => pausePanel.Show(request.paused, request.fadeTime);
        private void OnAchievementsRequested() => achievementPanel.Open();
        private void OnDailyRewardsRequested() => calendarBonusPanel.Open();
        private void OnResultReady() => gameOverPanel.Show(true, 0.15f);
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            menuStateSO.pauseApplied.OnRaised += OnPauseApplied;
            achievementSO.showRequested.OnRaised += OnAchievementsRequested;
            dailyRewardsSO.showRequested.OnRaised += OnDailyRewardsRequested;
            runSessionSO.resultReady.OnRaised += OnResultReady;
        }

        private void OnDisable()
        {
            menuStateSO.pauseApplied.OnRaised -= OnPauseApplied;
            achievementSO.showRequested.OnRaised -= OnAchievementsRequested;
            dailyRewardsSO.showRequested.OnRaised -= OnDailyRewardsRequested;
            runSessionSO.resultReady.OnRaised -= OnResultReady;
        }
        #endregion
    }
}
