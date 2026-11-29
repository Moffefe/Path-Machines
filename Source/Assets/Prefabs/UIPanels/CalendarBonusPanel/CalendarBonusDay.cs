using UnityEngine.Localization;
using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Displays one calendar reward while retaining the existing daily prize transaction.</summary>
    public class CalendarBonusDay : MonoBehaviour
    {
        public enum State { ReadyToClaim, Complete, Omitted, Waiting }

        public DateTime Date { get; private set; }
        public State CurrentState { get; private set; }
        public RewardKind CurrentPrize { get; private set; }
        public float PrizeAmount { get; private set; }

        [Tooltip("Shared Presentation contract.")][SerializeField] private PresentationSO presentationSO;
        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared confirmed localization state.")][SerializeField] private LocalizationSO localizationSO;
        [Tooltip("Localized text: Rewards.TodayShort.")][SerializeField] private LocalizedString localizedRewardsTodayShort;
        [Tooltip("Localized text: Rewards.Claimed.")][SerializeField] private LocalizedString localizedRewardsClaimed;

        [SerializeField] private Image background;
        [SerializeField] private Image outline;
        [SerializeField] private Image rewardIcon;
        [SerializeField] private TMP_Text dateLabel;
        [SerializeField] private TMP_Text amountLabel;
        [SerializeField] private TMP_Text stateLabel;
        [SerializeField] private Image stateIcon;
        [SerializeField] private Sprite missedIcon;
        [SerializeField] private Sprite waitingIcon;
        [SerializeField] private TMP_Text mysteryLabel;
        [SerializeField] private Sprite energyIcon;
        [SerializeField] private Sprite crystalIcon;
        [SerializeField] private Image stateBackground;
        [SerializeField] private GameObject todayMarker;

        private CoroutineHolder givePrizeCoroutine;



        #region Public Methods
        public void Set(DateTime date, RewardKind prize, float prizeAmount, State state)
        {
            Date = date;
            CurrentPrize = prize;
            CurrentState = state;
            PrizeAmount = prizeAmount;
            Refresh();
        }

        public void PlayPrizeEffect()
        {
            IEnumerator GivePrizeCoroutine()
            {
                BlockPanel.Instance.ShowAndHide(0.7f);

                void OnFinish()
                {
                    presentationSO.PlaySound(SoundCue.CoinTick);
                }
                if (CurrentPrize == RewardKind.Energy)
                    presentationSO.BurstBolt(rewardIcon.rectTransform.position,
                                                          OnFinish,
                                                          5,
                                                          0.5f,
                                                          EasingFunction.Ease.EaseOutQuad);
                else if (CurrentPrize == RewardKind.NanoCrystal)
                    presentationSO.BurstNanoCrystal(rewardIcon.rectTransform.position,
                                                                 OnFinish,
                                                                 (int)PrizeAmount,
                                                                 0.5f,
                                                                 EasingFunction.Ease.EaseOutQuad);

                Set(Date, CurrentPrize, PrizeAmount, State.Complete);

                yield return new WaitForSeconds(0.4f);
            }

            if (givePrizeCoroutine && givePrizeCoroutine.Running)
                return;
            ToolBox.StartCoroutineHolder(gameObject, ref givePrizeCoroutine, GivePrizeCoroutine());
        }
        #endregion

        private void Refresh()
        {
            var culture = localizationSO.Culture;
            bool isReady = CurrentState == State.ReadyToClaim;
            bool isWaiting = CurrentState == State.Waiting;
            bool isComplete = CurrentState == State.Complete;
            bool isOmitted = CurrentState == State.Omitted;
            dateLabel.text = culture.TextInfo.ToTitleCase(culture.DateTimeFormat.GetAbbreviatedDayName(Date.DayOfWeek).TrimEnd('.'));
            amountLabel.text = PrizeAmount.ToString("N0", localizationSO.Culture) + (CurrentPrize == RewardKind.Energy ? "\n<size=80%>mAh</size>" : "");
            rewardIcon.sprite = CurrentPrize == RewardKind.Energy ? energyIcon : crystalIcon;
            rewardIcon.color = isOmitted ? new Color(0.5f, 0.6f, 0.62f, 0.7f) : Color.white;
            rewardIcon.gameObject.SetActive(!isWaiting);
            amountLabel.gameObject.SetActive(!isWaiting);
            mysteryLabel.gameObject.SetActive(isWaiting);
            background.color = isReady ? new Color32(39, 86, 88, 240) : new Color32(23, 56, 63, 235);
            outline.color = isReady ? new Color32(255, 218, 36, 255) : isComplete ? new Color32(139, 211, 178, 255) : new Color32(150, 199, 199, 180);
            stateBackground.color = isReady ? new Color32(255, 218, 36, 255) : isComplete ? new Color32(42, 91, 76, 255) : new Color32(37, 64, 73, 255);
            stateLabel.color = isReady ? new Color32(19, 48, 55, 255) : isComplete ? new Color32(168, 231, 195, 255) : new Color32(180, 199, 204, 255);
            stateLabel.text = isReady ? localizedRewardsTodayShort.GetLocalizedString() : isComplete ? localizedRewardsClaimed.GetLocalizedString() : "";
            stateLabel.gameObject.SetActive(isReady || isComplete);
            stateIcon.sprite = isOmitted ? missedIcon : waitingIcon;
            stateIcon.gameObject.SetActive(isOmitted || isWaiting);
            todayMarker.SetActive(isReady);
        }
        private void OnLocaleChanged()
        {
            if (localizationSO.isReady.Value && gameFlowSO.WasSaveLoaded)
                Refresh();
        }

        private void OnEnable()
        {
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
        }

        private void OnDisable()
        {
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
        }

    }
}
