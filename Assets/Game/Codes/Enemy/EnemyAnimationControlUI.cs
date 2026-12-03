using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyun İçi Düşman Animasyon, Alternatif Seçim, Zamanlama ve Savaş Sınırı Kontrol Merkezi [F4].
/// - Tüm SWAT animasyonlarının süre/hız ayarları ve alternatif klip değiştirme
/// - Yerdeyken / kalkarken / vurulurken ateş ve hareket sınırları
/// - Omuz / Kasık / Bacak / Sakarlık olasılıkları ve Tekme Ragdoll ayarları
/// </summary>
[DisallowMultipleComponent]
public class EnemyAnimationControlUI : MonoBehaviour
{
    private const string PrefsKey = "OVERQUALIFIED_EnemyAnimControl_v1";

    public static EnemyAnimationControlUI Instance { get; private set; }
    public static bool IsMenuOpen => Instance != null && Instance._showMenu;

    [Header("=== MENÜ KONTROLÜ (F4) ===")]
    public KeyCode menuToggleKey = KeyCode.F4;
    public bool enableInGameMenu = true;

    [Serializable]
    public class SettingsData
    {
        // Tab 0: Zamanlama & Hız
        public float targetGetUpDuration = 2.2f;
        public float getUpStartNormalized = 0.0f;
        public float boneBlendDuration = 0.55f;
        public float kickRagdollDuration = 4.0f;
        public float nonKickKnockdownDuration = 2.2f;
        public float groinKnockdownDuration = 3.2f;
        public float animatedFallToRagdollDelay = 0.42f;
        public float groinToRagdollDelay = 0.68f;
        public float hybridDeathAnimDuration = 0.28f;
        public float corpseLifetime = 45f;
        public float locomotionAnimSpeed = 1.0f;
        public float attackAnimSpeed = 1.0f;
        public float hitAnimSpeed = 1.0f;
        public float fallAnimSpeed = 1.0f;
        public float aimSpineYawOffset = 0f;
        public float aimSpinePitchOffset = 0f;
        public float aimSpineRollOffset = 0f;
        public float fireSpineYawOffset = 0f;
        public float fireSpinePitchOffset = 0f;
        public float fireSpineRollOffset = 0f;

        // Agony Crawl (Can Çekişme & Yerde Sürünme)
        public bool useAnimatedAgonyCrawl = true;
        public float agonyCrawlDelay = 2.0f;
        public float agonyCrawlBlendDuration = 0.75f;
        public float agonyCrawlDuration = 4.5f;
        public float agonyCrawlMoveSpeed = 0.35f;
        public float agonyCrawlAnimSpeed = 1.0f;

        // Tab 1: Savaş & Animasyon Sınırları
        public bool enemiesImmortal = false;
        public bool autoRagdollOnAnimatedFall = false;
        public bool blockFireWhileDownedOrGettingUp = true;
        public bool blockMoveWhileGettingUp = true;
        public bool blockFireDuringHitReact = true;
        public bool cancelBurstOnInterrupt = true;
        public bool stopMovingToFire = false;
        public float postGetUpFireDelay = 1.20f;
        public float postGetUpMoveDelay = 0.35f;
        public float postStaggerFireDelay = 0.45f;
        public float staggerDuration = 0.30f;
        public float attackCooldownScale = 1.0f;

        // Tab 2: Olasılık & Tekme
        public bool enableBulletSpecialFallReactions = false;
        public float shoulderFallChance = 0f;
        public float groinReactionChance = 0f;
        public float groinFatalHealthThreshold = 0.45f;
        public float legTripChance = 0f;
        public float clumsySprintTripChance = 0f;
        public float obstacleTripChance = 0f;
        public float specialReactionCooldown = 3.2f;
        public float kickEnemyDamage = 20f;
        public float kickKnockbackForce = 13.5f;
        public float wallSlamBonusDamage = 35f;

        // Tab 3: Animasyon Alternatifleri (15 slotun seçili clip ID'leri; boş = varsayılan)
        public string[] slotClipIds = new string[SwatAnimationLibrary.SlotCount];

        // Tab 4: Kan VFX (CoD Tarzı Modüler Sistem)
        public bool enableBloodVfx = true;
        public bool enableBloodMist = true;
        public float bloodMistRadius = 0.28f;
        public float bloodMistCount = 8f;
        public float bloodMistSize = 0.85f;
        public float bloodMistLifetime = 0.70f;
        public float bloodMistAlpha = 0.78f;
        public float bloodMistSpreadSpeed = 1.6f;
        public bool enableLiquidSpray = true;
        public float liquidSprayScale = 1.0f;
        public bool enableWallDecals = true;
        public float bloodDecalSize = 0.75f;
        public float bloodMaxDecals = 90f;
        public bool enableCorpseBloodPool = true;
    }

    private SettingsData _data = new SettingsData();
    private SwatAnimationLibrary _library;
    private AnimatorOverrideController _sharedOverrideController;

    private bool _showMenu = false;
    private int _selectedTab = 0;
    private Vector2 _scrollPos = Vector2.zero;
    private Rect _windowRect = new Rect(24, 24, 620, 680);

    private string _statusMessage = "";
    private float _statusTimer = 0f;

    private static readonly string[] TabLabels =
    {
        "⏱ Zamanlama",
        "🚧 Sınırlar",
        "🎲 Olasılık",
        "🎬 Test",
        "🩸 Kan VFX",
        "🎯 Silah & Poz"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        if (Instance != null) return;
        EnemyAnimationControlUI existing = FindFirstObjectByType<EnemyAnimationControlUI>();
        if (existing != null) return;

        GameObject go = new GameObject("_EnemyAnimationControlUI");
        go.AddComponent<EnemyAnimationControlUI>();
    }

    public static void OpenMenu()
    {
        if (Instance == null)
        {
            AutoBootstrap();
        }
        Instance?.SetMenuVisible(true);
    }

    public static bool AreEnemiesImmortal
    {
        get
        {
            if (Instance != null) return Instance._data.enemiesImmortal;
            EnemyHealth first = FindFirstObjectByType<EnemyHealth>();
            return first != null && first.isImmortal;
        }
    }

    public static void SetEnemiesImmortal(bool immortal)
    {
        if (Instance == null)
        {
            AutoBootstrap();
        }

        if (Instance != null)
        {
            Instance._data.enemiesImmortal = immortal;
            Instance.ApplySettingsToAllEnemiesAndPlayer();
            Instance.SetStatus(immortal ? "Tüm botlar ÖLÜMSÜZ yapıldı!" : "Bot ölümsüzlüğü kapatıldı.", 2.0f);
            return;
        }

        EnemyHealth[] all = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null) all[i].SetImmortal(immortal);
        }
    }

    public static void GetAimPostureOffsets(out float yaw, out float pitch, out float roll)
    {
        if (Instance != null)
        {
            yaw = Instance._data.aimSpineYawOffset;
            pitch = Instance._data.aimSpinePitchOffset;
            roll = Instance._data.aimSpineRollOffset;
            return;
        }
        yaw = 0f;
        pitch = 0f;
        roll = 0f;
    }

    public static void SetAimPostureOffsets(float yaw, float pitch, float roll)
    {
        if (Instance == null)
        {
            AutoBootstrap();
        }
        if (Instance != null)
        {
            Instance._data.aimSpineYawOffset = Mathf.Clamp(yaw, -90f, 90f);
            Instance._data.aimSpinePitchOffset = Mathf.Clamp(pitch, -45f, 45f);
            Instance._data.aimSpineRollOffset = Mathf.Clamp(roll, -45f, 45f);
            Instance.ApplySettingsToAllEnemiesAndPlayer();
        }
    }

    public static void GetFirePostureOffsets(out float yaw, out float pitch, out float roll)
    {
        if (Instance != null)
        {
            yaw = Instance._data.fireSpineYawOffset;
            pitch = Instance._data.fireSpinePitchOffset;
            roll = Instance._data.fireSpineRollOffset;
            return;
        }
        yaw = 0f;
        pitch = 0f;
        roll = 0f;
    }

    public static void SetFirePostureOffsets(float yaw, float pitch, float roll)
    {
        if (Instance == null)
        {
            AutoBootstrap();
        }
        if (Instance != null)
        {
            Instance._data.fireSpineYawOffset = Mathf.Clamp(yaw, -90f, 90f);
            Instance._data.fireSpinePitchOffset = Mathf.Clamp(pitch, -45f, 45f);
            Instance._data.fireSpineRollOffset = Mathf.Clamp(roll, -45f, 45f);
            Instance.ApplySettingsToAllEnemiesAndPlayer();
        }
    }

    public static void SaveCurrentSettingsStatic()
    {
        if (Instance != null)
        {
            Instance.SaveSettings();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _library = Resources.Load<SwatAnimationLibrary>("Enemies/SwatAnimationLibrary");
        LoadSettings();
        RebuildOverrideController();
        ApplySettingsToAllEnemiesAndPlayer();
    }

    private void OnDestroy()
    {
        EnemyWeaponPoseStudio.CleanupGizmos();
        if (_sharedOverrideController != null)
        {
            Destroy(_sharedOverrideController);
            _sharedOverrideController = null;
        }
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (_statusTimer > 0f)
        {
            _statusTimer = Mathf.Max(0f, _statusTimer - Time.unscaledDeltaTime);
        }

        if (Player1.Instance != null && Player1.Instance.IsDead)
        {
            if (_showMenu) SetMenuVisible(false);
            return;
        }

        if (enableInGameMenu && Input.GetKeyDown(menuToggleKey))
        {
            SetMenuVisible(!_showMenu);
        }
    }

    public void SetMenuVisible(bool visible)
    {
        _showMenu = visible;
        if (_showMenu)
        {
            if (_library == null)
            {
                _library = Resources.Load<SwatAnimationLibrary>("Enemies/SwatAnimationLibrary");
                RebuildOverrideController();
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!WeaponSwaySystem.IsMenuOpen
                 && !WeaponVFXManager.IsMenuOpen
                 && !RifleAnimationTweakUI.IsMenuOpen
                 && !AudioTweakUI.IsMenuOpen
                 && !ArmatureDepthTweakUI.IsMenuOpen
                 && !TuningProfileManager.IsMenuOpen
                 && (EnemyArenaSpawnerUI.Instance == null || !EnemyArenaSpawnerUI.IsMenuOpen)
                 && (Player1.Instance == null || !Player1.Instance.IsDead))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public string ExportToJson() => JsonUtility.ToJson(_data);

    public void ImportFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            SettingsData loaded = JsonUtility.FromJson<SettingsData>(json);
            if (loaded != null) _data = loaded;
        }
        catch
        {
            return;
        }

        if (_data.slotClipIds == null || _data.slotClipIds.Length != SwatAnimationLibrary.SlotCount)
        {
            string[] resized = new string[SwatAnimationLibrary.SlotCount];
            if (_data.slotClipIds != null)
            {
                Array.Copy(_data.slotClipIds, resized, Mathf.Min(_data.slotClipIds.Length, resized.Length));
            }
            _data.slotClipIds = resized;
        }

        RebuildOverrideController();
        ApplySettingsToAllEnemiesAndPlayer();
        PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(_data));
        PlayerPrefs.Save();
    }

    private void LoadSettings()
    {
        string raw = PlayerPrefs.GetString(PrefsKey, "");
        if (!string.IsNullOrEmpty(raw))
        {
            try
            {
                SettingsData loaded = JsonUtility.FromJson<SettingsData>(raw);
                if (loaded != null) _data = loaded;
            }
            catch
            {
                _data = new SettingsData();
            }
        }
        else
        {
            SeedPostureOffsetsFromShooterPrefab(_data);
        }

        const string DelayMigrationKey = "OVERQUALIFIED_AgonyDelay2s_V1";
        if (PlayerPrefs.GetInt(DelayMigrationKey, 0) == 0)
        {
            _data.agonyCrawlDelay = 2.0f;
            PlayerPrefs.SetInt(DelayMigrationKey, 1);
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(_data));
            PlayerPrefs.Save();
        }

        const string SmoothBlendMigrationKey = "OVERQUALIFIED_SmoothRagdollBlend_V1";
        if (PlayerPrefs.GetInt(SmoothBlendMigrationKey, 0) == 0)
        {
            _data.boneBlendDuration = 0.55f;
            _data.agonyCrawlBlendDuration = 0.75f;
            PlayerPrefs.SetInt(SmoothBlendMigrationKey, 1);
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(_data));
            PlayerPrefs.Save();
        }

        if (_data.slotClipIds == null || _data.slotClipIds.Length != SwatAnimationLibrary.SlotCount)
        {
            string[] resized = new string[SwatAnimationLibrary.SlotCount];
            if (_data.slotClipIds != null)
            {
                Array.Copy(_data.slotClipIds, resized, Mathf.Min(_data.slotClipIds.Length, resized.Length));
            }
            _data.slotClipIds = resized;
        }
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(_data));
        PlayerPrefs.Save();
        SetStatus("Tüm ayarlar kalıcı olarak kaydedildi!", 2.4f);
    }

    private static void SeedPostureOffsetsFromShooterPrefab(SettingsData data)
    {
        if (data == null) return;
        GameObject shooterPrefab = Resources.Load<GameObject>("Enemies/SWAT_Shooter");
        if (shooterPrefab == null) return;

        EnemyVisualBridge visual = shooterPrefab.GetComponent<EnemyVisualBridge>();
        if (visual == null) return;

        data.aimSpineYawOffset = visual.aimSpineYawOffset;
        data.aimSpinePitchOffset = visual.aimSpinePitchOffset;
        data.aimSpineRollOffset = visual.aimSpineRollOffset;
        data.fireSpineYawOffset = visual.fireSpineYawOffset;
        data.fireSpinePitchOffset = visual.fireSpinePitchOffset;
        data.fireSpineRollOffset = visual.fireSpineRollOffset;
    }

    private void ResetToDefaults()
    {
        _data = new SettingsData();
        RebuildOverrideController();
        ApplySettingsToAllEnemiesAndPlayer();
        PlayerPrefs.DeleteKey(PrefsKey);
        PlayerPrefs.Save();
        SetStatus("Varsayılan ayarlara dönüldü.", 2.0f);
    }

    private void RebuildOverrideController()
    {
        if (_library == null || _library.baseController == null) return;

        if (_sharedOverrideController == null || _sharedOverrideController.runtimeAnimatorController != _library.baseController)
        {
            if (_sharedOverrideController != null) Destroy(_sharedOverrideController);
            _sharedOverrideController = new AnimatorOverrideController(_library.baseController);
        }

        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(SwatAnimationLibrary.SlotCount);
        _sharedOverrideController.GetOverrides(overrides);

        // Kaynak klip -> hedef seçilen alternatif eşlemesi
        var slotMap = new Dictionary<AnimationClip, AnimationClip>();
        for (int s = 0; s < SwatAnimationLibrary.SlotCount; s++)
        {
            AnimationClip defaultClip = _library.GetSlotDefaultClip(s);
            if (defaultClip == null) continue;

            AnimationClip chosen = _library.GetClipById(_data.slotClipIds[s]);
            slotMap[defaultClip] = chosen != null ? chosen : defaultClip;
        }

        for (int i = 0; i < overrides.Count; i++)
        {
            AnimationClip src = overrides[i].Key;
            if (src != null && slotMap.TryGetValue(src, out AnimationClip replacement))
            {
                overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(src, replacement);
            }
        }

        _sharedOverrideController.ApplyOverrides(overrides);
    }

    public void ApplySettingsToAllEnemiesAndPlayer()
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null)
            {
                ApplySettingsToEnemy(enemies[i].gameObject);
            }
        }

        if (PlayerKickController.Instance != null)
        {
            PlayerKickController.Instance.enemyDamage = _data.kickEnemyDamage;
            PlayerKickController.Instance.enemyKnockbackForce = _data.kickKnockbackForce;
            PlayerKickController.Instance.enemyRagdollDuration = _data.kickRagdollDuration;
        }

        EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
        if (blood != null)
        {
            blood.enableBloodVfx = _data.enableBloodVfx;
            blood.enableBloodMist = _data.enableBloodMist;
            blood.mistRadius = _data.bloodMistRadius;
            blood.mistCount = Mathf.Max(1, Mathf.RoundToInt(_data.bloodMistCount));
            blood.mistSize = _data.bloodMistSize;
            blood.mistLifetime = _data.bloodMistLifetime;
            blood.mistAlpha = _data.bloodMistAlpha;
            blood.mistSpreadSpeed = _data.bloodMistSpreadSpeed;
            blood.enableLiquidSpray = _data.enableLiquidSpray;
            blood.liquidSprayScale = _data.liquidSprayScale;
            blood.enableWallDecals = _data.enableWallDecals;
            blood.decalSize = _data.bloodDecalSize;
            blood.maxDecals = Mathf.Max(10, Mathf.RoundToInt(_data.bloodMaxDecals));
            blood.enableCorpseBloodPool = _data.enableCorpseBloodPool;
        }
    }

    public void ApplySettingsToEnemy(GameObject enemyGo)
    {
        if (enemyGo == null) return;

        EnemyVisualBridge visual = enemyGo.GetComponent<EnemyVisualBridge>();
        if (visual != null)
        {
            if (_sharedOverrideController != null)
            {
                visual.ApplyAnimatorOverride(_sharedOverrideController);
            }
            visual.ApplyAnimationSpeeds(
                _data.locomotionAnimSpeed,
                _data.attackAnimSpeed,
                _data.hitAnimSpeed,
                _data.fallAnimSpeed);
            visual.ApplyAimPostureOffsets(
                _data.aimSpineYawOffset,
                _data.aimSpinePitchOffset,
                _data.aimSpineRollOffset);
            visual.ApplyFirePostureOffsets(
                _data.fireSpineYawOffset,
                _data.fireSpinePitchOffset,
                _data.fireSpineRollOffset);
        }

        EnemyRagdollController rag = enemyGo.GetComponent<EnemyRagdollController>();
        if (rag != null)
        {
            rag.defaultKnockdownDuration = _data.kickRagdollDuration;
            rag.targetGetUpDuration = _data.targetGetUpDuration;
            rag.getUpStartNormalized = _data.getUpStartNormalized;
            rag.boneBlendDuration = _data.boneBlendDuration;
            rag.postGetUpFireDelay = _data.postGetUpFireDelay;
            rag.postGetUpMoveDelay = _data.postGetUpMoveDelay;
            rag.wallSlamBonusDamage = _data.wallSlamBonusDamage;
            rag.useAnimatedAgonyCrawl = _data.useAnimatedAgonyCrawl;
            rag.agonyCrawlDelay = _data.agonyCrawlDelay;
            rag.agonyCrawlBlendDuration = _data.agonyCrawlBlendDuration;
            rag.agonyCrawlDuration = _data.agonyCrawlDuration;
            rag.agonyCrawlMoveSpeed = _data.agonyCrawlMoveSpeed;
            rag.agonyCrawlAnimSpeed = _data.agonyCrawlAnimSpeed;
        }

        EnemyHealth health = enemyGo.GetComponent<EnemyHealth>();
        if (health != null)
        {
            health.SetImmortal(_data.enemiesImmortal);
            health.enableBulletSpecialFallReactions = _data.enableBulletSpecialFallReactions;
            health.autoRagdollOnAnimatedFall = _data.autoRagdollOnAnimatedFall;
            health.shoulderFallChance = _data.shoulderFallChance;
            health.groinReactionChance = _data.groinReactionChance;
            health.groinFatalHealthThreshold = _data.groinFatalHealthThreshold;
            health.legTripChance = _data.legTripChance;
            health.specialReactionCooldown = _data.specialReactionCooldown;
            health.animatedFallToRagdollDelay = _data.animatedFallToRagdollDelay;
            health.groinToRagdollDelay = _data.groinToRagdollDelay;
            health.hybridDeathAnimDuration = _data.hybridDeathAnimDuration;
            health.corpseLifetime = _data.corpseLifetime;
            health.nonKickKnockdownDuration = _data.nonKickKnockdownDuration;
            health.groinKnockdownDuration = _data.groinKnockdownDuration;
        }

        EnemyAI ai = enemyGo.GetComponent<EnemyAI>();
        if (ai != null)
        {
            ai.blockFireWhileDownedOrGettingUp = _data.blockFireWhileDownedOrGettingUp;
            ai.blockMoveWhileGettingUp = _data.blockMoveWhileGettingUp;
            ai.blockFireDuringHitReact = _data.blockFireDuringHitReact;
            ai.cancelBurstOnInterrupt = _data.cancelBurstOnInterrupt;
            ai.stopMovingToFire = _data.stopMovingToFire;
            ai.postGetUpFireDelay = _data.postGetUpFireDelay;
            ai.postGetUpMoveDelay = _data.postGetUpMoveDelay;
            ai.postStaggerFireDelay = _data.postStaggerFireDelay;
            ai.staggerDuration = _data.staggerDuration;
            ai.attackCooldownScale = _data.attackCooldownScale;
            ai.clumsySprintTripChance = _data.clumsySprintTripChance;
            ai.obstacleTripChance = _data.obstacleTripChance;
        }

        EnemyWeaponPoseStudio.ApplySavedCalibrationToEnemy(enemyGo);
    }

    private void OnGUI()
    {
        if (!_showMenu || !enableInGameMenu) return;

        float maxH = Mathf.Max(420f, Screen.height - 32f);
        float maxW = Mathf.Max(520f, Screen.width - 32f);
        _windowRect.width = Mathf.Min(740f, maxW);
        _windowRect.height = Mathf.Min(700f, maxH);
        _windowRect.x = Mathf.Clamp(_windowRect.x, 12f, Mathf.Max(12f, Screen.width - _windowRect.width - 12f));
        _windowRect.y = Mathf.Clamp(_windowRect.y, 12f, Mathf.Max(12f, Screen.height - _windowRect.height - 12f));

        GUI.backgroundColor = new Color(0.10f, 0.12f, 0.16f, 0.97f);
        _windowRect = GUI.Window(995, _windowRect, DrawWindow, "🎛️ DÜŞMAN ANİMASYON, SÜRE & SINIR KONTROLÜ [F4]");
    }

    private void DrawWindow(int id)
    {
        GUILayout.Space(4);
        GUI.backgroundColor = new Color(0.24f, 0.30f, 0.40f);
        int nextTab = GUILayout.Toolbar(_selectedTab, TabLabels, GUILayout.Height(30));
        if (nextTab != _selectedTab)
        {
            _selectedTab = nextTab;
            _scrollPos = Vector2.zero;
        }

        GUILayout.Space(6);
        _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

        bool dirty = false;
        switch (_selectedTab)
        {
            case 0:
                dirty = DrawTimingsTab();
                break;
            case 1:
                dirty = DrawLimitsTab();
                break;
            case 2:
                dirty = DrawProbabilitiesTab();
                break;
            case 3:
                dirty = DrawAlternativesAndTestTab();
                break;
            case 4:
                dirty = DrawBloodVfxTab();
                break;
            case 5:
                EnemyWeaponPoseStudio.DrawStudioTab(SetStatus);
                break;
        }

        if (dirty)
        {
            ApplySettingsToAllEnemiesAndPlayer();
        }

        GUILayout.EndScrollView();

        if (_statusTimer > 0f && !string.IsNullOrEmpty(_statusMessage))
        {
            GUI.color = new Color(0.55f, 0.96f, 0.65f);
            GUILayout.Label($"<b>{_statusMessage}</b>");
            GUI.color = Color.white;
        }

        GUILayout.Space(4);
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.24f, 0.72f, 0.44f);
        if (GUILayout.Button("💾 Kaydet (Kalıcı)", GUILayout.Height(30)))
        {
            SaveSettings();
        }
        GUI.backgroundColor = new Color(0.75f, 0.42f, 0.25f);
        if (GUILayout.Button("↺ Varsayılanlar", GUILayout.Height(30)))
        {
            ResetToDefaults();
        }
        GUI.backgroundColor = Color.white;
        if (GUILayout.Button("Kapat [F4]", GUILayout.Height(30)))
        {
            SetMenuVisible(false);
        }
        GUILayout.EndHorizontal();

        GUI.DragWindow(new Rect(0, 0, 10000, 26));
    }

    private bool DrawTimingsTab()
    {
        bool changed = false;
        DrawSectionHeader("CAN ÇEKİŞME & SÜRÜNME (AGONY CRAWL)");
        changed |= DrawToggle("Animasyonlu Sürünme (Crawl Backwards / Zombie Crawl)", ref _data.useAnimatedAgonyCrawl);
        changed |= DrawSlider("Yere Devrildikten Sonra Bekleme Süresi (sn)", ref _data.agonyCrawlDelay, 0.0f, 4.0f, "F2");
        changed |= DrawSlider("Ragdoll → Sürünme Yumuşak Geçiş (sn)", ref _data.agonyCrawlBlendDuration, 0.15f, 2.0f, "F2");
        changed |= DrawSlider("Sürünme Süresi → Ragdoll'a Salma (sn)", ref _data.agonyCrawlDuration, 1.0f, 15.0f, "F2");
        changed |= DrawSlider("Sürünme Yerde İlerleme Hızı (m/s)", ref _data.agonyCrawlMoveSpeed, 0.0f, 1.5f, "F2");
        changed |= DrawSlider("Sürünme Animasyon Hızı", ref _data.agonyCrawlAnimSpeed, 0.4f, 2.0f, "F2");

        GUILayout.Space(8);
        DrawSectionHeader("YERDEN KALKMA VE RAGDOLL SÜRELERİ");
        changed |= DrawSlider("Yerden Kalkma Hedef Süresi (sn)", ref _data.targetGetUpDuration, 0.6f, 6.0f, "F2");
        changed |= DrawSlider("Kalkma Başlangıç Karesi (Intro Atlama %)", ref _data.getUpStartNormalized, 0.0f, 0.45f, "P0");
        changed |= DrawSlider("Ragdoll → Kalkma Yumuşak Geçiş (sn)", ref _data.boneBlendDuration, 0.10f, 1.50f, "F2");
        changed |= DrawSlider("Tekme Sonrası Yerde Kalma Süresi (sn)", ref _data.kickRagdollDuration, 0.5f, 8.0f, "F2");
        changed |= DrawSlider("Mermi Düşüşü Yerde Kalma Süresi (sn)", ref _data.nonKickKnockdownDuration, 0.5f, 6.0f, "F2");
        changed |= DrawSlider("Kasık Darbesi Baygınlık Süresi (sn)", ref _data.groinKnockdownDuration, 0.5f, 6.0f, "F2");
        changed |= DrawSlider("Ceset Sahnede Kalma Süresi (0=Sonsuz)", ref _data.corpseLifetime, 0f, 180f, "F0");

        GUILayout.Space(8);
        DrawSectionHeader("ANİMASYON → RAGDOLL GEÇİŞ GECİKMELERİ");
        changed |= DrawSlider("Omuz/Bacak Düşüş → Ragdoll (sn)", ref _data.animatedFallToRagdollDelay, 0.15f, 2.0f, "F2");
        changed |= DrawSlider("Kasık Tepkisi → Ragdoll (sn)", ref _data.groinToRagdollDelay, 0.20f, 2.5f, "F2");
        changed |= DrawSlider("Hibrit Ölüm Animasyon Süresi (sn)", ref _data.hybridDeathAnimDuration, 0.10f, 1.5f, "F2");

        GUILayout.Space(8);
        DrawSectionHeader("ANİMASYON OYNATMA HIZLARI");
        changed |= DrawSlider("Yürüme / Koşma Animasyon Hızı", ref _data.locomotionAnimSpeed, 0.4f, 2.0f, "F2");
        changed |= DrawSlider("Ateş / Yakın Saldırı Hızı", ref _data.attackAnimSpeed, 0.5f, 2.5f, "F2");
        changed |= DrawSlider("Vurulma (Hit) Tepki Hızı", ref _data.hitAnimSpeed, 0.5f, 2.5f, "F2");
        changed |= DrawSlider("Düşüş (Omuz/Bacak/Kasık) Hızı", ref _data.fallAnimSpeed, 0.5f, 2.5f, "F2");

        return changed;
    }

    private bool DrawLimitsTab()
    {
        bool changed = false;
        DrawSectionHeader("ANİMASYON VE DURUM SINIRLARI (KİLİTLER)");
        changed |= DrawToggle("🤖 Tüm Botlar Ölümsüz (Hasar/Kan Alır Ama Ölmez)", ref _data.enemiesImmortal);
        changed |= DrawToggle("Düşüş Animasyonlarında (Omuz/Bacak/Kasık) Otomatik Ragdoll", ref _data.autoRagdollOnAnimatedFall);
        changed |= DrawToggle("Yerdeyken / Kalkarken Ateş Etmeyi Engelle", ref _data.blockFireWhileDownedOrGettingUp);
        changed |= DrawToggle("Yerden Kalkarken Yürüme / Kaymayı Engelle", ref _data.blockMoveWhileGettingUp);
        changed |= DrawToggle("Vurulma (Hit) Animasyonunda Ateşi Kes", ref _data.blockFireDuringHitReact);
        changed |= DrawToggle("Sendeleme / Düşüşte Aktif Mermi Serisini İptal Et", ref _data.cancelBurstOnInterrupt);
        changed |= DrawToggle("Ateş Ederken Durarak Sık (Stop Moving To Fire)", ref _data.stopMovingToFire);

        GUILayout.Space(8);
        DrawSectionHeader("TEPKİ SONRASI BEKLEME SÜRELERİ");
        changed |= DrawSlider("Kalktıktan Sonra Ateş Bekleme Süresi (sn)", ref _data.postGetUpFireDelay, 0.0f, 4.0f, "F2");
        changed |= DrawSlider("Kalktıktan Sonra Hareket Bekleme Süresi (sn)", ref _data.postGetUpMoveDelay, 0.0f, 2.5f, "F2");
        changed |= DrawSlider("Sendelemeden Sonra Ateş Bekleme Süresi (sn)", ref _data.postStaggerFireDelay, 0.0f, 2.5f, "F2");
        changed |= DrawSlider("Sendeleme (Stagger) Süresi (sn)", ref _data.staggerDuration, 0.10f, 1.5f, "F2");
        changed |= DrawSlider("Saldırı Bekleme (Cooldown) Çarpanı", ref _data.attackCooldownScale, 0.4f, 2.5f, "F2");

        return changed;
    }

    private bool DrawProbabilitiesTab()
    {
        bool changed = false;
        DrawSectionHeader("BÖLGESEL VURUŞ & SAKARLIK OLASILIKLARI");
        changed |= DrawToggle("Mermiyle Yere Düşme / Kasık Animasyonları Aktif", ref _data.enableBulletSpecialFallReactions);
        changed |= DrawSlider("Omuza Mermi → Düşüş Olasılığı", ref _data.shoulderFallChance, 0f, 1f, "P0");
        changed |= DrawSlider("Kasığa Vuruş → Tepki Olasılığı", ref _data.groinReactionChance, 0f, 1f, "P0");
        changed |= DrawSlider("Kasık Ölüm Can Eşiği (Altındaysa Ölür)", ref _data.groinFatalHealthThreshold, 0f, 1f, "P0");
        changed |= DrawSlider("Bacağa Mermi → Takılıp Düşme Olasılığı", ref _data.legTripChance, 0f, 1f, "P0");
        changed |= DrawSlider("Koşarken Kendiliğinden Sakarlık (sn)", ref _data.clumsySprintTripChance, 0f, 0.5f, "P0");
        changed |= DrawSlider("Yerdeki Ceset / Prop Üstüne Takılma", ref _data.obstacleTripChance, 0f, 1f, "P0");
        changed |= DrawSlider("Özel Düşüşler Arası Bekleme (Cooldown sn)", ref _data.specialReactionCooldown, 0.5f, 10.0f, "F1");

        GUILayout.Space(8);
        DrawSectionHeader("TEKME & DUVARA ÇARPMA DENGESİ");
        changed |= DrawSlider("Tekme Temel Hasarı", ref _data.kickEnemyDamage, 5f, 100f, "F0");
        changed |= DrawSlider("Tekme Savurma Gücü", ref _data.kickKnockbackForce, 4f, 28f, "F1");
        changed |= DrawSlider("Duvara Çarpma (Wall-Splat) Ekstra Hasarı", ref _data.wallSlamBonusDamage, 0f, 100f, "F0");

        return changed;
    }

    private bool DrawBloodVfxTab()
    {
        bool changed = false;

        DrawSectionHeader("GENEL KAN SİSTEMİ (COD TARZI)");
        changed |= DrawToggle("Kan VFX Aktif (Kapatılırsa eski kıvılcıma döner)", ref _data.enableBloodVfx);
        changed |= DrawToggle("🤖 Tüm Botlar Ölümsüz (Test İçin Ölmez)", ref _data.enemiesImmortal);

        GUILayout.Space(8);
        DrawSectionHeader("KAN DUMANI (WARFX MİST & KÜRE YARIÇAPI)");
        changed |= DrawToggle("Kan Dumanı (Süblimleşen Sis) Aktif", ref _data.enableBloodMist);
        changed |= DrawSlider("Küre Yarıçapı (Radius - m)", ref _data.bloodMistRadius, 0.02f, 1.50f, "F2");
        changed |= DrawSlider("Duman Parçacık Yoğunluğu (Adet)", ref _data.bloodMistCount, 1f, 30f, "F0");
        changed |= DrawSlider("Duman Boyutu (Scale)", ref _data.bloodMistSize, 0.20f, 2.50f, "F2");
        changed |= DrawSlider("Duman Ömrü (sn)", ref _data.bloodMistLifetime, 0.15f, 2.00f, "F2");
        changed |= DrawSlider("Duman Opaklığı (Alpha)", ref _data.bloodMistAlpha, 0.05f, 1.00f, "F2");
        changed |= DrawSlider("Duman Yayılma Hızı", ref _data.bloodMistSpreadSpeed, 0.10f, 5.00f, "F2");

        GUILayout.Space(8);
        DrawSectionHeader("SIVI SIÇRAMA, DUVAR LEKESİ & KAN GÖLÜ");
        changed |= DrawToggle("Sıvı Kan Damla Sıçraması Aktif", ref _data.enableLiquidSpray);
        changed |= DrawSlider("Sıvı Sıçrama Ölçeği", ref _data.liquidSprayScale, 0.20f, 2.50f, "F2");
        changed |= DrawToggle("Duvar & Zemin Islak Kan Lekeleri", ref _data.enableWallDecals);
        changed |= DrawSlider("Leke / Havuz Boyutu", ref _data.bloodDecalSize, 0.20f, 2.50f, "F2");
        changed |= DrawSlider("Maksimum Leke Havuzu (Adet)", ref _data.bloodMaxDecals, 10f, 200f, "F0");
        changed |= DrawToggle("Ölü Ceset Altında Büyüyen Kan Gölü", ref _data.enableCorpseBloodPool);

        GUILayout.Space(10);
        DrawSectionHeader("CANLI TEST");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("🩸 Önde Test Patlaması", GUILayout.Height(28)))
        {
            EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
            Camera cam = Camera.main;
            Vector3 origin = cam != null ? cam.transform.position : Vector3.up * 1.5f;
            Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
            blood.SpawnHitBlood(origin + fwd * 2.4f, -fwd, fwd, true, 0, true);
            SetStatus("Test kan patlaması üretildi.", 1.5f);
        }
        if (GUILayout.Button("🧹 Kan Lekelerini Temizle", GUILayout.Height(28)))
        {
            EnemyBloodVFXSystem.EnsureInstance()?.ClearAllDecals();
            SetStatus("Tüm kan lekeleri temizlendi.", 1.5f);
        }
        GUILayout.EndHorizontal();

        return changed;
    }

    private bool DrawAlternativesAndTestTab()
    {
        bool changed = false;

        DrawSectionHeader("SAHNEDEKİ TÜM DÜŞMANLARDA CANLI TEST");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("🦵 Tekme Ragdoll", GUILayout.Height(26))) TestAllEnemies("kick");
        if (GUILayout.Button("💥 Omuz Düşüş", GUILayout.Height(26))) TestAllEnemies("shoulder");
        if (GUILayout.Button("🦶 Bacak Takıl", GUILayout.Height(26))) TestAllEnemies("leg");
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("🥜 Kasık Tepki", GUILayout.Height(26))) TestAllEnemies("groin");
        if (GUILayout.Button("💢 Hit Tepki", GUILayout.Height(26))) TestAllEnemies("hit");
        if (GUILayout.Button("🧍 Hepsini Kaldır", GUILayout.Height(26))) TestAllEnemies("stand");
        GUILayout.EndHorizontal();

        GUILayout.Space(8);
        DrawSectionHeader("CANLI DURUM MONİTÖRÜ");
        EnemyAI[] ais = FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        if (ais.Length == 0)
        {
            GUILayout.Label("<color=#AAAAAA>Sahnede aktif düşman yok. [F7] ile düşman indir.</color>");
        }
        else
        {
            int shown = Mathf.Min(ais.Length, 6);
            for (int i = 0; i < shown; i++)
            {
                EnemyAI ai = ais[i];
                if (ai == null) continue;
                EnemyRagdollController rag = ai.GetComponent<EnemyRagdollController>();
                EnemyVisualBridge vis = ai.GetComponent<EnemyVisualBridge>();
                string ragTxt = rag != null ? rag.State.ToString() : "Yok";
                string animTxt = vis != null ? vis.GetActiveAnimDebugLabel() : "?";
                float fireLock = ai.FireBlockedRemaining;
                string lockTxt = fireLock > 0.01f ? $" | Ateş Kilit: {fireLock:F1}s" : "";
                GUILayout.Label($"• <b>{ai.gameObject.name}</b>: AI={ai.CurrentState} | Rag={ragTxt} | Anim={animTxt}{lockTxt}");
            }
        }

        GUILayout.Space(8);
        DrawSectionHeader("ANİMASYON ALTERNATİFLERİ (27 KLİP ARASINDAN SEÇ)");
        if (_library == null || _library.allClips == null || _library.allClips.Length == 0)
        {
            GUILayout.Label("<color=#FF8866>SwatAnimationLibrary bulunamadı! Unity üst menüden Tools → OVERQUALIFIED → Setup SWAT Enemies çalıştır.</color>");
            return changed;
        }

        for (int s = 0; s < SwatAnimationLibrary.SlotCount; s++)
        {
            AnimationClip defClip = _library.GetSlotDefaultClip(s);
            string currentId = _data.slotClipIds[s];
            AnimationClip activeClip = !string.IsNullOrEmpty(currentId) ? _library.GetClipById(currentId) : defClip;
            if (activeClip == null) activeClip = defClip;

            string activeName = _library.GetDisplayNameForClip(activeClip);
            float activeLen = activeClip != null ? activeClip.length : 0f;

            GUILayout.BeginHorizontal("box");
            GUILayout.Label($"<b>{SwatAnimationLibrary.SlotNames[s]}</b>\n<color=#88DDFF>{activeName}</color> <color=#AAAAAA>({activeLen:F2}s)</color>", GUILayout.Width(315));

            GUI.backgroundColor = new Color(0.28f, 0.42f, 0.62f);
            if (GUILayout.Button("◀ Önerilen", GUILayout.Width(82), GUILayout.Height(32)))
            {
                CycleSlotClip(s, -1, sameCategoryOnly: true);
                changed = true;
            }
            if (GUILayout.Button("Önerilen ▶", GUILayout.Width(82), GUILayout.Height(32)))
            {
                CycleSlotClip(s, +1, sameCategoryOnly: true);
                changed = true;
            }
            GUI.backgroundColor = new Color(0.42f, 0.36f, 0.56f);
            if (GUILayout.Button("Tümü ▶", GUILayout.Width(64), GUILayout.Height(32)))
            {
                CycleSlotClip(s, +1, sameCategoryOnly: false);
                changed = true;
            }
            GUI.backgroundColor = new Color(0.45f, 0.45f, 0.48f);
            if (GUILayout.Button("↺", GUILayout.Width(28), GUILayout.Height(32)))
            {
                _data.slotClipIds[s] = "";
                RebuildOverrideController();
                changed = true;
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();
        }

        return changed;
    }

    private void CycleSlotClip(int slotIndex, int delta, bool sameCategoryOnly)
    {
        if (_library == null || _library.allClips == null || _library.allClips.Length == 0) return;

        string targetCat = SwatAnimationLibrary.SlotCategories[slotIndex];
        var pool = new List<SwatAnimationLibrary.ClipEntry>();
        for (int i = 0; i < _library.allClips.Length; i++)
        {
            if (_library.allClips[i].clip == null) continue;
            if (!sameCategoryOnly || _library.allClips[i].category == targetCat)
            {
                pool.Add(_library.allClips[i]);
            }
        }

        if (pool.Count == 0) return;

        AnimationClip currentClip = _library.GetClipById(_data.slotClipIds[slotIndex]);
        if (currentClip == null) currentClip = _library.GetSlotDefaultClip(slotIndex);
        int curIdx = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i].clip == currentClip)
            {
                curIdx = i;
                break;
            }
        }

        int nextIdx = (curIdx + delta + pool.Count) % pool.Count;
        _data.slotClipIds[slotIndex] = pool[nextIdx].id;
        RebuildOverrideController();
        SetStatus($"{SwatAnimationLibrary.SlotNames[slotIndex]} → {pool[nextIdx].displayName}", 2.0f);
    }

    private void TestAllEnemies(string action)
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        int affected = 0;
        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyHealth eh = enemies[i];
            if (eh == null || eh.IsDead) continue;

            EnemyRagdollController rag = eh.GetComponent<EnemyRagdollController>();
            switch (action)
            {
                case "kick":
                    if (rag != null && rag.HasRagdollSetup)
                    {
                        Vector3 push = -eh.transform.forward * _data.kickKnockbackForce + Vector3.up * 2.5f;
                        rag.EnterRagdollKnockdown(push, eh.transform.position + Vector3.up * 0.9f, _data.kickRagdollDuration, true);
                        affected++;
                    }
                    break;
                case "shoulder":
                    eh.TriggerTestShoulderFall();
                    affected++;
                    break;
                case "leg":
                    eh.TriggerExternalTripFall(eh.transform.forward);
                    affected++;
                    break;
                case "groin":
                    eh.TriggerTestGroinHit();
                    affected++;
                    break;
                case "hit":
                    eh.TriggerTestHitReact(0);
                    affected++;
                    break;
                case "stand":
                    if (rag != null)
                    {
                        rag.ForceStandUpNow();
                        affected++;
                    }
                    break;
            }
        }
        SetStatus($"Test '{action}' → {affected} düşmana uygulandı.", 2.0f);
    }

    private static void DrawSectionHeader(string title)
    {
        GUI.color = new Color(0.55f, 0.85f, 1.0f);
        GUILayout.Label($"<b>▸ {title}</b>");
        GUI.color = Color.white;
    }

    private static bool DrawSlider(string label, ref float value, float min, float max, string format)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(315));
        float next = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(195));
        string valText = format == "P0" ? $"{next * 100f:F0}%" : next.ToString(format);
        GUILayout.Label(valText, GUILayout.Width(65));
        GUILayout.EndHorizontal();

        if (!Mathf.Approximately(next, value))
        {
            value = next;
            return true;
        }
        return false;
    }

    private static bool DrawToggle(string label, ref bool value)
    {
        bool next = GUILayout.Toggle(value, "  " + label, GUILayout.Height(22));
        if (next != value)
        {
            value = next;
            return true;
        }
        return false;
    }

    private void SetStatus(string msg, float dur)
    {
        _statusMessage = msg;
        _statusTimer = dur;
    }
}
