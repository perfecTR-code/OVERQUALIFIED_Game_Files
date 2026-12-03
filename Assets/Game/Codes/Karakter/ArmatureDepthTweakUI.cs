using System;
using UnityEngine;

/// <summary>
/// Silah Duvar Kaldirma (silah bazli mesafe/aci/hiz + canli mesafe olcer) ve
/// Armatur Kamera Z Derinligi ayarlarini tek kompakt [F5] arayuzunde sunar.
/// </summary>
[DisallowMultipleComponent]
public class ArmatureDepthTweakUI : MonoBehaviour
{
    private const string PrefsKey = "ArmatureDepthTweakUI_ConfigV1";
    private const string EditorPendingSaveKey = "ArmatureDepth_PendingEditorSave";

    public static ArmatureDepthTweakUI Instance { get; private set; }
    public static bool IsMenuOpen => Instance != null && Instance._showMenu;

    [Header("=== KONTROL VE MENÜ (F5) ===")]
    [Tooltip("Silah duvar & armatur ayar penceresini acma/kapatma tusu")]
    public KeyCode menuToggleKey = KeyCode.F5;
    public bool enableInGameMenu = true;
    public bool loadSavedSettingsOnStart = true;

    [Header("=== SADECE KAMERA DERİNLİĞİ (Z EKSENİ) ===")]
    [Tooltip("Armaturun kamera icinde ileri/geri derinlik kaymasi (Negatif = kameraya yakin / disari, Pozitif = iceri / uzak)")]
    [Range(-0.45f, 0.45f)]
    public float armatureDepthOffsetZ = 0f;

    [Tooltip("Duvar kacirmasiyla silah havaya kalkarken eklenecek ekstra Z derinligi")]
    [Range(-0.60f, 0.45f)]
    public float wallRaiseExtraDepthZ = 0f;

    [Serializable]
    private class ArmatureDepthSaveData
    {
        public int version = 2;
        public float armatureDepthOffsetZ = 0f;
        public float wallRaiseExtraDepthZ = 0f;

        // v2: Silah duvar kaldirma ayarlari
        public bool enableWallAvoidance = true;
        public bool blockFireWhenNearWall = false;
        public bool showLiveDistanceHud = false;
        public float raiseSpeed = 16f;
        public float lowerSpeed = 11f;
        public float blockFireThreshold = 0.45f;
        public WeaponWallProfile pistolWall;
        public WeaponWallProfile shotgunWall;
        public WeaponWallProfile rifleWall;
    }

    private Player1 _player;
    private WeaponWallAvoidance _wallAvoidance;

    private bool _showMenu = false;
    private int _selectedTab = 0; // 0: Duvar Kaldirma, 1: Armatur Z
    private int _selectedWeaponId = 3; // 1: Tabanca, 2: Pompali, 3: Tufek
    private bool _previewWallRaise = false;
    private Rect _windowRect = new Rect(18, 18, 415, 485);
    private Vector2 _scrollPos = Vector2.zero;
    private float _saveFeedbackTimer = 0f;
    private string _saveFeedbackMessage = "";

    // IMGUI Layout/Repaint tutarliligi icin bekletilen UI durum degisiklikleri
    private int _pendingTab = -1;
    private bool _hasPendingBlockFire = false;
    private bool _pendingBlockFire = false;
    private bool _hasPendingPreview = false;
    private bool _pendingPreview = false;
    private bool _resetScrollOnLayout = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        CacheReferences();
        if (loadSavedSettingsOnStart && PlayerPrefs.HasKey(PrefsKey))
        {
            ImportFromJson(PlayerPrefs.GetString(PrefsKey));
        }
        SyncSelectedWeaponFromPlayer();
    }

    private void CacheReferences()
    {
        if (_player == null) _player = GetComponent<Player1>() ?? Player1.Instance ?? FindFirstObjectByType<Player1>();
        if (_wallAvoidance == null) _wallAvoidance = GetComponent<WeaponWallAvoidance>() ?? WeaponWallAvoidance.Instance ?? FindFirstObjectByType<WeaponWallAvoidance>();
    }

    private void SyncSelectedWeaponFromPlayer()
    {
        if (_wallAvoidance != null)
        {
            _selectedWeaponId = _wallAvoidance.GetActiveWeaponId();
            return;
        }
        if (_player == null) return;
        int held = _player.Dual_Weapon_Mode ? _player.Left_Gun_ID : _player.Right_Gun_ID;
        _selectedWeaponId = Mathf.Clamp(held, 1, 3);
    }

    public void OpenPanel(int tabIndex = 0)
    {
        _selectedTab = Mathf.Clamp(tabIndex, 0, 1);
        _pendingTab = -1;
        _scrollPos = Vector2.zero;
        SetMenuVisible(true);
    }

    public float GetEffectiveDepthOffsetZ(float wallObstructionFactor)
    {
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(wallObstructionFactor));
        return armatureDepthOffsetZ + (wallRaiseExtraDepthZ * t);
    }

    private void Update()
    {
        if (_saveFeedbackTimer > 0f)
        {
            _saveFeedbackTimer = Mathf.Max(0f, _saveFeedbackTimer - Time.unscaledDeltaTime);
        }

        if (!enableInGameMenu
            || Time.timeScale <= 0.0001f
            || (Player1.Instance != null && Player1.Instance.IsDead))
        {
            if (_showMenu) SetMenuVisible(false);
            return;
        }

        if (Input.GetKeyDown(menuToggleKey))
        {
            SetMenuVisible(!_showMenu);
        }
    }

    private void SetMenuVisible(bool visible)
    {
        _showMenu = visible;
        CacheReferences();

        if (_showMenu)
        {
            SyncSelectedWeaponFromPlayer();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            _previewWallRaise = false;
            if (_wallAvoidance != null)
            {
                _wallAvoidance.ForcePreviewWallRaise = false;
            }

            if (Time.timeScale > 0.0001f
                && !(WeaponSwaySystem.Instance != null && WeaponSwaySystem.Instance.IsOwnMenuOpen)
                && !WeaponVFXManager.IsMenuOpen
                && !RifleAnimationTweakUI.IsMenuOpen
                && !EnemyArenaSpawnerUI.IsMenuOpen
                && !AudioTweakUI.IsMenuOpen
                && (Player1.Instance == null || !Player1.Instance.IsDead))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    public void ForceCloseOnDeath()
    {
        _previewWallRaise = false;
        if (_wallAvoidance != null)
        {
            _wallAvoidance.ForcePreviewWallRaise = false;
        }
        if (_showMenu)
        {
            SetMenuVisible(false);
        }
    }

    private void OnDisable()
    {
        if (Instance != null && Instance != this) return;
        _previewWallRaise = false;
        if (_wallAvoidance != null)
        {
            _wallAvoidance.ForcePreviewWallRaise = false;
        }
        if (_showMenu) _showMenu = false;
    }

    private void OnDestroy()
    {
        if (Instance != null && Instance != this) return;
        _previewWallRaise = false;
        if (_wallAvoidance != null)
        {
            _wallAvoidance.ForcePreviewWallRaise = false;
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // =========================================================================
    // KAYDETME VE YUKLEME (JSON + PLAY MODE -> EDITOR AKTARIMI)
    // =========================================================================

    public string ExportToJson()
    {
        CacheReferences();
        ArmatureDepthSaveData data = new ArmatureDepthSaveData
        {
            version = 2,
            armatureDepthOffsetZ = Mathf.Clamp(armatureDepthOffsetZ, -0.45f, 0.45f),
            wallRaiseExtraDepthZ = Mathf.Clamp(wallRaiseExtraDepthZ, -0.60f, 0.45f)
        };

        if (_wallAvoidance != null)
        {
            _wallAvoidance.EnsureProfilesInitialized();
            data.enableWallAvoidance = _wallAvoidance.enableWallAvoidance;
            data.blockFireWhenNearWall = _wallAvoidance.blockFireWhenNearWall;
            data.showLiveDistanceHud = _wallAvoidance.showLiveDistanceHud;
            data.raiseSpeed = _wallAvoidance.raiseSpeed;
            data.lowerSpeed = _wallAvoidance.lowerSpeed;
            data.blockFireThreshold = _wallAvoidance.blockFireThreshold;
            data.pistolWall = _wallAvoidance.GetProfile(1).Clone();
            data.shotgunWall = _wallAvoidance.GetProfile(2).Clone();
            data.rifleWall = _wallAvoidance.GetProfile(3).Clone();
        }

        return JsonUtility.ToJson(data);
    }

    public void ImportFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;

        ArmatureDepthSaveData data = null;
        try
        {
            data = JsonUtility.FromJson<ArmatureDepthSaveData>(json);
        }
        catch
        {
            return;
        }

        if (data == null || data.version < 1) return;

        CacheReferences();

        armatureDepthOffsetZ = Mathf.Clamp(data.armatureDepthOffsetZ, -0.45f, 0.45f);
        wallRaiseExtraDepthZ = Mathf.Clamp(data.wallRaiseExtraDepthZ, -0.60f, 0.45f);

        if (data.version >= 2 && _wallAvoidance != null)
        {
            _wallAvoidance.enableWallAvoidance = data.enableWallAvoidance;
            _wallAvoidance.blockFireWhenNearWall = data.blockFireWhenNearWall;
            _wallAvoidance.showLiveDistanceHud = data.showLiveDistanceHud;
            _wallAvoidance.raiseSpeed = data.raiseSpeed > 0.01f ? Mathf.Clamp(data.raiseSpeed, 4f, 35f) : 16f;
            _wallAvoidance.lowerSpeed = data.lowerSpeed > 0.01f ? Mathf.Clamp(data.lowerSpeed, 4f, 35f) : 11f;
            _wallAvoidance.blockFireThreshold = data.blockFireThreshold > 0.01f ? Mathf.Clamp(data.blockFireThreshold, 0.15f, 0.95f) : 0.45f;

            _wallAvoidance.SetProfile(1, SanitizeWallProfile(data.pistolWall, 1));
            _wallAvoidance.SetProfile(2, SanitizeWallProfile(data.shotgunWall, 2));
            _wallAvoidance.SetProfile(3, SanitizeWallProfile(data.rifleWall, 3));
        }
    }

    private static WeaponWallProfile SanitizeWallProfile(WeaponWallProfile incoming, int gunId)
    {
        if (incoming == null || incoming.IsUninitializedZero())
        {
            return WeaponWallProfile.CreateDefaultForGun(gunId);
        }

        WeaponWallProfile fallback = WeaponWallProfile.CreateDefaultForGun(gunId);
        WeaponWallProfile p = incoming.Clone();
        if (string.IsNullOrEmpty(p.weaponName)) p.weaponName = fallback.weaponName;

        float startD = p.startDistance > 0.01f ? Mathf.Clamp(p.startDistance, 0.65f, 3.00f) : fallback.startDistance;
        float fullD = p.fullRaiseDistance > 0.01f ? Mathf.Clamp(p.fullRaiseDistance, 0.40f, 2.60f) : fallback.fullRaiseDistance;
        if (startD < fullD + 0.08f)
        {
            fullD = Mathf.Max(0.40f, startD - 0.08f);
            if (startD < fullD + 0.08f) startD = fullD + 0.08f;
        }

        p.startDistance = startD;
        p.fullRaiseDistance = fullD;
        p.probeRadius = p.probeRadius > 0.01f ? Mathf.Clamp(p.probeRadius, 0.05f, 0.35f) : fallback.probeRadius;
        p.raisePitchAngle = p.raisePitchAngle > 0.01f ? Mathf.Clamp(p.raisePitchAngle, 15f, 85f) : fallback.raisePitchAngle;
        p.pullbackDistance = Mathf.Clamp(p.pullbackDistance, 0f, 0.70f);
        p.armatureDropY = Mathf.Clamp(p.armatureDropY, 0f, 0.80f);
        return p;
    }

    public void SaveSettings()
    {
        string json = ExportToJson();
        PlayerPrefs.SetString(PrefsKey, json);
        PlayerPrefs.Save();

#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(EditorPendingSaveKey, json);
#endif
        _saveFeedbackMessage = "✓ Duvar & Armatur ayarlari kaydedildi!";
        _saveFeedbackTimer = 2.5f;
    }

    public void ResetToDefaults()
    {
        CacheReferences();
        armatureDepthOffsetZ = 0f;
        wallRaiseExtraDepthZ = 0f;

        if (_wallAvoidance != null)
        {
            _wallAvoidance.enableWallAvoidance = true;
            _wallAvoidance.blockFireWhenNearWall = false;
            _wallAvoidance.showLiveDistanceHud = false;
            _wallAvoidance.raiseSpeed = 16f;
            _wallAvoidance.lowerSpeed = 11f;
            _wallAvoidance.blockFireThreshold = 0.45f;
            _wallAvoidance.ResetProfilesToDefault();
        }

        string json = ExportToJson();
        PlayerPrefs.SetString(PrefsKey, json);
        PlayerPrefs.Save();

#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(EditorPendingSaveKey, json);
#endif
        _saveFeedbackMessage = "✓ Tum ayarlar varsayilana donduruldu!";
        _saveFeedbackTimer = 2.5f;
    }

    // =========================================================================
    // CANLI OYUN ICI ARAYUZ (IMGUI - F5)
    // =========================================================================

    private void ApplyPendingUiChangesBeforeLayout()
    {
        if (_pendingTab >= 0)
        {
            _selectedTab = _pendingTab;
            _pendingTab = -1;
        }
        if (_resetScrollOnLayout)
        {
            _scrollPos = Vector2.zero;
            _resetScrollOnLayout = false;
        }
        if (_hasPendingBlockFire)
        {
            if (_wallAvoidance != null) _wallAvoidance.blockFireWhenNearWall = _pendingBlockFire;
            _hasPendingBlockFire = false;
        }
        if (_hasPendingPreview)
        {
            _previewWallRaise = _pendingPreview;
            _hasPendingPreview = false;
            if (_wallAvoidance != null) _wallAvoidance.ForcePreviewWallRaise = _previewWallRaise;
        }
    }

    private void OnGUI()
    {
        if (!_showMenu || !enableInGameMenu) return;

        CacheReferences();
        if (Event.current.type == EventType.Layout)
        {
            ApplyPendingUiChangesBeforeLayout();
        }
        if (_wallAvoidance != null)
        {
            _wallAvoidance.ForcePreviewWallRaise = _previewWallRaise;
        }

        float maxW = Mathf.Max(340f, Screen.width - 20f);
        float maxH = Mathf.Max(300f, Screen.height - 20f);
        _windowRect.width = Mathf.Min(415f, maxW);
        _windowRect.height = Mathf.Min(485f, maxH);
        _windowRect.x = Mathf.Clamp(_windowRect.x, 10f, Mathf.Max(10f, Screen.width - _windowRect.width - 10f));
        _windowRect.y = Mathf.Clamp(_windowRect.y, 10f, Mathf.Max(10f, Screen.height - _windowRect.height - 10f));

        Color prevColor = GUI.color;
        Color prevBg = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.10f, 0.12f, 0.17f, 0.94f);
        _windowRect = GUI.Window(994, _windowRect, DrawWindow, "🧱 SILAH DUVAR & ARMATUR [F5]");
        GUI.backgroundColor = prevBg;
        GUI.color = prevColor;
    }

    private void DrawWindow(int windowID)
    {
        GUILayout.Space(4);

        GUILayout.BeginHorizontal();
        DrawMainTabButton(0, "🧱 Duvar Kaldirma");
        DrawMainTabButton(1, "🦾 Armatur Derinlik (Z)");
        GUILayout.EndHorizontal();

        GUILayout.Space(6);

        _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));
        if (_selectedTab == 0)
        {
            DrawWallAvoidanceTab();
        }
        else
        {
            DrawArmatureDepthTab();
        }
        GUILayout.EndScrollView();

        if (_saveFeedbackTimer > 0f && !string.IsNullOrEmpty(_saveFeedbackMessage))
        {
            GUI.color = new Color(0.45f, 1f, 0.55f);
            GUILayout.Label($"<b>{_saveFeedbackMessage}</b>");
            GUI.color = Color.white;
        }

        GUILayout.Space(4);
        GUILayout.BeginHorizontal();
        GUI.color = new Color(0.35f, 0.85f, 0.45f);
        if (GUILayout.Button("💾 KAYDET", GUILayout.Height(26)))
        {
            SaveSettings();
        }

        GUI.color = new Color(0.95f, 0.75f, 0.30f);
        if (GUILayout.Button("🔄 SIFIRLA", GUILayout.Height(26)))
        {
            ResetToDefaults();
        }

        GUI.color = Color.white;
        if (GUILayout.Button("KAPAT [F5]", GUILayout.Height(26)))
        {
            SetMenuVisible(false);
        }
        GUILayout.EndHorizontal();

        GUI.DragWindow(new Rect(0, 0, 10000, 24));
    }

    private void DrawMainTabButton(int tabIdx, string label)
    {
        bool selected = _selectedTab == tabIdx;
        GUI.color = selected ? new Color(0.35f, 0.85f, 1f) : new Color(0.85f, 0.88f, 0.94f);
        if (GUILayout.Button(selected ? $"<b>[{label}]</b>" : label, GUILayout.Height(25)))
        {
            if (_selectedTab != tabIdx)
            {
                _pendingTab = tabIdx;
                _resetScrollOnLayout = true;
            }
        }
        GUI.color = Color.white;
    }

    private void DrawWeaponButton(int gunId, string label)
    {
        bool editing = _selectedWeaponId == gunId;
        bool activeHeld = _wallAvoidance != null && _wallAvoidance.GetActiveWeaponId() == gunId;
        GUI.color = editing ? new Color(0.35f, 0.85f, 1f) : new Color(0.85f, 0.88f, 0.94f);
        string text = editing ? $"<b>[{label}]</b>" : (activeHeld ? $"{label} ★" : label);
        if (GUILayout.Button(text, GUILayout.Height(24)))
        {
            _selectedWeaponId = gunId;
            _player?.SwitchToWeaponForTest(gunId);
        }
        GUI.color = Color.white;
    }

    private void DrawWallAvoidanceTab()
    {
        GUILayout.BeginHorizontal();
        DrawWeaponButton(1, "1: Tabanca");
        DrawWeaponButton(2, "2: Pompali");
        DrawWeaponButton(3, "3: Tufek");
        GUILayout.EndHorizontal();

        if (_player != null && _player.Dual_Weapon_Mode && _wallAvoidance != null)
        {
            WeaponWallProfile activeDual = _wallAvoidance.GetProfile(_wallAvoidance.GetActiveWeaponId());
            if (activeDual != null && _wallAvoidance.GetActiveWeaponId() != _selectedWeaponId)
            {
                GUI.color = new Color(1f, 0.85f, 0.45f);
                GUILayout.Label($"Dual mod aktif — sahnedeki en uzun silah ({activeDual.weaponName}) baz aliniyor.");
                GUI.color = Color.white;
            }
        }

        GUILayout.Space(6);

        if (_wallAvoidance == null)
        {
            GUILayout.Label("WeaponWallAvoidance bileseni bulunamadi.");
            return;
        }

        // Anlik Duvar Telemetrisi
        GUILayout.BeginVertical("box");
        string distText = _wallAvoidance.HasWallInRange
            ? $"{_wallAvoidance.LastDetectedDistance:F2} m"
            : $"Acik (>{_wallAvoidance.ActiveProbeDistance:F1}m)";
        int pct = Mathf.RoundToInt(_wallAvoidance.ObstructionFactor * 100f);
        GUI.color = _wallAvoidance.ObstructionFactor > 0.02f ? new Color(1f, 0.82f, 0.30f) : new Color(0.70f, 0.92f, 1f);
        GUILayout.Label($"<b>Canli Duvar Mesafesi: {distText}   |   Kaldirma: %{pct}</b>");
        GUI.color = Color.white;

        Rect barRect = GUILayoutUtility.GetRect(10f, 12f, GUILayout.ExpandWidth(true));
        if (Event.current.type == EventType.Repaint)
        {
            Color oldCol = GUI.color;
            GUI.color = new Color(0.18f, 0.22f, 0.28f, 1f);
            GUI.DrawTexture(barRect, Texture2D.whiteTexture);
            GUI.color = _wallAvoidance.ObstructionFactor > 0.02f
                ? new Color(0.98f, 0.72f, 0.22f, 1f)
                : new Color(0.32f, 0.85f, 0.55f, 1f);
            GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width * Mathf.Clamp01(_wallAvoidance.ObstructionFactor), barRect.height), Texture2D.whiteTexture);
            GUI.color = oldCol;
        }
        GUILayout.EndVertical();

        GUILayout.Space(4);

        GUILayout.BeginHorizontal();
        _wallAvoidance.enableWallAvoidance = GUILayout.Toggle(_wallAvoidance.enableWallAvoidance, " Kaldirma Aktif");
        bool nextBlockFire = GUILayout.Toggle(_wallAvoidance.blockFireWhenNearWall, " Atesi Engelle");
        if (nextBlockFire != _wallAvoidance.blockFireWhenNearWall)
        {
            _hasPendingBlockFire = true;
            _pendingBlockFire = nextBlockFire;
        }
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        _wallAvoidance.showLiveDistanceHud = GUILayout.Toggle(_wallAvoidance.showLiveDistanceHud, " Canli Mesafe HUD");
        bool nextPreview = GUILayout.Toggle(_previewWallRaise, " Pozu Onizle (Test)");
        if (nextPreview != _previewWallRaise)
        {
            _hasPendingPreview = true;
            _pendingPreview = nextPreview;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(6);

        WeaponWallProfile profile = _wallAvoidance.GetProfile(_selectedWeaponId);
        if (profile != null)
        {
            GUILayout.Label($"<b>--- {profile.weaponName.ToUpperInvariant()} DUVAR AYARLARI ---</b>");

            DrawSlider("Algilama Baslangic", ref profile.startDistance, 0.65f, 3.00f, "F2", " m");
            if (profile.startDistance < profile.fullRaiseDistance + 0.08f)
            {
                profile.fullRaiseDistance = Mathf.Max(0.40f, profile.startDistance - 0.08f);
                if (profile.startDistance < profile.fullRaiseDistance + 0.08f)
                {
                    profile.startDistance = profile.fullRaiseDistance + 0.08f;
                }
            }

            DrawSlider("Tam Kaldirma Mesafesi", ref profile.fullRaiseDistance, 0.40f, 2.60f, "F2", " m");
            if (profile.fullRaiseDistance > profile.startDistance - 0.08f)
            {
                profile.startDistance = Mathf.Min(3.00f, profile.fullRaiseDistance + 0.08f);
                if (profile.fullRaiseDistance > profile.startDistance - 0.08f)
                {
                    profile.fullRaiseDistance = profile.startDistance - 0.08f;
                }
            }

            DrawSlider("Tarama Yaricapi (Kure)", ref profile.probeRadius, 0.05f, 0.35f, "F2", " m");
            DrawSlider("Yukari Kaldirma Acisi", ref profile.raisePitchAngle, 15f, 85f, "F0", "°");

            GUI.color = new Color(0.75f, 0.92f, 1f);
            GUILayout.Label($"<b>Armature Kameraya Geri Cek (Z): {profile.pullbackDistance:F2} m ({profile.pullbackDistance * 100f:F0} cm)</b>");
            GUI.color = Color.white;
            profile.pullbackDistance = GUILayout.HorizontalSlider(profile.pullbackDistance, 0f, 0.70f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-5 cm")) profile.pullbackDistance = Mathf.Clamp(profile.pullbackDistance - 0.05f, 0f, 0.70f);
            if (GUILayout.Button("-1 cm")) profile.pullbackDistance = Mathf.Clamp(profile.pullbackDistance - 0.01f, 0f, 0.70f);
            if (GUILayout.Button("0")) profile.pullbackDistance = 0f;
            if (GUILayout.Button("+1 cm")) profile.pullbackDistance = Mathf.Clamp(profile.pullbackDistance + 0.01f, 0f, 0.70f);
            if (GUILayout.Button("+5 cm")) profile.pullbackDistance = Mathf.Clamp(profile.pullbackDistance + 0.05f, 0f, 0.70f);
            GUILayout.EndHorizontal();

            GUI.color = new Color(0.75f, 0.92f, 1f);
            GUILayout.Label($"<b>Armature Asagi Indir (Y): {profile.armatureDropY:F2} m ({profile.armatureDropY * 100f:F0} cm)</b>");
            GUI.color = Color.white;
            profile.armatureDropY = GUILayout.HorizontalSlider(profile.armatureDropY, 0f, 0.80f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-5 cm")) profile.armatureDropY = Mathf.Clamp(profile.armatureDropY - 0.05f, 0f, 0.80f);
            if (GUILayout.Button("-1 cm")) profile.armatureDropY = Mathf.Clamp(profile.armatureDropY - 0.01f, 0f, 0.80f);
            if (GUILayout.Button("0")) profile.armatureDropY = 0f;
            if (GUILayout.Button("+1 cm")) profile.armatureDropY = Mathf.Clamp(profile.armatureDropY + 0.01f, 0f, 0.80f);
            if (GUILayout.Button("+5 cm")) profile.armatureDropY = Mathf.Clamp(profile.armatureDropY + 0.05f, 0f, 0.80f);
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(6);
        GUILayout.Label("<b>--- GECIS HIZLARI ---</b>");
        DrawSlider("Kaldirma Hizi", ref _wallAvoidance.raiseSpeed, 4f, 35f, "F1");
        DrawSlider("Indirme Hizi", ref _wallAvoidance.lowerSpeed, 4f, 35f, "F1");
        if (_wallAvoidance.blockFireWhenNearWall)
        {
            DrawSlider("Ates Engelleme Esigi", ref _wallAvoidance.blockFireThreshold, 0.15f, 0.95f, "F2");
        }
    }

    private void DrawArmatureDepthTab()
    {
        if (_player != null)
        {
            GUILayout.BeginHorizontal();
            DrawWeaponButton(1, "1: Tabanca");
            DrawWeaponButton(2, "2: Pompali");
            DrawWeaponButton(3, "3: Tufek");
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
        }

        GUILayout.Label($"<b>Armatur Z (Iceri/Disari): {armatureDepthOffsetZ:+0.000;-0.000;0.000} m ({armatureDepthOffsetZ * 100f:+0.0;-0.0;0.0} cm)</b>");
        GUI.color = new Color(0.75f, 0.88f, 0.98f);
        GUILayout.Label("(-) Disari / kameraya yakin  |  (+) Iceri / ekrana uzak");
        GUI.color = Color.white;

        armatureDepthOffsetZ = GUILayout.HorizontalSlider(armatureDepthOffsetZ, -0.45f, 0.45f);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("-5 cm")) armatureDepthOffsetZ = Mathf.Clamp(armatureDepthOffsetZ - 0.05f, -0.45f, 0.45f);
        if (GUILayout.Button("-1 cm")) armatureDepthOffsetZ = Mathf.Clamp(armatureDepthOffsetZ - 0.01f, -0.45f, 0.45f);
        if (GUILayout.Button("0")) armatureDepthOffsetZ = 0f;
        if (GUILayout.Button("+1 cm")) armatureDepthOffsetZ = Mathf.Clamp(armatureDepthOffsetZ + 0.01f, -0.45f, 0.45f);
        if (GUILayout.Button("+5 cm")) armatureDepthOffsetZ = Mathf.Clamp(armatureDepthOffsetZ + 0.05f, -0.45f, 0.45f);
        GUILayout.EndHorizontal();

        GUILayout.Space(8);

        if (_wallAvoidance != null)
        {
            bool nextPreview = GUILayout.Toggle(_previewWallRaise, " Duvar Kaldirma Pozunu Onizle (Test)");
            if (nextPreview != _previewWallRaise)
            {
                _hasPendingPreview = true;
                _pendingPreview = nextPreview;
            }
            if (_previewWallRaise && !_wallAvoidance.enableWallAvoidance)
            {
                GUI.color = new Color(1f, 0.82f, 0.35f);
                GUILayout.Label("Not: Duvar Kaldirma Aktif kapali oldugu icin kalkma olmaz.");
                GUI.color = Color.white;
            }
        }

        GUILayout.Space(6);
        GUILayout.Label($"<b>Duvar Pozu Ek Derinlik (Z): {wallRaiseExtraDepthZ:+0.000;-0.000;0.000} m ({wallRaiseExtraDepthZ * 100f:+0.0;-0.0;0.0} cm)</b>");
        GUILayout.BeginHorizontal();
        wallRaiseExtraDepthZ = GUILayout.HorizontalSlider(wallRaiseExtraDepthZ, -0.60f, 0.45f);
        if (GUILayout.Button("0", GUILayout.Width(32))) wallRaiseExtraDepthZ = 0f;
        GUILayout.EndHorizontal();
    }

    private static void DrawSlider(string label, ref float value, float min, float max, string format = "F2", string suffix = "")
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label($"{label}: {value.ToString(format)}{suffix}", GUILayout.Width(195));
        value = GUILayout.HorizontalSlider(value, min, max);
        GUILayout.EndHorizontal();
    }
}
