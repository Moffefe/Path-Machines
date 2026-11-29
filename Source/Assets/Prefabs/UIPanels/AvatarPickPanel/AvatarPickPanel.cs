using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;
using Label = CrazePath.MachineConsoleLabel;



namespace CrazePath
{
    /// <summary>Browses the machine collection and statistics, with a separate entry to modification.</summary>
    public class AvatarPickPanel : Singleton<AvatarPickPanel>
    {
        public enum Option { Main, Stats }
        public bool Interactable => panelController.Interactable && drawer.Interactable;
        public string AvatarID { get; private set; }
        public Option CurrentOption { get; private set; }
        internal MachineConsoleMotion Motion => motion;

        [Header("Shared contracts")]
        [SerializeField] private AccountStateSO accountSO;
        [SerializeField] private LocalizationSO localizationSO;
        [SerializeField] private GameFlowSO gameFlowSO;
        [SerializeField] private PlayerInputSO playerInputSO;
        [Header("Console")]
        [SerializeField] private PanelController panelController;
        [SerializeField] private PcbDrawer drawer;
        [SerializeField] private MachineConsoleMotion motion;
        [SerializeField] private PcbTab[] tabs;
        [SerializeField] private PcbCollectionCard cardPrefab;
        [SerializeField] private ScrollRect collectionScroll;
        [SerializeField] private TMP_Text previewTitle;
        [SerializeField] private RawImage preview;
        [Tooltip("Pedestal image used to align the rendered machine with its surface.")][SerializeField] private Image plinth;
        [Tooltip("Contact point on the pedestal sprite, measured from its bottom-left corner.")][SerializeField] private Vector2 plinthContactPoint = new Vector2(.5f, .61f);
        [Tooltip("Viewing elevation matching the ellipse of the pedestal surface.")][SerializeField, Range(0f, 60f)] private float previewElevation = 13f;
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text machineName;
        [SerializeField] private TMP_Text availability;
        [SerializeField] private Image availabilityIcon;
        [SerializeField] private Image availabilityOutline;
        [SerializeField] private GameObject mainView;
        [SerializeField] private GameObject statsView;
        [SerializeField] private TMP_Text healthValue;
        [SerializeField] private Image[] healthSegments;
        [SerializeField] private TMP_Text accessories;
        [SerializeField] private TMP_Text[] statisticValues;
        [SerializeField] private ButtonController primary;
        [UnityEngine.Serialization.FormerlySerializedAs("personalize")][SerializeField] private ButtonController modify;
        [SerializeField] private TMP_Text primaryCost;
        [SerializeField] private Image primaryCurrency;
        [SerializeField] private GameObject primaryPrice;
        [SerializeField] private Sprite energyIcon;
        [SerializeField] private Sprite crystalIcon;
        [SerializeField] private Sprite keyIcon;
        [SerializeField] private Sprite checkIcon;
        [SerializeField] private Sprite lockIcon;
        [SerializeField] private LocalizedString[] labels;
        [SerializeField] private LocalizedString localizedMachines;

        private readonly List<PcbCollectionCard> cards = new List<PcbCollectionCard>();
        private readonly List<UnityAction> cardActions = new List<UnityAction>();
        private Avatar avatar;
        private AvatarController model;
        private SpawnLink modelSpawn;
        private UI3DRender render;
        private string previewAvatarID;
        private bool savePending;
        private bool focusPending;
        private bool previewPlacementPending;
        private bool revealPending;



        #region Event Handlers
        private void OnMachineTab() => SetOption(Option.Main);
        private void OnStatsTab() => SetOption(Option.Stats);
        private void OnModify()
        {
            if (!Interactable || !accountSO.Avatars.Contains(AvatarID)) return;
            AvatarModifyPanel.Instance.ShowFrom(this);
        }
        private void OnBack()
        {
            if (!Interactable) return;
            if (CurrentOption != Option.Main) SetOption(Option.Main);
            else
            {
                Show(false, drawer.CloseDuration);
                RootPanel.Instance.ReShow(drawer.CloseDuration);
            }
        }

        private void OnPrimary()
        {
            if (!Interactable) return;
            if (accountSO.Avatars.Contains(AvatarID))
            {
                accountSO.SelectedAvatar = AvatarID;
                accountSO.requestSave.Raise();
                Show(false, drawer.CloseDuration);
                RootPanel.Instance.ReShow(drawer.CloseDuration);
            }
            else if (accountSO.CanAffordKeys(avatar.keys))
            {
                Show(false, 0f);
                BuyPanel.Instance.Show(true, 0.3f, new List<object> { AvatarID, new Action<string>(_ => ReShow(0.3f)) }, PurchaseKind.Avatar);
            }
        }

        private void OnAccountChange()
        {
            savePending = true;
            if (avatar != null && model != null && gameFlowSO.WasSaveLoaded)
            {
                Refresh();
                RefreshPreview();
            }
        }
        private void OnLocaleChanged()
        {
            if (avatar != null && model != null && localizationSO.isReady.Value && gameFlowSO.WasSaveLoaded) Refresh();
        }
        private void OnInputChanged() => focusPending = !playerInputSO.WasMouseLastUsedInUI();
        private void OnFocused(ButtonNavigated button)
        {
            if (!button.transform.IsChildOf(transform) || avatar == null) return;
            int index = cards.FindIndex(card => card.gameObject == button.gameObject);
            if (!playerInputSO.WasMouseLastUsedInUI() && index >= 0) InspectMachine(index);
            RefreshSubmitHint();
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
            accountSO.avatarChanged.OnRaised += OnAccountChange;
            accountSO.keysChanged.OnRaised += OnAccountChange;
            accountSO.energyChanged.OnRaised += OnAccountChange;
            accountSO.nanoCrystalChanged.OnRaised += OnAccountChange;
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
            playerInputSO.inputContextChanged.OnRaised += OnInputChanged;
            ButtonNavigated.OnSelect += OnFocused;
            tabs[0].ButtonExposed.onClick.AddListener(OnMachineTab);
            tabs[1].ButtonExposed.onClick.AddListener(OnStatsTab);
            primary.ButtonExposed.onClick.AddListener(OnPrimary);
            modify.ButtonExposed.onClick.AddListener(OnModify);
        }
        private void OnDisable()
        {
            accountSO.avatarChanged.OnRaised -= OnAccountChange;
            accountSO.keysChanged.OnRaised -= OnAccountChange;
            accountSO.energyChanged.OnRaised -= OnAccountChange;
            accountSO.nanoCrystalChanged.OnRaised -= OnAccountChange;
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            playerInputSO.inputContextChanged.OnRaised -= OnInputChanged;
            ButtonNavigated.OnSelect -= OnFocused;
            tabs[0].ButtonExposed.onClick.RemoveListener(OnMachineTab);
            tabs[1].ButtonExposed.onClick.RemoveListener(OnStatsTab);
            primary.ButtonExposed.onClick.RemoveListener(OnPrimary);
            modify.ButtonExposed.onClick.RemoveListener(OnModify);
            Revert();
        }
        private void LateUpdate()
        {
            if (previewPlacementPending && model != null && render.Model == model.transform)
            {
                Canvas.ForceUpdateCanvases();
                render.FitModelOnSurface(preview, plinth, plinthContactPoint, .045f);
                previewPlacementPending = false;
            }
            if (revealPending && cards.Count > 0)
            {
                revealPending = false;
                ToolBoxUI.RevealCard(collectionScroll, (RectTransform)cards[MachineIndex()].transform);
            }
            if (!Interactable || EventSystem.current == null || playerInputSO.WasMouseLastUsedInUI()) return;
            var selected = EventSystem.current.currentSelectedGameObject;
            var selectable = selected != null ? selected.GetComponent<Selectable>() : null;
            bool invalid = selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(transform) || selectable == null || !selectable.IsInteractable();
            if (focusPending || invalid)
            {
                focusPending = false;
                if (invalid) EventSystem.current.SetSelectedGameObject(tabs[(int)CurrentOption].gameObject);
            }
        }
        private void OnRectTransformDimensionsChange()
        {
            previewPlacementPending = true;
            revealPending = true;
            if (cards.Count > 0) RefreshNavigation();
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime, string avatarID = null, Option? option = null, bool focusModify = false, bool retainPreview = false)
        {
            motion.Revert();
            panelController.Show(toggle, toggle ? 0f : fadeTime > 0f ? drawer.CloseDuration : 0f);
            if (toggle)
            {
                AvatarID = avatarID ?? accountSO.SelectedAvatar;
                avatar = AvatarLibrary.Instance.Avatars.First(item => item.name == AvatarID);
                CurrentOption = accountSO.Avatars.Contains(AvatarID) ? option ?? Option.Main : Option.Main;
                BuildCollection();
                if (retainPreview)
                {
                    render.RefreshModel(() => model.Begin(accountSO.GetEquippedAvatarUpgrades(AvatarID).ToList()));
                    preview.texture = render.RenderTexture;
                    previewPlacementPending = true;
                }
                else RefreshPreview();
                Refresh();
                ToolBoxUI.RevealCard(collectionScroll, (RectTransform)cards[MachineIndex()].transform);
            }
            Selectable initial = toggle ? focusModify && modify.ButtonExposed.interactable ? modify.ButtonExposed : cards[MachineIndex()].Controller.ButtonExposed : null;
            drawer.Show(toggle, fadeTime > 0f, initial);
            if (fadeTime > 0f) BlockPanel.Instance.ShowAndHide(toggle ? drawer.OpenDuration : drawer.CloseDuration);
        }
        public void ReShow(float fadeTime) => Show(true, fadeTime, AvatarID, CurrentOption);
        internal SpawnLink ReleasePreview()
        {
            SpawnLink result = modelSpawn;
            modelSpawn = null;
            model = null;
            previewAvatarID = null;
            previewPlacementPending = false;
            return result;
        }
        internal void ShowFrom(AvatarModifyPanel source)
        {
            modelSpawn = source.ReleasePreview();
            model = modelSpawn.S.GetComponent<AvatarController>();
            previewAvatarID = source.AvatarID;
            render = UI3DRender.Instances["UI3DRender_0"];
            Show(true, 0f, source.AvatarID, Option.Main, true, true);
            motion.PlayFrom(source.Motion, () => previewPlacementPending = true, () => source.Show(false, 0f));
        }
        public void OnLeftClick() => InspectMachine(Mathf.Max(0, MachineIndex() - 1));
        public void OnRightClick() => InspectMachine(Mathf.Min(cards.Count - 1, MachineIndex() + 1));
        public void OnSelectClick() => OnPrimary();
        public void OnScoreClick() => SetOption(Option.Stats);
        public void OnUnlockClick() => OnPrimary();
        public void OnUpgradeClick() => OnModify();
#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, drawer, motion, preview, plinth, previewTitle, heading, mainView.transform, statsView.transform, primary, modify, collectionScroll);
            if (tabs.Length != 2 || statisticValues.Length != 4 || labels.Length != Enum.GetValues(typeof(Label)).Length || cardPrefab == null) Debug.LogError("Incomplete machine console configuration.");
        }
#endif
        #endregion

        private int MachineIndex() => Mathf.Max(0, AvatarLibrary.Instance.Avatars.ToList().FindIndex(item => item.name == AvatarID));
        private string Text(Label label) => labels[(int)label].GetLocalizedString();
        private void Revert()
        {
            ClearCards(cards, cardActions);
            if (render != null && model != null && render.Model == model.transform) render.UnsetModel();
            modelSpawn = null;
            model = null;
            previewAvatarID = null;
            avatar = null;
            focusPending = previewPlacementPending = revealPending = false;
            if (savePending) accountSO.requestSave.Raise();
            savePending = false;
        }
        private void SetOption(Option option)
        {
            if (!Interactable || !accountSO.Avatars.Contains(AvatarID) && option != Option.Main) return;
            CurrentOption = option;
            Refresh();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(tabs[(int)CurrentOption].gameObject);
        }
        private void InspectMachine(int index)
        {
            if (!Interactable || index < 0 || index >= cards.Count) return;
            string id = AvatarLibrary.Instance.Avatars[index].name;
            if (AvatarID != id)
            {
                AvatarID = id;
                avatar = AvatarLibrary.Instance.Avatars[index];
                if (!accountSO.Avatars.Contains(id)) CurrentOption = Option.Main;
                RefreshPreview();
                Refresh();
            }
            ToolBoxUI.RevealCard(collectionScroll, (RectTransform)cards[index].transform);
        }

        private void BuildCollection()
        {
            ClearCards(cards, cardActions);
            for (int i = 0; i < AvatarLibrary.Instance.Avatars.Count; i++)
            {
                int index = i;
                var card = Instantiate(cardPrefab, collectionScroll.content);
                UnityAction action = () => InspectMachine(index);
                card.Controller.ButtonExposed.onClick.AddListener(action);
                cards.Add(card);
                cardActions.Add(action);
            }
        }

        private void ClearCards(List<PcbCollectionCard> items, List<UnityAction> actions)
        {
            for (int i = 0; i < items.Count; i++)
            {
                items[i].Controller.ButtonExposed.onClick.RemoveListener(actions[i]);
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == items[i].gameObject) EventSystem.current.SetSelectedGameObject(null);
                items[i].gameObject.SetActive(false);
                Destroy(items[i].gameObject);
            }
            items.Clear();
            actions.Clear();
        }

        private void Refresh()
        {
            bool owned = accountSO.Avatars.Contains(AvatarID);
            bool revealed = owned || accountSO.CanAffordKeys(avatar.keys);
            if (!owned) CurrentOption = Option.Main;
            mainView.SetActive(CurrentOption == Option.Main);
            statsView.SetActive(CurrentOption == Option.Stats);
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].Controller.SetText(Text((Label)i));
                tabs[i].Controller.SetInteractable(i == 0 || owned);
                tabs[i].SetActiveTab(i == (int)CurrentOption, drawer.IsOpen);
            }
            previewTitle.text = revealed ? avatar.Name.ToUpper(localizationSO.Culture) : "???";
            machineName.text = previewTitle.text;
            heading.text = CurrentOption == Option.Main ? localizedMachines.GetLocalizedString() : Text((Label)CurrentOption);
            availability.text = Text(owned ? Label.Owned : Label.Locked);
            availabilityIcon.sprite = owned ? checkIcon : lockIcon;
            Color statusColor = owned ? new Color32(142, 241, 47, 255) : new Color32(235, 162, 93, 255);
            availabilityIcon.color = availabilityOutline.color = statusColor;
            preview.color = owned ? Color.white : Color.black;
            for (int i = 0; i < cards.Count; i++)
            {
                Avatar item = AvatarLibrary.Instance.Avatars[i];
                bool hasItem = accountSO.Avatars.Contains(item.name);
                cards[i].Refresh(item.menuPreview, string.Empty, null, null, !hasItem, !hasItem, item.name == AvatarID, false, previewOnly: true);
            }
            uint health = avatar.health + (owned ? ToolBox.FindHealthUpgrade(accountSO.GetEquippedAvatarUpgrades(AvatarID)) : 0);
            healthValue.text = revealed ? health.ToString(localizationSO.Culture) : "—";
            int capacity = Mathf.Min(healthSegments.Length, (int)avatar.health + UpgradeLibrary.Instance.Upgrades.Where(item => item.hook == "Health" && model.IsUpgradeCompatible(item)).Select(item => int.Parse(item.extraData[0])).DefaultIfEmpty(0).Max());
            for (int i = 0; i < healthSegments.Length; i++)
            {
                healthSegments[i].gameObject.SetActive(i < capacity);
                healthSegments[i].rectTransform.anchorMin = new Vector2((float)i / capacity, 0f);
                healthSegments[i].rectTransform.anchorMax = new Vector2((float)(i + 1) / capacity, 1f);
                healthSegments[i].color = revealed && i < health ? Color.white : new Color32(32, 45, 61, 255);
            }
            var equipped = owned ? accountSO.GetEquippedAvatarUpgrades(AvatarID).Where(item => item.ID != "BodyColor" && item.ID != "EyeColor" && !item.ID.EndsWith("_None") && !item.ID.StartsWith("Health") && !item.ID.StartsWith("Face")).Select(item => UpgradeLibrary.Instance.Upgrades.First(upgrade => upgrade.name == item.ID).Name).Where(name => !string.IsNullOrEmpty(name)).ToArray() : new string[0];
            accessories.text = equipped.Length > 0 ? string.Join(", ", equipped) : Text(Label.NoAccessories);
            primary.SetText(Text(owned ? Label.Select : revealed ? Label.Unlock : Label.RequiresKeys));
            primary.SetInteractable(owned || revealed);
            modify.SetText(Text(Label.Modify).ToUpper(localizationSO.Culture));
            modify.SetInteractable(owned);
            primaryPrice.SetActive(!owned);
            primaryCost.text = !revealed ? avatar.keys.amount.ToString("N0", localizationSO.Culture) : avatar.priceNanoCrystal > 0 ? avatar.priceNanoCrystal.ToString("N0", localizationSO.Culture) : avatar.price.ToString("N0", localizationSO.Culture) + " mAh";
            primaryCurrency.sprite = !revealed ? keyIcon : avatar.priceNanoCrystal > 0 ? crystalIcon : energyIcon;
            var stats = accountSO.GetAvatarStats(AvatarID);
            statisticValues[0].text = ((stats?.totalDistance ?? 0d) / 1000d).ToString("N1", localizationSO.Culture) + " km";
            statisticValues[1].text = (stats?.playCount ?? 0).ToString("N0", localizationSO.Culture);
            statisticValues[2].text = ((stats?.distanceRecord ?? 0d) / 1000d).ToString("N1", localizationSO.Culture) + " km";
            statisticValues[3].text = (stats?.jumpCount ?? 0).ToString("N0", localizationSO.Culture);
            RefreshSubmitHint();
            RefreshNavigation();
        }

        private void RefreshSubmitHint()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            Label label = Label.Preview;
            if (selected == primary.gameObject) label = accountSO.Avatars.Contains(AvatarID) ? Label.Select : Label.Unlock;
            else if (selected == modify.gameObject) label = Label.Modify;
            else if (tabs.Any(tab => tab.gameObject == selected)) label = Label.Select;
            drawer.SetSubmitHint(labels[(int)label]);
        }
        private void RefreshPreview()
        {
            render = UI3DRender.Instances["UI3DRender_0"];
            if (model == null || previewAvatarID != AvatarID)
            {
                if (model != null && render.Model == model.transform) render.UnsetModel();
                modelSpawn = PoolController.Instances["MenuPool"].Spawn(AvatarID);
                model = modelSpawn.S.GetComponent<AvatarController>();
                previewAvatarID = AvatarID;
            }
            var equipped = accountSO.GetEquippedAvatarUpgrades(AvatarID).ToList();
            if (render.Model == model.transform) render.RefreshModel(() => model.Begin(equipped));
            else
            {
                model.Begin(equipped);
                render.SetModel(modelSpawn, 2, avatar.positionCorrection, null, Vector3.one * .8f);
            }
            render.Rotate(false);
            render.SetViewRotation(160f, previewElevation);
            preview.texture = render.RenderTexture;
            previewPlacementPending = true;
        }
        private void RefreshNavigation()
        {
            if (cards.Count == 0) return;
            Selectable selectedCard = cards[MachineIndex()].Controller.ButtonExposed;
            Selectable action = CurrentOption == Option.Main && primary.ButtonExposed.interactable ? primary.ButtonExposed : selectedCard;
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = i > 0 && tabs[i - 1].ButtonExposed.interactable ? tabs[i - 1].ButtonExposed : selectedCard, selectOnRight = i + 1 < tabs.Length && tabs[i + 1].ButtonExposed.interactable ? tabs[i + 1].ButtonExposed : null, selectOnDown = action };
            for (int i = 0; i < cards.Count; i++)
                cards[i].Controller.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = i > 0 ? cards[i - 1].Controller.ButtonExposed : null, selectOnRight = i + 1 < cards.Count ? cards[i + 1].Controller.ButtonExposed : action, selectOnUp = tabs[(int)CurrentOption].ButtonExposed };
            primary.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = tabs[0].ButtonExposed, selectOnLeft = selectedCard, selectOnDown = modify.ButtonExposed.interactable ? modify.ButtonExposed : null };
            modify.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = primary.ButtonExposed.interactable ? primary.ButtonExposed : tabs[0].ButtonExposed, selectOnLeft = selectedCard };
        }
    }
}
