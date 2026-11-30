using UnityEngine;
using UnityEngine.Audio;
using System.Collections;
using System.Collections.Generic;

public class SoundManager : MonoBehaviour {
    public static SoundManager Instance;

    [Header("Mixer")]
    public AudioMixer audioMixer;
    public AudioMixerGroup musicGroup;
    public AudioMixerGroup sfxGroup;


    [Header("Audio Sources")]
    public AudioSource musicSource;

    [Header("SFX Pool Settings")]
    public int sfxPoolSize = 8;
    private List<AudioSource> sfxPool;
    private List<AudioSource> sfxCharacterPool;
    public AudioClip sfxButton;
    public AudioClip popupOpen;

    [Header("Gameplay SFX")]
    [SerializeField] private AudioClip carRun;
    [SerializeField] private AudioClip carHit;
    [SerializeField] private AudioClip carPark;
    [SerializeField] private AudioClip guestEnter;
    [SerializeField] private AudioClip carFull;
    [SerializeField] private AudioClip specialCoin;
    [SerializeField] private AudioClip coneClear;
    [SerializeField] private AudioClip shuffle;
    [SerializeField] private AudioClip sort;
    [SerializeField] private AudioClip slotUnlock;
    [SerializeField] private AudioClip levelComplete;

    [SerializeField] List<AudioClip> bgMusic;
    public void PlayRandomMusic() {
        if (musicSource == null || bgMusic == null || bgMusic.Count == 0) return;

        AudioClip currentClip = musicSource.clip;
        List<AudioClip> choices = bgMusic.FindAll(clip => clip != null && clip != currentClip);
        if (choices.Count > 0) {
            PlayMusic(choices[Random.Range(0, choices.Count)]);
        } else if (currentClip != null && bgMusic.Contains(currentClip)) {
            musicSource.Stop();
            PlayMusic(currentClip);
        }
    }
    private bool sfxEnabled = true;
    private void Awake() {
        if (Instance == null) {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        } else {
            Destroy(gameObject);
            return;
        }
    }

    private void Start() {
        InitSfxPool();

        float savedMusic =
            PlayerPrefs.GetFloat(
                "Music",
                1f
            );

        float savedSfx =
            PlayerPrefs.GetFloat(
                "SFX",
                1f
            );

        SetMusicVolume(savedMusic);
        SetSFXVolume(savedSfx);
    }

    // ============================================
    // SFX POOL
    // ============================================
    private void InitSfxPool() {
        sfxPool = new List<AudioSource>();
        for (int i = 0; i < sfxPoolSize; i++) {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.outputAudioMixerGroup = sfxGroup;
            sfxPool.Add(src);
        }
    }


    private AudioSource GetFreeSFXSource(bool forceOverride = true) {
        if (sfxPool == null) return null;
        AudioSource free = sfxPool.Find(s => !s.isPlaying);

        if (free == null && forceOverride) {
            free = sfxPool[0];
            free.Stop();
        }

        return free;
    }
    private AudioSource GetFreeSFXCharacterSource(bool forceOverride = true) {
        if (sfxCharacterPool == null) return null;
        AudioSource free = sfxCharacterPool.Find(s => !s.isPlaying);
        if (free == null && forceOverride) {
            free = sfxCharacterPool[0];
            free.Stop();
        }

        return free;
    }

    // ============================================
    // MUSIC
    // ============================================
    public void PlayMusic(AudioClip clip, bool loop = true, float fadeTime = 1f) {
        if (clip == null || musicSource == null) return;
        if (musicSource.clip == clip && musicSource.isPlaying) return;

        StopAllCoroutines();
        musicSource.volume = 0.1f;
        StartCoroutine(FadeMusic(clip, fadeTime, loop));
    }
    private IEnumerator FadeMusic(AudioClip newClip, float fadeTime, bool loop) {
        // if (musicSource.isPlaying)
        // {
        //     for (float t = 0; t < fadeTime; t += Time.deltaTime)
        //     {
        //          = Mathf.Lerp(1f, 0f, t / fadeTime);
        //         yield return null;
        //     }
        // }
        // musicSource.volume = 0.2f;
        musicSource.clip = newClip;
        musicSource.loop = loop;
        musicSource.outputAudioMixerGroup = musicGroup;
        musicSource.Play();

        for (float t = 0; t < fadeTime; t += Time.deltaTime) {
            // musicSource.volume = Mathf.Lerp(0f, 1f, t / fadeTime);
            yield return null;
        }
    }

    // ============================================
    // SFX (GIỮ NGUYÊN TÊN HÀM)
    // ============================================
    public void PlaySFX(
    AudioClip clip,
    float volume = .75f
) {
        if (!sfxEnabled)
            return;

        if (clip == null)
            return;

        AudioSource src =
            GetFreeSFXSource();

        if (src == null)
            return;

        src.clip = clip;
        src.volume = volume;
        src.loop = false;
        src.Play();
    }

    public void DelayPlaySFX(float delay, AudioClip clip, float volume = 1f) {
        StartCoroutine(DelayPlaySFXCoroutine(delay, clip, volume));
    }
    IEnumerator DelayPlaySFXCoroutine(float delay, AudioClip clip, float volume) {
        yield return new WaitForSeconds(delay);
        PlaySFX(clip, volume);
    }
    public void PlayButtonClick(float volume = 1f) {
        PlaySFX(sfxButton, volume);
    }
    public void PlayPopupOpen(float volume = 1f) {
        PlaySFX(popupOpen, volume);
    }

    public void PlayCarRun() => PlaySFX(carRun, 0.4f);
    public void PlayCarHit() => PlaySFX(carHit, 0.55f);
    public void PlayCarPark() => PlaySFX(carPark, 0.3f);
    public void PlayGuestEnter() => PlaySFX(guestEnter, 0.25f);
    public void PlayCarFull() => PlaySFX(carFull, 0.55f);
    public void PlaySpecialCoin() => PlaySFX(specialCoin, 0.5f);
    public void PlayConeClear() => PlaySFX(coneClear, 0.55f);
    public void PlayShuffle() => PlaySFX(shuffle, 0.65f);
    public void PlaySort() => PlaySFX(sort, 0.55f);
    public void PlaySlotUnlock() => PlaySFX(slotUnlock, 0.55f);
    public void PlayLevelComplete() => PlaySFX(levelComplete, 0.85f);
    public void PlayRandomSFX(List<AudioClip> clips, float volume = 1f) {
        if (clips == null || clips.Count == 0) return;
        AudioClip clip = clips[Random.Range(0, clips.Count)];
        PlaySFX(clip, volume);
    }


    public void PlaySFXLoop(
    AudioClip clip,
    float volume = 1f
) {
        if (!sfxEnabled)
            return;

        if (clip == null)
            return;

        AudioSource src =
            GetFreeSFXSource();

        if (src == null)
            return;

        src.clip = clip;
        src.volume = volume;
        src.loop = true;
        src.Play();
    }


    public void StopSFX() {
        foreach (var src in sfxPool) {
            src.loop = false;
            src.Stop();
        }
    }

    public void PauseSfx(bool isPaused) {
        foreach (var src in sfxPool) {
            if (isPaused) src.Pause();
            else src.UnPause();
        }
    }

    public bool CheckSFX(AudioClip clip) {
        foreach (var src in sfxPool) {
            if (src.clip == clip && src.isPlaying)
                return true;
        }
        return false;
    }

    public void StopSFXImmedietaly() {
        foreach (var src in sfxPool) {
            src.Stop();
            src.loop = false;
        }
    }

    public void StopMusic() {
        musicSource.Stop();
    }
    public void ResumeMusic() {
        musicSource.Play();
    }
    // ============================================
    // VOLUME
    // ============================================
    public void SetMusicVolume(float value) {
        bool enabled =
            value > 0.01f;

        /*
         * Không gọi audioMixer.SetFloat().
         * Giữ nguyên độ lớn đã chỉnh trong AudioMixer.
         */
        PlayerPrefs.SetFloat(
            "Music",
            enabled ? 1f : 0f
        );

        PlayerPrefs.Save();

        if (musicSource != null) {
            musicSource.mute =
                !enabled;
        }
    }

    public void SetSFXVolume(float value) {
        sfxEnabled =
            value > 0.01f;

        PlayerPrefs.SetFloat(
            "SFX",
            sfxEnabled ? 1f : 0f
        );

        PlayerPrefs.Save();

        if (sfxPool == null)
            return;

        for (int i = 0; i < sfxPool.Count; i++) {
            AudioSource source =
                sfxPool[i];

            if (source == null)
                continue;

            source.mute =
                !sfxEnabled;
        }
    }

    public void PlaySfxFromResource(string clipName) {
        AudioClip clip = Resources.Load<AudioClip>("sfx/" + clipName);
        if (clip != null) PlaySFX(clip);
    }
    public AudioSource PlaySFXLoopHandle(AudioClip clip, float volume = 1f, bool forceOverride = true) {
        if (clip == null) return null;

        AudioSource src = GetFreeSFXSource(forceOverride);
        if (src == null) return null;

        src.clip = clip;
        src.volume = volume;
        src.loop = true;
        src.Play();
        return src;
    }
    public void StopSFXSource(AudioSource src) {
        if (src == null) return;
        src.loop = false;
        src.Stop();

    }
    public void StopSFXClip(AudioClip clip) {
        if (clip == null) return;
        foreach (var src in sfxPool) {
            if (src != null && src.isPlaying && src.clip == clip) {
                src.loop = false;
                src.Stop();
            }
        }
    }

    // Giam am luong nen Music
    public IEnumerator FadeMusicVolume(float targetVolume, float duration) {
        float current = musicSource.volume;
        float time = 0f;

        while (time < duration) {
            time += Time.deltaTime;
            musicSource.volume = Mathf.Lerp(current, targetVolume, time / duration);
            yield return null;
        }

        musicSource.volume = targetVolume;
    }
    public IEnumerator PlayWinSound(AudioClip winClip, float volume = 1f, float duckVolume = 0f) {
        // Lưu volume hiện tại
        float originalVolume = musicSource.volume;

        // Giảm nhạc nền
        yield return StartCoroutine(FadeMusicVolume(duckVolume, 0.3f));

        // Phát win sound
        AudioSource src = GetFreeSFXSource();
        src.volume = volume;
        src.clip = winClip;
        src.loop = false;
        src.Play();

        // Chờ phát xong
        yield return new WaitForSeconds(winClip.length);

        // Tăng lại đúng volume ban đầu
        yield return StartCoroutine(FadeMusicVolume(originalVolume, 0.5f));
    }
}
