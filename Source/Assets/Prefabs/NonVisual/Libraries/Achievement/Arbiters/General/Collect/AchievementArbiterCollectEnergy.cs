using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class AchievementArbiterCollectEnergy : AchievementArbiterBase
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

        [SerializeField] protected string setID;
        [SerializeField] protected string levelID;
        [SerializeField] protected string avatarID;

        protected string setID_current;
        protected string levelID_current;



        #region Event Handlers
        void GameController_OnMenu(GameFlowSO gc)
        {
            setID_current = "";
            levelID_current = "";
        }
        void GameController_OnLevel(LevelRequest request)
        {
            string setID = request.setID;
            string levelID = request.levelID;
            int? seed = request.Seed;
            setID_current = setID;
            levelID_current = levelID;
        }
        void ItemController_Collect(ItemCollected itemController)
        {
            if (CompareID(setID, setID_current)     &&
                CompareID(levelID, levelID_current) &&
                CompareID(avatarID, accountSO.SelectedAvatar))
            {
                CurrentCount += Mathf.Max(0, itemController.MAH);
            }
        }
        #endregion

        void OnEnable()
        {
            gameFlowSO.menuEntered.OnRaised  += GameController_OnMenu;
            gameFlowSO.levelEntered.OnRaised += GameController_OnLevel;
            runSessionSO.itemCollected.OnRaised += ItemController_Collect;
        }

        void OnDisable()
        {
            gameFlowSO.menuEntered.OnRaised  -= GameController_OnMenu;
            gameFlowSO.levelEntered.OnRaised -= GameController_OnLevel;
            runSessionSO.itemCollected.OnRaised -= ItemController_Collect;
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
            }
            catch
            {
                Debug.LogError($"Incorrect Achievement Arbiter: {name}");
            }
        }
#endif
    }
}
