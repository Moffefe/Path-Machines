using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    /// <summary>
    /// Achievement where the player must slip close to a specific obstacle,
    /// triggering it but without receiving any damage from it.
    /// </summary>
    public class AchievementArbiterDodge : AchievementArbiterBase
    {
        public int CurrentCount { get; protected set; }
        public int RewardCounter { get; protected set; }



        public override bool IsCompleted()
        {
            GetBarFromToForValue(CurrentCount, out bool outOfRange, out Vector2 fromTo, out Vector2 fromToAxisX);
            return outOfRange;
        }

        public override void GetPendingPrize(out RewardKind prize, out float amount)
        {
            var rewards = GetRewards(RewardCounter, CurrentCount);
            prize = RewardKind.NanoCrystal;
            amount = Mathf.Floor(rewards.Sum());
        }

        public override void TakePrize()
        {
            var rewards = GetRewards(RewardCounter, CurrentCount);
            RewardCounter += rewards.Count;
        }

        public override float GetProgressNormalized()
        {
            GetBarFromToForValue(CurrentCount, out bool outOfRange, out Vector2 fromTo, out Vector2 fromToAxisX);
            return Mathf.InverseLerp(fromTo.x, fromTo.y, CurrentCount);
        }

        public override Vector2 GetBarFromTo()
        {
            GetBarFromToForValue(CurrentCount, out bool outOfRange, out Vector2 fromTo, out Vector2 fromToAxisX);
            return fromTo;
        }

        public override string Serialize()
        {
            var serial = new AchievementArbiterSerial(CurrentCount, RewardCounter);
            return serial.ToJson();
        }

        public override void Deserialize(string str)
        {
            var serial = new AchievementArbiterSerial(str);
            if (!serial.Validate())
                serial.Default();

            CurrentCount = serial.currentCount;
            RewardCounter = serial.rewardCounter;
        }

        public override bool IsHidden()
        {
            bool result = false;

            if (!string.IsNullOrEmpty(avatarID))
            {
                var avatar = AvatarLibrary.Instance.GetAvatar(avatarID);
                if (avatar != null)
                {
                    if (!accountSO.CanAffordKeys(avatar.keys))
                        result = true;
                }
            }

            return result;
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Tooltip("Level Set that applies to this achievement.")][SerializeField] protected string setID;
        [Tooltip("Level that applies to this achievement.")][SerializeField] protected string levelID;
        [Tooltip("Avatar that the player must use to complete this achievement.")][SerializeField] protected string avatarID;
        [Tooltip("Obstacles that will be tracked by this achievement.")][SerializeField] protected List<string> obstacleIDs;
        [Tooltip("Enable if the achievement requires dodging a certain minimum amount of obstacles during one run.")][SerializeField] protected bool oneRun;
        [Tooltip("Minimum obstacle count that a player must dodge to progress this achievement.")][SerializeField] protected int oneRunCount;

        protected string setID_current;
        protected string levelID_current;
        protected int oneRunCount_current;
        protected List<Tuple<int, float>> triggers;



        #region Event Handlers
        void GameController_OnMenu(GameFlowSO gc)
        {
            if (oneRun && oneRunCount_current >= oneRunCount)
                CurrentCount += 1;

            setID_current = "";
            levelID_current = "";
            oneRunCount_current = 0;
            triggers = new();
        }
        void GameController_OnLevel(LevelRequest request)
        {
            string setID = request.setID;
            string levelID = request.levelID;
            int? seed = request.Seed;
            if (oneRun && oneRunCount_current >= oneRunCount)
                CurrentCount += 1;

            setID_current = setID;
            levelID_current = levelID;
            oneRunCount_current = 0;
            triggers = new();
        }

        void StaticObstacle_Trigger(StaticObstacle so, int enableID)
        {
            Trigger(so.gameObject, enableID);
        }

        void StaticObstacle_Damage(StaticObstacle so, int enableID)
        {
            Damage(so.gameObject, enableID);
        }

        void WalkingObstacle_Trigger(WalkingObstacle wo, int enableID)
        {
            Trigger(wo.gameObject, enableID);
        }
        void WalkingObstacle_Damage(WalkingObstacle wo, int enableID)
        {
            Damage(wo.gameObject, enableID);
        }

        void SpiderObstacle_Trigger(SpiderObstacle so, int enableID)
        {
            Trigger(so.gameObject, enableID);
        }
        void SpiderObstacle_Damage(SpiderObstacle so, int enableID)
        {
            Damage(so.gameObject, enableID);
        }
        #endregion


        #region MonoBehaviour Events
        protected virtual void OnEnable()
        {
            gameFlowSO.menuEntered.OnRaised   += GameController_OnMenu;
            gameFlowSO.levelEntered.OnRaised  += GameController_OnLevel;
            StaticObstacle.Trigger  += StaticObstacle_Trigger;
            StaticObstacle.Damage   += StaticObstacle_Damage;
            WalkingObstacle.Trigger += WalkingObstacle_Trigger;
            WalkingObstacle.Damage  += WalkingObstacle_Damage;
            SpiderObstacle.Trigger  += SpiderObstacle_Trigger;
            SpiderObstacle.Damage   += SpiderObstacle_Damage;
        }

        protected virtual void OnDisable()
        {
            gameFlowSO.menuEntered.OnRaised   -= GameController_OnMenu;
            gameFlowSO.levelEntered.OnRaised  -= GameController_OnLevel;
            StaticObstacle.Trigger  -= StaticObstacle_Trigger;
            StaticObstacle.Damage   -= StaticObstacle_Damage;
            WalkingObstacle.Trigger -= WalkingObstacle_Trigger;
            WalkingObstacle.Damage  -= WalkingObstacle_Damage;
            SpiderObstacle.Trigger  -= SpiderObstacle_Trigger;
            SpiderObstacle.Damage   -= SpiderObstacle_Damage;
        }

        void Update()
        {
            if (triggers != null && triggers.Count > 0)
            {
                var oldest = triggers[0];
                if (Time.time - oldest.item_1 > 0.5f)
                {
                    triggers.Remove(oldest);

                    if (oneRun)
                        oneRunCount_current += 1;
                    else
                        CurrentCount += 1;
                }
            }
        }
        #endregion

        protected void Trigger(GameObject obstacle, int enableID)
        {
            if (CompareID(setID, setID_current)                      &&
                CompareID(levelID, levelID_current)                  &&
                CompareID(avatarID, accountSO.SelectedAvatar) &&
                obstacleIDs.Count == 0 || obstacleIDs.Contains(obstacle.name) || (obstacle.transform.parent != null && obstacleIDs.Contains(obstacle.transform.parent.name)))
            {
                var trigger = new Tuple<int, float>();
                trigger.item_0 = enableID;
                trigger.item_1 = Time.time;
                triggers.Add(trigger);
            }
        }

        protected void Damage(GameObject obstacle, int enableID)
        {
            triggers.RemoveAll(element => element.item_0 == enableID);
        }

#if UNITY_EDITOR
        public override void Validate(Transform root, Transform toValidate)
        {
            base.Validate(root, toValidate);

            try
            {
                if (!string.IsNullOrEmpty(setID) && !CheckIfExist_Set(setID))
                    throw new Exception();

                if (!string.IsNullOrEmpty(levelID) && !CheckIfExist_Level(levelID))
                    throw new Exception();

                if (!string.IsNullOrEmpty(avatarID) && !CheckIfExist_Avatar(avatarID))
                    throw new Exception();

                if (obstacleIDs.Exists(element => !CheckIfExist_Obstacle(element)))
                    throw new Exception();

                if (oneRun && oneRunCount <= 1)
                    throw new Exception();
            }
            catch
            {
                Debug.LogError($"Incorrect Achievement Arbiter: {name}");
            }
        }
#endif
    }
}
