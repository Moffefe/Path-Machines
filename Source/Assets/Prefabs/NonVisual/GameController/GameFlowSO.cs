using System;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Shares accepted game transitions, readiness and typed requests without exposing an executor.</summary>
    [CreateAssetMenu(fileName = "GameFlow", menuName = "Path Machines/Game Flow")]
    public class GameFlowSO : ScriptableObject
    {
        public enum State { SplashBegin, GameBegin, Menu, Level }

        public State ActualState { get; internal set; }
        public string ActualLevelID { get; internal set; }
        public int PerformancePoints { get; internal set; }
        public int QualityIndex { get; internal set; }
        public bool WasSaveLoaded { get; internal set; }
        public LevelRequest Level { get; internal set; }

        [Header("Requests")]
        [SubAsset] public ScriptableEventLevelRequest startLevel;
        [SubAsset] public ScriptableEventLevelRequest restartLevel;
        [SubAsset] public ScriptableEventNoParam returnToMenu;
        [Header("Confirmed State")]
        [SubAsset] public BoolVariable isLoading;
        [SubAsset] public ScriptableEventNoParam changed;
        [SubAsset] public ScriptableEventGameFlow splashBegun;
        [SubAsset] public ScriptableEventGameFlow gameBegun;
        [SubAsset] public ScriptableEventGameFlow menuEntered;
        [SubAsset] public ScriptableEventLevelRequest levelEntered;



        #region Public Methods
        public void StartLevel(string setID, string levelID, int? seed) => startLevel.Raise(new LevelRequest(setID, levelID, seed));
        public void RestartLevel(string setID, string levelID, int? seed) => restartLevel.Raise(new LevelRequest(setID, levelID, seed));
        public void ReturnToMenu() => returnToMenu.Raise();

        public void ResetRuntime()
        {
            ActualState = State.SplashBegin;
            ActualLevelID = null;
            PerformancePoints = 0;
            QualityIndex = 0;
            WasSaveLoaded = false;
            Level = default;
            isLoading.SetValueWithoutNotify(true);
        }
        #endregion
    }

    [Serializable]
    public struct LevelRequest
    {
        public string setID;
        public string levelID;
        public int seed;
        public bool hasSeed;
        public int? Seed => hasSeed ? seed : (int?)null;

        public LevelRequest(string setID, string levelID, int? seed)
        {
            this.setID = setID;
            this.levelID = levelID;
            this.seed = seed.GetValueOrDefault();
            hasSeed = seed.HasValue;
        }
    }
}
