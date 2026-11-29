using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    /// <summary>
    /// Achievement rewarding the player for unlocking new upgrades for avatars.
    /// </summary>
    public class AchievementArbiterUnlockUpgrade : AchievementArbiterBase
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

        [SerializeField] PurchaseKind upgradeType;



        #region Event Handlers
        void BuyPanel_OnBuy(PurchaseRequest purchase)
        {
            if (purchase.kind != upgradeType)
                return;

            CurrentCount += 1;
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

#if UNITY_EDITOR
        public override void Validate(Transform root, Transform toValidate)
        {
            base.Validate(root, toValidate);

            try
            {
                if (upgradeType != PurchaseKind.BodyColor &&
                    upgradeType != PurchaseKind.Face      &&
                    upgradeType != PurchaseKind.Glasses   &&
                    upgradeType != PurchaseKind.Hat       &&
                    upgradeType != PurchaseKind.Health)
                {
                    throw new Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect Achievement Arbiter: {name}");
            }
        }
#endif
    }
}
