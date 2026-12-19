using UnityEngine;

[DefaultExecutionOrder(-10)]
[DisallowMultipleComponent]
public sealed class AudioManager : MonoBehaviour
{
    [SerializeField] private PingPongBall ball;
    [SerializeField] private MatchScore match;
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioSource music;
    [SerializeField] private AudioClip racket;
    [SerializeField] private AudioClip table;
    [SerializeField] private AudioClip net;
    [SerializeField] private AudioClip point;
    [SerializeField] private AudioClip matchPoint;
    [SerializeField] private AudioClip victory;
    [SerializeField] private AudioClip menuMusic, setupMusic, gameplayMusic, victoryMusic, defeatMusic;
    [SerializeField] private AudioClip matchPointMusic;
    [SerializeField] private AudioClip countdownThree, countdownTwo, countdownOne, countdownGo;
    [SerializeField, Range(0f, 1f)] private float masterVolume = 0.85f;
    [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.72f;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.35f;
    [SerializeField] private bool musicEnabled = true;

    private const string Prefix = "PingPong3D.Audio.";
    private int previousTotal;
    private RallyRules.Player? previousMatchPoint;
    private AudioClip pendingCue;
    private float pendingGain, currentGain;
    private double effectUntil;
    private AudioClip screenMusic, customMusic;
    private bool manuallyPaused;
    private bool IsResult => musicScreen == GameFlow.ScreenState.Results;
    private AudioClip RequestedMusic => IsResult || !customMusic ? screenMusic : customMusic;
    public AudioClip CurrentMusic => music.clip;
    public bool MusicPaused => manuallyPaused && !IsResult;
    public event System.Action SettingsChanged;
    private GameFlow.ScreenState musicScreen;
    private bool requestedLoop, musicStarted, musicPaused;
    private float musicEnvelope, musicDuck = 1f;
    private const float FadeSeconds = 0.32f;

    public float MasterVolume => masterVolume;
    public float EffectsVolume => effectsVolume;
    public float MusicVolume => musicVolume;
    public bool MusicEnabled => musicEnabled;

    private void Awake()
    {
        if (!(InspectorReferences.Require(this, ball, nameof(ball))
            & InspectorReferences.Require(this, match, nameof(match))
            & InspectorReferences.Require(this, effects, nameof(effects))
            & InspectorReferences.Require(this, music, nameof(music))
            & InspectorReferences.Require(this, racket, nameof(racket))
            & InspectorReferences.Require(this, table, nameof(table))
            & InspectorReferences.Require(this, net, nameof(net))
            & InspectorReferences.Require(this, point, nameof(point))
            & InspectorReferences.Require(this, matchPoint, nameof(matchPoint))
            & InspectorReferences.Require(this, victory, nameof(victory))
            & InspectorReferences.Require(this, menuMusic, nameof(menuMusic))
            & InspectorReferences.Require(this, setupMusic, nameof(setupMusic))
            & InspectorReferences.Require(this, gameplayMusic, nameof(gameplayMusic))
            & InspectorReferences.Require(this, victoryMusic, nameof(victoryMusic))
            & InspectorReferences.Require(this, defeatMusic, nameof(defeatMusic))
            & InspectorReferences.Require(this, matchPointMusic, nameof(matchPointMusic))
            & InspectorReferences.Require(this, countdownThree, nameof(countdownThree))
            & InspectorReferences.Require(this, countdownTwo, nameof(countdownTwo))
            & InspectorReferences.Require(this, countdownOne, nameof(countdownOne))
            & InspectorReferences.Require(this, countdownGo, nameof(countdownGo))))
        {
            enabled = false;
            return;
        }

        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Master", masterVolume));
        effectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Effects", effectsVolume));
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Music",
            PlayerPrefs.GetFloat("PingPong.Music.Volume", musicVolume)));
        musicEnabled = PlayerPrefs.GetInt(Prefix + "MusicOn", musicEnabled ? 1 : 0) != 0;
        music.Stop();
        music.clip = null;
        music.playOnAwake = false;
        music.spatialBlend = 0f;
        music.volume = 0f;
    }

    private void OnEnable()
    {
        ball.ContactSound += OnContact;
        match.Changed += OnScoreChanged;
        previousTotal = match.PlayerOneScore + match.PlayerTwoScore;
        previousMatchPoint = match.MatchPoint;
        RefreshVolume();
    }

    private void OnDisable()
    {
        if (ball)
            ball.ContactSound -= OnContact;
        if (match)
            match.Changed -= OnScoreChanged;
        ClearEffects();
        if (music) ResetMusic();
    }

    private void Update()
    {
        UpdateMusic(Time.unscaledDeltaTime);
        if (!pendingCue || AudioSettings.dspTime < effectUntil)
            return;

        AudioClip cue = pendingCue;
        pendingCue = null;
        Play(cue, Vector3.zero, pendingGain, false);
    }

    private void OnContact(PingPongBall.ContactCue cue, Vector3 position, float gain)
    {
        if (pendingCue || AudioSettings.dspTime < effectUntil)
            return;

        AudioClip clip = cue == PingPongBall.ContactCue.Racket ? racket
            : cue == PingPongBall.ContactCue.Table ? table : net;
        Play(clip, position, gain, true);
    }

    private void OnScoreChanged()
    {
        int total = match.PlayerOneScore + match.PlayerTwoScore;
        var nextMatchPoint = match.MatchPoint;
        if (total < previousTotal)
            ClearEffects();
        else if (total > previousTotal)
        {
            // A point interrupts a stray contact sound. Special announcements follow it serially.
            ClearEffects();
            Play(point, Vector3.zero, 0.62f, false);
            if (match.Winner.HasValue)
            {
                if (!musicEnabled)
                {
                    pendingCue = victory;
                    pendingGain = 0.75f;
                }
            }
            else if (nextMatchPoint.HasValue && nextMatchPoint != previousMatchPoint)
            {
                pendingCue = musicEnabled && matchPointMusic ? matchPointMusic : matchPoint;
                pendingGain = 0.65f;
            }
        }

        previousTotal = total;
        previousMatchPoint = nextMatchPoint;
    }

    private void Play(AudioClip clip, Vector3 position, float gain, bool spatial)
    {
        if (!clip)
            return;

        if (spatial)
            effects.transform.position = position;
        effects.spatialBlend = spatial ? 0.8f : 0f;
        effects.clip = clip;
        currentGain = gain;
        effects.volume = masterVolume * effectsVolume * currentGain;
        effects.Play();
        effectUntil = AudioSettings.dspTime + clip.length;
    }

    public void PlayMenuClick()
    {
        if (!pendingCue && AudioSettings.dspTime >= effectUntil)
            Play(point, Vector3.zero, 0.28f, false);
    }

    public void SetScreenMusic(GameFlow.ScreenState state, bool defeat = false)
    {
        if (musicScreen == GameFlow.ScreenState.Introduction && state != musicScreen)
            ClearEffects();

        musicScreen = state;
        requestedLoop = state != GameFlow.ScreenState.Results;
        screenMusic = state switch
        {
            GameFlow.ScreenState.Menu => menuMusic,
            GameFlow.ScreenState.Setup => setupMusic,
            GameFlow.ScreenState.Introduction or GameFlow.ScreenState.Playing or GameFlow.ScreenState.Paused => gameplayMusic,
            GameFlow.ScreenState.Results => defeat ? defeatMusic : victoryMusic,
            _ => null
        };
    }

    // A null selection restores the soundtrack chosen by GameFlow.
    public void PlayMusic(AudioClip selection)
    {
        customMusic = selection;
        manuallyPaused = false;
        ResetMusic();
        SetMusicEnabled(true);
        UpdateMusic(0f);
    }

    public void PauseMusic()
    {
        if (!musicEnabled || !musicStarted || IsResult) return;
        manuallyPaused = musicPaused = true;
        music.Pause();
    }

    public void ResumeMusic()
    {
        if (!manuallyPaused) return;
        manuallyPaused = false;
        UpdateMusic(0f);
    }

    public void StopMusic()
    {
        manuallyPaused = false;
        ResetMusic();
        SetMusicEnabled(false);
    }

    private void ResetMusic()
    {
        music.Stop();
        music.clip = null;
        musicStarted = musicPaused = false;
        musicEnvelope = 0f;
    }

    public void PlayCountdown(int number)
    {
        ClearEffects();
        AudioClip cue = number switch
        {
            3 => countdownThree,
            2 => countdownTwo,
            1 => countdownOne,
            _ => countdownGo
        };
        Play(cue, Vector3.zero, 0.62f, false);
    }

    private void UpdateMusic(float delta)
    {
        AudioClip requestedMusic = RequestedMusic;
        bool audible = musicEnabled && !MusicPaused;
        bool changing = music.clip != requestedMusic;
        float target = !audible || changing || !requestedMusic ? 0f
            : musicScreen switch
            {
                GameFlow.ScreenState.Paused => 0.22f,
                GameFlow.ScreenState.Introduction => 0.42f,
                GameFlow.ScreenState.Playing => 0.60f,
                _ => 1f
            };
        musicEnvelope = Mathf.MoveTowards(musicEnvelope, target, delta / FadeSeconds);

        // One music source: finish fading the current track before switching.
        if (changing && musicEnvelope <= 0f && (musicEnabled || music.clip))
        {
            ResetMusic();
            if (musicEnabled) music.clip = requestedMusic;
            music.loop = requestedLoop;
        }

        if (audible && music.clip && music.clip == requestedMusic)
        {
            if (!musicStarted)
            {
                music.Play();
                musicStarted = true;
            }
            else if (musicPaused)
            {
                music.UnPause();
                musicPaused = false;
            }
        }
        else if (!audible && musicEnvelope <= 0f && musicStarted && !musicPaused)
        {
            music.Pause();
            musicPaused = true;
        }

        float duckTarget = AudioSettings.dspTime < effectUntil + 0.15 ? 0.62f : 1f;
        musicDuck = Mathf.MoveTowards(musicDuck, duckTarget, delta * 5f);
        music.volume = masterVolume * musicVolume * musicEnvelope * musicDuck;
    }

    private void ClearEffects()
    {
        pendingCue = null;
        effectUntil = 0;
        if (effects)
        {
            effects.Stop();
            effects.clip = null;
        }
    }

    public void SetMasterVolume(float value) => StoreVolume(ref masterVolume, value, "Master");
    public void SetEffectsVolume(float value) => StoreVolume(ref effectsVolume, value, "Effects");
    public void SetMusicVolume(float value) => StoreVolume(ref musicVolume, value, "Music");

    public void SetMusicEnabled(bool value)
    {
        musicEnabled = value;
        PlayerPrefs.SetInt(Prefix + "MusicOn", value ? 1 : 0);
        RefreshVolume();
        SettingsChanged?.Invoke();
    }

    private void StoreVolume(ref float volume, float value, string key)
    {
        volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(Prefix + key, volume);
        RefreshVolume();
        SettingsChanged?.Invoke();
    }

    private void OnApplicationQuit() => PlayerPrefs.Save();

    private void RefreshVolume()
    {
        if (effects)
            effects.volume = masterVolume * effectsVolume * currentGain;
        if (music)
            music.volume = masterVolume * musicVolume * musicEnvelope * musicDuck;
    }
}
