using UnityEngine;



namespace CrazePath
{
    /// <summary>Samples the player and settles each completed run and reward exactly once.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PathFollower), typeof(DamageController))]
    public class RunSessionController : MonoBehaviour
    {
        [SerializeField] private RunSessionSO runSessionSO;
        [SerializeField] private AccountStateSO accountSO;

        private PathFollower pathFollower;
        private DamageController damage;



        #region Event Handlers
        private void OnFinishRequested()
        {
            if (!runSessionSO.isActive.Value || runSessionSO.isFinished.Value) return;
            Refresh();
            runSessionSO.PrizeFromDistance = (int)ToolBox.GetLadderValue(runSessionSO.prizeLadderDistance, runSessionSO.Distance);
            runSessionSO.PrizeFromFruits = (int)ToolBox.GetLadderValue(runSessionSO.prizeLadderFruits, runSessionSO.Fruits);
            runSessionSO.BalanceAtFinish = accountSO.MAH;
            runSessionSO.isFinished.SetValueWithoutNotify(true);
            runSessionSO.changed.Raise();
            runSessionSO.resultReady.Raise();
        }

        private void OnClaimRequested()
        {
            if (!runSessionSO.isFinished.Value || runSessionSO.PrizeClaimed) return;
            runSessionSO.PrizeClaimed = true;
            accountSO.AddMAH((long)runSessionSO.PrizeFromDistance + runSessionSO.PrizeFromFruits);
            accountSO.requestSave.Raise();
            runSessionSO.changed.Raise();
        }

        private void OnFinalizeRequested()
        {
            if (!runSessionSO.isActive.Value || runSessionSO.ResultCommitted) return;
            if (!runSessionSO.isFinished.Value) OnFinishRequested();
            runSessionSO.ResultCommitted = true;
            runSessionSO.finalizing.Raise();
            accountSO.BeginTransaction();
            try
            {
                var avatar = accountSO.GetAvatarStats(runSessionSO.AvatarID);
                if (avatar == null) avatar = new DataStore.AvatarStats(runSessionSO.AvatarID, 0, 0, 0, 0);
                ++avatar.playCount;
                avatar.totalDistance += runSessionSO.Distance;
                avatar.distanceRecord = Mathf.Max(avatar.distanceRecord, runSessionSO.Distance);
                avatar.jumpCount += runSessionSO.JumpCount;
                accountSO.AddAvatarStats(avatar);
                var level = accountSO.GetLevelStats(runSessionSO.Context.levelID);
                if (level == null) level = new DataStore.LevelStats(runSessionSO.Context.levelID, 0, 0, 0);
                ++level.playCount;
                level.totalDistance += runSessionSO.Distance;
                level.distanceRecord = Mathf.Max(level.distanceRecord, runSessionSO.Distance);
                accountSO.AddLevelStats(level);
            }
            finally { accountSO.EndTransaction(); }
            runSessionSO.isActive.SetValueWithoutNotify(false);
            runSessionSO.changed.Raise();
            accountSO.requestSave.Raise();
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake()
        {
            pathFollower = GetComponent<PathFollower>();
            damage = GetComponent<DamageController>();
            runSessionSO.ResetRuntime();
        }

        private void OnEnable()
        {
            runSessionSO.begun.OnRaised += Refresh;
            runSessionSO.requestFinish.OnRaised += OnFinishRequested;
            runSessionSO.requestFinalize.OnRaised += OnFinalizeRequested;
            runSessionSO.requestClaimPrize.OnRaised += OnClaimRequested;
        }

        private void OnDisable()
        {
            runSessionSO.begun.OnRaised -= Refresh;
            runSessionSO.requestFinish.OnRaised -= OnFinishRequested;
            runSessionSO.requestFinalize.OnRaised -= OnFinalizeRequested;
            runSessionSO.requestClaimPrize.OnRaised -= OnClaimRequested;
        }

        private void Update()
        {
            if (runSessionSO.isActive.Value && !runSessionSO.isFinished.Value) Refresh();
        }
        #endregion

        private void Refresh()
        {
            bool isAlive = damage.IsAlive();
            bool hasStarted = pathFollower.index > 0;
            bool vitalsChanged = runSessionSO.Health != damage.Health || runSessionSO.MaxHealth != damage.MaxHealth;
            bool stateChanged = runSessionSO.isAlive.Value != isAlive || runSessionSO.hasStarted.Value != hasStarted;
            runSessionSO.Distance = pathFollower.Distance;
            runSessionSO.health.SetValueWithoutNotify(damage.Health);
            runSessionSO.maxHealth.SetValueWithoutNotify(damage.MaxHealth);
            runSessionSO.speed.SetValueWithoutNotify(pathFollower.speed);
            runSessionSO.isAlive.SetValueWithoutNotify(isAlive);
            runSessionSO.hasStarted.SetValueWithoutNotify(hasStarted);
            if (vitalsChanged) runSessionSO.vitalsChanged.Raise();
            if (stateChanged) runSessionSO.changed.Raise();
        }
    }
}
