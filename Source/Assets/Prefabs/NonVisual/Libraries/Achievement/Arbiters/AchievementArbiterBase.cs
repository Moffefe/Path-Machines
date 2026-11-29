using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class AchievementArbiterBase : MonoBehaviour
    {

        public Achievement Achievement { get; protected set; }



        /// <summary>
        /// True if all achievement steps are completed
        /// This will trigger the display of a golden cup in the UI.
        /// </summary>
        /// <returns></returns>
        public virtual bool IsCompleted()
        {
            return false;
        }

        /// <summary>
        /// This will trigger display of prize available to claim in UI
        /// </summary>
        /// <param name="prize"></param>
        /// <param name="amount"></param>
        public virtual void GetPendingPrize(out RewardKind prize, out float amount)
        {
            prize = RewardKind.Energy;
            amount = 0f;
        }

        /// <summary>
        /// Called when prize was taken in UI
        /// </summary>
        /// <param name="prize"></param>
        /// <param name="amount"></param>
        public virtual void TakePrize()
        {
            
        }

        /// <summary>
        /// This controls the fill amount of the bar in the UI.
        /// </summary>
        /// <returns></returns>
        public virtual float GetProgressNormalized()
        {
            return 0f;
        }

        /// <summary>
        /// This is used for UI bar showing value range like 10.....20
        /// </summary>
        /// <returns></returns>
        public virtual Vector2 GetBarFromTo()
        {
            return new Vector2(0f, 1f);
        }

        public virtual void Init(Achievement achievement)
        {
            Achievement = achievement;
        }

        public virtual string Serialize()
        {
            return "";
        }

        public virtual void Deserialize(string str)
        {

        }

        public virtual string GetCompleteDescription()
        {
            return Achievement.Description;
        }

        /// <summary>
        /// Some achievements can show ??? in UI if the player does not have enough keys.
        /// </summary>
        /// <returns></returns>
        public virtual bool IsHidden()
        {
            return false;
        }

#if UNITY_EDITOR
        public virtual void Validate(Transform root, Transform toValidate)
        {
            try
            {
                // Both curves must be defined at least in <0, 1> range
                // reward curve must contain all difficulty curve X values
                if (difficultyCurve.length < 2              ||
                    difficultyCurve.keys.First().time != 0f ||
                    difficultyCurve.keys.Last().time < 1f   ||
                    rewardCurve.length < 2                  ||
                    rewardCurve.keys.First().time != 0f     ||
                    rewardCurve.keys.Last().time != difficultyCurve.keys.Last().time)
                {
                    throw new Exception();
                }

                // The first key in both curves (t == 0) must have a value of 0.
                if (difficultyCurve.keys.First().value != 0f || rewardCurve.keys.First().value != 0f)
                    throw new Exception();

                // All keys except the first one must be above 0.
                if (difficultyCurve.keys.Any(element => element.time > 0f && element.value <= 0f) ||
                    rewardCurve.keys.Any(element => element.time > 0f && element.value <= 0f))
                {
                    throw new Exception();
                }

                // All keys in both curves must have time and values set up as integer values
                // For better clarity.
                bool IsInteger(float value)
                {
                    return Mathf.Approximately(value, Mathf.Round(value));
                }
                if (difficultyCurve.keys.Any(element => !IsInteger(element.time))  ||
                    difficultyCurve.keys.Any(element => !IsInteger(element.value)) ||
                    rewardCurve.keys.Any(element => !IsInteger(element.time))      ||
                    rewardCurve.keys.Any(element => !IsInteger(element.value)))
                {
                    throw new Exception();
                }

                // Check if following keys have increasing values
                // Difficulty must increase over time
                // Prize must increase or remain constant; it cannot decrease
                var previousDifficulty = -1f;
                var previousReward = -1f;
                for (int t = 0; t <= difficultyCurve.keys.Last().time; ++t)
                {
                    var currentDifficulty = difficultyCurve.Evaluate(t);
                    var currentReward = rewardCurve.Evaluate(t);

                    if (previousDifficulty >= currentDifficulty || previousReward > currentReward)
                        throw new Exception();

                    previousDifficulty = currentDifficulty;
                    previousReward = currentReward;
                }
            }
            catch
            {
                Debug.LogError($"Incorrect Achievement Arbiter: {name}");
            }
        }
#endif

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        [Tooltip("Shared Purchase contract.")][SerializeField] protected PurchaseSO purchaseSO;
        [Tooltip("Shared DailyRewards contract.")][SerializeField] protected DailyRewardsSO dailyRewardsSO;
        [Tooltip("Shared AchievementState contract.")][SerializeField] protected AchievementStateSO achievementSO;
        [Tooltip("Shared RunSession contract.")][SerializeField] protected RunSessionSO runSessionSO;
        [Tooltip("Shared GameFlow contract.")][SerializeField] protected GameFlowSO gameFlowSO;
        [Tooltip("Shared AccountState contract.")][SerializeField] protected AccountStateSO accountSO;
        [SerializeField] protected AnimationCurve difficultyCurve;
        [SerializeField] protected AnimationCurve rewardCurve;



        /// <summary>
        /// Returns two values (from, to) that contain the given value.
        /// If the given value is outside the curve, it sets the flag.
        /// It returns X axis (time) range for that values
        /// </summary>
        protected void GetBarFromToForValue(float difficultyCurveValue, out bool outOfRange, out Vector2 fromTo, out Vector2 fromToAxisX)
        {
            outOfRange = false;
            fromTo = Vector2.zero;
            fromToAxisX = Vector2.zero;

            if (difficultyCurveValue >= difficultyCurve.keys.Last().value)
            {
                outOfRange = true;

                var lastX = difficultyCurve.keys.Last().time;
                lastX = Mathf.Floor(lastX);
                fromTo = new Vector2(difficultyCurve.Evaluate(lastX - 1), difficultyCurve.Evaluate(lastX));
                fromToAxisX = new Vector2(lastX - 1, lastX);
            }
            else
            {
                for (int i = 1; i <= difficultyCurve.keys.Last().time; ++i)
                {
                    float from = difficultyCurve.Evaluate(i - 1);
                    float to = difficultyCurve.Evaluate(i);
                    if (difficultyCurveValue >= from && difficultyCurveValue < to)
                    {
                        fromTo = new Vector2 (from, to);
                        fromToAxisX = new Vector2(i - 1, i);
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// It can be used to determine the amount of prize the player can take for now.
        /// </summary>
        protected List<float> GetRewards(int previousRewardCounter, float difficultyCurveValue)
        {
            var result = new List<float>();

            GetBarFromToForValue(difficultyCurveValue, out bool outOfRange, out Vector2 fromTo, out Vector2 fromToAxisX);
            var from = fromToAxisX.x;
            if (outOfRange)
                from = fromToAxisX.y;

            for (int i = 1; i <= rewardCurve.keys.Last().time; ++i)
            {
                if (from >= i && previousRewardCounter < i)
                    result.Add(rewardCurve.Evaluate(i));
            }

            return result;
        }

        protected bool CompareID(string required, string toCheck)
        {
            return string.IsNullOrEmpty(required) || required == toCheck;
        }

        /// <summary>
        /// Used by child classes when they need to serialize data,
        /// not during level/menu transition, but at a specific time in the menu.
        /// </summary>
        protected void SerializeNeed()
        {
            achievementSO.saveRequested.Raise();
        }

#if UNITY_EDITOR
        protected bool CheckIfExist_Set(string setID)
        {
            List<string> paths = AssetDatabase.FindAssets("", new[] { "Assets/Prefabs/NonVisual/Libraries/Level/Files" })
                                              .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                              .ToList();

            var levels = new List<Level>();
            foreach (string path in paths)
                levels.Add(AssetDatabase.LoadAssetAtPath<Level>(path));

            return levels.Exists(element => element.set == setID);
        }

        protected bool CheckIfExist_Level(string levelID)
        {
            List<string> paths = AssetDatabase.FindAssets("", new[] { "Assets/Prefabs/NonVisual/Libraries/Level/Files" })
                                              .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                              .ToList();

            var levels = new List<Level>();
            foreach (string path in paths)
                levels.Add(AssetDatabase.LoadAssetAtPath<Level>(path));

            return levels.Exists(element => element.name == levelID);
        }

        protected bool CheckIfExist_Avatar(string avatarID)
        {
            List<string> paths = AssetDatabase.FindAssets("", new[] { "Assets/Prefabs/NonVisual/Libraries/Avatar/Files" })
                                              .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                              .ToList();

            var avatars = new List<Avatar>();
            foreach (string path in paths)
                avatars.Add(AssetDatabase.LoadAssetAtPath<Avatar>(path));

            return avatars.Exists(element => element.name == avatarID);
        }

        protected bool CheckIfExist_Item(string itemID)
        {
            List<string> paths = AssetDatabase.FindAssets("", new[] { "Assets/Prefabs/Visual/Sets/Menu/Items" })
                                              .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                              .ToList();

            var items = new List<ItemController>();
            foreach (string path in paths)
                items.Add(AssetDatabase.LoadAssetAtPath<ItemController>(path));
            items.RemoveAll(element => element == null);

            return items.Exists(element => element.name == itemID);
        }

        protected bool CheckIfExist_Obstacle(string obstacleID)
        {
            List<string> paths = AssetDatabase.FindAssets("", new[] { "Assets/Prefabs/Visual/Sets" })
                                              .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                              .ToList();

            var obstacles = new List<GameObject>();
            foreach (string path in paths)
            {
                var fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                if (fileName != obstacleID) continue;

                var obstacle = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (obstacle == null) continue;

                if (obstacle.GetComponentInChildren<WalkingObstacle>() != null ||
                    obstacle.GetComponentInChildren<StaticObstacle>() != null  ||
                    obstacle.GetComponentInChildren<SpiderObstacle>() != null)
                {
                    obstacles.Add(obstacle);
                    continue;
                }
            }
            obstacles.RemoveAll(element => element == null);

            return obstacles.Exists(element => element.name == obstacleID);
        }

        protected bool CheckIfExist_Upgrade(string upgradeID)
        {
            List<string> paths = AssetDatabase.FindAssets("", new[] { "Assets/Prefabs/Visual/Sets/Menu/Upgrades" })
                                              .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                              .ToList();

            var upgrades = new List<GameObject>();
            foreach (string path in paths)
            {
                var fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                if (fileName != upgradeID) continue;

                var upgrade = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (upgrade == null) continue;

                upgrades.Add(upgrade);
            }
            upgrades.RemoveAll(element => element == null);

            return upgrades.Exists(element => element.name == upgradeID);
        }
#endif
    }
}
