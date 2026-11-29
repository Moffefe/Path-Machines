using System.Collections.Generic;
using System.Globalization;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;
using UnityEngine.Localization;



namespace CrazePath
{
    /// <summary>Publishes confirmed localization state and language requests through SOAP sub-assets.</summary>
    [CreateAssetMenu(fileName = "Localization", menuName = "Path Machines/Localization")]
    public class LocalizationSO : ScriptableObject
    {
        public IReadOnlyList<Locale> AvailableLocales { get; internal set; } = new Locale[0];
        public CultureInfo Culture => CultureInfo.GetCultureInfo(currentLocaleCode.Value);
        public string Error { get; internal set; }

        [Header("Commands")]
        [Tooltip("Requests a supported locale code; an empty code selects the system language.")][SubAsset] public ScriptableEventString requestLocaleChange;
        [Header("Confirmed State")]
        [Tooltip("Active locale code, written only by LocalizationController.")][SubAsset] public StringVariable currentLocaleCode;
        [Tooltip("True after the selected locale and both string collections are available.")][SubAsset] public BoolVariable isReady;
        [Tooltip("True while a language request is being applied.")][SubAsset] public BoolVariable isChangingLocale;
        [Tooltip("Raised after all confirmed state values have been updated.")][SubAsset] public ScriptableEventNoParam localeChanged;



        #region Public Methods
        public void ResetRuntime()
        {
            AvailableLocales = new Locale[0];
            Error = null;
            currentLocaleCode.SetValueWithoutNotify("");
            isReady.SetValueWithoutNotify(false);
            isChangingLocale.SetValueWithoutNotify(false);
        }

        public void Publish(Locale locale)
        {
            bool hasChanged = !isReady.Value || currentLocaleCode.Value != locale.Identifier.Code;
            currentLocaleCode.SetValueWithoutNotify(locale.Identifier.Code);
            isReady.SetValueWithoutNotify(true);
            isChangingLocale.SetValueWithoutNotify(false);
            Error = null;
            if (hasChanged)
                localeChanged.Raise();
        }
        #endregion
    }
}
