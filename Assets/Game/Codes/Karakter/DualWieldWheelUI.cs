using UnityEngine;

/// <summary>
/// TAB Tuşu Radyal Çift Silah (Dual-Wield) Seçim Çarkı:
/// - Tekli 2-elli moddayken TAB basılı tutulunca ekran ortasında radyal çark açılır;
///   fare hangi silahın (Pistol / Shotgun / Rifle) üzerindeyken TAB bırakılırsa o silah SOL ele alınır.
/// - Çift silah (Dual) moddayken TAB'a kısa bas-çek (tap) yapılırsa SOL eldeki silahı hemen bırakıp
///   sağdaki silahı iki elle tutmaya geri döner.
/// - Çift silah moddayken TAB basılı tutulursa (0.18sn+) çark açılıp sol eldeki silah başka bir silahla değiştirilebilir.
/// </summary>
[DisallowMultipleComponent]
public class DualWieldWheelUI : MonoBehaviour
{
    public static DualWieldWheelUI Instance { get; private set; }
    public static bool IsMenuOpen => Instance != null && Instance._isWheelOpen;
    public static int LastCloseFrame { get; private set; } = -10;

    private const float WheelSlowMoTimeScale = 0.25f;
    private const float DualTapThreshold = 0.18f;
    private const int WheelTexSize = 512;
    private const float WheelDrawSize = 420f;
    private const float InnerHubRadiusPx = 56f;
    private const float OuterRimRadiusPx = 200f;

    private bool _isWheelOpen = false;
    private bool _openedFromDualMode = false;
    private bool _tabPendingHold = false;
    private float _tabHoldElapsed = 0f;
    private float _openAnim = 0f;
    private float _wheelTimeScale = 1f;
    private int _hoveredWeaponId = 0; // 0: Center, 1: Pistol, 2: Shotgun, 3: Rifle
    private int _lastAudioHoveredId = -1;

    private Texture2D _wheelBaseTex;
    private Texture2D[] _wedgeHighlightTex;
    private Texture2D _centerHubTex;
    private Texture2D _dotTex;

    private GUIStyle _sectorTitleStyle;
    private GUIStyle _sectorSubStyle;
    private GUIStyle _centerTagStyle;
    private GUIStyle _centerWeaponStyle;
    private GUIStyle _hintStyle;

    private AudioSource _uiAudio;
    private AudioClip _hoverClip;
    private AudioClip _confirmClip;
    private AudioClip _cancelClip;

    private OnGuiRelay _guiRelay;
    private FPSCamera _cachedFpsCam;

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

        SetupAudio();
        _guiRelay = OnGuiRelay.Create(gameObject, DrawGuiInternal, false);
    }

    private void OnDestroy()
    {
        if (_isWheelOpen)
        {
            RestoreTimeScaleImmediate();
        }
        if (Instance == this)
        {
            Instance = null;
        }

        DestroyTextures();

        if (_hoverClip != null) { Destroy(_hoverClip); _hoverClip = null; }
        if (_confirmClip != null) { Destroy(_confirmClip); _confirmClip = null; }
        if (_cancelClip != null) { Destroy(_cancelClip); _cancelClip = null; }
    }

    private void OnApplicationQuit()
    {
        if (_isWheelOpen)
        {
            RestoreTimeScaleImmediate();
        }
    }

    private void SetupAudio()
    {
        _uiAudio = gameObject.AddComponent<AudioSource>();
        _uiAudio.spatialBlend = 0f;
        _uiAudio.playOnAwake = false;
        _uiAudio.ignoreListenerPause = true;
        _uiAudio.priority = 6;

        _hoverClip = BuildToneClip(1320f, 1020f, 0.014f, 0.11f, "_WheelHover");
        _confirmClip = BuildToneClip(760f, 1180f, 0.032f, 0.22f, "_WheelConfirm");
        _cancelClip = BuildToneClip(560f, 340f, 0.028f, 0.18f, "_WheelCancel");
    }

    private static AudioClip BuildToneClip(float fStart, float fEnd, float duration, float amp, string name)
    {
        const int sr = 22050;
        int count = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
        float[] samples = new float[count];
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)(count - 1);
            float env = (1f - t) * (1f - t);
            float f = Mathf.Lerp(fStart, fEnd, t);
            phase += 2f * Mathf.PI * f / sr;
            samples[i] = Mathf.Sin(phase) * env * amp;
        }
        AudioClip clip = AudioClip.Create(name, count, 1, sr, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void PlayUiTone(AudioClip clip, float volume)
    {
        if (_uiAudio != null && clip != null)
        {
            _uiAudio.pitch = 1f;
            _uiAudio.PlayOneShot(clip, volume);
        }
    }

    private void Update()
    {
        Player1 player = Player1.Instance;
        if (player == null || player.IsDead || PauseMenuUI.IsPaused)
        {
            if (_isWheelOpen || _tabPendingHold)
            {
                CancelAndClose();
            }
            return;
        }

        bool otherMenuBlocking = WeaponSwaySystem.IsMenuOpen
                                 || WeaponVFXManager.IsMenuOpen
                                 || RifleAnimationTweakUI.IsMenuOpen
                                 || EnemyArenaSpawnerUI.IsMenuOpen
                                 || AudioTweakUI.IsMenuOpen
                                 || TuningProfileManager.IsMenuOpen
                                 || ArmatureDepthTweakUI.IsMenuOpen
                                 || EnemyAnimationControlUI.IsMenuOpen;

        if (otherMenuBlocking)
        {
            if (_isWheelOpen || _tabPendingHold)
            {
                CancelAndClose();
            }
            return;
        }

        if (_isWheelOpen)
        {
            UpdateOpenWheel(player);
            return;
        }

        // Çark kapalıyken TAB basılışı
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if (player.Dual_Weapon_Mode)
            {
                // Dual modda kısa bas-çek = 2 elliye dön; basılı tutma (0.18sn+) = çarkla sol silah değiştir
                _tabPendingHold = true;
                _tabHoldElapsed = 0f;
            }
            else
            {
                OpenWheel(fromDualMode: false);
            }
        }

        if (_tabPendingHold)
        {
            if (Input.GetKey(KeyCode.Tab))
            {
                _tabHoldElapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                if (_tabHoldElapsed >= DualTapThreshold)
                {
                    _tabPendingHold = false;
                    OpenWheel(fromDualMode: true);
                }
            }

            if (Input.GetKeyUp(KeyCode.Tab))
            {
                _tabPendingHold = false;
                player.ExitDualWieldToTwoHanded();
                PlayUiTone(_cancelClip, 0.75f);
            }
        }
    }

    private void OpenWheel(bool fromDualMode)
    {
        if (_wheelBaseTex == null) GenerateWheelTextures();
        _isWheelOpen = true;
        if (_guiRelay != null) _guiRelay.SetActive(true);
        _openedFromDualMode = fromDualMode;
        _openAnim = 0.01f;
        _wheelTimeScale = Time.timeScale > 0.05f ? Time.timeScale : 1f;
        _hoveredWeaponId = 0;
        _lastAudioHoveredId = -1;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void UpdateOpenWheel(Player1 player)
    {
        float udt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
        _openAnim = Mathf.MoveTowards(_openAnim, 1f, udt * 11f);

        _wheelTimeScale = Mathf.MoveTowards(_wheelTimeScale, WheelSlowMoTimeScale, udt * 10f);
        Time.timeScale = _wheelTimeScale;
        Time.fixedDeltaTime = 0.02f * Mathf.Max(0.02f, _wheelTimeScale);

        UpdateHoveredSlice();

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CancelAndClose();
            return;
        }

        if (Input.GetKeyUp(KeyCode.Tab))
        {
            int chosen = _hoveredWeaponId;
            bool wasDual = _openedFromDualMode;
            CloseWheelInternal(relockCursor: true);

            if (chosen >= 1 && chosen <= 3)
            {
                player.EquipLeftHandWeapon(chosen);
                PlayUiTone(_confirmClip, 0.85f);
            }
            else if (wasDual && chosen == 0)
            {
                player.ExitDualWieldToTwoHanded();
                PlayUiTone(_cancelClip, 0.75f);
            }
            else
            {
                PlayUiTone(_cancelClip, 0.55f);
            }
        }
    }

    private void UpdateHoveredSlice()
    {
        Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 mouseGui = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        Vector2 delta = mouseGui - center;
        float dist = delta.magnitude;

        if (dist < InnerHubRadiusPx * 0.88f)
        {
            _hoveredWeaponId = 0;
        }
        else
        {
            // GUI Y aşağı artar: -90° tam yukarı (Pistol), +30° sağ alt (Shotgun), +150° sol alt (Rifle)
            float angleDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            if (angleDeg >= -150f && angleDeg < -30f)
            {
                _hoveredWeaponId = 1; // Pistol (Üst)
            }
            else if (angleDeg >= -30f && angleDeg < 90f)
            {
                _hoveredWeaponId = 2; // Shotgun (Sağ Alt)
            }
            else
            {
                _hoveredWeaponId = 3; // Rifle (Sol Alt)
            }
        }

        if (_hoveredWeaponId != _lastAudioHoveredId)
        {
            if (_lastAudioHoveredId != -1 && _hoveredWeaponId != 0)
            {
                PlayUiTone(_hoverClip, 0.65f);
            }
            _lastAudioHoveredId = _hoveredWeaponId;
        }
    }

    public void CancelAndClose()
    {
        _tabPendingHold = false;
        if (!_isWheelOpen) return;
        CloseWheelInternal(relockCursor: !PauseMenuUI.IsPaused);
        PlayUiTone(_cancelClip, 0.5f);
    }

    private void CloseWheelInternal(bool relockCursor)
    {
        _isWheelOpen = false;
        if (_guiRelay != null) _guiRelay.SetActive(false);
        _openAnim = 0f;
        LastCloseFrame = Time.frameCount;
        RestoreTimeScaleImmediate();

        if (relockCursor && (Player1.Instance == null || !Player1.Instance.IsDead))
        {
            if (_cachedFpsCam == null) _cachedFpsCam = FindFirstObjectByType<FPSCamera>();
            if (_cachedFpsCam != null)
            {
                _cachedFpsCam.LockCursor();
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    private static void RestoreTimeScaleImmediate()
    {
        if (!PauseMenuUI.IsPaused)
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }
    }

    // =========================================================================
    // PROCEDURAL RADIAL WHEEL TEXTURES & ONGUI RENDERING
    // =========================================================================

    private void GenerateWheelTextures()
    {
        if (_wheelBaseTex != null) return;

        int size = WheelTexSize;
        float half = size * 0.5f;
        float normInner = InnerHubRadiusPx / (WheelDrawSize * 0.5f);
        float normOuter = OuterRimRadiusPx / (WheelDrawSize * 0.5f);

        _wheelBaseTex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
        _wheelBaseTex.wrapMode = TextureWrapMode.Clamp;
        Color32[] basePixels = new Color32[size * size];

        _wedgeHighlightTex = new Texture2D[3];
        Color32[][] wedgePixels = new Color32[3][];
        for (int s = 0; s < 3; s++)
        {
            _wedgeHighlightTex[s] = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            _wedgeHighlightTex[s].wrapMode = TextureWrapMode.Clamp;
            wedgePixels[s] = new Color32[size * size];
        }

        _centerHubTex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
        _centerHubTex.wrapMode = TextureWrapMode.Clamp;
        Color32[] hubPixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            // Texture2D y=0 alt satırdır; GUI y aşağı artar -> dy'yi ters çevirerek GUI açısıyla eşleştiriyoruz
            float ny = (half - y) / half;
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / half;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                int idx = y * size + x;

                // 1. Center Hub Circle
                if (r <= normInner)
                {
                    float rimMask = Mathf.SmoothStep(normInner - 0.022f, normInner - 0.008f, r);
                    float edgeAlpha = Mathf.Clamp01((normInner - r) / 0.015f);
                    Color hubCol = Color.Lerp(new Color(0.06f, 0.07f, 0.11f, 0.94f), new Color(1f, 1f, 1f, 0.30f), rimMask);
                    hubCol.a *= edgeAlpha;
                    hubPixels[idx] = hubCol;
                }

                // 2. Main Wheel Ring & Dividers
                if (r >= normInner && r <= normOuter)
                {
                    float ringFadeIn = Mathf.Clamp01((r - normInner) / 0.018f);
                    float ringFadeOut = Mathf.Clamp01((normOuter - r) / 0.018f);
                    float aa = ringFadeIn * ringFadeOut;

                    float angleDeg = Mathf.Atan2(ny, nx) * Mathf.Rad2Deg;
                    float divDist = MinAngleDistToDividers(angleDeg);
                    float pxArc = (divDist * Mathf.Deg2Rad) * (r * half);
                    float dividerMask = 1f - Mathf.Clamp01((pxArc - 1.1f) / 1.4f);

                    float outerRimMask = Mathf.Clamp01(1f - Mathf.Abs(r - (normOuter - 0.012f)) / 0.014f);

                    Color col = new Color(0.06f, 0.08f, 0.12f, 0.84f);
                    col = Color.Lerp(col, new Color(1f, 1f, 1f, 0.24f), dividerMask * 0.72f);
                    col = Color.Lerp(col, new Color(1f, 1f, 1f, 0.28f), outerRimMask * 0.65f);
                    col.a *= aa;
                    basePixels[idx] = col;

                    // 3. Per-sector Highlight Overlay
                    int sector = AngleToSectorIndex(angleDeg);
                    if (sector >= 0 && sector < 3)
                    {
                        float radialGrad = Mathf.Clamp01((r - normInner) / Mathf.Max(0.05f, normOuter - normInner));
                        float outerAccent = Mathf.SmoothStep(normOuter - 0.036f, normOuter - 0.006f, r);

                        Color hi = Color.Lerp(
                            new Color(0.75f, 0.12f, 0.14f, 0.26f),
                            new Color(0.92f, 0.18f, 0.20f, 0.56f),
                            radialGrad);
                        hi = Color.Lerp(hi, new Color(1.00f, 0.34f, 0.30f, 0.96f), outerAccent);
                        hi.a *= aa * (1f - dividerMask * 0.85f);
                        wedgePixels[sector][idx] = hi;
                    }
                }
            }
        }

        _wheelBaseTex.SetPixels32(basePixels);
        _wheelBaseTex.Apply(false, true);

        for (int s = 0; s < 3; s++)
        {
            _wedgeHighlightTex[s].SetPixels32(wedgePixels[s]);
            _wedgeHighlightTex[s].Apply(false, true);
        }

        _centerHubTex.SetPixels32(hubPixels);
        _centerHubTex.Apply(false, true);

        // 4. Small Glowing Direction Dot (16x16)
        const int dotSize = 16;
        _dotTex = new Texture2D(dotSize, dotSize, TextureFormat.RGBA32, false, false);
        Color32[] dotPx = new Color32[dotSize * dotSize];
        float dHalf = dotSize * 0.5f;
        for (int y = 0; y < dotSize; y++)
        {
            for (int x = 0; x < dotSize; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(dHalf, dHalf)) / dHalf;
                float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.35f, 1.0f, d));
                dotPx[y * dotSize + x] = new Color(1f, 0.35f, 0.30f, a);
            }
        }
        _dotTex.SetPixels32(dotPx);
        _dotTex.Apply(false, true);
    }

    private static float MinAngleDistToDividers(float angleDeg)
    {
        float d0 = Mathf.Abs(Mathf.DeltaAngle(angleDeg, -150f));
        float d1 = Mathf.Abs(Mathf.DeltaAngle(angleDeg, -30f));
        float d2 = Mathf.Abs(Mathf.DeltaAngle(angleDeg, 90f));
        return Mathf.Min(d0, Mathf.Min(d1, d2));
    }

    private static int AngleToSectorIndex(float angleDeg)
    {
        if (angleDeg >= -150f && angleDeg < -30f) return 0; // Top: Pistol
        if (angleDeg >= -30f && angleDeg < 90f) return 1;   // Bottom-Right: Shotgun
        return 2;                                           // Bottom-Left: Rifle
    }

    private void DestroyTextures()
    {
        if (_wheelBaseTex != null) { Destroy(_wheelBaseTex); _wheelBaseTex = null; }
        if (_wedgeHighlightTex != null)
        {
            for (int i = 0; i < _wedgeHighlightTex.Length; i++)
            {
                if (_wedgeHighlightTex[i] != null) Destroy(_wedgeHighlightTex[i]);
            }
            _wedgeHighlightTex = null;
        }
        if (_centerHubTex != null) { Destroy(_centerHubTex); _centerHubTex = null; }
        if (_dotTex != null) { Destroy(_dotTex); _dotTex = null; }
    }

    private void EnsureStyles()
    {
        if (_sectorTitleStyle != null) return;

        _sectorTitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        _sectorSubStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        _centerTagStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        _centerWeaponStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        _hintStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
    }

    private void DrawGuiInternal()
    {
        if (!_isWheelOpen || _openAnim <= 0.01f) return;

        EnsureStyles();
        if (_wheelBaseTex == null) GenerateWheelTextures();

        Player1 player = Player1.Instance;
        if (player == null) return;

        float ease = 1f - Mathf.Pow(1f - Mathf.Clamp01(_openAnim), 3f);
        float drawSize = WheelDrawSize * Mathf.Lerp(0.86f, 1f, ease);
        Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Rect wheelRect = new Rect(center.x - drawSize * 0.5f, center.y - drawSize * 0.5f, drawSize, drawSize);

        Color prevColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, ease);

        // 1. Base Ring & Hovered Wedge Highlight
        GUI.DrawTexture(wheelRect, _wheelBaseTex, ScaleMode.StretchToFill);
        if (_hoveredWeaponId >= 1 && _hoveredWeaponId <= 3 && _wedgeHighlightTex != null)
        {
            GUI.DrawTexture(wheelRect, _wedgeHighlightTex[_hoveredWeaponId - 1], ScaleMode.StretchToFill);
        }
        GUI.DrawTexture(wheelRect, _centerHubTex, ScaleMode.StretchToFill);

        // 2. Inner Rim Mouse Direction Indicator Dot
        Vector2 mouseGui = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        Vector2 delta = mouseGui - center;
        if (delta.sqrMagnitude > 36f && _dotTex != null)
        {
            Vector2 dir = delta.normalized;
            float rimR = InnerHubRadiusPx * Mathf.Lerp(0.86f, 1f, ease);
            Vector2 dotPos = center + dir * rimR;
            GUI.DrawTexture(new Rect(dotPos.x - 6f, dotPos.y - 6f, 12f, 12f), _dotTex);
        }

        // 3. Sector Weapon Labels + Live Ammo
        float labelRadius = 128f * Mathf.Lerp(0.86f, 1f, ease);
        DrawSectorInfo(player, 1, "PISTOL", center + AngleToDir(-90f) * labelRadius, ease);
        DrawSectorInfo(player, 2, "SHOTGUN", center + AngleToDir(30f) * labelRadius, ease);
        DrawSectorInfo(player, 3, "RIFLE", center + AngleToDir(150f) * labelRadius, ease);

        // 4. Center Hub Text
        string hubTop;
        string hubMain;
        Color hubColor;
        if (_hoveredWeaponId >= 1 && _hoveredWeaponId <= 3)
        {
            hubTop = "LEFT HAND";
            hubMain = GetWeaponName(_hoveredWeaponId);
            hubColor = new Color(1f, 0.42f, 0.36f, ease);
        }
        else if (_openedFromDualMode)
        {
            hubTop = "CENTER";
            hubMain = "2-HANDED";
            hubColor = new Color(0.92f, 0.94f, 0.98f, ease);
        }
        else
        {
            hubTop = "LEFT HAND";
            hubMain = "SELECT";
            hubColor = new Color(0.68f, 0.72f, 0.80f, ease);
        }

        _centerTagStyle.normal.textColor = new Color(0.62f, 0.67f, 0.76f, ease);
        GUI.Label(new Rect(center.x - 52f, center.y - 20f, 104f, 16f), hubTop, _centerTagStyle);
        _centerWeaponStyle.normal.textColor = hubColor;
        GUI.Label(new Rect(center.x - 52f, center.y - 4f, 104f, 24f), hubMain, _centerWeaponStyle);

        // 5. Bottom Control Hint
        string hintText = _openedFromDualMode
            ? "RELEASE TAB TO SWAP LEFT HAND  |  TAP TAB ANYTIME = 2-HANDED"
            : "RELEASE TAB ON WEAPON TO EQUIP LEFT HAND  |  LMB = LEFT  |  RMB = RIGHT";
        _hintStyle.normal.textColor = new Color(0.84f, 0.87f, 0.92f, 0.88f * ease);
        GUI.Label(new Rect(center.x - 280f, center.y + drawSize * 0.5f + 14f, 560f, 24f), hintText, _hintStyle);

        GUI.color = prevColor;
    }

    private void DrawSectorInfo(Player1 player, int weaponId, string title, Vector2 pos, float alpha)
    {
        bool hovered = (_hoveredWeaponId == weaponId);
        bool isCurrentLeft = player.Dual_Weapon_Mode && player.Left_Gun_ID == weaponId;
        bool isCurrentRight = player.Right_Gun_ID == weaponId;

        int mag = weaponId == 1
            ? player.Left_Current_Bullet_Pistol
            : (weaponId == 2 ? player.Left_Current_Bullet_Shotgun : player.Left_Current_Bullet_Rifle);
        int reserve = weaponId == 1
            ? player.Total_Pistol_Ammo
            : (weaponId == 2 ? player.Total_Shotgun_Ammo : player.Total_Rifle_Ammo);

        _sectorTitleStyle.normal.textColor = hovered
            ? new Color(1f, 1f, 1f, alpha)
            : new Color(0.82f, 0.86f, 0.92f, 0.88f * alpha);
        GUI.Label(new Rect(pos.x - 62f, pos.y - 22f, 124f, 22f), title, _sectorTitleStyle);

        string ammoStr = mag + " / " + reserve;
        _sectorSubStyle.normal.textColor = hovered
            ? new Color(1f, 0.65f, 0.60f, alpha)
            : new Color(0.62f, 0.67f, 0.76f, 0.85f * alpha);
        GUI.Label(new Rect(pos.x - 62f, pos.y + 0f, 124f, 18f), ammoStr, _sectorSubStyle);

        if (isCurrentLeft || isCurrentRight)
        {
            string badge = isCurrentLeft && isCurrentRight ? "L + R" : (isCurrentLeft ? "ACTIVE L" : "RIGHT");
            _sectorSubStyle.normal.textColor = isCurrentLeft
                ? new Color(1f, 0.36f, 0.32f, 0.95f * alpha)
                : new Color(0.45f, 0.86f, 1f, 0.82f * alpha);
            GUI.Label(new Rect(pos.x - 62f, pos.y + 17f, 124f, 16f), badge, _sectorSubStyle);
        }
    }

    private static Vector2 AngleToDir(float deg)
    {
        float rad = deg * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
    }

    private static string GetWeaponName(int id)
    {
        if (id == 1) return "PISTOL";
        if (id == 2) return "SHOTGUN";
        if (id == 3) return "RIFLE";
        return "NONE";
    }
}
