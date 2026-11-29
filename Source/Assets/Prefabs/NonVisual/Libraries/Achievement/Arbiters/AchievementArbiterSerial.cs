using System;
using UnityEngine;



namespace CrazePath
{
    /// <summary>
    /// Simple serialization class used in achievement arbiters.
    /// </summary>
    [Serializable]
    public class AchievementArbiterSerial
    {
        public int currentCount;                    // How many times the achievement goal was reached by the player.
        public int rewardCounter;                       // How many times the player was rewarded for achieving goals; it must be less than or equal to currentCount.



        public AchievementArbiterSerial(int currentCount, int rewardCounter)
        {
            Default();
            this.currentCount = currentCount;
            this.rewardCounter = rewardCounter;
        }

        public AchievementArbiterSerial(string json)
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
            return currentCount >= 0 && rewardCounter >= 0;
        }

        public void Default()
        {
            currentCount = 0;
            rewardCounter = 0;
        }
    }
}