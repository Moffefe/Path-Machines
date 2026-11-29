using System.Linq;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Validates catalog prices and applies each purchase as one account transaction.</summary>
    [DisallowMultipleComponent]
    public class PurchaseController : MonoBehaviour
    {
        [SerializeField] private AccountStateSO accountSO;
        [SerializeField] private PurchaseSO purchaseSO;



        #region Event Handlers
        private void OnPurchaseRequested(PurchaseRequest request)
        {
            if (request.accepted || !accountSO.isReady.Value) return;
            uint price = 0;
            uint nanoPrice = 0;
            DataStore.Keys keys;
            AvatarController avatarPrefab = null;
            if (request.kind == PurchaseKind.Avatar)
            {
                if (!AvatarLibrary.Instance.GetAllAvatarIDs().Contains(request.avatarID) || accountSO.Avatars.Contains(request.avatarID)) return;
                var avatar = AvatarLibrary.Instance.GetAvatar(request.avatarID);
                price = avatar.price;
                nanoPrice = avatar.priceNanoCrystal;
                keys = avatar.keys;
                Destroy(avatar);
                avatarPrefab = PoolController.Instances["MenuPool"].GetPrefab(request.avatarID).GetComponent<AvatarController>();
            }
            else if (request.kind == PurchaseKind.Level)
            {
                if (!LevelLibrary.Instance.GetAllLevelIDs().Contains(request.levelID) || accountSO.Levels.Contains(request.levelID)) return;
                var level = LevelLibrary.Instance.GetLevel(request.levelID);
                keys = level.keys;
                Destroy(level);
            }
            else
            {
                if (!accountSO.Avatars.Contains(request.avatarID) || !UpgradeLibrary.Instance.GetAllUpgradeIDs().Contains(request.upgradeID)) return;
                if (accountSO.GetAvatarUpgrade(request.avatarID, request.upgradeID, request.color) != null) return;
                var upgrade = UpgradeLibrary.Instance.GetUpgrade(request.upgradeID);
                string expectedKind = request.upgradeID == "BodyColor" || request.upgradeID == "EyeColor" ? request.upgradeID : upgrade.hook;
                bool validKind = request.kind.ToString() == expectedKind;
                bool validColor = request.kind == PurchaseKind.BodyColor ? ColorLibrary.Instance.GetBodyColors().Contains(request.color) : request.kind != PurchaseKind.EyeColor || ColorLibrary.Instance.GetEyeColors().Contains(request.color);
                avatarPrefab = PoolController.Instances["MenuPool"].GetPrefab(request.avatarID).GetComponent<AvatarController>();
                bool compatible = avatarPrefab.IsUpgradeCompatible(upgrade);
                price = upgrade.price;
                nanoPrice = upgrade.priceNanoCrystal;
                keys = upgrade.keys;
                Destroy(upgrade);
                if (!compatible || !validKind || !validColor) return;
            }
            if (!accountSO.CanAffordKeys(keys) || (nanoPrice > 0 ? !accountSO.CanAffordNanoCrystal(nanoPrice) : !accountSO.CanAfford(price))) return;
            accountSO.BeginTransaction();
            try
            {
                if (nanoPrice > 0) accountSO.RemoveNanoCrystal(nanoPrice);
                else if (price > 0) accountSO.RemoveMAH(price);
                if (request.kind == PurchaseKind.Avatar)
                    ToolBoxAccount.AddAvatar(accountSO, request.avatarID, avatarPrefab);
                else if (request.kind == PurchaseKind.Level)
                {
                    accountSO.AddLevel(request.levelID);
                    accountSO.AddLevelStats(new DataStore.LevelStats(request.levelID, 0, 0, 0));
                }
                else
                {
                    var upgrade = new DataStore.AvatarUpgrade(request.upgradeID, request.avatarID, request.color);
                    accountSO.AddAvatarUpgrade(upgrade);
                    accountSO.EquipAvatarUpgrade(upgrade);
                }
                request.accepted = true;
            }
            finally { accountSO.EndTransaction(); }
            accountSO.requestSave.Raise();
            purchaseSO.purchased.Raise(request);
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable() => purchaseSO.requestPurchase.OnRaised += OnPurchaseRequested;
        private void OnDisable() => purchaseSO.requestPurchase.OnRaised -= OnPurchaseRequested;
        #endregion
    }
}
