using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("-------- 오디오 소스 --------")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource soundSource;

    [Header("-------- 배경음 --------")]
    [SerializeField] private AudioClip readyBGMClip;
    [SerializeField] private AudioClip ingameBGMClip;

    [Header("-------- 효과음 --------")]
    [SerializeField] private AudioClip buttonClickClip;
    [SerializeField] private AudioClip tilePlaceClip;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip loseClip;
    [SerializeField] private AudioClip drawClip;

    [Header("효과음 별 음량 배수")]
    public float currentMusicMultiplier = 0.6f;
    [SerializeField] private float readyBGMClipVolumeMultiplier = .6f;
    [SerializeField] private float ingameBGMClipVolumeMultiplier = 1f;
    [SerializeField] private float buttonClickVolumeMultiplier = 1f;
    [SerializeField] private float tilePlaceVolumeMultiplier = 1f;
    [SerializeField] private float winVolumeMultiplier = 1f;
    [SerializeField] private float loseVolumeMultiplier = 1f;
    [SerializeField] private float drawVolumeMultiplier = 1f;

    public float MusicVolume { get; private set; } = 0.5f;
    public float SoundVolume { get; private set; } = 1f;
    public bool MusicMuted { get; private set; } = false;
    public bool SoundMuted { get; private set; } = false;

    private const string musicVolumeKey = "SoundManager.MusicVolume";
    private const string soundVolumeKey = "SoundManager.SoundVolume";
    private const string musicMuteKey = "SoundManager.MusicMuted";
    private const string soundMuteKey = "SoundManager.SoundMuted";

    public event Action OnSoundFinished;

    public Coroutine playBGMAfterResultSoundCor;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (musicSource == null)
            Debug.LogError("[SoundManager] Music Source가 연결되지 않음. Inspector에서 AudioSource 컴포넌트 연결 요망");
        if (soundSource == null)
            Debug.LogError("[SoundManager] Sound Source가 연결되지 않음. Inspector에서 AudioSource 컴포넌트 연결 요망");

        LoadSettingFunc();
        ApplyMusicVolumeFunc();
        ApplySoundVolumeFunc();
    }

    public void StopBGMFunc()
    {
        if (musicSource != null && musicSource.isPlaying)
            musicSource.Stop();
    }

    public void StopResultSoundFunc()
    {
        if (playBGMAfterResultSoundCor != null)
        {
            StopCoroutine(playBGMAfterResultSoundCor);
            playBGMAfterResultSoundCor = null;
        }
    }

    

    public void SaveSettingFunc()
    {
        PlayerPrefs.SetFloat(musicVolumeKey, MusicVolume);
        PlayerPrefs.SetFloat(soundVolumeKey, SoundVolume);
        PlayerPrefs.SetInt(musicMuteKey, MusicMuted ? 1 : 0);
        PlayerPrefs.SetInt(soundMuteKey, SoundMuted ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void LoadSettingFunc()
    {
        MusicVolume = PlayerPrefs.GetFloat(musicVolumeKey, .5f);
        SoundVolume = PlayerPrefs.GetFloat(soundVolumeKey, 1f);
        MusicMuted = PlayerPrefs.GetInt(musicMuteKey, 0) == 1;
        SoundMuted = PlayerPrefs.GetInt(soundMuteKey, 0) == 1;
    }

    public void SetMusicVolumeFunc(float vol)
    {
        MusicVolume = Mathf.Clamp01(vol);
        ApplyMusicVolumeFunc();
    }

    public void SetSoundVolumeFunc(float vol)
    {
        SoundVolume = Mathf.Clamp01(vol);
        ApplySoundVolumeFunc();
    }

    public void SetMusicMuteFunc(bool isMute)
    {
        MusicMuted = isMute;
        ApplyMusicVolumeFunc();
    }

    public void SetSoundMuteFunc(bool isMute)
    {
        SoundMuted = isMute;
        ApplySoundVolumeFunc();
    }

    void ApplyMusicVolumeFunc()
    {
        if (musicSource == null) return;
        if (musicSource.clip != null)
            currentMusicMultiplier = musicSource.clip == readyBGMClip ? readyBGMClipVolumeMultiplier : ingameBGMClipVolumeMultiplier;
        musicSource.volume = MusicMuted ? 0f : MusicVolume * currentMusicMultiplier;
    }

    void ApplySoundVolumeFunc()
    {
        if (soundSource != null)
            soundSource.volume = SoundMuted ? 0f : SoundVolume;
    }

    public void PlayButtonClickFunc() => PlaySoundFunc(buttonClickClip, buttonClickVolumeMultiplier);
    public void PlayTilePlaceFunc() => PlaySoundFunc(tilePlaceClip, tilePlaceVolumeMultiplier);
    public void PlayWinFunc() => PlaySoundFunc(winClip, winVolumeMultiplier);
    public void PlayLoseFunc() => PlaySoundFunc(loseClip, loseVolumeMultiplier);
    public void PlayDrawFunc() => PlaySoundFunc(drawClip, drawVolumeMultiplier);
    public void PlayReadyBGMFunc() => PlayMusicFunc(readyBGMClip, readyBGMClipVolumeMultiplier);
    public void PlayIngameBGMFunc() => PlayMusicFunc(ingameBGMClip, ingameBGMClipVolumeMultiplier);

    public void PlaySoundThenBGMFunc(LocalResultType localResult)
    {
        playBGMAfterResultSoundCor = StartCoroutine(PlaySoundThenBGM(localResult));
    }

    public IEnumerator PlaySoundThenBGM(LocalResultType localResult)
    {
        StopBGMFunc();
        AudioClip clip = null;
        switch (localResult)
        {
            case LocalResultType.Win:
                PlayWinFunc();
                clip = winClip;
                break;
            case LocalResultType.Lose:
                PlayLoseFunc();
                clip = loseClip;
                break;
            case LocalResultType.Draw:
                PlayDrawFunc();
                clip = drawClip;
                break;
        }
        if (clip != null)
            yield return new WaitForSeconds(clip.length);
        PlayReadyBGMFunc();
        OnSoundFinished?.Invoke();
    }


    private void PlaySoundFunc(AudioClip clip, float volMulti = 1f)
    {
        if (!clip || !soundSource || SoundMuted) return;

        float finalVol = Mathf.Clamp01(SoundVolume * volMulti);
        soundSource.PlayOneShot(clip, finalVol);
    }

    private void PlayMusicFunc(AudioClip clip, float volMulti = 1f)
    {
        if (!clip || !musicSource) return;
        if (musicSource.isPlaying && musicSource.clip == clip) return;

        float finalVol = Mathf.Clamp01(MusicVolume * volMulti);

        StopBGMFunc();
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.volume = MusicMuted ? 0f : finalVol;
        musicSource.Play();
    }

}
