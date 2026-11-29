using System.Collections.Generic;
using System.Linq;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Shares achievement progress and routes claims and screen requests through SOAP.</summary>
    [CreateAssetMenu(fileName = "Achievements", menuName = "Path Machines/Achievements")]
    public class AchievementStateSO : ScriptableObject
    {
        public const string LogPF = "AchievementPanel_PF";
        public List<AchievementArbiterBase> Arbiters { get; internal set; }

        [SubAsset] public ScriptableEventNoParam showRequested;
        [SubAsset] public ScriptableEventNoParam refreshRequested;
        [SubAsset] public ScriptableEventNoParam saveRequested;
        [SubAsset] public ScriptableEventString claimRequested;
        [SubAsset] public ScriptableEventNoParam changed;
        [SubAsset] public ScriptableEventRewardGrant rewardGranted;

        public void Show() => showRequested.Raise();
        public void RefreshAchievements() => refreshRequested.Raise();

        public AchievementArbiterBase GetAchievementArbiter(string id)
        {
            return Arbiters.FirstOrDefault(element => element.Achievement.name == id);
        }

        public List<string> GetAchievementArbiterIDs()
        {
            return Arbiters.Select(element => element.Achievement.name).ToList();
        }

        public List<string> GetAchievementArbiterIDs(Achievement.Section section)
        {
            return Arbiters.Where(element => element.Achievement.section == section).Select(element => element.Achievement.name).ToList();
        }


    }
}
