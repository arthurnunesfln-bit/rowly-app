using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class AudioController : MonoBehaviour
{
    public static AudioController Instance;

    [Header("Catalogs")]
    [SerializeField] private BgmCatalog bgmCatalog;
    [SerializeField] private SfxCatalog sfxCatalog;

    [Header("BGM Settings")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private float bgmFadeDuration = 1f;

    [Header("SFX Settings")]
    [SerializeField] private int sfxPoolSize = 8;

    private List<AudioSource> _sfxPool = new ();
    private int _sfxIndex = 0;
    private Coroutine _bgmRoutine;
    private string _lastBgmKey;
    private Coroutine _stopSfxRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < sfxPoolSize; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            _sfxPool.Add(src);
        }
    }

    // ========== BGM PUBLIC API ==========

    public void PlayBGM(string key)
    {
        // Permitir recomeçar o mesmo BGM se o source não estiver tocando
        if (key == _lastBgmKey && bgmSource != null && bgmSource.isPlaying)
            return;

        _lastBgmKey = key;

        if (!bgmCatalog || !bgmCatalog.TryGet(key, out var entry)) return;

        if (_bgmRoutine != null) StopCoroutine(_bgmRoutine);
        _bgmRoutine = StartCoroutine(PlayBgmWithFade(entry.clip, entry.volume, entry.loop));
    }

    public void PlayMenuBGM() => PlayBGM("menu");

    public void PlayVictoryBGM() => PlayBGM("victory");

    public void PlayRaceBGM(ChallengeId difficulty)
    {
        string key = difficulty switch
        {
            ChallengeId.Easy => "easy",
            ChallengeId.Medium => "medium",
            ChallengeId.Hard => "hard",
            _ => "medium"
        };

        PlayBGM(key);
    }

    public void StopBGM(bool fadeOut = true)
    {
        if (!bgmSource) return;

        if (_bgmRoutine != null) StopCoroutine(_bgmRoutine);
        _bgmRoutine = fadeOut ? StartCoroutine(FadeOutAndStop()) : null;

        if (!fadeOut) bgmSource.Stop();
    }

    // ========== SFX PUBLIC API ==========

    public void PlaySFX(string key, float volume = 1f)
    {
        if (!sfxCatalog || !sfxCatalog.TryGet(key, out var clip) || clip == null) return;

        var src = _sfxPool[_sfxIndex];
        _sfxIndex = (_sfxIndex + 1) % _sfxPool.Count;

        src.pitch = 1f;
        src.volume = volume;
        src.spatialBlend = 0f;
        src.PlayOneShot(clip);
    }

    // ========== BGM FADE COROUTINES ==========

    private IEnumerator PlayBgmWithFade(AudioClip clip, float targetVolume, bool loop)
    {
        if (bgmSource.isPlaying)
        {
            float t = 0f;
            float startVol = bgmSource.volume;

            while (t < bgmFadeDuration)
            {
                t += Time.unscaledDeltaTime;
                bgmSource.volume = Mathf.Lerp(startVol, 0f, t / bgmFadeDuration);
                yield return null;
            }

            bgmSource.Stop();
        }

        bgmSource.clip = clip;
        bgmSource.volume = 0f;
        bgmSource.loop = loop;
        bgmSource.Play();

        float tIn = 0f;
        while (tIn < bgmFadeDuration)
        {
            tIn += Time.unscaledDeltaTime;
            bgmSource.volume = Mathf.Lerp(0f, targetVolume, tIn / bgmFadeDuration);
            yield return null;
        }

        bgmSource.volume = targetVolume;
    }

    private IEnumerator FadeOutAndStop()
    {
        float startVol = bgmSource.volume;
        float t = 0f;

        while (t < bgmFadeDuration)
        {
            t += Time.unscaledDeltaTime;
            bgmSource.volume = Mathf.Lerp(startVol, 0f, t / bgmFadeDuration);
            yield return null;
        }

        bgmSource.Stop();
        bgmSource.volume = startVol;
    }

    public void StopAllSFX(float fadeDuration = 0.08f)
    {
        if (_stopSfxRoutine != null)
            StopCoroutine(_stopSfxRoutine);

        _stopSfxRoutine = StartCoroutine(CoStopAllSFX(fadeDuration));
    }

    private IEnumerator CoStopAllSFX(float fadeDuration)
    {
        float t = 0f;
        List<AudioSource> playing = new ();

        foreach (var s in _sfxPool)
            if (s.isPlaying)
                playing.Add(s);

        while (t < fadeDuration)
        {
            float k = 1f - (t / fadeDuration);
            foreach (var s in playing)
                s.volume = k;
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        foreach (var s in playing)
        {
            s.Stop();
            s.volume = 1f;
        }

        _stopSfxRoutine = null;
    }
}
