using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using UnityEngine;



namespace CrazePath
{
    public class AchievementManager : MonoBehaviour
    {
        public class AchievementProgress
        {
            public string id;
            public string progress;

            public AchievementProgress(string id, string progress)
            {
                Default();
                this.id = id;
                this.progress = progress;
            }

            public AchievementProgress(string json)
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
                id = string.Empty;
                progress = string.Empty;
            }
        }

        public class SaveData
        {
            public List<string> collection;

            public SaveData(List<string> collection)
            {
                Default();
                this.collection = collection;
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
                collection = new();
            }
        }



        public static string LogSave { get { return "AchievementManager_Save"; } }









        ///////////////////////////////////////////////////////////////////////////////private////////////////

        #region Event Handlers
        void GameController_OnMenu(GameFlowSO gc)
        {
            if (achievementSO.Arbiters == null)
                CreateArbiters();

            SerializeArbiters();
            RefreshPlayerFocus();
        }
        void GameController_OnLevel(LevelRequest request)
        {
            string setID = request.setID;
            string levelID = request.levelID;
            int? seed = request.Seed;
            SerializeArbiters();       // Serialize on eventual level restart
        }
        void Account_OnSet()
        {
            SerializeArbiters();
        }



        [Tooltip("Shared AchievementState contract.")][SerializeField] private AchievementStateSO achievementSO;
        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared AccountState contract.")][SerializeField] private AccountStateSO accountSO;
        private void AchievementArbiterBase_OnSerializeNeed()
        {
            SerializeArbiters();
        }
        #endregion

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            achievementSO.Arbiters = null;
        }

        private void OnClaimRequested(string id)
        {
            if (!accountSO.isReady.Value || achievementSO.Arbiters == null) return;
            var arbiter = achievementSO.GetAchievementArbiter(id);
            if (arbiter == null) return;
            arbiter.GetPendingPrize(out RewardKind kind, out float amount);
            if (amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)) return;
            accountSO.BeginTransaction();
            try
            {
                if (kind == RewardKind.Energy) accountSO.AddMAH((long)amount);
                else if (kind == RewardKind.NanoCrystal) accountSO.AddNanoCrystal((long)amount);
                else return;
                arbiter.TakePrize();
            }
            finally { accountSO.EndTransaction(); }
            SerializeArbiters();
            RefreshPlayerFocus();
            achievementSO.changed.Raise();
            achievementSO.rewardGranted.Raise(new RewardGrant { id = id, kind = kind, amount = amount });
        }

        void OnEnable()
        {
            accountSO.loaded.OnRaised += OnAccountLoaded;
            achievementSO.claimRequested.OnRaised += OnClaimRequested;
            achievementSO.refreshRequested.OnRaised += RefreshPlayerFocus;
            gameFlowSO.menuEntered.OnRaised                  += GameController_OnMenu;
            gameFlowSO.levelEntered.OnRaised                 += GameController_OnLevel;
            accountSO.setChanged.OnRaised                          += Account_OnSet;
            achievementSO.saveRequested.OnRaised += AchievementArbiterBase_OnSerializeNeed;
        }

        void OnDisable()
        {
            accountSO.loaded.OnRaised -= OnAccountLoaded;
            achievementSO.claimRequested.OnRaised -= OnClaimRequested;
            achievementSO.refreshRequested.OnRaised -= RefreshPlayerFocus;
            gameFlowSO.menuEntered.OnRaised                  -= GameController_OnMenu;
            gameFlowSO.levelEntered.OnRaised                 -= GameController_OnLevel;
            accountSO.setChanged.OnRaised                          -= Account_OnSet;
            achievementSO.saveRequested.OnRaised -= AchievementArbiterBase_OnSerializeNeed;
        }

        private void OnAccountLoaded()
        {
            RemoveArbiters();
            if (gameFlowSO.WasSaveLoaded)
            {
                CreateArbiters();
                RefreshPlayerFocus();
                achievementSO.changed.Raise();
            }
        }

        private void RefreshPlayerFocus()
        {
            var savePending = false;

            var ids = achievementSO.GetAchievementArbiterIDs();
            foreach (var id in ids)
            {
                var arbiter = achievementSO.GetAchievementArbiter(id);
                arbiter.GetPendingPrize(out RewardKind prize, out float amount);
                if (amount > 0f)
                {
                    var log = accountSO.GetProgressLog(AchievementStateSO.LogPF);
                    if (log == null)
                    {
                        savePending = true;
                        accountSO.AddUniqueProgressLog(new ProgressLog(AchievementStateSO.LogPF));
                    }
                }
            }

            if (savePending)
                accountSO.requestSave.Raise();
        }

        void RemoveArbiters()
        {
            if (achievementSO.Arbiters == null) return;

            foreach (var arbiter in achievementSO.Arbiters)
                Destroy(arbiter.gameObject);
            achievementSO.Arbiters = null;
        }

        void CreateArbiters()
        {
            RemoveArbiters();

            var log = accountSO.GetProgressLog(LogSave);
            var achievementProgresses = new List<AchievementProgress>();
            if (log != null)
            {
                var saveData = new SaveData(log.body);
                achievementProgresses = saveData.collection.Select(element => new AchievementProgress(element)).ToList();
            }

            achievementSO.Arbiters = new();
            var ids = AchievementLibrary.Instance.GetAllAchievementsIDs();
            foreach (var id in ids)
            {
                var achievement = AchievementLibrary.Instance.GetAchievement(id);
                var arbiter = Instantiate(achievement.arbiter).GetComponent<AchievementArbiterBase>();
                arbiter.transform.SetParent(transform);
                arbiter.Init(achievement);

                // Try to deserialize
                var achievementProgress = achievementProgresses.FirstOrDefault(element => element.id == achievement.name);
                if (achievementProgress != null)
                    arbiter.Deserialize(achievementProgress.progress);

                achievementSO.Arbiters.Add(arbiter);
            }
        }

        void SerializeArbiters()
        {
            if (achievementSO.Arbiters == null) return;

            var achievementProgresses = new List<AchievementProgress>();
            foreach (var arbiter in achievementSO.Arbiters)
                achievementProgresses.Add(new AchievementProgress(arbiter.Achievement.name, arbiter.Serialize()));
            var collection = achievementProgresses.Select(element => element.ToJson()).ToList();
            var saveData = new SaveData(collection);

            accountSO.AddUniqueProgressLog(new ProgressLog(LogSave, saveData.ToJson()));
            accountSO.requestSave.Raise();
        }
    }
}
