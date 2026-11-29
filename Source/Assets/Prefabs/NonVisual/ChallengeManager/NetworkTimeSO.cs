using System;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Publishes the clock provider status and its current UTC estimate.</summary>
    [CreateAssetMenu(fileName = "NetworkTime", menuName = "Path Machines/Network Time")]
    public class NetworkTimeSO : ScriptableObject
    {
        public bool IsSynced { get => isSynced.Value; internal set => isSynced.SetValueWithoutNotify(value); }
        public bool IsPaused { get; internal set; }
        [NonSerialized] internal DateTime syncedTime;
        [NonSerialized] internal float timeFromSyncSuccess;

        [SubAsset] public BoolVariable isSynced;
        [SubAsset] public ScriptableEventNoParam synced;
        [SubAsset] public ScriptableEventNoParam desynced;

        public DateTime GetTimeUTC() => IsSynced ? syncedTime.AddSeconds(timeFromSyncSuccess) : DateTime.UtcNow;
    }
}
