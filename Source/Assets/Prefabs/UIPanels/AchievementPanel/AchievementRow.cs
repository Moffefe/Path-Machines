using UnityEngine.Localization;
using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Presents an existing achievement and keeps list focus separate from prize availability.</summary>
    public class AchievementRow : ScrollRectRow, IMoveHandler, ISelectHandler, IDeselectHandler
    {
        public static event Action OnSelect;

        public static string SelectedAchievementID;
        public override RectTransform RectTransform => rectTransform;
        public override bool IsSelected => SelectedAchievementID == AchievementID;
        public string AchievementID { get; private set; }
        public string Description => achievementArbiter.GetCompleteDescription();
        public bool HasPendingPrize
        {
            get
            {
                if (achievementArbiter == null || claimPending) return false;
                achievementArbiter.GetPendingPrize(out _, out float amount);
                return amount > 0f;
            }
        }

        [Tooltip("Shared AchievementState contract.")][SerializeField] private AchievementStateSO achievementSO;
        [Tooltip("Shared Presentation contract.")][SerializeField] private PresentationSO presentationSO;
        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared confirmed localization state.")][SerializeField] private LocalizationSO localizationSO;
        [Tooltip("Localized text: UI.Claim.")][SerializeField] private LocalizedString localizedUIClaim;
        [Tooltip("Localized text: Rewards.Claimed.")][SerializeField] private LocalizedString localizedRewardsClaimed;

        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private ButtonExposed button;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [Tooltip("Title top inset while showing progress and after completion.")][SerializeField] private Vector2 titleTopInsets = new Vector2(18f, 39f);
        [SerializeField] private Image rewardIcon;
        [SerializeField] private TMP_Text rewardAmount;
        [SerializeField] private GameObject claimRegion;
        [SerializeField] private TMP_Text claimLabel;
        [SerializeField] private Image claimFill;
        [SerializeField] private Image claimOutline;
        [SerializeField] private TMP_Text completedLabel;
        [SerializeField] private GameObject progressRegion;
        [SerializeField] private Image progressFill;
        [SerializeField] private TMP_Text progressValue;
        [SerializeField] private Sprite energyIcon;
        [SerializeField] private Sprite crystalIcon;

        private AchievementArbiterBase achievementArbiter;
        private ScrollRectController scrollRect;
        private Selectable category;
        private bool claimPending;



        #region Event Handlers
        public void OnButtonClick()
        {
            if (!HasPendingPrize || !AchievementPanel.Instance.Interactable || claimPending) return;
            claimPending = true;
            achievementSO.claimRequested.Raise(AchievementID);
            claimPending = false;
            Refresh();
        }

        void ISelectHandler.OnSelect(BaseEventData eventData)
        {
            SelectedAchievementID = AchievementID;
            OnSelect?.Invoke();
        }

        void IDeselectHandler.OnDeselect(BaseEventData eventData)
        {
            if (IsSelected)
            {
                SelectedAchievementID = null;
                OnSelect?.Invoke();
            }
        }

        public void OnMove(AxisEventData eventData)
        {
            int index = scrollRect.GetRowIndex(this);
            if (eventData.moveDir == MoveDirection.Down)
                scrollRect.FocusRow(index + 1);
            else if (eventData.moveDir == MoveDirection.Up && index > 0)
                scrollRect.FocusRow(index - 1);
            else if (eventData.moveDir == MoveDirection.Up || eventData.moveDir == MoveDirection.Left || eventData.moveDir == MoveDirection.Right)
                EventSystem.current.SetSelectedGameObject(category.gameObject);
            eventData.Use();
        }
        #endregion

        private void OnRewardGranted(RewardGrant grant)
        {
            if (grant.id != AchievementID) return;
            BlockPanel.Instance.ShowAndHide(1f);
            void OnFinish() => presentationSO.PlaySound(SoundCue.CoinTick);
            if (grant.kind == RewardKind.Energy)
                presentationSO.BurstBolt(rewardIcon.transform.position, OnFinish, 10, 0.5f, EasingFunction.Ease.EaseOutQuad);
            else
                presentationSO.BurstNanoCrystal(rewardIcon.transform.position, OnFinish, (int)grant.amount, 0.5f, EasingFunction.Ease.EaseOutQuad);
        }

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
            achievementSO.rewardGranted.OnRaised += OnRewardGranted;
            button.onClick.AddListener(OnButtonClick);
            achievementSO.changed.OnRaised += Refresh;
        }

        private void OnDisable()
        {
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            achievementSO.rewardGranted.OnRaised -= OnRewardGranted;
            button.onClick.RemoveListener(OnButtonClick);
            achievementSO.changed.OnRaised -= Refresh;
            if (IsSelected) SelectedAchievementID = null;
        }
        #endregion

        #region Public Methods
        public override void Show(params object[] parameters)
        {
            string nextID = (string)parameters[0];
            if (AchievementID != nextID && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
                EventSystem.current.SetSelectedGameObject(((Selectable)parameters[2]).gameObject);
            AchievementID = nextID;
            scrollRect = (ScrollRectController)parameters[1];
            category = (Selectable)parameters[2];
            achievementArbiter = achievementSO.GetAchievementArbiter(AchievementID);
            Refresh();
        }

        public override void Select()
        {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
        #endregion

        private void Refresh()
        {
            if (achievementArbiter == null) return;
            icon.sprite = achievementArbiter.Achievement.icon;
            title.text = achievementArbiter.Achievement.Title;
            achievementArbiter.GetPendingPrize(out RewardKind prize, out float amount);
            bool pending = amount > 0f;
            bool complete = achievementArbiter.IsCompleted();
            float titleTop = complete ? titleTopInsets.y : titleTopInsets.x;
            RectTransform titleRect = title.rectTransform;
            titleRect.offsetMin = new Vector2(titleRect.offsetMin.x, -titleTop - titleRect.rect.height);
            titleRect.offsetMax = new Vector2(titleRect.offsetMax.x, -titleTop);
            rewardIcon.gameObject.SetActive(!complete || pending);
            rewardAmount.gameObject.SetActive(!complete || pending);
            rewardIcon.sprite = prize == RewardKind.Energy ? energyIcon : crystalIcon;
            rewardIcon.color = pending ? Color.white : new Color(0.6f, 0.7f, 0.72f, 0.55f);
            rewardAmount.text = pending ? amount.ToString("N0", localizationSO.Culture) + (prize == RewardKind.Energy ? " mAh" : "") : "—";
            rewardAmount.color = pending ? Color.white : new Color32(141, 167, 174, 255);
            claimRegion.SetActive(!complete || pending);
            claimLabel.text = localizedUIClaim.GetLocalizedString();
            bool canClaim = pending && !claimPending;
            claimFill.color = canClaim ? new Color32(255, 218, 36, 255) : new Color32(37, 64, 73, 255);
            claimOutline.color = canClaim ? new Color32(19, 48, 55, 255) : new Color32(108, 141, 150, 255);
            claimLabel.color = canClaim ? new Color32(19, 48, 55, 255) : new Color32(141, 167, 174, 255);
            completedLabel.gameObject.SetActive(complete && !pending);
            completedLabel.text = localizedRewardsClaimed.GetLocalizedString();
            progressRegion.SetActive(!complete);
            if (!complete)
            {
                float progress = achievementArbiter.GetProgressNormalized();
                progressFill.fillAmount = progress;
                progressFill.color = pending ? new Color32(239, 198, 91, 255) : new Color32(104, 197, 201, 255);
                var range = achievementArbiter.GetBarFromTo();
                var culture = localizationSO.Culture;
                progressValue.text = Mathf.Round(Mathf.Lerp(range.x, range.y, progress)).ToString("N0", culture) + " / " + range.y.ToString("N0", culture);
            }
        }
        private void OnLocaleChanged()
        {
            if (localizationSO.isReady.Value && gameFlowSO.WasSaveLoaded)
                Refresh();
        }

    }
}
