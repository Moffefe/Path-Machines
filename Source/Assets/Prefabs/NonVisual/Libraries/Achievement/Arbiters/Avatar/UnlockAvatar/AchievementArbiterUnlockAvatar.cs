using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    /// <summary>
    /// Achievement rewarding the player for unlocking new avatars.
    /// </summary>
    public class AchievementArbiterUnlockAvatar : AchievementArbiterBase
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


        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Tooltip("If empty, then all avatar count. Otherwise, the achievement is completed if one or multiple speccific avatars are unlocked.")][SerializeField] protected List<string> avatarIDs;



        #region Event Handlers
        void BuyPanel_OnBuy(PurchaseRequest purchase)
        {
            if (purchase.kind != PurchaseKind.Avatar)
                return;

            CountAvatarBuy(purchase.avatarID);
        }

        #endregion

        protected virtual void OnEnable()
        {
            purchaseSO.purchased.OnRaised += BuyPanel_OnBuy;
        }

        protected virtual void OnDisable()
        {
            purchaseSO.purchased.OnRaised -= BuyPanel_OnBuy;
        }

        void CountAvatarBuy(string avatarID)
        {
            if (avatarIDs.Count > 0)
            {
                if (!avatarIDs.Contains(avatarID))
                    return;

                var ownedAwatars = accountSO.Avatars;

                foreach (var id in avatarIDs)
                {
                    if (!ownedAwatars.Contains(avatarID))
                        return;
                }
            }

            CurrentCount += 1;
        }

#if UNITY_EDITOR
        public override void Validate(Transform root, Transform toValidate)
        {
            base.Validate(root, toValidate);

            try
            {
                if (avatarIDs.Exists(element => !CheckIfExist_Avatar(element)))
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
