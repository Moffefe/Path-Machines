using System;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Owns runtime settings while account persistence retains the released save format.</summary>
    [CreateAssetMenu(fileName = "GameSettings", menuName = "Path Machines/Game Settings")]
    public class GameSettingsSO : ScriptableObject
    {
        [Header("Values")]
        [SubAsset] public FloatVariable musicVolume;
        [SubAsset] public FloatVariable sfxVolume;
        [SubAsset] public BoolVariable shadows;
        [SubAsset] public BoolVariable batterySave;
        [SubAsset] public BoolVariable perspectiveCamera;
        [Tooltip("Raised after a coherent settings update.")][SubAsset] public ScriptableEventNoParam changed;

        public float Music { get => musicVolume.Value; set { musicVolume.SetValueWithoutNotify(Mathf.Clamp01(value)); changed.Raise(); } }
        public float SFX { get => sfxVolume.Value; set { sfxVolume.SetValueWithoutNotify(Mathf.Clamp01(value)); changed.Raise(); } }
        public bool Shadows { get => shadows.Value; set { shadows.SetValueWithoutNotify(value); changed.Raise(); } }
        public bool BatterySave { get => batterySave.Value; set { batterySave.SetValueWithoutNotify(value); changed.Raise(); } }
        public bool PerspectiveCamera { get => perspectiveCamera.Value; set { perspectiveCamera.SetValueWithoutNotify(value); changed.Raise(); } }



        #region Public Methods
        public void Load(DataStore data)
        {
            musicVolume.SetValueWithoutNotify(Mathf.Clamp01(data.music));
            sfxVolume.SetValueWithoutNotify(Mathf.Clamp01(data.sfx));
            shadows.SetValueWithoutNotify(data.shadows);
            batterySave.SetValueWithoutNotify(data.batterySave);
            perspectiveCamera.SetValueWithoutNotify(data.perspectiveCamera);
            changed.Raise();
        }

        public void WriteTo(DataStore data)
        {
            data.music = Music;
            data.sfx = SFX;
            data.shadows = Shadows;
            data.batterySave = BatterySave;
            data.perspectiveCamera = PerspectiveCamera;
        }
        #endregion
    }
}
