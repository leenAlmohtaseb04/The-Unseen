using UnityEngine;
using TMPro;
using RTLTMPro;
using UnityEngine.Localization.Settings;

/// <summary>
/// RTLTextFixer
///
/// PURPOSE:
/// Correctly displays Arabic text with a REGULAR TextMeshProUGUI
/// component (not RTLTextMeshPro), by calling RTLTMPro's own internal
/// fixing function (RTLSupport.FixRTL) directly in code.
///
/// WHY NOT USE THE RTLTextMeshPro COMPONENT DIRECTLY:
/// RTLTextMeshPro only auto-fixes text typed in the Inspector. Setting
/// its 'text' property via script (as Localize String Event does) does
/// NOT trigger the fix — a known, documented plugin limitation.
/// Calling RTLSupport.FixRTL ourselves sidesteps this entirely.
///
/// NOTE ON THE API:
/// RTLSupport.FixRTL does NOT return a string. It writes the fixed
/// text into a FastStringBuilder buffer you provide, which you then
/// convert with .ToString(). The buffer is reused (Clear()-ed each
/// call) to avoid allocating memory every time text changes.
///
/// ATTACHED TO:
/// The same GameObject as a plain TextMeshProUGUI component
/// (NOT RTLTextMeshPro).
///
/// HOW TO WIRE:
/// On the Localize String Event component, under "On String Loaded
/// (String)", point it to THIS component's SetLocalizedText method
/// instead of directly to TMP_Text > text.
/// </summary>
public class RTLTextFixer : MonoBehaviour
{
    [SerializeField] private TMP_Text label;

    [Tooltip("Must match the Locale Code used for English (usually 'en').")]
    [SerializeField] private string englishLocaleCode = "en";

    [Header("RTLSupport.FixRTL options")]
    [SerializeField] private bool farsi = false;
    [SerializeField] private bool fixTextTags = true;
    [SerializeField] private bool preserveNumbers = false;

    private FastStringBuilder buffer;

    private void Reset()
    {
        label = GetComponent<TMP_Text>();
    }

    private void Awake()
    {
        if (label == null)
            label = GetComponent<TMP_Text>();

        buffer = new FastStringBuilder(RTLSupport.DefaultBufferSize);
    }

    /// <summary>
    /// Call this from Localize String Event's "On String Loaded (String)"
    /// instead of setting TMP_Text.text directly.
    /// </summary>
    public void SetLocalizedText(string rawText)
    {
        bool isEnglish = LocalizationSettings.SelectedLocale != null &&
                          LocalizationSettings.SelectedLocale.Identifier.Code == englishLocaleCode;

        if (isEnglish)
        {
            // Plain English text needs no shaping or reversal.
            label.text = rawText;
        }
        else
        {
            // Arabic: shape + reverse using RTLTMPro's own utility function.
            buffer.Clear();
            RTLSupport.FixRTL(rawText, buffer, farsi, fixTextTags, preserveNumbers);
            label.text = buffer.ToString();
        }
    }
}