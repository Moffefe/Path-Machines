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
    internal enum MachineConsoleLabel { Machine, Stats, Appearance, Modules, Owned, Selected, Locked, Select, Unlock, Modify, Health, Accessories, NoAccessories, Apply, Applied, NoOptions, RequiresKeys, Preview, BodyColor, EyeColor, Face, Glasses, Hat, Outfit, Distance, Runs, Record, Jumps, Color, Upgrade, Mustache, Tie }

    /// <summary>Modifies the appearance and modules of one owned machine, independently of collection browsing.</summary>
    public class AvatarModifyPanel : Singleton<AvatarModifyPanel>
    {
        public enum Option { Appearance, Modules }
        public bool Interactable => panelController.Interactable && drawer.Interactable;
        public string AvatarID { get; private set; }
        public Option CurrentOption { get; private set; }
        internal MachineConsoleMotion Motion => motion;

        [Header("Shared contracts")]
        [SerializeField] private AccountStateSO accountSO;
        [SerializeField] private LocalizationSO localizationSO;
        [SerializeField] private GameFlowSO gameFlowSO;
        [SerializeField] private PlayerInputSO playerInputSO;
        [Header("Modification console")]
        [SerializeField] private PanelController panelController;
        [SerializeField] private PcbDrawer drawer;
        [SerializeField] private MachineConsoleMotion motion;
        [SerializeField] private PcbTab[] tabs;
        [SerializeField] private PcbCollectionCard cardPrefab;
        [SerializeField] private TMP_Text previewTitle;
        [SerializeField] private RawImage preview;
        [SerializeField] private Image plinth;
        [SerializeField] private Vector2 plinthContactPoint = new Vector2(.5f, .61f);
        [SerializeField, Range(0f, 60f)] private float previewElevation = 13f;
        [SerializeField] private TMP_Text heading;
        [SerializeField] private ButtonController previousCategory;
        [SerializeField] private ButtonController nextCategory;
        [SerializeField] private TMP_Text categoryTitle;
        [SerializeField] private TMP_Text equipmentNote;
        [SerializeField] private ScrollRect equipmentScroll;
        [SerializeField] private RectTransform equipmentView;
        [Tooltip("Minimum top and bottom insets of the equipment block inside the console.")][SerializeField] private Vector2 equipmentViewMargins = new Vector2(144f, 110f);
        [SerializeField] private ButtonController equipmentAction;
        [SerializeField] private TMP_Text equipmentCost;
        [SerializeField] private Image equipmentCurrency;
        [SerializeField] private GameObject equipmentPrice;
        [SerializeField] private Sprite energyIcon;
        [SerializeField] private Sprite crystalIcon;
        [SerializeField] private Sprite keyIcon;
        [SerializeField] private Sprite checkIcon;
        [SerializeField] private Sprite swatchIcon;
        [SerializeField] private LocalizedString[] labels;

        private readonly List<PcbCollectionCard> equipmentCards = new List<PcbCollectionCard>();
        private readonly List<UnityAction> equipmentActions = new List<UnityAction>();
        private readonly List<string> categories = new List<string>();
        private readonly List<Upgrade> equipment = new List<Upgrade>();
        private readonly List<string> colors = new List<string>();
        private Avatar avatar;
        private AvatarController model;
        private SpawnLink modelSpawn;
        private UI3DRender render;
        private string previewAvatarID;
        private string category;
        private string inspectedEquipmentID;
        private string inspectedEquipmentColor;
        private int equipmentIndex;
        private bool savePending;
        private bool focusPending;
        private bool previewPlacementPending;
        private bool revealPending;
        private bool equipmentLayoutPending;



        #region Event Handlers
        private void OnAppearanceTab() => SetOption(Option.Appearance);
        private void OnModulesTab() => SetOption(Option.Modules);
        private void OnPreviousCategory() => ChangeCategory(-1);
        private void OnNextCategory() => ChangeCategory(1);
        private void OnBack()
        {
            if (Interactable) AvatarPickPanel.Instance.ShowFrom(this);
        }
        private void OnAccountChange()
        {
            savePending = true;
            if (avatar == null || model == null || !gameFlowSO.WasSaveLoaded) return;
            if (!accountSO.Avatars.Contains(AvatarID)) OnBack();
            else
            {
                Refresh();
                RefreshPreview(CurrentOption == Option.Appearance && equipment.Count > 0);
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
            int index = equipmentCards.FindIndex(card => card.gameObject == button.gameObject);
            if (!playerInputSO.WasMouseLastUsedInUI() && index >= 0) InspectEquipment(index);
            RefreshSubmitHint();
        }
        private void OnEquipmentAction()
        {
            if (!Interactable || equipment.Count == 0 || !accountSO.Avatars.Contains(AvatarID)) return;
            Upgrade item = equipment[equipmentIndex];
            string color = colors[equipmentIndex];
            if (!accountSO.CanAffordKeys(item.keys)) return;
            var owned = accountSO.GetAvatarUpgrade(AvatarID, item.name, color);
            if (owned != null)
            {
                owned.color = color;
                accountSO.EquipAvatarUpgrade(owned);
                accountSO.requestSave.Raise();
                if (!playerInputSO.WasMouseLastUsedInUI() && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(equipmentCards[equipmentIndex].gameObject);
            }
            else
            {
                PurchaseKind kind = (PurchaseKind)Enum.Parse(typeof(PurchaseKind), category);
                Show(false, 0f);
                BuyPanel.Instance.Show(true, 0.3f, new List<object> { AvatarID, item.name, color, new Action<string>(_ => ReShow(0.3f)) }, kind);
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
            accountSO.avatarChanged.OnRaised += OnAccountChange;
            accountSO.keysChanged.OnRaised += OnAccountChange;
            accountSO.energyChanged.OnRaised += OnAccountChange;
            accountSO.nanoCrystalChanged.OnRaised += OnAccountChange;
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
            playerInputSO.inputContextChanged.OnRaised += OnInputChanged;
            ButtonNavigated.OnSelect += OnFocused;
            tabs[0].ButtonExposed.onClick.AddListener(OnAppearanceTab);
            tabs[1].ButtonExposed.onClick.AddListener(OnModulesTab);
            previousCategory.ButtonExposed.onClick.AddListener(OnPreviousCategory);
            nextCategory.ButtonExposed.onClick.AddListener(OnNextCategory);
            equipmentAction.ButtonExposed.onClick.AddListener(OnEquipmentAction);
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
            tabs[0].ButtonExposed.onClick.RemoveListener(OnAppearanceTab);
            tabs[1].ButtonExposed.onClick.RemoveListener(OnModulesTab);
            previousCategory.ButtonExposed.onClick.RemoveListener(OnPreviousCategory);
            nextCategory.ButtonExposed.onClick.RemoveListener(OnNextCategory);
            equipmentAction.ButtonExposed.onClick.RemoveListener(OnEquipmentAction);
            Revert();
        }
        private void LateUpdate()
        {
            if (equipmentLayoutPending)
            {
                equipmentLayoutPending = false;
                RefreshEquipmentLayout();
                RefreshNavigation();
                revealPending = true;
            }
            if (previewPlacementPending && model != null && render.Model == model.transform)
            {
                Canvas.ForceUpdateCanvases();
                render.FitModelOnSurface(preview, plinth, plinthContactPoint, .045f);
                previewPlacementPending = false;
            }
            if (revealPending && equipmentCards.Count > 0)
            {
                revealPending = false;
                ToolBoxUI.RevealCard(equipmentScroll, (RectTransform)equipmentCards[equipmentIndex].transform);
            }
            if (!Interactable || EventSystem.current == null || playerInputSO.WasMouseLastUsedInUI()) return;
            var selected = EventSystem.current.currentSelectedGameObject;
            var selectable = selected != null ? selected.GetComponent<Selectable>() : null;
            bool invalid = selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(transform) || selectable == null || !selectable.IsInteractable();
            if (focusPending || invalid)
            {
                focusPending = false;
                if (invalid) EventSystem.current.SetSelectedGameObject(equipmentCards.Count > 0 ? equipmentCards[equipmentIndex].gameObject : tabs[(int)CurrentOption].gameObject);
            }
        }
        private void OnRectTransformDimensionsChange()
        {
            equipmentLayoutPending = true;
            previewPlacementPending = true;
            revealPending = true;
            if (equipmentCards.Count > 0) RefreshNavigation();
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime, string avatarID = null, Option? option = null, bool retainPreview = false)
        {
            string requested = toggle ? avatarID ?? accountSO.SelectedAvatar : null;
            if (toggle && !accountSO.Avatars.Contains(requested)) return;
            motion.Revert();
            panelController.Show(toggle, toggle ? 0f : fadeTime > 0f ? drawer.CloseDuration : 0f);
            if (toggle)
            {
                if (AvatarID != requested) category = inspectedEquipmentID = inspectedEquipmentColor = null;
                AvatarID = requested;
                avatar = AvatarLibrary.Instance.Avatars.First(item => item.name == AvatarID);
                CurrentOption = option ?? Option.Appearance;
                if (retainPreview)
                {
                    preview.texture = render.RenderTexture;
                    previewPlacementPending = true;
                }
                else RefreshPreview(false);
                BuildCategories();
                Refresh();
                if (equipmentCards.Count > 0) ToolBoxUI.RevealCard(equipmentScroll, (RectTransform)equipmentCards[equipmentIndex].transform);
            }
            Selectable initial = toggle ? equipmentCards.Count > 0 ? equipmentCards[equipmentIndex].Controller.ButtonExposed : tabs[(int)CurrentOption].ButtonExposed : null;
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
        internal void ShowFrom(AvatarPickPanel source)
        {
            modelSpawn = source.ReleasePreview();
            model = modelSpawn.S.GetComponent<AvatarController>();
            previewAvatarID = source.AvatarID;
            render = UI3DRender.Instances["UI3DRender_0"];
            Show(true, 0f, source.AvatarID, Option.Appearance, true);
            motion.PlayFrom(source.Motion, () => previewPlacementPending = true, () => source.Show(false, 0f));
        }
#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, drawer, motion, preview, plinth, previewTitle, heading, equipmentScroll, equipmentView, previousCategory, nextCategory, equipmentAction);
            if (tabs.Length != 2 || labels.Length != Enum.GetValues(typeof(Label)).Length || cardPrefab == null) Debug.LogError("Incomplete machine modification configuration.");
        }
#endif
        #endregion

        private string Text(Label label) => labels[(int)label].GetLocalizedString();
        private void Revert()
        {
            ClearCards(equipmentCards, equipmentActions);
            if (render != null && model != null && render.Model == model.transform) render.UnsetModel();
            modelSpawn = null;
            model = null;
            avatar = null;
            previewAvatarID = null;
            focusPending = previewPlacementPending = revealPending = equipmentLayoutPending = false;
            if (savePending) accountSO.requestSave.Raise();
            savePending = false;
        }
        private void SetOption(Option option)
        {
            if (!Interactable) return;
            CurrentOption = option;
            BuildCategories();
            RefreshPreview(false);
            Refresh();
            if (equipmentCards.Count > 0) ToolBoxUI.RevealCard(equipmentScroll, (RectTransform)equipmentCards[equipmentIndex].transform);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(tabs[(int)CurrentOption].gameObject);
        }
        private void Refresh()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].Controller.SetText(Text(i == 0 ? Label.Appearance : Label.Modules));
                tabs[i].SetActiveTab(i == (int)CurrentOption, drawer.IsOpen);
            }
            previewTitle.text = avatar.Name.ToUpper(localizationSO.Culture);
            heading.text = Text(CurrentOption == Option.Appearance ? Label.Appearance : Label.Modules);
            preview.color = Color.white;
            RefreshEquipment();
            RefreshSubmitHint();
        }
        private void RefreshSubmitHint()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            Label label = Label.Preview;
            if (selected == equipmentAction.gameObject && equipment.Count > 0) label = accountSO.GetAvatarUpgrade(AvatarID, equipment[equipmentIndex].name, colors[equipmentIndex]) != null ? Label.Apply : Label.Unlock;
            else if (selected == previousCategory.gameObject || selected == nextCategory.gameObject || tabs.Any(tab => tab.gameObject == selected)) label = Label.Select;
            drawer.SetSubmitHint(labels[(int)label]);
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

        private void RefreshPreview(bool inspectEquipment)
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
            if (inspectEquipment && equipment.Count > 0 && accountSO.CanAffordKeys(equipment[equipmentIndex].keys))
            {
                Upgrade item = equipment[equipmentIndex];
                equipped.RemoveAll(entry => entry.ID == item.name || UpgradeLibrary.Instance.Upgrades.First(value => value.name == entry.ID).hook == item.hook && !string.IsNullOrEmpty(item.hook));
                equipped.Add(new DataStore.AvatarUpgrade(item.name, AvatarID, colors[equipmentIndex]));
            }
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

        private void ChangeCategory(int direction)
        {
            if (!Interactable || categories.Count == 0) return;
            int index = Mathf.Clamp(categories.IndexOf(category) + direction, 0, categories.Count - 1);
            category = categories[index];
            inspectedEquipmentID = inspectedEquipmentColor = null;
            BuildEquipment();
            RefreshPreview(false);
            Refresh();
            if (equipmentCards.Count > 0) ToolBoxUI.RevealCard(equipmentScroll, (RectTransform)equipmentCards[equipmentIndex].transform);
            if (!playerInputSO.WasMouseLastUsedInUI() && EventSystem.current != null)
            {
                var selected = EventSystem.current.currentSelectedGameObject;
                var selectable = selected != null ? selected.GetComponent<Selectable>() : null;
                if (selectable != null && !selectable.IsInteractable()) EventSystem.current.SetSelectedGameObject(previousCategory.ButtonExposed.IsInteractable() ? previousCategory.gameObject : nextCategory.ButtonExposed.IsInteractable() ? nextCategory.gameObject : equipmentCards.Count > 0 ? equipmentCards[0].gameObject : tabs[(int)CurrentOption].gameObject);
            }
        }

        private void BuildEquipment()
        {
            ClearCards(equipmentCards, equipmentActions);
            equipment.Clear();
            colors.Clear();
            equipmentIndex = 0;
            if (category == null) return;
            if (category == "BodyColor" || category == "EyeColor")
            {
                colors.AddRange(category == "BodyColor" ? ColorLibrary.Instance.GetBodyColors() : ColorLibrary.Instance.GetEyeColors());
                Upgrade item = UpgradeLibrary.Instance.Upgrades.First(entry => entry.name == category);
                equipment.AddRange(colors.Select(_ => item));
            }
            else
            {
                equipment.AddRange(UpgradeLibrary.Instance.Upgrades.Where(item => item.hook == category && model.IsUpgradeCompatible(item)));
                colors.AddRange(equipment.Select(_ => string.Empty));
            }
            for (int i = 0; i < equipment.Count; i++)
            {
                int index = i;
                var card = Instantiate(cardPrefab, equipmentScroll.content);
                UnityAction action = () => InspectEquipment(index);
                card.Controller.ButtonExposed.onClick.AddListener(action);
                equipmentCards.Add(card);
                equipmentActions.Add(action);
                var owned = accountSO.GetAvatarUpgrade(AvatarID, equipment[i].name, colors[i]);
                if (owned != null && owned.equipped && (string.IsNullOrEmpty(colors[i]) || owned.color == colors[i])) equipmentIndex = i;
            }
            int remembered = -1;
            for (int i = 0; i < equipment.Count; i++)
                if (equipment[i].name == inspectedEquipmentID && colors[i] == inspectedEquipmentColor) { remembered = i; break; }
            if (remembered >= 0) equipmentIndex = remembered;
        }

        private void InspectEquipment(int index)
        {
            if (!Interactable || index < 0 || index >= equipment.Count) return;
            equipmentIndex = index;
            inspectedEquipmentID = equipment[index].name;
            inspectedEquipmentColor = colors[index];
            RefreshEquipment();
            RefreshPreview(true);
            ToolBoxUI.RevealCard(equipmentScroll, (RectTransform)equipmentCards[index].transform);
        }

        private void RefreshEquipment()
        {
            equipmentLayoutPending = true;
            Label categoryLabel = category == "BodyColor" ? Label.BodyColor : category == "EyeColor" ? Label.EyeColor : category == "Face" ? Label.Face : category == "Glasses" ? Label.Glasses : category == "Hat" ? Label.Hat : category == "Mustache" ? Label.Mustache : category == "Tie" ? Label.Tie : category == "Health" ? Label.Health : Label.Outfit;
            categoryTitle.text = category == null ? Text(Label.NoOptions) : Text(categoryLabel);
            int categoryIndex = categories.IndexOf(category);
            previousCategory.SetInteractable(categoryIndex > 0);
            nextCategory.SetInteractable(categoryIndex >= 0 && categoryIndex < categories.Count - 1);
            equipmentAction.gameObject.SetActive(equipment.Count > 0);
            equipmentPrice.SetActive(false);
            equipmentNote.text = Text(equipment.Count > 0 ? Label.Preview : Label.NoOptions);
            equipmentNote.gameObject.SetActive(equipment.Count == 0);
            for (int i = 0; i < equipmentCards.Count; i++)
            {
                Upgrade item = equipment[i];
                var owned = accountSO.GetAvatarUpgrade(AvatarID, item.name, colors[i]);
                bool canReveal = accountSO.CanAffordKeys(item.keys);
                bool isEquipped = owned != null && owned.equipped && (string.IsNullOrEmpty(colors[i]) || owned.color == colors[i]);
                bool isColor = !string.IsNullOrEmpty(colors[i]);
                string name = isColor ? Text(Label.Color) + " " + (i + 1) : string.IsNullOrEmpty(item.Name) ? Text(categoryLabel) + (item.name.EndsWith("_None") ? " —" : " " + (i + 1)) : item.Name;
                string cost = owned != null ? null : !canReveal ? item.keys.amount.ToString("N0", localizationSO.Culture) : item.priceNanoCrystal > 0 ? item.priceNanoCrystal.ToString("N0", localizationSO.Culture) : item.price.ToString("N0", localizationSO.Culture) + " mAh";
                equipmentCards[i].Refresh(isColor ? swatchIcon : item.menuPreview ?? checkIcon, canReveal ? name : "???", cost, !canReveal ? keyIcon : item.priceNanoCrystal > 0 ? crystalIcon : energyIcon, owned == null, !canReveal, i == equipmentIndex, isEquipped, isColor ? ColorLibrary.Instance.GetColor(colors[i]) : (Color?)null);
            }
            if (equipment.Count > 0)
            {
                Upgrade item = equipment[equipmentIndex];
                var owned = accountSO.GetAvatarUpgrade(AvatarID, item.name, colors[equipmentIndex]);
                bool equipped = owned != null && owned.equipped && (string.IsNullOrEmpty(colors[equipmentIndex]) || owned.color == colors[equipmentIndex]);
                bool canBuy = accountSO.CanAffordKeys(item.keys);
                equipmentAction.SetText(Text(equipped ? Label.Applied : owned != null ? Label.Apply : canBuy ? Label.Unlock : Label.RequiresKeys));
                equipmentAction.SetInteractable(canBuy && !equipped);
                equipmentPrice.SetActive(owned == null);
                equipmentCost.text = !canBuy ? item.keys.amount.ToString("N0", localizationSO.Culture) : item.priceNanoCrystal > 0 ? item.priceNanoCrystal.ToString("N0", localizationSO.Culture) : item.price.ToString("N0", localizationSO.Culture) + " mAh";
                equipmentCurrency.sprite = !canBuy ? keyIcon : item.priceNanoCrystal > 0 ? crystalIcon : energyIcon;
            }
            RefreshNavigation();
        }

        private void RefreshEquipmentLayout()
        {
            var grid = equipmentScroll.content.GetComponent<GridLayoutGroup>();
            int columns = Mathf.Max(1, Mathf.FloorToInt((equipmentView.rect.width - grid.padding.horizontal + grid.spacing.x) / (grid.cellSize.x + grid.spacing.x)));
            int rows = Mathf.Max(1, Mathf.CeilToInt((float)equipmentCards.Count / columns));
            var scrollRect = (RectTransform)equipmentScroll.transform;
            float contentHeight = grid.padding.vertical + rows * grid.cellSize.y + (rows - 1) * grid.spacing.y + scrollRect.offsetMin.y - scrollRect.offsetMax.y;
            float availableHeight = ((RectTransform)equipmentView.parent).rect.height - equipmentViewMargins.x - equipmentViewMargins.y;
            float inset = Mathf.Max(0f, (availableHeight - contentHeight) * 0.5f);
            equipmentView.offsetMin = new Vector2(equipmentView.offsetMin.x, equipmentViewMargins.y + inset);
            equipmentView.offsetMax = new Vector2(equipmentView.offsetMax.x, -equipmentViewMargins.x - inset);
            LayoutRebuilder.ForceRebuildLayoutImmediate(equipmentScroll.content);
        }

        private void BuildCategories()
        {
            categories.Clear();
            foreach (string hook in new[] { "BodyColor", "EyeColor", "Face", "Glasses", "Hat", "Mustache", "Tie", "Health" })
            {
                Upgrade item = UpgradeLibrary.Instance.Upgrades.FirstOrDefault(entry => entry.name == hook || entry.hook == hook);
                if (item != null && model.IsUpgradeCompatible(item) && (CurrentOption == Option.Modules ? hook == "Health" : hook != "Health")) categories.Add(hook);
            }
            if (!categories.Contains(category)) category = categories.FirstOrDefault();
            BuildEquipment();
        }
        private void RefreshNavigation()
        {
            Selectable activeTab = tabs[(int)CurrentOption].ButtonExposed;
            Selectable selectedCard = equipmentCards.Count > 0 ? equipmentCards[equipmentIndex].Controller.ButtonExposed : activeTab;
            Selectable previous = previousCategory.ButtonExposed.interactable ? previousCategory.ButtonExposed : null;
            Selectable next = nextCategory.ButtonExposed.interactable ? nextCategory.ButtonExposed : null;
            Selectable categoryControl = previous ?? next ?? activeTab;
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = i > 0 ? tabs[i - 1].ButtonExposed : null, selectOnRight = i + 1 < tabs.Length ? tabs[i + 1].ButtonExposed : null, selectOnDown = previous ?? next ?? selectedCard };
            var grid = equipmentScroll.content.GetComponent<GridLayoutGroup>();
            int columns = Mathf.Max(1, Mathf.FloorToInt((equipmentScroll.viewport.rect.width - grid.padding.horizontal + grid.spacing.x) / (grid.cellSize.x + grid.spacing.x)));
            for (int i = 0; i < equipmentCards.Count; i++)
                equipmentCards[i].Controller.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = i % columns > 0 ? equipmentCards[i - 1].Controller.ButtonExposed : categoryControl, selectOnRight = i % columns < columns - 1 && i + 1 < equipmentCards.Count ? equipmentCards[i + 1].Controller.ButtonExposed : null, selectOnUp = i >= columns ? equipmentCards[i - columns].Controller.ButtonExposed : categoryControl, selectOnDown = i + columns < equipmentCards.Count ? equipmentCards[i + columns].Controller.ButtonExposed : equipmentAction.ButtonExposed.interactable ? equipmentAction.ButtonExposed : null };
            previousCategory.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = activeTab, selectOnRight = next, selectOnDown = selectedCard };
            nextCategory.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = activeTab, selectOnLeft = previous, selectOnDown = selectedCard };
            equipmentAction.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = selectedCard, selectOnLeft = categoryControl };
        }
    }
}
