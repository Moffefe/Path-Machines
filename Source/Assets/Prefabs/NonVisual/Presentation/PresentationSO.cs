using System;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Requests global presentation cues independently of audio and UI executors.</summary>
    [CreateAssetMenu(fileName = "Presentation", menuName = "Path Machines/Presentation")]
    public class PresentationSO : ScriptableObject
    {
        [SubAsset] public ScriptableEventSoundCue playSound;
        [SubAsset] public ScriptableEventRewardEffect rewardEffect;
        [SubAsset] public ScriptableEventItemScore itemScore;
        [SubAsset] public BoolVariable sfxMuted;

        public void BurstBolt(Vector2 start, Action onTick, int count, float duration, EasingFunction.Ease ease) => rewardEffect.Raise(new RewardEffectRequest { kind = RewardKind.Energy, start = start, onTick = onTick, count = count, duration = duration, ease = ease });
        public void BurstKey(Vector2 start, Action onTick, int count, float duration, EasingFunction.Ease ease) => rewardEffect.Raise(new RewardEffectRequest { kind = RewardKind.Key, start = start, onTick = onTick, count = count, duration = duration, ease = ease });
        public void BurstNanoCrystal(Vector2 start, Action onTick, int count, float duration, EasingFunction.Ease ease) => rewardEffect.Raise(new RewardEffectRequest { kind = RewardKind.NanoCrystal, start = start, onTick = onTick, count = count, duration = duration, ease = ease });
        public void ShowItemScore(FloatingScorePanel.ScorePreset preset, Vector2 start) => itemScore.Raise(new ItemScoreRequest { preset = preset, start = start });
        public void PlaySound(SoundCue cue, float pitch = 1f) => playSound.Raise(new SoundCueRequest { cue = cue, pitch = pitch });
    }

    public enum SoundCue { ButtonDown, ButtonUp, ButtonDownInactive, ButtonUpBack, ButtonUpON, ButtonUpOFF, ButtonUpMinus, ButtonUpPlus, ButtonDownScrollRect, CoinTick, BuyRobot_0, BuyRobot_1, BuyUpgrade, ConfettiBlast, ChallengeComplete, GameOver, PanelOpen, RobotSelect, PauseIn, UnlockSteam }

    [Serializable]
    public struct SoundCueRequest
    {
        public SoundCue cue;
        public float pitch;
    }
}
