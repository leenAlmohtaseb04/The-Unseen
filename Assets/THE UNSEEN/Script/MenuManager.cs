using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// MenuManager
///
/// All buttons are wired MANUALLY in the Inspector via each Button's
/// OnClick() list, pointing to the public methods below. This script
/// does NOT auto-wire anything in code, to avoid double-firing.
///
/// State is always read directly from menuPanel.activeSelf (not a
/// separately-tracked bool), so Escape always matches reality even if
/// some other button closes a panel directly.
/// </summary>
public class MenuManager : MonoBehaviour
{
    [Header("Menu UI")]
    [SerializeField] private GameObject menuPanel;

    [Header("Keyboard Shortcut")]
    [SerializeField] private KeyCode menuToggleKey = KeyCode.Escape;

    [Header("Main Buttons Group")]
    [Tooltip("The group containing Language, Music, Return to Start, Exit, and Close — hidden automatically whenever a sub-panel is open.")]
    [SerializeField] private GameObject mainButtonsGroup;

    [Header("Music Sub-Panel")]
    [SerializeField] private GameObject musicPanel;
    [SerializeField] private GameObject muteLabel;
    [SerializeField] private GameObject unmuteLabel;

    [Header("Language Sub-Panel")]
    [SerializeField] private GameObject languagePanel;

    [Header("System References")]
    [SerializeField] private MusicManager musicManager;
    [SerializeField] private LanguageManager languageManager;
    [SerializeField] private PlayerController playerController;

    private void Awake()
    {
        DisableNavigationOnAllButtons();
        SetMenuOpen(false);

        if (musicPanel != null) musicPanel.SetActive(false);
        if (languagePanel != null) languagePanel.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(menuToggleKey))
        {
            // Always check the REAL current state instead of trusting a
            // separately-tracked bool — this way Escape works correctly
            // no matter how any panel was closed (button, script, etc.).
            bool currentlyOpen = menuPanel.activeSelf;
            SetMenuOpen(!currentlyOpen);
        }

        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void DisableNavigationOnAllButtons()
    {
        Button[] allButtons = GetComponentsInChildren<Button>(true);
        foreach (Button b in allButtons)
        {
            Navigation nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
        }
    }

    // ---------- PUBLIC METHODS — wire these to each button's OnClick() in the Inspector ----------

    public void OpenMenu() => SetMenuOpen(true);
    public void CloseMenu() => SetMenuOpen(false);

    public void ToggleMusicPanel()
    {
        bool willBeOpen = !musicPanel.activeSelf;
        musicPanel.SetActive(willBeOpen);

        if (willBeOpen)
        {
            if (languagePanel != null) languagePanel.SetActive(false);
            HideMainButtons();
            RefreshMuteLabel();
        }
        else
        {
            ShowMainButtons();
        }
    }

    public void ToggleLanguagePanel()
    {
        Debug.Log("ToggleLanguagePanel() was called.");

        if (languagePanel == null)
        {
            Debug.LogError("languagePanel is NOT assigned in the Inspector! Drag the LanguagePanel object into the field.");
            return;
        }

        bool willBeOpen = !languagePanel.activeSelf;
        Debug.Log($"languagePanel was {(willBeOpen ? "closed" : "open")}, setting it to {willBeOpen}.");
        languagePanel.SetActive(willBeOpen);

        if (willBeOpen)
        {
            if (musicPanel != null) musicPanel.SetActive(false);
            HideMainButtons();
        }
        else
        {
            ShowMainButtons();
        }
    }

    public void NextSong() => musicManager.NextSong();
    public void PreviousSong() => musicManager.PreviousSong();

    public void ToggleMute()
    {
        musicManager.ToggleMute();
        RefreshMuteLabel();
    }

    public void SetVolume(float value) => musicManager.SetVolume(value);

    public void SelectEnglish() => languageManager.SelectEnglish();
    public void SelectArabic() => languageManager.SelectArabic();

    public void ReturnToStart()
    {
        playerController.ReturnToStart();
        SetMenuOpen(false);
    }

    public void ExitGallery()
    {
        Debug.Log("Exiting gallery...");
#if UNITY_WEBGL && !UNITY_EDITOR
        // Application.OpenURL("https://your-portfolio-landing-page.com");
#else
        Application.Quit();
#endif
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ---------- Internal helpers ----------

    private void SetMenuOpen(bool isOpen)
    {
        menuPanel.SetActive(isOpen);

        // Closing always fully resets both sub-panels AND brings the
        // main buttons group back for next time, no matter what state
        // things were left in.
        if (!isOpen)
        {
            if (musicPanel != null) musicPanel.SetActive(false);
            if (languagePanel != null) languagePanel.SetActive(false);
        }

        // Opening ALWAYS shows the main buttons group fresh — even if a
        // sub-panel's own Close button skipped calling this method, the
        // next Open always resets to a known-good visual state.
        if (isOpen)
        {
            ShowMainButtons();
        }

        if (playerController != null)
            playerController.InputEnabled = !isOpen;

        Cursor.lockState = isOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isOpen;

        if (isOpen) RefreshMuteLabel();
    }

    private void ShowMainButtons()
    {
        if (mainButtonsGroup != null) mainButtonsGroup.SetActive(true);
    }

    private void HideMainButtons()
    {
        if (mainButtonsGroup != null) mainButtonsGroup.SetActive(false);
    }

    private void RefreshMuteLabel()
    {
        bool isMuted = musicManager.IsMuted;
        if (muteLabel != null) muteLabel.SetActive(!isMuted);
        if (unmuteLabel != null) unmuteLabel.SetActive(isMuted);
    }
}