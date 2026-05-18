using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Serialization;

public class AudioManager : Singleton<AudioManager>
{
    [Header("Music")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioMixerGroup musicMixer;
    
    [Header("SFX Pool")]
    [SerializeField] private int sfxPoolSize = 10;
    private List<AudioSource> sfxSources;
    private int nextSfxIndex = 0;

    [Header("Music Clips")]
    public AudioClip[] bg;
    
    [Header("SFX Clips")]
    public AudioMixerGroup sfxMixer;
    public AudioClip sfxButton;      
    public AudioClip sfxPopup;      
    public AudioClip sfxMove;       
    public AudioClip sfxCombatWin;  
    public AudioClip sfxCombatLose;
    public AudioClip sfxCollectItem;
    public AudioClip sfxCollectKey;  
    public AudioClip sfxVictory;     
    public AudioClip sfxDefeat;      
    
    public PlayerData AudioData { get; private set; }
    public bool IsMusicOn { get; private set; }
    public bool IsSoundOn { get; private set; }
    
    private int bgIndex;
    private CancellationTokenSource cts;
    
    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
        InitSfxPool();
    }

    private void Start()
    {
        AudioData = DataManager.Instance.PlayerData;

        musicSource.outputAudioMixerGroup = musicMixer;
        
        SetMusic(AudioData.IsMusicOn);
        SetSound(AudioData.IsSoundOn);

        if(bg.Length > 0)
            PlayMusics().Forget();
    }

    private void InitSfxPool()
    {
        sfxSources = new List<AudioSource>();
        for (int i = 0; i < sfxPoolSize; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = sfxMixer;
            sfxSources.Add(source);
        }
    }

    #region Music

    private async UniTask PlayMusics()
    {
        cts?.Cancel();
        cts?.Dispose();

        cts = new CancellationTokenSource();

        bgIndex = 0;

        try
        {
            while (!cts.Token.IsCancellationRequested)
            {
                var clip = bg[bgIndex];

                PlayMusic(clip, loop: false);
                
                int delayMs = Mathf.CeilToInt(clip.length * 1000f);

                await UniTask.Delay(delayMs, ignoreTimeScale: true, cancellationToken: cts.Token);
                
                bgIndex = (bgIndex + 1) % bg.Length;
            }
        }
        catch (OperationCanceledException)
        {
            
        }
    }
    
    public void PlayMusic(AudioClip clip, float volume = 1f, bool loop = true)
    {
        if (clip == null) return;
        musicSource.clip = clip;
        musicSource.volume = volume;
        musicSource.loop = loop;
        musicSource.Play();
    }

    public void StopMusic()
    {
        musicSource.Stop();
        cts?.Cancel();
        cts?.Dispose();
        cts = null;
    }
    
    #endregion

    #region SFX
    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        
        AudioSource source = GetNextSfxSource();
        source.clip = clip;
        source.volume = volume;
        source.loop = false;
        source.PlayOneShot(clip);
    }

    private AudioSource GetNextSfxSource()
    {
        var source = sfxSources[nextSfxIndex];
        nextSfxIndex = (nextSfxIndex + 1) % sfxSources.Count;
        return source;
    }

    public int PlaySFXStoppable(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return -1;

        int index = nextSfxIndex;
        AudioSource source = GetNextSfxSource();
        
        source.clip   = clip;
        source.volume = volume;
        source.loop   = false;
        source.Play();

        return index; 
    }
    
    public void StopSfx(int soundIndex = 0)
    {
        if (soundIndex < 0 || soundIndex >= sfxSources.Count) return;
        
        var source = sfxSources[soundIndex];
        source.Stop();
    }
    #endregion

    public void SetMusic(bool isOn)
    {
        IsMusicOn = isOn;
        AudioData.IsMusicOn = isOn;
        SetMusicMute(!isOn);
    }

    public void SetSound(bool isOn)
    {
        IsSoundOn = isOn;
        AudioData.IsSoundOn = isOn;
        SetSfxMute(!isOn);
    }

    private void SetMusicMute(bool mute)
    {
        musicSource.mute = mute;
    }

    private void SetSfxMute(bool mute)
    {
        foreach (var src in sfxSources)
            src.mute = mute;
    }
    
}
