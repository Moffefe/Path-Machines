using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class ToolBoxAccount
    {
        public static void AddAvatar(AccountStateSO accountSO, string avatarID, AvatarController avatarController)
        {
            accountSO.AddAvatar(avatarID);
            accountSO.SelectedAvatar = avatarID;

            void AddUpgrade(string upgradeID, string color)
            {
                if (avatarController.IsUpgradeCompatible(UpgradeLibrary.Instance.GetUpgrade(upgradeID)))
                    accountSO.AddAvatarUpgrade(new DataStore.AvatarUpgrade(upgradeID, avatarID, color));
            }
            AddUpgrade("BodyColor", ColorLibrary.Instance.GetRandomBodyColor());
            AddUpgrade("EyeColor", ColorLibrary.Instance.GetRandomEyeColor());
            if (avatarController.IsUpgradeCompatible(UpgradeLibrary.Instance.GetUpgrade("Face_0")))
                accountSO.AddAvatarUpgrade(new DataStore.AvatarUpgrade(UpgradeLibrary.Instance.GetRandomFaceID(0), avatarID, ColorLibrary.Instance.GetRandomBodyColor()));
            AddUpgrade("Glasses_None", ColorLibrary.Instance.GetRandomBodyColor());
            AddUpgrade("Hat_None", ColorLibrary.Instance.GetRandomBodyColor());
            AddUpgrade("Mustache_None", ColorLibrary.Instance.GetRandomBodyColor());
            AddUpgrade("Tie_None", ColorLibrary.Instance.GetRandomBodyColor());
            accountSO.GetAvatarUpgrades(avatarID).ForEach(element => element.equipped = true);

            accountSO.AddAvatarStats(new DataStore.AvatarStats(avatarID, 0, 0, 0, 0));
        }
    }
}
