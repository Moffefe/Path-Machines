using System;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Loads and saves the shared account while preserving the released save schema.</summary>
    [DisallowMultipleComponent]
    public class Account : MonoBehaviour
    {
        [SerializeField] private AccountStateSO accountSO;
        [SerializeField] private GameSettingsSO gameSettingsSO;
        [SerializeField] private LocalizationSO localizationSO;

        private CoroutineHolder saveLoadCoroutine;
        private bool applyingLoadedSettings;



        #region Event Handlers
        private void OnLoadRequested(AccountLoadRequest request) => LoadAsync(request.onCompleted);

        private void OnSaveRequested()
        {
            if (accountSO.isReady.Value)
                ToolBox.StartCoroutineHolder(gameObject, ref saveLoadCoroutine, FileController.SaveDataStoreAsync(accountSO.Data, null));
        }

        private void OnSettingsChanged()
        {
            if (!applyingLoadedSettings && accountSO.isReady.Value)
            {
                gameSettingsSO.WriteTo(accountSO.Data);
                OnSaveRequested();
            }
        }

        private void OnLocaleChanged()
        {
            if (accountSO.isReady.Value && accountSO.Data.language != localizationSO.currentLocaleCode.Value)
            {
                accountSO.Data.language = localizationSO.currentLocaleCode.Value;
                OnSaveRequested();
            }
        }

        private void OnDeleteRequested()
        {
            var data = ScriptableObject.CreateInstance<DataStore>();
            data.Default();
            data.Validate();
            Bind(data);
            localizationSO.requestLocaleChange.Raise(data.language);
            OnSaveRequested();
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            accountSO.ResetRuntime();
        }

        private void OnEnable()
        {
            accountSO.requestLoad.OnRaised += OnLoadRequested;
            accountSO.requestSave.OnRaised += OnSaveRequested;
            accountSO.requestDelete.OnRaised += OnDeleteRequested;
            gameSettingsSO.changed.OnRaised += OnSettingsChanged;
            localizationSO.localeChanged.OnRaised += OnLocaleChanged;
        }

        private void OnDisable()
        {
            accountSO.requestLoad.OnRaised -= OnLoadRequested;
            accountSO.requestSave.OnRaised -= OnSaveRequested;
            accountSO.requestDelete.OnRaised -= OnDeleteRequested;
            gameSettingsSO.changed.OnRaised -= OnSettingsChanged;
            localizationSO.localeChanged.OnRaised -= OnLocaleChanged;
        }

        private void OnDestroy()
        {
            var data = accountSO.Data;
            accountSO.ResetRuntime();
            if (data != null) Destroy(data);
        }
        #endregion

        #region Public Methods
        public void LoadAsync(Action<bool> onResult)
        {
            ToolBox.StartCoroutineHolder(gameObject, ref saveLoadCoroutine, FileController.LoadDataStoreAsync((result, data) =>
            {
                Bind(data);
                onResult(result);
            }));
        }
        #endregion

        private void Bind(DataStore data)
        {
            bool initialLoad = !accountSO.isReady.Value;
            var previous = accountSO.Data;
            accountSO.Bind(data);
            applyingLoadedSettings = true;
            gameSettingsSO.Load(data);
            applyingLoadedSettings = false;
            if (initialLoad) accountSO.loaded.Raise();
            else accountSO.PublishAll();
            if (previous != null && previous != data) Destroy(previous);
        }
    }
}
