using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using SaveData = CrazePath.DailyRewardsSO.SaveData;



namespace CrazePath
{
    /// <summary>Generates, persists and claims daily rewards independently of UI animation lifetime.</summary>
    [DisallowMultipleComponent]
    public class DailyRewardsController : MonoBehaviour
    {
        [SerializeField] private DailyRewardsSO dailyRewardsSO;
        [SerializeField] private NetworkTimeSO networkTimeSO;
        [SerializeField] private AccountStateSO accountSO;



        #region Event Handlers
        private void OnClaimRequested()
        {
            if (!accountSO.isReady.Value || dailyRewardsSO.IsNetworkError) return;
            RefreshPrize();
            var data = dailyRewardsSO.Data;
            var today = networkTimeSO.GetTimeUTC().Date;
            int index = data.days.FindIndex(value => new DateTime(value.item_0).Date == today);
            if (index < 0) return;
            var day = data.days[index];
            if (day.item_3 || day.item_2 <= 0f) return;
            accountSO.BeginTransaction();
            try
            {
                day.item_3 = true;
                data.days[index] = day;
                if (day.item_1 == RewardKind.Energy) accountSO.AddMAH((long)day.item_2);
                else accountSO.AddNanoCrystal((long)day.item_2);
                accountSO.AddUniqueProgressLog(new ProgressLog(DailyRewardsSO.LogSave, data.ToJson()));
            }
            finally { accountSO.EndTransaction(); }
            accountSO.requestSave.Raise();
            dailyRewardsSO.changed.Raise();
            dailyRewardsSO.rewardGranted.Raise(new RewardGrant { id = DailyRewardsSO.LogSave, kind = day.item_1, amount = day.item_2, dateTicks = day.item_0 });
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake() => dailyRewardsSO.Data = null;

        private void OnEnable()
        {
            dailyRewardsSO.refreshRequested.OnRaised += RefreshPrize;
            dailyRewardsSO.claimRequested.OnRaised += OnClaimRequested;
            accountSO.loaded.OnRaised += RefreshPrize;
            networkTimeSO.synced.OnRaised += RefreshPrize;
            networkTimeSO.desynced.OnRaised += OnNetworkChanged;
        }

        private void OnDisable()
        {
            dailyRewardsSO.refreshRequested.OnRaised -= RefreshPrize;
            dailyRewardsSO.claimRequested.OnRaised -= OnClaimRequested;
            accountSO.loaded.OnRaised -= RefreshPrize;
            networkTimeSO.synced.OnRaised -= RefreshPrize;
            networkTimeSO.desynced.OnRaised -= OnNetworkChanged;
        }
        #endregion

        private void OnNetworkChanged() => dailyRewardsSO.changed.Raise();

        private void RefreshPrize()
        {
            if (!accountSO.isReady.Value || dailyRewardsSO.IsNetworkError) return;
            var todayUTC = networkTimeSO.GetTimeUTC();
            var log = accountSO.GetProgressLog(DailyRewardsSO.LogSave);

            // Check if saved data is valid, if not delete it
            if (log != null)
            {
                var sd = new SaveData(log.body);
                var weekValid = sd.ContainsDate(todayUTC);
                if (!weekValid)
                    log = null;
            }

            // Reuse old or create new SaveData
            SaveData saveData = null;
            if (log != null)
            {
                saveData = new SaveData(log.body);
            }
            else
            {
                // Find last Monday's DateTime
                DateTime lastMonday = todayUTC.Date;
                while (lastMonday.DayOfWeek != DayOfWeek.Monday)
                    lastMonday = lastMonday.AddDays(-1);

                var days = new List<Tuple<long, RewardKind, float, bool>>();
                for (int i = 0; i < 7; ++i)
                {
                    var day = lastMonday.AddDays(i);
                    //RewardKind prize = ToolBox.GetRandomEnum<RewardKind>();
                    RewardKind prize = ToolBox.EvaluateChance(0.75f) ? RewardKind.Energy : RewardKind.NanoCrystal;

                    // Find amount
                    float amount = 0;
                    switch (prize)
                    {
                        case RewardKind.Energy:
                            amount = ToolBox.RoundUpToNearest(UnityEngine.Random.Range(1, 1000), 500);
                            break;
                        case RewardKind.NanoCrystal:
                            amount = UnityEngine.Random.Range(1, 3);
                            break;
                    }
                    // For sunday prize is bigger
                    if (day.DayOfWeek == DayOfWeek.Sunday)
                    {
                        switch (prize)
                        {
                            case RewardKind.Energy:
                                amount = ToolBox.RoundUpToNearest(UnityEngine.Random.Range(2000, 3000), 500);
                                break;
                            case RewardKind.NanoCrystal:
                                amount = UnityEngine.Random.Range(3, 5);
                                break;
                        }
                    }

                    days.Add(new Tuple<long, RewardKind, float, bool>() { item_0 = day.Ticks,
                                                                                      item_1 = prize,
                                                                                      item_2 = amount,
                                                                                      item_3 = false });
                }

                saveData = new SaveData(days);
            }

            // Check if PF - Player Focus log should be present
            {
                if (new DateTime(saveData.date_PF).Date < todayUTC.Date)
                    accountSO.AddUniqueProgressLog(new ProgressLog(DailyRewardsSO.LogPF));
                saveData.date_PF = todayUTC.Ticks;
            }

            accountSO.AddUniqueProgressLog(new ProgressLog(DailyRewardsSO.LogSave, saveData.ToJson()));
            dailyRewardsSO.Data = saveData;
            accountSO.requestSave.Raise();
            dailyRewardsSO.changed.Raise();
        }
    }
}
