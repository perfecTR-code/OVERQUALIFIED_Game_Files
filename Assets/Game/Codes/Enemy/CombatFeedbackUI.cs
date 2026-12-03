using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Savaş Vuruş Hissi (Hitmarker, Headshot/Kill Sesi, Stil Öldürme Bildirimi)
/// ve Ölüm / Hızlı Yeniden Başlatma [R] Arayüzü.
/// </summary>
[DisallowMultipleComponent]
public class CombatFeedbackUI : MonoBehaviour
{
    public static CombatFeedbackUI Instance { get; private set; }

    [Header("=== VURUŞ HİSSİ SESLERİ ===")]
    [Range(0f, 1f)]
    public float hitmarkerVolume = 0.55f;

    [Tooltip("Düşük gerçek zamanlı vuruş sesi için isteğe bağlı özel klipler")]
    public AudioClip customHitClip;
    public AudioClip customHeadshotClip;
    public AudioClip customKillClip;

    private AudioSource _audioSource;
    private AudioClip _procHitClip;
    private AudioClip _procHeadshotClip;
    private AudioClip _procKillClip;

    public AudioClip ProceduralHitClip => _procHitClip;
    public AudioClip ProceduralHeadshotClip => _procHeadshotClip;
    public AudioClip ProceduralKillClip => _procKillClip;

    private float _hitmarkerTimer = 0f;
    private float _hitmarkerMaxDuration = 0.14f;
    private bool _hitmarkerCrit = false;
    private bool _hitmarkerKill = false;

    private string _styleToast = "";
    private Color _styleToastColor = Color.white;
    private float _styleToastTimer = 0f;

    private bool _deathCursorUnlocked = false;

    private GUIStyle _toastStyle;
    private GUIStyle _deathTitleStyle;
    private GUIStyle _deathSubStyle;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        SetupAudio();
    }

    private void SetupAudio()
    {
        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.spatialBlend = 0f;
        _audioSource.playOnAwake = false;
        _audioSource.priority = 8;
        _audioSource.pitch = 1f;

        _procHitClip = BuildClickClip(920f, 520f, 0.045f, 0.35f, "_ProcHit");
        _procHeadshotClip = BuildClickClip(1850f, 1180f, 0.075f, 0.45f, "_ProcHeadshot");
        _procKillClip = BuildClickClip(640f, 220f, 0.11f, 0.48f, "_ProcKill");
    }

    private static AudioClip BuildClickClip(float startFreq, float endFreq, float duration, float amp, string clipName)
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
            float overtone = Mathf.Sin(phase * 2.15f) * 0.35f;
            samples[i] = (Mathf.Sin(phase) + overtone) * env * amp;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        if (_procHitClip != null) Destroy(_procHitClip);
        if (_procHeadshotClip != null) Destroy(_procHeadshotClip);
        if (_procKillClip != null) Destroy(_procKillClip);
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        float udt = Time.unscaledDeltaTime;

        if (_hitmarkerTimer > 0f)
        {
            _hitmarkerTimer = Mathf.Max(0f, _hitmarkerTimer - udt);
        }

        if (_styleToastTimer > 0f)
        {
            _styleToastTimer = Mathf.Max(0f, _styleToastTimer - udt);
        }

        if (Player1.Instance != null && Player1.Instance.IsDead)
        {
            if (!_deathCursorUnlocked)
            {
                _deathCursorUnlocked = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartCurrentScene();
            }
        }
        else
        {
            _deathCursorUnlocked = false;
        }
    }

    public void NotifyHit(bool isHeadshot, bool killed, bool closeRangeHealTriggered = false, int weaponId = 0)
    {
        _hitmarkerCrit = isHeadshot || killed || weaponId == PlayerKickController.KickWeaponId || weaponId == PlayerKickController.KickHazardWeaponId;
        _hitmarkerKill = killed;
        _hitmarkerMaxDuration = killed ? 0.26f : (isHeadshot ? 0.19f : 0.13f);
        _hitmarkerTimer = _hitmarkerMaxDuration;

        if (_audioSource != null && hitmarkerVolume > 0.001f)
        {
            _audioSource.pitch = 1f;
            if (isHeadshot)
            {
                AudioClip hc = customHeadshotClip != null ? customHeadshotClip : _procHeadshotClip;
                if (hc != null) _audioSource.PlayOneShot(hc, hitmarkerVolume);
            }
            if (killed)
            {
                AudioClip kc = customKillClip != null ? customKillClip : _procKillClip;
                if (kc != null) _audioSource.PlayOneShot(kc, hitmarkerVolume * (isHeadshot ? 0.8f : 1f));
            }
            else if (!isHeadshot)
            {
                AudioClip c = customHitClip != null ? customHitClip : _procHitClip;
                if (c != null) _audioSource.PlayOneShot(c, hitmarkerVolume * 0.85f);
            }
        }

        if (killed)
        {
            TriggerStyleKillToast(isHeadshot, closeRangeHealTriggered, weaponId);
        }
    }

    private void TriggerStyleKillToast(bool isHeadshot, bool closeHeal, int weaponId = 0)
    {
        bool sliding = PlayerSlideController.IsSlidingActive;
        bool wallRunning = PlayerWallRunController.IsWallRunningActive;
        bool slowMo = SlowMotionController.IsActive;
        bool airborne;
        if (PlayerSlideController.Instance != null)
        {
            airborne = !PlayerSlideController.Instance.CheckGrounded();
        }
        else
        {
            KarakterKontroluDuzeltilmis ctrl = Player1.Instance != null
                ? Player1.Instance.GetComponent<KarakterKontroluDuzeltilmis>()
                : null;
            airborne = ctrl != null && !ctrl.IsGrounded;
        }

        string label;
        Color col;

        if (weaponId == PlayerKickController.KickHazardWeaponId)
        {
            label = "📦 FIZIK TEKME KILL";
            col = new Color(1f, 0.62f, 0.18f, 1f);
        }
        else if (weaponId == PlayerKickController.KickWeaponId)
        {
            label = wallRunning
                ? "⚡ WALL-RUN TEKME KILL"
                : (sliding ? "💨 KAYMA TEKME KILL" : (airborne ? "🦅 HAVADA TEKME KILL" : "🥾 TEKME KILL"));
            col = new Color(1f, 0.50f, 0.15f, 1f);
        }
        else if (wallRunning && isHeadshot)
        {
            label = "⚡ WALL-RUN HEADSHOT";
            col = new Color(0.35f, 0.96f, 1f, 1f);
        }
        else if (wallRunning)
        {
            label = "🏃 WALL-RUN VURUŞU";
            col = new Color(0.45f, 0.92f, 1f, 1f);
        }
        else if (sliding && isHeadshot)
        {
            label = "⚡ KAYMA HEADSHOT";
            col = new Color(1f, 0.84f, 0.25f, 1f);
        }
        else if (sliding)
        {
            label = "💨 KAYMA VURUŞU";
            col = new Color(0.45f, 0.92f, 1f, 1f);
        }
        else if (slowMo && isHeadshot)
        {
            label = "⏱️ BULLET-TIME HEADSHOT";
            col = new Color(0.35f, 0.88f, 1f, 1f);
        }
        else if (airborne && isHeadshot)
        {
            label = "🦅 HAVADA HEADSHOT";
            col = new Color(1f, 0.72f, 0.22f, 1f);
        }
        else if (airborne)
        {
            label = "🦅 HAVADA VURUŞ";
            col = new Color(0.95f, 0.76f, 0.35f, 1f);
        }
        else if (slowMo)
        {
            label = "⏱️ SLOW-MO KILL";
            col = new Color(0.40f, 0.85f, 1f, 1f);
        }
        else if (isHeadshot)
        {
            label = "🎯 HEADSHOT";
            col = new Color(1f, 0.36f, 0.28f, 1f);
        }
        else
        {
            label = "✓ ETKİSİZ";
            col = new Color(0.95f, 0.95f, 0.95f, 1f);
        }

        if (closeHeal)
        {
            label += "  [+CAN]";
        }

        _styleToast = label;
        _styleToastColor = col;
        _styleToastTimer = 1.35f;
    }

    public void RestartCurrentScene()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        EnemyCombatManager.Instance?.ClearAllEnemies();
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

    private void OnGUI()
    {
        DrawHitmarker();
        DrawStyleToast();
        DrawDeathOverlay();
    }

    private void DrawHitmarker()
    {
        if (Event.current.type != EventType.Repaint || _hitmarkerTimer <= 0f)
            return;

        float norm = Mathf.Clamp01(_hitmarkerTimer / Mathf.Max(0.01f, _hitmarkerMaxDuration));
        Vector2 hmCenter = (DynamicCrosshairSystem.Instance != null && DynamicCrosshairSystem.Instance.isActiveAndEnabled && DynamicCrosshairSystem.Instance.enableCrosshair)
            ? DynamicCrosshairSystem.Instance.CurrentScreenCenter
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        float cx = hmCenter.x;
        float cy = hmCenter.y;

        Color col = _hitmarkerKill
            ? new Color(1f, 0.24f, 0.22f, norm)
            : (_hitmarkerCrit ? new Color(1f, 0.84f, 0.22f, norm) : new Color(1f, 1f, 1f, norm));

        float gap = _hitmarkerKill ? 9f : 6f;
        float len = _hitmarkerKill ? 12f : 8f;
        float thick = _hitmarkerKill ? 2.6f : 2.0f;

        Color prevColor = GUI.color;
        Matrix4x4 prevMatrix = GUI.matrix;

        GUI.color = col;
        GUIUtility.RotateAroundPivot(45f, new Vector2(cx, cy));

        GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy - gap - len, thick, len), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy + gap, thick, len), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - gap - len, cy - thick * 0.5f, len, thick), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx + gap, cy - thick * 0.5f, len, thick), Texture2D.whiteTexture);

        GUI.matrix = prevMatrix;
        GUI.color = prevColor;
    }

    private void DrawStyleToast()
    {
        if (Event.current.type != EventType.Repaint || _styleToastTimer <= 0f || string.IsNullOrEmpty(_styleToast))
            return;

        if (EnemyArenaSpawnerUI.IsMenuOpen || RifleAnimationTweakUI.IsMenuOpen || WeaponSwaySystem.IsMenuOpen || WeaponVFXManager.IsMenuOpen || AudioTweakUI.IsMenuOpen || ArmatureDepthTweakUI.IsMenuOpen || TuningProfileManager.IsMenuOpen)
            return;

        if (_toastStyle == null)
        {
            _toastStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };
        }

        Color prev = GUI.color;
        float alpha = Mathf.Clamp01(_styleToastTimer / 0.45f);
        Color c = _styleToastColor;
        c.a = alpha;
        _toastStyle.normal.textColor = c;

        float y = Screen.height * 0.5f + 46f;
        GUI.Label(new Rect(Screen.width * 0.5f - 180f, y, 360f, 26f), _styleToast, _toastStyle);
        GUI.color = prev;
    }

    private void DrawDeathOverlay()
    {
        if (Player1.Instance == null || !Player1.Instance.IsDead)
            return;

        if (_deathTitleStyle == null)
        {
            _deathTitleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 44,
                fontStyle = FontStyle.Bold
            };
            _deathTitleStyle.normal.textColor = new Color(1f, 0.25f, 0.22f, 1f);
        }

        if (_deathSubStyle == null)
        {
            _deathSubStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16
            };
            _deathSubStyle.normal.textColor = new Color(0.92f, 0.92f, 0.95f, 0.92f);
        }

        Color prev = GUI.color;
        if (Event.current.type == EventType.Repaint)
        {
            GUI.color = new Color(0.12f, 0.01f, 0.01f, 0.72f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float cy = Screen.height * 0.5f;
            GUI.Label(new Rect(Screen.width * 0.5f - 220f, cy - 85f, 440f, 60f), "ÖLDÜN", _deathTitleStyle);
            GUI.Label(new Rect(Screen.width * 0.5f - 220f, cy - 28f, 440f, 30f), "Tekrar denemek için [R] tuşuna bas", _deathSubStyle);
        }

        GUI.color = Color.white;
        GUI.backgroundColor = new Color(0.85f, 0.25f, 0.25f, 0.95f);
        if (GUI.Button(new Rect(Screen.width * 0.5f - 105f, Screen.height * 0.5f + 16f, 210f, 38f), "🔄 YENİDEN BAŞLAT [R]"))
        {
            RestartCurrentScene();
        }
        GUI.backgroundColor = Color.white;
        GUI.color = prev;
    }
}
