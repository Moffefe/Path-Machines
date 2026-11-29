using System;
using System.Collections.Generic;
using System.Linq;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Tracks visible UI contexts and publishes input and world pause policy.</summary>
    [CreateAssetMenu(fileName = "MenuState", menuName = "Path Machines/Menu State")]
    public class MenuStateSO : ScriptableObject
    {
        public bool IsBlocked => panels.Contains("BlockPanel") || panels.Contains("LoadingPanel");
        public bool CanGoBack => backPanels.Count > 0;
        public bool IsMenuVisible => panels.Contains("RootPanel") && !panels.Contains("LoadingPanel");
        public bool IsFreeSpot => !IsBlocked && panels.All(name => name == "RootPanel" || name == "RootLeftSidePanel" || name == "UpperPanelMenu" || name == "FloatingScorePanel" || name == "FlashPanel");

        [SubAsset] public BoolVariable isWorldPaused;
        [SubAsset] public BoolVariable canPause;
        [SubAsset] public BoolVariable gameplayAllowed;
        [SubAsset] public ScriptableEventNoParam changed;
        [SubAsset] public ScriptableEventPauseRequest requestPause;
        [SubAsset] public ScriptableEventPauseRequest pauseApplied;

        [NonSerialized] private HashSet<string> panels = new HashSet<string>();
        [NonSerialized] private HashSet<string> backPanels = new HashSet<string>();



        #region Public Methods
        public void SetPanelState(string name, bool visible, bool canGoBack = false)
        {
            bool hasChanged = visible ? panels.Add(name) : panels.Remove(name);
            hasChanged |= visible && canGoBack ? backPanels.Add(name) : backPanels.Remove(name);
            if (hasChanged) changed.Raise();
        }

        public void RequestPause(bool paused, float fadeTime = 0.15f) => requestPause.Raise(new PauseRequest { paused = paused, fadeTime = fadeTime });

        public void ResetRuntime()
        {
            panels.Clear();
            backPanels.Clear();
            isWorldPaused.SetValueWithoutNotify(false);
            canPause.SetValueWithoutNotify(false);
            gameplayAllowed.SetValueWithoutNotify(false);
        }
        #endregion
    }

    [Serializable]
    public struct PauseRequest
    {
        public bool paused;
        public float fadeTime;
    }
}
