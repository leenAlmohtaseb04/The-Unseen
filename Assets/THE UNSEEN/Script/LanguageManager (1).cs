using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// LanguageManager
///
/// PURPOSE:
/// Owns everything related to WHICH language is active:
/// - First-launch language selection (English / Arabic)
/// - Changing the active Locale at runtime (called by MenuManager)
/// - Saving the visitor's chosen language (PlayerPrefs)
/// - Loading the saved language automatically on next launch
/// </summary>
public class LanguageManager : MonoBehaviour
{
    private const string LanguagePrefKey = "SelectedLanguageCode";

    [Header("Locale Codes")]
    [Tooltip("Must match the Locale Code you set for the English Locale asset (usually 'en').")]
    [SerializeField] private string englishLocaleCode = "en";

    [Tooltip("Must match the Locale Code you set for the Arabic Locale asset (usually 'ar').")]
    [SerializeField] private string arabicLocaleCode = "ar";

    public bool HasLanguageBeenSelected { get; private set; } = false;

    private void Start()
    {
        StartCoroutine(InitializeLanguage());
    }

    private IEnumerator InitializeLanguage()
    {
        yield return LocalizationSettings.InitializationOperation;

        if (PlayerPrefs.HasKey(LanguagePrefKey))
        {
            string savedCode = PlayerPrefs.GetString(LanguagePrefKey);
            SetLocaleByCode(savedCode);
            HasLanguageBeenSelected = true;
        }
        else
        {
            HasLanguageBeenSelected = false;
        }
    }

    // ---------- Public API ----------

    public void SelectEnglish()
    {
        SetLocaleByCode(englishLocaleCode);
        SaveLanguagePreference(englishLocaleCode);
    }

    public void SelectArabic()
    {
        SetLocaleByCode(arabicLocaleCode);
        SaveLanguagePreference(arabicLocaleCode);
    }

    public void ToggleLanguage()
    {
        bool isCurrentlyEnglish = LocalizationSettings.SelectedLocale != null &&
                                    LocalizationSettings.SelectedLocale.Identifier.Code == englishLocaleCode;

        if (isCurrentlyEnglish)
            SelectArabic();
        else
            SelectEnglish();
    }

    // ---------- Internal helpers ----------

    private void SetLocaleByCode(string localeCode)
    {
        Locale targetLocale = LocalizationSettings.AvailableLocales.GetLocale(localeCode);

        if (targetLocale == null)
        {
            Debug.LogWarning($"LanguageManager: No Locale found with code '{localeCode}'.");
            return;
        }

        LocalizationSettings.SelectedLocale = targetLocale;
        HasLanguageBeenSelected = true;
    }

    private void SaveLanguagePreference(string localeCode)
    {
        PlayerPrefs.SetString(LanguagePrefKey, localeCode);
        PlayerPrefs.Save();
    }
}
