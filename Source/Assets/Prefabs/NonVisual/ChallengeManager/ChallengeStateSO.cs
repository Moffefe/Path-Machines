using System;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Shares the current challenge, availability and requests without exposing its executor.</summary>
    [CreateAssetMenu(fileName = "ChallengeState", menuName = "Path Machines/Challenge State")]
    public class ChallengeStateSO : ScriptableObject
    {
        public ArbiterBase Arbiter { get; internal set; }
        public bool IsNetworkError { get; internal set; }
        public bool RequireNetwork { get; internal set; }
        public bool ChallengePossible => !IsNetworkError || !RequireNetwork;

        [SerializeField] private AccountStateSO accountSO;
        [SerializeField] private NetworkTimeSO networkTimeSO;
        [SubAsset] public ScriptableEventChallenge drawRequested;
        [SubAsset] public ScriptableEventNoParam changed;
        [SubAsset] public ScriptableEventRewardGrant rewardGranted;

        private string LogProgress => "ChallengeProgress." + accountSO.SelectedSet;
        public void DrawNewChallenge(Challenge challengeNew = null) => drawRequested.Raise(challengeNew);

        public double GetTimeLeft()
        {
            double result = 0;

            if (Arbiter != null)
            {
                var log = accountSO.GetProgressLog(LogProgress);
                if (log != null)
                {
                    var challengeProgress = new ChallengeProgress(log.body);
                    var now               = networkTimeSO.GetTimeUTC();
                    var challengeEnd      = new DateTime(challengeProgress.networkTicks).AddSeconds(Arbiter.Duration);
                    result = (challengeEnd - now).TotalSeconds;
                }
            }

            return result;
        }

        public class ChallengeProgress
        {
            public string challenge;
            public long   networkTicks;
            public string progress;

            public ChallengeProgress(string challenge, long networkTicks, string progress)
            {
                this.challenge    = challenge;
                this.networkTicks = networkTicks;
                this.progress     = progress;
            }

            public ChallengeProgress(string json)
            {
                JsonUtility.FromJsonOverwrite(json, this);
            }

            public string ToJson()
            {
                return JsonUtility.ToJson(this);
            }
        }
    }
}
