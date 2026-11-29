using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class ChallengeManager : MonoBehaviour
    {
        [Tooltip("Shared NetworkTime contract.")][SerializeField] private NetworkTimeSO networkTimeSO;
        [Tooltip("Shared ChallengeState contract.")][SerializeField] private ChallengeStateSO challengeSO;
        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared AccountState contract.")][SerializeField] private AccountStateSO accountSO;





        public void DrawNewChallenge(Challenge challengeNew = null)
        {
            DestroyArbiter();
            accountSO.RemoveProgressLogs(LogProgress);
            RefreshChallenge(true, challengeNew);
        }



        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] bool requireNetwork;

        string LogProgress { get { return $"ChallengeProgress.{accountSO.SelectedSet}"; } }
        string LogHistory { get { return "ChallengeHistory"; } }



        #region Event Handlers
        void OnMenu(GameFlowSO gc)
        {
            RewardGrant reward = default;
            bool hasReward = challengeSO.Arbiter != null && challengeSO.Arbiter.IsCompleted();
            if (hasReward)
            {
                reward = new RewardGrant { id = challengeSO.Arbiter.Challenge.name, kind = RewardKind.Key, amount = 1 };
                accountSO.BeginTransaction();
                try
                {
                    accountSO.AddKeys(challengeSO.Arbiter.Prize.setID, 1);
                    DestroyArbiter();
                    accountSO.RemoveProgressLogs(LogProgress);
                    accountSO.Validate();
                    RefreshChallenge();
                }
                finally { accountSO.EndTransaction(); }
                accountSO.requestSave.Raise();
            }
            else
                RefreshChallenge();
            if (hasReward) challengeSO.rewardGranted.Raise(reward);
        }
        void OnLevel(LevelRequest request)
        {
            string setID = request.setID;
            string levelID = request.levelID;
            int? seed = request.Seed;
            SerializeChallenge();       // Serialize challenge on eventual level restart
        }
        void OnSet()
        {
            DestroyArbiter();
            RefreshChallenge();
        }
        void OnNetworkTime()
        {
            if (gameFlowSO.WasSaveLoaded && gameFlowSO.ActualState == GameFlowSO.State.Menu)
                RefreshChallenge();
        }
        #endregion

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            challengeSO.Arbiter = null;
            challengeSO.RequireNetwork = requireNetwork;
        }

        private void OnDrawRequested(Challenge challenge) => DrawNewChallenge(challenge);

        void OnEnable()
        {
            accountSO.loaded.OnRaised += OnAccountLoaded;
            challengeSO.drawRequested.OnRaised += OnDrawRequested;
            gameFlowSO.menuEntered.OnRaised    += OnMenu;
            gameFlowSO.levelEntered.OnRaised   += OnLevel;
            accountSO.setChanged.OnRaised            += OnSet;
            networkTimeSO.synced.OnRaised   += OnNetworkTime;
            networkTimeSO.desynced.OnRaised += OnNetworkTime;
        }

        void OnDisable()
        {
            accountSO.loaded.OnRaised -= OnAccountLoaded;
            challengeSO.drawRequested.OnRaised -= OnDrawRequested;
            gameFlowSO.menuEntered.OnRaised    -= OnMenu;
            gameFlowSO.levelEntered.OnRaised   -= OnLevel;
            accountSO.setChanged.OnRaised            -= OnSet;
            networkTimeSO.synced.OnRaised   -= OnNetworkTime;
            networkTimeSO.desynced.OnRaised -= OnNetworkTime;
        }

        private void OnAccountLoaded()
        {
            DestroyArbiter();
            if (gameFlowSO.WasSaveLoaded) RefreshChallenge();
        }

        void DestroyArbiter()
        {
            if (challengeSO.Arbiter != null)
            {
                Destroy(challengeSO.Arbiter.gameObject);
                challengeSO.Arbiter = null;
            }
        }

        void SerializeChallenge()
        {
            if (challengeSO.Arbiter != null)
            {
                var log = accountSO.GetProgressLog(LogProgress);
                if (log != null && new ChallengeStateSO.ChallengeProgress(log.body).challenge != challengeSO.Arbiter.Challenge.name)
                    log = null;

                ChallengeStateSO.ChallengeProgress challengeProgress;
                if (log == null)
                {
                    challengeProgress = new ChallengeStateSO.ChallengeProgress(challengeSO.Arbiter.Challenge.name, networkTimeSO.GetTimeUTC().Ticks, challengeSO.Arbiter.Serialize());
                }
                else
                {
                    challengeProgress = new ChallengeStateSO.ChallengeProgress(log.body);
                    challengeProgress.progress = challengeSO.Arbiter.Serialize();
                }

                accountSO.AddUniqueProgressLog(new ProgressLog(LogProgress, challengeProgress.ToJson()));
                accountSO.requestSave.Raise();
            }
        }

        ChallengeHistory GetChallengeHistory()
        {
            ChallengeHistory result;
            var log = accountSO.GetProgressLog(LogHistory);
            if (log != null)
                result = new ChallengeHistory(10, 0.3f, true, log.body);
            else
                result = new ChallengeHistory(10, 0.3f, true);
            return result;
        }

        /// <summary>
        /// Recreate previous not finished quest,
        /// or create new one
        /// </summary>
        /// <param name="createNew">If set, new challange will be created if previous is done</param>
        /// <param name="challengeNew">Can be used to baypass pooling, and choose concrete challenge</param>
        void RefreshChallenge(bool createNew = true, Challenge challengeNew = null)
        {
            challengeSO.IsNetworkError = !networkTimeSO.IsSynced;

            if (!challengeSO.ChallengePossible)
                DestroyArbiter();

            if (challengeSO.ChallengePossible)
            {
                // Try recreate saved challengeSO.Arbiter
                if (challengeSO.Arbiter == null)
                {
                    var log = accountSO.GetProgressLog(LogProgress);
                    if (log != null)
                    {
                        var challengeProgress = new ChallengeStateSO.ChallengeProgress(log.body);
                        var challenge = ChallengeLibrary.Instance.GetChallenge(challengeProgress.challenge);
                        challengeSO.Arbiter = Instantiate(challenge.arbiter).GetComponent<ArbiterBase>();
                        challengeSO.Arbiter.Init(challenge);
                        challengeSO.Arbiter.Deserialize(challengeProgress.progress);
                    }
                }

                // Check if current challengeSO.Arbiter is not valid
                if (challengeSO.Arbiter != null)
                {
                    bool remove = false;                // This challenge is already completed
                    if (challengeSO.Arbiter.IsCompleted())          //
                        remove = true;                  //

                    if (challengeSO.GetTimeLeft() <= 0)             //  Time is up for this challenge
                        remove = true;                  //

                    if (remove)                                             // Remove challenge completely
                    {                                                       //
                        DestroyArbiter();                                   //
                        accountSO.RemoveProgressLogs(LogProgress);   //
                    }                                                       //
                }

                // Create new challengeSO.Arbiter
                if (challengeSO.Arbiter == null && createNew)
                {
                    var challenges = ChallengeLibrary.Instance.GetAllChallengeIDs()
                                     .Select(element => ChallengeLibrary.Instance.GetChallenge(element))
                                     .ToList();
                    var levelIDs = LevelLibrary.Instance.GetAllLevelIDs(accountSO.SelectedSet)
                                   .Where(element => accountSO.Levels.Contains(element))
                                   .ToList();

                    ChallengeHistory challengeHistory = GetChallengeHistory();

                    float[] weights = new float[challenges.Count];
                    for (int i = 0; i < challenges.Count; ++i)
                    {
                        var weight = 1f;

                        if (challenges[i].compatibleLevels.Count > 0 && !challenges[i].compatibleLevels.Intersect(levelIDs).Any())
                            weight = 0f;
                        
                        if (weight > 0f)
                        {
                            var arbiter = challenges[i].arbiter.GetComponent<ArbiterBase>();        // Using not instantiated GO, this can be dangerous
                            if (!arbiter.IsPossible())
                                weight = 0f;
                        }

                        if (weight > 0f)
                        {
                            if (challenges[i].minKeys > accountSO.Keys)
                                weight = 0f;
                        }

                        weight *= challengeHistory.GetWeightMultiplier(challenges[i].name);
                        weights[i] = weight;
                    }

                    int index = ToolBox.GetRandomWeightedIndex(weights);
                    if (challengeNew != null)
                        index = challenges.FindIndex(element => element.name == challengeNew.name);

                    if (index != -1)
                    {
                        var challenge = challenges[index];
                        challengeSO.Arbiter = Instantiate(challenge.arbiter).GetComponent<ArbiterBase>();
                        challengeSO.Arbiter.Init(challenge);

                        challengeHistory.Append(challenge.name);
                        accountSO.AddUniqueProgressLog(new ProgressLog(LogHistory, challengeHistory.ToJson()));

                        accountSO.AddUniqueProgressLog(new ProgressLog(LevelPickPanel.LogPF_0));
                    }
                }
            }

            SerializeChallenge();
            challengeSO.changed.Raise();
        }

    }
}
