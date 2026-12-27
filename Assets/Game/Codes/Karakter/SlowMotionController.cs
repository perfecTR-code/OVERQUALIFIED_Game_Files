using UnityEngine;

/// <summary>
/// Zamanı Yavaşlatma (Bullet-Time / Slow-Motion) Kontrolcüsü.
/// Tuş (varsayılan Q) ile zamanı pürüzsüzce yavaşlatır, Time.fixedDeltaTime'ı otomatik
/// ölçekleyerek Rigidbody fizik akıcılığını korur, kamera/nişan telafisi ve HUD odak barı sağlar.
/// </summary>
[DisallowMultipleComponent]
public class SlowMotionController : MonoBehaviour
{
    public static SlowMotionController Instance { get; private set; }

    public static bool IsActive => Instance != null && Instance.IsSlowMoActive;
    public static float CurrentBlend => Instance != null ? Instance.SlowMoBlend : 0f;
    public static float CurrentAudioPitch => Instance != null ? Instance.AudioPitchMultiplier : 1f;

    [Header("=== KONTROL AYARLARI (INPUT) ===")]
    [Tooltip("Zamanı yavaşlatma tuşu")]
    public KeyCode slowMoKey = KeyCode.Q;

    [Tooltip("Açık = Tuşa bas-çek ile aç/kapat (Toggle), Kapalı = Basılı tutunca yavaşlar")]
    public bool toggleMode = true;

    [Header("=== ZAMAN ÖLÇEĞİ (TIME SCALE) ===")]
    [Tooltip("Zaman yavaşlatıldığında oyunun akış hızı (0.25 = 4x daha yavaş)")]
    [Range(0.05f, 0.85f)]
    public float slowTimeScale = 0.25f;

    [Tooltip("Yavaş zamana geçiş yumuşatma hızı")]
    [Range(1f, 30f)]
    public float enterTransitionSpeed = 12f;

    [Tooltip("Normal zamana dönüş yumuşatma hızı")]
    [Range(1f, 30f)]
    public float exitTransitionSpeed = 9f;

    [Header("=== ODAK ENERJİSİ (FOCUS / STAMINA) ===")]
    [Tooltip("Odak enerjisi barını aktif et")]
    public bool useEnergyMeter = true;

    [Tooltip("Test için sınırsız zaman yavaşlatma enerjisi")]
    public bool infiniteEnergy = false;

    [Tooltip("Maksimum odak enerjisi")]
    public float maxEnergy = 100f;

    [Tooltip("Aktifken saniyede harcanan enerji (gerçek zaman)")]
    public float drainPerSecond = 26f;

    [Tooltip("Kapalıyken saniyede yenilenen enerji")]
    public float regenPerSecond = 16f;

    [Tooltip("Kapattıktan sonra enerjinin tekrar dolmaya başlama gecikmesi (saniye)")]
    public float regenDelay = 0.65f;

    [Tooltip("Tekrar aktif edebilmek için gereken minimum enerji")]
    public float minEnergyToActivate = 15f;

    [Header("=== KAMERA, SES & HUD ===")]
    [Tooltip("Yavaş zamanda hafif sinematik odak zoom FOV değişimi (derece)")]
    public float slowMoFOVOffset = -4.5f;

    [Tooltip("Yavaş zamanda silah/efekt seslerinin kalınlaşma (pitch) çarpanı")]
    [Range(0.35f, 1f)]
    public float slowMoAudioPitch = 0.68f;

    [Tooltip("Ekran altında odak enerjisi göstergesini çiz")]
    public bool showHudBar = true;

    [Tooltip("İsteğe bağlı özel yavaşlatma giriş sesi (boşsa kodla sentezlenir)")]
    public AudioClip enterSlowMoClip;

    [Tooltip("İsteğe bağlı özel yavaşlatma çıkış sesi (boşsa kodla sentezlenir)")]
    public AudioClip exitSlowMoClip;

    [Range(0f, 1f)]
    public float transitionAudioVolume = 0.42f;

    public bool IsSlowMoActive => _slowMoRequested || _slowMoBlend > 0.05f;
    public bool IsSlowMoRequested => _slowMoRequested;
    public float SlowMoBlend => _slowMoBlend;
    public float EnergyNormalized => maxEnergy > 0.001f ? Mathf.Clamp01(_currentEnergy / maxEnergy) : 1f;
    public float AudioPitchMultiplier => Mathf.Lerp(1f, slowMoAudioPitch, _slowMoBlend);
    public AudioClip ProceduralEnterClip => _proceduralEnterClip;
    public AudioClip ProceduralExitClip => _proceduralExitClip;

    private float _baseFixedDeltaTime = 0.02f;
    private bool _slowMoRequested = false;
    private float _slowMoBlend = 0f;
    private bool _weControlTimeScale = false;

    private float _currentEnergy = 100f;
    private float _regenDelayTimer = 0f;
    private float _hitstopTimer = 0f;

    private AudioSource _sfxSource;
    private AudioClip _proceduralEnterClip;
    private AudioClip _proceduralExitClip;
    private GUIStyle _hudLabelStyle;

    private OnGuiRelay _guiRelay;
    private KeyCode _cachedHudKey = KeyCode.None;
    private string _cachedHudLabel = "";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(this);
            return;
        }

        _baseFixedDeltaTime = (Time.fixedDeltaTime > 0.0001f && Time.fixedDeltaTime <= 0.1f)
            ? Time.fixedDeltaTime
            : 0.02f;

        _currentEnergy = Mathf.Max(1f, maxEnergy);
        SetupAudio();
        _guiRelay = OnGuiRelay.Create(gameObject, DrawGuiInternal, false);
    }

    private void SetupAudio()
    {
        _sfxSource = gameObject.AddComponent<AudioSource>();
        _sfxSource.spatialBlend = 0f;
        _sfxSource.playOnAwake = false;
        _sfxSource.priority = 16;
        _sfxSource.pitch = 1f;

        _proceduralEnterClip = CreateSweepClip(isEnter: true);
        _proceduralExitClip = CreateSweepClip(isEnter: false);
    }

    private AudioClip CreateSweepClip(bool isEnter)
    {
        const int sampleRate = 22050;
        float duration = isEnter ? 0.28f : 0.22f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        float startFreq = isEnter ? 480f : 115f;
        float endFreq = isEnter ? 105f : 420f;
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)(sampleCount - 1);
            float env = Mathf.Sin(t * Mathf.PI);
            env *= env;

            float freq = Mathf.Lerp(startFreq, endFreq, isEnter ? (1f - (1f - t) * (1f - t)) : (t * t));
            phase += 2f * Mathf.PI * freq / sampleRate;

            float fundamental = Mathf.Sin(phase);
            float sub = Mathf.Sin(phase * 0.5f) * 0.45f;
            samples[i] = (fundamental + sub) * env * 0.28f;
        }

        AudioClip clip = AudioClip.Create(isEnter ? "_ProceduralSlowMoEnter" : "_ProceduralSlowMoExit",
            sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void Update()
    {
        // Başka bir duraklatma (Pause) veya Radyal Silah Çarkı (TAB) açıksa Time.timeScale'e müdahale etme
        if (Time.timeScale <= 0.0001f || DualWieldWheelUI.IsMenuOpen)
        {
            return;
        }

        bool menuBlocking = Cursor.lockState != CursorLockMode.Locked
                            || WeaponSwaySystem.IsMenuOpen
                            || WeaponVFXManager.IsMenuOpen
                            || RifleAnimationTweakUI.IsMenuOpen
                            || EnemyArenaSpawnerUI.IsMenuOpen
                            || AudioTweakUI.IsMenuOpen
                            || (Player1.Instance != null && Player1.Instance.IsDead);

        if (menuBlocking) _hitstopTimer = 0f;

        HandleInput(menuBlocking);

        float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        UpdateEnergy(udt, menuBlocking);
        UpdateTimeBlend(udt);
        ApplyCameraChannels();

        if (_guiRelay != null)
        {
            bool shouldShowBar = showHudBar
                && useEnergyMeter
                && !infiniteEnergy
                && (_slowMoBlend > 0.01f || EnergyNormalized < 0.995f)
                && !PauseMenuUI.IsPaused
                && !menuBlocking;
            _guiRelay.SetActive(shouldShowBar);
        }
    }

    private void HandleInput(bool menuBlocking)
    {
        if (menuBlocking)
        {
            if (_slowMoRequested)
            {
                SetSlowMoRequested(false, playAudio: false);
            }
            return;
        }

        if (toggleMode)
        {
            if (Input.GetKeyDown(slowMoKey))
            {
                if (_slowMoRequested)
                {
                    SetSlowMoRequested(false, playAudio: true);
                }
                else if (HasEnoughEnergyToActivate())
                {
                    SetSlowMoRequested(true, playAudio: true);
                }
            }
        }
        else
        {
            bool held = Input.GetKey(slowMoKey);
            if (held && !_slowMoRequested)
            {
                if (Input.GetKeyDown(slowMoKey) && HasEnoughEnergyToActivate())
                {
                    SetSlowMoRequested(true, playAudio: true);
                }
            }
            else if (!held && _slowMoRequested)
            {
                SetSlowMoRequested(false, playAudio: true);
            }
        }
    }

    private bool HasEnoughEnergyToActivate()
    {
        return !useEnergyMeter || infiniteEnergy || _currentEnergy >= minEnergyToActivate;
    }

    private void SetSlowMoRequested(bool active, bool playAudio)
    {
        if (_slowMoRequested == active) return;
        _slowMoRequested = active;

        if (playAudio && _sfxSource != null && transitionAudioVolume > 0.001f)
        {
            AudioClip clip = active
                ? (enterSlowMoClip != null ? enterSlowMoClip : _proceduralEnterClip)
                : (exitSlowMoClip != null ? exitSlowMoClip : _proceduralExitClip);

            if (clip != null)
            {
                _sfxSource.pitch = 1f;
                _sfxSource.PlayOneShot(clip, transitionAudioVolume);
            }
        }
    }

    private void UpdateEnergy(float udt, bool menuBlocking)
    {
        if (!useEnergyMeter || infiniteEnergy)
        {
            _currentEnergy = maxEnergy;
            return;
        }

        if (menuBlocking)
        {
            return;
        }

        if (_slowMoRequested)
        {
            _currentEnergy -= drainPerSecond * udt;
            _regenDelayTimer = regenDelay;

            if (_currentEnergy <= 0f)
            {
                _currentEnergy = 0f;
                SetSlowMoRequested(false, playAudio: true);
            }
        }
        else
        {
            if (_regenDelayTimer > 0f)
            {
                _regenDelayTimer = Mathf.Max(0f, _regenDelayTimer - udt);
            }
            else
            {
                _currentEnergy = Mathf.Min(maxEnergy, _currentEnergy + regenPerSecond * udt);
            }
        }
    }

    public void AddEnergy(float amount)
    {
        if (amount <= 0f) return;
        _currentEnergy = Mathf.Min(maxEnergy, _currentEnergy + amount);
        _regenDelayTimer = 0f;
    }

    public void TriggerHitstop(float unscaledDuration = 0.026f)
    {
        if (Time.timeScale <= 0.0001f) return;
        _hitstopTimer = Mathf.Max(_hitstopTimer, Mathf.Clamp(unscaledDuration, 0.01f, 0.08f));
    }

    private void UpdateTimeBlend(float udt)
    {
        if (_hitstopTimer > 0f)
        {
            _hitstopTimer = Mathf.Max(0f, _hitstopTimer - udt);
            if (_hitstopTimer > 0f)
            {
                _weControlTimeScale = true;
                Time.timeScale = 0.04f;
                Time.fixedDeltaTime = _baseFixedDeltaTime * 0.04f;
                return;
            }
        }

        float targetBlend = _slowMoRequested ? 1f : 0f;
        float speed = _slowMoRequested ? enterTransitionSpeed : exitTransitionSpeed;
        float factor = 1f - Mathf.Exp(-speed * udt);

        _slowMoBlend = Mathf.Lerp(_slowMoBlend, targetBlend, factor);
        if (_slowMoBlend < 0.001f && targetBlend == 0f) _slowMoBlend = 0f;
        else if (_slowMoBlend > 0.999f && targetBlend == 1f) _slowMoBlend = 1f;

        if (_slowMoBlend > 0f)
        {
            _weControlTimeScale = true;
            float targetScale = Mathf.Clamp(Mathf.Lerp(1f, slowTimeScale, _slowMoBlend), 0.05f, 1f);
            Time.timeScale = targetScale;
            Time.fixedDeltaTime = _baseFixedDeltaTime * targetScale;
        }
        else if (_weControlTimeScale)
        {
            _weControlTimeScale = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _baseFixedDeltaTime;
        }
    }

    private void ApplyCameraChannels()
    {
        if (CameraShake.Instance == null) return;

        CameraShake.Instance.SlowMoFOVOffset = slowMoFOVOffset * _slowMoBlend;
        CameraShake.Instance.SlowMoVignetteIntensity = _slowMoBlend;
    }

    private void DrawGuiInternal()
    {
        if (!showHudBar || Event.current.type != EventType.Repaint)
            return;

        if (!useEnergyMeter || infiniteEnergy)
            return;

        if (_slowMoBlend <= 0.01f && EnergyNormalized >= 0.995f)
            return;

        if (PauseMenuUI.IsPaused
            || WeaponSwaySystem.IsMenuOpen
            || WeaponVFXManager.IsMenuOpen
            || RifleAnimationTweakUI.IsMenuOpen
            || EnemyArenaSpawnerUI.IsMenuOpen
            || AudioTweakUI.IsMenuOpen
            || (Player1.Instance != null && Player1.Instance.IsDead))
            return;

        if (_hudLabelStyle == null)
        {
            _hudLabelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11,
                fontStyle = FontStyle.Bold
            };
        }

        Color prevColor = GUI.color;

        const float barWidth = 220f;
        const float barHeight = 8f;
        float x = (Screen.width - barWidth) * 0.5f;
        float y = Screen.height - 54f;

        bool canActivate = _currentEnergy >= minEnergyToActivate || _slowMoRequested;
        Color fillColor = canActivate
            ? new Color(0.28f, 0.85f, 1f, 0.92f)
            : new Color(0.95f, 0.62f, 0.22f, 0.88f);

        if (_cachedHudKey != slowMoKey || string.IsNullOrEmpty(_cachedHudLabel))
        {
            _cachedHudKey = slowMoKey;
            _cachedHudLabel = $"SLOW-MO [{slowMoKey}]";
        }
        _hudLabelStyle.normal.textColor = new Color(0.86f, 0.95f, 1f, 0.90f);
        GUI.Label(new Rect(x, y - 18f, barWidth, 16f), _cachedHudLabel, _hudLabelStyle);

        GUI.color = new Color(0.05f, 0.08f, 0.12f, 0.78f);
        GUI.DrawTexture(new Rect(x - 2f, y - 2f, barWidth + 4f, barHeight + 4f), Texture2D.whiteTexture);

        GUI.color = new Color(0.18f, 0.24f, 0.30f, 0.65f);
        GUI.DrawTexture(new Rect(x, y, barWidth, barHeight), Texture2D.whiteTexture);

        GUI.color = fillColor;
        GUI.DrawTexture(new Rect(x, y, barWidth * EnergyNormalized, barHeight), Texture2D.whiteTexture);

        GUI.color = prevColor;
    }

    private void ResetTimeAndEffects()
    {
        if (Instance != null && Instance != this)
            return;

        if (_weControlTimeScale && Time.timeScale > 0.0001f)
        {
            _weControlTimeScale = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _baseFixedDeltaTime;
        }

        _hitstopTimer = 0f;
        _slowMoRequested = false;
        _slowMoBlend = 0f;

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.SlowMoFOVOffset = 0f;
            CameraShake.Instance.SlowMoVignetteIntensity = 0f;
        }
    }

    private void OnDisable()
    {
        ResetTimeAndEffects();
    }

    private void OnApplicationQuit()
    {
        ResetTimeAndEffects();
    }

    private void OnDestroy()
    {
        ResetTimeAndEffects();

        if (_proceduralEnterClip != null)
        {
            Destroy(_proceduralEnterClip);
            _proceduralEnterClip = null;
        }
        if (_proceduralExitClip != null)
        {
            Destroy(_proceduralExitClip);
            _proceduralExitClip = null;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
}
