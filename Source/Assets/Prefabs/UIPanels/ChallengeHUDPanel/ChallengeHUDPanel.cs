using CrazePath.ChallengeSubpanels;
using TMPro;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Presents the current challenge without changing its progress or completion rules.</summary>
    public class ChallengeHUDPanel : Singleton<ChallengeHUDPanel>
    {
        public enum Option
        {
            FruitCollector
        }

        public bool Interactable => panelController.Interactable;
        public Option CurrentOption { get; private set; }
        public FruitCollector FruitCollector => fruitCollector;

        [Tooltip("Shared active challenge contract.")][SerializeField] private ChallengeStateSO challengeSO;
        [Tooltip("Shared game flow and active level contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared confirmed localization state.")][SerializeField] private LocalizationSO localizationSO;
        [SerializeField] private PanelController panelController;
        [Tooltip("Localized description supplied by the current challenge arbiter.")][SerializeField] private TMP_Text descriptionText;
        [SerializeField] private FruitCollector fruitCollector;



        #region Event Handlers
        private void OnLocaleChanged()
        {
            if (localizationSO.isReady.Value && Interactable)
                Refresh();
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
        }

        private void OnDisable()
        {
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
            Revert();
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime, Option? option = null)
        {
            panelController.Show(toggle, fadeTime);
            if (toggle)
            {
                CurrentOption = option.Value;
                Refresh();
            }
        }

        public void ReShow(float fadeTime) => Show(true, fadeTime, CurrentOption);

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, panelController, descriptionText);
            fruitCollector.Validate(root, toValidate);
        }
#endif
        #endregion

        private void Revert()
        {
            descriptionText.text = string.Empty;
        }

        private void Refresh()
        {
            var arbiter = challengeSO.Arbiter;
            bool hasChallenge = arbiter != null && arbiter.IsLevelCompatible(gameFlowSO.ActualLevelID);
            descriptionText.text = hasChallenge ? arbiter.GetCompleteDescription() : string.Empty;
            if (CurrentOption != Option.FruitCollector)
                fruitCollector.Show(false);
        }
    }
}
