using System.Collections.Generic;
using UnityEngine;

public sealed class BoardAudio : MonoBehaviour
{
    [SerializeField] private AudioClip[] musicThemes;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.075f;
    [SerializeField, Range(0f, 1f)] private float cueVolume = 0.2f;
    [SerializeField, Range(0f, 3f)] private float correctAnswerVolumeScale = 1f;
    [SerializeField, Range(0f, 3f)] private float incorrectAnswerVolumeScale = 1.7f;
    [SerializeField, Range(0f, 1f)] private float traversalVolume = 0.24f;
    [SerializeField, Range(0f, 3f)] private float landingVolumeScale = 1f;
    [SerializeField, Range(0f, 3f)] private float winningVolumeScale = 1f;
    [SerializeField, Range(0f, 3f)] private float cardPickupVolumeScale = 1f;
    [SerializeField, Range(0f, 3f)] private float specialCardPickupVolumeScale = 1f;
    [SerializeField] private AudioClip cardPickup;
    [SerializeField] private AudioClip specialCardPickup;
    [SerializeField] private AudioClip correctAnswer;
    [SerializeField] private AudioClip incorrectAnswer;
    [SerializeField] private AudioClip traversal;
    [SerializeField] private AudioClip landing;
    [SerializeField] private AudioClip winning;

    private readonly List<AudioClip> remainingThemes = new();
    private readonly System.Random musicRandom = new();
    private AudioSource musicSource;
    private AudioSource[] cueSources;
    private AudioSource[] traversalSources;
    private AudioSource activeTraversal;
    private float musicLevel = 1f;
    private float effectsLevel = 1f;

    public void SetVolumeLevels(float music, float effects)
    {
        musicLevel = Mathf.Clamp01(music);
        effectsLevel = Mathf.Clamp01(effects);
        if (musicSource != null)
            musicSource.volume = musicVolume * musicLevel;

        if (cueSources == null)
            return;

        for (int i = 0; i < cueSources.Length; i++)
        {
            cueSources[i].volume = cueVolume * effectsLevel;
            traversalSources[i].volume = traversalVolume * effectsLevel;
        }
    }

    public void AttachPieces(Renderer[] pieces)
    {
        cueSources = new AudioSource[pieces.Length];
        traversalSources = new AudioSource[pieces.Length];
        string spatializer = AudioSettings.GetSpatializerPluginName();
        bool useSpatializer = !string.IsNullOrEmpty(spatializer) &&
            System.Array.IndexOf(AudioSettings.GetSpatializerPluginNames(), spatializer) >= 0;
        for (int i = 0; i < pieces.Length; i++)
        {
            GameObject piece = pieces[i].gameObject;
            cueSources[i] = CreateSource(piece, cueVolume * effectsLevel, useSpatializer);

            AudioSource source = CreateSource(piece, traversalVolume * effectsLevel, useSpatializer);
            source.clip = traversal;
            source.loop = true;
            traversalSources[i] = source;
        }
    }

    private void Start()
    {
        if (musicThemes == null || !System.Array.Exists(musicThemes, clip => clip != null))
            return;

        musicSource = CreateSource(gameObject, musicVolume * musicLevel, false);
        musicSource.spread = 140f;
        musicSource.minDistance = 2f;
        musicSource.maxDistance = 6f;
        PlayNextTheme();
    }

    private void Update()
    {
        if (musicSource != null && !AudioListener.pause && !musicSource.isPlaying)
            PlayNextTheme();
    }

    private void OnDisable()
    {
        StopTraversal();
        if (musicSource != null)
            musicSource.Stop();
    }

    public void PlayCardDraw(int player, bool special)
    {
        if (special)
            PlayCue(player, specialCardPickup, specialCardPickupVolumeScale);
        else
            PlayCue(player, cardPickup, cardPickupVolumeScale);
    }

    public void PlayAnswer(int player, bool correct)
    {
        if (correct)
            PlayCue(player, correctAnswer, correctAnswerVolumeScale);
        else
            PlayCue(player, incorrectAnswer, incorrectAnswerVolumeScale);
    }

    public void PlayLanding(int player, bool won)
    {
        StopTraversal();
        PlayCue(player, landing, landingVolumeScale);
        if (won)
            PlayCue(player, winning, winningVolumeScale);
    }

    public void UpdateTraversal(int player, float progress)
    {
        if (!isActiveAndEnabled || traversal == null)
            return;

        AudioSource source = traversalSources[player];
        source.pitch = Mathf.Lerp(0.85f, 1.2f, progress);
        if (activeTraversal == source)
            return;

        StopTraversal();
        activeTraversal = source;
        source.Play();
    }

    public void StopTraversal()
    {
        if (activeTraversal == null)
            return;

        activeTraversal.Stop();
        activeTraversal = null;
    }

    private void PlayCue(int player, AudioClip clip, float volumeScale)
    {
        if (isActiveAndEnabled && clip != null)
            cueSources[player].PlayOneShot(clip, volumeScale);
    }

    private void PlayNextTheme()
    {
        if (remainingThemes.Count == 0)
        {
            foreach (AudioClip theme in musicThemes)
            {
                if (theme != null && !remainingThemes.Contains(theme))
                    remainingThemes.Add(theme);
            }
        }

        int index = musicRandom.Next(remainingThemes.Count);
        if (remainingThemes.Count > 1 && remainingThemes[index] == musicSource.clip)
            index = (index + musicRandom.Next(1, remainingThemes.Count)) % remainingThemes.Count;

        musicSource.clip = remainingThemes[index];
        remainingThemes.RemoveAt(index);
        musicSource.Play();
    }

    private static AudioSource CreateSource(GameObject emitter, float volume, bool spatialize)
    {
        var source = emitter.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.volume = volume;
        source.spatialBlend = 1f;
        source.spatialize = spatialize;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 0.65f;
        source.maxDistance = 3f;
        return source;
    }
}
