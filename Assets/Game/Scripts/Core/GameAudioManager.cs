using UnityEngine;

public sealed class GameAudioManager : MonoBehaviour
{
    public static GameAudioManager Instance { get; private set; }

    [Header("Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Clips: Standard, Ice, Lightning, Fire, Void")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] private AudioClip[] spellCastClips = new AudioClip[5];
    [SerializeField] private AudioClip[] spellImpactClips = new AudioClip[5];

    [Header("Clips: Raider, Runner, Brute, Boss")]
    [SerializeField] private AudioClip[] goblinGruntClips = new AudioClip[4];

    [Header("Mix")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = .16f;
    [SerializeField, Range(0f, 1f)] private float effectsVolume = .065f;

    private float nextGruntAt;

    private const string MusicVolumeKey = "WizardTowerDefense.MusicVolume";
    private const string EffectsVolumeKey = "WizardTowerDefense.EffectsVolume";

    public float MusicVolume => musicVolume;
    public float EffectsVolume => effectsVolume;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, musicVolume);
        effectsVolume = PlayerPrefs.GetFloat(EffectsVolumeKey, effectsVolume);
        if (transform.parent == null) DontDestroyOnLoad(gameObject);
        if (musicSource == null) musicSource = GetComponent<AudioSource>();
        if (sfxSource == null)
        {
            AudioSource[] sources = GetComponents<AudioSource>();
            sfxSource = sources.Length > 1 ? sources[1] : gameObject.AddComponent<AudioSource>();
        }

        if (musicSource != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            musicSource.volume = musicVolume;
            if (backgroundMusic != null) musicSource.Play();
        }

        if (sfxSource != null)
        {
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.volume = effectsVolume;
        }
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        if (musicSource != null) musicSource.volume = musicVolume;
        PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
        PlayerPrefs.Save();
    }

    public void SetEffectsVolume(float value)
    {
        effectsVolume = Mathf.Clamp01(value);
        if (sfxSource != null) sfxSource.volume = effectsVolume;
        PlayerPrefs.SetFloat(EffectsVolumeKey, effectsVolume);
        PlayerPrefs.Save();
    }

    public void PlaySpellCast(WizardKind kind) => Play(spellCastClips, (int)kind, .72f);

    public void PlaySpellImpact(WizardKind kind, float volumeScale = .65f)
        => Play(spellImpactClips, (int)kind, volumeScale);

    public void PlayGoblinGrunt(GoblinKind kind)
    {
        if (Time.time < nextGruntAt) return;
        nextGruntAt = Time.time + Random.Range(1.1f, 1.7f);
        Play(goblinGruntClips, (int)kind, kind == GoblinKind.Boss ? .62f : .42f);
    }

    private void Play(AudioClip[] clips, int index, float scale)
    {
        if (sfxSource == null || clips == null || index < 0 || index >= clips.Length || clips[index] == null) return;
        sfxSource.PlayOneShot(clips[index], scale);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
