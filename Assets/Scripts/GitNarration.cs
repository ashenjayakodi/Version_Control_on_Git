using System.Collections.Generic;
using UnityEngine;

// Bundled speech clips work in both the editor and Android, with no online speech service.
public sealed class GitNarration : MonoBehaviour
{
    public static readonly string[] ClipKeys = {
        "Intro", "Scan", "Placed", "Commit", "Branch", "Switch", "Merge", "NothingToMerge",
        "Conflict", "Resolved", "Reset", "Question1", "Question2", "Question3", "Question4",
        "Question5", "Answer1", "Answer2", "Answer3", "Answer4", "Answer5", "QuizComplete",
        "Lesson1", "Lesson2", "Lesson3", "Lesson4", "Lesson5", "Lesson6", "Lesson7", "Lesson8", "Lesson9", "Lesson10"
    };
    const string MutePreference = "GitAR.NarrationMuted";
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    AudioSource speaker;
    AudioClip currentClip;
    public bool Muted { get; private set; }
    public string CurrentClipKey { get; private set; }
    public bool CanReplay => currentClip && !Muted;
    public bool IsSpeaking => speaker && speaker.isPlaying;

    void Awake()
    {
        speaker = gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.loop = false;
        speaker.spatialBlend = 0f;
        speaker.volume = 0.85f;
        Muted = PlayerPrefs.GetInt(MutePreference, 0) == 1;
    }
    public void Play(string key)
    {
        Stop(); // Rapid button presses never queue overlapping explanations.
        CurrentClipKey = key;
        if (!clips.TryGetValue(key, out currentClip))
        {
            currentClip = Resources.Load<AudioClip>("Narration/" + key);
            clips[key] = currentClip;
        }
        if (!currentClip)
        {
            Debug.LogWarning("Missing narration clip: " + key);
            return;
        }
        if (!Muted) { speaker.clip = currentClip; speaker.Play(); }
    }
    public void Replay()
    {
        if (!CanReplay) return;
        speaker.Stop(); speaker.clip = currentClip; speaker.Play();
    }
    public void ToggleMute()
    {
        Muted = !Muted;
        if (Muted) Stop();
        PlayerPrefs.SetInt(MutePreference, Muted ? 1 : 0);
        PlayerPrefs.Save();
    }
    public void Stop() { if (speaker) speaker.Stop(); }
    void OnDisable() { Stop(); }
}
