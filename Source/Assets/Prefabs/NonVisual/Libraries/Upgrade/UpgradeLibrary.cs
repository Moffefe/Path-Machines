using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class UpgradeLibrary : SingletonPersistent<UpgradeLibrary>
    {
        public IReadOnlyList<Upgrade> Upgrades => upgrades;

        public Upgrade GetUpgrade(string upgradeID)
        {
            Upgrade result = Instantiate(upgrades.Find(element => element.name == upgradeID));
            result.name = upgradeID;
            return result;
        }

        public List<string> GetAllUpgradeIDs(string hook = null)
        {
            if (hook != null)
                return upgrades.Where(element => element.hook == hook).Select(element => element.name).ToList();
            else
                return upgrades.Select(element => element.name).ToList();
        }

        public string GetRandomUpgradeID(string hook = null)
        {
            List<string> upgradeIDs = GetAllUpgradeIDs(hook);
            return upgradeIDs[Random.Range(0, upgradeIDs.Count)];
        }

        // offset
        // 0   - neutral
        // 100 - happy
        // 200 - sad
        // 300 - angry
        public string GetRandomFaceID(int offset)
        {
            List<string> upgradeIDs = GetAllUpgradeIDs("Face").Where(element =>
            {
                string[] splits = element.Split(new char[] { '_' }, 2);
                int index = int.Parse(splits[1].Replace("_", "").Replace("Female", ""));
                return index >= offset && index < offset + 100;
            }).ToList();

            return upgradeIDs[Random.Range(0, upgradeIDs.Count)];
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private List<Upgrade> upgrades;



#if UNITY_EDITOR
        public void Sort()
        {
            int CompareBegin(Upgrade x, Upgrade y)
            {
                string beginX = x.name.Split('_')[0].Replace("_", "");
                string beginY = y.name.Split('_')[0].Replace("_", "");
                return string.CompareOrdinal(beginX, beginY);
            }

            int CompareNone(Upgrade x, Upgrade y)
            {
                int GetValue(string name)
                {
                    if (name.EndsWith("_None"))
                        return 0;
                    else
                        return 1;
                }
                return GetValue(x.name) - GetValue(y.name);
            }



            upgrades.Sort((x, y) =>
            {
                int result = CompareBegin(x, y);
                if (result == 0)
                    result = CompareNone(x, y);
                if (result == 0)
                    result = string.CompareOrdinal(x.name, y.name);
                return result;
            });
        }

        public void Validate(Transform root, Transform toValidate)
        {
            List<string> paths = AssetDatabase.FindAssets("", new[] { "Assets/Prefabs/NonVisual/Libraries/Upgrade/Files" })
                                 .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                 .ToList();

            upgrades = new List<Upgrade>();
            foreach (string path in paths)
                upgrades.Add(AssetDatabase.LoadAssetAtPath<Upgrade>(path));
            upgrades.RemoveAll(element => element == null);                     //  Folder paths are included with assets, we must remove them

            foreach (var upgrade in upgrades)
            {
                try
                {
                    if (upgrade.name != "BodyColor" && upgrade.name != "EyeColor")
                    {
                        string path = AssetDatabase.FindAssets("", new[] { "Assets/Prefabs/Visual/Sets/Menu" })
                                     .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                     .Where(element => !element.Contains("/Model/") && !element.Contains("/Separated/"))
                                     .FirstOrDefault(element => element.EndsWith($"{upgrade.name}.prefab"));
                        Transform upgradeTransform = AssetDatabase.LoadAssetAtPath<Transform>(path);
                        if (upgradeTransform == null)
                            Debug.LogError($"Missing spawnable upgrade: {upgrade.name}");
                    }

                    if (!ToolBox.CheckLocalizedString(upgrade.NameReference, true))
                        Debug.LogError($"Missing localized reference for: {upgrade.name}");

                    if (upgrade.price == 0)
                        throw new System.Exception();

                    if (upgrade.hook == "" && upgrade.name != "BodyColor" && upgrade.name != "EyeColor")
                        throw new System.Exception();

                    if (upgrade.name == "BodyColor" ||
                        upgrade.name == "EyeColor"  ||
                        upgrade.hook == "Face"      ||
                        upgrade.hook == "Glasses"   ||
                        upgrade.hook == "Hat"       ||
                        upgrade.hook == "Mustache"  ||
                        upgrade.hook == "Tie")
                    {
                        if (upgrade.extraData.Length != 0)
                            throw new System.Exception();
                    }
                    else if (upgrade.hook == "Health")
                    {
                        if (upgrade.extraData.Length != 1)
                            throw new System.Exception();

                        uint health = uint.Parse(upgrade.extraData[0]);
                        if (health < 1 || health > 3)
                            throw new System.Exception();
                    }
                    else
                    {
                        throw new System.Exception();
                    }
                }
                catch
                {
                    Debug.LogError($"Incorrect upgrade in library: {upgrade.name}");
                }
            }

            Sort();
        }
#endif
    }
}
