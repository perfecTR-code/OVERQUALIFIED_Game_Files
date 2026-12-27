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
        public bool randomizeAgonyCrawlDuration = true;
        public float agonyCrawlMinDuration = 2.6f;
        public float agonyCrawlDuration = 8.0f;
        public float agonySuddenDeathChance = 0.45f;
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

        // Tab 4: Kan VFX (CoD & RVFX Modüler Kontrol Merkezi)
        public bool enableBloodVfx = true;
        public bool hasRvfxBloodV2 = true;
        public bool hasBloodBoostV4 = true;
        public bool hasGoreAgonyV5 = true;
        public bool hasBodyWoundsV6 = true;
        public float bloodDarkness = 0.58f;
        public float bloodSmoothness = 0.90f;
        public float globalBloodIntensity = 1.45f;

        public bool enableBloodMist = true;
        public float bloodMistRadius = 0.28f;
        public float bloodMistCount = 11f;
        public float bloodMistSize = 1.00f;
        public float bloodMistLifetime = 0.70f;
        public float bloodMistAlpha = 0.86f;
        public float bloodMistSpreadSpeed = 1.6f;
        public bool hasMistColorLightnessV8 = true;
        public float bloodMistColorLightness = 0.45f;

        public bool enableLiquidSpray = true;
        public float liquidSprayScale = 1.20f;
        public int pistolSplashStyle = 1;
        public float pistolSplashScale = 1.00f;
        public int rifleSplashStyle = 3;
        public float rifleSplashScale = 1.22f;
        public int shotgunSplashStyle = 6;
        public float shotgunSplashScale = 1.65f;
        public int headshotKillSplashStyle = 6;
        public float headshotKillSplashScale = 1.55f;
        public bool enableRvfxGutChunks = true;

        public bool enableWallDecals = true;
        public bool hasCsSprayBloodV3 = true;
        public int impactDecalStyle = 0;
        public float bloodDecalSize = 1.12f;
        public float impactWallSplatterCount = 4f;
        public float wallSprayMistStrength = 1.05f;
        public float impactFloorSplatterCount = 4f;
        public float bloodMaxDecals = 140f;
        public bool hasPerfOptV8 = false;
        public bool enableCorpseBloodPool = true;
        public int corpsePoolStyle = 3;
        public float corpsePoolSize = 1.70f;
        public bool enableCrawlBloodTrail = true;
        public float crawlBloodIntensity = 1.50f;
        public bool enableWallSplatBlood = true;
        public float wallSplatScale = 1.90f;

        public bool enablePlayerBloodyFootprints = true;
        public bool enableEnemyBloodyFootprints = true;
        public float bloodyFootprintSteps = 8f;
        public float footprintSize = 0.32f;

        public float severedLimbBleedDuration = 11.5f;
        public bool bleedOnlyWhenCameraSees = true;
        public float bleedVisibleMaxDistance = 20.0f;

        public bool enableBodyWounds = true;
        public float bodyWoundSize = 1.0f;
        public float maxWoundsPerEnemy = 16f;

        public bool hasGoreScaleV7 = true;
        public float goreDamagedHeadScale = 1.0f;
        public float goreSeveredArmScale = 1.0f;
        public float goreSeveredLegScale = 1.0f;
        public float goreStumpMeatScale = 1.0f;
        public float goreStumpBoneScale = 1.0f;
        public float goreExplosionGibScale = 1.0f;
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
    private string _startupBaselineJson = "";
    private OnGuiRelay _guiRelay;
    private EnemyAI[] _cachedSceneAis;
    private float _nextSceneAiRefreshTime;
    private float _lastBloodDarkness = -1f;
    private float _lastBloodSmoothness = -1f;

    private static readonly GoreSlotType[] s_SlotsHead = { GoreSlotType.DamagedHeadReplacement, GoreSlotType.HeadshotGibs };
    private static readonly GoreSlotType[] s_SlotsNeck = { GoreSlotType.NeckStumpMeat, GoreSlotType.NeckBoneTip };
    private static readonly GoreSlotType[] s_SlotsUpperArm = { GoreSlotType.SeveredUpperArm, GoreSlotType.ArmStumpMeat, GoreSlotType.ArmBoneTip };
    private static readonly GoreSlotType[] s_SlotsLowerArm = { GoreSlotType.SeveredLowerArmOrHand, GoreSlotType.ArmStumpMeat, GoreSlotType.ArmBoneTip };
    private static readonly GoreSlotType[] s_SlotsUpperLeg = { GoreSlotType.SeveredUpperLeg, GoreSlotType.LegStumpMeat, GoreSlotType.LegBoneTip };
    private static readonly GoreSlotType[] s_SlotsLowerLeg = { GoreSlotType.SeveredLowerLegOrFoot, GoreSlotType.LegStumpMeat, GoreSlotType.LegBoneTip };
    private static readonly GoreSlotType[] s_SlotsTorso =
    {
        GoreSlotType.ExplosionSkull,
        GoreSlotType.ExplosionJaw,
        GoreSlotType.ExplosionRibcage,
        GoreSlotType.ExplosionPelvis,
        GoreSlotType.ExplosionLongBones,
        GoreSlotType.ExplosionMeatChunks,
        GoreSlotType.ExplosionFloorHeaps
    };

    private static readonly string[] TabLabels =
    {
        "⏱ Zamanlama",
        "🚧 Sınırlar",
        "🎲 Olasılık",
        "🎬 Test",
        "🩸 Kan VFX",
        "🎯 Silah & Poz",
        "🦴 Gore Haritası"
    };

    private enum GoreBodyRegion
    {
        Head = 0,
        Neck = 1,
        LeftUpperArm = 2,
        LeftLowerArmOrHand = 3,
        RightUpperArm = 4,
        RightLowerArmOrHand = 5,
        TorsoExplosion = 6,
        LeftUpperLeg = 7,
        LeftLowerLegOrFoot = 8,
        RightUpperLeg = 9,
        RightLowerLegOrFoot = 10
    }

    private GoreBodyRegion _selectedGoreRegion = GoreBodyRegion.RightLowerLegOrFoot;
    private int _selectedSubSlotIdx = 0;
    private int _selectedCatalogCatIdx = 0;
    private Vector2 _goreCatalogScroll = Vector2.zero;
    private bool _clickMapInstantSever = false;
    private bool _showGoreCatalogPicker = false;

    private static readonly string[] GoreCatalogCategoryFilters =
    {
        "Tümü",
        "Özel Kafalar",
        "Erkek Uzuv",
        "İskelet",
        "Et Yığını",
        "Kadın Uzuv"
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
        _guiRelay = OnGuiRelay.Create(gameObject, DrawGuiInternal, true);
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
        if (_guiRelay != null) _guiRelay.SetActive(_showMenu && enableInGameMenu);
        if (_showMenu)
        {
            _nextSceneAiRefreshTime = 0f;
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
        SanitizeRvfxBloodSettings();
        ApplySettingsToAllEnemiesAndPlayer();
        PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(_data));
        PlayerPrefs.Save();
    }

    private void SanitizeRvfxBloodSettings()
    {
        if (!_data.hasRvfxBloodV2)
        {
            SettingsData defaults = new SettingsData();
            _data.hasRvfxBloodV2 = true;
            _data.hasBloodBoostV4 = true;
            _data.hasGoreAgonyV5 = true;
            _data.hasBodyWoundsV6 = true;
            _data.hasMistColorLightnessV8 = true;
            _data.bloodMistColorLightness = defaults.bloodMistColorLightness;
            _data.bloodDarkness = defaults.bloodDarkness;
            _data.bloodSmoothness = defaults.bloodSmoothness;
            _data.globalBloodIntensity = defaults.globalBloodIntensity;
            _data.pistolSplashStyle = defaults.pistolSplashStyle;
            _data.pistolSplashScale = defaults.pistolSplashScale;
            _data.rifleSplashStyle = defaults.rifleSplashStyle;
            _data.rifleSplashScale = defaults.rifleSplashScale;
            _data.shotgunSplashStyle = defaults.shotgunSplashStyle;
            _data.shotgunSplashScale = defaults.shotgunSplashScale;
            _data.headshotKillSplashStyle = defaults.headshotKillSplashStyle;
            _data.headshotKillSplashScale = defaults.headshotKillSplashScale;
            _data.enableRvfxGutChunks = defaults.enableRvfxGutChunks;
            _data.impactDecalStyle = defaults.impactDecalStyle;
            _data.bloodDecalSize = defaults.bloodDecalSize;
            _data.hasCsSprayBloodV3 = true;
            _data.impactWallSplatterCount = defaults.impactWallSplatterCount;
            _data.wallSprayMistStrength = defaults.wallSprayMistStrength;
            _data.impactFloorSplatterCount = defaults.impactFloorSplatterCount;
            _data.bloodMaxDecals = defaults.bloodMaxDecals;
            _data.corpsePoolStyle = defaults.corpsePoolStyle;
            _data.corpsePoolSize = defaults.corpsePoolSize;
            _data.enableCrawlBloodTrail = defaults.enableCrawlBloodTrail;
            _data.crawlBloodIntensity = defaults.crawlBloodIntensity;
            _data.enableWallSplatBlood = defaults.enableWallSplatBlood;
            _data.wallSplatScale = defaults.wallSplatScale;
            _data.enablePlayerBloodyFootprints = defaults.enablePlayerBloodyFootprints;
            _data.enableEnemyBloodyFootprints = defaults.enableEnemyBloodyFootprints;
            _data.bloodyFootprintSteps = defaults.bloodyFootprintSteps;
            _data.footprintSize = defaults.footprintSize;
            _data.severedLimbBleedDuration = defaults.severedLimbBleedDuration;
            _data.bleedOnlyWhenCameraSees = defaults.bleedOnlyWhenCameraSees;
            _data.bleedVisibleMaxDistance = defaults.bleedVisibleMaxDistance;
            _data.randomizeAgonyCrawlDuration = defaults.randomizeAgonyCrawlDuration;
            _data.agonyCrawlMinDuration = defaults.agonyCrawlMinDuration;
            _data.agonyCrawlDuration = defaults.agonyCrawlDuration;
            _data.agonySuddenDeathChance = defaults.agonySuddenDeathChance;
            _data.enableBodyWounds = defaults.enableBodyWounds;
            _data.bodyWoundSize = defaults.bodyWoundSize;
            _data.maxWoundsPerEnemy = defaults.maxWoundsPerEnemy;
            return;
        }

        if (!_data.hasCsSprayBloodV3)
        {
            SettingsData defaults = new SettingsData();
            _data.hasCsSprayBloodV3 = true;
            _data.impactWallSplatterCount = defaults.impactWallSplatterCount;
            _data.wallSprayMistStrength = defaults.wallSprayMistStrength;
            if (_data.impactFloorSplatterCount < defaults.impactFloorSplatterCount)
            {
                _data.impactFloorSplatterCount = defaults.impactFloorSplatterCount;
            }
            if (_data.bloodMaxDecals < defaults.bloodMaxDecals)
            {
                _data.bloodMaxDecals = defaults.bloodMaxDecals;
            }
        }

        if (!_data.hasBloodBoostV4)
        {
            SettingsData defaults = new SettingsData();
            _data.hasBloodBoostV4 = true;
            _data.globalBloodIntensity = Mathf.Max(_data.globalBloodIntensity, defaults.globalBloodIntensity);
            _data.bloodMistCount = Mathf.Max(_data.bloodMistCount, defaults.bloodMistCount);
            _data.bloodMistSize = Mathf.Max(_data.bloodMistSize, defaults.bloodMistSize);
            _data.bloodMistAlpha = Mathf.Max(_data.bloodMistAlpha, defaults.bloodMistAlpha);
            _data.liquidSprayScale = Mathf.Max(_data.liquidSprayScale, defaults.liquidSprayScale);
            _data.pistolSplashScale = Mathf.Max(_data.pistolSplashScale, defaults.pistolSplashScale);
            _data.rifleSplashScale = Mathf.Max(_data.rifleSplashScale, defaults.rifleSplashScale);
            _data.shotgunSplashScale = Mathf.Max(_data.shotgunSplashScale, defaults.shotgunSplashScale);
            _data.headshotKillSplashScale = Mathf.Max(_data.headshotKillSplashScale, defaults.headshotKillSplashScale);
            _data.bloodDecalSize = Mathf.Max(_data.bloodDecalSize, defaults.bloodDecalSize);
            _data.impactWallSplatterCount = Mathf.Max(_data.impactWallSplatterCount, defaults.impactWallSplatterCount);
            _data.wallSprayMistStrength = Mathf.Max(_data.wallSprayMistStrength, defaults.wallSprayMistStrength);
            _data.impactFloorSplatterCount = Mathf.Max(_data.impactFloorSplatterCount, defaults.impactFloorSplatterCount);
            _data.bloodMaxDecals = Mathf.Max(_data.bloodMaxDecals, defaults.bloodMaxDecals);
            _data.corpsePoolSize = Mathf.Max(_data.corpsePoolSize, defaults.corpsePoolSize);
            _data.crawlBloodIntensity = Mathf.Max(_data.crawlBloodIntensity, defaults.crawlBloodIntensity);
            _data.wallSplatScale = Mathf.Max(_data.wallSplatScale, defaults.wallSplatScale);
        }

        if (!_data.hasGoreAgonyV5)
        {
            SettingsData defaults = new SettingsData();
            _data.hasGoreAgonyV5 = true;
            _data.severedLimbBleedDuration = defaults.severedLimbBleedDuration;
            _data.bleedOnlyWhenCameraSees = defaults.bleedOnlyWhenCameraSees;
            _data.bleedVisibleMaxDistance = defaults.bleedVisibleMaxDistance;
            _data.randomizeAgonyCrawlDuration = defaults.randomizeAgonyCrawlDuration;
            _data.agonyCrawlMinDuration = defaults.agonyCrawlMinDuration;
            _data.agonyCrawlDuration = Mathf.Max(_data.agonyCrawlDuration, defaults.agonyCrawlDuration);
            _data.agonySuddenDeathChance = defaults.agonySuddenDeathChance;
        }

        if (!_data.hasBodyWoundsV6)
        {
            SettingsData defaults = new SettingsData();
            _data.hasBodyWoundsV6 = true;
            _data.enableBodyWounds = defaults.enableBodyWounds;
            _data.bodyWoundSize = defaults.bodyWoundSize;
            _data.maxWoundsPerEnemy = defaults.maxWoundsPerEnemy;
        }

        if (!_data.hasGoreScaleV7)
        {
            _data.hasGoreScaleV7 = true;
            _data.goreDamagedHeadScale = 1.0f;
            _data.goreSeveredArmScale = 1.0f;
            _data.goreSeveredLegScale = 1.0f;
            _data.goreStumpMeatScale = 1.0f;
            _data.goreStumpBoneScale = 1.0f;
            _data.goreExplosionGibScale = 1.0f;
        }

        if (!_data.hasPerfOptV8)
        {
            _data.hasPerfOptV8 = true;
            if (_data.bloodMaxDecals >= 300f)
            {
                _data.bloodMaxDecals = 140f;
            }
        }

        if (!_data.hasMistColorLightnessV8)
        {
            SettingsData defaults = new SettingsData();
            _data.hasMistColorLightnessV8 = true;
            _data.bloodMistColorLightness = defaults.bloodMistColorLightness;
        }

        if (_data.globalBloodIntensity <= 0.05f) _data.globalBloodIntensity = 1.45f;
        if (_data.pistolSplashScale <= 0.05f) _data.pistolSplashScale = 1.00f;
        if (_data.rifleSplashScale <= 0.05f) _data.rifleSplashScale = 1.22f;
        if (_data.shotgunSplashScale <= 0.05f) _data.shotgunSplashScale = 1.65f;
        if (_data.headshotKillSplashScale <= 0.05f) _data.headshotKillSplashScale = 1.55f;
        if (_data.impactWallSplatterCount < 1f) _data.impactWallSplatterCount = 4f;
        if (_data.impactFloorSplatterCount < 1f) _data.impactFloorSplatterCount = 4f;
        if (_data.corpsePoolSize <= 0.05f) _data.corpsePoolSize = 1.70f;
        if (_data.crawlBloodIntensity <= 0.05f) _data.crawlBloodIntensity = 1.50f;
        if (_data.wallSplatScale <= 0.05f) _data.wallSplatScale = 1.90f;
        if (_data.bloodyFootprintSteps < 2f) _data.bloodyFootprintSteps = 8f;
        if (_data.footprintSize <= 0.05f) _data.footprintSize = 0.32f;
        if (_data.severedLimbBleedDuration < 2f) _data.severedLimbBleedDuration = 11.5f;
        if (_data.bleedVisibleMaxDistance < 6f) _data.bleedVisibleMaxDistance = 20.0f;
        if (_data.agonyCrawlMinDuration < 0.8f) _data.agonyCrawlMinDuration = 2.6f;
        if (_data.agonyCrawlDuration < _data.agonyCrawlMinDuration) _data.agonyCrawlDuration = _data.agonyCrawlMinDuration;
        if (_data.bodyWoundSize < 0.2f) _data.bodyWoundSize = 1.0f;
        if (_data.maxWoundsPerEnemy < 4f) _data.maxWoundsPerEnemy = 16f;
        if (_data.goreDamagedHeadScale < 0.3f) _data.goreDamagedHeadScale = 1.0f;
        if (_data.goreSeveredArmScale < 0.3f) _data.goreSeveredArmScale = 1.0f;
        if (_data.goreSeveredLegScale < 0.3f) _data.goreSeveredLegScale = 1.0f;
        if (_data.goreStumpMeatScale < 0.3f) _data.goreStumpMeatScale = 1.0f;
        if (_data.goreStumpBoneScale < 0.3f) _data.goreStumpBoneScale = 1.0f;
        if (_data.goreExplosionGibScale < 0.3f) _data.goreExplosionGibScale = 1.0f;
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

        SanitizeRvfxBloodSettings();
        _startupBaselineJson = JsonUtility.ToJson(_data);
    }

    private void SaveSettings()
    {
        string json = JsonUtility.ToJson(_data);
        _startupBaselineJson = json;
        PlayerPrefs.SetString(PrefsKey, json);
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
        string savedJson = PlayerPrefs.GetString(PrefsKey, "");
        if (string.IsNullOrEmpty(savedJson)) savedJson = _startupBaselineJson;

        if (!string.IsNullOrEmpty(savedJson))
        {
            try
            {
                SettingsData loaded = JsonUtility.FromJson<SettingsData>(savedJson);
                if (loaded != null) _data = loaded;
            }
            catch
            {
                // Bozuk JSON varsa mevcut ayar korunur
            }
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
        SanitizeRvfxBloodSettings();
        RebuildOverrideController();
        ApplySettingsToAllEnemiesAndPlayer();
        SetStatus("Son kaydedilen ayarlara dönüldü.", 2.2f);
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
            blood.bloodDarkness = Mathf.Clamp01(_data.bloodDarkness);
            blood.bloodSmoothness = Mathf.Clamp01(_data.bloodSmoothness);
            blood.globalBloodIntensity = Mathf.Clamp(_data.globalBloodIntensity, 0.25f, 2.5f);

            blood.enableBloodMist = _data.enableBloodMist;
            blood.mistRadius = _data.bloodMistRadius;
            blood.mistCount = Mathf.Max(1, Mathf.RoundToInt(_data.bloodMistCount));
            blood.mistSize = _data.bloodMistSize;
            blood.mistLifetime = _data.bloodMistLifetime;
            blood.mistAlpha = _data.bloodMistAlpha;
            blood.mistSpreadSpeed = _data.bloodMistSpreadSpeed;
            blood.mistColorLightness = Mathf.Clamp01(_data.bloodMistColorLightness);

            blood.enableLiquidSpray = _data.enableLiquidSpray;
            blood.liquidSprayScale = _data.liquidSprayScale;
            blood.pistolSplashStyle = Mathf.Clamp(_data.pistolSplashStyle, 0, EnemyBloodVFXSystem.SplashStyleNames.Length - 1);
            blood.pistolSplashScale = Mathf.Clamp(_data.pistolSplashScale, 0.3f, 2.5f);
            blood.rifleSplashStyle = Mathf.Clamp(_data.rifleSplashStyle, 0, EnemyBloodVFXSystem.SplashStyleNames.Length - 1);
            blood.rifleSplashScale = Mathf.Clamp(_data.rifleSplashScale, 0.3f, 2.5f);
            blood.shotgunSplashStyle = Mathf.Clamp(_data.shotgunSplashStyle, 0, EnemyBloodVFXSystem.SplashStyleNames.Length - 1);
            blood.shotgunSplashScale = Mathf.Clamp(_data.shotgunSplashScale, 0.3f, 3.0f);
            blood.headshotKillSplashStyle = Mathf.Clamp(_data.headshotKillSplashStyle, 0, EnemyBloodVFXSystem.SplashStyleNames.Length - 1);
            blood.headshotKillSplashScale = Mathf.Clamp(_data.headshotKillSplashScale, 0.3f, 3.0f);
            blood.enableRvfxGutChunks = _data.enableRvfxGutChunks;

            blood.enableWallDecals = _data.enableWallDecals;
            blood.impactDecalStyle = Mathf.Clamp(_data.impactDecalStyle, 0, EnemyBloodVFXSystem.DecalStyleNames.Length - 1);
            blood.decalSize = _data.bloodDecalSize;
            blood.impactWallSplatterCount = Mathf.Clamp(Mathf.RoundToInt(_data.impactWallSplatterCount), 1, 8);
            blood.wallSprayMistStrength = Mathf.Clamp(_data.wallSprayMistStrength, 0f, 1.5f);
            blood.impactFloorSplatterCount = Mathf.Clamp(Mathf.RoundToInt(_data.impactFloorSplatterCount), 1, 8);
            blood.maxDecals = Mathf.Clamp(Mathf.RoundToInt(_data.bloodMaxDecals), 20, 450);
            blood.enableCorpseBloodPool = _data.enableCorpseBloodPool;
            blood.corpsePoolStyle = Mathf.Clamp(_data.corpsePoolStyle, 0, EnemyBloodVFXSystem.DecalStyleNames.Length - 1);
            blood.corpsePoolSize = Mathf.Clamp(_data.corpsePoolSize, 0.4f, 3.0f);
            blood.enableCrawlBloodTrail = _data.enableCrawlBloodTrail;
            blood.crawlBloodIntensity = Mathf.Clamp(_data.crawlBloodIntensity, 0.3f, 2.5f);
            blood.enableWallSplatBlood = _data.enableWallSplatBlood;
            blood.wallSplatScale = Mathf.Clamp(_data.wallSplatScale, 0.5f, 3.0f);

            blood.enablePlayerBloodyFootprints = _data.enablePlayerBloodyFootprints;
            blood.enableEnemyBloodyFootprints = _data.enableEnemyBloodyFootprints;
            blood.bloodyFootprintSteps = Mathf.Clamp(Mathf.RoundToInt(_data.bloodyFootprintSteps), 2, 16);
            blood.footprintSize = Mathf.Clamp(_data.footprintSize, 0.15f, 0.65f);
            blood.enableBodyWounds = _data.enableBodyWounds;
            blood.bodyWoundSize = Mathf.Clamp(_data.bodyWoundSize, 0.4f, 2.2f);
            blood.maxWoundsPerEnemy = Mathf.Clamp(Mathf.RoundToInt(_data.maxWoundsPerEnemy), 4, 32);

            float clampedDarkness = Mathf.Clamp01(_data.bloodDarkness);
            float clampedSmoothness = Mathf.Clamp01(_data.bloodSmoothness);
            if (!Mathf.Approximately(clampedDarkness, _lastBloodDarkness) || !Mathf.Approximately(clampedSmoothness, _lastBloodSmoothness))
            {
                _lastBloodDarkness = clampedDarkness;
                _lastBloodSmoothness = clampedSmoothness;
                blood.RefreshBloodToneMaterials();
            }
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
            rag.randomizeAgonyCrawlDuration = _data.randomizeAgonyCrawlDuration;
            rag.agonyCrawlMinDuration = _data.agonyCrawlMinDuration;
            rag.agonyCrawlDuration = Mathf.Max(_data.agonyCrawlMinDuration, _data.agonyCrawlDuration);
            rag.agonySuddenDeathChance = Mathf.Clamp01(_data.agonySuddenDeathChance);
            rag.agonyCrawlMoveSpeed = _data.agonyCrawlMoveSpeed;
            rag.agonyCrawlAnimSpeed = _data.agonyCrawlAnimSpeed;
        }

        EnemyGoreSystem gore = enemyGo.GetComponent<EnemyGoreSystem>();
        if (gore != null)
        {
            gore.severedLimbBleedDuration = Mathf.Clamp(_data.severedLimbBleedDuration, 2f, 30f);
            gore.bleedOnlyWhenCameraSees = _data.bleedOnlyWhenCameraSees;
            gore.bleedVisibleMaxDistance = Mathf.Clamp(_data.bleedVisibleMaxDistance, 6f, 40f);
            gore.damagedHeadScale = Mathf.Clamp(_data.goreDamagedHeadScale, 0.4f, 2.5f);
            gore.severedArmScale = Mathf.Clamp(_data.goreSeveredArmScale, 0.4f, 2.5f);
            gore.severedLegScale = Mathf.Clamp(_data.goreSeveredLegScale, 0.4f, 2.5f);
            gore.stumpMeatScale = Mathf.Clamp(_data.goreStumpMeatScale, 0.4f, 2.5f);
            gore.stumpBoneScale = Mathf.Clamp(_data.goreStumpBoneScale, 0.4f, 2.5f);
            gore.explosionGibScale = Mathf.Clamp(_data.goreExplosionGibScale, 0.4f, 2.5f);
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
            health._animSettingsApplied = true;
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

    private void DrawGuiInternal()
    {
        if (!_showMenu || !enableInGameMenu) return;

        float maxH = Mathf.Max(420f, Screen.height - 32f);
        float maxW = Mathf.Max(520f, Screen.width - 32f);
        float desiredW = _selectedTab == 6 ? 870f : 740f;
        _windowRect.width = Mathf.Min(desiredW, maxW);
        _windowRect.height = Mathf.Min(710f, maxH);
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
            case 6:
                DrawGoreBodyMapTab();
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
        if (GUILayout.Button("↺ Son Kayda Dön", GUILayout.Height(30)))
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
        changed |= DrawToggle("Rastgele Can Çekişme Süresi (Eşik + Ani Ölüm)", ref _data.randomizeAgonyCrawlDuration);
        changed |= DrawSlider("Can Çekişme Min Eşik Süresi (sn)", ref _data.agonyCrawlMinDuration, 0.8f, 10.0f, "F2");
        changed |= DrawSlider("Can Çekişme Maks Süresi (sn)", ref _data.agonyCrawlDuration, 1.5f, 18.0f, "F2");
        if (_data.agonyCrawlDuration < _data.agonyCrawlMinDuration)
        {
            _data.agonyCrawlDuration = _data.agonyCrawlMinDuration;
        }
        if (_data.randomizeAgonyCrawlDuration)
        {
            changed |= DrawSlider("Eşik Sonrası Ani Ölüm Olasılığı", ref _data.agonySuddenDeathChance, 0f, 1f, "P0");
        }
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

        DrawSectionHeader("GENEL & COD KOYU KAN TONU");
        changed |= DrawToggle("RVFX + CoD Kan Sistemi Aktif", ref _data.enableBloodVfx);
        changed |= DrawToggle("🤖 Tüm Botlar Ölümsüz (Test İçin Ölmez)", ref _data.enemiesImmortal);
        changed |= DrawSlider("CoD Kan Koyuluğu (Açık → Ağır Bordo)", ref _data.bloodDarkness, 0f, 1f, "P0");
        changed |= DrawSlider("Islaklık / Parlaklık (Smoothness)", ref _data.bloodSmoothness, 0f, 1f, "P0");
        changed |= DrawSlider("Genel Kan Şiddeti (Global Intensity)", ref _data.globalBloodIntensity, 0.25f, 2.50f, "F2");

        GUILayout.Space(8);
        DrawSectionHeader("COD KAN SİSİ / BUHARI (KAPATILABİLİR)");
        changed |= DrawToggle("Kan Buharı / Sisi (Mist) Aktif", ref _data.enableBloodMist);
        if (_data.enableBloodMist)
        {
            changed |= DrawSlider("Sis Küre Yarıçapı (Radius - m)", ref _data.bloodMistRadius, 0.02f, 1.50f, "F2");
            changed |= DrawSlider("Sis Yoğunluğu (Adet)", ref _data.bloodMistCount, 1f, 30f, "F0");
            changed |= DrawSlider("Sis Boyutu (Scale)", ref _data.bloodMistSize, 0.20f, 2.50f, "F2");
            changed |= DrawSlider("Sis Ömrü (sn)", ref _data.bloodMistLifetime, 0.15f, 2.00f, "F2");
            changed |= DrawSlider("Sis Opaklığı (Alpha)", ref _data.bloodMistAlpha, 0.05f, 1.00f, "F2");
            changed |= DrawSlider("Sis Yayılma Hızı", ref _data.bloodMistSpreadSpeed, 0.10f, 5.00f, "F2");
            changed |= DrawSlider("Sis Rengi Açıklığı (Ton)", ref _data.bloodMistColorLightness, 0f, 1f, "P0");
        }

        GUILayout.Space(8);
        DrawSectionHeader("SİLAH & DURUM BAZLI RVFX FIŞKIRMA");
        changed |= DrawToggle("RVFX Sıvı Kan Fışkırması Aktif", ref _data.enableLiquidSpray);
        if (_data.enableLiquidSpray)
        {
            changed |= DrawSlider("Genel Fışkırma Ölçeği", ref _data.liquidSprayScale, 0.20f, 2.50f, "F2");
            changed |= DrawSelector("Tabanca (Pistol) Efekti", ref _data.pistolSplashStyle, EnemyBloodVFXSystem.SplashStyleNames);
            changed |= DrawSlider("  ↳ Tabanca Fışkırma Ölçeği", ref _data.pistolSplashScale, 0.30f, 2.50f, "F2");
            changed |= DrawSelector("Tüfek (AK-74) Efekti", ref _data.rifleSplashStyle, EnemyBloodVFXSystem.SplashStyleNames);
            changed |= DrawSlider("  ↳ Tüfek Fışkırma Ölçeği", ref _data.rifleSplashScale, 0.30f, 2.50f, "F2");
            changed |= DrawSelector("Pompalı (Shotgun) Efekti", ref _data.shotgunSplashStyle, EnemyBloodVFXSystem.SplashStyleNames);
            changed |= DrawSlider("  ↳ Pompalı Fışkırma Ölçeği", ref _data.shotgunSplashScale, 0.30f, 3.00f, "F2");
            changed |= DrawSelector("Headshot / Ölüm (Kill) Efekti", ref _data.headshotKillSplashStyle, EnemyBloodVFXSystem.SplashStyleNames);
            changed |= DrawSlider("  ↳ Headshot/Ölüm Ölçeği", ref _data.headshotKillSplashScale, 0.30f, 3.00f, "F2");
            changed |= DrawToggle("Pompalı / Headshot Ölümde RVFX Et/Parça (Gut)", ref _data.enableRvfxGutChunks);
        }

        GUILayout.Space(8);
        DrawSectionHeader("ZEMİN & DUVAR LEKELERİ, GÖLCÜKLER & SÜRÜNME");
        changed |= DrawToggle("Kalıcı Zemin & Duvar Kan Lekeleri (URP Decal)", ref _data.enableWallDecals);
        if (_data.enableWallDecals)
        {
            changed |= DrawSelector("Mermi Çarpma Leke Stili", ref _data.impactDecalStyle, EnemyBloodVFXSystem.DecalStyleNames);
            changed |= DrawSlider("Leke Genel Boyutu (m)", ref _data.bloodDecalSize, 0.20f, 2.50f, "F2");
            changed |= DrawSlider("Vuruş Başı Duvar Sprey Adedi", ref _data.impactWallSplatterCount, 1f, 8f, "F0");
            changed |= DrawSlider("CS Tarzı Sprey Toz / Sis Yoğunluğu", ref _data.wallSprayMistStrength, 0f, 1.50f, "P0");
            changed |= DrawSlider("Vuruş Başı Zemin Sıçrama Adedi", ref _data.impactFloorSplatterCount, 1f, 8f, "F0");
            changed |= DrawSlider("Maksimum Leke Havuzu (Adet)", ref _data.bloodMaxDecals, 20f, 450f, "F0");
        }
        changed |= DrawToggle("Düşen/Ölü Ceset Altında Büyüyen Kan Gölü", ref _data.enableCorpseBloodPool);
        if (_data.enableCorpseBloodPool)
        {
            changed |= DrawSelector("Ceset Gölcük Stili", ref _data.corpsePoolStyle, EnemyBloodVFXSystem.DecalStyleNames);
            changed |= DrawSlider("Ceset Gölcük Boyutu", ref _data.corpsePoolSize, 0.40f, 3.00f, "F2");
        }
        changed |= DrawToggle("Yerde Sürünürken (Agony Crawl) Ağır Kan İzi", ref _data.enableCrawlBloodTrail);
        if (_data.enableCrawlBloodTrail)
        {
            changed |= DrawSlider("Sürünme Kan Yoğunluğu", ref _data.crawlBloodIntensity, 0.30f, 2.50f, "F2");
        }
        changed |= DrawToggle("Tekmeyle Duvara Çarpma (Wall-Splat) Kanı", ref _data.enableWallSplatBlood);
        if (_data.enableWallSplatBlood)
        {
            changed |= DrawSlider("Wall-Splat Kan Boyutu", ref _data.wallSplatScale, 0.50f, 3.00f, "F2");
        }

        GUILayout.Space(8);
        DrawSectionHeader("KANLI AYAK İZLERİ");
        changed |= DrawToggle("Oyuncu Kan Gölünden Geçince Ayak İzi Bıraksın", ref _data.enablePlayerBloodyFootprints);
        changed |= DrawToggle("Düşmanlar Kan Gölünden Geçince Ayak İzi Bıraksın", ref _data.enableEnemyBloodyFootprints);
        if (_data.enablePlayerBloodyFootprints || _data.enableEnemyBloodyFootprints)
        {
            changed |= DrawSlider("Kanlı Adım Sayısı (Soluma Süresi)", ref _data.bloodyFootprintSteps, 2f, 16f, "F0");
            changed |= DrawSlider("Bot İzi Boyutu (m)", ref _data.footprintSize, 0.15f, 0.65f, "F2");
        }

        GUILayout.Space(8);
        DrawSectionHeader("VÜCUTTA MERMİ YARALARI (CANLI & CESET)");
        changed |= DrawToggle("Vücutta Ağır Mermi Yaraları (Canlı & Ceset)", ref _data.enableBodyWounds);
        if (_data.enableBodyWounds)
        {
            changed |= DrawSlider("Vücut Yara Boyutu", ref _data.bodyWoundSize, 0.40f, 2.20f, "F2");
            changed |= DrawSlider("Düşman Başı Maks Yara Adedi", ref _data.maxWoundsPerEnemy, 4f, 32f, "F0");
        }

        GUILayout.Space(8);
        DrawSectionHeader("KOPUK UZUV ARTER KANAMASI (OPTİMİZE)");
        changed |= DrawSlider("Kopuk Uzuv Kan Fışkırma Süresi (sn)", ref _data.severedLimbBleedDuration, 2.0f, 30.0f, "F1");
        changed |= DrawToggle("Sadece Kamera Görürken/Yakındayken Fışkırsın", ref _data.bleedOnlyWhenCameraSees);
        if (_data.bleedOnlyWhenCameraSees)
        {
            changed |= DrawSlider("Görünürlük Maks Mesafesi (m)", ref _data.bleedVisibleMaxDistance, 6.0f, 40.0f, "F0");
        }

        GUILayout.Space(8);
        DrawSectionHeader("3D GORE BOYUT AYARLARI (CANLI)");
        changed |= DrawSlider("Hasarlı Kafa Boyutu", ref _data.goreDamagedHeadScale, 0.40f, 2.50f, "F2");
        changed |= DrawSlider("Kopan Kol / El Boyutu", ref _data.goreSeveredArmScale, 0.40f, 2.50f, "F2");
        changed |= DrawSlider("Kopan Bacak / Ayak Boyutu", ref _data.goreSeveredLegScale, 0.40f, 2.50f, "F2");
        changed |= DrawSlider("Kesik Et Kütüğü Boyutu", ref _data.goreStumpMeatScale, 0.40f, 2.50f, "F2");
        changed |= DrawSlider("Kırık Kemik Ucu Boyutu", ref _data.goreStumpBoneScale, 0.40f, 2.50f, "F2");
        changed |= DrawSlider("Patlama Parçaları Boyutu", ref _data.goreExplosionGibScale, 0.40f, 2.50f, "F2");

        GUILayout.Space(10);
        DrawSectionHeader("CANLI TEST & TEMİZLİK");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("🔫 Tabanca", GUILayout.Height(26))) SpawnBloodTest(1, false, false);
        if (GUILayout.Button("🔥 Tüfek", GUILayout.Height(26))) SpawnBloodTest(3, false, false);
        if (GUILayout.Button("💥 Pompalı", GUILayout.Height(26))) SpawnBloodTest(2, false, true);
        if (GUILayout.Button("💀 Headshot", GUILayout.Height(26))) SpawnBloodTest(2, true, true);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("🩸 Zemin Gölcüğü", GUILayout.Height(26)))
        {
            EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
            GetForwardTestOrigin(out Vector3 origin, out Vector3 fwd);
            blood.SpawnCorpseBloodPool(null, origin + fwd * 2.2f);
            SetStatus("Önüne büyüyen kan gölcüğü yerleştirildi.", 1.5f);
        }
        if (GUILayout.Button("🧱 Wall-Splat", GUILayout.Height(26)))
        {
            EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
            GetForwardTestOrigin(out Vector3 origin, out Vector3 fwd);
            if (EnemyBloodVFXSystem.TryFindStaticSurfaceHit(origin, fwd, 6.0f, out RaycastHit hit))
                blood.SpawnWallSplatBlood(hit.point, hit.normal, fwd);
            else
                blood.SpawnWallSplatBlood(origin + fwd * 2.4f, -fwd, fwd);
            SetStatus("Wall-Splat kan testi üretildi.", 1.5f);
        }
        if (GUILayout.Button("🧹 Tümünü Temizle", GUILayout.Height(26)))
        {
            EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
            if (blood != null) blood.ClearAllDecals();
            SetStatus("Tüm kan lekeleri ve ayak izleri temizlendi.", 1.5f);
        }
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.85f, 0.25f, 0.20f, 1f);
        if (GUILayout.Button("💣 Patlama Gib Test (Kafatası / İskelet / Et)", GUILayout.Height(28)))
        {
            GetForwardTestOrigin(out Vector3 origin, out Vector3 fwd);
            EnemyGoreSystem[] gores = FindObjectsByType<EnemyGoreSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            EnemyGoreSystem bestGore = null;
            bool bestAlive = false;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < gores.Length; i++)
            {
                EnemyGoreSystem g = gores[i];
                if (g == null || !g.enableGore || g.IsFullBodyExploded) continue;
                EnemyHealth eh = g.GetComponent<EnemyHealth>();
                bool isAlive = eh != null && !eh.IsDead;
                float distSq = (g.transform.position - origin).sqrMagnitude;

                if (bestGore == null || (isAlive && !bestAlive) || (isAlive == bestAlive && distSq < bestDistSq))
                {
                    bestGore = g;
                    bestAlive = isAlive;
                    bestDistSq = distSq;
                }
            }

            if (bestGore != null)
            {
                bestGore.TriggerFullBodyExplosion(origin, 11.0f);
                SetStatus("Düşman tam vücut patlatıldı (Kafatası + İskelet + Et Yığını)!", 2.5f);
            }
            else
            {
                EnemyGoreSystem.SpawnStandaloneExplosionGibPreview(origin + fwd * 2.8f, fwd, 10.5f);
                SetStatus("Önüne 3D Patlama Gib Önizlemesi (Kafatası + Kemik + Et) oluşturuldu!", 2.5f);
            }
        }
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        return changed;
    }

    private static void GetForwardTestOrigin(out Vector3 origin, out Vector3 fwd)
    {
        Camera cam = Camera.main;
        origin = cam != null ? cam.transform.position : Vector3.up * 1.5f;
        fwd = cam != null ? cam.transform.forward : Vector3.forward;
    }

    private void SpawnBloodTest(int weaponId, bool isHeadshot, bool isKill)
    {
        EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
        GetForwardTestOrigin(out Vector3 origin, out Vector3 fwd);
        blood.SpawnHitBlood(origin + fwd * 2.3f, -fwd, fwd, isHeadshot, weaponId, isKill);
        SetStatus($"Kan testi üretildi (Silah={weaponId}, HS={isHeadshot}, Kill={isKill}).", 1.5f);
    }

    private static bool DrawSelector(string label, ref int index, string[] options)
    {
        if (options == null || options.Length == 0) return false;
        index = Mathf.Clamp(index, 0, options.Length - 1);

        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(250));
        bool changed = false;
        if (GUILayout.Button("◀", GUILayout.Width(28)))
        {
            index = (index - 1 + options.Length) % options.Length;
            changed = true;
        }
        GUILayout.Label(options[index], GUILayout.Width(270));
        if (GUILayout.Button("▶", GUILayout.Width(28)))
        {
            index = (index + 1) % options.Length;
            changed = true;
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
        if (_cachedSceneAis == null || Time.unscaledTime >= _nextSceneAiRefreshTime)
        {
            _cachedSceneAis = FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            _nextSceneAiRefreshTime = Time.unscaledTime + 0.5f;
        }
        EnemyAI[] ais = _cachedSceneAis;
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

    // =========================================================================
    // TAB 6: GORE HARİTASI (T-POSE VÜCUT BÖLGE SEÇİCİ & GORE TEST ARENASI)
    // =========================================================================

    private void DrawGoreBodyMapTab()
    {
        DrawGoreArenaToolbar();
        GUILayout.Space(8);

        GoreMeshLibrary lib = GoreMeshLibrary.Load();
        if (lib == null)
        {
            GUILayout.Label("GoreMeshLibrary bulunamadı! Unity Editör penceresine tıklayıp Assets/Resources/GoreMeshLibrary.asset oluşmasını bekle.");
            return;
        }

        GUILayout.BeginHorizontal();

        // SOL SÜTUN: T-POSE VÜCUT DİYAGRAMI
        DrawTPoseBodyDiagramColumn();

        GUILayout.Space(8);

        // SAĞ SÜTUN: SEÇİLİ BÖLGE SLOTLARI, BOYUT/ROTASYON VE PREFAB SEÇİCİ
        DrawSelectedRegionEditorColumn(lib);

        GUILayout.EndHorizontal();
    }

    private void DrawGoreArenaToolbar()
    {
        GUILayout.BeginVertical(GUI.skin.box);
        DrawSectionHeader("GORE TEST ARENASI (DOĞURMA ALANI · TEK MERMİDE PARÇALA · BOY CETVELİ)");

        bool inArena = GoreTestArenaController.IsPlayerInArena;
        GUILayout.BeginHorizontal();

        GUI.backgroundColor = inArena ? new Color(0.92f, 0.52f, 0.20f) : new Color(0.26f, 0.78f, 0.36f);
        string arenaBtnText = inArena ? "🔙 Normal Haritaya Dön" : "🏟️ Gore Test Arenasına Git";
        if (GUILayout.Button(arenaBtnText, GUILayout.Height(30), GUILayout.Width(190)))
        {
            GoreTestArenaController arena = GoreTestArenaController.EnsureInstance();
            arena.ToggleArena();
            SetStatus(GoreTestArenaController.IsPlayerInArena
                ? "Gore Test Arenasına geçildi! Önündeki NPC Doğurma Alanına ateş edip [G] ile yenileyebilirsin."
                : "Normal haritaya geri dönüldü.", 2.8f);
        }
        GUI.backgroundColor = Color.white;

        GUI.backgroundColor = new Color(0.32f, 0.76f, 0.96f);
        if (GUILayout.Button("🔄 NPC Yenile [G]", GUILayout.Height(30)))
        {
            GoreTestArenaController.EnsureInstance().RespawnDummyOnPad(clearFloorPieces: false);
            SetStatus("Doğurma alanındaki NPC yenilendi (yerdeki parçalar duruyor).", 2.0f);
        }

        bool padTPose = GoreTestArenaController.IsPadTPoseMode;
        GUI.backgroundColor = padTPose ? new Color(0.95f, 0.78f, 0.24f) : Color.white;
        if (GUILayout.Button(padTPose ? "🤸 T-Pose: AÇIK [H]" : "🤸 T-Pose: Kapalı [H]", GUILayout.Height(30)))
        {
            GoreTestArenaController.EnsureInstance().SetPadTPoseMode(!padTPose);
            SetStatus(!padTPose ? "NPC kolları açık T-Pose moduna alındı!" : "Normal duruş moduna geçildi.", 2.0f);
        }
        GUI.backgroundColor = Color.white;

        if (GUILayout.Button("🔫 Canlı SWAT", GUILayout.Height(30)))
        {
            GoreTestArenaController.EnsureInstance().SpawnSwat(isDummy: false, tPose: false);
            SetStatus("Önüne savaşan canlı SWAT çağrıldı!", 2.0f);
        }
        if (GUILayout.Button("👥 3'lü Grup", GUILayout.Height(30)))
        {
            GoreTestArenaController.EnsureInstance().SpawnSwatSquad(3);
            SetStatus("Cetvel duvarının önüne 3'lü test SWAT grubu dizildi!", 2.0f);
        }
        GUILayout.EndHorizontal();

        if (inArena)
        {
            GUILayout.BeginHorizontal();

            bool instantDmg = GoreTestArenaController.IsInstantDismemberActive;
            GUI.backgroundColor = instantDmg ? new Color(0.95f, 0.38f, 0.30f) : Color.white;
            if (GUILayout.Button(instantDmg ? "💥 Tek Mermide Parçala: AÇIK" : "💥 Tek Mermide Parçala: Kapalı", GUILayout.Height(25)))
            {
                GoreTestArenaController.EnsureInstance().SetInstantDismember(!instantDmg);
            }

            bool keepStanding = GoreTestArenaController.IsKeepDummyStandingActive;
            GUI.backgroundColor = keepStanding ? new Color(0.35f, 0.85f, 0.55f) : Color.white;
            if (GUILayout.Button(keepStanding ? "🧍 Manken Ayakta Kalsın: AÇIK" : "🧍 Manken Ayakta Kalsın: Kapalı", GUILayout.Height(25)))
            {
                GoreTestArenaController.EnsureInstance().SetKeepDummyStanding(!keepStanding);
            }

            bool slowMo = GoreTestArenaController.IsArenaSlowMoActive;
            GUI.backgroundColor = slowMo ? new Color(0.95f, 0.75f, 0.25f) : Color.white;
            if (GUILayout.Button(slowMo ? "⏱️ 0.2x Slow-Mo: AÇIK" : "⏱️ 0.2x Slow-Mo: Kapalı", GUILayout.Height(25)))
            {
                GoreTestArenaController.EnsureInstance().SetSlowMo(!slowMo);
                SetStatus(!slowMo ? "0.2x Ağır Çekim açıldı!" : "Normal hız geri döndü.", 1.5f);
            }

            bool infAmmo = GoreTestArenaController.IsArenaInfiniteAmmoActive;
            GUI.backgroundColor = infAmmo ? new Color(0.35f, 0.85f, 0.55f) : Color.white;
            if (GUILayout.Button(infAmmo ? "♾️ Sınırsız Mermi" : "♾️ Mermi Normal", GUILayout.Height(25), GUILayout.Width(130)))
            {
                GoreTestArenaController.EnsureInstance().SetInfiniteAmmo(!infAmmo);
            }

            GUI.backgroundColor = new Color(0.85f, 0.30f, 0.28f);
            if (GUILayout.Button("🧹 Temizle + Yeni [C]", GUILayout.Height(25), GUILayout.Width(145)))
            {
                GoreTestArenaController.EnsureInstance().RespawnDummyOnPad(clearFloorPieces: true);
                SetStatus("Zemin temizlendi ve doğurma alanına yeni NPC yerleştirildi.", 2.0f);
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();
        }

        GUILayout.EndVertical();
    }

    private void DrawTPoseBodyDiagramColumn()
    {
        GUILayout.BeginVertical(GUI.skin.box, GUILayout.Width(274), GUILayout.Height(435));
        GUILayout.Label("<b>T-POSE VÜCUT HARİTASI (TIKLA)</b>");

        Rect mapRect = GUILayoutUtility.GetRect(264f, 360f);
        GUI.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
        GUI.DrawTexture(mapRect, Texture2D.whiteTexture);

        float cx = mapRect.x + mapRect.width * 0.5f;
        float top = mapRect.y + 12f;

        // Arka siluet baglanti cizgileri (T-Pose iskelet hatlari)
        GUI.color = new Color(0.35f, 0.45f, 0.58f, 0.70f);
        GUI.DrawTexture(new Rect(cx - 3f, top + 36f, 6f, 150f), Texture2D.whiteTexture); // Omurga
        GUI.DrawTexture(new Rect(cx - 122f, top + 88f, 244f, 6f), Texture2D.whiteTexture); // Kollar yatay T
        GUI.DrawTexture(new Rect(cx - 36f, top + 180f, 72f, 6f), Texture2D.whiteTexture); // Pelvis yatay
        GUI.DrawTexture(new Rect(cx - 36f, top + 184f, 6f, 130f), Texture2D.whiteTexture); // Sol bacak
        GUI.DrawTexture(new Rect(cx + 30f, top + 184f, 6f, 130f), Texture2D.whiteTexture); // Sag bacak
        GUI.color = Color.white;

        DrawRegionButton(new Rect(cx - 34f, top + 2f, 68f, 36f), "💀 BAŞ", GoreBodyRegion.Head);
        DrawRegionButton(new Rect(cx - 34f, top + 42f, 68f, 24f), "🩸 Boyun", GoreBodyRegion.Neck);

        // T-Pose Yatay Kollar + Ortada Govde
        DrawRegionButton(new Rect(cx - 128f, top + 72f, 44f, 38f), "Sol\nEl", GoreBodyRegion.LeftLowerArmOrHand);
        DrawRegionButton(new Rect(cx - 82f, top + 72f, 46f, 38f), "Sol\nKol", GoreBodyRegion.LeftUpperArm);
        DrawRegionButton(new Rect(cx - 34f, top + 72f, 68f, 94f), "💣\nGÖVDE\n(Patlama)", GoreBodyRegion.TorsoExplosion);
        DrawRegionButton(new Rect(cx + 36f, top + 72f, 46f, 38f), "Sağ\nKol", GoreBodyRegion.RightUpperArm);
        DrawRegionButton(new Rect(cx + 84f, top + 72f, 44f, 38f), "Sağ\nEl", GoreBodyRegion.RightLowerArmOrHand);

        // Bacaklar + Ayaklar
        DrawRegionButton(new Rect(cx - 66f, top + 174f, 60f, 52f), "Sol\nUyluk", GoreBodyRegion.LeftUpperLeg);
        DrawRegionButton(new Rect(cx + 6f, top + 174f, 60f, 52f), "Sağ\nUyluk", GoreBodyRegion.RightUpperLeg);
        DrawRegionButton(new Rect(cx - 66f, top + 234f, 60f, 64f), "Sol\nAyak", GoreBodyRegion.LeftLowerLegOrFoot);
        DrawRegionButton(new Rect(cx + 6f, top + 234f, 60f, 64f), "Sağ\nAyak", GoreBodyRegion.RightLowerLegOrFoot);

        GUI.color = new Color(0.80f, 0.90f, 1.0f);
        GUI.Label(
            new Rect(mapRect.x + 8f, top + 306f, mapRect.width - 16f, 44f),
            $"Seçili Bölge: <b>{GetRegionTitle(_selectedGoreRegion)}</b>");
        GUI.color = Color.white;

        GUILayout.Space(4);
        _clickMapInstantSever = GUILayout.Toggle(_clickMapInstantSever, "  ⚡ Tıklayınca Anında Kopar / Patlat", GUILayout.Height(22));

        GUILayout.EndVertical();
    }

    private void DrawRegionButton(Rect rect, string label, GoreBodyRegion region)
    {
        bool isSelected = _selectedGoreRegion == region;
        GUI.backgroundColor = isSelected
            ? new Color(1.0f, 0.72f, 0.18f, 1f)
            : new Color(0.24f, 0.30f, 0.40f, 0.96f);

        if (GUI.Button(rect, label))
        {
            if (_selectedGoreRegion != region)
            {
                _selectedGoreRegion = region;
                _selectedSubSlotIdx = 0;
            }
            if (_clickMapInstantSever)
            {
                TriggerRegionTestOnNearestSwat(region);
            }
        }
        GUI.backgroundColor = Color.white;
    }

    private void DrawSelectedRegionEditorColumn(GoreMeshLibrary lib)
    {
        GUILayout.BeginVertical(GUI.skin.box, GUILayout.ExpandWidth(true));
        DrawSectionHeader("BÖLGE AYARI: " + GetRegionTitle(_selectedGoreRegion).ToUpperInvariant());

        GoreSlotType[] regionSlots = GetSlotsForRegion(_selectedGoreRegion);
        if (_selectedSubSlotIdx < 0 || _selectedSubSlotIdx >= regionSlots.Length) _selectedSubSlotIdx = 0;

        GUILayout.BeginHorizontal();
        for (int i = 0; i < regionSlots.Length; i++)
        {
            GoreSlotType st = regionSlots[i];
            GUI.backgroundColor = (i == _selectedSubSlotIdx) ? new Color(1.0f, 0.78f, 0.22f) : Color.white;
            if (GUILayout.Button(GetShortSlotTabLabel(st), GUILayout.Height(24)))
            {
                _selectedSubSlotIdx = i;
            }
            if ((i + 1) % 3 == 0 && i + 1 < regionSlots.Length)
            {
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
            }
        }
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        GoreSlotType activeSlotType = regionSlots[_selectedSubSlotIdx];
        GoreSlotConfig slot = lib.GetSlot(activeSlotType);
        if (slot == null)
        {
            GUILayout.EndVertical();
            return;
        }

        GUILayout.Space(4);
        GUILayout.BeginHorizontal();
        bool nextEnabled = GUILayout.Toggle(slot.enabled, "  Slot Aktif (" + GoreMeshLibrary.GetSlotDisplayName(activeSlotType) + ")", GUILayout.Height(24));
        if (nextEnabled != slot.enabled)
        {
            slot.enabled = nextEnabled;
            SaveGoreLibraryChanges(lib);
        }

        GUI.backgroundColor = new Color(0.86f, 0.26f, 0.22f);
        string testBtn = _selectedGoreRegion == GoreBodyRegion.TorsoExplosion ? "💣 Şimdi Patlat" : "✂️ Bölgeyi Kopar";
        if (GUILayout.Button(testBtn, GUILayout.Height(24), GUILayout.Width(135)))
        {
            TriggerRegionTestOnNearestSwat(_selectedGoreRegion);
        }
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        // Su an atanmis kemik/model & doku ozeti + listesi
        GUILayout.BeginVertical(GUI.skin.box);
        string matName = slot.overrideMaterial != null ? slot.overrideMaterial.name : "Modelin Kendi Dokusu";
        GUI.color = new Color(1.0f, 0.88f, 0.45f);
        GUILayout.Label($"<b>🎯 ŞU AN ATANMIŞ MODEL / KEMİK  (Doku: {matName})</b>");
        GUI.color = Color.white;

        if (slot.prefabs == null || slot.prefabs.Length == 0)
        {
            GUILayout.Label("<i>Model yok — aşağıdan Model Değiştir ile bir parça seç.</i>");
        }
        else
        {
            for (int i = 0; i < slot.prefabs.Length; i++)
            {
                GameObject p = slot.prefabs[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label("• " + (p != null ? p.name : "<Boş>"), GUILayout.ExpandWidth(true));
                GUI.backgroundColor = new Color(0.90f, 0.35f, 0.35f);
                if (GUILayout.Button("✕", GUILayout.Width(28), GUILayout.Height(20)))
                {
                    var list = new List<GameObject>(slot.prefabs);
                    list.RemoveAt(i);
                    slot.prefabs = list.ToArray();
                    SaveGoreLibraryChanges(lib);
                    GUI.backgroundColor = Color.white;
                    GUILayout.EndHorizontal();
                    break;
                }
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();
            }
        }
        GUILayout.EndVertical();

        // Boyut / Dondurme / Konum Ayarlari (Hemen gorunur)
        GUILayout.Space(4);
        float baseMeters = GoreMeshLibrary.GetSlotDefaultBaseSize(activeSlotType);
        bool slotDirty = false;

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Boyut ({baseMeters * slot.scaleMultiplier:F2}m)", GUILayout.Width(135));
        float newScale = GUILayout.HorizontalSlider(slot.scaleMultiplier, 0.20f, 3.50f, GUILayout.Width(215));
        GUILayout.Label($"{slot.scaleMultiplier:F2}x", GUILayout.Width(42));
        if (GUILayout.Button("1.0x", GUILayout.Width(42))) newScale = 1.0f;
        GUILayout.EndHorizontal();
        if (!Mathf.Approximately(newScale, slot.scaleMultiplier))
        {
            slot.scaleMultiplier = newScale;
            slotDirty = true;
        }

        slotDirty |= DrawVec3SliderRow("Rot X/Y/Z (°)", ref slot.rotationOffset, -180f, 180f, "F0", Vector3.zero);
        slotDirty |= DrawVec3SliderRow("Konum X/Y/Z (m)", ref slot.positionOffset, -0.35f, 0.35f, "F2", Vector3.zero);

        // Doku / Materyal Secici
        GUILayout.BeginHorizontal();
        GUILayout.Label("Doku:", GUILayout.Width(45));
        if (GUILayout.Button("Kendi", GUILayout.Height(21))) { slot.overrideMaterial = null; slotDirty = true; }
        if (GUILayout.Button("Kanlı Kemik", GUILayout.Height(21))) { slot.overrideMaterial = lib.fleshSkeletonMat; slotDirty = true; }
        if (GUILayout.Button("Temiz Kemik", GUILayout.Height(21))) { slot.overrideMaterial = lib.cleanSkeletonMat; slotDirty = true; }
        if (GUILayout.Button("Et", GUILayout.Height(21))) { slot.overrideMaterial = lib.fleshHeapMat; slotDirty = true; }
        if (GUILayout.Button("Erkek 1", GUILayout.Height(21))) { slot.overrideMaterial = lib.maleBodyMat; slotDirty = true; }
        if (GUILayout.Button("Erkek 2", GUILayout.Height(21))) { slot.overrideMaterial = lib.maleBodyMat02; slotDirty = true; }
        GUILayout.EndHorizontal();

        if (slotDirty)
        {
            SaveGoreLibraryChanges(lib);
        }

        // Acilir/Kapanir Model / Prefab Katalog Secici
        GUILayout.Space(6);
        GUI.backgroundColor = new Color(0.28f, 0.42f, 0.62f);
        string catToggleText = _showGoreCatalogPicker
            ? "▲ Model Değiştir / Kataloğu Gizle"
            : "📦 Model Değiştir / Katalog Aç (Farklı Kemik/Uzuv Seç)";
        if (GUILayout.Button(catToggleText, GUILayout.Height(24)))
        {
            _showGoreCatalogPicker = !_showGoreCatalogPicker;
        }
        GUI.backgroundColor = Color.white;

        if (_showGoreCatalogPicker)
        {
            _selectedCatalogCatIdx = GUILayout.Toolbar(_selectedCatalogCatIdx, GoreCatalogCategoryFilters, GUILayout.Height(22));

            _goreCatalogScroll = GUILayout.BeginScrollView(_goreCatalogScroll, GUILayout.Height(160));
            if (lib.catalogModels == null || lib.catalogModels.Length == 0)
            {
                GUILayout.Label("<i>Katalog boş — Unity Editör'de Tools → Setup Gore Body & Bones Pack (URP) çalıştır.</i>");
            }
            else
            {
                string catFilter = GoreCatalogCategoryFilters[Mathf.Clamp(_selectedCatalogCatIdx, 0, GoreCatalogCategoryFilters.Length - 1)];
                for (int i = 0; i < lib.catalogModels.Length; i++)
                {
                    GoreCatalogEntry entry = lib.catalogModels[i];
                    if (entry.prefab == null) continue;
                    if (catFilter != "Tümü" && entry.category != catFilter) continue;

                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"[{entry.category}] {entry.displayName}", GUILayout.ExpandWidth(true));
                    GUI.backgroundColor = new Color(0.32f, 0.82f, 0.44f);
                    if (GUILayout.Button("✓ Tek Yap", GUILayout.Width(76), GUILayout.Height(20)))
                    {
                        slot.prefabs = new[] { entry.prefab };
                        slot.enabled = true;
                        SaveGoreLibraryChanges(lib);
                        SetStatus($"{GoreMeshLibrary.GetSlotDisplayName(activeSlotType)} → {entry.displayName} atandı!", 1.8f);
                    }
                    GUI.backgroundColor = new Color(0.32f, 0.70f, 0.92f);
                    if (GUILayout.Button("+ Ekle", GUILayout.Width(58), GUILayout.Height(20)))
                    {
                        var list = slot.prefabs != null ? new List<GameObject>(slot.prefabs) : new List<GameObject>();
                        if (!list.Contains(entry.prefab)) list.Add(entry.prefab);
                        slot.prefabs = list.ToArray();
                        slot.enabled = true;
                        SaveGoreLibraryChanges(lib);
                        SetStatus($"{entry.displayName} varyasyon olarak eklendi.", 1.5f);
                    }
                    GUI.backgroundColor = Color.white;
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
        }

        GUILayout.EndVertical();
    }

    private void TriggerRegionTestOnNearestSwat(GoreBodyRegion region)
    {
        GetForwardTestOrigin(out Vector3 origin, out Vector3 _);
        EnemyGoreSystem best = null;

        if (GoreTestArenaController.IsPlayerInArena && GoreTestArenaController.Instance != null)
        {
            best = GoreTestArenaController.Instance.GetCurrentPadGore();
        }

        if (best == null || !best.enableGore || best.IsFullBodyExploded)
        {
            EnemyGoreSystem[] gores = FindObjectsByType<EnemyGoreSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            float bestDistSq = float.MaxValue;
            best = null;
            for (int i = 0; i < gores.Length; i++)
            {
                EnemyGoreSystem g = gores[i];
                if (g == null || !g.enableGore || g.IsFullBodyExploded) continue;
                float d = (g.transform.position - origin).sqrMagnitude;
                if (best == null || d < bestDistSq)
                {
                    best = g;
                    bestDistSq = d;
                }
            }
        }

        if (best == null)
        {
            if (GoreTestArenaController.IsPlayerInArena && GoreTestArenaController.Instance != null)
            {
                GameObject fresh = GoreTestArenaController.Instance.RespawnDummyOnPad(clearFloorPieces: false);
                if (fresh != null) best = fresh.GetComponent<EnemyGoreSystem>();
            }
            if (best == null)
            {
                SetStatus("Test edecek SWAT yok — yukarıdan '🔄 NPC Yenile' butonuna bas!", 2.2f);
                return;
            }
        }

        EnemyGoreSystem.GoreLimb targetLimb = GetGoreLimbForRegion(region);
        bool needsFreshNpc = (region == GoreBodyRegion.TorsoExplosion && best.IsFullBodyExploded)
            || (targetLimb != EnemyGoreSystem.GoreLimb.None && best.IsLimbSevered(targetLimb));

        if (needsFreshNpc && GoreTestArenaController.IsPlayerInArena && GoreTestArenaController.Instance != null)
        {
            GameObject fresh = GoreTestArenaController.Instance.RespawnDummyOnPad(clearFloorPieces: false);
            if (fresh != null)
            {
                best = fresh.GetComponent<EnemyGoreSystem>();
            }
        }

        switch (region)
        {
            case GoreBodyRegion.Head:
            case GoreBodyRegion.Neck:
                best.ForceSeverRegionForTest(EnemyGoreSystem.GoreLimb.Head, false);
                break;
            case GoreBodyRegion.LeftUpperArm:
                best.ForceSeverRegionForTest(EnemyGoreSystem.GoreLimb.LeftArm, true);
                break;
            case GoreBodyRegion.LeftLowerArmOrHand:
                best.ForceSeverRegionForTest(EnemyGoreSystem.GoreLimb.LeftArm, false);
                break;
            case GoreBodyRegion.RightUpperArm:
                best.ForceSeverRegionForTest(EnemyGoreSystem.GoreLimb.RightArm, true);
                break;
            case GoreBodyRegion.RightLowerArmOrHand:
                best.ForceSeverRegionForTest(EnemyGoreSystem.GoreLimb.RightArm, false);
                break;
            case GoreBodyRegion.TorsoExplosion:
                best.TriggerFullBodyExplosion(origin, 11.0f);
                break;
            case GoreBodyRegion.LeftUpperLeg:
                best.ForceSeverRegionForTest(EnemyGoreSystem.GoreLimb.LeftLeg, true);
                break;
            case GoreBodyRegion.LeftLowerLegOrFoot:
                best.ForceSeverRegionForTest(EnemyGoreSystem.GoreLimb.LeftLeg, false);
                break;
            case GoreBodyRegion.RightUpperLeg:
                best.ForceSeverRegionForTest(EnemyGoreSystem.GoreLimb.RightLeg, true);
                break;
            case GoreBodyRegion.RightLowerLegOrFoot:
                best.ForceSeverRegionForTest(EnemyGoreSystem.GoreLimb.RightLeg, false);
                break;
        }
        SetStatus($"{GetRegionTitle(region)} test edildi!", 2.0f);
    }

    private static EnemyGoreSystem.GoreLimb GetGoreLimbForRegion(GoreBodyRegion region)
    {
        switch (region)
        {
            case GoreBodyRegion.Head:
            case GoreBodyRegion.Neck:
                return EnemyGoreSystem.GoreLimb.Head;
            case GoreBodyRegion.LeftUpperArm:
            case GoreBodyRegion.LeftLowerArmOrHand:
                return EnemyGoreSystem.GoreLimb.LeftArm;
            case GoreBodyRegion.RightUpperArm:
            case GoreBodyRegion.RightLowerArmOrHand:
                return EnemyGoreSystem.GoreLimb.RightArm;
            case GoreBodyRegion.LeftUpperLeg:
            case GoreBodyRegion.LeftLowerLegOrFoot:
                return EnemyGoreSystem.GoreLimb.LeftLeg;
            case GoreBodyRegion.RightUpperLeg:
            case GoreBodyRegion.RightLowerLegOrFoot:
                return EnemyGoreSystem.GoreLimb.RightLeg;
            default:
                return EnemyGoreSystem.GoreLimb.None;
        }
    }

    private static bool DrawVec3SliderRow(string label, ref Vector3 v, float min, float max, string fmt, Vector3 resetVal)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(105));
        float x = GUILayout.HorizontalSlider(v.x, min, max, GUILayout.Width(76));
        float y = GUILayout.HorizontalSlider(v.y, min, max, GUILayout.Width(76));
        float z = GUILayout.HorizontalSlider(v.z, min, max, GUILayout.Width(76));
        GUILayout.Label($"{x.ToString(fmt)}/{y.ToString(fmt)}/{z.ToString(fmt)}", GUILayout.Width(92));
        bool reset = GUILayout.Button("0", GUILayout.Width(26));
        GUILayout.EndHorizontal();

        if (reset)
        {
            v = resetVal;
            return true;
        }
        if (!Mathf.Approximately(x, v.x) || !Mathf.Approximately(y, v.y) || !Mathf.Approximately(z, v.z))
        {
            v = new Vector3(x, y, z);
            return true;
        }
        return false;
    }

    private static void SaveGoreLibraryChanges(GoreMeshLibrary lib)
    {
        if (lib == null) return;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(lib);
#endif
    }

    private static string GetRegionTitle(GoreBodyRegion r)
    {
        switch (r)
        {
            case GoreBodyRegion.Head:                 return "Baş (Hasarlı Kafa & Headshot)";
            case GoreBodyRegion.Neck:                 return "Boyun (Et Kütüğü & Kemik)";
            case GoreBodyRegion.LeftUpperArm:         return "Sol Üst Kol";
            case GoreBodyRegion.LeftLowerArmOrHand:   return "Sol El / Önkol";
            case GoreBodyRegion.RightUpperArm:        return "Sağ Üst Kol";
            case GoreBodyRegion.RightLowerArmOrHand:  return "Sağ El / Önkol";
            case GoreBodyRegion.TorsoExplosion:       return "Gövde (Tam Vücut Patlama)";
            case GoreBodyRegion.LeftUpperLeg:         return "Sol Üst Bacak (Uyluk)";
            case GoreBodyRegion.LeftLowerLegOrFoot:   return "Sol Ayak / Alt Bacak";
            case GoreBodyRegion.RightUpperLeg:        return "Sağ Üst Bacak (Uyluk)";
            case GoreBodyRegion.RightLowerLegOrFoot:  return "Sağ Ayak / Alt Bacak";
            default:                                  return r.ToString();
        }
    }

    private static GoreSlotType[] GetSlotsForRegion(GoreBodyRegion r)
    {
        switch (r)
        {
            case GoreBodyRegion.Head:
                return s_SlotsHead;
            case GoreBodyRegion.Neck:
                return s_SlotsNeck;
            case GoreBodyRegion.LeftUpperArm:
            case GoreBodyRegion.RightUpperArm:
                return s_SlotsUpperArm;
            case GoreBodyRegion.LeftLowerArmOrHand:
            case GoreBodyRegion.RightLowerArmOrHand:
                return s_SlotsLowerArm;
            case GoreBodyRegion.LeftUpperLeg:
            case GoreBodyRegion.RightUpperLeg:
                return s_SlotsUpperLeg;
            case GoreBodyRegion.LeftLowerLegOrFoot:
            case GoreBodyRegion.RightLowerLegOrFoot:
                return s_SlotsLowerLeg;
            default:
                return s_SlotsTorso;
        }
    }

    private static string GetShortSlotTabLabel(GoreSlotType st)
    {
        switch (st)
        {
            case GoreSlotType.DamagedHeadReplacement: return "🧠 Hasarlı Kafa";
            case GoreSlotType.HeadshotGibs:           return "💥 Fırlayan Parçalar";
            case GoreSlotType.NeckStumpMeat:          return "🩸 Boyun Et";
            case GoreSlotType.NeckBoneTip:            return "🦴 Boyun Kemik";
            case GoreSlotType.SeveredUpperArm:
            case GoreSlotType.SeveredLowerArmOrHand:
            case GoreSlotType.SeveredUpperLeg:
            case GoreSlotType.SeveredLowerLegOrFoot:  return "🦵 Fırlayan Uzuv";
            case GoreSlotType.ArmStumpMeat:
            case GoreSlotType.LegStumpMeat:           return "🩸 Et Kütüğü";
            case GoreSlotType.ArmBoneTip:
            case GoreSlotType.LegBoneTip:             return "🦴 Kemik Ucu";
            case GoreSlotType.ExplosionSkull:         return "💀 Kafatası";
            case GoreSlotType.ExplosionJaw:           return "🦷 Çene";
            case GoreSlotType.ExplosionRibcage:       return "🫁 Kaburga";
            case GoreSlotType.ExplosionPelvis:        return "🦴 Pelvis";
            case GoreSlotType.ExplosionLongBones:     return "🦴 Kemikler";
            case GoreSlotType.ExplosionMeatChunks:    return "🥩 Et Parçaları";
            case GoreSlotType.ExplosionFloorHeaps:    return "🩸 Zemin Yığını";
            default:                                  return st.ToString();
        }
    }
}
