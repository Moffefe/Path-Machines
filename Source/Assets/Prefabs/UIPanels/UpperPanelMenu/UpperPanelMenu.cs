using UnityEngine;



namespace CrazePath
{
    /// <summary>Displays the menu resources and exposes the destinations of reward particles.</summary>
    public class UpperPanelMenu : Singleton<UpperPanelMenu>
    {
        public bool Interactable => panelController.Interactable;
        public RectTransform EnergyTarget => energy.ValueTarget;
        public RectTransform KeyTarget => keys.IconTarget;
        public RectTransform NanoCrystalTarget => nanoCrystals.IconTarget;

        [Tooltip("Shared AccountState contract.")][SerializeField] private AccountStateSO accountSO;
        [SerializeField] private PanelController panelController;
        [SerializeField] private ResourceCounter energy;
        [SerializeField] private ResourceCounter keys;
        [SerializeField] private ResourceCounter nanoCrystals;



        #region Event Handlers
        private void OnMAH()
        {
            energy.Refresh(accountSO.MAH, true);
        }

        private void OnKeys()
        {
            keys.Refresh(accountSO.Keys, true);
        }

        private void OnNanoCrystal()
        {
            nanoCrystals.Refresh(accountSO.NanoCrystal, true);
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            accountSO.energyChanged.OnRaised += OnMAH;
            accountSO.keysChanged.OnRaised += OnKeys;
            accountSO.nanoCrystalChanged.OnRaised += OnNanoCrystal;
        }

        private void OnDisable()
        {
            accountSO.energyChanged.OnRaised -= OnMAH;
            accountSO.keysChanged.OnRaised -= OnKeys;
            accountSO.nanoCrystalChanged.OnRaised -= OnNanoCrystal;
            Revert();
        }
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime)
        {
            panelController.Show(toggle, fadeTime);
            if (toggle)
                Refresh();
        }

        public void ReShow(float fadeTime)
        {
            Show(true, fadeTime);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, energy, keys, nanoCrystals);
        }
#endif
        #endregion

        #region Private Methods
        private void Refresh()
        {
            energy.Refresh(accountSO.MAH);
            keys.Refresh(accountSO.Keys);
            nanoCrystals.Refresh(accountSO.NanoCrystal);
        }

        private void Revert()
        {
            energy.Revert();
            keys.Revert();
            nanoCrystals.Revert();
        }
        #endregion
    }
}
