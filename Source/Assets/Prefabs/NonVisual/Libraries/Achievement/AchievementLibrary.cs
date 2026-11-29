using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class AchievementLibrary : SingletonPersistent<AchievementLibrary>
    {
        public Achievement GetAchievement(string achievementID)
        {
            var result = Instantiate(achievements.Find(element => element.name == achievementID));
            result.name = achievementID;
            return result;
        }

        public List<string> GetAllAchievementsIDs()
        {
            return achievements.Select(element => element.name).ToList();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] List<Achievement> achievements;

#if UNITY_EDITOR
        public void Sort()
        {
            int CompareAchievementType(Achievement x, Achievement y)
            {
                int GetOrder(Achievement achievement)
                {
                    if (achievement.section == Achievement.Section.General)
                    {

                        if (achievement.name.StartsWith("Distance"))
                            return 0;
                        else if (achievement.name.StartsWith("Jump"))
                            return 1;
                        else if (achievement.name.StartsWith("CollectFruit"))
                            return 2;
                        else if (achievement.name.StartsWith("CollectEnergy"))
                            return 3;
                        else if (achievement.name.StartsWith("Collect"))
                            return 4;
                        else if (achievement.name.StartsWith("Callendar"))
                            return 5;
                        else
                            return 6;
                    }
                    if (achievement.section == Achievement.Section.Level)
                    {
                        if (achievement.name.StartsWith("Run_10k_Garden"))
                            return 0;
                        else if (achievement.name.StartsWith("Run_10k_Basement"))
                            return 1;
                        else if (achievement.name.StartsWith("Run_10k_LivingRoom"))
                            return 2;
                        else if (achievement.name.EndsWith("Garden"))
                            return 3;
                        else if (achievement.name.EndsWith("Basement"))
                            return 4;
                        else if (achievement.name.EndsWith("LivingRoom"))
                            return 5;
                        else
                            return 6;
                    }
                    if (achievement.section == Achievement.Section.Avatar)
                    {
                        if (achievement.name.StartsWith("UnlockAvatar_Any"))
                            return 0;
                        else if (achievement.name.StartsWith("UnlockAvatar_LampRadio"))
                            return 1;
                        else if (achievement.name.StartsWith("UnlockAvatar_Hairgator"))
                            return 2;
                        else if (achievement.name.StartsWith("UnlockAvatar_Fancopter"))
                            return 3;
                        else if (achievement.name.StartsWith("UnlockAvatar_RoundFridge"))
                            return 4;
                        else if (achievement.name.StartsWith("UnlockAvatar_BulbGang"))
                            return 5;
                        else
                            return 6;
                    }
                    else
                    {
                        return 0;
                    }
                }

                return GetOrder(x) - GetOrder(y);
            }

            achievements.Sort((x, y) =>
            {
                int result = CompareAchievementType(x, y);
                if (result == 0)
                    result = string.Compare(x.name, y.name);
                return result;
            });
        }

        public void Validate(Transform root, Transform toValidate)
        {
            List<string> paths = AssetDatabase.FindAssets("t:" + typeof(Achievement).FullName, new[] { "Assets/Prefabs/NonVisual/Libraries/Achievement/Files" })
                                 .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                 .ToList();

            achievements = new();
            foreach (string path in paths)
                achievements.Add(AssetDatabase.LoadAssetAtPath<Achievement>(path));

            foreach (var achievement in achievements)
            {
                try
                {
                    if (!ToolBox.CheckLocalizedString(achievement.DescriptionReference))
                        throw new Exception();

                    var arbiter = achievement.arbiter.GetComponent<AchievementArbiterBase>();
                    if (arbiter == null                             ||
                        arbiter.gameObject.name != achievement.name ||
                        arbiter.GetType().Name != achievement.name)
                    {
                        throw new Exception();
                    }

                    if (arbiter.GetComponentsInChildren<AchievementArbiterBase>(true).Length != 1)
                        throw new Exception();

                    arbiter.Validate(root, toValidate);

                    arbiter.gameObject.transform.localPosition = Vector3.zero;
                    arbiter.gameObject.transform.localRotation = Quaternion.identity;
                    arbiter.gameObject.transform.localScale    = Vector3.one;
                }
                catch
                {
                    Debug.LogError($"Incorrect achievement in library: {achievement.name}");
                }
            }

            Sort();
        }
#endif
    }
}