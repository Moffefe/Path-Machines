using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class AchievementArbiterDistance : AchievementArbiterBase
    {
        public float CurrentDistance { get; protected set; }
        public int RewardCounter { get; protected set; }



        public override bool IsCompleted()
        {
            GetBarFromToForValue(CurrentDistance, out bool outOfRange, out Vector2 fromTo, out Vector2 fromToAxisX);
            return outOfRange;
        }

        public override void GetPendingPrize(out RewardKind prize, out float amount)
        {
            var rewards = GetRewards(RewardCounter, CurrentDistance);
            prize = RewardKind.NanoCrystal;
            amount = Mathf.Floor(rewards.Sum());
        }

        public override void TakePrize()
        {
            var rewards = GetRewards(RewardCounter, CurrentDistance);
            RewardCounter += rewards.Count;
        }

        public override float GetProgressNormalized()
        {
            GetBarFromToForValue(CurrentDistance, out bool outOfRange, out Vector2 fromTo, out Vector2 fromToAxisX);
            return Mathf.InverseLerp(fromTo.x, fromTo.y, CurrentDistance);
        }

        public override Vector2 GetBarFromTo()
        {
            GetBarFromToForValue(CurrentDistance, out bool outOfRange, out Vector2 fromTo, out Vector2 fromToAxisX);
            return fromTo;
        }

        public override string Serialize()
        {
            var serial = new Serial(CurrentDistance, RewardCounter);
            return serial.ToJson();
        }

        public override void Deserialize(string str)
        {
            var serial = new Serial(str);
            if (!serial.Validate())
                serial.Default();

            CurrentDistance = serial.currentDistance;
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

        [Serializable]
        protected class Serial
        {
            public float currentDistance;
            public int rewardCounter;

            public Serial(float currentDistance, int rewardCounter)
            {
                Default();
                this.currentDistance = currentDistance;
                this.rewardCounter = rewardCounter;
            }

            public Serial(string json)
            {
                Default();
                JsonUtility.FromJsonOverwrite(json, this);
            }

            public string ToJson()
            {
                return JsonUtility.ToJson(this);
            }

            public bool Validate()
            {
                return currentDistance >= 0f && rewardCounter >= 0;
            }

            public void Default()
            {
                currentDistance = 0f;
                rewardCounter = 0;
            }
        }



        [SerializeField] protected string setID;
        [SerializeField] protected string levelID;
        [SerializeField] protected string avatarID;




        #region Event Handlers


        private void OnRunFinalizing()
        {
            if (CompareID(setID, runSessionSO.Context.setID) &&
                CompareID(levelID, runSessionSO.Context.levelID) &&
                CompareID(avatarID, runSessionSO.AvatarID))
            {
                CurrentDistance += runSessionSO.Distance;
            }
        }
        #endregion

        protected virtual void OnEnable()
        {
            runSessionSO.finalizing.OnRaised += OnRunFinalizing;
        }

        protected virtual void OnDisable()
        {
            runSessionSO.finalizing.OnRaised -= OnRunFinalizing;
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
