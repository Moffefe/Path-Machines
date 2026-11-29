using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Confirms catalog purchases with the unlock housing, resource readout and inspected item preview.</summary>
    public class BuyPanel : Singleton<BuyPanel>
    {
        public bool Interactable => isOpen && panelController.Interactable && modal.Interactable;
        public string AvatarID { get; private set; }
        public string LevelID { get; private set; }
        public string UpgradeID { get; private set; }
        public string Color { get; private set; }
        public Action<string> OnResult { get; private set; }
        public PurchaseKind CurrentOption { get; private set; }

        [Header("Shared contracts")]
        [SerializeField] private PurchaseSO purchaseSO;
        [SerializeField] private CameraStateSO cameraSO;
        [SerializeField] private AccountStateSO accountSO;
        [SerializeField] private LocalizationSO localizationSO;
        [Header("Dialog")]
        [SerializeField] private PanelController panelController;
        [SerializeField] private PcbModal modal;
        [SerializeField] private TMP_Text header;
        [SerializeField] private TMP_Text itemName;
        [SerializeField] private TMP_Text costLabel;
        [SerializeField] private TMP_Text price;
        [SerializeField] private TMP_Text balance;
        [SerializeField] private TMP_Text requirements;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text healthValue;
        [SerializeField] private GameObject requirementsGroup;
        [SerializeField] private GameObject healthGroup;
        [SerializeField] private Image priceIcon;
        [SerializeField] private Sprite energyIcon;
        [SerializeField] private Sprite nanoCrystalIcon;
        [SerializeField] private Sprite keyIcon;
        [SerializeField] private ButtonController buy;
        [SerializeField] private ButtonController cancel;
        [Header("Preview")]
        [SerializeField] private RawImage image3D;
        [SerializeField] private Image plinth;
        [Tooltip("Normalized model contact point on the aspect-preserved plinth.")][SerializeField] private Vector2 plinthContactPoint = new Vector2(.5f, .61f);
        [Header("Localization")]
        [SerializeField] private LocalizedString localizedBuyPanelNoNanoCrystals;
        [SerializeField] private LocalizedString localizedBuyPanelNoPower;
        [SerializeField] private LocalizedString localizedBuyPanelNoKey;
        [SerializeField] private LocalizedString localizedBuyPanelAvatar;
        [SerializeField] private LocalizedString localizedBuyPanelColor;
        [SerializeField] private LocalizedString localizedBuyPanelFace;
        [SerializeField] private LocalizedString localizedBuyPanelOutfit;
        [SerializeField] private LocalizedString localizedBuyPanelModule;
        [SerializeField] private LocalizedString localizedUnlock;
        [SerializeField] private LocalizedString localizedUnlockMachine;
        [SerializeField] private LocalizedString localizedUnlockLocation;
        [SerializeField] private LocalizedString localizedUnlockAccessory;
        [SerializeField] private LocalizedString localizedUnlockCost;
        [SerializeField] private LocalizedString localizedRequiredKeys;
        [SerializeField] private LocalizedString localizedOwnedEnergy;
        [SerializeField] private LocalizedString localizedOwnedCrystals;
        [SerializeField] private LocalizedString localizedOwnedKeys;
        [SerializeField] private LocalizedString localizedKeys;
        [SerializeField] private LocalizedString localizedBack;
        [SerializeField] private LocalizedString localizedConfirm;
        [SerializeField] private LocalizedString localizedPurchaseFailed;
        [SerializeField] private LocalizedString localizedOwned;

        private Avatar avatar;
        private Level level;
        private Upgrade upgrade;
        private UI3DRender render;
        private Transform previewModel;
        private bool isOpen;
        private bool isPurchasing;
        private bool purchaseCommitted;
        private bool completed;
        private bool purchaseFailed;
        private bool canPurchase;
        private bool previewPlacementPending;
        private LocalizedString CategoryLabel => CurrentOption == PurchaseKind.Avatar ? localizedBuyPanelAvatar : CurrentOption == PurchaseKind.Health ? localizedBuyPanelModule : CurrentOption == PurchaseKind.BodyColor || CurrentOption == PurchaseKind.EyeColor ? localizedBuyPanelColor : CurrentOption == PurchaseKind.Face ? localizedBuyPanelFace : localizedBuyPanelOutfit;



        #region Event Handlers
        public void OnBuyClick()
        {
            if (!Interactable || !canPurchase || isPurchasing || purchaseCommitted || completed) return;
            isPurchasing = true;
            modal.SetInteractable(false);
            bool accepted = purchaseSO.TryPurchase(CurrentOption, AvatarID, LevelID, UpgradeID, Color);
            isPurchasing = false;
            if (!accepted)
            {
                purchaseFailed = true;
                modal.SetInteractable(true);
                Refresh();
                return;
            }

            purchaseCommitted = true;
            Action<string> callback = OnResult;
            var celebrationOption = CurrentOption == PurchaseKind.Level ? CelebrationPanel.Option.Level : CurrentOption == PurchaseKind.Avatar ? CelebrationPanel.Option.Avatar : CelebrationPanel.Option.Upgrade;
            var reward = new List<object> { CurrentOption == PurchaseKind.Level ? LevelID : AvatarID, new Action(() => callback?.Invoke("Buy")) };
            if (celebrationOption == CelebrationPanel.Option.Upgrade)
            {
                reward.Add(upgrade);
                reward.Add(upgrade.NameReference.IsEmpty ? CategoryLabel : upgrade.NameReference);
            }
            completed = true;
            OnResult = null;
            Show(false, 0f);
            CelebrationPanel.Instance.Show(true, .2f, reward, celebrationOption);
        }

        public void OnCancelClick()
        {
            if (!Interactable || isPurchasing || completed) return;
            Complete();
        }

        private void OnAccountChanged()
        {
            if (!isOpen || isPurchasing || purchaseCommitted) return;
            purchaseFailed = false;
            Refresh();
        }

        private void OnLocaleChanged()
        {
            if (isOpen && localizationSO.isReady.Value) Refresh();
        }

        private void OnViewChanged(CameraStateSO _) { if (isOpen) ReShow(0f); }
        #endregion

        #region MonoBehaviour Methods
        protected override void Awake()
        {
            panelController.SetBackAction(OnCancelClick);
            base.Awake();
        }

        private void OnEnable()
        {
            buy.ButtonExposed.onClick.AddListener(OnBuyClick);
            cancel.ButtonExposed.onClick.AddListener(OnCancelClick);
            cameraSO.screenSizeChanged.OnRaised += OnViewChanged;
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
            accountSO.energyChanged.OnRaised += OnAccountChanged;
            accountSO.nanoCrystalChanged.OnRaised += OnAccountChanged;
            accountSO.keysChanged.OnRaised += OnAccountChanged;
            accountSO.avatarChanged.OnRaised += OnAccountChanged;
            accountSO.levelChanged.OnRaised += OnAccountChanged;
        }

        private void OnDisable()
        {
            buy.ButtonExposed.onClick.RemoveListener(OnBuyClick);
            cancel.ButtonExposed.onClick.RemoveListener(OnCancelClick);
            cameraSO.screenSizeChanged.OnRaised -= OnViewChanged;
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            accountSO.energyChanged.OnRaised -= OnAccountChanged;
            accountSO.nanoCrystalChanged.OnRaised -= OnAccountChanged;
            accountSO.keysChanged.OnRaised -= OnAccountChanged;
            accountSO.avatarChanged.OnRaised -= OnAccountChanged;
            accountSO.levelChanged.OnRaised -= OnAccountChanged;
            isOpen = false;
            Revert();
        }

        private void OnRectTransformDimensionsChange() { if (isOpen) previewPlacementPending = true; }

        private void LateUpdate()
        {
            if (!previewPlacementPending || previewModel == null || render.Model != previewModel) return;
            Canvas.ForceUpdateCanvases();
            render.FitModelOnSurface(image3D, plinth, plinthContactPoint);
            previewPlacementPending = false;
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime, List<object> parameters = null, PurchaseKind? option = null)
        {
            if (toggle)
            {
                Revert();
                AvatarID = LevelID = UpgradeID = Color = null;
                CurrentOption = option.Value;
                switch (CurrentOption)
                {
                    case PurchaseKind.Avatar:
                        AvatarID = (string)parameters[0];
                        OnResult = (Action<string>)parameters[1];
                        break;
                    case PurchaseKind.Level:
                        LevelID = (string)parameters[0];
                        OnResult = (Action<string>)parameters[1];
                        break;
                    default:
                        AvatarID = (string)parameters[0];
                        UpgradeID = (string)parameters[1];
                        Color = (string)parameters[2];
                        OnResult = (Action<string>)parameters[3];
                        break;
                }

                avatar = CurrentOption != PurchaseKind.Level ? AvatarLibrary.Instance.Avatars.First(item => item.name == AvatarID) : null;
                level = CurrentOption == PurchaseKind.Level ? LevelLibrary.Instance.Levels.First(item => item.name == LevelID) : null;
                upgrade = CurrentOption != PurchaseKind.Avatar && CurrentOption != PurchaseKind.Level ? UpgradeLibrary.Instance.Upgrades.First(item => item.name == UpgradeID) : null;
                isOpen = true;
                isPurchasing = purchaseCommitted = completed = purchaseFailed = false;
                panelController.Show(true, 0f);
                Refresh();
                modal.Show(true, fadeTime, canPurchase ? buy.ButtonExposed : cancel.ButtonExposed);
            }
            else
            {
                isOpen = false;
                modal.Show(false, fadeTime);
                panelController.Show(false, fadeTime);
                if (fadeTime <= 0f) Revert();
            }
        }

        public void ReShow(float fadeTime)
        {
            if (!isOpen) return;
            Selectable focus = EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null ? EventSystem.current.currentSelectedGameObject.GetComponent<Selectable>() : null;
            if (focus == null || !focus.transform.IsChildOf(transform) || !focus.IsInteractable()) focus = canPurchase ? buy.ButtonExposed : cancel.ButtonExposed;
            Refresh();
            modal.Show(true, fadeTime, focus);
            if (isPurchasing || purchaseCommitted) modal.SetInteractable(false);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                panelController = GetComponent<PanelController>();
                ToolBox.CheckPanelReferences(transform, panelController, modal, header, itemName, costLabel, price, balance, requirements, status, healthValue, requirementsGroup.transform, healthGroup.transform, priceIcon, buy, cancel, image3D, plinth);
                if (purchaseSO == null || cameraSO == null || accountSO == null || localizationSO == null || energyIcon == null || nanoCrystalIcon == null || keyIcon == null) throw new Exception();
            }
            catch (Exception exception) { Debug.LogError($"Incorrect BuyPanel: {ToolBox.GetChildPath(root, toValidate, true)}. {exception.Message}"); }
        }
#endif
        #endregion

        private void Refresh()
        {
            bool isLevel = CurrentOption == PurchaseKind.Level;
            bool isAvatar = CurrentOption == PurchaseKind.Avatar;
            bool isHealth = CurrentOption == PurchaseKind.Health;
            modal.SetAlternateDecoration(!isLevel);
            DataStore.Keys keys = isLevel ? level.keys : isAvatar ? avatar.keys : upgrade.keys;
            uint energy = isLevel ? 0 : isAvatar ? avatar.price : upgrade.price;
            uint crystals = isLevel ? 0 : isAvatar ? avatar.priceNanoCrystal : upgrade.priceNanoCrystal;
            var culture = localizationSO.Culture;
            bool usesCrystals = crystals > 0;
            bool isOwned = isLevel ? accountSO.Levels.Contains(LevelID) : isAvatar ? accountSO.Avatars.Contains(AvatarID) : accountSO.GetAvatarUpgrade(AvatarID, UpgradeID, Color) != null;
            bool hasKeys = accountSO.CanAffordKeys(keys);
            bool hasFunds = usesCrystals ? accountSO.CanAffordNanoCrystal(crystals) : accountSO.CanAfford(energy);
            canPurchase = !isPurchasing && !purchaseCommitted && !isOwned && hasKeys && hasFunds;

            LocalizedString category = CategoryLabel;
            header.text = (isAvatar ? localizedUnlockMachine : isLevel ? localizedUnlockLocation : localizedUnlockAccessory).GetLocalizedString().ToUpper(culture);
            itemName.text = (isLevel ? level.Name : isAvatar ? avatar.Name : !string.IsNullOrEmpty(upgrade.Name) ? upgrade.Name : category.GetLocalizedString()).ToUpper(culture);
            costLabel.text = (isLevel ? localizedRequiredKeys : localizedUnlockCost).GetLocalizedString().ToUpper(culture);
            price.text = isLevel ? keys.amount.ToString("N0", culture) : usesCrystals ? crystals.ToString("N0", culture) : energy.ToString("N0", culture) + " mAh";
            priceIcon.sprite = isLevel ? keyIcon : usesCrystals ? nanoCrystalIcon : energyIcon;
            long ownedAmount = isLevel ? accountSO.GetKeys(string.IsNullOrEmpty(keys.setID) ? level.set : keys.setID) : usesCrystals ? accountSO.NanoCrystal : accountSO.MAH;
            balance.text = (isLevel ? localizedOwnedKeys : usesCrystals ? localizedOwnedCrystals : localizedOwnedEnergy).GetLocalizedString(new { amount = ownedAmount.ToString("N0", culture) });
            requirementsGroup.SetActive(!isLevel && keys.amount > 0);
            string currentKeys = keys.amount > 0 ? accountSO.GetKeys(keys.setID).ToString("N0", culture) : string.Empty;
            string requiredKeys = keys.amount.ToString("N0", culture);
            requirements.text = keys.amount > 0 ? localizedKeys.GetLocalizedString(new { current = currentKeys, required = requiredKeys }) : string.Empty;
            healthGroup.SetActive(isHealth);
            if (isHealth)
            {
                Upgrade equippedHealth = accountSO.GetEquippedAvatarUpgrades(AvatarID).Select(entry => UpgradeLibrary.Instance.Upgrades.First(item => item.name == entry.ID)).FirstOrDefault(item => item.hook == "Health");
                uint currentHealth = avatar.health + (equippedHealth != null ? uint.Parse(equippedHealth.extraData[0]) : 0);
                uint targetHealth = avatar.health + uint.Parse(upgrade.extraData[0]);
                healthValue.text = currentHealth.ToString("N0", culture) + " → " + targetHealth.ToString("N0", culture);
            }

            status.text = isOwned ? localizedOwned.GetLocalizedString() : !hasKeys ? localizedBuyPanelNoKey.GetLocalizedString() : !hasFunds ? (usesCrystals ? localizedBuyPanelNoNanoCrystals : localizedBuyPanelNoPower).GetLocalizedString() : purchaseFailed ? localizedPurchaseFailed.GetLocalizedString() : string.Empty;
            status.gameObject.SetActive(!string.IsNullOrEmpty(status.text));
            buy.SetText(localizedUnlock.GetLocalizedString());
            buy.SetInteractable(canPurchase);
            cancel.SetText(localizedBack.GetLocalizedString());
            cancel.SetInteractable(!isPurchasing);
            buy.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = cancel.ButtonExposed, selectOnRight = cancel.ButtonExposed, selectOnDown = cancel.ButtonExposed };
            cancel.ButtonExposed.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = canPurchase ? buy.ButtonExposed : null, selectOnRight = canPurchase ? buy.ButtonExposed : null, selectOnUp = canPurchase ? buy.ButtonExposed : null };
            modal.SetSubmitHint(localizedConfirm);
            modal.SetCancelHint(localizedBack);
            if (!canPurchase && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == buy.gameObject) EventSystem.current.SetSelectedGameObject(cancel.gameObject);
            RefreshPreview();
        }

        private void RefreshPreview()
        {
            render = UI3DRender.Instances["UI3DRender_0"];
            if (previewModel == null || render.Model != previewModel)
            {
                bool isLevel = CurrentOption == PurchaseKind.Level;
                bool showAvatar = CurrentOption == PurchaseKind.Avatar || (!isLevel && (upgrade.menuPreview == null || upgrade.hook == "Face"));
                SpawnLink spawn = PoolController.Instances["MenuPool"].Spawn(isLevel ? level.miniature : showAvatar ? AvatarID : UpgradeID);
                previewModel = spawn.S.transform;
                if (showAvatar)
                {
                    var equipment = accountSO.GetEquippedAvatarUpgrades(AvatarID).ToList();
                    if (upgrade != null)
                    {
                        equipment.RemoveAll(entry => entry.ID == upgrade.name || !string.IsNullOrEmpty(upgrade.hook) && UpgradeLibrary.Instance.Upgrades.First(item => item.name == entry.ID).hook == upgrade.hook);
                        equipment.Add(new DataStore.AvatarUpgrade(upgrade.name, AvatarID, Color));
                    }
                    spawn.S.GetComponent<AvatarController>().Begin(equipment);
                }
                render.SetModel(spawn, showAvatar ? 2 : 1, showAvatar ? avatar.positionCorrection : Vector3.zero);
                render.Rotate(false);
                render.SetViewRotation(!showAvatar && !isLevel ? 200f : 160f, 13f);
                image3D.texture = render.RenderTexture;
            }
            image3D.color = UnityEngine.Color.white;
            previewPlacementPending = true;
        }

        private void Complete()
        {
            if (!isOpen || completed) return;
            completed = true;
            Action<string> callback = OnResult;
            string result = purchaseCommitted ? "Buy" : "Back";
            OnResult = null;
            Show(false, 0f);
            callback?.Invoke(result);
        }

        private void Revert()
        {
            if (render != null && previewModel != null && render.Model == previewModel) render.UnsetModel();
            previewModel = null;
            previewPlacementPending = false;
            image3D.texture = null;
            image3D.color = UnityEngine.Color.white;
        }

    }
}
