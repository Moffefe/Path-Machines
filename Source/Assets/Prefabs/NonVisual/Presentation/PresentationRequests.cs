using System;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Describes presentation feedback after gameplay has already committed its state.</summary>
    [Serializable]
    public struct RewardEffectRequest
    {
        public RewardKind kind;
        public Vector2 start;
        public int count;
        public float duration;
        public EasingFunction.Ease ease;
        [NonSerialized] public Action onTick;
    }

    [Serializable]
    public struct ItemScoreRequest
    {
        public FloatingScorePanel.ScorePreset preset;
        public Vector2 start;
    }
}
