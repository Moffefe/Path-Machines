using System.Collections;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;



namespace CrazePath
{
    /// <summary>Applies language requests and publishes ready Unity Localization state to the shared SOAP contract.</summary>
    [DisallowMultipleComponent]
    public class LocalizationController : MonoBehaviour
    {
        [Tooltip("Shared localization commands and confirmed runtime state.")][SerializeField] private LocalizationSO localizationSO;
        [Tooltip("Collections required before presenting localized UI.")][SerializeField] private TableReference[] tables;

        private Coroutine changeLocaleCoroutine;
        private AsyncOperationHandle preload;
        private string requestedCode;
        private int requestVersion;
        private bool applyingLocale;



        #region Event Handlers
        private void OnLocaleRequested(string code)
        {
            requestedCode = code;
            ++requestVersion;
            localizationSO.isChangingLocale.Value = true;
            if (changeLocaleCoroutine == null)
                changeLocaleCoroutine = StartCoroutine(ChangeLocale());
        }

        private void OnSelectedLocaleChanged(Locale locale)
        {
            if (!applyingLocale && localizationSO.isReady.Value && locale != null)
                OnLocaleRequested(locale.Identifier.Code);
        }
        #endregion

        #region MonoBehaviour Methods
        private void Awake()
        {
            localizationSO.ResetRuntime();
        }

        private void OnEnable()
        {
            localizationSO.requestLocaleChange.OnRaised += OnLocaleRequested;
            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
        }

        private void OnDisable()
        {
            localizationSO.requestLocaleChange.OnRaised -= OnLocaleRequested;
            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
            if (changeLocaleCoroutine != null)
                StopCoroutine(changeLocaleCoroutine);
            changeLocaleCoroutine = null;
            if (preload.IsValid())
                Addressables.Release(preload);
            preload = default;
            localizationSO.ResetRuntime();
        }
        #endregion

        private IEnumerator ChangeLocale()
        {
            yield return null;
            var initialization = LocalizationSettings.InitializationOperation;
            yield return initialization;
            if (initialization.Status != AsyncOperationStatus.Succeeded)
            {
                localizationSO.Error = "Unity Localization initialization failed.";
                localizationSO.isChangingLocale.Value = false;
                changeLocaleCoroutine = null;
                Debug.LogError(localizationSO.Error, this);
                yield break;
            }

            localizationSO.AvailableLocales = LocalizationSettings.AvailableLocales.Locales;
            int completedVersion;
            do
            {
                completedVersion = requestVersion;
                Locale locale = string.IsNullOrEmpty(requestedCode) ? new SystemLocaleSelector().GetStartupLocale(LocalizationSettings.AvailableLocales) : LocalizationSettings.AvailableLocales.GetLocale(requestedCode);
                if (locale == null)
                    locale = LocalizationSettings.AvailableLocales.GetLocale("en");

                // Preloading the source language also keeps fallback reads synchronous in presentation code.
                preload = LocalizationSettings.StringDatabase.PreloadTables(tables, LocalizationSettings.AvailableLocales.GetLocale("en"));
                yield return preload;
                bool succeeded = preload.Status == AsyncOperationStatus.Succeeded;
                Addressables.Release(preload);
                preload = default;
                if (succeeded)
                {
                    preload = LocalizationSettings.StringDatabase.PreloadTables(tables, locale);
                    yield return preload;
                    succeeded = preload.Status == AsyncOperationStatus.Succeeded;
                    Addressables.Release(preload);
                    preload = default;
                }

                if (completedVersion != requestVersion)
                    continue;

                if (succeeded)
                {
                    applyingLocale = true;
                    LocalizationSettings.SelectedLocale = locale;
                    applyingLocale = false;
                    localizationSO.Publish(locale);
                }
                else
                {
                    localizationSO.Error = "Could not load localization tables for " + locale.Identifier.Code;
                    localizationSO.isChangingLocale.Value = false;
                    Debug.LogError(localizationSO.Error, this);
                }
            }
            while (completedVersion != requestVersion);

            changeLocaleCoroutine = null;
        }
    }
}
