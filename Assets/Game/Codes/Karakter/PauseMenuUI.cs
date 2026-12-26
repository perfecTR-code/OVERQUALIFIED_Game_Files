using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// GTA 6 / Vice-Noir inspired full-screen blurred ESC Pause Menu (100% English).
/// Left-anchored sidebar with bottom-up left-aligned navigation, smooth hover color/slide
/// transitions, real full-screen framebuffer blur, and persistent settings sync.
/// </summary>
[DisallowMultipleComponent]
public class PauseMenuUI : MonoBehaviour
{
    public static PauseMenuUI Instance { get; private set; }
    public static bool IsPaused => Instance != null && Instance._isPaused;
    public static bool IsMenuOpen => IsPaused;
    public static int LastResumeFrame { get; private set; } = -10;

    private enum PauseView
    {
        Main = 0,
        Settings = 1
    }

    private enum SettingsSubTab
    {
        Controls = 0,
        Gameplay = 1,
        Video = 2,
        UI = 3,
        Audio = 4,
        Effects = 5
    }

    [Serializable]
    private class PauseSettingsData
    {
        public int version = 2;
        public float masterVolume = 1.0f;
        public float hitmarkerVolume = 0.55f;
        public bool vsyncEnabled = false;
        public int targetFpsIndex = 0; // 0: Unlimited, 1: 60, 2: 120, 3: 144, 4: 240
        public bool showDevHintBar = true;

        // Preview / upcoming settings fields (guarded against 0f defaults on older saves)
        public bool hasPreviewFields = true;
        public int difficultyIndex = 1; // 0: Standard, 1: Hardcore, 2: Nightmare
        public bool subtitlesEnabled = false;
        public int brightnessPercent = 100; // 50..150
        public float sfxVolume = 0.85f;
        public float musicVolume = 0.70f;
        public float dialogueVolume = 0.90f;
        public int goreLevelIndex = 2; // 0: Low, 1: Standard, 2: Brutal

        // Typography & layout fields (guarded against 0f defaults on older saves)
        public bool hasTypographyFields = true;
        public int menuFontFamilyIndex = 0;   // 0: Oswald, 1: Barlow Condensed, 2: Bahnschrift (OS), 3: Unity Default
        public int menuHeadWeightIndex = 3;   // 0..4: Light, Regular, Medium, SemiBold, Bold
        public int menuBodyWeightIndex = 1;   // 0..4: Light, Regular, Medium, SemiBold, Bold
        public int menuFontSizePercent = 100; // 80..135
        public int sidebarFontSize = 18;      // 14..24
        public bool menuExtraBoldHeadings = false;
        public int logoOffsetX = 42;          // 0..80
    }

    private const string SettingsPrefsKey = "OVERQUALIFIED_PauseSettingsV1";
    private static readonly int[] TargetFpsValues = { -1, 60, 120, 144, 240 };
    private static readonly string[] TargetFpsLabels = { "Unlimited", "60 FPS", "120 FPS", "144 FPS", "240 FPS" };
    private static readonly string[] SettingsTabLabels = { "CONTROLS", "GAMEPLAY", "VIDEO", "UI", "AUDIO", "EFFECTS" };
    private static readonly string[] DifficultyLabels = { "Standard", "Hardcore", "Nightmare" };
    private static readonly string[] GoreLevelLabels = { "Low", "Standard", "Brutal" };
    private static readonly string[] FontFamilyLabels = { "Oswald", "Barlow Condensed", "Bahnschrift (OS)", "Unity Default" };
    private static readonly string[] FontWeightLabels = { "Light", "Regular", "Medium", "SemiBold", "Bold" };

    // Bottom-up order (0 = bottom-most, 4 = top of bottom-up stack)
    private static readonly string[] NavLabels =
    {
        "QUIT GAME",
        "RESTART LEVEL",
        "GORE TEST ARENA",
        "SETTINGS",
        "RESUME"
    };

    private PauseSettingsData _settings = new PauseSettingsData();
    private bool _isPaused = false;
    private PauseView _currentView = PauseView.Main;
    private float _savedTimeScale = 1f;
    private float _savedFixedDeltaTime = 0.02f;
    private bool _settingsDirty = false;

    // Deferred actions applied cleanly in Update() to prevent IMGUI layout mismatches
    private bool _pendingResume = false;
    private bool _pendingRestart = false;
    private bool _pendingQuit = false;
    private bool _pendingToggleArena = false;
    private bool _pendingSaveAndBack = false;
    private bool _pendingResetDefaults = false;
    private bool _hasPendingView = false;
    private PauseView _pendingView = PauseView.Main;

    // Hover & panel animation state
    private const float BackdropRevealDuration = 0.62f;
    private const float SidebarDelaySeconds = 0.72f;
    private const float SidebarSlideDuration = 0.34f;
    private const float DominoItemStartOffset = 0.08f;
    private const float DominoStepDelay = 0.085f;
    private const float DominoItemDuration = 0.28f;
    private const float SubViewFadeDuration = 0.24f;
    private const float ExitAnimDuration = 0.16f;

    private static readonly int ShaderPropUnscaledTime = Shader.PropertyToID("_UnscaledTime");
    private static readonly int ShaderPropReveal = Shader.PropertyToID("_Reveal");

    private readonly float[] _navHoverBlend = new float[NavLabels.Length];
    private readonly float[] _navClickPulse = new float[NavLabels.Length];
    private readonly float[] _tabClickPulse = new float[SettingsTabLabels.Length];
    private readonly float[] _footerClickPulse = new float[3];
    private int _rowClickPulseIndex = -1;
    private float _rowClickPulse = 0f;
    private int _rowClickDir = -1;
    private const float ClickPulseDuration = 0.17f;
    private int _lastHoveredNavIndex = -1;
    private SettingsSubTab _activeSettingsTab = SettingsSubTab.Controls;
    private int _hoveredSettingRow = 0;
    private int _lastSettingHoverSoundRow = -1;
    private string _descTitle = "";
    private string _descBody = "";
    private string _descNote = "";
    private int _currentTabTotalRows = 0;
    private float _menuFadeIn = 0f;
    private float _pauseElapsedUnscaled = 0f;
    private float _backdropRevealT = 0f;
    private float _sidebarSlideT = 0f;
    private float _dominoElapsed = 0f;
    private float _subViewRevealT = 0f;
    private bool _isClosing = false;
    private Material _backdropPsychedelicMat;
    private bool _psychedelicMatAttempted = false;

    // Blur capture state (differential: chromatic blur on right, deep frosted blur on left)
    private Texture2D _lightBlurBackdropTex;
    private Texture2D _heavyBlurSidebarTex;
    private bool _capturingBackdrop = false;
    private Coroutine _blurCoroutine;

    private Vector2 _settingsScroll = Vector2.zero;
    private Vector2 _controlsScroll = Vector2.zero;

    // Scene component references
    private FPSCamera _fpsCamera;
    private CameraShake _cameraShake;
    private WeaponSwaySystem _weaponSway;
    private DynamicCrosshairSystem _crosshair;
    private CombatFeedbackUI _combatFeedback;
    private TuningProfileManager _tuningManager;

    // Tactile UI audio while paused
    private AudioSource _uiAudioSource;
    private AudioClip _clickClip;
    private AudioClip _backClip;
    private AudioClip _hoverClip;

    // Cached IMGUI textures & styles
    private Texture2D _fallbackBackdropTex;
    private Texture2D _bloodGlowVignetteTex;
    private Texture2D _leftPlatformFillTex;
    private Texture2D _platformBorderTex;
    private Texture2D _navHoverBarTex;
    private Texture2D _navQuitBarTex;
    private Texture2D _viceHorizTex;
    private Texture2D _glassCardTex;
    private Texture2D _glassSectionTex;
    private Texture2D _settingsGroupBgTex;
    private Texture2D _btnNormalTex;
    private Texture2D _btnHoverTex;
    private Texture2D _btnPrimaryTex;
    private Texture2D _btnPrimaryHoverTex;
    private Texture2D _dividerTex;
    private Texture2D _settingsOverlayBgTex;
    private Texture2D _tabIdleTex;
    private Texture2D _tabActiveTex;
    private Texture2D _rowHairlineTex;
    private Texture2D _toggleOffTex;
    private Texture2D _toggleOnTex;
    private Texture2D _toggleOffHoverTex;
    private Texture2D _toggleOnHoverTex;
    private Texture2D _whiteTex;
    private Texture2D _logoTex;
    private bool _logoLoadAttempted = false;

    private GUIStyle _titleStyle;
    private GUIStyle _navLabelStyle;
    private GUIStyle _panelHeaderStyle;
    private GUIStyle _sectionTitleStyle;
    private GUIStyle _labelStyle;
    private GUIStyle _valueLabelStyle;
    private GUIStyle _keyBadgeStyle;
    private GUIStyle _smallBtnStyle;
    private GUIStyle _footerBtnStyle;
    private GUIStyle _footerPrimaryStyle;
    private GUIStyle _toggleStyle;
    private GUIStyle _settingsGroupStyle;
    private GUIStyle _cctvHeaderStyle;
    private GUIStyle _cctvSubStyle;
    private GUIStyle _cctvThreatStyle;
    private GUIStyle _gtaHeaderStyle;
    private GUIStyle _gtaTabStyle;
    private GUIStyle _gtaKeyCapStyle;
    private GUIStyle _gtaRowLabelStyle;
    private GUIStyle _gtaRowValueStyle;
    private GUIStyle _gtaRowCounterStyle;
    private GUIStyle _gtaArrowBtnStyle;
    private GUIStyle _gtaDescTitleStyle;
    private GUIStyle _gtaDescBodyStyle;
    private GUIStyle _gtaDescNoteStyle;
    private GUIStyle _gtaFooterCounterStyle;
    private GUIStyle _gtaFooterActionStyle;
    private GUIStyle _gtaKeyBadgeRowStyle;

    private readonly Font[] _oswaldFonts = new Font[5]; // 0: Light, 1: Regular, 2: Medium, 3: SemiBold, 4: Bold
    private Font _barlowHeadFont;
    private Font _barlowBodyFont;
    private Font _osBahnschriftHeadFont;
    private Font _osBahnschriftBodyFont;
    private bool _fontsLoaded;
    private readonly PauseHoverExecutionAnim _hoverAnim = new PauseHoverExecutionAnim();

    private readonly List<Canvas> _hiddenHudCanvases = new List<Canvas>();
    private string _frozenTimecodeStr = "00:00:00:00";
    private float _cctvHeaderWidth = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        if (Instance != null) return;
        PauseMenuUI existing = FindFirstObjectByType<PauseMenuUI>();
        if (existing != null) return;

        GameObject go = new GameObject("_PauseMenuManager");
        DontDestroyOnLoad(go);
        go.AddComponent<PauseMenuUI>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SetupUiAudio();
        LoadPersistentSettings();
        CacheSceneReferences();
        ApplyPersistentSettings();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopBlurCapture();
        DestroyBlurredBackdrop();
        RestoreHiddenHudCanvases();

        _isPaused = false;
        _isClosing = false;
        _currentView = PauseView.Main;
        _pauseElapsedUnscaled = 0f;
        _backdropRevealT = 0f;
        _sidebarSlideT = 0f;
        _dominoElapsed = 0f;
        _subViewRevealT = 0f;
        ClearPendingActions();
        ResetHoverState();

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        AudioListener.pause = false;

        CacheSceneReferences();
        ApplyPersistentSettings();
    }

    private void OnApplicationQuit()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        AudioListener.pause = false;
    }

    private void OnDestroy()
    {
        StopBlurCapture();
        DestroyBlurredBackdrop();
        RestoreHiddenHudCanvases();

        if (Instance == this)
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            AudioListener.pause = false;
            Instance = null;
        }

        DestroyGeneratedTextures();
        if (_backdropPsychedelicMat != null)
        {
            Destroy(_backdropPsychedelicMat);
            _backdropPsychedelicMat = null;
        }

        if (_clickClip != null)
        {
            Destroy(_clickClip);
            _clickClip = null;
        }
        if (_backClip != null)
        {
            Destroy(_backClip);
            _backClip = null;
        }
        if (_hoverClip != null)
        {
            Destroy(_hoverClip);
            _hoverClip = null;
        }
    }

    private void SetupUiAudio()
    {
        _uiAudioSource = gameObject.AddComponent<AudioSource>();
        _uiAudioSource.spatialBlend = 0f;
        _uiAudioSource.playOnAwake = false;
        _uiAudioSource.ignoreListenerPause = true;
        _uiAudioSource.priority = 4;
        _uiAudioSource.pitch = 1f;

        _clickClip = BuildUiToneClip(980f, 620f, 0.024f, 0.24f, "_ProcPauseClick");
        _backClip = BuildUiToneClip(580f, 320f, 0.030f, 0.22f, "_ProcPauseBack");
        _hoverClip = BuildUiToneClip(1450f, 1100f, 0.012f, 0.10f, "_ProcPauseHover");
    }

    private static AudioClip BuildUiToneClip(float startFreq, float endFreq, float duration, float amp, string clipName)
    {
        const int sampleRate = 22050;
        int sampleCount = Mathf.Max(64, Mathf.RoundToInt(sampleRate * duration));
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)(sampleCount - 1);
            float env = (1f - t) * (1f - t);
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            samples[i] = Mathf.Sin(phase) * env * amp;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void PlayClickSound(bool isBack = false)
    {
        if (_uiAudioSource == null) return;
        AudioClip clip = isBack ? _backClip : _clickClip;
        if (clip != null)
        {
            _uiAudioSource.pitch = 1f;
            _uiAudioSource.PlayOneShot(clip, 0.65f);
        }
    }

    private void PlayHoverSound()
    {
        if (_uiAudioSource == null || _hoverClip == null) return;
        _uiAudioSource.pitch = 1f;
        _uiAudioSource.PlayOneShot(_hoverClip, 0.45f);
    }

    private void CacheSceneReferences()
    {
        if (_fpsCamera == null) _fpsCamera = FindFirstObjectByType<FPSCamera>();
        if (_cameraShake == null)
        {
            _cameraShake = CameraShake.Instance != null ? CameraShake.Instance : FindFirstObjectByType<CameraShake>();
        }
        if (_weaponSway == null)
        {
            _weaponSway = WeaponSwaySystem.Instance != null ? WeaponSwaySystem.Instance : FindFirstObjectByType<WeaponSwaySystem>();
        }
        if (_crosshair == null)
        {
            _crosshair = DynamicCrosshairSystem.Instance != null ? DynamicCrosshairSystem.Instance : FindFirstObjectByType<DynamicCrosshairSystem>();
        }
        if (_combatFeedback == null)
        {
            _combatFeedback = CombatFeedbackUI.Instance != null ? CombatFeedbackUI.Instance : FindFirstObjectByType<CombatFeedbackUI>();
        }
        if (_tuningManager == null)
        {
            _tuningManager = TuningProfileManager.Instance != null ? TuningProfileManager.Instance : FindFirstObjectByType<TuningProfileManager>();
        }
    }

    private void Update()
    {
        ProcessPendingActions();

        if (_isPaused)
        {
            float udt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            _menuFadeIn = Mathf.MoveTowards(_menuFadeIn, 1f, udt * 6.5f);
            if (_isClosing)
            {
                _sidebarSlideT = Mathf.MoveTowards(_sidebarSlideT, 0f, udt / ExitAnimDuration);
                _backdropRevealT = Mathf.MoveTowards(_backdropRevealT, 0f, udt / ExitAnimDuration);
                _subViewRevealT = Mathf.MoveTowards(_subViewRevealT, 0f, udt / ExitAnimDuration);
                if (_sidebarSlideT <= 0.001f && _backdropRevealT <= 0.001f)
                {
                    ResumeGame();
                    return;
                }
            }
            else if (!_capturingBackdrop)
            {
                _pauseElapsedUnscaled += udt;
                _backdropRevealT = Mathf.MoveTowards(_backdropRevealT, 1f, udt / BackdropRevealDuration);
                if (_pauseElapsedUnscaled >= SidebarDelaySeconds)
                {
                    _sidebarSlideT = Mathf.MoveTowards(_sidebarSlideT, 1f, udt / SidebarSlideDuration);
                }
                if (_sidebarSlideT >= 0.55f)
                {
                    _dominoElapsed += udt;
                }
                if (_currentView != PauseView.Main)
                {
                    _subViewRevealT = Mathf.MoveTowards(_subViewRevealT, 1f, udt / SubViewFadeDuration);
                }
                else
                {
                    _subViewRevealT = 0f;
                }
            }
            else
            {
                _pauseElapsedUnscaled = 0f;
                _backdropRevealT = 0f;
                _sidebarSlideT = 0f;
                _dominoElapsed = 0f;
            }

            for (int i = 0; i < _navHoverBlend.Length; i++)
            {
                bool activeViewHighlight = (i == 3 && _currentView == PauseView.Settings);
                float target = (_lastHoveredNavIndex == i || activeViewHighlight) ? 1f : 0f;
                float rate = target > _navHoverBlend[i] ? 2.6f : 4.2f;
                _navHoverBlend[i] = Mathf.MoveTowards(_navHoverBlend[i], target, udt * rate);
            }

            float pulseDecay = udt / ClickPulseDuration;
            for (int i = 0; i < _navClickPulse.Length; i++)
            {
                if (_navClickPulse[i] > 0f) _navClickPulse[i] = Mathf.Max(0f, _navClickPulse[i] - pulseDecay);
            }
            for (int i = 0; i < _tabClickPulse.Length; i++)
            {
                if (_tabClickPulse[i] > 0f) _tabClickPulse[i] = Mathf.Max(0f, _tabClickPulse[i] - pulseDecay);
            }
            for (int i = 0; i < _footerClickPulse.Length; i++)
            {
                if (_footerClickPulse[i] > 0f) _footerClickPulse[i] = Mathf.Max(0f, _footerClickPulse[i] - pulseDecay);
            }
            if (_rowClickPulse > 0f)
            {
                _rowClickPulse = Mathf.Max(0f, _rowClickPulse - pulseDecay);
                if (_rowClickPulse <= 0f) _rowClickPulseIndex = -1;
            }

            _hoverAnim.Update(udt);

            if (_currentView == PauseView.Settings)
            {
                if (Input.GetKeyDown(KeyCode.Q))
                {
                    int next = ((int)_activeSettingsTab - 1 + SettingsTabLabels.Length) % SettingsTabLabels.Length;
                    SwitchSettingsSubTab((SettingsSubTab)next);
                }
                else if (Input.GetKeyDown(KeyCode.E))
                {
                    int next = ((int)_activeSettingsTab + 1) % SettingsTabLabels.Length;
                    SwitchSettingsSubTab((SettingsSubTab)next);
                }
            }
        }

        if (Player1.Instance != null && Player1.Instance.IsDead)
        {
            if (_isPaused)
            {
                ForceCloseOnDeath();
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!_isPaused && DualWieldWheelUI.IsMenuOpen)
            {
                if (DualWieldWheelUI.Instance != null) DualWieldWheelUI.Instance.CancelAndClose();
                return;
            }
            if (_isPaused)
            {
                if (_currentView != PauseView.Main)
                {
                    if (_settingsDirty)
                    {
                        SaveAllSettings();
                    }
                    _currentView = PauseView.Main;
                    PlayClickSound(isBack: true);
                }
                else if (_isClosing)
                {
                    ResumeGame();
                }
                else
                {
                    BeginCloseAnimation();
                }
            }
            else
            {
                PauseGame();
            }
        }
    }

    private void ProcessPendingActions()
    {
        if (_pendingQuit)
        {
            ClearPendingActions();
            QuitGame();
            return;
        }

        if (_pendingToggleArena)
        {
            ClearPendingActions();
            ResumeGame();
            GoreTestArenaController.EnsureInstance().ToggleArena();
            return;
        }

        if (_pendingRestart)
        {
            ClearPendingActions();
            RestartLevel();
            return;
        }

        if (_pendingResume)
        {
            ClearPendingActions();
            BeginCloseAnimation();
            return;
        }

        if (_pendingSaveAndBack)
        {
            _pendingSaveAndBack = false;
            SaveAllSettings();
            _currentView = PauseView.Main;
            PlayClickSound(isBack: false);
        }

        if (_pendingResetDefaults)
        {
            _pendingResetDefaults = false;
            ResetSettingsToDefaults();
            PlayClickSound(isBack: false);
        }

        if (_hasPendingView)
        {
            _hasPendingView = false;
            bool changed = (_currentView != _pendingView);
            _currentView = _pendingView;
            if (changed && _currentView == PauseView.Settings)
            {
                _subViewRevealT = 0f;
                _activeSettingsTab = SettingsSubTab.Controls;
                _hoveredSettingRow = 0;
                _lastSettingHoverSoundRow = -1;
                _settingsScroll = Vector2.zero;
            }
            PlayClickSound(isBack: _pendingView == PauseView.Main);
        }
    }

    private void SwitchSettingsSubTab(SettingsSubTab tab)
    {
        if (_activeSettingsTab == tab) return;
        _activeSettingsTab = tab;
        int tabIdx = (int)tab;
        if (tabIdx >= 0 && tabIdx < _tabClickPulse.Length) _tabClickPulse[tabIdx] = 1f;
        _rowClickPulse = 0f;
        _rowClickPulseIndex = -1;
        _hoveredSettingRow = 0;
        _lastSettingHoverSoundRow = -1;
        _settingsScroll = Vector2.zero;
        _descTitle = "";
        _descBody = "";
        _descNote = "";
        PlayClickSound(isBack: false);
    }

    private void ClearPendingActions()
    {
        _pendingResume = false;
        _pendingRestart = false;
        _pendingQuit = false;
        _pendingToggleArena = false;
        _pendingSaveAndBack = false;
        _pendingResetDefaults = false;
        _hasPendingView = false;
    }

    private void ResetHoverState()
    {
        _lastHoveredNavIndex = -1;
        for (int i = 0; i < _navHoverBlend.Length; i++)
        {
            _navHoverBlend[i] = 0f;
            _navClickPulse[i] = 0f;
        }
        for (int i = 0; i < _tabClickPulse.Length; i++) _tabClickPulse[i] = 0f;
        for (int i = 0; i < _footerClickPulse.Length; i++) _footerClickPulse[i] = 0f;
        _rowClickPulse = 0f;
        _rowClickPulseIndex = -1;
        _hoverAnim.ResetAll();
    }

    public void PauseGame()
    {
        if (_isPaused) return;
        if (Player1.Instance != null && Player1.Instance.IsDead) return;

        CacheSceneReferences();

        _savedTimeScale = Time.timeScale > 0.0001f ? Time.timeScale : 1f;
        _savedFixedDeltaTime = Time.fixedDeltaTime > 0.0001f ? Time.fixedDeltaTime : 0.02f;

        _isPaused = true;
        _isClosing = false;
        _currentView = PauseView.Main;
        _menuFadeIn = 0f;
        _pauseElapsedUnscaled = 0f;
        _backdropRevealT = 0f;
        _sidebarSlideT = 0f;
        _dominoElapsed = 0f;
        _subViewRevealT = 0f;
        ClearPendingActions();
        ResetHoverState();

        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        float tNow = Time.time;
        int totalSec = Mathf.Max(0, Mathf.FloorToInt(tNow));
        int hh = (totalSec / 3600) % 100;
        int mm = (totalSec / 60) % 60;
        int ss = totalSec % 60;
        int ff = Mathf.FloorToInt((tNow - Mathf.Floor(tNow)) * 30f) % 30;
        _frozenTimecodeStr = $"{hh:00}:{mm:00}:{ss:00}:{ff:00}";

        PlayClickSound(isBack: false);

        HideHudCanvasesForPause();
        StopBlurCapture();
        DestroyBlurredBackdrop();
        _blurCoroutine = StartCoroutine(CaptureAndBlurBackdropRoutine());
    }

    private void BeginCloseAnimation()
    {
        if (!_isPaused || _isClosing) return;
        if (_capturingBackdrop)
        {
            ResumeGame();
            return;
        }
        _isClosing = true;
        ClearPendingActions();
        PlayClickSound(isBack: true);
    }

    public void ResumeGame()
    {
        if (!_isPaused) return;

        if (_settingsDirty)
        {
            SaveAllSettings();
        }

        StopBlurCapture();
        DestroyBlurredBackdrop();
        RestoreHiddenHudCanvases();

        _isPaused = false;
        _isClosing = false;
        _currentView = PauseView.Main;
        _pauseElapsedUnscaled = 0f;
        _backdropRevealT = 0f;
        _sidebarSlideT = 0f;
        _dominoElapsed = 0f;
        _subViewRevealT = 0f;
        ResetHoverState();
        LastResumeFrame = Time.frameCount;

        Time.timeScale = _savedTimeScale > 0.0001f ? _savedTimeScale : 1f;
        Time.fixedDeltaTime = _savedFixedDeltaTime > 0.0001f ? _savedFixedDeltaTime : 0.02f;
        AudioListener.pause = false;

        PlayClickSound(isBack: true);

        bool canLockCursor = !IsAnyDebugMenuOpen() && (Player1.Instance == null || !Player1.Instance.IsDead);
        if (canLockCursor)
        {
            CacheSceneReferences();
            if (_fpsCamera != null)
            {
                _fpsCamera.LockCursor();
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    private void ForceCloseOnDeath()
    {
        StopBlurCapture();
        DestroyBlurredBackdrop();
        RestoreHiddenHudCanvases();
        _isPaused = false;
        _isClosing = false;
        _currentView = PauseView.Main;
        _pauseElapsedUnscaled = 0f;
        _backdropRevealT = 0f;
        _sidebarSlideT = 0f;
        _dominoElapsed = 0f;
        _subViewRevealT = 0f;
        ClearPendingActions();
        ResetHoverState();
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        AudioListener.pause = false;
    }

    public void RestartLevel()
    {
        if (_settingsDirty)
        {
            SaveAllSettings();
        }

        StopBlurCapture();
        DestroyBlurredBackdrop();
        RestoreHiddenHudCanvases();

        _isPaused = false;
        _currentView = PauseView.Main;
        _pauseElapsedUnscaled = 0f;
        _backdropRevealT = 0f;
        _sidebarSlideT = 0f;
        _dominoElapsed = 0f;
        _subViewRevealT = 0f;
        ResetHoverState();
        LastResumeFrame = Time.frameCount;
        AudioListener.pause = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        PlayClickSound(isBack: false);

        CacheSceneReferences();
        if (_combatFeedback != null)
        {
            _combatFeedback.RestartCurrentScene();
        }
        else
        {
            if (EnemyCombatManager.Instance != null)
            {
                EnemyCombatManager.Instance.ClearAllEnemies();
            }
            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
            {
                SceneManager.LoadScene(active.buildIndex);
            }
            else
            {
                SceneManager.LoadScene(active.name);
            }
        }
    }

    public void QuitGame()
    {
        if (_settingsDirty)
        {
            SaveAllSettings();
        }

        StopBlurCapture();
        DestroyBlurredBackdrop();
        RestoreHiddenHudCanvases();
        _isPaused = false;
        AudioListener.pause = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static bool IsAnyDebugMenuOpen()
    {
        return WeaponSwaySystem.IsMenuOpen
               || WeaponVFXManager.IsMenuOpen
               || RifleAnimationTweakUI.IsMenuOpen
               || AudioTweakUI.IsMenuOpen
               || EnemyArenaSpawnerUI.IsMenuOpen
               || EnemyAnimationControlUI.IsMenuOpen
               || ArmatureDepthTweakUI.IsMenuOpen
               || TuningProfileManager.IsMenuOpen;
    }

    // =========================================================================
    // FULL-SCREEN FRAMEBUFFER BLUR CAPTURE
    // =========================================================================

    private void HideHudCanvasesForPause()
    {
        RestoreHiddenHudCanvases();
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas c = canvases[i];
            if (c != null && c.enabled && c.renderMode != RenderMode.WorldSpace)
            {
                c.enabled = false;
                _hiddenHudCanvases.Add(c);
            }
        }
    }

    private void RestoreHiddenHudCanvases()
    {
        for (int i = 0; i < _hiddenHudCanvases.Count; i++)
        {
            Canvas c = _hiddenHudCanvases[i];
            if (c != null)
            {
                c.enabled = true;
            }
        }
        _hiddenHudCanvases.Clear();
    }

    private void StopBlurCapture()
    {
        if (_blurCoroutine != null)
        {
            StopCoroutine(_blurCoroutine);
            _blurCoroutine = null;
        }
        _capturingBackdrop = false;
    }

    private void DestroyBlurredBackdrop()
    {
        if (_lightBlurBackdropTex != null)
        {
            Destroy(_lightBlurBackdropTex);
            _lightBlurBackdropTex = null;
        }
        if (_heavyBlurSidebarTex != null)
        {
            Destroy(_heavyBlurSidebarTex);
            _heavyBlurSidebarTex = null;
        }
    }

    private static float GetSidebarWidth()
    {
        return Mathf.Clamp(Screen.width * 0.275f, 330f, 440f);
    }

    private IEnumerator CaptureAndBlurBackdropRoutine()
    {
        _capturingBackdrop = true;
        yield return new WaitForEndOfFrame();

        if (!_isPaused)
        {
            _capturingBackdrop = false;
            _blurCoroutine = null;
            yield break;
        }

        Texture2D rawScreen = null;

        try
        {
            rawScreen = ScreenCapture.CaptureScreenshotAsTexture();
            if (rawScreen != null)
            {
                Color32[] rawPixels = rawScreen.GetPixels32();
                int rw = rawScreen.width;
                int rh = rawScreen.height;

                // 1. Razor-sharp full-res backdrop for GPU red-black psychedelic shader (unblurred CPU fallback if shader not imported yet)
                EnsurePsychedelicMaterial();
                if (_backdropPsychedelicMat != null)
                {
                    rawScreen.hideFlags = HideFlags.HideAndDontSave;
                    rawScreen.filterMode = FilterMode.Bilinear;
                    rawScreen.wrapMode = TextureWrapMode.Clamp;
                    _lightBlurBackdropTex = rawScreen;
                    rawScreen = null;
                }
                else
                {
                    const int lw = 480;
                    const int lh = 270;
                    Color32[] lightPixels = DownsamplePixels(rawPixels, rw, rh, lw, lh);
                    ApplyCrimsonChromaticGlitch(lightPixels, lw, lh);

                    Texture2D lightTex = new Texture2D(lw, lh, TextureFormat.RGBA32, false, false);
                    lightTex.hideFlags = HideFlags.HideAndDontSave;
                    lightTex.filterMode = FilterMode.Bilinear;
                    lightTex.wrapMode = TextureWrapMode.Clamp;
                    lightTex.SetPixels32(lightPixels);
                    lightTex.Apply(false, false);
                    _lightBlurBackdropTex = lightTex;
                }

                // 2. Heavy frosted blur strictly behind the left platform (sharp vertical cutoff)
                const int hw = 160;
                const int hh = 90;
                Color32[] heavyPixels = DownsamplePixels(rawPixels, rw, rh, hw, hh);
                Color32[] heavyScratch = new Color32[heavyPixels.Length];
                ApplyFastBoxBlur(heavyPixels, heavyScratch, hw, hh, radius: 6, passes: 4);

                float sidebarNorm = Mathf.Clamp(GetSidebarWidth() / Mathf.Max(1f, Screen.width), 0.20f, 0.45f);
                const float aaWidth = 0.006f;
                for (int y = 0; y < hh; y++)
                {
                    int row = y * hw;
                    for (int x = 0; x < hw; x++)
                    {
                        float xNorm = x / (float)(hw - 1);
                        byte a;
                        if (xNorm <= sidebarNorm)
                        {
                            a = 255;
                        }
                        else if (xNorm >= sidebarNorm + aaWidth)
                        {
                            a = 0;
                        }
                        else
                        {
                            float u = (xNorm - sidebarNorm) / aaWidth;
                            a = (byte)Mathf.RoundToInt(255f * (1f - u));
                        }

                        Color32 c = heavyPixels[row + x];
                        float hLum = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
                        c.r = (byte)Mathf.Clamp(Mathf.RoundToInt(hLum * 0.24f), 0, 255);
                        c.g = (byte)Mathf.Clamp(Mathf.RoundToInt(hLum * 0.22f), 0, 255);
                        c.b = (byte)Mathf.Clamp(Mathf.RoundToInt(hLum * 0.24f), 0, 255);
                        c.a = a;
                        heavyPixels[row + x] = c;
                    }
                }

                Texture2D heavyTex = new Texture2D(hw, hh, TextureFormat.RGBA32, false, false);
                heavyTex.hideFlags = HideFlags.HideAndDontSave;
                heavyTex.filterMode = FilterMode.Bilinear;
                heavyTex.wrapMode = TextureWrapMode.Clamp;
                heavyTex.SetPixels32(heavyPixels);
                heavyTex.Apply(false, false);
                _heavyBlurSidebarTex = heavyTex;
            }
        }
        catch
        {
            // Fallback frosted backdrop renders cleanly if framebuffer capture is unavailable
        }
        finally
        {
            if (rawScreen != null) Destroy(rawScreen);
            _capturingBackdrop = false;
            _pauseElapsedUnscaled = 0f;
            _backdropRevealT = 0f;
            _sidebarSlideT = 0f;
            _dominoElapsed = 0f;
            _blurCoroutine = null;
        }
    }

    private static Color32[] DownsamplePixels(Color32[] src, int srcW, int srcH, int dstW, int dstH)
    {
        Color32[] dst = new Color32[dstW * dstH];
        if (src == null || src.Length == 0 || srcW <= 0 || srcH <= 0) return dst;

        float scaleX = srcW / (float)dstW;
        float scaleY = srcH / (float)dstH;

        for (int dy = 0; dy < dstH; dy++)
        {
            int sy0 = Mathf.Clamp(Mathf.FloorToInt(dy * scaleY), 0, srcH - 1);
            int sy1 = Mathf.Clamp(Mathf.FloorToInt((dy + 0.5f) * scaleY), 0, srcH - 1);
            int dstRow = dy * dstW;
            int srcRow0 = sy0 * srcW;
            int srcRow1 = sy1 * srcW;

            for (int dx = 0; dx < dstW; dx++)
            {
                int sx0 = Mathf.Clamp(Mathf.FloorToInt(dx * scaleX), 0, srcW - 1);
                int sx1 = Mathf.Clamp(Mathf.FloorToInt((dx + 0.5f) * scaleX), 0, srcW - 1);

                Color32 c0 = src[srcRow0 + sx0];
                Color32 c1 = src[srcRow0 + sx1];
                Color32 c2 = src[srcRow1 + sx0];
                Color32 c3 = src[srcRow1 + sx1];

                dst[dstRow + dx] = new Color32(
                    (byte)((c0.r + c1.r + c2.r + c3.r) >> 2),
                    (byte)((c0.g + c1.g + c2.g + c3.g) >> 2),
                    (byte)((c0.b + c1.b + c2.b + c3.b) >> 2),
                    255);
            }
        }
        return dst;
    }

    private static void ApplyCrimsonChromaticGlitch(Color32[] pixels, int width, int height)
    {
        if (pixels == null || pixels.Length == 0 || width <= 8 || height <= 8) return;

        Color32[] src = new Color32[pixels.Length];
        Array.Copy(pixels, src, pixels.Length);

        // Half-res bright-highlight glow buffer (subtle crimson bloom)
        int gw = Mathf.Max(1, width / 2);
        int gh = Mathf.Max(1, height / 2);
        Color32[] glowPixels = new Color32[gw * gh];
        Color32[] glowScratch = new Color32[gw * gh];

        for (int gy = 0; gy < gh; gy++)
        {
            int sy = Mathf.Clamp(gy * 2, 0, height - 1);
            int sRow = sy * width;
            int gRow = gy * gw;
            for (int gx = 0; gx < gw; gx++)
            {
                int sx = Mathf.Clamp(gx * 2, 0, width - 1);
                Color32 c = src[sRow + sx];
                float lum = (c.r * 0.299f + c.g * 0.587f + c.b * 0.114f) / 255f;
                float bright = Mathf.Clamp01((lum - 0.46f) * 1.6f);
                byte bVal = (byte)Mathf.RoundToInt(bright * 255f);
                glowPixels[gRow + gx] = new Color32(bVal, bVal, bVal, 255);
            }
        }
        ApplyFastBoxBlur(glowPixels, glowScratch, gw, gh, radius: 4, passes: 2);

        float invW = 2f / Mathf.Max(1f, width - 1);
        float invH = 2f / Mathf.Max(1f, height - 1);

        for (int y = 0; y < height; y++)
        {
            int row = y * width;
            int rowUp = Mathf.Min(height - 1, y + 1) * width;
            int rowDown = Mathf.Max(0, y - 1) * width;
            int gRow = Mathf.Min(gh - 1, y >> 1) * gw;
            float ny = y * invH - 1f;

            for (int x = 0; x < width; x++)
            {
                Color32 center = src[row + x];
                float cr = center.r / 255f;
                float cg = center.g / 255f;
                float cb = center.b / 255f;
                float baseLum = cr * 0.299f + cg * 0.587f + cb * 0.114f;

                // 3-stop smoky red-phosphor CRT terminal fallback
                int rx = Mathf.Clamp(x - 2, 0, width - 1);
                int bx = Mathf.Clamp(x + 2, 0, width - 1);
                float splitR = src[rowUp + rx].r / 255f;
                float splitB = src[rowDown + bx].b / 255f;

                float crLum = Mathf.Clamp01(Mathf.Pow(Mathf.Clamp01(baseLum), 1.24f) * 1.18f);
                float pR, pG, pB;
                if (crLum < 0.52f)
                {
                    float u = crLum / 0.52f;
                    pR = Mathf.Lerp(0.02f, 0.58f, u);
                    pG = Mathf.Lerp(0.008f, 0.20f, u);
                    pB = Mathf.Lerp(0.010f, 0.22f, u);
                }
                else
                {
                    float u = (crLum - 0.52f) / 0.48f;
                    pR = Mathf.Lerp(0.58f, 0.95f, u);
                    pG = Mathf.Lerp(0.20f, 0.76f, u);
                    pB = Mathf.Lerp(0.22f, 0.76f, u);
                }

                float r = Mathf.Lerp(Mathf.Lerp(cr, crLum * 0.90f, 0.78f), pR, 0.72f);
                float g = Mathf.Lerp(Mathf.Lerp(cg, crLum * 0.86f, 0.78f), pG, 0.72f);
                float b = Mathf.Lerp(Mathf.Lerp(cb, crLum * 0.86f, 0.78f), pB, 0.72f);

                float redness = Mathf.Clamp01((cr - Mathf.Max(cg, cb)) * 2.2f);
                r = Mathf.Lerp(r, Mathf.Clamp01(cr * 1.18f), redness * 0.45f);
                g = Mathf.Lerp(g, cg * 0.28f, redness * 0.45f);
                b = Mathf.Lerp(b, cb * 0.28f, redness * 0.45f);

                r = Mathf.Clamp01(r + (splitR - cr) * 0.85f);
                b = Mathf.Clamp01(b + (splitB - cb) * 0.65f);

                float glow = glowPixels[gRow + Mathf.Min(gw - 1, x >> 1)].r / 255f;
                r += glow * 0.13f;
                g += glow * 0.04f;
                b += glow * 0.045f;

                float nx = x * invW - 1f;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float edge = Mathf.SmoothStep(0.48f, 1.44f, dist);

                r = Mathf.Lerp(r, 0.018f, edge * 0.64f);
                g = Mathf.Lerp(g, 0.005f, edge * 0.64f);
                b = Mathf.Lerp(b, 0.006f, edge * 0.64f);

                pixels[row + x] = new Color32(
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(r) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(g) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(b) * 255f),
                    255);
            }
        }
    }

    private static void ApplyFastBoxBlur(Color32[] src, Color32[] dst, int width, int height, int radius, int passes)
    {
        if (src == null || dst == null || width <= 0 || height <= 0) return;

        for (int p = 0; p < passes; p++)
        {
            // Horizontal pass: src -> dst
            for (int y = 0; y < height; y++)
            {
                int rowOffset = y * width;
                for (int x = 0; x < width; x++)
                {
                    int rSum = 0, gSum = 0, bSum = 0, count = 0;
                    int xMin = Mathf.Max(0, x - radius);
                    int xMax = Mathf.Min(width - 1, x + radius);
                    for (int kx = xMin; kx <= xMax; kx++)
                    {
                        Color32 c = src[rowOffset + kx];
                        rSum += c.r;
                        gSum += c.g;
                        bSum += c.b;
                        count++;
                    }
                    dst[rowOffset + x] = new Color32(
                        (byte)(rSum / count),
                        (byte)(gSum / count),
                        (byte)(bSum / count),
                        255);
                }
            }

            // Vertical pass: dst -> src
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    int rSum = 0, gSum = 0, bSum = 0, count = 0;
                    int yMin = Mathf.Max(0, y - radius);
                    int yMax = Mathf.Min(height - 1, y + radius);
                    for (int ky = yMin; ky <= yMax; ky++)
                    {
                        Color32 c = dst[ky * width + x];
                        rSum += c.r;
                        gSum += c.g;
                        bSum += c.b;
                        count++;
                    }
                    src[y * width + x] = new Color32(
                        (byte)(rSum / count),
                        (byte)(gSum / count),
                        (byte)(bSum / count),
                        255);
                }
            }
        }
    }

    // =========================================================================
    // PERSISTENT SETTINGS SYNC
    // =========================================================================

    private void LoadPersistentSettings()
    {
        _settings = new PauseSettingsData();
        if (!PlayerPrefs.HasKey(SettingsPrefsKey)) return;

        string json = PlayerPrefs.GetString(SettingsPrefsKey, "");
        if (string.IsNullOrEmpty(json)) return;

        try
        {
            PauseSettingsData parsed = JsonUtility.FromJson<PauseSettingsData>(json);
            if (parsed != null && parsed.version >= 1)
            {
                parsed.masterVolume = Mathf.Clamp01(parsed.masterVolume);
                parsed.hitmarkerVolume = Mathf.Clamp01(parsed.hitmarkerVolume);
                parsed.targetFpsIndex = Mathf.Clamp(parsed.targetFpsIndex, 0, TargetFpsValues.Length - 1);
                if (!parsed.hasPreviewFields || parsed.brightnessPercent <= 0)
                {
                    parsed.hasPreviewFields = true;
                    parsed.difficultyIndex = 1;
                    parsed.subtitlesEnabled = false;
                    parsed.brightnessPercent = 100;
                    parsed.sfxVolume = 0.85f;
                    parsed.musicVolume = 0.70f;
                    parsed.dialogueVolume = 0.90f;
                    parsed.goreLevelIndex = 2;
                }
                else
                {
                    parsed.difficultyIndex = Mathf.Clamp(parsed.difficultyIndex, 0, DifficultyLabels.Length - 1);
                    parsed.brightnessPercent = Mathf.Clamp(parsed.brightnessPercent, 50, 150);
                    parsed.sfxVolume = Mathf.Clamp01(parsed.sfxVolume);
                    parsed.musicVolume = Mathf.Clamp01(parsed.musicVolume);
                    parsed.dialogueVolume = Mathf.Clamp01(parsed.dialogueVolume);
                    parsed.goreLevelIndex = Mathf.Clamp(parsed.goreLevelIndex, 0, GoreLevelLabels.Length - 1);
                }

                if (!parsed.hasTypographyFields || parsed.menuFontSizePercent <= 0)
                {
                    parsed.hasTypographyFields = true;
                    parsed.menuFontFamilyIndex = 0;
                    parsed.menuHeadWeightIndex = 3;
                    parsed.menuBodyWeightIndex = 1;
                    parsed.menuFontSizePercent = 100;
                    parsed.sidebarFontSize = 18;
                    parsed.menuExtraBoldHeadings = false;
                    parsed.logoOffsetX = 42;
                }
                else
                {
                    parsed.menuFontFamilyIndex = Mathf.Clamp(parsed.menuFontFamilyIndex, 0, FontFamilyLabels.Length - 1);
                    parsed.menuHeadWeightIndex = Mathf.Clamp(parsed.menuHeadWeightIndex, 0, FontWeightLabels.Length - 1);
                    parsed.menuBodyWeightIndex = Mathf.Clamp(parsed.menuBodyWeightIndex, 0, FontWeightLabels.Length - 1);
                    parsed.menuFontSizePercent = Mathf.Clamp(parsed.menuFontSizePercent, 80, 135);
                    parsed.sidebarFontSize = parsed.sidebarFontSize > 0 ? Mathf.Clamp(parsed.sidebarFontSize, 14, 24) : 18;
                    parsed.logoOffsetX = Mathf.Clamp(parsed.logoOffsetX, 0, 80);
                }
                _settings = parsed;
            }
        }
        catch
        {
            _settings = new PauseSettingsData();
        }
    }

    private void ApplyPersistentSettings()
    {
        AudioListener.volume = Mathf.Clamp01(_settings.masterVolume);

        if (_combatFeedback != null)
        {
            _combatFeedback.hitmarkerVolume = Mathf.Clamp01(_settings.hitmarkerVolume);
        }

        QualitySettings.vSyncCount = _settings.vsyncEnabled ? 1 : 0;
        int fpsIdx = Mathf.Clamp(_settings.targetFpsIndex, 0, TargetFpsValues.Length - 1);
        Application.targetFrameRate = TargetFpsValues[fpsIdx];

        if (_tuningManager != null)
        {
            _tuningManager.showCornerHotkeyHint = _settings.showDevHintBar;
        }

        ApplyTypographyToStyles();
    }

    private void SaveAllSettings()
    {
        _settingsDirty = false;

        string json = JsonUtility.ToJson(_settings);
        PlayerPrefs.SetString(SettingsPrefsKey, json);
        PlayerPrefs.Save();

        if (_weaponSway != null)
        {
            _weaponSway.SaveSettings();
        }
        else if (_crosshair != null)
        {
            _crosshair.SaveSettings();
        }
        WeaponMotionBlurSettings.Save();
    }

    private void ResetSettingsToDefaults()
    {
        _settings = new PauseSettingsData();
        ApplyPersistentSettings();
        WeaponMotionBlurSettings.ResetToDefaults();

        if (_fpsCamera != null)
        {
            _fpsCamera.fareHassasiyeti = 126f;
            _fpsCamera.fareTersY = false;
        }
        if (_cameraShake != null)
        {
            _cameraShake.SetBaseFOV(75f);
            _cameraShake.enableReloadCameraShake = true;
            _cameraShake.reloadShakeIntensity = 1.0f;
            _cameraShake.enableWolfensteinLocomotionFeel = true;
        }
        else if (_fpsCamera != null)
        {
            _fpsCamera.SetFieldOfView(75f);
        }

        PlayerSlideController slide = PlayerSlideController.Instance;
        if (slide != null)
        {
            slide.holdToSlide = false;
            slide.cancelSlideOnWallHit = true;
        }

        if (_crosshair != null)
        {
            _crosshair.enableCrosshair = true;
        }

        if (!Screen.fullScreen)
        {
            Screen.fullScreen = true;
        }

        _settingsDirty = true;
        SaveAllSettings();
    }

    // =========================================================================
    // GTA 6 / VICE-NOIR LEFT-ANCHORED BOTTOM-UP ONGUI
    // =========================================================================

    private void OnGUI()
    {
        if (!_isPaused || _capturingBackdrop) return;
        if (Player1.Instance != null && Player1.Instance.IsDead) return;

        GUI.depth = -100;
        CacheSceneReferences();
        EnsureGuiResources();

        Color prevColor = GUI.color;
        Color prevBg = GUI.backgroundColor;

        // 1. Stage 1: live GPU psychedelic color-wave backdrop smoothly fades 0->1 over frozen scene
        float easedBackdrop = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_backdropRevealT));
        float sidebarWidth = GetSidebarWidth();
        float slideT = Mathf.Clamp01(_sidebarSlideT);
        float easedSlide = 1f - Mathf.Pow(1f - slideT, 3f);
        float platformX = Mathf.Lerp(-sidebarWidth, 0f, easedSlide);
        float visibleSidebarW = Mathf.Clamp(platformX + sidebarWidth, 0f, sidebarWidth);

        if (_lightBlurBackdropTex != null && _backdropPsychedelicMat != null)
        {
            if (Event.current.type == EventType.Repaint)
            {
                _backdropPsychedelicMat.SetFloat(ShaderPropUnscaledTime, _pauseElapsedUnscaled);
                _backdropPsychedelicMat.SetFloat(ShaderPropReveal, easedBackdrop);
                Graphics.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _lightBlurBackdropTex, _backdropPsychedelicMat);
            }
        }
        else
        {
            GUI.color = new Color(1f, 1f, 1f, easedBackdrop);
            if (_lightBlurBackdropTex != null)
            {
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _lightBlurBackdropTex, ScaleMode.StretchToFill);
            }
            else
            {
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _fallbackBackdropTex);
            }

            if (_bloodGlowVignetteTex != null)
            {
                GUI.color = new Color(1f, 1f, 1f, easedBackdrop * 0.36f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _bloodGlowVignetteTex, ScaleMode.StretchToFill);
            }
        }

        // 1B. Diegetic Big Brother / Simulation CCTV viewport overlay on right side
        DrawSurveillanceOverlay(visibleSidebarW, easedBackdrop);

        // 2. Stage 2: delayed left-anchored pure pitch-black sidebar slides in (no vertical divider line)
        if (_sidebarSlideT > 0.001f)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(platformX, 0f, sidebarWidth, Screen.height), _leftPlatformFillTex, ScaleMode.StretchToFill);

            // 3. Domino Step 0: top-left logo / title fades & sharpens from low-contrast darkness
            float headerX = platformX + Mathf.Clamp(_settings.logoOffsetX, 0, 80);
            float headerY = 34f;
            float navStartY;
            float logoRaw = Mathf.Clamp01(_dominoElapsed / DominoItemDuration);
            float logoT = logoRaw * logoRaw * (3f - 2f * logoRaw);
            float logoOffsetX = -8f * (1f - logoT);

            if (_logoTex != null)
            {
                float aspect = _logoTex.width / (float)Mathf.Max(1, _logoTex.height);
                float logoW = Mathf.Min(sidebarWidth - Mathf.Max(68f, _settings.logoOffsetX + 28f), 215f);
                float logoH = logoW / Mathf.Max(0.25f, aspect);
                if (logoT > 0.001f)
                {
                    Color logoTint = Color.Lerp(new Color(0.14f, 0.14f, 0.16f, 0f), Color.white, logoT);
                    logoTint.a = logoT;
                    GUI.color = logoTint;
                    GUI.DrawTexture(new Rect(headerX + logoOffsetX, headerY, logoW, logoH), _logoTex, ScaleMode.ScaleToFit, true);
                    GUI.color = Color.white;
                }
                navStartY = headerY + logoH + 34f;
            }
            else
            {
                if (logoT > 0.001f)
                {
                    Color titleTint = Color.Lerp(new Color(0.14f, 0.14f, 0.16f, 0f), Color.white, logoT);
                    titleTint.a = logoT;
                    GUI.color = titleTint;
                    GUI.Label(new Rect(headerX - 1f + logoOffsetX, headerY, sidebarWidth - 32f, 40f), "OVERQUALIFIED", _titleStyle);
                    GUI.color = Color.white;
                }
                navStartY = headerY + 72f;
            }

            // 4. Domino Steps 1..N: every navigation category reveals sequentially top-to-bottom
            DrawNavigation(platformX, sidebarWidth, navStartY);

            // 5. Right-side full-area GTA 6 style SETTINGS panel (fills everything right of the black sidebar)
            if (_currentView == PauseView.Settings)
            {
                float subEase = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_subViewRevealT));
                float rightX = Mathf.Max(0f, visibleSidebarW);
                Rect fullRightArea = new Rect(rightX, 0f, Mathf.Max(0f, Screen.width - rightX), Screen.height);
                DrawFullRightSettingsPanel(fullRightArea, subEase);
            }
        }

        GUI.backgroundColor = prevBg;
        GUI.color = prevColor;
    }

    private void DrawSurveillanceOverlay(float leftEdgeX, float revealAlpha)
    {
        if (Event.current.type != EventType.Repaint || revealAlpha <= 0.01f || _whiteTex == null)
            return;
        if (_currentView != PauseView.Main)
            return;

        float rightX = Mathf.Max(0f, leftEdgeX);
        float rightW = Screen.width - rightX;
        if (rightW < 240f)
            return;

        float alpha = revealAlpha;
        Color prev = GUI.color;

        const float inset = 26f;
        const float arm = 22f;
        const float thick = 2f;

        float xL = rightX + inset;
        float xR = Screen.width - inset;
        float yT = inset;
        float yB = Screen.height - inset;

        // 4 razor-thin viewfinder corner brackets
        GUI.color = new Color(0.96f, 0.80f, 0.82f, 0.40f * alpha);
        GUI.DrawTexture(new Rect(xL, yT, arm, thick), _whiteTex);
        GUI.DrawTexture(new Rect(xL, yT, thick, arm), _whiteTex);

        GUI.DrawTexture(new Rect(xR - arm, yT, arm, thick), _whiteTex);
        GUI.DrawTexture(new Rect(xR - thick, yT, thick, arm), _whiteTex);

        GUI.DrawTexture(new Rect(xL, yB - thick, arm, thick), _whiteTex);
        GUI.DrawTexture(new Rect(xL, yB - arm, thick, arm), _whiteTex);

        GUI.DrawTexture(new Rect(xR - arm, yB - thick, arm, thick), _whiteTex);
        GUI.DrawTexture(new Rect(xR - thick, yB - arm, thick, arm), _whiteTex);

        // Top-right status: pulsing crimson REC dot + FEED SUSPENDED + frozen timecode
        const float textW = 310f;
        float topTextX = xR - textW - 12f;
        float topTextY = yT + 8f;
        string headerStr = "REC  //  FEED SUSPENDED";
        string subTopStr = $"CAM-04  ·  SECTOR B-09  ·  {_frozenTimecodeStr}";

        // Drop shadows for crisp readability on bright walls
        GUI.color = new Color(0f, 0f, 0f, 0.72f * alpha);
        GUI.Label(new Rect(topTextX + 1f, topTextY + 1f, textW, 18f), headerStr, _cctvHeaderStyle);
        GUI.Label(new Rect(topTextX + 1f, topTextY + 18f, textW, 16f), subTopStr, _cctvSubStyle);

        GUI.color = new Color(1f, 1f, 1f, 0.92f * alpha);
        GUI.Label(new Rect(topTextX, topTextY, textW, 18f), headerStr, _cctvHeaderStyle);
        GUI.color = new Color(1f, 1f, 1f, 0.78f * alpha);
        GUI.Label(new Rect(topTextX, topTextY + 17f, textW, 16f), subTopStr, _cctvSubStyle);

        float blink = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(_pauseElapsedUnscaled * 3.6f));
        float measuredHeaderW = _cctvHeaderWidth > 1f ? _cctvHeaderWidth : 178f;
        float dotX = (xR - 12f) - measuredHeaderW - 22f;
        float dotY = topTextY + 5f;
        GUI.color = new Color(0.94f, 0.12f, 0.16f, blink * alpha);
        GUI.DrawTexture(new Rect(dotX, dotY, 8f, 8f), _whiteTex);

        // Bottom-right subtle narrative foreshadowing
        float botTextX = xR - textW - 12f;
        float botTextY = yB - 42f;
        const string evalStr = "SUBJECT #04  //  EVALUATION PAUSED";
        const string threatStr = "THREAT INDEX: EXCESSIVE";

        GUI.color = new Color(0f, 0f, 0f, 0.72f * alpha);
        GUI.Label(new Rect(botTextX + 1f, botTextY + 1f, textW, 16f), evalStr, _cctvSubStyle);
        GUI.Label(new Rect(botTextX + 1f, botTextY + 17f, textW, 16f), threatStr, _cctvThreatStyle);

        GUI.color = new Color(1f, 1f, 1f, 0.72f * alpha);
        GUI.Label(new Rect(botTextX, botTextY, textW, 16f), evalStr, _cctvSubStyle);
        GUI.color = new Color(1f, 1f, 1f, 0.92f * alpha);
        GUI.Label(new Rect(botTextX, botTextY + 16f, textW, 16f), threatStr, _cctvThreatStyle);

        GUI.color = prev;
    }

    private void DrawNavigation(float platformX, float sidebarWidth, float startY)
    {
        const float itemHeight = 44f;
        const float itemSpacing = 6f;
        const float railPaddingLeft = 18f;
        float itemWidth = sidebarWidth - (railPaddingLeft * 2f);

        Vector2 mouseGuiPos = Event.current.mousePosition;
        int hoveredNow = -1;

        // Top-down domino sequence directly below logo (scales automatically for any NavLabels count)
        for (int displayRow = 0; displayRow < NavLabels.Length; displayRow++)
        {
            float itemStart = DominoItemStartOffset + displayRow * DominoStepDelay;
            float rawT = Mathf.Clamp01((_dominoElapsed - itemStart) / DominoItemDuration);
            float reveal = rawT * rawT * (3f - 2f * rawT);
            if (reveal <= 0.001f)
            {
                continue;
            }

            float animX = -14f * (1f - reveal);
            float animY = -5f * (1f - reveal);
            int i = (NavLabels.Length - 1) - displayRow;
            float y = startY + (displayRow * (itemHeight + itemSpacing)) + animY;
            Rect itemRect = new Rect(platformX + railPaddingLeft + animX, y, itemWidth, itemHeight);

            bool interactive = reveal > 0.45f;
            bool isHover = interactive && itemRect.Contains(mouseGuiPos);
            if (isHover)
            {
                hoveredNow = i;
            }

            float blend = _navHoverBlend[i];
            float smoothBlend = blend * blend * (3f - 2f * blend);
            bool isQuit = (i == 0);
            float navPulse = _navClickPulse[i];
            Rect drawRect = itemRect;
            drawRect.x += EvalClickKickX(navPulse, 6f);

            if (Event.current.type == EventType.Repaint)
            {
                float slideX = 14f + (4f * smoothBlend);
                string navText = (i == 2 && GoreTestArenaController.IsPlayerInArena)
                    ? "EXIT GORE ARENA"
                    : NavLabels[i];

                float hoverAlpha = smoothBlend * reveal;
                if (hoverAlpha > 0.005f)
                {
                    GUI.color = new Color(1f, 1f, 1f, hoverAlpha);
                    GUI.DrawTexture(drawRect, isQuit ? _navQuitBarTex : _navHoverBarTex, ScaleMode.StretchToFill);

                    if (i != 2)
                    {
                        float textW = _navLabelStyle.CalcSize(new GUIContent(navText)).x;
                        float animStartX = slideX + textW + 14f;
                        float animW = Mathf.Max(0f, drawRect.width - animStartX - 6f);
                        if (animW >= 90f)
                        {
                            Rect animStageRect = new Rect(drawRect.x + animStartX, drawRect.y, animW, drawRect.height);
                            _hoverAnim.Draw(i, animStageRect, hoverAlpha);
                        }
                    }
                }

                Color idleCol = new Color(0.92f, 0.92f, 0.94f, 0.95f);
                Color activeTextCol = Color.black;
                Color targetLabelCol = Color.Lerp(idleCol, activeTextCol, smoothBlend);
                Color labelCol = Color.Lerp(new Color(0.14f, 0.14f, 0.16f, 0f), targetLabelCol, reveal);
                labelCol.a = targetLabelCol.a * reveal;

                _navLabelStyle.normal.textColor = labelCol;
                _navLabelStyle.hover.textColor = labelCol;
                _navLabelStyle.active.textColor = labelCol;
                _navLabelStyle.focused.textColor = labelCol;
                GUI.color = Color.white;
                GUI.Label(
                    new Rect(drawRect.x + slideX, drawRect.y, drawRect.width - slideX, drawRect.height),
                    navText,
                    _navLabelStyle);

                float flashA = EvalClickFlashAlpha(navPulse, 0.90f) * reveal;
                if (flashA > 0.005f && _whiteTex != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, flashA);
                    GUI.DrawTexture(drawRect, _whiteTex);
                    GUI.color = Color.white;
                }
            }

            if (interactive && GUI.Button(itemRect, GUIContent.none, GUIStyle.none))
            {
                HandleNavClick(i);
            }
        }

        if (Event.current.type == EventType.Repaint)
        {
            if (hoveredNow != _lastHoveredNavIndex)
            {
                if (hoveredNow >= 0)
                {
                    PlayHoverSound();
                    if (hoveredNow != 2)
                    {
                        _hoverAnim.TriggerForSlot(hoveredNow);
                    }
                }
                _lastHoveredNavIndex = hoveredNow;
            }
        }
    }

    private void HandleNavClick(int navIndex)
    {
        if (navIndex >= 0 && navIndex < _navClickPulse.Length)
        {
            _navClickPulse[navIndex] = 1f;
        }
        switch (navIndex)
        {
            case 4: // RESUME
                _pendingResume = true;
                break;
            case 3: // SETTINGS
                _pendingView = (_currentView == PauseView.Settings) ? PauseView.Main : PauseView.Settings;
                _hasPendingView = true;
                break;
            case 2: // GORE TEST ARENA
                _pendingToggleArena = true;
                break;
            case 1: // RESTART LEVEL
                _pendingRestart = true;
                break;
            case 0: // QUIT GAME
                _pendingQuit = true;
                break;
        }
    }

    private void DrawFullRightSettingsPanel(Rect area, float fadeAlpha)
    {
        if (area.width < 320f || area.height < 260f || fadeAlpha <= 0.01f)
            return;

        Color prev = GUI.color;

        // Translucent dark crimson-obsidian wash so the red-phosphor scene breathes through softly
        GUI.color = new Color(1f, 1f, 1f, fadeAlpha);
        GUI.DrawTexture(area, _settingsOverlayBgTex, ScaleMode.StretchToFill);

        const float padX = 36f;
        const float padTop = 26f;
        const float padBottom = 22f;
        float slideOffset = 14f * (1f - fadeAlpha);

        Rect inner = new Rect(
            area.x + padX + slideOffset,
            area.y + padTop,
            Mathf.Max(260f, area.width - padX * 2f),
            Mathf.Max(200f, area.height - padTop - padBottom));

        // 1. Header ("SETTINGS")
        GUI.color = new Color(1f, 1f, 1f, fadeAlpha);
        GUI.Label(new Rect(inner.x, inner.y, 260f, 30f), "SETTINGS", _gtaHeaderStyle);

        // 2. GTA 6 horizontal sub-category tab strip directly beneath header: [Q] CONTROLS GAMEPLAY VIDEO AUDIO EFFECTS [E]
        float tabY = inner.y + 36f;
        const float tabH = 26f;
        const float capW = 28f;
        const float tabGap = 6f;
        float curX = inner.x;

        DrawStaticKeyCap(new Rect(curX, tabY + 2f, capW, tabH - 4f), "Q", fadeAlpha);
        curX += capW + 10f;

        Vector2 mousePos = Event.current.mousePosition;
        for (int t = 0; t < SettingsTabLabels.Length; t++)
        {
            string lbl = SettingsTabLabels[t];
            float tw = Mathf.Max(82f, lbl.Length * 8.2f + 22f);
            Rect tabRect = new Rect(curX, tabY, tw, tabH);
            bool isSelected = ((int)_activeSettingsTab == t);
            bool isHover = tabRect.Contains(mousePos);
            bool highlighted = isSelected || isHover;

            if (Event.current.type == EventType.Repaint)
            {
                float tabPulse = _tabClickPulse[t];
                Rect drawTab = tabRect;
                drawTab.x += EvalClickKickX(tabPulse, 5f);

                GUI.color = new Color(1f, 1f, 1f, fadeAlpha);
                GUI.DrawTexture(drawTab, highlighted ? _tabActiveTex : _tabIdleTex, ScaleMode.StretchToFill);

                Color txtCol = highlighted ? Color.black : new Color(0.90f, 0.88f, 0.89f, 0.92f);
                SetStyleAllTextColors(_gtaTabStyle, txtCol);
                GUI.color = new Color(1f, 1f, 1f, fadeAlpha);
                GUI.Label(drawTab, lbl, _gtaTabStyle);

                float tabFlashA = EvalClickFlashAlpha(tabPulse, 0.85f) * fadeAlpha;
                if (tabFlashA > 0.005f && _whiteTex != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, tabFlashA);
                    GUI.DrawTexture(drawTab, _whiteTex);
                }
            }

            if (GUI.Button(tabRect, GUIContent.none, GUIStyle.none))
            {
                SwitchSettingsSubTab((SettingsSubTab)t);
            }

            curX += tw + tabGap;
        }

        DrawStaticKeyCap(new Rect(curX + 4f, tabY + 2f, capW, tabH - 4f), "E", fadeAlpha);

        // Subtle divider below tab bar
        GUI.color = new Color(1f, 1f, 1f, 0.45f * fadeAlpha);
        GUI.DrawTexture(new Rect(inner.x, tabY + tabH + 10f, inner.width, 1f), _rowHairlineTex);

        // 3. Two-column body (Left: scrollable options list | Right: live description pane)
        float bodyY = tabY + tabH + 22f;
        const float footerH = 38f;
        float bodyH = Mathf.Max(140f, inner.yMax - bodyY - footerH - 12f);

        float colGap = 38f;
        float listW = Mathf.Clamp(inner.width * 0.58f, 340f, 620f);
        float descX = inner.x + listW + colGap;
        float descW = Mathf.Max(180f, inner.xMax - descX);

        Rect listArea = new Rect(inner.x, bodyY, listW, bodyH);
        GUILayout.BeginArea(listArea);
        _settingsScroll = GUILayout.BeginScrollView(_settingsScroll, GUIStyle.none, GUI.skin.verticalScrollbar, GUILayout.Width(listW), GUILayout.Height(bodyH));

        float rowContentW = listW - 18f;
        if (Event.current.type == EventType.Layout)
        {
            _currentTabTotalRows = 0;
        }

        switch (_activeSettingsTab)
        {
            case SettingsSubTab.Controls:
                DrawGtaControlsTab(rowContentW);
                break;
            case SettingsSubTab.Gameplay:
                DrawGtaGameplayTab(rowContentW);
                break;
            case SettingsSubTab.Video:
                DrawGtaVideoTab(rowContentW);
                break;
            case SettingsSubTab.UI:
                DrawGtaUiTab(rowContentW);
                break;
            case SettingsSubTab.Audio:
                DrawGtaAudioTab(rowContentW);
                break;
            case SettingsSubTab.Effects:
                DrawGtaEffectsTab(rowContentW);
                break;
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();

        // Right live description column (matches GTA 6 screenshot)
        if (!string.IsNullOrEmpty(_descTitle))
        {
            float descY = bodyY + 14f;
            GUI.color = new Color(1f, 1f, 1f, fadeAlpha);
            GUI.Label(new Rect(descX, descY, descW, 24f), _descTitle.ToUpperInvariant(), _gtaDescTitleStyle);

            GUI.color = new Color(1f, 1f, 1f, 0.85f * fadeAlpha);
            GUI.DrawTexture(new Rect(descX, descY + 26f, Mathf.Min(descW, 180f), 2f), _viceHorizTex, ScaleMode.StretchToFill);

            GUI.color = new Color(1f, 1f, 1f, 0.86f * fadeAlpha);
            GUI.Label(new Rect(descX, descY + 40f, descW, 110f), _descBody, _gtaDescBodyStyle);

            if (!string.IsNullOrEmpty(_descNote))
            {
                GUI.color = new Color(1f, 1f, 1f, 0.94f * fadeAlpha);
                GUI.Label(new Rect(descX, descY + 146f, descW, 70f), _descNote, _gtaDescNoteStyle);
            }
        }

        // 4. Footer: row counter on bottom-left (e.g. "2 / 15") + action buttons on bottom-right
        float footerY = inner.yMax - footerH;
        GUI.color = new Color(1f, 1f, 1f, 0.35f * fadeAlpha);
        GUI.DrawTexture(new Rect(inner.x, footerY - 8f, inner.width, 1f), _rowHairlineTex);

        int totalRows = Mathf.Max(1, _currentTabTotalRows);
        int shownIdx = Mathf.Clamp(_hoveredSettingRow + 1, 1, totalRows);
        GUI.color = new Color(1f, 1f, 1f, 0.78f * fadeAlpha);
        GUI.Label(new Rect(inner.x, footerY, 160f, footerH), $"{shownIdx}  /  {totalRows}", _gtaFooterCounterStyle);

        float btnY = footerY + 4f;
        const float btnH = 30f;
        float bx = inner.xMax;

        bx -= 118f;
        if (DrawGtaFooterButton(0, new Rect(bx, btnY, 118f, btnH), "BACK  [ESC]", fadeAlpha))
        {
            _pendingView = PauseView.Main;
            _hasPendingView = true;
        }

        bx -= 160f;
        if (DrawGtaFooterButton(1, new Rect(bx, btnY, 152f, btnH), "RESTORE DEFAULTS", fadeAlpha))
        {
            _pendingResetDefaults = true;
        }

        bx -= 136f;
        if (DrawGtaFooterButton(2, new Rect(bx, btnY, 128f, btnH), "SAVE & APPLY", fadeAlpha))
        {
            _pendingSaveAndBack = true;
        }

        GUI.color = prev;
    }

    private void DrawStaticKeyCap(Rect r, string label, float alpha)
    {
        if (Event.current.type != EventType.Repaint) return;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.DrawTexture(r, _whiteTex);
        SetStyleAllTextColors(_gtaKeyCapStyle, Color.black);
        GUI.Label(r, label, _gtaKeyCapStyle);
    }

    private static float EvalClickKickX(float pulse, float maxKick)
    {
        if (pulse <= 0.001f) return 0f;
        float t = 1f - Mathf.Clamp01(pulse); // 0 -> 1
        if (t < 0.25f) return Mathf.Lerp(0f, -maxKick, t / 0.25f);
        if (t < 0.60f) return Mathf.Lerp(-maxKick, maxKick * 0.35f, (t - 0.25f) / 0.35f);
        return Mathf.Lerp(maxKick * 0.35f, 0f, (t - 0.60f) / 0.40f);
    }

    private static float EvalClickFlashAlpha(float pulse, float maxAlpha)
    {
        if (pulse <= 0.001f) return 0f;
        return Mathf.Pow(Mathf.Clamp01(pulse), 1.6f) * maxAlpha;
    }

    private bool DrawGtaFooterButton(int footerIdx, Rect r, string label, float alpha)
    {
        bool hovered = r.Contains(Event.current.mousePosition);
        float pulse = (footerIdx >= 0 && footerIdx < _footerClickPulse.Length) ? _footerClickPulse[footerIdx] : 0f;
        Rect drawR = r;
        drawR.x += EvalClickKickX(pulse, 5f);

        if (Event.current.type == EventType.Repaint)
        {
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(drawR, hovered ? _tabActiveTex : _tabIdleTex, ScaleMode.StretchToFill);
            SetStyleAllTextColors(_gtaFooterActionStyle, hovered ? Color.black : new Color(0.92f, 0.90f, 0.91f, 0.94f));
            GUI.Label(drawR, label, _gtaFooterActionStyle);

            float flashA = EvalClickFlashAlpha(pulse, 0.85f) * alpha;
            if (flashA > 0.005f && _whiteTex != null)
            {
                GUI.color = new Color(1f, 1f, 1f, flashA);
                GUI.DrawTexture(drawR, _whiteTex);
            }
        }
        if (GUI.Button(r, GUIContent.none, GUIStyle.none))
        {
            if (footerIdx >= 0 && footerIdx < _footerClickPulse.Length) _footerClickPulse[footerIdx] = 1f;
            return true;
        }
        return false;
    }

    private void UpdateSettingDescription(int rowIdx, bool isHovered, string title, string desc, string note)
    {
        if (rowIdx + 1 > _currentTabTotalRows)
        {
            _currentTabTotalRows = rowIdx + 1;
        }
        if (isHovered)
        {
            if (_lastSettingHoverSoundRow != rowIdx && Event.current.type == EventType.Repaint)
            {
                _lastSettingHoverSoundRow = rowIdx;
                PlayHoverSound();
            }
            _hoveredSettingRow = rowIdx;
            _descTitle = title;
            _descBody = desc;
            _descNote = note;
        }
        else if (_hoveredSettingRow == rowIdx || string.IsNullOrEmpty(_descTitle))
        {
            _descTitle = title;
            _descBody = desc;
            _descNote = note;
        }
    }

    private bool DrawGtaToggleRow(int rowIdx, float width, string label, string desc, bool value, string note, out bool newValue, bool enabled = true)
    {
        newValue = value;
        Rect rowRect = GUILayoutUtility.GetRect(width, 40f, GUILayout.Width(width), GUILayout.Height(40f));
        bool hovered = enabled && rowRect.Contains(Event.current.mousePosition);
        UpdateSettingDescription(rowIdx, hovered, label, desc, note);

        if (Event.current.type == EventType.Repaint)
        {
            float rowPulse = (_rowClickPulseIndex == rowIdx) ? _rowClickPulse : 0f;
            Rect drawRow = rowRect;
            drawRow.x += EvalClickKickX(rowPulse, 2.5f) * (-_rowClickDir);

            DrawGtaRowChrome(drawRow, hovered);

            Color fg = hovered
                ? Color.black
                : (enabled ? new Color(0.93f, 0.91f, 0.92f, 0.95f) : new Color(0.55f, 0.52f, 0.53f, 0.65f));
            SetStyleAllTextColors(_gtaRowLabelStyle, fg);
            SetStyleAllTextColors(_gtaRowValueStyle, fg);

            GUI.color = Color.white;
            GUI.Label(new Rect(drawRow.x + 14f, drawRow.y, drawRow.width - 140f, drawRow.height), label, _gtaRowLabelStyle);
            GUI.Label(new Rect(drawRow.xMax - 122f, drawRow.y, 58f, drawRow.height), value ? "On" : "Off", _gtaRowValueStyle);

            Texture2D pillTex = value
                ? (hovered ? _toggleOnHoverTex : _toggleOnTex)
                : (hovered ? _toggleOffHoverTex : _toggleOffTex);
            if (pillTex != null)
            {
                GUI.DrawTexture(new Rect(drawRow.xMax - 54f, drawRow.y + 10f, 40f, 20f), pillTex, ScaleMode.StretchToFill);
            }

            float rowFlashA = EvalClickFlashAlpha(rowPulse, 0.42f);
            if (rowFlashA > 0.005f && _whiteTex != null)
            {
                GUI.color = new Color(1f, 1f, 1f, rowFlashA);
                GUI.DrawTexture(drawRow, _whiteTex);
                GUI.color = Color.white;
            }
        }

        if (enabled && GUI.Button(rowRect, GUIContent.none, GUIStyle.none))
        {
            newValue = !value;
            _rowClickPulseIndex = rowIdx;
            _rowClickPulse = 1f;
            _rowClickDir = -1;
            PlayClickSound(isBack: false);
            return true;
        }
        return false;
    }

    private bool DrawGtaStepperRow(int rowIdx, float width, string label, string desc, string valueText, string counterText, string note, out int delta, bool enabled = true)
    {
        delta = 0;
        Rect rowRect = GUILayoutUtility.GetRect(width, 40f, GUILayout.Width(width), GUILayout.Height(40f));
        bool hovered = enabled && rowRect.Contains(Event.current.mousePosition);
        UpdateSettingDescription(rowIdx, hovered, label, desc, note);

        Rect leftArrow = new Rect(rowRect.xMax - 52f, rowRect.y + 6f, 22f, 28f);
        Rect rightArrow = new Rect(rowRect.xMax - 28f, rowRect.y + 6f, 22f, 28f);

        if (Event.current.type == EventType.Repaint)
        {
            float rowPulse = (_rowClickPulseIndex == rowIdx) ? _rowClickPulse : 0f;
            float kickX = EvalClickKickX(rowPulse, 2.5f) * (-_rowClickDir);
            Rect drawRow = rowRect;
            drawRow.x += kickX;
            Rect drawLeftArrow = new Rect(leftArrow.x + kickX, leftArrow.y, leftArrow.width, leftArrow.height);
            Rect drawRightArrow = new Rect(rightArrow.x + kickX, rightArrow.y, rightArrow.width, rightArrow.height);

            DrawGtaRowChrome(drawRow, hovered);

            Color fg = hovered
                ? Color.black
                : (enabled ? new Color(0.93f, 0.91f, 0.92f, 0.95f) : new Color(0.55f, 0.52f, 0.53f, 0.65f));
            Color subFg = hovered
                ? new Color(0f, 0f, 0f, 0.72f)
                : new Color(0.76f, 0.70f, 0.72f, 0.85f);

            SetStyleAllTextColors(_gtaRowLabelStyle, fg);
            SetStyleAllTextColors(_gtaRowValueStyle, fg);
            SetStyleAllTextColors(_gtaRowCounterStyle, subFg);
            SetStyleAllTextColors(_gtaArrowBtnStyle, fg);

            GUI.color = Color.white;
            GUI.Label(new Rect(drawRow.x + 14f, drawRow.y, drawRow.width - 230f, drawRow.height), label, _gtaRowLabelStyle);

            float rightAnchor = drawRow.xMax - 58f;
            if (!string.IsNullOrEmpty(counterText))
            {
                GUI.Label(new Rect(rightAnchor - 48f, drawRow.y, 44f, drawRow.height), counterText, _gtaRowCounterStyle);
                rightAnchor -= 52f;
            }
            GUI.Label(new Rect(rightAnchor - 120f, drawRow.y, 118f, drawRow.height), valueText, _gtaRowValueStyle);

            GUI.Label(drawLeftArrow, "<", _gtaArrowBtnStyle);
            GUI.Label(drawRightArrow, ">", _gtaArrowBtnStyle);

            float rowFlashA = EvalClickFlashAlpha(rowPulse, 0.42f);
            if (rowFlashA > 0.005f && _whiteTex != null)
            {
                GUI.color = new Color(1f, 1f, 1f, rowFlashA);
                GUI.DrawTexture(drawRow, _whiteTex);
                GUI.color = Color.white;
            }
        }

        if (enabled)
        {
            if (GUI.Button(leftArrow, GUIContent.none, GUIStyle.none))
            {
                delta = -1;
                _rowClickPulseIndex = rowIdx;
                _rowClickPulse = 1f;
                _rowClickDir = -1;
                PlayClickSound(isBack: false);
                return true;
            }
            if (GUI.Button(rightArrow, GUIContent.none, GUIStyle.none))
            {
                delta = 1;
                _rowClickPulseIndex = rowIdx;
                _rowClickPulse = 1f;
                _rowClickDir = 1;
                PlayClickSound(isBack: false);
                return true;
            }
        }
        return false;
    }

    private void DrawGtaKeybindRow(int rowIdx, float width, string actionLabel, string keyCombo, string desc)
    {
        Rect rowRect = GUILayoutUtility.GetRect(width, 38f, GUILayout.Width(width), GUILayout.Height(38f));
        bool hovered = rowRect.Contains(Event.current.mousePosition);
        UpdateSettingDescription(rowIdx, hovered, actionLabel, desc, $"Assigned Key: {keyCombo}");

        if (Event.current.type == EventType.Repaint)
        {
            DrawGtaRowChrome(rowRect, hovered);

            Color fg = hovered ? Color.black : new Color(0.92f, 0.90f, 0.91f, 0.94f);
            SetStyleAllTextColors(_gtaRowLabelStyle, fg);
            GUI.color = Color.white;
            GUI.Label(new Rect(rowRect.x + 14f, rowRect.y, rowRect.width - 170f, rowRect.height), actionLabel, _gtaRowLabelStyle);

            Rect badgeRect = new Rect(rowRect.xMax - 148f, rowRect.y + 8f, 134f, 22f);
            GUI.color = hovered ? new Color(0f, 0f, 0f, 0.22f) : new Color(1f, 1f, 1f, 0.12f);
            GUI.DrawTexture(badgeRect, _whiteTex);
            GUI.color = Color.white;
            SetStyleAllTextColors(_gtaKeyBadgeRowStyle, hovered ? Color.black : new Color(0.96f, 0.84f, 0.85f, 1f));
            GUI.Label(badgeRect, keyCombo, _gtaKeyBadgeRowStyle);
        }
    }

    private void DrawGtaRowChrome(Rect rowRect, bool hovered)
    {
        if (hovered)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(rowRect, _navHoverBarTex, ScaleMode.StretchToFill);
        }
        GUI.color = hovered ? new Color(0f, 0f, 0f, 0.25f) : new Color(1f, 1f, 1f, 0.12f);
        GUI.DrawTexture(new Rect(rowRect.x, rowRect.yMax - 1f, rowRect.width, 1f), _whiteTex);
        GUI.color = Color.white;
    }

    private void DrawGtaControlsTab(float w)
    {
        int r = 0;

        bool hasCam = _fpsCamera != null;
        float sens = hasCam ? _fpsCamera.fareHassasiyeti : 126f;
        if (DrawGtaStepperRow(r++, w, "Mouse Sensitivity", "Adjusts horizontal and vertical camera look speed during combat and exploration.", $"{sens:F0}", "", hasCam ? "Applies immediately." : "Available in gameplay scene.", out int sensDelta, hasCam))
        {
            _fpsCamera.fareHassasiyeti = Mathf.Clamp(sens + sensDelta * 5f, 15f, 300f);
            _settingsDirty = true;
        }

        bool invY = hasCam && _fpsCamera.fareTersY;
        if (DrawGtaToggleRow(r++, w, "Invert Y-Axis", "Reverses vertical mouse look direction.", invY, invY ? "On: Moving mouse up looks down." : "Off: Standard vertical look.", out bool newInvY, hasCam))
        {
            _fpsCamera.fareTersY = newInvY;
            _settingsDirty = true;
        }

        PlayerSlideController slide = PlayerSlideController.Instance;
        bool hasSlide = slide != null;
        bool holdSlide = hasSlide && slide.holdToSlide;
        if (DrawGtaStepperRow(r++, w, "Slide Input", "Choose whether sliding triggers from a single press or requires holding the key.", holdSlide ? "Hold" : "Toggle", holdSlide ? "2 / 2" : "1 / 2", "Trigger slide while sprinting with C.", out int slideDelta, hasSlide))
        {
            slide.holdToSlide = (slideDelta != 0) ? !holdSlide : holdSlide;
            _settingsDirty = true;
        }

        DrawGtaKeybindRow(r++, w, "Move", "W A S D", "Directional movement across sectors.");
        DrawGtaKeybindRow(r++, w, "Sprint", "LEFT SHIFT", "Rapid tactical sprint with weighted momentum.");
        DrawGtaKeybindRow(r++, w, "Slide", "SHIFT + C", "Grounded combat slide with friction braking.");
        DrawGtaKeybindRow(r++, w, "Jump", "SPACE", "Jump or chain into a slide-jump boost.");
        DrawGtaKeybindRow(r++, w, "Slow-Motion", "Q", "Activates bullet-time focus mode.");
        DrawGtaKeybindRow(r++, w, "Fire Primary / Left", "LEFT CLICK", "Fires main weapon or left-hand dual weapon.");
        DrawGtaKeybindRow(r++, w, "Fire Right (Dual)", "RIGHT CLICK", "Fires right-hand weapon while dual wielding.");
        DrawGtaKeybindRow(r++, w, "Kick", "F / V", "Kicks enemies, doors, and loose physics props.");
        DrawGtaKeybindRow(r++, w, "Reload", "R", "Reloads magazine or shells.");
        DrawGtaKeybindRow(r++, w, "Select Weapon", "1 / 2 / 3", "Switches right-hand weapon slot.");
        DrawGtaKeybindRow(r++, w, "Dual Wield Wheel", "TAB (HOLD)", "Opens left-hand weapon selection wheel.");
        DrawGtaKeybindRow(r++, w, "Quick Dual Toggle", "X", "Toggles between single 2-handed and dual wield.");
    }

    private void DrawGtaGameplayTab(float w)
    {
        int r = 0;

        bool hasCross = _crosshair != null;
        bool crossOn = hasCross && _crosshair.enableCrosshair;
        if (DrawGtaToggleRow(r++, w, "Dynamic Crosshair", "Displays a reactive reticle that expands with movement, sprint, and recoil.", crossOn, crossOn ? "On: Dynamic reticle active." : "Off: Minimal immersion mode.", out bool newCrossOn, hasCross))
        {
            _crosshair.enableCrosshair = newCrossOn;
            _settingsDirty = true;
        }

        PlayerSlideController slide = PlayerSlideController.Instance;
        bool hasSlide = slide != null;
        bool cancelWall = !hasSlide || slide.cancelSlideOnWallHit;
        if (DrawGtaToggleRow(r++, w, "Cancel Slide on Wall Hit", "Automatically interrupts a slide when impacting a solid wall or obstacle.", cancelWall, cancelWall ? "On: Firm wall-stop feel." : "Off: Slide continues along obstacle.", out bool newCancelWall, hasSlide))
        {
            slide.cancelSlideOnWallHit = newCancelWall;
            _settingsDirty = true;
        }

        bool hintOn = _tuningManager != null ? _tuningManager.showCornerHotkeyHint : _settings.showDevHintBar;
        if (DrawGtaToggleRow(r++, w, "Developer Shortcut Bar", "Shows the compact F4–F11 tuning shortcut overlay in the corner.", hintOn, "Useful during active development builds.", out bool newHintOn, true))
        {
            _settings.showDevHintBar = newHintOn;
            if (_tuningManager != null) _tuningManager.showCornerHotkeyHint = newHintOn;
            _settingsDirty = true;
        }

        int diffIdx = Mathf.Clamp(_settings.difficultyIndex, 0, DifficultyLabels.Length - 1);
        if (DrawGtaStepperRow(r++, w, "Difficulty", "Sets enemy reaction speed, aggression, and incoming damage scaling.", DifficultyLabels[diffIdx], $"{diffIdx + 1} / {DifficultyLabels.Length}", "Preview layout option — gameplay wiring planned.", out int diffDelta, true))
        {
            _settings.difficultyIndex = (diffIdx + diffDelta + DifficultyLabels.Length) % DifficultyLabels.Length;
            _settingsDirty = true;
        }

        if (DrawGtaToggleRow(r++, w, "Subtitles", "Displays dialogue captions and surveillance broadcast transcripts.", _settings.subtitlesEnabled, "Preview layout option — dialogue system planned.", out bool newSubs, true))
        {
            _settings.subtitlesEnabled = newSubs;
            _settingsDirty = true;
        }
    }

    private void DrawGtaVideoTab(float w)
    {
        int r = 0;

        bool fs = Screen.fullScreen;
        if (DrawGtaToggleRow(r++, w, "Fullscreen", "Switches between exclusive fullscreen and windowed display mode.", fs, fs ? "On: Full display coverage." : "Off: Windowed mode.", out bool newFs, true))
        {
            Screen.fullScreen = newFs;
        }

        bool vsync = QualitySettings.vSyncCount > 0;
        if (DrawGtaToggleRow(r++, w, "Vertical Sync (VSync)", "Synchronizes frame output with monitor refresh rate to prevent tearing.", vsync, vsync ? "On: Tears eliminated." : "Off: Lowest input latency.", out bool newVsync, true))
        {
            QualitySettings.vSyncCount = newVsync ? 1 : 0;
            _settings.vsyncEnabled = newVsync;
            _settingsDirty = true;
        }

        int fpsIdx = Mathf.Clamp(_settings.targetFpsIndex, 0, TargetFpsLabels.Length - 1);
        if (DrawGtaStepperRow(r++, w, "Frame Rate Limit", "Caps maximum rendered frames per second for consistent pacing.", TargetFpsLabels[fpsIdx], $"{fpsIdx + 1} / {TargetFpsLabels.Length}", "Applied immediately.", out int fpsDelta, true))
        {
            fpsIdx = (fpsIdx + fpsDelta + TargetFpsLabels.Length) % TargetFpsLabels.Length;
            _settings.targetFpsIndex = fpsIdx;
            Application.targetFrameRate = TargetFpsValues[fpsIdx];
            _settingsDirty = true;
        }

        string[] qNames = QualitySettings.names;
        if (qNames != null && qNames.Length > 0)
        {
            int qIdx = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, qNames.Length - 1);
            if (DrawGtaStepperRow(r++, w, "Graphics Quality", "Selects overall URP shadow, texture, and lighting fidelity preset.", qNames[qIdx], $"{qIdx + 1} / {qNames.Length}", "Switching presets may briefly pause rendering.", out int qDelta, true))
            {
                int nextQ = (qIdx + qDelta + qNames.Length) % qNames.Length;
                QualitySettings.SetQualityLevel(nextQ, true);
            }
        }

        bool hasFov = _cameraShake != null || _fpsCamera != null;
        float fov = _cameraShake != null ? _cameraShake.baseFOV : (_fpsCamera != null ? _fpsCamera.fieldOfView : 75f);
        if (DrawGtaStepperRow(r++, w, "Field of View (FOV)", "Controls camera horizontal viewing angle during normal movement.", $"{fov:F0}°", "", "Recommended range: 70°–95°.", out int fovDelta, hasFov))
        {
            float newFov = Mathf.Clamp(fov + fovDelta * 5f, 55f, 105f);
            if (_cameraShake != null) _cameraShake.SetBaseFOV(newFov);
            else if (_fpsCamera != null) _fpsCamera.SetFieldOfView(newFov);
            _settingsDirty = true;
        }

        int bright = Mathf.Clamp(_settings.brightnessPercent, 50, 150);
        if (DrawGtaStepperRow(r++, w, "Brightness", "Adjusts overall display gamma and shadow visibility inside dark sectors.", $"{bright}%", "", "Preview layout option — post-volume wiring planned.", out int bDelta, true))
        {
            _settings.brightnessPercent = Mathf.Clamp(bright + bDelta * 5, 50, 150);
            _settingsDirty = true;
        }
    }

    private void DrawGtaUiTab(float w)
    {
        int r = 0;

        int famIdx = Mathf.Clamp(_settings.menuFontFamilyIndex, 0, FontFamilyLabels.Length - 1);
        if (DrawGtaStepperRow(r++, w, "Menu Font", "Selects the typeface family used across the pause menu and all settings submenus.", FontFamilyLabels[famIdx], $"{famIdx + 1} / {FontFamilyLabels.Length}", "Applied live across all pause screens.", out int famDelta, true))
        {
            _settings.menuFontFamilyIndex = (famIdx + famDelta + FontFamilyLabels.Length) % FontFamilyLabels.Length;
            _settingsDirty = true;
            ApplyTypographyToStyles();
        }

        int headWIdx = Mathf.Clamp(_settings.menuHeadWeightIndex, 0, FontWeightLabels.Length - 1);
        if (DrawGtaStepperRow(r++, w, "Heading Weight", "Controls thickness of titles, sidebar navigation, tabs, values, and action buttons.", FontWeightLabels[headWIdx], $"{headWIdx + 1} / {FontWeightLabels.Length}", "Oswald includes all 5 static weights.", out int hwDelta, famIdx != 3))
        {
            _settings.menuHeadWeightIndex = Mathf.Clamp(headWIdx + hwDelta, 0, FontWeightLabels.Length - 1);
            _settingsDirty = true;
            ApplyTypographyToStyles();
        }

        int bodyWIdx = Mathf.Clamp(_settings.menuBodyWeightIndex, 0, FontWeightLabels.Length - 1);
        if (DrawGtaStepperRow(r++, w, "Body Weight", "Controls thickness of setting labels, descriptions, counters, and secondary text.", FontWeightLabels[bodyWIdx], $"{bodyWIdx + 1} / {FontWeightLabels.Length}", "Applied live to rows and descriptions.", out int bwDelta, famIdx != 3))
        {
            _settings.menuBodyWeightIndex = Mathf.Clamp(bodyWIdx + bwDelta, 0, FontWeightLabels.Length - 1);
            _settingsDirty = true;
            ApplyTypographyToStyles();
        }

        int sizePct = Mathf.Clamp(_settings.menuFontSizePercent, 80, 135);
        if (DrawGtaStepperRow(r++, w, "Menu Font Scale", "Scales font sizes proportionally across headers, rows, tabs, and descriptions.", $"{sizePct}%", "", "Recommended range: 90%–115%.", out int szDelta, true))
        {
            _settings.menuFontSizePercent = Mathf.Clamp(sizePct + szDelta * 5, 80, 135);
            _settingsDirty = true;
            ApplyTypographyToStyles();
        }

        int sidePt = Mathf.Clamp(_settings.sidebarFontSize, 14, 24);
        if (DrawGtaStepperRow(r++, w, "Sidebar Text Size", "Adjusts the point size of left-panel items (RESUME, SETTINGS, etc.).", $"{sidePt} pt", "", "Default: 18 pt.", out int spDelta, true))
        {
            _settings.sidebarFontSize = Mathf.Clamp(sidePt + spDelta, 14, 24);
            _settingsDirty = true;
            ApplyTypographyToStyles();
        }

        if (DrawGtaToggleRow(r++, w, "Extra Bold Headings", "Adds synthetic bold emphasis on top of the selected heading weight.", _settings.menuExtraBoldHeadings, _settings.menuExtraBoldHeadings ? "On: Extra heavy headings." : "Off: Crisp native weight.", out bool newExtraBold, true))
        {
            _settings.menuExtraBoldHeadings = newExtraBold;
            _settingsDirty = true;
            ApplyTypographyToStyles();
        }

        int logoX = Mathf.Clamp(_settings.logoOffsetX, 0, 80);
        if (DrawGtaStepperRow(r++, w, "Logo Offset X", "Shifts the top-left OVERQUALIFIED logo horizontally inside the black sidebar.", $"{logoX} px", "", "Default: 42 px.", out int lxDelta, true))
        {
            _settings.logoOffsetX = Mathf.Clamp(logoX + lxDelta * 4, 0, 80);
            _settingsDirty = true;
        }
    }

    private void DrawGtaAudioTab(float w)
    {
        int r = 0;

        float master = AudioListener.volume;
        if (DrawGtaStepperRow(r++, w, "Master Volume", "Controls global output volume across all game audio channels.", $"{Mathf.RoundToInt(master * 100f)}%", "", "Applies immediately.", out int mDelta, true))
        {
            float nv = Mathf.Clamp01(Mathf.Round((master + mDelta * 0.05f) * 20f) / 20f);
            AudioListener.volume = nv;
            _settings.masterVolume = nv;
            _settingsDirty = true;
        }

        bool hasCombat = _combatFeedback != null;
        float hitVol = hasCombat ? _combatFeedback.hitmarkerVolume : _settings.hitmarkerVolume;
        if (DrawGtaStepperRow(r++, w, "Hitmarker Volume", "Controls audio feedback loudness on hit confirmation and kills.", $"{Mathf.RoundToInt(hitVol * 100f)}%", "", hasCombat ? "Applies immediately." : "Available in combat scene.", out int hDelta, hasCombat))
        {
            float nv = Mathf.Clamp01(Mathf.Round((hitVol + hDelta * 0.05f) * 20f) / 20f);
            _combatFeedback.hitmarkerVolume = nv;
            _settings.hitmarkerVolume = nv;
            _settingsDirty = true;
        }

        if (DrawGtaStepperRow(r++, w, "SFX Volume", "Adjusts gunfire, footsteps, reloads, and environmental sound effects.", $"{Mathf.RoundToInt(_settings.sfxVolume * 100f)}%", "", "Preview layout option — mixer bus wiring planned.", out int sDelta, true))
        {
            _settings.sfxVolume = Mathf.Clamp01(Mathf.Round((_settings.sfxVolume + sDelta * 0.05f) * 20f) / 20f);
            _settingsDirty = true;
        }

        if (DrawGtaStepperRow(r++, w, "Music Volume", "Controls background soundtrack and tension ambience volume.", $"{Mathf.RoundToInt(_settings.musicVolume * 100f)}%", "", "Preview layout option — music bus wiring planned.", out int muDelta, true))
        {
            _settings.musicVolume = Mathf.Clamp01(Mathf.Round((_settings.musicVolume + muDelta * 0.05f) * 20f) / 20f);
            _settingsDirty = true;
        }

        if (DrawGtaStepperRow(r++, w, "Dialogue Volume", "Controls broadcast announcements and character voice loudness.", $"{Mathf.RoundToInt(_settings.dialogueVolume * 100f)}%", "", "Preview layout option — voice bus wiring planned.", out int dDelta, true))
        {
            _settings.dialogueVolume = Mathf.Clamp01(Mathf.Round((_settings.dialogueVolume + dDelta * 0.05f) * 20f) / 20f);
            _settingsDirty = true;
        }
    }

    private void DrawGtaEffectsTab(float w)
    {
        int r = 0;

        bool wmbOn = WeaponMotionBlurSettings.Enabled;
        if (DrawGtaToggleRow(r++, w, "Weapon Motion Blur", "Applies CoD-style per-object directional motion blur to first-person weapons.", wmbOn, wmbOn ? "On: Fast weapon motion trails active." : "Off: Razor-sharp weapon frames.", out bool newWmbOn, true))
        {
            WeaponMotionBlurSettings.Enabled = newWmbOn;
            _settingsDirty = true;
        }

        float wmbInt = WeaponMotionBlurSettings.Intensity;
        if (DrawGtaStepperRow(r++, w, "Weapon Blur Intensity", "Scales the streak strength of first-person weapon motion blur.", $"{Mathf.RoundToInt(wmbInt * 100f)}%", "", "Requires Weapon Motion Blur enabled.", out int wbDelta, wmbOn))
        {
            WeaponMotionBlurSettings.Intensity = Mathf.Clamp(Mathf.Round((wmbInt + wbDelta * 0.1f) * 10f) / 10f, 0f, 2f);
            _settingsDirty = true;
        }

        bool hasShake = _cameraShake != null;
        bool reloadShake = hasShake && _cameraShake.enableReloadCameraShake;
        if (DrawGtaToggleRow(r++, w, "Reload Camera Shake", "Adds crisp mechanical camera impulses during magazine swaps and pumps.", reloadShake, reloadShake ? "On: Tactile reload feedback." : "Off: Steady camera during reloads.", out bool newReloadShake, hasShake))
        {
            _cameraShake.enableReloadCameraShake = newReloadShake;
            _settingsDirty = true;
        }

        float shakeInt = hasShake ? _cameraShake.reloadShakeIntensity : 1f;
        if (DrawGtaStepperRow(r++, w, "Reload Shake Intensity", "Multiplies camera recoil strength during reload actions.", $"{Mathf.RoundToInt(shakeInt * 100f)}%", "", "Applies immediately.", out int shDelta, hasShake && reloadShake))
        {
            _cameraShake.reloadShakeIntensity = Mathf.Clamp(Mathf.Round((shakeInt + shDelta * 0.1f) * 10f) / 10f, 0f, 2f);
            _settingsDirty = true;
        }

        bool wolfOn = hasShake && _cameraShake.enableWolfensteinLocomotionFeel;
        if (DrawGtaToggleRow(r++, w, "Weighted Locomotion Feel", "Enables heavy stride bobbing, heel-strike impacts, and boot-plant inertia.", wolfOn, "Fine-tune exact curves anytime with F9.", out bool newWolfOn, hasShake))
        {
            _cameraShake.enableWolfensteinLocomotionFeel = newWolfOn;
            _settingsDirty = true;
        }

        int goreIdx = Mathf.Clamp(_settings.goreLevelIndex, 0, GoreLevelLabels.Length - 1);
        if (DrawGtaStepperRow(r++, w, "Gore & Blood Level", "Adjusts intensity of blood decals, dismemberment, and gore debris.", GoreLevelLabels[goreIdx], $"{goreIdx + 1} / {GoreLevelLabels.Length}", "Preview layout option — gore hook planned.", out int gDelta, true))
        {
            _settings.goreLevelIndex = (goreIdx + gDelta + GoreLevelLabels.Length) % GoreLevelLabels.Length;
            _settingsDirty = true;
        }
    }

    private static void SetStyleAllTextColors(GUIStyle style, Color c)
    {
        if (style == null) return;
        style.normal.textColor = c;
        style.hover.textColor = c;
        style.active.textColor = c;
        style.focused.textColor = c;
    }

    private void EnsurePsychedelicMaterial()
    {
        if (_psychedelicMatAttempted) return;
        _psychedelicMatAttempted = true;
        Shader s = Resources.Load<Shader>("UI/PauseMenuPsychedelic");
        if (s != null && s.isSupported)
        {
            _backdropPsychedelicMat = new Material(s);
            _backdropPsychedelicMat.hideFlags = HideFlags.HideAndDontSave;
        }
    }

    private void EnsureGuiResources()
    {
        EnsurePsychedelicMaterial();
        if (!_logoLoadAttempted)
        {
            _logoLoadAttempted = true;
            _logoTex = Resources.Load<Texture2D>("UI/OverqualifiedLogo");
        }

        if (_whiteTex == null)
        {
            _whiteTex = MakeSolidTex(Color.white);
            _fallbackBackdropTex = MakeSolidTex(new Color(0.06f, 0.008f, 0.01f, 0.92f));
            _bloodGlowVignetteTex = MakeBloodGlowVignetteTex(128);
            _leftPlatformFillTex = MakeSolidTex(Color.black);
            _platformBorderTex = MakeSolidTex(new Color(0.85f, 0.14f, 0.16f, 0.22f));
            _glassCardTex = MakeSolidTex(new Color(0.04f, 0.04f, 0.048f, 0.88f));
            _glassSectionTex = MakeSolidTex(new Color(0.09f, 0.04f, 0.045f, 0.78f));
            _settingsGroupBgTex = MakeSolidTex(new Color(0.025f, 0.025f, 0.03f, 0.62f));
            _btnNormalTex = MakeSolidTex(new Color(0.11f, 0.11f, 0.13f, 0.96f));
            _btnHoverTex = MakeSolidTex(new Color(0.20f, 0.12f, 0.13f, 0.98f));
            _btnPrimaryTex = MakeSolidTex(new Color(0.82f, 0.14f, 0.16f, 0.96f));
            _btnPrimaryHoverTex = MakeSolidTex(new Color(0.95f, 0.20f, 0.22f, 1.0f));
            _dividerTex = MakeSolidTex(new Color(0.28f, 0.12f, 0.14f, 0.65f));
            _settingsOverlayBgTex = MakeSolidTex(new Color(0.035f, 0.012f, 0.016f, 0.80f));
            _tabIdleTex = MakeSolidTex(new Color(1f, 1f, 1f, 0.08f));
            _tabActiveTex = MakeSolidTex(new Color(0.90f, 0.09f, 0.13f, 0.98f));
            _rowHairlineTex = MakeSolidTex(new Color(1f, 1f, 1f, 0.18f));
            _toggleOffTex = MakePillToggleTex(40, 20, isOn: false, isHoveredRow: false);
            _toggleOnTex = MakePillToggleTex(40, 20, isOn: true, isHoveredRow: false);
            _toggleOffHoverTex = MakePillToggleTex(40, 20, isOn: false, isHoveredRow: true);
            _toggleOnHoverTex = MakePillToggleTex(40, 20, isOn: true, isHoveredRow: true);

            _navHoverBarTex = MakeHorizontalGradientTex(
                new Color(0.90f, 0.09f, 0.13f, 0.98f),
                new Color(0.82f, 0.07f, 0.11f, 0.90f),
                new Color(0.68f, 0.05f, 0.09f, 0.55f));

            _navQuitBarTex = MakeHorizontalGradientTex(
                new Color(0.84f, 0.06f, 0.10f, 0.98f),
                new Color(0.74f, 0.05f, 0.09f, 0.90f),
                new Color(0.58f, 0.04f, 0.07f, 0.55f));

            Color logoCrimson = new Color(0.92f, 0.14f, 0.14f, 0.95f);
            Color crimsonSoft = new Color(0.92f, 0.14f, 0.14f, 0.35f);
            Color crimsonClear = new Color(0.92f, 0.14f, 0.14f, 0.0f);
            _viceHorizTex = MakeHorizontalViceTex(logoCrimson, crimsonSoft, crimsonClear);
        }

        EnsureFontsLoaded();

        if (_titleStyle == null)
        {
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            _titleStyle.normal.textColor = new Color(0.97f, 0.98f, 1.00f, 1f);

            _navLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            _navLabelStyle.normal.textColor = Color.white;

            _panelHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleLeft
            };
            _panelHeaderStyle.normal.textColor = new Color(0.97f, 0.98f, 1.00f, 1f);

            _sectionTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft
            };
            _sectionTitleStyle.normal.textColor = new Color(1.00f, 0.46f, 0.44f, 1f);

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };
            _labelStyle.normal.textColor = new Color(0.94f, 0.91f, 0.91f, 1f);

            _valueLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleRight
            };
            _valueLabelStyle.normal.textColor = new Color(1.00f, 0.78f, 0.62f, 1f);

            _keyBadgeStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter
            };
            _keyBadgeStyle.normal.background = _btnNormalTex;
            _keyBadgeStyle.normal.textColor = new Color(1.00f, 0.62f, 0.58f, 1f);

            _smallBtnStyle = BuildButtonStyle(_btnNormalTex, _btnHoverTex, 12, FontStyle.Normal, null);
            _footerBtnStyle = BuildButtonStyle(_btnNormalTex, _btnHoverTex, 13, FontStyle.Normal, null);
            _footerPrimaryStyle = BuildButtonStyle(_btnPrimaryTex, _btnPrimaryHoverTex, 14, FontStyle.Normal, null);

            _toggleStyle = new GUIStyle(GUI.skin.toggle)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft
            };
            _toggleStyle.normal.textColor = new Color(0.94f, 0.91f, 0.91f, 1f);
            _toggleStyle.onNormal.textColor = new Color(1.00f, 0.54f, 0.52f, 1f);
            _toggleStyle.hover.textColor = Color.white;
            _toggleStyle.onHover.textColor = new Color(1.00f, 0.76f, 0.74f, 1f);

            _settingsGroupStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(10, 10, 8, 8)
            };
            _settingsGroupStyle.normal.background = _settingsGroupBgTex;

            _cctvHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            _cctvHeaderStyle.normal.textColor = new Color(0.94f, 0.96f, 0.99f, 1f);

            _cctvSubStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            _cctvSubStyle.normal.textColor = new Color(0.86f, 0.74f, 0.76f, 1f);

            _cctvThreatStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            _cctvThreatStyle.normal.textColor = new Color(0.95f, 0.16f, 0.20f, 1f);

            _gtaHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            _gtaHeaderStyle.normal.textColor = new Color(0.97f, 0.96f, 0.97f, 1f);

            _gtaTabStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };

            _gtaKeyCapStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };

            _gtaRowLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _gtaRowValueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };

            _gtaRowCounterStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };

            _gtaArrowBtnStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };

            _gtaDescTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            _gtaDescTitleStyle.normal.textColor = new Color(0.98f, 0.96f, 0.97f, 1f);

            _gtaDescBodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true
            };
            _gtaDescBodyStyle.normal.textColor = new Color(0.86f, 0.82f, 0.83f, 0.94f);

            _gtaDescNoteStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true
            };
            _gtaDescNoteStyle.normal.textColor = new Color(0.96f, 0.44f, 0.46f, 0.98f);

            _gtaFooterCounterStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };
            _gtaFooterCounterStyle.normal.textColor = new Color(0.86f, 0.80f, 0.82f, 0.90f);

            _gtaFooterActionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };

            _gtaKeyBadgeRowStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };

            ApplyTypographyToStyles();
        }
    }

    private void EnsureFontsLoaded()
    {
        if (_fontsLoaded) return;
        _fontsLoaded = true;

        _oswaldFonts[0] = Resources.Load<Font>("Fonts/PauseMenu_Oswald_Light");
        _oswaldFonts[1] = Resources.Load<Font>("Fonts/PauseMenu_Oswald_Regular");
        _oswaldFonts[2] = Resources.Load<Font>("Fonts/PauseMenu_Oswald_Medium");
        _oswaldFonts[3] = Resources.Load<Font>("Fonts/PauseMenu_Oswald_SemiBold");
        _oswaldFonts[4] = Resources.Load<Font>("Fonts/PauseMenu_Oswald_Bold");

        _barlowHeadFont = Resources.Load<Font>("Fonts/PauseMenu_DIN_Head");
        _barlowBodyFont = Resources.Load<Font>("Fonts/PauseMenu_DIN_Body");

        _osBahnschriftHeadFont = Font.CreateDynamicFontFromOSFont(
            new[] { "Bahnschrift SemiBold SemiCondensed", "Bahnschrift Condensed", "Bahnschrift", "Segoe UI Semibold", "Arial" },
            18);
        _osBahnschriftBodyFont = Font.CreateDynamicFontFromOSFont(
            new[] { "Bahnschrift Light", "Bahnschrift SemiLight", "Bahnschrift", "Segoe UI", "Arial" },
            14);
    }

    private Font ResolveMenuFont(int familyIdx, int weightIdx, bool isHeading, out bool needsSyntheticBold)
    {
        needsSyntheticBold = false;
        int w = Mathf.Clamp(weightIdx, 0, 4);

        if (familyIdx == 0) // Oswald
        {
            Font f = _oswaldFonts[w];
            if (f == null) f = _oswaldFonts[3] ?? _oswaldFonts[1] ?? _oswaldFonts[4];
            if (f != null) return f;
            needsSyntheticBold = isHeading && w >= 2;
            return isHeading ? _osBahnschriftHeadFont : _osBahnschriftBodyFont;
        }

        if (familyIdx == 1) // Barlow Condensed
        {
            Font f = w >= 2 ? (_barlowHeadFont ?? _barlowBodyFont) : (_barlowBodyFont ?? _barlowHeadFont);
            if (f != null) return f;
            needsSyntheticBold = isHeading && w >= 2;
            return isHeading ? _osBahnschriftHeadFont : _osBahnschriftBodyFont;
        }

        if (familyIdx == 2) // Bahnschrift (OS)
        {
            needsSyntheticBold = w >= 3;
            return isHeading ? _osBahnschriftHeadFont : _osBahnschriftBodyFont;
        }

        // 3: Unity Default
        needsSyntheticBold = w >= 2;
        return null;
    }

    private void ApplyTypographyToStyles()
    {
        if (_titleStyle == null) return;
        EnsureFontsLoaded();

        int fam = Mathf.Clamp(_settings.menuFontFamilyIndex, 0, FontFamilyLabels.Length - 1);
        int headW = Mathf.Clamp(_settings.menuHeadWeightIndex, 0, FontWeightLabels.Length - 1);
        int bodyW = Mathf.Clamp(_settings.menuBodyWeightIndex, 0, FontWeightLabels.Length - 1);
        float scale = Mathf.Clamp(_settings.menuFontSizePercent, 80, 135) / 100f;
        int sideBase = Mathf.Clamp(_settings.sidebarFontSize, 14, 24);

        Font headFont = ResolveMenuFont(fam, headW, true, out bool headNeedsBold);
        Font bodyFont = ResolveMenuFont(fam, bodyW, false, out bool bodyNeedsBold);
        FontStyle headStyle = (_settings.menuExtraBoldHeadings || headNeedsBold) ? FontStyle.Bold : FontStyle.Normal;
        FontStyle bodyStyle = bodyNeedsBold ? FontStyle.Bold : FontStyle.Normal;

        static int ScalePt(int basePt, float s) => Mathf.Max(9, Mathf.RoundToInt(basePt * s));
        static void Apply(GUIStyle st, Font f, int pt, FontStyle fs)
        {
            if (st == null) return;
            st.font = f;
            st.fontSize = pt;
            st.fontStyle = fs;
        }

        Apply(_titleStyle, headFont, ScalePt(28, scale), headStyle);
        Apply(_navLabelStyle, headFont, Mathf.Max(10, Mathf.RoundToInt(sideBase * (0.5f + 0.5f * scale))), headStyle);
        Apply(_panelHeaderStyle, headFont, ScalePt(22, scale), headStyle);
        Apply(_sectionTitleStyle, headFont, ScalePt(12, scale), headStyle);
        Apply(_valueLabelStyle, headFont, ScalePt(13, scale), headStyle);
        Apply(_keyBadgeStyle, headFont, ScalePt(12, scale), headStyle);
        Apply(_smallBtnStyle, headFont, ScalePt(12, scale), headStyle);
        Apply(_footerBtnStyle, headFont, ScalePt(13, scale), headStyle);
        Apply(_footerPrimaryStyle, headFont, ScalePt(14, scale), headStyle);
        Apply(_cctvHeaderStyle, headFont, ScalePt(12, scale), headStyle);
        Apply(_cctvThreatStyle, headFont, ScalePt(10, scale), headStyle);
        Apply(_gtaHeaderStyle, headFont, ScalePt(24, scale), headStyle);
        Apply(_gtaTabStyle, headFont, ScalePt(12, scale), headStyle);
        Apply(_gtaKeyCapStyle, headFont, ScalePt(11, scale), headStyle);
        Apply(_gtaRowValueStyle, headFont, ScalePt(13, scale), headStyle);
        Apply(_gtaArrowBtnStyle, headFont, ScalePt(14, scale), headStyle);
        Apply(_gtaDescTitleStyle, headFont, ScalePt(16, scale), headStyle);
        Apply(_gtaDescNoteStyle, headFont, ScalePt(12, scale), headStyle);
        Apply(_gtaFooterActionStyle, headFont, ScalePt(12, scale), headStyle);
        Apply(_gtaKeyBadgeRowStyle, headFont, ScalePt(12, scale), headStyle);

        Apply(_labelStyle, bodyFont, ScalePt(13, scale), bodyStyle);
        Apply(_toggleStyle, bodyFont, ScalePt(13, scale), bodyStyle);
        Apply(_cctvSubStyle, bodyFont, ScalePt(11, scale), bodyStyle);
        Apply(_gtaRowLabelStyle, bodyFont, ScalePt(14, scale), bodyStyle);
        Apply(_gtaRowCounterStyle, bodyFont, ScalePt(12, scale), bodyStyle);
        Apply(_gtaDescBodyStyle, bodyFont, ScalePt(13, scale), bodyStyle);
        Apply(_gtaFooterCounterStyle, bodyFont, ScalePt(12, scale), bodyStyle);

        _cctvHeaderWidth = _cctvHeaderStyle.CalcSize(new GUIContent("REC  //  FEED SUSPENDED")).x;
    }

    private static GUIStyle BuildButtonStyle(Texture2D normalTex, Texture2D hoverTex, int fontSize, FontStyle fontStyle, Font font = null)
    {
        GUIStyle st = new GUIStyle(GUI.skin.button)
        {
            font = font,
            fontSize = fontSize,
            fontStyle = fontStyle,
            alignment = TextAnchor.MiddleCenter
        };
        st.normal.background = normalTex;
        st.normal.textColor = new Color(0.95f, 0.97f, 0.99f, 1f);
        st.hover.background = hoverTex;
        st.hover.textColor = Color.white;
        st.active.background = hoverTex;
        st.active.textColor = Color.white;
        st.focused.background = hoverTex;
        st.focused.textColor = Color.white;
        return st;
    }

    private static Texture2D MakeSolidTex(Color col)
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.hideFlags = HideFlags.HideAndDontSave;
        tex.SetPixel(0, 0, col);
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeHorizontalGradientTex(Color left, Color mid, Color right)
    {
        const int w = 256;
        Texture2D tex = new Texture2D(w, 1, TextureFormat.RGBA32, false);
        tex.hideFlags = HideFlags.HideAndDontSave;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            Color c = t < 0.65f
                ? Color.Lerp(left, mid, t / 0.65f)
                : Color.Lerp(mid, right, (t - 0.65f) / 0.35f);
            tex.SetPixel(x, 0, c);
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeHorizontalViceTex(Color c0, Color c1, Color c2)
    {
        const int w = 256;
        Texture2D tex = new Texture2D(w, 1, TextureFormat.RGBA32, false);
        tex.hideFlags = HideFlags.HideAndDontSave;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            Color c = t < 0.5f
                ? Color.Lerp(c0, c1, t * 2f)
                : Color.Lerp(c1, c2, (t - 0.5f) * 2f);
            tex.SetPixel(x, 0, c);
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeBloodGlowVignetteTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.hideFlags = HideFlags.HideAndDontSave;
        tex.wrapMode = TextureWrapMode.Clamp;

        float inv = 2f / Mathf.Max(1f, size - 1);
        Color innerCol = new Color(0.62f, 0.05f, 0.06f, 1f);
        Color outerCol = new Color(0.24f, 0.015f, 0.02f, 1f);

        for (int y = 0; y < size; y++)
        {
            float ny = y * inv - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = x * inv - 1f;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float t = Mathf.SmoothStep(0.18f, 1.38f, dist);
                Color c = Color.Lerp(innerCol, outerCol, t);
                c.a = Mathf.Lerp(0.02f, 0.42f, t);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakePillToggleTex(int w, int h, bool isOn, bool isHoveredRow)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.hideFlags = HideFlags.HideAndDontSave;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float r = h * 0.5f;
        float knobR = r - 3f;
        float knobX = isOn ? (w - r) : r;
        float knobY = r;

        Color trackCol = isHoveredRow
            ? (isOn ? new Color(0f, 0f, 0f, 0.82f) : new Color(0f, 0f, 0f, 0.28f))
            : (isOn ? new Color(0.90f, 0.10f, 0.14f, 0.96f) : new Color(1f, 1f, 1f, 0.20f));
        Color knobCol = isHoveredRow
            ? (isOn ? new Color(0.94f, 0.16f, 0.20f, 1f) : Color.black)
            : Color.white;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;

                // Capsule SDF for pill track
                float clampedX = Mathf.Clamp(px, r, w - r);
                float trackDist = Mathf.Sqrt((px - clampedX) * (px - clampedX) + (py - r) * (py - r)) - (r - 0.5f);
                float trackAlpha = Mathf.Clamp01(0.5f - trackDist);

                // Circle SDF for knob
                float knobDist = Mathf.Sqrt((px - knobX) * (px - knobX) + (py - knobY) * (py - knobY)) - knobR;
                float knobAlpha = Mathf.Clamp01(0.5f - knobDist);

                Color outCol = new Color(trackCol.r, trackCol.g, trackCol.b, trackCol.a * trackAlpha);
                if (knobAlpha > 0.001f)
                {
                    float a = knobAlpha + outCol.a * (1f - knobAlpha);
                    if (a > 0.0001f)
                    {
                        outCol.r = (knobCol.r * knobAlpha + outCol.r * outCol.a * (1f - knobAlpha)) / a;
                        outCol.g = (knobCol.g * knobAlpha + outCol.g * outCol.a * (1f - knobAlpha)) / a;
                        outCol.b = (knobCol.b * knobAlpha + outCol.b * outCol.a * (1f - knobAlpha)) / a;
                    }
                    outCol.a = a;
                }
                tex.SetPixel(x, y, outCol);
            }
        }
        tex.Apply();
        return tex;
    }

    private void DestroyGeneratedTextures()
    {
        DestroyTex(ref _whiteTex);
        DestroyTex(ref _fallbackBackdropTex);
        DestroyTex(ref _bloodGlowVignetteTex);
        DestroyTex(ref _leftPlatformFillTex);
        DestroyTex(ref _platformBorderTex);
        DestroyTex(ref _navHoverBarTex);
        DestroyTex(ref _navQuitBarTex);
        DestroyTex(ref _viceHorizTex);
        DestroyTex(ref _glassCardTex);
        DestroyTex(ref _glassSectionTex);
        DestroyTex(ref _settingsGroupBgTex);
        DestroyTex(ref _btnNormalTex);
        DestroyTex(ref _btnHoverTex);
        DestroyTex(ref _btnPrimaryTex);
        DestroyTex(ref _btnPrimaryHoverTex);
        DestroyTex(ref _dividerTex);
        DestroyTex(ref _settingsOverlayBgTex);
        DestroyTex(ref _tabIdleTex);
        DestroyTex(ref _tabActiveTex);
        DestroyTex(ref _rowHairlineTex);
        DestroyTex(ref _toggleOffTex);
        DestroyTex(ref _toggleOnTex);
        DestroyTex(ref _toggleOffHoverTex);
        DestroyTex(ref _toggleOnHoverTex);

        if (_osBahnschriftHeadFont != null)
        {
            Destroy(_osBahnschriftHeadFont);
            _osBahnschriftHeadFont = null;
        }
        if (_osBahnschriftBodyFont != null)
        {
            Destroy(_osBahnschriftBodyFont);
            _osBahnschriftBodyFont = null;
        }
        _fontsLoaded = false;
        _hoverAnim.Dispose();
    }

    private static void DestroyTex(ref Texture2D tex)
    {
        if (tex != null)
        {
            Destroy(tex);
            tex = null;
        }
    }
}
