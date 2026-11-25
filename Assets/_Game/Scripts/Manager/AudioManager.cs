using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Shared;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : Singleton<AudioManager>
{
    [Serializable]
    private class EnemyAudioProfile
    {
        public string profileId = "default_enemy";
        public AudioClip[] attackClips;
        public AudioClip[] dieClips;
        public AudioClip[] hitClips;
    }

    [Serializable]
    private class WeaponAttackAudioProfile
    {
        public WeaponType weaponType = WeaponType.Unarmed;
        public AudioClip[] attackClips;
    }

    [Header("Music")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioMixerGroup musicMixer;
    
    [Header("SFX Pool")]
    [SerializeField] private int sfxPoolSize = 10;
    private List<AudioSource> sfxSources;
    private int nextSfxIndex = 0;
    private AudioSource movementLoopSource;
    private float movementLoopBaseVolume = 1f;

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
    public AudioClip sfxUseBooster;
    public AudioClip sfxGetPoint;
    public AudioClip sfxMaleBossRoar;
    public AudioClip sfxFemaleBossRoar;
    public AudioClip sfxClaimItem;
    public AudioClip sfxOpenChest;
    public AudioClip sfxMeteor;
    public AudioClip sfxCoinFly;
    public AudioClip sfxRunning;
    public AudioClip sfxTapTing;
    public AudioClip sfxTapValid;
    public AudioClip sfxBuy;
    public AudioClip sfxTeleport;
    public AudioClip sfxDoorOpen;
    public AudioClip sfxCoinAppear;
    public AudioClip sfxSwordBooster;
    public AudioClip sfxSmokePoof;
    public AudioClip sfx_princess_happy;
    public AudioClip sfx_princess_cry;
    public AudioClip sfx_playerDance;

    [Header("Gameplay - Player")]
    [SerializeField] private AudioClip playerDieClip;
    [SerializeField] private AudioClip[] playerHurtClips;
    [SerializeField] private WeaponAttackAudioProfile[] playerAttackProfiles;

    [Header("Gameplay - Enemy Profiles")]
    [SerializeField] private EnemyAudioProfile[] enemyAudioProfiles;
    [SerializeField] private AudioClip[] defaultEnemyAttackClips;
    [SerializeField] private AudioClip[] defaultEnemyDieClips;
    [SerializeField] private AudioClip[] defaultEnemyHitClips;

    public float MusicVolume { get; private set; } = 1f;
    public float SoundVolume { get; private set; } = 1f;
    public bool IsMusicOn => MusicVolume > 0f;
    public bool IsSoundOn => SoundVolume > 0f;
    
    private int bgIndex;
    private CancellationTokenSource cts;
    private CancellationTokenSource resultMusicCts;
    private float musicBaseVolume = 1f;
    
    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
        InitSfxPool();
    }

    private void Start()
    {
        var playerData = DataManager.Instance.PlayerData;

        musicSource.outputAudioMixerGroup = musicMixer;

        SetMusic(playerData.MusicVolume);
        SetSound(playerData.SoundVolume);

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

        movementLoopSource = gameObject.AddComponent<AudioSource>();
        movementLoopSource.playOnAwake = false;
        movementLoopSource.loop = true;
        movementLoopSource.outputAudioMixerGroup = sfxMixer;
    }

    #region Music

    private async UniTask PlayMusics(int startIndex = 0)
    {
        cts?.Cancel();
        cts?.Dispose();

        cts = new CancellationTokenSource();

        bgIndex = startIndex;

        try
        {
            while (!cts.Token.IsCancellationRequested)
            {
                var clip = bg[bgIndex];

                PlayMusic(clip, volume: 0.9f, loop: false);
                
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
        musicBaseVolume = Mathf.Clamp01(volume);
        musicSource.clip = clip;
        musicSource.volume = musicBaseVolume * MusicVolume;
        musicSource.loop = loop;
        musicSource.Play();
    }

    public void StopMusic()
    {
        CancelResultMusicWait();
        musicSource.Stop();
        cts?.Cancel();
        cts?.Dispose();
        cts = null;
    }

    // Dừng nhạc nền, phát nhạc kết quả (win...) trên kênh nhạc, không lặp.
    public void PlayResultMusic(AudioClip clip)
    {
        if (clip == null) return;
        StopMusic();
        PlayMusic(clip, loop: false);
        ResumeBackgroundAfterResultMusicAsync(clip).Forget();
    }

    private async UniTaskVoid ResumeBackgroundAfterResultMusicAsync(AudioClip clip)
    {
        resultMusicCts = new CancellationTokenSource();
        var token = resultMusicCts.Token;

        try
        {
            int delayMs = Mathf.CeilToInt(clip.length * 1000f);
            await UniTask.Delay(delayMs, ignoreTimeScale: true, cancellationToken: token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        ResumeBackgroundMusic();
    }

    private void CancelResultMusicWait()
    {
        resultMusicCts?.Cancel();
        resultMusicCts?.Dispose();
        resultMusicCts = null;
    }

    // Dừng nhạc kết quả nếu còn chạy, phát lại nhạc nền từ bài đang dở.
    public void ResumeBackgroundMusic()
    {
        CancelResultMusicWait();
        if (cts != null || bg == null || bg.Length == 0) return;
        musicSource.Stop();
        PlayMusics(bgIndex).Forget();
    }
    
    #endregion

    #region SFX
    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        if (SoundVolume <= 0f) return;
        
        AudioSource source = GetNextSfxSource();
        source.clip = clip;
        source.volume = Mathf.Clamp01(volume) * SoundVolume;
        source.loop = false;

        source.PlayOneShot(clip);
    }

    private AudioSource GetNextSfxSource()
    {
        var source = sfxSources[nextSfxIndex];
        nextSfxIndex = (nextSfxIndex + 1) % sfxSources.Count;
        return source;
    }

    public int PlaySFXStoppable(AudioClip clip, float volume = 1f, bool loop = false)
    {
        if (clip == null) return -1;
        if (SoundVolume <= 0f) return -1;

        int index = nextSfxIndex;
        AudioSource source = GetNextSfxSource();
        
        source.clip   = clip;
        source.volume = Mathf.Clamp01(volume) * SoundVolume;
        source.loop   = loop;
        source.Play();

        return index; 
    }
    
    public void StopSfx(int soundIndex = 0)
    {
        if (soundIndex < 0 || soundIndex >= sfxSources.Count) return;
        
        var source = sfxSources[soundIndex];
        source.Stop();
    }

    public void PlayMovementLoop(AudioClip clip, float volume = 1f)
    {
        if (clip == null || movementLoopSource == null) return;

        movementLoopBaseVolume = Mathf.Clamp01(volume);
        movementLoopSource.volume = movementLoopBaseVolume * SoundVolume;

        if (movementLoopSource.isPlaying && movementLoopSource.clip == clip) return;

        movementLoopSource.clip = clip;
        movementLoopSource.Play();
    }

    public void StopMovementLoop()
    {
        if (movementLoopSource != null)
            movementLoopSource.Stop();
    }
    #endregion

    #region Gameplay Audio API
    public void PlayPlayerAttack(WeaponType weaponType, float volume = 1f)
    {
        var profile = FindPlayerAttackProfile(weaponType);
        var clip = GetRandomClip(profile?.attackClips);
        if (clip != null) PlaySFX(clip, volume);
    }

    public void PlayPlayerHurt(float volume = 1f)
    {
        var clip = GetRandomClip(playerHurtClips);
        if (clip != null) PlaySFX(clip, volume);
    }

    public void PlayPlayerDie(float volume = 1f)
    {
        if (playerDieClip != null) PlaySFX(playerDieClip, volume);
    }

    public void PlayEnemyAttack(string audioProfileId, float volume = 1f)
    {
        var profile = FindEnemyProfile(audioProfileId);
        var clip = GetRandomClip(profile?.attackClips) ?? GetRandomClip(defaultEnemyAttackClips);
        if (clip != null) PlaySFX(clip, volume);
    }

    public void PlayEnemyDie(string audioProfileId, float volume = 1f)
    {
        var profile = FindEnemyProfile(audioProfileId);
        var clip = GetRandomClip(profile?.dieClips) ?? GetRandomClip(defaultEnemyDieClips);
        if (clip != null) PlaySFX(clip, volume);
    }
    
    public void PlayEnemyHit(string audioProfileId, float volume = 1f)
    {
        var profile = FindEnemyProfile(audioProfileId);
        var clip = GetRandomClip(profile?.hitClips) ?? GetRandomClip(defaultEnemyHitClips);
        if (clip != null) PlaySFX(clip, volume);
    }

    private EnemyAudioProfile FindEnemyProfile(string profileId)
    {
        if (enemyAudioProfiles == null || enemyAudioProfiles.Length == 0) return null;
        var key = string.IsNullOrWhiteSpace(profileId) ? "default_enemy" : profileId;

        foreach (var p in enemyAudioProfiles)
        {
            if (p == null || string.IsNullOrWhiteSpace(p.profileId)) continue;
            if (string.Equals(p.profileId, key, StringComparison.OrdinalIgnoreCase))
                return p;
        }

        return null;
    }

    private WeaponAttackAudioProfile FindPlayerAttackProfile(WeaponType weaponType)
    {
        if (playerAttackProfiles == null || playerAttackProfiles.Length == 0) return null;

        foreach (var p in playerAttackProfiles)
        {
            if (p != null && p.weaponType == weaponType)
                return p;
        }

        return null;
    }

    private static AudioClip GetRandomClip(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return null;

        int validCount = 0;
        for (int i = 0; i < clips.Length; i++)
            if (clips[i] != null) validCount++;

        if (validCount == 0) return null;

        int target = UnityEngine.Random.Range(0, validCount);
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] == null) continue;
            if (target == 0) return clips[i];
            target--;
        }

        return null;
    }
    #endregion

    public void SetMusic(float volume)
    {
        MusicVolume = Mathf.Clamp01(volume);
        DataManager.Instance?.SetMusicVolume(MusicVolume);

        if (musicSource != null)
        {
            musicSource.mute = false;
            musicSource.volume = musicBaseVolume * MusicVolume;
        }
    }

    public void SetSound(float volume)
    {
        SoundVolume = Mathf.Clamp01(volume);
        DataManager.Instance?.SetSoundVolume(SoundVolume);

        foreach (var src in sfxSources)
        {
            if (src == null) continue;
            src.mute = false;
            src.volume = SoundVolume;
        }

        if (movementLoopSource != null)
            movementLoopSource.volume = movementLoopBaseVolume * SoundVolume;
    }

    public void SetMusic(bool isOn) => SetMusic(isOn ? 1f : 0f);

    public void SetSound(bool isOn) => SetSound(isOn ? 1f : 0f);
    
}
