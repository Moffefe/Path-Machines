using System;
using System.Collections.Generic;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Publishes the daily reward schedule and requests handled by the persistent reward controller.</summary>
    [CreateAssetMenu(fileName = "DailyRewards", menuName = "Path Machines/Daily Rewards")]
    public class DailyRewardsSO : ScriptableObject
    {
        public const string LogSave = "CalendarBonusPanel_Save";
        public const string LogPF = "CalendarBonusPanel_PF";
        public SaveData Data { get; internal set; }
        public bool IsNetworkError => !networkTimeSO.IsSynced;

        [SerializeField] private NetworkTimeSO networkTimeSO;
        [SubAsset] public ScriptableEventNoParam showRequested;
        [SubAsset] public ScriptableEventNoParam refreshRequested;
        [SubAsset] public ScriptableEventNoParam claimRequested;
        [SubAsset] public ScriptableEventNoParam changed;
        [SubAsset] public ScriptableEventRewardGrant rewardGranted;

        public void Show() => showRequested.Raise();
        public void RefreshPrize() => refreshRequested.Raise();

        public class SaveData
        {
            // tuple elements:
            //  long - dateTime ticks
            //  prize - type of prize
            //  float - amount of prize
            //  bool - if that day prize was already claimed
            public List<Tuple<long, RewardKind, float, bool>> days;
            public long date_PF;                                                // To ensure that PF will be activated once for a day



            public SaveData(List<Tuple<long, RewardKind, float, bool>> days)
            {
                Default();
                this.days = days;
            }

            public SaveData(string json)
            {
                Default();
                JsonUtility.FromJsonOverwrite(json, this);
            }

            public string ToJson()
            {
                return JsonUtility.ToJson(this);
            }

            public void Default()
            {
                days = new List<Tuple<long, RewardKind, float, bool>>();
                date_PF = 0;
            }

            public bool ContainsDate(DateTime dateToCheck)
            {
                bool result = false;

                foreach (var day in days)
                {
                    var dayUTC = new DateTime(day.item_0);
                    if (DateTime.Compare(dateToCheck.Date, dayUTC.Date) == 0)
                    {
                        result = true;
                        break;
                    }
                }

                return result;
            }
        }
    }
}
