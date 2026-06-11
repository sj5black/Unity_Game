using UnityEngine;

public sealed class GameAudioController : MonoBehaviour
{
    public static GameAudioController Instance { get; private set; }

    const string ResourceRoot = "Audio/";

    [SerializeField] AudioClip bgm;
    [SerializeField] AudioClip victoryMusic;
    [SerializeField] AudioClip jumpSfx;
    [SerializeField] AudioClip landSfx;
    [SerializeField] AudioClip footstepSfx;
    [SerializeField] AudioClip healthPickupSfx;
    [SerializeField] float bgmVolume = 0.42f;
    [SerializeField] float sfxVolume = 0.75f;
    [SerializeField] float victoryVolume = 0.85f;
    [SerializeField] float footstepInterval = 0.26f;
    [SerializeField] Vector2 footstepPitchRange = new(0.92f, 1.08f);

    AudioSource _bgmSource;
    AudioSource _sfxSource;
    AudioSource _fanfareSource;
    float _footstepTimer;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        LoadClips();
        CreateSources();
    }

    void OnEnable()
    {
        GameManager.GameCleared += OnGameCleared;
        GameManager.GameFailed += OnGameFailed;
    }

    void OnDisable()
    {
        GameManager.GameCleared -= OnGameCleared;
        GameManager.GameFailed -= OnGameFailed;
    }

    void Start()
    {
        PlayBgm();
    }

    void LoadClips()
    {
        if (bgm == null) bgm = Resources.Load<AudioClip>(ResourceRoot + "bgm_casual");
        if (victoryMusic == null) victoryMusic = Resources.Load<AudioClip>(ResourceRoot + "music_victory");
        if (jumpSfx == null) jumpSfx = Resources.Load<AudioClip>(ResourceRoot + "sfx_jump");
        if (landSfx == null) landSfx = Resources.Load<AudioClip>(ResourceRoot + "sfx_land");
        if (footstepSfx == null) footstepSfx = Resources.Load<AudioClip>(ResourceRoot + "sfx_footstep");
        if (healthPickupSfx == null) healthPickupSfx = Resources.Load<AudioClip>(ResourceRoot + "sfx_health_pickup");
    }

    void CreateSources()
    {
        _bgmSource = gameObject.AddComponent<AudioSource>();
        _bgmSource.loop = true;
        _bgmSource.playOnAwake = false;
        _bgmSource.volume = bgmVolume;

        _sfxSource = gameObject.AddComponent<AudioSource>();
        _sfxSource.loop = false;
        _sfxSource.playOnAwake = false;
        _sfxSource.volume = sfxVolume;

        _fanfareSource = gameObject.AddComponent<AudioSource>();
        _fanfareSource.loop = false;
        _fanfareSource.playOnAwake = false;
        _fanfareSource.ignoreListenerPause = true;
        _fanfareSource.volume = victoryVolume;
    }

    public void PlayBgm()
    {
        if (bgm == null || _bgmSource == null)
            return;

        _bgmSource.clip = bgm;
        if (!_bgmSource.isPlaying)
            _bgmSource.Play();
    }

    public void StopBgm()
    {
        if (_bgmSource != null)
            _bgmSource.Stop();
    }

    public void PlayJump()
    {
        PlaySfx(jumpSfx, 1f);
    }

    public void PlayLand()
    {
        PlaySfx(landSfx, 1f);
    }

    public void PlayHealthPickup()
    {
        PlaySfx(healthPickupSfx, Random.Range(0.98f, 1.04f), 0.9f);
    }

    public void UpdateMovementSfx(float horizontalSpeed, bool grounded)
    {
        if (!grounded || Mathf.Abs(horizontalSpeed) < 0.15f || footstepSfx == null)
        {
            _footstepTimer = 0f;
            return;
        }

        _footstepTimer -= Time.deltaTime;
        if (_footstepTimer > 0f)
            return;

        _footstepTimer = footstepInterval;
        var pitch = Random.Range(footstepPitchRange.x, footstepPitchRange.y);
        PlaySfx(footstepSfx, pitch, 0.55f);
    }

    void PlaySfx(AudioClip clip, float pitch, float volumeScale = 1f)
    {
        if (clip == null || _sfxSource == null)
            return;

        _sfxSource.pitch = pitch;
        _sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    void OnGameCleared(float _)
    {
        StopBgm();
        if (victoryMusic == null || _fanfareSource == null)
            return;

        _fanfareSource.clip = victoryMusic;
        _fanfareSource.Play();
    }

    void OnGameFailed(float _)
    {
        if (_bgmSource != null)
            _bgmSource.volume = bgmVolume * 0.35f;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
