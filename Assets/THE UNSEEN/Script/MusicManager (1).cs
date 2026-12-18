using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// MusicManager
///
/// PURPOSE:
/// Manages background music playback for the whole gallery experience:
/// - Plays a playlist of AudioClips (Next / Previous)
/// - Lets the visitor control volume, Mute / Unmute
/// - Remembers the visitor's chosen volume (Mute/Unmute restores it exactly)
/// - Listens to VideoController's static events and smoothly ducks/restores
///   the music volume when a video starts/stops (audio ducking)
///
/// WHAT IT MUST NOT DO:
/// Does NOT know anything about the MenuManager UI, and does NOT know
/// anything about a specific VideoController instance. It only reacts
/// to the static events VideoController raises. MenuManager will later
/// call the public methods below (NextSong, PreviousSong, SetVolume,
/// ToggleMute) — MusicManager does not reach into the menu itself.
///
/// ATTACHED TO:
/// A single persistent GameObject in the scene, e.g. "MusicManager"
/// (can be marked DontDestroyOnLoad later if scenes change).
///
/// REQUIRED COMPONENTS:
/// - AudioSource (on this GameObject)
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class MusicManager : MonoBehaviour
{
    [Header("Playlist")]
    [SerializeField] private List<AudioClip> playlist = new List<AudioClip>();

    [Header("Volume Settings")]
    [Range(0f, 1f)]
    [SerializeField] private float defaultVolume = 0.7f;

    [Header("Ducking Settings")]
    [SerializeField] private float duckedVolumeMultiplier = 0.25f; // e.g. 70% -> ~17.5%
    [SerializeField] private float duckTransitionSpeed = 2f;       // higher = faster fade

    [Header("Temporary Keyboard Test Controls")]
    [Tooltip("Remove this section once MenuManager is built and wired up.")]
    [SerializeField] private bool enableTestControls = true;
    [SerializeField] private KeyCode testNextSongKey = KeyCode.RightArrow;
    [SerializeField] private KeyCode testPreviousSongKey = KeyCode.LeftArrow;
    [SerializeField] private KeyCode testVolumeUpKey = KeyCode.Equals;   // "+" key
    [SerializeField] private KeyCode testVolumeDownKey = KeyCode.Minus;  // "-" key
    [SerializeField] private KeyCode testMuteToggleKey = KeyCode.M;

    private AudioSource audioSource;
    private int currentTrackIndex = 0;

    // The volume the visitor has actively chosen (0 to 1).
    // This is what Unmute restores, and what ducking returns to.
    private float userSelectedVolume;

    private bool isMuted = false;
    private bool isDucked = false;

    private Coroutine volumeTransitionCoroutine;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.loop = false; // we handle track-advance manually so we can go Next/Previous cleanly

        userSelectedVolume = defaultVolume;
        audioSource.volume = userSelectedVolume;
    }

    private void OnEnable()
    {
        VideoController.OnAnyVideoStarted += HandleVideoStarted;
        VideoController.OnAnyVideoStopped += HandleVideoStopped;
    }

    private void OnDisable()
    {
        VideoController.OnAnyVideoStarted -= HandleVideoStarted;
        VideoController.OnAnyVideoStopped -= HandleVideoStopped;
    }

    private void Start()
    {
        if (playlist.Count > 0)
        {
            PlayTrack(currentTrackIndex);
        }
    }

    private void Update()
    {
        // Auto-advance to the next track once the current one finishes.
        // We never call Pause() on this AudioSource ourselves, so
        // "isPlaying == false while a clip is assigned" reliably means
        // the clip reached its natural end.

        if (playlist.Count > 0 && audioSource.clip != null && !audioSource.isPlaying)
        {
            NextSong();
        }

        if (enableTestControls)
        {
            HandleTestControls();
        }
    }

    // ---------- Public API (called by MenuManager later, and by test controls now) ----------

    public void NextSong()
    {
        if (playlist.Count == 0)
            return;

        currentTrackIndex = (currentTrackIndex + 1) % playlist.Count;
        PlayTrack(currentTrackIndex);
    }

    public void PreviousSong()
    {
        if (playlist.Count == 0)
            return;

        currentTrackIndex = (currentTrackIndex - 1 + playlist.Count) % playlist.Count;
        PlayTrack(currentTrackIndex);
    }

    /// <summary>
    /// Sets the volume the visitor explicitly chose, e.g. from a menu slider.
    /// Value should be between 0 and 1.
    /// </summary>
    public void SetVolume(float newVolume)
    {
        userSelectedVolume = Mathf.Clamp01(newVolume);

        if (isMuted)
        {
            // Changing volume while muted implicitly unmutes,
            // matching how most media players behave.
            isMuted = false;
        }

        if (!isDucked)
        {
            audioSource.volume = userSelectedVolume;
        }
    }

    /// <summary>
    /// Exposes current mute state so MenuManager can swap the
    /// Mute/Unmute icon or label on a single toggle button.
    /// </summary>
    public bool IsMuted => isMuted;

    /// <summary>
    /// Mutes the background music. Does nothing if already muted.
    /// </summary>
    public void Mute()
    {
        if (isMuted)
            return;

        isMuted = true;

        if (!isDucked)
        {
            audioSource.volume = 0f;
        }
    }

    /// <summary>
    /// Unmutes the background music, restoring the visitor's chosen volume.
    /// Does nothing if not muted.
    /// </summary>
    public void Unmute()
    {
        if (!isMuted)
            return;

        isMuted = false;

        if (!isDucked)
        {
            audioSource.volume = userSelectedVolume;
        }
    }

    /// <summary>
    /// Flips between Mute and Unmute. Used by a single toggle button.
    /// </summary>
    public void ToggleMute()
    {
        if (isMuted)
            Unmute();
        else
            Mute();
    }

    // ---------- Track playback ----------

    private void PlayTrack(int index)
    {
        if (index < 0 || index >= playlist.Count)
            return;

        audioSource.clip = playlist[index];
        audioSource.Play();

        // Re-apply the correct volume (respects mute/duck state)
        audioSource.volume = isMuted ? 0f : (isDucked ? userSelectedVolume * duckedVolumeMultiplier : userSelectedVolume);
    }

    // ---------- Audio Ducking (triggered by VideoController events) ----------

    private void HandleVideoStarted()
    {
        isDucked = true;
        StartVolumeTransition(TargetDuckedVolume());
    }

    private void HandleVideoStopped()
    {
        isDucked = false;
        StartVolumeTransition(TargetRestoredVolume());
    }

    private float TargetDuckedVolume()
    {
        return isMuted ? 0f : userSelectedVolume * duckedVolumeMultiplier;
    }

    private float TargetRestoredVolume()
    {
        return isMuted ? 0f : userSelectedVolume;
    }

    private void StartVolumeTransition(float targetVolume)
    {
        if (volumeTransitionCoroutine != null)
        {
            StopCoroutine(volumeTransitionCoroutine);
        }
        volumeTransitionCoroutine = StartCoroutine(SmoothVolumeTransition(targetVolume));
    }

    private IEnumerator SmoothVolumeTransition(float targetVolume)
    {
        while (!Mathf.Approximately(audioSource.volume, targetVolume))
        {
            audioSource.volume = Mathf.MoveTowards(
                audioSource.volume,
                targetVolume,
                duckTransitionSpeed * Time.deltaTime
            );
            yield return null;
        }

        audioSource.volume = targetVolume;
        volumeTransitionCoroutine = null;
    }

    // ---------- Temporary keyboard test controls ----------
    // Remove this method (and the fields above) once MenuManager
    // is built and wired to the public API methods above.

    private void HandleTestControls()
    {
        if (Input.GetKeyDown(testNextSongKey))
            NextSong();

        if (Input.GetKeyDown(testPreviousSongKey))
            PreviousSong();

        if (Input.GetKeyDown(testVolumeUpKey))
            SetVolume(userSelectedVolume + 0.1f);

        if (Input.GetKeyDown(testVolumeDownKey))
            SetVolume(userSelectedVolume - 0.1f);

        if (Input.GetKeyDown(testMuteToggleKey))
            ToggleMute();
    }
}
