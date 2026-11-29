using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    /// <summary>
    /// Achievement rewarding the player for purchasing X upgrades for one avatar (hats, glasses, or power modules)
    /// </summary>
    public class AchievementArbiterUpgradeAvatar : AchievementArbiterBase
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

        [Tooltip("The number of unlocked upgrades that trigger the reward.")][SerializeField] protected int upgradeCount;



        #region Event Handlers
        void BuyPanel_OnBuy(PurchaseRequest purchase)
        {
            if (purchase.kind != PurchaseKind.Glasses &&
                purchase.kind != PurchaseKind.Hat     &&
                purchase.kind != PurchaseKind.Health)
            {
                return;
            }

            var ownedUpgrades = accountSO.GetAvatarUpgrades(purchase.avatarID);
            var glassesCount = 0;
            var hatCount = 0;
            var powerModuleCount = 0;
            foreach (var upgrade in ownedUpgrades)
            {
                var upgradeFromLibrary = UpgradeLibrary.Instance.GetUpgrade(upgrade.ID);
                switch (upgradeFromLibrary.hook)
                {
                    case "Glasses":
                        glassesCount++;
                        break;
                    case "Hat":
                        hatCount++;
                        break;
                    case "Health":
                        powerModuleCount++;
                        break;
                }
            }

            // Glasses and hats must be decreased because every avatar gets default (_None) glasses and hats.
            glassesCount = Mathf.Max(0, glassesCount - 1);
            hatCount = Mathf.Max(0, hatCount - 1);

            var sum = glassesCount + hatCount + powerModuleCount;
            if (sum == upgradeCount)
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
                if (upgradeCount < 5)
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
