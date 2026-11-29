using UnityEngine;
using UnityEngine.Audio;



namespace CrazePath
{
    /// <summary>Applies shared settings to Unity graphics and the audio mixer.</summary>
    [DisallowMultipleComponent]
    public class GameSettingsController : MonoBehaviour
    {
        [SerializeField] private GameSettingsSO gameSettingsSO;
        [SerializeField] private GameFlowSO gameFlowSO;
        [SerializeField] private PresentationSO presentationSO;
        [SerializeField] private AudioMixer mixer;



        #region Event Handlers
        private void OnSfxMuted(bool _) => RefreshAudio();
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            gameSettingsSO.changed.OnRaised += Refresh;
            presentationSO.sfxMuted.OnValueChanged += OnSfxMuted;
        }

        private void Start() => Refresh();

        private void OnDisable()
        {
            gameSettingsSO.changed.OnRaised -= Refresh;
            presentationSO.sfxMuted.OnValueChanged -= OnSfxMuted;
        }
        #endregion

        private void Refresh()
        {
            Application.targetFrameRate = 60;
            int quality = gameSettingsSO.BatterySave ? ToolBox.GetQualityIndex(gameFlowSO.PerformancePoints - 4) : gameFlowSO.QualityIndex;
            QualitySettings.SetQualityLevel(quality, true);
            QualitySettings.shadows = gameSettingsSO.Shadows ? ShadowQuality.All : ShadowQuality.Disable;
            RefreshAudio();
        }

        private void RefreshAudio()
        {
            mixer.SetFloat("MusicVolume", ToDecibels(gameSettingsSO.Music));
            mixer.SetFloat("SFXVolume", ToDecibels(presentationSO.sfxMuted.Value ? 0f : gameSettingsSO.SFX));
        }

        private float ToDecibels(float volume) => volume < 0.09f ? -80f : ToolBox.Map(0.1f, 1f, -20f, 0f, volume);
    }
}
