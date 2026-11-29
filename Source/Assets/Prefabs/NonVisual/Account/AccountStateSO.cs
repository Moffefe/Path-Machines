using System;
using System.Collections.Generic;
using System.Linq;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Owns the live account model and publishes complete domain changes through SOAP.</summary>
    [CreateAssetMenu(fileName = "AccountState", menuName = "Path Machines/Account State")]
    public class AccountStateSO : ScriptableObject
    {
        [Flags] private enum AccountChange { energyChanged = 1, nanoCrystalChanged = 2, avatarChanged = 4, levelChanged = 8, keysChanged = 16, setChanged = 32, progressChanged = 64 }

        public string Language => Data.language;
        public DataStore Data { get; private set; }

        [SubAsset] public BoolVariable isReady;
        [SubAsset] public ScriptableEventNoParam requestSave;
        [SubAsset] public ScriptableEventAccountLoad requestLoad;
        [SubAsset] public ScriptableEventNoParam requestDelete;
        [SubAsset] public ScriptableEventNoParam loaded;
        [SubAsset] public ScriptableEventNoParam energyChanged;
        [SubAsset] public ScriptableEventNoParam nanoCrystalChanged;
        [SubAsset] public ScriptableEventNoParam avatarChanged;
        [SubAsset] public ScriptableEventNoParam levelChanged;
        [SubAsset] public ScriptableEventNoParam keysChanged;
        [SubAsset] public ScriptableEventNoParam setChanged;
        [SubAsset] public ScriptableEventNoParam progressChanged;

        [NonSerialized] private int transactionDepth;
        [NonSerialized] private AccountChange pendingChanges;



        #region MAH
        public long MAH
        {
            get { return Data.mah; }
        }
        public bool CanAfford(uint price)
        {
            return Data.mah >= price;
        }
        public void AddMAH(long mah)
        {
            Data.mah = Math.Max(Data.mah + mah, 0);
            Notify(AccountChange.energyChanged);
        }
        public void RemoveMAH(long mah)
        {
            Data.mah = Math.Max(Data.mah - mah, 0);
            Notify(AccountChange.energyChanged);
        }
        #endregion

        #region Nano Crystal
        public long NanoCrystal => Data.nanoCrystal;
        public bool CanAffordNanoCrystal(uint price)
        {
            return Data.nanoCrystal >= price;
        }
        public void AddNanoCrystal(long nc)
        {
            Data.nanoCrystal = Math.Max(Data.nanoCrystal + nc, 0);
            Notify(AccountChange.nanoCrystalChanged);
        }
        public void RemoveNanoCrystal(long nc)
        {
            Data.nanoCrystal = Math.Max(Data.nanoCrystal - nc, 0);
            Notify(AccountChange.nanoCrystalChanged);
        }
        #endregion

        #region Avatar
        public List<string> Avatars
        {
            get { return Data.avatars; }
        }
        public void AddAvatar(string avatarID)
        {
            if (Data.avatars.Contains(avatarID))
                return;

            Data.avatars.Add(avatarID);
            Notify(AccountChange.avatarChanged);
        }
        public void RemoveAvatar(string avatarID)
        {
            if (!Data.avatars.Contains(avatarID))
                return;

            Data.avatars.Remove(avatarID);
            Notify(AccountChange.avatarChanged);
        }
        public string SelectedAvatar
        {
            get { return Data.selectedAvatar; }
            set
            {
                Data.selectedAvatar = value;
                Notify(AccountChange.avatarChanged);
            }
        }
        public List<DataStore.AvatarUpgrade> GetAvatarUpgrades(string avatarID)
        {
            return Data.upgrades.Where(element => element.avatarID == avatarID).ToList();
        }
        public List<DataStore.AvatarUpgrade> GetEquippedAvatarUpgrades(string avatarID)
        {
            return GetAvatarUpgrades(avatarID).Where(element => element.equipped).ToList();
        }
        public List<DataStore.AvatarUpgrade> GetSimilarAvatarUpgrades(string avatarID, string ID)
        {
            List<DataStore.AvatarUpgrade> result;
            switch (ID)
            {
                case "BodyColor":
                case "EyeColor":
                    result = GetAvatarUpgrades(avatarID).Where(element => element.ID == ID).ToList();
                    break;
                default:
                    string hook = UpgradeLibrary.Instance.GetUpgrade(ID).hook;
                    result = GetAvatarUpgrades(avatarID).Where(element => UpgradeLibrary.Instance.GetUpgrade(element.ID).hook == hook).ToList();
                    break;
            }
            return result;
        }
        public DataStore.AvatarUpgrade GetAvatarUpgrade(string avatarID, string ID, string color = null)
        {
            DataStore.AvatarUpgrade result = null;
            switch (ID)
            {
                case "BodyColor":
                    {
                        if (color != null)
                        {
                            result = Data.upgrades.Find(element => element.avatarID                              == avatarID &&
                                                                        element.ID                                    == ID       &&
                                                                        element.color.Split(new char[] { '_' }, 2)[0] == color.Split(new char[] { '_' }, 2)[0]);
                        }
                        break;
                    }
                case "EyeColor":
                    {
                        if (color != null)
                        {
                            result = Data.upgrades.Find(element => element.avatarID == avatarID &&
                                                                        element.ID       == ID       &&
                                                                        element.color    == color);
                        }
                        break;
                    }
                default:
                    {
                        result = Data.upgrades.Find(element => element.avatarID == avatarID &&
                                                                    element.ID       == ID);
                        break;
                    }
            }
            return result;
        }
        public void AddAvatarUpgrade(DataStore.AvatarUpgrade upgrade)
        {
            int index = -1;
            var previous = GetAvatarUpgrade(upgrade.avatarID, upgrade.ID, upgrade.color);
            if (previous != null)
                index = Data.upgrades.IndexOf(previous);

            if (index == -1)
                Data.upgrades.Add(upgrade);
            else
                Data.upgrades[index] = upgrade;

            Notify(AccountChange.avatarChanged);
        }
        public void RemoveAvatarUpgrade(string avatarID, string upgradeID)
        {
            int index = Data.upgrades.FindIndex(element => element.avatarID == avatarID && element.ID == upgradeID);
            if (index != -1)
            {
                Data.upgrades.RemoveAt(index);
                Notify(AccountChange.avatarChanged);
            }
        }
        public void EquipAvatarUpgrade(DataStore.AvatarUpgrade upgrade)
        {
            List<DataStore.AvatarUpgrade> similarUpgrades = GetSimilarAvatarUpgrades(upgrade.avatarID, upgrade.ID);
            similarUpgrades.Remove(upgrade);
            upgrade.equipped = true;
            similarUpgrades.ForEach(element => element.equipped = false);
            Notify(AccountChange.avatarChanged);
        }
        public DataStore.AvatarStats GetAvatarStats(string avatarID)
        {
            return Data.avatarStats.Find(element => element.avatarID == avatarID);
        }
        public void AddAvatarStats(DataStore.AvatarStats stats)
        {
            int index = Data.avatarStats.FindIndex(element => element.avatarID == stats.avatarID);
            if (index == -1)
                Data.avatarStats.Add(stats);
            else
                Data.avatarStats[index] = stats;

            Notify(AccountChange.avatarChanged);
        }
        public void RemoveAvatarStats(string avatarID)
        {
            int index = Data.avatarStats.FindIndex(element => element.avatarID == avatarID);
            if (index != -1)
            {
                Data.avatarStats.RemoveAt(index);
                Notify(AccountChange.avatarChanged);
            }
        }
        #endregion

        #region Level
        public List<string> Levels
        {
            get { return Data.levels; }
        }
        public void AddLevel(string levelID)
        {
            if (Data.levels.Contains(levelID))
                return;

            Data.levels.Add(levelID);
            Notify(AccountChange.levelChanged);
        }
        public void RemoveLevel(string levelID)
        {
            if (!Data.levels.Contains(levelID))
                return;

            Data.levels.Remove(levelID);
            Notify(AccountChange.levelChanged);
        }
        public DataStore.LevelStats GetLevelStats(string levelID)
        {
            return Data.levelStats.Find(element => element.levelID == levelID);
        }
        public void AddLevelStats(DataStore.LevelStats stats)
        {
            int index = Data.levelStats.FindIndex(element => element.levelID == stats.levelID);
            if (index == -1)
                Data.levelStats.Add(stats);
            else
                Data.levelStats[index] = stats;

            Notify(AccountChange.levelChanged);
        }
        public void RemoveLevelStats(string levelID)
        {
            int index = Data.levelStats.FindIndex(element => element.levelID == levelID);
            if (index != -1)
            {
                Data.levelStats.RemoveAt(index);
                Notify(AccountChange.levelChanged);
            }
        }
        #endregion

        #region Keys
        public long Keys
        {
            get { return GetKeys(SelectedSet); }
        }

        public long GetKeys(string setID)
        {
            return Data.keys.Find(element => element.setID == setID).amount;
        }

        public bool CanAffordKeys(string setID, long price)
        {
            if (string.IsNullOrEmpty(setID))
                return true;

            return GetKeys(setID) >= price;
        }

        public void AddKeys(string setID, long keys)
        {
            if (string.IsNullOrEmpty(setID))
                return;

            var setKeys = Data.keys.Find(element => element.setID == setID);
            setKeys.amount = Math.Max(setKeys.amount + keys, 0);
            Notify(AccountChange.keysChanged);
        }

        public void RemoveKeys(string setID, long keys)
        {
            if (string.IsNullOrEmpty(setID))
                return;

            var setKeys = Data.keys.Find(element => element.setID == setID);
            setKeys.amount = Math.Max(setKeys.amount - keys, 0);
            Notify(AccountChange.keysChanged);
        }

        public bool CanAffordKeys(DataStore.Keys keys)
        {
            return CanAffordKeys(keys.setID, keys.amount);
        }

        public void AddKeys(DataStore.Keys keys)
        {
            AddKeys(keys.setID, keys.amount);
        }

        public void RemoveKeys(DataStore.Keys keys)
        {
            RemoveKeys(keys.setID, keys.amount);
        }
        #endregion

        #region SelectedSet
        public string SelectedSet
        {
            get { return Data.selectedSet; }
            set
            {
                Data.selectedSet = value;
                Notify(AccountChange.setChanged);
            }
        }
        #endregion

        #region Progress
        public ProgressLog GetProgressLog(string name)
        {
            return Data.progressLogs.FindLast(element => element.name == name);
        }
        public List<ProgressLog> GetProgressLogs(string name)
        {
            return Data.progressLogs.FindAll(element => element.name == name);
        }
        public void AddProgressLog(ProgressLog log)
        {
            Data.progressLogs.Add(log);
            Notify(AccountChange.progressChanged);
        }
        public void AddUniqueProgressLog(ProgressLog log)
        {
            int index = Data.progressLogs.FindIndex(element => element.name == log.name);
            if (index == -1)
                Data.progressLogs.Add(log);
            else
                Data.progressLogs[index] = log;
            Notify(AccountChange.progressChanged);
        }
        public void RemoveProgressLogs(string name)
        {
            Data.progressLogs.RemoveAll(element => element.name == name);
            Notify(AccountChange.progressChanged);
        }
        #endregion

        public void LoadAsync(Action<bool> onCompleted) => requestLoad.Raise(new AccountLoadRequest { onCompleted = onCompleted });

        #region Persistence
        public void Bind(DataStore data)
        {
            Data = data;
            transactionDepth = 0;
            pendingChanges = 0;
            isReady.SetValueWithoutNotify(true);
        }

        public void PublishAll()
        {
            loaded.Raise();
            Notify((AccountChange)127);
        }

        public bool Validate() => Data.Validate();

        public void ResetRuntime()
        {
            Data = null;
            transactionDepth = 0;
            pendingChanges = 0;
            isReady.SetValueWithoutNotify(false);
        }

        internal void BeginTransaction() => ++transactionDepth;

        internal void EndTransaction()
        {
            --transactionDepth;
            if (transactionDepth == 0) Notify(0);
        }
        #endregion

        private void Notify(AccountChange changes)
        {
            pendingChanges |= changes;
            if (transactionDepth != 0) return;
            changes = pendingChanges;
            pendingChanges = 0;
            if ((changes & AccountChange.energyChanged) != 0) energyChanged.Raise();
            if ((changes & AccountChange.nanoCrystalChanged) != 0) nanoCrystalChanged.Raise();
            if ((changes & AccountChange.avatarChanged) != 0) avatarChanged.Raise();
            if ((changes & AccountChange.levelChanged) != 0) levelChanged.Raise();
            if ((changes & AccountChange.keysChanged) != 0) keysChanged.Raise();
            if ((changes & AccountChange.setChanged) != 0) setChanged.Raise();
            if ((changes & AccountChange.progressChanged) != 0) progressChanged.Raise();
        }
    }
}
