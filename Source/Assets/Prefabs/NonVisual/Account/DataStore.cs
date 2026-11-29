using System;
using System.Collections;
using System.Collections.Generic;
using System.Xml;
using System.Xml.Linq;
using UnityEngine;



namespace CrazePath
{
    public class DataStore : ScriptableObject
    {
        [Serializable]
        public class AvatarUpgrade
        {
            public string ID;               // BodyColor, EyeColor...
            public string avatarID;            // Avatar_0, Avatar_1...
            public string color;                   // Black_0, Green_2...
            public bool   equipped;

            public AvatarUpgrade(string ID, string avatarID, string color)
            {
                this.ID       = ID;
                this.avatarID = avatarID;
                this.color    = color;
            }
        }

        [Serializable]
        public class AvatarStats
        {
            public string avatarID;            // Avatar_0, Avatar_1...
            public uint   playCount;               // Ilosc ukonczonych przejazdow
            public double totalDistance;               // Laczny pokonany dystans
            public float  distanceRecord;                  // Najdalszy przejazd
            public uint   jumpCount;                            // Ilosc wykonanych skokow

            public AvatarStats(string avatarID, uint playCount, double totalDistance, float distanceRecord, uint jumpCount)
            {
                this.avatarID       = avatarID;
                this.playCount      = playCount;
                this.totalDistance  = totalDistance;
                this.distanceRecord = distanceRecord;
                this.jumpCount      = jumpCount;
            }
        }

        [Serializable]
        public class LevelStats
        {
            public string levelID;             // LivingRoom...
            public uint   playCount;               // Ilosc ukonczonych przejazdow
            public double totalDistance;               // Laczny pokonany dystans
            public float  distanceRecord;                  // Najdalszy przejazd

            public LevelStats(string levelID, uint playCount, double totalDistance, float distanceRecord)
            {
                this.levelID        = levelID;
                this.playCount      = playCount;
                this.totalDistance  = totalDistance;
                this.distanceRecord = distanceRecord;
            }
        }

        [Serializable]
        public class Keys
        {
            public string setID;
            public long   amount;

            public Keys(string setID, long amount)
            {
                this.setID  = setID;
                this.amount = amount;
            }
        }



        public string version;
        public string language;
        public float  music;
        public float  sfx;
        public bool   shadows;
        public bool   batterySave;
        public bool   perspectiveCamera;

        public long                mah;
        public long                nanoCrystal;
        public List<string>        avatars;
        public string              selectedAvatar;
        public List<AvatarUpgrade> upgrades;
        public List<AvatarStats>   avatarStats;
        public List<string>        levels;
        public List<LevelStats>    levelStats;
        public List<Keys>          keys;
        public string              selectedSet;

        public List<ProgressLog> progressLogs;



        public void Default()
        {
            version = Application.version;
            language = "";
            music             = 1f;
            sfx               = 1f;
            shadows           = QualitySettings.shadows != ShadowQuality.Disable;
            batterySave       = false;
            perspectiveCamera = true;

            mah = 0;
            nanoCrystal = 0;

            string avatarID = "Avatar_0";
            avatars = new List<string>();
            avatars.Add(avatarID);
            selectedAvatar = avatarID;

            upgrades = new List<AvatarUpgrade>();
            upgrades.Add(new AvatarUpgrade(                               "BodyColor", avatarID, ColorLibrary.Instance.GetRandomBodyColor()));
            upgrades.Add(new AvatarUpgrade(                                "EyeColor", avatarID, ColorLibrary.Instance.GetRandomEyeColor()));
            upgrades.Add(new AvatarUpgrade(UpgradeLibrary.Instance.GetRandomFaceID(0), avatarID, ColorLibrary.Instance.GetRandomBodyColor()));
            upgrades.Add(new AvatarUpgrade(                            "Glasses_None", avatarID, ColorLibrary.Instance.GetRandomBodyColor()));
            upgrades.Add(new AvatarUpgrade(                                "Hat_None", avatarID, ColorLibrary.Instance.GetRandomBodyColor()));
            upgrades.Add(new AvatarUpgrade(                                "Tie_None", avatarID, ColorLibrary.Instance.GetRandomBodyColor()));
            upgrades.ForEach(element => element.equipped = true);

            avatarStats = new List<AvatarStats>();
            avatarStats.Add(new AvatarStats(avatarID, 0, 0, 0, 0));

            levels = new List<string>();
            levels.Add("HomeGarden");

            levelStats = new List<LevelStats>();
            levelStats.Add(new LevelStats("HomeGarden", 0, 0, 0));

            keys = new();
            keys.Add(new Keys("Home", 0));

            selectedSet = "Home";

            progressLogs = new List<ProgressLog>();
            progressLogs.Add(new ProgressLog("Birth", ""));
        }

        // Validate and possibly repair save data. If data is not recoverable return false
        public bool Validate()
        {
            bool result = true;

            // mah
            {
                if (mah < 0)
                    mah = 0;
            }

            // nano crystal
            {
                if (nanoCrystal < 0)
                    nanoCrystal = 0;
            }

            // keys & selectedSet
            {
                var setIDs = LevelLibrary.Instance.GetAllSetIDs();
                foreach (var setID in setIDs)
                {
                    if (!keys.Exists(element => element.setID == setID))
                        keys.Add(new Keys(setID, 0));
                }
                keys.RemoveAll(element => !setIDs.Contains(element.setID));

                if (!setIDs.Contains(selectedSet))
                    selectedSet = "Home";
            }

            // avatars & selectedAvatar
            {
                string defaultAvatarID = "Avatar_0";
                if (!avatars.Contains(defaultAvatarID))
                    avatars.Add(defaultAvatarID);
                if (!avatars.Contains(selectedAvatar))
                    selectedAvatar = defaultAvatarID;
            }

            // upgrades
            {
                upgrades.RemoveAll(element => !avatars.Contains(element.avatarID));
            }

            // avatarStats
            {
                foreach (var avatarID in avatars)
                {
                    if (!avatarStats.Exists(element => element.avatarID == avatarID))
                        avatarStats.Add(new AvatarStats(avatarID, 0, 0, 0, 0));
                }
                avatarStats.RemoveAll(element => !avatars.Contains(element.avatarID));
            }

            // levels
            {
                string defaultLevelID = "HomeGarden";
                if (!levels.Contains(defaultLevelID))
                    levels.Add(defaultLevelID);

                var levelIDs = LevelLibrary.Instance.GetAllLevelIDs();
                foreach (var levelID in levelIDs)
                {
                    var level = LevelLibrary.Instance.GetLevel(levelID);
                    var ownedKeys = keys.Find(element => element.setID == level.keys.setID);

                    if (!levels.Contains(levelID))
                    {
                        if (level.keys.amount == 0 || ownedKeys.amount >= level.keys.amount)
                            levels.Add(levelID);
                    }
                    else
                    {
                        if (level.keys.amount > 0 && ownedKeys.amount < level.keys.amount)
                            levels.Remove(levelID);
                    }
                }
            }

            // levelStats
            {
                foreach (var levelID in levels)
                {
                    if(!levelStats.Exists(element => element.levelID == levelID))
                        levelStats.Add(new LevelStats(levelID, 0, 0, 0));
                }
                levelStats.RemoveAll(element => !levels.Contains(element.levelID));
            }

            return result;
        }

        public void SerializeToXml(XmlWriter writer)
        {
            writer.WriteElementString("This", JsonUtility.ToJson(this));
        }

        public void DeserializeFromXml(XElement xElement)
        {
            JsonUtility.FromJsonOverwrite(xElement.Element("This").Value, this);
        }
    }
}
