using System.Collections;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Receives presentation requests even when the floating score view is inactive.</summary>
    [DisallowMultipleComponent]
    public class PresentationEffectController : MonoBehaviour
    {
        [SerializeField] private PresentationSO presentationSO;
        [SerializeField] private FloatingScorePanel floatingScorePanel;
        [SerializeField] private ChallengeStateSO challengeSO;
        [SerializeField] private MenuStateSO menuStateSO;
        [SerializeField] private CameraStateSO cameraSO;

        private Coroutine challengeRewardCoroutine;



        #region Event Handlers
        private void OnRewardEffect(RewardEffectRequest request)
        {
            switch (request.kind)
            {
                case RewardKind.Energy: floatingScorePanel.BurstBolt(request.start, request.onTick, request.count, request.duration, request.ease); break;
                case RewardKind.NanoCrystal: floatingScorePanel.BurstNanoCrystal(request.start, request.onTick, request.count, request.duration, request.ease); break;
                case RewardKind.Key: floatingScorePanel.BurstKey(request.start, request.onTick, request.count, request.duration, request.ease); break;
            }
        }

        private void OnItemScore(ItemScoreRequest request) => floatingScorePanel.EmitScore(request.preset, request.start, ToolBox.GetRandomPosition(floatingScorePanel.UpperPanel_Corners), null);
        private void OnChallengeReward(RewardGrant reward)
        {
            if (challengeRewardCoroutine != null) StopCoroutine(challengeRewardCoroutine);
            challengeRewardCoroutine = StartCoroutine(RefreshChallengeReward(reward));
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            presentationSO.rewardEffect.OnRaised += OnRewardEffect;
            presentationSO.itemScore.OnRaised += OnItemScore;
            challengeSO.rewardGranted.OnRaised += OnChallengeReward;
        }

        private void OnDisable()
        {
            presentationSO.rewardEffect.OnRaised -= OnRewardEffect;
            presentationSO.itemScore.OnRaised -= OnItemScore;
            challengeSO.rewardGranted.OnRaised -= OnChallengeReward;
            StopAllCoroutines();
            challengeRewardCoroutine = null;
        }
        #endregion

        private IEnumerator RefreshChallengeReward(RewardGrant reward)
        {
            yield return new WaitUntil(() => menuStateSO.IsMenuVisible && menuStateSO.IsFreeSpot);
            BlockPanel.Instance.ShowAndHide(2f);
            yield return new WaitForSecondsRealtime(1f);
            presentationSO.BurstKey(ToolBox.WorldPosToScreen(cameraSO, MenuBackground.Instance.AvatarPointMain.position), () => presentationSO.PlaySound(SoundCue.CoinTick), (int)reward.amount, 0.5f, EasingFunction.Ease.EaseOutQuad);
        }
    }
}
