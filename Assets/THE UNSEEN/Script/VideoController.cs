using System;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// VideoController
///
/// PURPOSE:
/// Manages Play/Pause state for a single video screen inside the gallery,
/// and shows the correct icon depending on WHY the video is not playing:
///
/// - Before first play, or after the video finishes on its own  -> Play icon
/// - While actively playing                                     -> No icon
/// - Manually paused by the visitor mid-video                   -> Pause icon
///
/// WHAT IT MUST NOT DO:
/// Does NOT touch background music volume directly. It only raises
/// static events so a MusicManager can duck/restore audio on its own.
///
/// ATTACHED TO:
/// The video screen GameObject (the one with the VideoPlayer + Collider).
///
/// REQUIRED COMPONENTS:
/// - VideoPlayer (assign a Video Clip and a Render Texture on it)
/// </summary>
public class VideoController : MonoBehaviour, IInteractable
{
    private enum VideoState
    {
        Idle,      // not started yet, or finished on its own -> Play icon
        Playing,   // actively playing -> no icon
        Paused     // manually paused by the visitor -> Pause icon
    }

    [Header("Video")]
    [SerializeField] private VideoPlayer videoPlayer;

    [Header("Play / Pause Icons")]
    [SerializeField] private GameObject playIcon;   // Shown only in Idle state
    [SerializeField] private GameObject pauseIcon;  // Shown only in Paused state

    public static event Action OnAnyVideoStarted;
    public static event Action OnAnyVideoStopped;

    private VideoState state = VideoState.Idle;

    private void Awake()
    {
        SetState(VideoState.Idle);
    }

    private void OnEnable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached += HandleVideoFinishedNaturally;
    }

    private void OnDisable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached -= HandleVideoFinishedNaturally;
    }

    // ---------- IInteractable implementation ----------

    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void OnInteractPressed()
    {
        ToggleVideo();
    }

    // ---------- Video logic ----------

    public void ToggleVideo()
    {
        if (state == VideoState.Playing)
            PauseVideo();
        else
            PlayVideo();
    }

    public void PlayVideo()
    {
        if (videoPlayer == null || state == VideoState.Playing)
            return;

        videoPlayer.Play();
        SetState(VideoState.Playing);

        // Notify any listening system (e.g. MusicManager) to duck the music
        OnAnyVideoStarted?.Invoke();
    }

    /// <summary>
    /// Manual pause, triggered by the visitor (via OnInteractPressed).
    /// Shows the Pause icon, distinct from a video finishing on its own.
    /// </summary>
    public void PauseVideo()
    {
        if (videoPlayer == null || state != VideoState.Playing)
            return;

        videoPlayer.Pause();
        SetState(VideoState.Paused);

        // Notify any listening system to restore the music volume
        OnAnyVideoStopped?.Invoke();
    }

    /// <summary>
    /// Called automatically by VideoPlayer when the clip reaches its end
    /// on its own (the visitor did NOT press pause).
    /// </summary>
    private void HandleVideoFinishedNaturally(VideoPlayer vp)
    {
        SetState(VideoState.Idle);
        OnAnyVideoStopped?.Invoke();
    }

    private void SetState(VideoState newState)
    {
        state = newState;

        if (playIcon != null)
            playIcon.SetActive(state == VideoState.Idle);

        if (pauseIcon != null)
            pauseIcon.SetActive(state == VideoState.Paused);
    }
}