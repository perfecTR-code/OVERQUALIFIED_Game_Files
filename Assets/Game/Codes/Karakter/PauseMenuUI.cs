using System;
using System.Collections;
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
        Settings = 1,
        Controls = 2
    }

    [Serializable]
    private class PauseSettingsData
    {
        public int version = 1;
        public float masterVolume = 1.0f;
        public float hitmarkerVolume = 0.55f;
        public bool vsyncEnabled = false;
        public int targetFpsIndex = 0; // 0: Unlimited, 1: 60, 2: 120, 3: 144, 4: 240
        public bool showDevHintBar = true;
    }

    private const string SettingsPrefsKey = "OVERQUALIFIED_PauseSettingsV1";
    private static readonly int[] TargetFpsValues = { -1, 60, 120, 144, 240 };
    private static readonly string[] TargetFpsLabels = { "Unlimited", "60 FPS", "120 FPS", "144 FPS", "240 FPS" };

    // Bottom-up order (0 = bottom-most, 5 = top of bottom-up stack)
    private static readonly string[] NavLabels =
    {
        "✕  QUIT GAME",
        "↻  RESTART LEVEL",
        "🏟️  GORE TEST ARENA",
        "⌨  CONTROLS",
        "⚙  SETTINGS",
        "▶  RESUME"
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
    private readonly float[] _navHoverBlend = new float[6];
    private int _lastHoveredNavIndex = -1;
    private float _menuFadeIn = 0f;
    private float _sidebarSlideT = 0f;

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

        _isPaused = false;
        _currentView = PauseView.Main;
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

        if (Instance == this)
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            AudioListener.pause = false;
            Instance = null;
        }

        DestroyGeneratedTextures();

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
            _sidebarSlideT = !_capturingBackdrop
                ? Mathf.MoveTowards(_sidebarSlideT, 1f, udt / 0.28f)
                : 0f;

            for (int i = 0; i < _navHoverBlend.Length; i++)
            {
                bool activeViewHighlight =
                    (i == 4 && _currentView == PauseView.Settings) ||
                    (i == 3 && _currentView == PauseView.Controls);
                float target = (_lastHoveredNavIndex == i || activeViewHighlight) ? 1f : 0f;
                _navHoverBlend[i] = Mathf.MoveTowards(_navHoverBlend[i], target, udt * 10f);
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
                else
                {
                    ResumeGame();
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
            ResumeGame();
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
            _currentView = _pendingView;
            PlayClickSound(isBack: _pendingView == PauseView.Main);
        }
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
        }
    }

    public void PauseGame()
    {
        if (_isPaused) return;
        if (Player1.Instance != null && Player1.Instance.IsDead) return;

        CacheSceneReferences();

        _savedTimeScale = Time.timeScale > 0.0001f ? Time.timeScale : 1f;
        _savedFixedDeltaTime = Time.fixedDeltaTime > 0.0001f ? Time.fixedDeltaTime : 0.02f;

        _isPaused = true;
        _currentView = PauseView.Main;
        _menuFadeIn = 0f;
        _sidebarSlideT = 0f;
        ClearPendingActions();
        ResetHoverState();

        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        PlayClickSound(isBack: false);

        StopBlurCapture();
        DestroyBlurredBackdrop();
        _blurCoroutine = StartCoroutine(CaptureAndBlurBackdropRoutine());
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

        _isPaused = false;
        _currentView = PauseView.Main;
        _sidebarSlideT = 0f;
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
        _isPaused = false;
        _currentView = PauseView.Main;
        _sidebarSlideT = 0f;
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

        _isPaused = false;
        _currentView = PauseView.Main;
        _sidebarSlideT = 0f;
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

                // 1. Rich true-color blur + GTA 6 chromatic RGB-split & scanline glitch on right-side background
                const int lw = 320;
                const int lh = 180;
                Color32[] lightPixels = DownsamplePixels(rawPixels, rw, rh, lw, lh);
                Color32[] lightScratch = new Color32[lightPixels.Length];
                ApplyFastBoxBlur(lightPixels, lightScratch, lw, lh, radius: 3, passes: 2);
                ApplyGta6ChromaticGlitch(lightPixels, lw, lh);

                Texture2D lightTex = new Texture2D(lw, lh, TextureFormat.RGBA32, false, false);
                lightTex.hideFlags = HideFlags.HideAndDontSave;
                lightTex.filterMode = FilterMode.Bilinear;
                lightTex.wrapMode = TextureWrapMode.Clamp;
                lightTex.SetPixels32(lightPixels);
                lightTex.Apply(false, false);
                _lightBlurBackdropTex = lightTex;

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
                        c.r = (byte)(c.r * 0.72f);
                        c.g = (byte)(c.g * 0.72f);
                        c.b = (byte)(c.b * 0.76f);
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
            _sidebarSlideT = 0f;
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

    private static void ApplyGta6ChromaticGlitch(Color32[] pixels, int width, int height)
    {
        if (pixels == null || pixels.Length == 0 || width <= 8 || height <= 8) return;

        Color32[] src = new Color32[pixels.Length];
        Array.Copy(pixels, src, pixels.Length);

        for (int y = 0; y < height; y++)
        {
            int row = y * width;
            int rowUp = Mathf.Min(height - 1, y + 1) * width;
            int rowDown = Mathf.Max(0, y - 1) * width;

            for (int x = 0; x < width; x++)
            {
                int rx = Mathf.Clamp(x - 5, 0, width - 1);
                int bpx = Mathf.Clamp(x + 5, 0, width - 1);

                float r = src[rowUp + rx].r / 255f;
                float g = src[row + x].g / 255f;
                float b = src[rowDown + bpx].b / 255f;

                // Moody deep contrast & saturation grade (pure color-only chromatic look, intact geometry)
                r = Mathf.Clamp01((r - 0.5f) * 1.16f + 0.5f);
                g = Mathf.Clamp01((g - 0.5f) * 1.16f + 0.5f);
                b = Mathf.Clamp01((b - 0.5f) * 1.16f + 0.5f);

                float lum = r * 0.299f + g * 0.587f + b * 0.114f;
                const float sat = 1.24f;
                const float exp = 0.78f;
                r = Mathf.Clamp01((lum + (r - lum) * sat) * exp);
                g = Mathf.Clamp01((lum + (g - lum) * sat) * exp);
                b = Mathf.Clamp01((lum + (b - lum) * sat) * exp);

                pixels[row + x] = new Color32(
                    (byte)Mathf.RoundToInt(r * 255f),
                    (byte)Mathf.RoundToInt(g * 255f),
                    (byte)Mathf.RoundToInt(b * 255f),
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
        }
        else if (_fpsCamera != null)
        {
            _fpsCamera.SetFieldOfView(75f);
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

        // 1. Color-only chromatic blur on right side + deep frosted blur wiping cleanly with sliding left platform
        float sidebarWidth = GetSidebarWidth();
        float slideT = Mathf.Clamp01(_sidebarSlideT);
        float easedSlide = 1f - Mathf.Pow(1f - slideT, 3f);
        float platformX = Mathf.Lerp(-sidebarWidth, 0f, easedSlide);
        float visibleSidebarW = Mathf.Clamp(platformX + sidebarWidth, 0f, sidebarWidth);

        GUI.color = Color.white;
        if (_lightBlurBackdropTex != null)
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _lightBlurBackdropTex, ScaleMode.StretchToFill);
            if (_heavyBlurSidebarTex != null && visibleSidebarW > 0.5f)
            {
                GUI.DrawTextureWithTexCoords(
                    new Rect(0f, 0f, visibleSidebarW, Screen.height),
                    _heavyBlurSidebarTex,
                    new Rect(0f, 0f, visibleSidebarW / Mathf.Max(1f, Screen.width), 1f));
            }
        }
        else
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _fallbackBackdropTex);
        }

        // 2. Distinct, sharply separated dark frosted left platform sliding in from left edge (GTA 6 style)
        GUI.DrawTexture(new Rect(platformX, 0f, sidebarWidth, Screen.height), _leftPlatformFillTex, ScaleMode.StretchToFill);

        // 3. Minimal top-left header inside sliding left platform (clean custom transparent logo only)
        float headerX = platformX + 28f;
        float headerY = 34f;
        float navStartY;
        if (_logoTex != null)
        {
            float aspect = _logoTex.width / (float)Mathf.Max(1, _logoTex.height);
            float logoW = Mathf.Min(sidebarWidth - 68f, 215f);
            float logoH = logoW / Mathf.Max(0.25f, aspect);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(headerX, headerY, logoW, logoH), _logoTex, ScaleMode.ScaleToFit, true);
            navStartY = headerY + logoH + 34f;
        }
        else
        {
            GUI.Label(new Rect(headerX - 1f, headerY, sidebarWidth - 32f, 40f), "OVERQUALIFIED", _titleStyle);
            navStartY = headerY + 72f;
        }

        // 4. Left-aligned, top-down navigation items sliding with left platform
        DrawNavigation(platformX, sidebarWidth, navStartY);

        // 5. Right-side detail panel when SETTINGS or CONTROLS is open
        if (_currentView != PauseView.Main)
        {
            float panelX = sidebarWidth + 32f;
            float availW = Screen.width - panelX - 36f;
            float panelW = Mathf.Clamp(availW, 400f, 690f);
            float panelH = Mathf.Min(Screen.height - 96f, 640f);
            float panelY = (Screen.height - panelH) * 0.5f - 8f;
            Rect panelRect = new Rect(panelX, Mathf.Max(28f, panelY), panelW, panelH);

            DrawRightFrostedPanel(panelRect);
        }

        GUI.backgroundColor = prevBg;
        GUI.color = prevColor;
    }

    private void DrawNavigation(float platformX, float sidebarWidth, float startY)
    {
        const float itemHeight = 44f;
        const float itemSpacing = 6f;
        const float railPaddingLeft = 18f;
        float itemWidth = sidebarWidth - (railPaddingLeft * 2f);

        Vector2 mouseGuiPos = Event.current.mousePosition;
        int hoveredNow = -1;

        // Top-down directly below logo: RESUME (5) -> SETTINGS (4) -> CONTROLS (3) -> GORE TEST ARENA (2) -> RESTART LEVEL (1) -> QUIT GAME (0)
        for (int displayRow = 0; displayRow < NavLabels.Length; displayRow++)
        {
            int i = (NavLabels.Length - 1) - displayRow;
            float y = startY + (displayRow * (itemHeight + itemSpacing));
            Rect itemRect = new Rect(platformX + railPaddingLeft, y, itemWidth, itemHeight);

            bool isHover = itemRect.Contains(mouseGuiPos);
            if (isHover)
            {
                hoveredNow = i;
            }

            float blend = _navHoverBlend[i];
            bool isQuit = (i == 0);

            if (Event.current.type == EventType.Repaint)
            {
                if (blend > 0.01f)
                {
                    GUI.color = new Color(1f, 1f, 1f, blend);
                    GUI.DrawTexture(itemRect, isQuit ? _navQuitBarTex : _navHoverBarTex, ScaleMode.StretchToFill);
                }

                Color idleCol = new Color(0.84f, 0.87f, 0.92f, 0.90f);
                Color activeTextCol = isQuit ? Color.white : new Color(0.07f, 0.08f, 0.11f, 1f);
                Color labelCol = Color.Lerp(idleCol, activeTextCol, blend);
                float slideX = 14f + (4f * blend);

                _navLabelStyle.normal.textColor = labelCol;
                GUI.color = Color.white;
                string navText = (i == 2 && GoreTestArenaController.IsPlayerInArena)
                    ? "🔙  EXIT GORE ARENA"
                    : NavLabels[i];
                GUI.Label(
                    new Rect(itemRect.x + slideX, itemRect.y, itemRect.width - slideX, itemRect.height),
                    navText,
                    _navLabelStyle);
            }

            if (GUI.Button(itemRect, GUIContent.none, GUIStyle.none))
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
                }
                _lastHoveredNavIndex = hoveredNow;
            }
        }
    }

    private void HandleNavClick(int navIndex)
    {
        switch (navIndex)
        {
            case 5: // RESUME
                _pendingResume = true;
                break;
            case 4: // SETTINGS
                _pendingView = (_currentView == PauseView.Settings) ? PauseView.Main : PauseView.Settings;
                _hasPendingView = true;
                break;
            case 3: // CONTROLS
                _pendingView = (_currentView == PauseView.Controls) ? PauseView.Main : PauseView.Controls;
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

    private void DrawRightFrostedPanel(Rect panelRect)
    {
        GUI.color = Color.white;
        GUI.DrawTexture(panelRect, _glassCardTex);
        // Subtle 1px frosted border all around + top accent line
        GUI.DrawTexture(new Rect(panelRect.x, panelRect.y, panelRect.width, 1f), _platformBorderTex);
        GUI.DrawTexture(new Rect(panelRect.x, panelRect.yMax - 1f, panelRect.width, 1f), _platformBorderTex);
        GUI.DrawTexture(new Rect(panelRect.x, panelRect.y, 1f, panelRect.height), _platformBorderTex);
        GUI.DrawTexture(new Rect(panelRect.xMax - 1f, panelRect.y, 1f, panelRect.height), _platformBorderTex);
        GUI.DrawTexture(new Rect(panelRect.x, panelRect.y, panelRect.width, 2f), _viceHorizTex, ScaleMode.StretchToFill);

        GUILayout.BeginArea(new Rect(panelRect.x + 24f, panelRect.y + 18f, panelRect.width - 48f, panelRect.height - 34f));

        string headerTitle = _currentView == PauseView.Settings ? "SETTINGS" : "CONTROLS";
        GUILayout.Label(headerTitle, _panelHeaderStyle);
        GUILayout.Space(8f);

        if (_currentView == PauseView.Settings)
        {
            DrawSettingsView();
        }
        else
        {
            DrawControlsView();
        }

        GUILayout.EndArea();
    }

    private void DrawSettingsView()
    {
        _settingsScroll = GUILayout.BeginScrollView(_settingsScroll, GUILayout.ExpandHeight(true));

        // 1. MOUSE & CAMERA
        DrawSectionHeader("MOUSE & CAMERA");
        GUILayout.BeginVertical(_settingsGroupStyle);
        {
            bool hasCam = _fpsCamera != null;
            GUI.enabled = hasCam;

            float sens = hasCam ? _fpsCamera.fareHassasiyeti : 126f;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Mouse Sensitivity", _labelStyle, GUILayout.Width(190f));
            if (GUILayout.Button("-5", _smallBtnStyle, GUILayout.Width(36f), GUILayout.Height(22f)))
            {
                sens = Mathf.Clamp(sens - 5f, 15f, 300f);
                _fpsCamera.fareHassasiyeti = sens;
                _settingsDirty = true;
            }
            float newSens = GUILayout.HorizontalSlider(sens, 15f, 300f);
            if (GUILayout.Button("+5", _smallBtnStyle, GUILayout.Width(36f), GUILayout.Height(22f)))
            {
                newSens = Mathf.Clamp(newSens + 5f, 15f, 300f);
            }
            GUILayout.Label($"{newSens:F0}", _valueLabelStyle, GUILayout.Width(54f));
            GUILayout.EndHorizontal();
            if (hasCam && Mathf.Abs(newSens - sens) > 0.05f)
            {
                _fpsCamera.fareHassasiyeti = newSens;
                _settingsDirty = true;
            }

            GUILayout.Space(4f);
            bool invY = hasCam && _fpsCamera.fareTersY;
            bool newInvY = GUILayout.Toggle(invY, "  Invert Y-Axis", _toggleStyle, GUILayout.Height(24f));
            if (hasCam && newInvY != invY)
            {
                _fpsCamera.fareTersY = newInvY;
                _settingsDirty = true;
            }

            GUILayout.Space(4f);
            float fov = _cameraShake != null ? _cameraShake.baseFOV : (hasCam ? _fpsCamera.fieldOfView : 75f);
            GUI.enabled = hasCam || _cameraShake != null;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Field of View (FOV)", _labelStyle, GUILayout.Width(190f));
            float newFov = GUILayout.HorizontalSlider(fov, 55f, 105f);
            GUILayout.Label($"{newFov:F0}°", _valueLabelStyle, GUILayout.Width(54f));
            GUILayout.EndHorizontal();
            if (Mathf.Abs(newFov - fov) > 0.05f)
            {
                if (_cameraShake != null) _cameraShake.SetBaseFOV(newFov);
                else if (_fpsCamera != null) _fpsCamera.SetFieldOfView(newFov);
                _settingsDirty = true;
            }

            GUILayout.Space(4f);
            bool hasShake = _cameraShake != null;
            GUI.enabled = hasShake;
            bool reloadShakeOn = hasShake && _cameraShake.enableReloadCameraShake;
            bool newReloadShakeOn = GUILayout.Toggle(reloadShakeOn, "  Reload Camera Shake", _toggleStyle, GUILayout.Height(24f));
            if (hasShake && newReloadShakeOn != reloadShakeOn)
            {
                _cameraShake.enableReloadCameraShake = newReloadShakeOn;
                _settingsDirty = true;
            }

            GUI.enabled = hasShake && newReloadShakeOn;
            float shakeInt = hasShake ? _cameraShake.reloadShakeIntensity : 1.0f;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Shake Intensity", _labelStyle, GUILayout.Width(190f));
            float newShakeInt = GUILayout.HorizontalSlider(shakeInt, 0f, 2.0f);
            GUILayout.Label($"{newShakeInt:F2}x", _valueLabelStyle, GUILayout.Width(54f));
            GUILayout.EndHorizontal();
            if (hasShake && Mathf.Abs(newShakeInt - shakeInt) > 0.005f)
            {
                _cameraShake.reloadShakeIntensity = newShakeInt;
                _settingsDirty = true;
            }

            GUI.enabled = true;
        }
        GUILayout.EndVertical();

        GUILayout.Space(10f);

        // 2. AUDIO
        DrawSectionHeader("AUDIO");
        GUILayout.BeginVertical(_settingsGroupStyle);
        {
            float masterVol = AudioListener.volume;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Master Volume", _labelStyle, GUILayout.Width(190f));
            float newMasterVol = GUILayout.HorizontalSlider(masterVol, 0f, 1f);
            GUILayout.Label($"{Mathf.RoundToInt(newMasterVol * 100f)}%", _valueLabelStyle, GUILayout.Width(54f));
            GUILayout.EndHorizontal();
            if (Mathf.Abs(newMasterVol - masterVol) > 0.004f)
            {
                AudioListener.volume = newMasterVol;
                _settings.masterVolume = newMasterVol;
                _settingsDirty = true;
            }

            GUILayout.Space(4f);
            bool hasCombatAudio = _combatFeedback != null;
            GUI.enabled = hasCombatAudio;
            float hitVol = hasCombatAudio ? _combatFeedback.hitmarkerVolume : _settings.hitmarkerVolume;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Hitmarker Volume", _labelStyle, GUILayout.Width(190f));
            float newHitVol = GUILayout.HorizontalSlider(hitVol, 0f, 1f);
            GUILayout.Label($"{Mathf.RoundToInt(newHitVol * 100f)}%", _valueLabelStyle, GUILayout.Width(54f));
            GUILayout.EndHorizontal();
            if (hasCombatAudio && Mathf.Abs(newHitVol - hitVol) > 0.004f)
            {
                _combatFeedback.hitmarkerVolume = newHitVol;
                _settings.hitmarkerVolume = newHitVol;
                _settingsDirty = true;
            }
            GUI.enabled = true;
        }
        GUILayout.EndVertical();

        GUILayout.Space(10f);

        // 3. DISPLAY & PERFORMANCE
        DrawSectionHeader("DISPLAY & PERFORMANCE");
        GUILayout.BeginVertical(_settingsGroupStyle);
        {
            bool fs = Screen.fullScreen;
            bool newFs = GUILayout.Toggle(fs, "  Fullscreen", _toggleStyle, GUILayout.Height(24f));
            if (newFs != fs)
            {
                Screen.fullScreen = newFs;
                PlayClickSound(isBack: false);
            }

            bool vsync = QualitySettings.vSyncCount > 0;
            bool newVsync = GUILayout.Toggle(vsync, "  Vertical Sync (VSync)", _toggleStyle, GUILayout.Height(24f));
            if (newVsync != vsync)
            {
                QualitySettings.vSyncCount = newVsync ? 1 : 0;
                _settings.vsyncEnabled = newVsync;
                _settingsDirty = true;
                PlayClickSound(isBack: false);
            }

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Frame Rate Limit", _labelStyle, GUILayout.Width(190f));
            int fpsIdx = Mathf.Clamp(_settings.targetFpsIndex, 0, TargetFpsLabels.Length - 1);
            if (GUILayout.Button(TargetFpsLabels[fpsIdx], _smallBtnStyle, GUILayout.Width(130f), GUILayout.Height(24f)))
            {
                fpsIdx = (fpsIdx + 1) % TargetFpsValues.Length;
                _settings.targetFpsIndex = fpsIdx;
                Application.targetFrameRate = TargetFpsValues[fpsIdx];
                _settingsDirty = true;
                PlayClickSound(isBack: false);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            string[] qualityNames = QualitySettings.names;
            if (qualityNames != null && qualityNames.Length > 0)
            {
                int qIdx = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, qualityNames.Length - 1);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Graphics Quality", _labelStyle, GUILayout.Width(190f));
                if (GUILayout.Button("<", _smallBtnStyle, GUILayout.Width(30f), GUILayout.Height(24f)))
                {
                    int next = (qIdx - 1 + qualityNames.Length) % qualityNames.Length;
                    QualitySettings.SetQualityLevel(next, true);
                    PlayClickSound(isBack: false);
                }
                GUILayout.Label(qualityNames[qIdx], _valueLabelStyle, GUILayout.Width(115f));
                if (GUILayout.Button(">", _smallBtnStyle, GUILayout.Width(30f), GUILayout.Height(24f)))
                {
                    int next = (qIdx + 1) % qualityNames.Length;
                    QualitySettings.SetQualityLevel(next, true);
                    PlayClickSound(isBack: false);
                }
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6f);
            bool wmbOn = WeaponMotionBlurSettings.Enabled;
            bool newWmbOn = GUILayout.Toggle(wmbOn, "  Weapon Motion Blur (CoD MW)", _toggleStyle, GUILayout.Height(24f));
            if (newWmbOn != wmbOn)
            {
                WeaponMotionBlurSettings.Enabled = newWmbOn;
                _settingsDirty = true;
                PlayClickSound(isBack: false);
            }

            GUI.enabled = newWmbOn;
            float wmbInt = WeaponMotionBlurSettings.Intensity;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Weapon Blur Intensity", _labelStyle, GUILayout.Width(190f));
            float newWmbInt = GUILayout.HorizontalSlider(wmbInt, 0f, 2.0f);
            GUILayout.Label($"{Mathf.RoundToInt(newWmbInt * 100f)}%", _valueLabelStyle, GUILayout.Width(54f));
            GUILayout.EndHorizontal();
            if (Mathf.Abs(newWmbInt - wmbInt) > 0.004f)
            {
                WeaponMotionBlurSettings.Intensity = newWmbInt;
                _settingsDirty = true;
            }
            GUI.enabled = true;
        }
        GUILayout.EndVertical();

        GUILayout.Space(10f);

        // 4. HUD & INTERFACE
        DrawSectionHeader("HUD & INTERFACE");
        GUILayout.BeginVertical(_settingsGroupStyle);
        {
            bool hasCross = _crosshair != null;
            GUI.enabled = hasCross;
            bool crossOn = hasCross ? _crosshair.enableCrosshair : true;
            bool newCrossOn = GUILayout.Toggle(crossOn, "  Dynamic Crosshair", _toggleStyle, GUILayout.Height(24f));
            if (hasCross && newCrossOn != crossOn)
            {
                _crosshair.enableCrosshair = newCrossOn;
                _settingsDirty = true;
            }
            GUI.enabled = true;

            bool hintOn = _tuningManager != null ? _tuningManager.showCornerHotkeyHint : _settings.showDevHintBar;
            bool newHintOn = GUILayout.Toggle(hintOn, "  Show Developer Shortcut Bar [F4–F11]", _toggleStyle, GUILayout.Height(24f));
            if (newHintOn != hintOn)
            {
                _settings.showDevHintBar = newHintOn;
                if (_tuningManager != null) _tuningManager.showCornerHotkeyHint = newHintOn;
                _settingsDirty = true;
            }
        }
        GUILayout.EndVertical();

        GUILayout.EndScrollView();

        GUILayout.Space(12f);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("SAVE & APPLY", _footerPrimaryStyle, GUILayout.Height(38f)))
        {
            _pendingSaveAndBack = true;
        }
        GUILayout.Space(8f);
        if (GUILayout.Button("RESET DEFAULTS", _footerBtnStyle, GUILayout.Height(38f), GUILayout.Width(155f)))
        {
            _pendingResetDefaults = true;
        }
        GUILayout.Space(8f);
        if (GUILayout.Button("CLOSE", _footerBtnStyle, GUILayout.Height(38f), GUILayout.Width(100f)))
        {
            _pendingView = PauseView.Main;
            _hasPendingView = true;
        }
        GUILayout.EndHorizontal();
    }

    private void DrawControlsView()
    {
        _controlsScroll = GUILayout.BeginScrollView(_controlsScroll, GUILayout.ExpandHeight(true));

        DrawSectionHeader("MOVEMENT & PARKOUR");
        DrawKeyRow("W  A  S  D", "Move");
        DrawKeyRow("LEFT SHIFT", "Sprint");
        DrawKeyRow("SHIFT + C", "Slide (While Sprinting)");
        DrawKeyRow("SPACE", "Jump");
        DrawKeyRow("Q", "Slow-Motion (Bullet Time)");

        GUILayout.Space(10f);
        DrawSectionHeader("COMBAT & WEAPONS");
        DrawKeyRow("LEFT CLICK", "Fire (Left Gun in Dual / Main in Single)");
        DrawKeyRow("RIGHT CLICK", "Fire Right Gun (Dual Wield Mode)");
        DrawKeyRow("F  /  V", "Kick (Enemies, Doors & Physics Props)");
        DrawKeyRow("R", "Reload Magazine / Shells");
        DrawKeyRow("1  /  2  /  3", "Select Right-Hand Weapon");
        DrawKeyRow("TAB (HOLD)", "Left-Hand Radial Wheel (Dual Wield)");
        DrawKeyRow("TAB (TAP)", "Drop Left Weapon -> 2-Handed Mode");
        DrawKeyRow("X", "Quick Toggle Dual Wield Mode");

        GUILayout.Space(10f);
        DrawSectionHeader("SYSTEM");
        DrawKeyRow("ESC", "Pause Menu");
        DrawKeyRow("F4 – F11", "Developer Tuning & Test Panels");

        GUILayout.EndScrollView();

        GUILayout.Space(12f);
        if (GUILayout.Button("CLOSE  [ESC]", _footerPrimaryStyle, GUILayout.Height(38f)))
        {
            _pendingView = PauseView.Main;
            _hasPendingView = true;
        }
    }

    private void DrawSectionHeader(string title)
    {
        GUILayout.BeginHorizontal();
        Rect r = GUILayoutUtility.GetRect(0f, 24f, GUILayout.ExpandWidth(true));
        if (Event.current.type == EventType.Repaint)
        {
            GUI.DrawTexture(r, _glassSectionTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), _viceHorizTex, ScaleMode.StretchToFill);
        }
        GUI.Label(new Rect(r.x + 10f, r.y + 2f, r.width - 18f, r.height - 4f), title, _sectionTitleStyle);
        GUILayout.EndHorizontal();
        GUILayout.Space(4f);
    }

    private void DrawKeyRow(string keyCombo, string actionText)
    {
        GUILayout.BeginHorizontal(GUILayout.Height(28f));
        GUILayout.Label(keyCombo, _keyBadgeStyle, GUILayout.Width(145f), GUILayout.Height(24f));
        GUILayout.Space(12f);
        GUILayout.Label(actionText, _labelStyle, GUILayout.Height(24f));
        GUILayout.EndHorizontal();
    }

    private void EnsureGuiResources()
    {
        if (!_logoLoadAttempted)
        {
            _logoLoadAttempted = true;
            _logoTex = Resources.Load<Texture2D>("UI/OverqualifiedLogo");
        }

        if (_whiteTex == null)
        {
            _whiteTex = MakeSolidTex(Color.white);
            _fallbackBackdropTex = MakeSolidTex(new Color(0.04f, 0.04f, 0.08f, 0.88f));
            _leftPlatformFillTex = MakeSolidTex(new Color(0.07f, 0.08f, 0.12f, 0.62f));
            _platformBorderTex = MakeSolidTex(new Color(1.0f, 1.0f, 1.0f, 0.14f));
            _glassCardTex = MakeSolidTex(new Color(0.07f, 0.08f, 0.12f, 0.68f));
            _glassSectionTex = MakeSolidTex(new Color(0.11f, 0.12f, 0.19f, 0.58f));
            _settingsGroupBgTex = MakeSolidTex(new Color(0.05f, 0.06f, 0.10f, 0.44f));
            _btnNormalTex = MakeSolidTex(new Color(0.14f, 0.16f, 0.24f, 0.94f));
            _btnHoverTex = MakeSolidTex(new Color(0.24f, 0.26f, 0.38f, 0.98f));
            _btnPrimaryTex = MakeSolidTex(new Color(0.82f, 0.14f, 0.16f, 0.96f));
            _btnPrimaryHoverTex = MakeSolidTex(new Color(0.95f, 0.20f, 0.22f, 1.0f));
            _dividerTex = MakeSolidTex(new Color(0.28f, 0.32f, 0.44f, 0.65f));

            _navHoverBarTex = MakeHorizontalGradientTex(
                new Color(0.96f, 0.97f, 0.99f, 0.96f),
                new Color(0.86f, 0.88f, 0.92f, 0.72f),
                new Color(0.76f, 0.78f, 0.84f, 0.30f));

            _navQuitBarTex = MakeHorizontalGradientTex(
                new Color(0.96f, 0.26f, 0.34f, 0.94f),
                new Color(0.86f, 0.22f, 0.30f, 0.68f),
                new Color(0.72f, 0.16f, 0.24f, 0.28f));

            Color logoCrimson = new Color(0.92f, 0.14f, 0.14f, 0.95f);
            Color crimsonSoft = new Color(0.92f, 0.14f, 0.14f, 0.35f);
            Color crimsonClear = new Color(0.92f, 0.14f, 0.14f, 0.0f);
            _viceHorizTex = MakeHorizontalViceTex(logoCrimson, crimsonSoft, crimsonClear);
        }

        if (_titleStyle == null)
        {
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            _titleStyle.normal.textColor = new Color(0.97f, 0.98f, 1.00f, 1f);

            _navLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            _navLabelStyle.normal.textColor = Color.white;

            _panelHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _panelHeaderStyle.normal.textColor = new Color(0.97f, 0.98f, 1.00f, 1f);

            _sectionTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _sectionTitleStyle.normal.textColor = new Color(0.38f, 0.92f, 1.00f, 1f);

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };
            _labelStyle.normal.textColor = new Color(0.90f, 0.93f, 0.98f, 1f);

            _valueLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            _valueLabelStyle.normal.textColor = new Color(1.00f, 0.72f, 0.34f, 1f);

            _keyBadgeStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _keyBadgeStyle.normal.background = _btnNormalTex;
            _keyBadgeStyle.normal.textColor = new Color(0.32f, 0.94f, 1.00f, 1f);

            _smallBtnStyle = BuildButtonStyle(_btnNormalTex, _btnHoverTex, 12, FontStyle.Bold);
            _footerBtnStyle = BuildButtonStyle(_btnNormalTex, _btnHoverTex, 13, FontStyle.Bold);
            _footerPrimaryStyle = BuildButtonStyle(_btnPrimaryTex, _btnPrimaryHoverTex, 14, FontStyle.Bold);

            _toggleStyle = new GUIStyle(GUI.skin.toggle)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft
            };
            _toggleStyle.normal.textColor = new Color(0.90f, 0.93f, 0.98f, 1f);
            _toggleStyle.onNormal.textColor = new Color(0.35f, 0.94f, 1.00f, 1f);
            _toggleStyle.hover.textColor = Color.white;
            _toggleStyle.onHover.textColor = new Color(0.65f, 0.97f, 1.00f, 1f);

            _settingsGroupStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(10, 10, 8, 8)
            };
            _settingsGroupStyle.normal.background = _settingsGroupBgTex;
        }
    }

    private static GUIStyle BuildButtonStyle(Texture2D normalTex, Texture2D hoverTex, int fontSize, FontStyle fontStyle)
    {
        GUIStyle st = new GUIStyle(GUI.skin.button)
        {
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

    private void DestroyGeneratedTextures()
    {
        DestroyTex(ref _whiteTex);
        DestroyTex(ref _fallbackBackdropTex);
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
