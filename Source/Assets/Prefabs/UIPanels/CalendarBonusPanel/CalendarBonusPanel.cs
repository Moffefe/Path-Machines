using UnityEngine.Localization;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;



namespace CrazePath
{
    public class CalendarBonusPanel : Singleton<CalendarBonusPanel>
    {
        public string LogSave => DailyRewardsSO.LogSave;
        public string LogPF => DailyRewardsSO.LogPF;
        public bool Interactable => panelController.Interactable && drawer.Interactable;
        public bool IsNetworkError => !networkTimeSO.IsSynced;

        #region Event Handlers
        public void Open()
        {
            RootPanel.Instance.Show(false, 0.05f);
            Show(true, 0.15f);
        }



        public void OnClaimClick()
        {
            if (Interactable) dailyRewardsSO.claimRequested.Raise();
        }
        #endregion

        public void Show(bool toggle, float fadeTime)
        {
            bool animate = fadeTime > 0f;
            panelController.Show(toggle, toggle ? 0f : animate ? drawer.CloseDuration : 0f);
            if (toggle)
            {
                dailyRewardsSO.RefreshPrize();
                accountSO.RemoveProgressLogs(LogPF);
                Refresh();
            }
            drawer.Show(toggle, animate, claim.ButtonExposed.interactable ? claim.ButtonExposed : drawer.CloseButton.ButtonExposed);
            if (animate)
                BlockPanel.Instance.ShowAndHide(toggle ? drawer.OpenDuration : drawer.CloseDuration);
        }

        public void ReShow(float fadeTime)
        {
            Show(true, fadeTime);
        }



        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Tooltip("Shared NetworkTime contract.")][SerializeField] private NetworkTimeSO networkTimeSO;
        [Tooltip("Shared DailyRewards contract.")][SerializeField] private DailyRewardsSO dailyRewardsSO;
        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared AccountState contract.")][SerializeField] private AccountStateSO accountSO;
        [Tooltip("Shared confirmed localization state.")][SerializeField] private LocalizationSO localizationSO;
        [Tooltip("Localized text: Rewards.Header.")][SerializeField] private LocalizedString localizedRewardsHeader;
        [Tooltip("Localized text: CheckNetworkConnection.")][SerializeField] private LocalizedString localizedCheckNetworkConnection;
        [Tooltip("Localized text: Rewards.Description.")][SerializeField] private LocalizedString localizedRewardsDescription;
        [Tooltip("Localized text: UI.Claim.")][SerializeField] private LocalizedString localizedUIClaim;
        [Tooltip("Localized text: MainMenu.Confirm.")][SerializeField] private LocalizedString localizedMainMenuConfirm;

        [SerializeField] PanelController panelController;
        [SerializeField] private PcbDrawer drawer;
        [SerializeField] private TMP_Text header;
        [SerializeField] private TMP_Text weekLabel;
        [SerializeField] private TMP_Text networkErrorText;
        [SerializeField] private TMP_Text information;
        [SerializeField] private GameObject networkErrorGroup;
        [Tooltip("Centered drawer body, sized to the visible status content.")][SerializeField] private RectTransform body;
        [SerializeField] private RectTransform content;
        [SerializeField] private GameObject calendar;
        [SerializeField] private float standardHeight = 548f;
        [SerializeField] private float networkErrorHeight = 330f;
        [SerializeField] List<CalendarBonusDay> weekDays;
        [SerializeField] ButtonController claim;




        private void OnRewardGranted(RewardGrant grant)
        {
            if (!drawer.IsOpen) return;
            var day = weekDays.Find(value => value.Date.Ticks == grant.dateTicks);
            if (day != null) day.PlayPrizeEffect();
        }

        protected override void Awake()
        {
            panelController.SetBackAction(OnBack);
            base.Awake();
        }

        void OnEnable()
        {
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
            claim.ButtonExposed.onClick.AddListener(OnClaimClick);
            dailyRewardsSO.rewardGranted.OnRaised += OnRewardGranted;
            dailyRewardsSO.changed.OnRaised += OnNetworkTimeChanged;
        }

        void OnDisable()
        {
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            claim.ButtonExposed.onClick.RemoveListener(OnClaimClick);
            dailyRewardsSO.rewardGranted.OnRaised -= OnRewardGranted;
            dailyRewardsSO.changed.OnRaised -= OnNetworkTimeChanged;
            Revert();
        }

        private void OnBack()
        {
            Show(false, drawer.CloseDuration);
            RootPanel.Instance.ReShow(drawer.CloseDuration);
        }

        private void OnNetworkTimeChanged()
        {
            if (!drawer.IsOpen) return;
            Refresh();
        }

        void Revert()
        {

        }

        void Refresh()
        {
            Revert();

            claim.Refresh();
            header.text = localizedRewardsHeader.GetLocalizedString();
            weekLabel.text = "";
            networkErrorText.text = localizedCheckNetworkConnection.GetLocalizedString();
            information.text = localizedRewardsDescription.GetLocalizedString();
            body.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, IsNetworkError ? networkErrorHeight : standardHeight);
            content.offsetMax = new Vector2(content.offsetMax.x, IsNetworkError ? -116f : -156f);
            calendar.SetActive(!IsNetworkError);
            weekLabel.gameObject.SetActive(!IsNetworkError);

            networkErrorGroup.SetActive(false);
            weekDays.ForEach(element => element.gameObject.SetActive(false));

            if (IsNetworkError)
            {
                networkErrorGroup.SetActive(true);
            }
            else
            {
                var todayUTC = networkTimeSO.GetTimeUTC();
                var saveData = dailyRewardsSO.Data;
                if (saveData != null && saveData.ContainsDate(todayUTC))
                {
                    weekDays.ForEach(element => element.gameObject.SetActive(true));
                    weekLabel.text = new DateTime(saveData.days[0].item_0).ToString("dd.MM") + " — " + new DateTime(saveData.days[6].item_0).ToString("dd.MM");

                    for (int i = 0; i < 7; ++i)
                    {
                        var saveDataDay = saveData.days[i];
                        var weekDay = weekDays[i];
                        var dayDateTime = new DateTime(saveDataDay.item_0);

                        var state = CalendarBonusDay.State.Waiting;
                        if (dayDateTime.Date < todayUTC.Date)
                        {
                            if (saveDataDay.item_3)
                                state = CalendarBonusDay.State.Complete;
                            else
                                state = CalendarBonusDay.State.Omitted;
                        }
                        else if (dayDateTime.Date == todayUTC.Date)
                        {
                            if (saveDataDay.item_3)
                                state = CalendarBonusDay.State.Complete;
                            else
                                state = CalendarBonusDay.State.ReadyToClaim;
                        }

                        weekDay.Set(dayDateTime, saveDataDay.item_1, saveDataDay.item_2, state);
                    }
                }
            }

            bool canClaim = !IsNetworkError && weekDays.Any(element => element.gameObject.activeSelf && element.CurrentState == CalendarBonusDay.State.ReadyToClaim);
            claim.SetInteractable(canClaim);
            drawer.SetSubmitHint(canClaim ? localizedUIClaim : localizedMainMenuConfirm);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                panelController = GetComponent<PanelController>();
                if (panelController == null)
                    throw new Exception();

                ToolBox.CheckPanelReferences(transform, drawer, header, weekLabel, networkErrorText, information, networkErrorGroup.transform, body, content, calendar.transform, claim);
                if (weekDays.Count != 7 || weekDays.Any(element => element == null || !element.transform.IsChildOf(transform)))
                    throw new Exception();
            }
            catch
            {
                Debug.LogError($"Incorrect {GetType().Name}: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
        private void OnLocaleChanged()
        {
            if (localizationSO.isReady.Value && gameFlowSO.WasSaveLoaded)
                Refresh();
        }

    }
}
