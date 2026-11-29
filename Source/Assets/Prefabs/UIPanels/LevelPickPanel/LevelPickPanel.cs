using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Presents a panorama console with horizontal location cartridges, a rotating miniature and contextual information.</summary>
    public class LevelPickPanel : Singleton<LevelPickPanel>
    {
        public enum Option { Main, Stats }
        public static string LogPF_0 => "LevelPickPanel.PF_0";
        public bool Interactable => panelController.Interactable && drawer.Interactable;
        public string SetID { get; private set; }
        public string LevelID { get; private set; }
        public Option CurrentOption { get; private set; }

        [SerializeField] private ChallengeStateSO challengeSO;
        [SerializeField] private GameFlowSO gameFlowSO;
        [SerializeField] private AccountStateSO accountSO;
        [SerializeField] private LocalizationSO localizationSO;
        [SerializeField] private PlayerInputSO playerInputSO;
        [SerializeField] private PanelController panelController;
        [SerializeField] private PcbDrawer drawer;
        [SerializeField] private List<PcbTab> tabs;
        [SerializeField] private ButtonController primary;
        [SerializeField] private TMP_Text primaryCost;
        [SerializeField] private GameObject primaryPrice;
        [SerializeField] private Transform locationsRoot;
        [SerializeField] private PcbLocationCard cardPrefab;
        [SerializeField] private GameObject mainView;
        [SerializeField] private GameObject statsView;
        [SerializeField] private TMP_Text previewTitle;
        [SerializeField] private RawImage preview;
        [SerializeField] private TMP_Text availability;
        [SerializeField] private Image availabilityIcon;
        [SerializeField] private Sprite availableIcon;
        [SerializeField] private Sprite lockedIcon;
        [SerializeField] private TMP_Text[] statisticValues;
        [SerializeField] private TMP_Text challengeName;
        [SerializeField] private TMP_Text challengeDescription;
        [SerializeField] private TMP_Text challengePercent;
        [SerializeField] private TMP_Text challengePrize;
        [SerializeField] private TMP_Text challengeTime;
        [SerializeField] private Image challengeFill;
        [SerializeField] private GameObject challengeContent;
        [SerializeField] private TMP_Text challengeEmpty;
        [SerializeField] private LocalizedString localizedPlay;
        [SerializeField] private LocalizedString localizedUnlock;
        [SerializeField] private LocalizedString localizedConfirm;
        [SerializeField] private LocalizedString localizedNoChallenge;
        [SerializeField] private LocalizedString localizedIncompatible;
        [SerializeField] private LocalizedString localizedNetworkError;
        [SerializeField] private LocalizedString localizedExpired;
        [SerializeField] private LocalizedString localizedTime;
        [SerializeField] private LocalizedString localizedAvailable;
        [SerializeField] private LocalizedString localizedLocked;

        private readonly List<PcbLocationCard> cards = new List<PcbLocationCard>();
        private readonly List<Level> levels = new List<Level>();
        private readonly List<UnityAction> cardActions = new List<UnityAction>();
        private Level level;
        private UI3DRender render;
        private Transform previewModel;
        private float nextTimeRefresh;



        #region Event Handlers
        private void OnLocationTab() => SetOption(Option.Main);
        private void OnStatsTab() => SetOption(Option.Stats);

        private void OnPrimary()
        {
            if (!Interactable) return;
            if (accountSO.Levels.Contains(LevelID))
                gameFlowSO.StartLevel(SetID, LevelID, null);
            else
            {
                Show(false, 0f);
                BuyPanel.Instance.Show(true, 0.3f, new List<object> { LevelID, new Action<string>(_ => ReShow(0.3f)) }, PurchaseKind.Level);
            }
        }

        private void OnBack()
        {
            if (CurrentOption == Option.Main) OnClose();
            else SetOption(Option.Main);
        }

        private void OnClose()
        {
            Show(false, drawer.CloseDuration);
            RootPanel.Instance.ReShow(drawer.CloseDuration);
        }

        private void OnDataChanged()
        {
            if (level != null && gameFlowSO.WasSaveLoaded) Refresh();
        }

        private void OnLocaleChanged()
        {
            if (level != null && localizationSO.isReady.Value) Refresh();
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
            challengeSO.changed.OnRaised += OnDataChanged;
            accountSO.levelChanged.OnRaised += OnDataChanged;
            accountSO.keysChanged.OnRaised += OnDataChanged;
            tabs[0].ButtonExposed.onClick.AddListener(OnLocationTab);
            tabs[1].ButtonExposed.onClick.AddListener(OnStatsTab);
            primary.ButtonExposed.onClick.AddListener(OnPrimary);
        }

        private void OnDisable()
        {
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            challengeSO.changed.OnRaised -= OnDataChanged;
            accountSO.levelChanged.OnRaised -= OnDataChanged;
            accountSO.keysChanged.OnRaised -= OnDataChanged;
            tabs[0].ButtonExposed.onClick.RemoveListener(OnLocationTab);
            tabs[1].ButtonExposed.onClick.RemoveListener(OnStatsTab);
            primary.ButtonExposed.onClick.RemoveListener(OnPrimary);
            Revert();
        }

        private void Update()
        {
            if (level != null && Interactable && Time.unscaledTime >= nextTimeRefresh)
            {
                nextTimeRefresh = Time.unscaledTime + 1f;
                RefreshChallenge();
            }
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime, string setId = null, string levelID = null, Option? option = null)
        {
            bool animate = fadeTime > 0f;
            panelController.Show(toggle, toggle ? 0f : animate ? drawer.CloseDuration : 0f);
            if (toggle)
            {
                var library = LevelLibrary.Instance.Levels;
                string remembered = accountSO.GetProgressLog("LevelPickPanel.Level")?.body;
                level = library.FirstOrDefault(item => item.name == (levelID ?? remembered)) ?? library.First(item => accountSO.Levels.Contains(item.name));
                SetID = setId ?? level.set;
                LevelID = level.name;
                CurrentOption = option ?? Option.Main;
                BuildCards();
                RefreshPreview();
                Refresh();
            }
            drawer.Show(toggle, animate, primary.ButtonExposed);
            if (animate) BlockPanel.Instance.ShowAndHide(toggle ? drawer.OpenDuration : drawer.CloseDuration);
        }

        public void ReShow(float fadeTime) => Show(true, fadeTime, SetID, LevelID, CurrentOption);

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, drawer, primary, preview, previewTitle, availability, availabilityIcon, locationsRoot, mainView.transform, statsView.transform, challengeContent.transform, challengeEmpty);
            if (tabs.Count != 2 || statisticValues.Length != 3 || cardPrefab == null) Debug.LogError("Location console requires two tabs, three statistics and a cartridge prefab.");
        }
#endif
        #endregion

        private void SetOption(Option option)
        {
            if (!Interactable) return;
            CurrentOption = option;
            Refresh();
            EventSystem.current.SetSelectedGameObject(tabs[(int)CurrentOption].gameObject);
        }

        private void SelectLocation(int index)
        {
            if (!Interactable) return;
            level = levels[index];
            LevelID = level.name;
            accountSO.AddUniqueProgressLog(new ProgressLog("LevelPickPanel.Level", LevelID, true));
            RefreshPreview();
            Refresh();
        }

        private void BuildCards()
        {
            ClearCards();
            levels.AddRange(LevelLibrary.Instance.Levels.Where(item => item.set == SetID));
            for (int i = 0; i < levels.Count; i++)
            {
                int index = i;
                var card = Instantiate(cardPrefab, locationsRoot);
                UnityAction action = () => SelectLocation(index);
                card.Controller.ButtonExposed.onClick.AddListener(action);
                cards.Add(card);
                cardActions.Add(action);
            }
        }

        private void ClearCards()
        {
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].Controller.ButtonExposed.onClick.RemoveListener(cardActions[i]);
                cards[i].gameObject.SetActive(false);
                Destroy(cards[i].gameObject);
            }
            cards.Clear();
            cardActions.Clear();
            levels.Clear();
        }

        private void Revert()
        {
            ClearCards();
            if (render != null && previewModel != null && render.Model == previewModel) render.UnsetModel();
            previewModel = null;
            level = null;
        }

        private void Refresh()
        {
            bool owned = accountSO.Levels.Contains(LevelID);
            if (!owned) CurrentOption = Option.Main;
            mainView.SetActive(CurrentOption == Option.Main);
            statsView.SetActive(CurrentOption == Option.Stats);
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].Controller.Refresh();
                tabs[i].Controller.SetInteractable(i == 0 || owned);
                tabs[i].SetActiveTab(i == (int)CurrentOption, drawer.IsOpen);
            }
            for (int i = 0; i < cards.Count; i++)
                cards[i].Refresh(levels[i].menuPreview, levels[i].Name, !accountSO.Levels.Contains(levels[i].name), levels[i].keys.amount, levels[i].name == LevelID);
            previewTitle.text = level.Name.ToUpper();
            availability.text = (owned ? localizedAvailable : localizedLocked).GetLocalizedString();
            availabilityIcon.sprite = owned ? availableIcon : lockedIcon;
            availabilityIcon.color = owned ? new Color32(88, 232, 211, 255) : new Color32(218, 165, 108, 255);
            primary.SetText((owned ? localizedPlay : localizedUnlock).GetLocalizedString());
            primary.SetInteractable(true);
            primaryPrice.SetActive(!owned);
            primaryCost.text = level.keys.amount.ToString();
            drawer.SetSubmitHint(localizedConfirm);
            RefreshStatistics();
            RefreshChallenge();
            RefreshNavigation();
        }

        private void RefreshPreview()
        {
            render = UI3DRender.Instances["UI3DRender_0"];
            SpawnLink model = PoolController.Instances["MenuPool"].Spawn(level.miniature);
            previewModel = model.S.transform;
            render.SetModel(model, 1);
            render.Rotate(160f);
            render.FitModel(0.04f);
            render.Rotate(true);
            render.StartEffect(UI3DRender.Effect.In, 0.25f);
            preview.texture = render.RenderTexture;
        }

        private void RefreshStatistics()
        {
            var stats = accountSO.GetLevelStats(LevelID);
            var culture = localizationSO.Culture;
            statisticValues[0].text = ((stats?.totalDistance ?? 0d) / 1000d).ToString("N1", culture) + " km";
            statisticValues[1].text = (stats?.playCount ?? 0).ToString("N0", culture);
            statisticValues[2].text = ((stats?.distanceRecord ?? 0f) / 1000d).ToString("N1", culture) + " km";
        }

        private void RefreshChallenge()
        {
            var arbiter = challengeSO.Arbiter;
            bool hasChallenge = arbiter != null;
            bool compatible = hasChallenge && arbiter.IsLevelCompatible(LevelID);
            double seconds = hasChallenge ? challengeSO.GetTimeLeft() : 0d;
            bool canShow = compatible && challengeSO.ChallengePossible && seconds > 0d;
            challengeContent.SetActive(canShow);
            challengeEmpty.gameObject.SetActive(!canShow);
            if (CurrentOption == Option.Main && accountSO.GetProgressLog(LogPF_0) != null) accountSO.RemoveProgressLogs(LogPF_0);
            if (canShow)
            {
                challengeDescription.text = arbiter.GetCompleteDescription();
                challengePercent.text = Mathf.FloorToInt(Mathf.Clamp01(arbiter.GetProgressNormalized()) * 100f) + "%";
                challengePrize.text = arbiter.Prize.amount.ToString();
                challengeFill.fillAmount = Mathf.Clamp01(arbiter.GetProgressNormalized());
                challengeName.text = arbiter.Challenge.Name;
                var remaining = TimeSpan.FromSeconds(Math.Max(0d, seconds));
                challengeTime.text = localizedTime.GetLocalizedString(new { hours = (int)remaining.TotalHours, minutes = remaining.Minutes });
            }
            else
            {
                var message = !hasChallenge ? localizedNoChallenge : !challengeSO.ChallengePossible ? localizedNetworkError : !compatible ? localizedIncompatible : localizedExpired;
                challengeEmpty.text = message.GetLocalizedString();
            }
        }

        private void RefreshNavigation()
        {
            int selectedIndex = Mathf.Max(0, levels.FindIndex(item => item.name == LevelID));
            Selectable selectedCard = cards.Count > 0 ? cards[selectedIndex].Controller.ButtonExposed : primary.ButtonExposed;
            for (int i = 0; i < tabs.Count; i++)
                tabs[i].ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = i > 0 ? tabs[i - 1].ButtonExposed : selectedCard, selectOnRight = i + 1 < tabs.Count && tabs[i + 1].ButtonExposed.interactable ? tabs[i + 1].ButtonExposed : null, selectOnDown = primary.ButtonExposed };
            for (int i = 0; i < cards.Count; i++)
                cards[i].Controller.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = i > 0 ? cards[i - 1].Controller.ButtonExposed : null, selectOnRight = i + 1 < cards.Count ? cards[i + 1].Controller.ButtonExposed : primary.ButtonExposed, selectOnUp = tabs[(int)CurrentOption].ButtonExposed, selectOnDown = primary.ButtonExposed };
            primary.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = tabs[(int)CurrentOption].ButtonExposed, selectOnLeft = selectedCard };
        }
    }
}
