using System;
using System.Collections.Generic;
using System.Linq;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Owns one run snapshot, counters and idempotent result commands.</summary>
    [CreateAssetMenu(fileName = "RunSession", menuName = "Path Machines/Run Session")]
    public class RunSessionSO : ScriptableObject
    {
        public LevelRequest Context { get; private set; }
        public string AvatarID { get; private set; }
        public float Distance { get; internal set; }
        public uint JumpCount { get; private set; }
        public int Fruits { get; private set; }
        public int PrizeFromDistance { get; internal set; }
        public int PrizeFromFruits { get; internal set; }
        public bool ResultCommitted { get; internal set; }
        public bool PrizeClaimed { get; internal set; }
        public long BalanceAtFinish { get; internal set; }
        public float Health => health.Value;
        public float MaxHealth => maxHealth.Value;

        [Header("Reward Rules")]
        [Tooltip("Released distance-to-energy reward ladder.")][SerializeField] public List<Tuple<float, float>> prizeLadderDistance = new List<Tuple<float, float>>();
        [Tooltip("Released fruit-to-energy reward ladder.")][SerializeField] public List<Tuple<float, float>> prizeLadderFruits = new List<Tuple<float, float>>();
        [Header("Live State")]
        [SubAsset] public BoolVariable isActive;
        [SubAsset] public BoolVariable hasStarted;
        [SubAsset] public BoolVariable isAlive;
        [SubAsset] public BoolVariable isFinished;
        [SubAsset] public FloatVariable health;
        [SubAsset] public FloatVariable maxHealth;
        [SubAsset] public FloatVariable speed;
        [SubAsset] public ScriptableEventNoParam begun;
        [SubAsset] public ScriptableEventNoParam changed;
        [SubAsset] public ScriptableEventNoParam vitalsChanged;
        [SubAsset] public ScriptableEventNoParam resultReady;
        [SubAsset] public ScriptableEventNoParam finalizing;
        [SubAsset] public ScriptableEventItemCollected itemCollected;
        [Header("Requests")]
        [SubAsset] public ScriptableEventNoParam requestFinish;
        [SubAsset] public ScriptableEventNoParam requestFinalize;
        [SubAsset] public ScriptableEventNoParam requestClaimPrize;



        #region Public Methods
        public void Begin(LevelRequest context, string avatarID)
        {
            ResetRuntime();
            Context = context;
            AvatarID = avatarID;
            isActive.SetValueWithoutNotify(true);
            begun.Raise();
            changed.Raise();
        }

        public void RecordJump()
        {
            if (isActive.Value && !isFinished.Value) ++JumpCount;
        }

        public void RecordItem(string name, int energy, bool logged)
        {
            if (!isActive.Value || isFinished.Value) return;
            int index;
            if (logged && int.TryParse(name.Split('_').Last(), out index) && index >= 0 && index <= 9) ++Fruits;
            itemCollected.Raise(new ItemCollected { name = name, MAH = energy, LogConsumed = logged });
        }

        public void ResetRuntime()
        {
            Context = default;
            AvatarID = null;
            Distance = 0;
            JumpCount = 0;
            Fruits = 0;
            PrizeFromDistance = 0;
            PrizeFromFruits = 0;
            ResultCommitted = false;
            PrizeClaimed = false;
            BalanceAtFinish = 0;
            isActive.SetValueWithoutNotify(false);
            hasStarted.SetValueWithoutNotify(false);
            isAlive.SetValueWithoutNotify(false);
            isFinished.SetValueWithoutNotify(false);
            health.SetValueWithoutNotify(0);
            maxHealth.SetValueWithoutNotify(0);
            speed.SetValueWithoutNotify(0);
        }
        #endregion
    }

    [Serializable]
    public struct ItemCollected
    {
        public string name;
        public int MAH;
        public bool LogConsumed;
    }
}
