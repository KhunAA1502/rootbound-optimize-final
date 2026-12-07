using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private AudioMixerGroup bgmMixerGroup;
    [SerializeField] private AudioMixerGroup sfxMixerGroup;

    [Header("BGM Settings")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField, Min(0f)] private float bgmFadeDuration = 0.5f;

    [Header("SFX Sources (Multiple Support)")]
    [SerializeField] private AudioSource[] sfxSources;

    private Coroutine bgmPlaybackCoroutine;
    private float bgmDefaultVolume = 1f;
    private float bgmTargetVolume = 1f;

    private const string MasterParam = "MasterVolume";
    private const string BgmParam = "BGMVolume";
    private const string SfxParam = "SFXVolume";
    private const float MinDb = -80f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (bgmSource != null)
        {
            bgmDefaultVolume = bgmSource.volume;
            bgmTargetVolume = bgmDefaultVolume;
        }

        LoadVolumeSettings();
    }

    public void LoadVolumeSettings()
    {
        float masterVolume = PlayerPrefs.GetFloat("MasterVolume", 1.0f);
        float bgmVolume = PlayerPrefs.GetFloat("BGMVolume", 0.8f);
        float sfxVolume = PlayerPrefs.GetFloat("SFXVolume", 0.8f);

        ResolveMixerGroups();
        RouteSources();
        UpdateMasterVolume(masterVolume);
        UpdateBGMVolume(bgmVolume);
        UpdateSFXVolume(sfxVolume);
    }

    public void UpdateMasterVolume(float volume)
    {
        SetMixerVolume(MasterParam, volume);
        PlayerPrefs.SetFloat("MasterVolume", volume);
        PlayerPrefs.Save();
    }

    public void UpdateBGMVolume(float volume)
    {
        SetMixerVolume(BgmParam, volume);
        PlayerPrefs.SetFloat("BGMVolume", volume);
        PlayerPrefs.Save();
    }

    public void UpdateSFXVolume(float volume)
    {
        SetMixerVolume(SfxParam, volume);
        PlayerPrefs.SetFloat("SFXVolume", volume);
        PlayerPrefs.Save();
    }

    public void RouteSourceToBgm(AudioSource source)
    {
        ResolveMixerGroups();
        if (source != null && bgmMixerGroup != null)
            source.outputAudioMixerGroup = bgmMixerGroup;
    }

    public void RouteSourceToSfx(AudioSource source)
    {
        ResolveMixerGroups();
        if (source != null && sfxMixerGroup != null)
            source.outputAudioMixerGroup = sfxMixerGroup;
    }

    public void RouteAllSceneSources()
    {
        ResolveMixerGroups();
        RouteSources();
    }

    public void PlayBGM(AudioClip clip, float zoneVolume = 1f)
    {
        if (clip == null)
        {
            Debug.LogWarning("[AudioManager] Cannot play BGM because the clip is missing.");
            return;
        }

        if (bgmSource == null)
        {
            Debug.LogWarning("[AudioManager] Cannot play BGM because no BGM AudioSource is assigned.");
            return;
        }

        if (bgmPlaybackCoroutine != null)
        {
            StopCoroutine(bgmPlaybackCoroutine);
            bgmPlaybackCoroutine = null;
            if (bgmSource.isPlaying)
                bgmSource.volume = bgmTargetVolume;
        }

        float targetVolume = bgmDefaultVolume * Mathf.Clamp01(zoneVolume);
        if (bgmSource.clip == clip && bgmSource.isPlaying)
        {
            if (!Mathf.Approximately(bgmTargetVolume, targetVolume))
            {
                bgmTargetVolume = targetVolume;
                bgmPlaybackCoroutine = StartCoroutine(FadeBGMSource(targetVolume));
            }

            return;
        }

        bgmPlaybackCoroutine = StartCoroutine(PlayBGMWhenLoaded(clip, targetVolume));
    }

    private IEnumerator PlayBGMWhenLoaded(AudioClip clip, float targetVolume)
    {
        if (clip.loadType != AudioClipLoadType.Streaming)
        {
            if (clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();

            while (clip.loadState == AudioDataLoadState.Loading)
                yield return null;

            if (clip.loadState != AudioDataLoadState.Loaded)
            {
                Debug.LogWarning($"[AudioManager] BGM '{clip.name}' failed to load.");
                bgmPlaybackCoroutine = null;
                yield break;
            }
        }

        if (bgmSource.isPlaying)
            yield return FadeBGMSource(0f);

        RouteSourceToBgm(bgmSource);
        bgmSource.Stop();
        bgmSource.clip = clip;
        bgmSource.loop = true;
        bgmTargetVolume = targetVolume;
        bgmSource.volume = 0f;
        bgmSource.Play();
        yield return FadeBGMSource(targetVolume);
        bgmPlaybackCoroutine = null;
    }

    private IEnumerator FadeBGMSource(float targetVolume)
    {
        float startVolume = bgmSource.volume;
        if (bgmFadeDuration <= 0f)
        {
            bgmSource.volume = targetVolume;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < bgmFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            bgmSource.volume = Mathf.Lerp(startVolume, targetVolume, elapsed / bgmFadeDuration);
            yield return null;
        }

        bgmSource.volume = targetVolume;
    }

    public void PlaySfxClipAtPoint(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null) return;

        ResolveMixerGroups();
        GameObject temporarySourceObject = new GameObject("Temporary SFX");
        temporarySourceObject.transform.position = position;
        AudioSource temporarySource = temporarySourceObject.AddComponent<AudioSource>();
        temporarySource.clip = clip;
        temporarySource.volume = volume;
        temporarySource.spatialBlend = 1f;
        temporarySource.outputAudioMixerGroup = sfxMixerGroup;
        temporarySource.Play();
        Destroy(temporarySourceObject, clip.length + 0.1f);
    }

    private void ResolveMixerGroups()
    {
        if (audioMixer == null)
            audioMixer = FindFirstObjectByType<AudioMixer>();

        if (audioMixer == null) return;

        if (bgmMixerGroup == null)
            bgmMixerGroup = FindMixerGroup("BGM");

        if (sfxMixerGroup == null)
            sfxMixerGroup = FindMixerGroup("SFX");
    }

    private AudioMixerGroup FindMixerGroup(string groupName)
    {
        AudioMixerGroup[] groups = audioMixer.FindMatchingGroups(groupName);
        return groups != null && groups.Length > 0 ? groups[0] : null;
    }

    private void RouteSources()
    {
        if (bgmSource != null)
            RouteSourceToBgm(bgmSource);

        if (sfxSources != null)
        {
            foreach (AudioSource source in sfxSources)
                RouteSourceToSfx(source);
        }

        AudioSource[] sceneSources = FindObjectsByType<AudioSource>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        foreach (AudioSource source in sceneSources)
        {
            if (source == null || source.outputAudioMixerGroup != null) continue;

            string name = source.gameObject.name;
            bool isBgm = name.IndexOf("BGM", System.StringComparison.OrdinalIgnoreCase) >= 0
                      || name.IndexOf("Music", System.StringComparison.OrdinalIgnoreCase) >= 0;

            if (isBgm)
                RouteSourceToBgm(source);
            else
                RouteSourceToSfx(source);
        }
    }

    private void SetMixerVolume(string parameterName, float normalizedVolume)
    {
        if (audioMixer == null) return;

        float db = normalizedVolume <= 0.0001f
            ? MinDb
            : Mathf.Log10(normalizedVolume) * 20f;

        audioMixer.SetFloat(parameterName, db);
    }
}
