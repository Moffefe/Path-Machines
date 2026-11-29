using System;



namespace CrazePath
{
    public enum RewardKind { Energy, NanoCrystal, Key }

    /// <summary>Confirms a reward already committed by its owning domain.</summary>
    [Serializable]
    public struct RewardGrant
    {
        public string id;
        public RewardKind kind;
        public float amount;
        public long dateTicks;
    }
}
