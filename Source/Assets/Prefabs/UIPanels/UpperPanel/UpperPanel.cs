using DG.Tweening;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Displays the run instruments using the shared account and run contracts.</summary>
    public class UpperPanel : Singleton<UpperPanel>
    {
        public bool Interactable => panelController.Interactable;
        public PathFollower PathFollower { get; private set; }
        public RectTransform EnergyTarget => energy.IconTarget;

        [Tooltip("Shared RunSession contract.")][SerializeField] private RunSessionSO runSessionSO;
        [Tooltip("Shared CameraState contract.")][SerializeField] private CameraStateSO cameraSO;
        [Tooltip("Shared AccountState contract.")][SerializeField] private AccountStateSO accountSO;
        [SerializeField] private PanelController panelController;
        [SerializeField] private ResourceCounter energy;
        [SerializeField] private TMP_Text distance;
        [Tooltip("One indicator per supported hit point; unused capacity is hidden.")][SerializeField] private Image[] healthIndicators;
        [SerializeField] private Sprite healthEmpty;
        [SerializeField] private Sprite healthHealthy;
        [SerializeField] private Sprite healthCritical;
        [SerializeField] private CanvasGroup healthFeedback;
        [SerializeField] private GameObject lowHealthWarning;

        private Tween damagePulse;
        private float previousHealth;
        private int displayedDistance = -1;



        #region Event Handlers
        public void OnMAH()
        {
            if (Interactable) energy.Refresh(accountSO.MAH, true);
        }

        private void OnVitalsChanged()
        {
            bool hasDamage = runSessionSO.Health < previousHealth;
            RefreshHealth();
            damagePulse?.Kill();
            healthFeedback.alpha = 1f;
            if (Interactable && hasDamage)
                damagePulse = healthFeedback.DOFade(0.45f, 0.12f).SetLoops(4, LoopType.Yoyo).SetUpdate(true);
        }

        private void OnViewChanged(CameraStateSO value)
        {
            if (Interactable) RefreshHealth();
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            accountSO.energyChanged.OnRaised += OnMAH;
            cameraSO.screenSizeChanged.OnRaised += OnViewChanged;
            runSessionSO.vitalsChanged.OnRaised += OnVitalsChanged;
        }

        private void OnDisable()
        {
            accountSO.energyChanged.OnRaised -= OnMAH;
            cameraSO.screenSizeChanged.OnRaised -= OnViewChanged;
            runSessionSO.vitalsChanged.OnRaised -= OnVitalsChanged;
            Revert();
        }

        private void Update() => RefreshDistance();
        #endregion

        #region Public Methods
        public void Show(bool toggle, float fadeTime, PathFollower pathFollower = null)
        {
            panelController.Show(toggle, fadeTime);
            if (toggle)
            {
                PathFollower = pathFollower;
                Refresh();
            }
        }

        public void ReShow(float fadeTime) => Show(true, fadeTime, PathFollower);

        public void PulseEnergyTarget()
        {
            if (Interactable) energy.Refresh(accountSO.MAH, true);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            panelController = GetComponent<PanelController>();
            ToolBox.CheckPanelReferences(transform, energy, distance, healthFeedback, lowHealthWarning.transform);
            foreach (Image indicator in healthIndicators) ToolBox.CheckPanelReferences(transform, indicator);
        }
#endif
        #endregion

        #region Private Methods
        private void Refresh()
        {
            Revert();
            energy.Refresh(accountSO.MAH);
            RefreshHealth();
            RefreshDistance();
        }

        private void RefreshHealth()
        {
            bool isCritical = runSessionSO.Health > 0f && runSessionSO.Health <= 1f;
            for (int i = 0; i < healthIndicators.Length; i++)
            {
                healthIndicators[i].gameObject.SetActive(i < runSessionSO.MaxHealth);
                healthIndicators[i].sprite = i < runSessionSO.Health ? isCritical ? healthCritical : healthHealthy : healthEmpty;
            }
            lowHealthWarning.SetActive(isCritical);
            previousHealth = runSessionSO.Health;
        }

        private void RefreshDistance()
        {
            int meters = runSessionSO.hasStarted.Value ? Mathf.Max(0, (int)runSessionSO.Distance) : 0;
            if (runSessionSO.hasStarted.Value) meters = Mathf.Max(displayedDistance, meters);
            if (meters == displayedDistance) return;
            displayedDistance = meters;
            distance.text = meters.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '\u202f') + " m";
        }

        private void Revert()
        {
            damagePulse?.Kill();
            damagePulse = null;
            healthFeedback.alpha = 1f;
            energy.Revert();
            displayedDistance = -1;
        }
        #endregion
    }
}
