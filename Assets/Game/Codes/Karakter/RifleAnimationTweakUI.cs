using System;
using UnityEngine;

/// <summary>
/// AK-74 (Rifle) Tum Animasyon Hizlarini Oyun Icinden Canli Ayarlama Arayuzu [F8].
/// Duruş, Sprint (WASD), 3 Aşamalı Koşu (Prep / Running / After) ve Aksiyon (Fire / Reload / Equip)
/// animasyonlarının her birinin hızını ayrı ayrı canlı test etmeyi ve kaydetmeyi sağlar.
/// </summary>
public class RifleAnimationTweakUI : MonoBehaviour
{
    private const string PrefsKey = "RifleAnimSpeeds_ConfigV1";
    private const string EditorPendingSaveKey = "RifleAnimSpeeds_PendingEditorSave";
    private const string FireRateMigrationKey = "RifleFireCooldown_Migrated_V2";

    public static RifleAnimationTweakUI Instance { get; private set; }
    public static bool IsMenuOpen => Instance != null && Instance._showMenu;

    [Header("=== MENÜ KONTROLÜ (F8) ===")]
    [Tooltip("Oyun içi AK-74 animasyon hızı arayüzünü açma/kapatma tuşu")]
    public KeyCode menuToggleKey = KeyCode.F8;
    public bool enableInGameMenu = true;
    public bool loadSavedSettingsOnStart = true;

    [Serializable]
    private class RifleAnimSpeedSaveData
    {
        public float rifleIdleSpeed = 1.0f;
        public float rifleWalkSpeed = 1.0f;
        public float rifleRunPrepSpeed = 1.0f;
        public float rifleRunSpeed = 1.0f;
        public float rifleRunAfterSpeed = 1.0f;
        public float rifleRunPhaseBlendDuration = 0.04f;
        public float rifleFireAnimSpeed = 0.65f;
        public float rifleReloadAnimSpeed = 1.0f;
        public float rifleEquipAnimSpeed = 1.0f;
        public float rifleFireCooldown = 0.065f;
        public float rifleReloadDuration = 1.4f;
        public float rifleMagazineAnimSpeed = 1.0f;

        public float shotgunIdleSpeed = 1.0f;
        public float shotgunWalkSpeed = 1.0f;
        public float shotgunRunPrepSpeed = 1.0f;
        public float shotgunRunSpeed = 1.0f;
        public float shotgunRunAfterSpeed = 1.0f;
        public float shotgunRunPhaseBlendDuration = 0.04f;
        public float shotgunFireAnimSpeed = 1.0f;
        public float shotgunReloadPrepBeforeSpeed = 1.0f;
        public float shotgunReloadInsertSpeed = 1.0f;
        public float shotgunReloadPrepAfterSpeed = 1.0f;
        public float shotgunEquipAnimSpeed = 1.0f;
        public float shotgunFireCooldown = 1.5f;

        public float pistolIdleSpeed = 1.0f;
        public float pistolWalkSpeed = 1.0f;
        public float pistolRunSpeed = 1.0f;
        public float pistolRunTransitionDuration = 0.12f;
        public float pistolFireAnimSpeed = 1.0f;
        public float pistolReloadAnimSpeed = 0.28f;
        public float pistolEquipAnimSpeed = 1.0f;
        public float pistolUnequipAnimSpeed = 1.0f;
        public float pistolEquipFadeOutDuration = 0.16f;
        public float pistolFireCooldown = 0.15f;
        public float pistolReloadDuration = 2.08f;
        public float leftTwoHandPistolReloadAnimSpeed = 0.35f;
        public float leftTwoHandPistolReloadDuration = 1.88f;
        public bool hasPhysicalMagDropSetting = false;
        public bool dropPhysicalMagazine = true;
        public bool hasPistolTremorSettings = false;
        public bool pistolTremorEnabled = true;
        public float pistolFireTremorIntensity = 1.15f;
        public float pistolFireTremorFrequency = 38f;

        // Çift Silah (Dual-Wield) ayarları
        public bool hasDualSettings = false;
        public bool enableIndependentDualWeaponClips = true;
        public bool hideArmsInDualRifle = false;
        public float dualWieldBlendDuration = 0.14f;
        public float dualReloadUnequipSpeedMultiplier = 1.65f;
        public float dualReloadEquipSpeedMultiplier = 1.65f;
        public float dualReloadModeBlendDuration = 0.09f;
        public float dualRightHandSpeedMultiplier = 1.0f;
        public float dualLeftHandSpeedMultiplier = 1.0f;

        public float dualPistolIdleSpeed = 1.0f;
        public float dualPistolWalkSpeed = 1.0f;
        public float dualPistolRunPrepSpeed = 1.0f;
        public float dualPistolRunSpeed = 1.0f;
        public float dualPistolRunAfterSpeed = 1.0f;
        public float dualPistolRunPhaseBlendDuration = 0.04f;
        public float dualPistolFireAnimSpeed = 1.0f;
        public float dualPistolReloadAnimSpeed = 1.0f;
        public bool hasDualPistolReloadHold = false;
        public float dualPistolReloadHoldDuration = 0.55f;
        public float dualPistolEquipAnimSpeed = 1.0f;
        public float dualPistolUnequipAnimSpeed = 1.0f;
        public float dualPistolFireCooldown = 0.15f;
        public float dualPistolReloadDuration = 1.8f;

        public float dualShotgunIdleSpeed = 1.0f;
        public float dualShotgunWalkSpeed = 1.0f;
        public float dualShotgunRunPrepSpeed = 1.0f;
        public float dualShotgunRunSpeed = 1.0f;
        public float dualShotgunRunAfterSpeed = 1.0f;
        public float dualShotgunRunPhaseBlendDuration = 0.04f;
        public float dualShotgunFireAnimSpeed = 1.0f;
        public float dualShotgunReloadAnimSpeed = 1.0f;
        public float dualShotgunEquipAnimSpeed = 1.0f;
        public float dualShotgunUnequipAnimSpeed = 1.0f;
        public float dualShotgunFireCooldown = 1.5f;
        public float dualShotgunReloadDuration = 1.6f;

        public float dualRifleIdleSpeed = 1.0f;
        public float dualRifleWalkSpeed = 1.0f;
        public float dualRifleRunPrepSpeed = 1.0f;
        public float dualRifleRunSpeed = 1.0f;
        public float dualRifleRunAfterSpeed = 1.0f;
        public float dualRifleRunPhaseBlendDuration = 0.04f;
        public float dualRifleFireAnimSpeed = 0.65f;
        public float dualRifleReloadAnimSpeed = 1.0f;
        public float dualRifleEquipAnimSpeed = 1.0f;
        public float dualRifleUnequipAnimSpeed = 1.0f;
        public float dualRifleFireCooldown = 0.065f;
        public float dualRifleReloadDuration = 1.6f;

        // Çift Silah Sol Tekli El (Independent Left Hand) ayarları
        public bool hasDualLeftHandConfigs = false;
        public float dualLeftPistolIdleSpeed = 1.0f;
        public float dualLeftPistolWalkSpeed = 1.0f;
        public float dualLeftPistolRunPrepSpeed = 1.0f;
        public float dualLeftPistolRunSpeed = 1.0f;
        public float dualLeftPistolRunAfterSpeed = 1.0f;
        public float dualLeftPistolRunPhaseBlendDuration = 0.04f;
        public float dualLeftPistolFireAnimSpeed = 1.0f;
        public float dualLeftPistolReloadAnimSpeed = 1.0f;
        public float dualLeftPistolReloadHoldDuration = 0.55f;
        public float dualLeftPistolEquipAnimSpeed = 1.0f;
        public float dualLeftPistolUnequipAnimSpeed = 1.0f;
        public float dualLeftPistolFireCooldown = 0.15f;

        public float dualLeftShotgunIdleSpeed = 1.0f;
        public float dualLeftShotgunWalkSpeed = 1.0f;
        public float dualLeftShotgunRunPrepSpeed = 1.0f;
        public float dualLeftShotgunRunSpeed = 1.0f;
        public float dualLeftShotgunRunAfterSpeed = 1.0f;
        public float dualLeftShotgunRunPhaseBlendDuration = 0.04f;
        public float dualLeftShotgunFireAnimSpeed = 1.0f;
        public float dualLeftShotgunReloadAnimSpeed = 1.0f;
        public float dualLeftShotgunEquipAnimSpeed = 1.0f;
        public float dualLeftShotgunUnequipAnimSpeed = 1.0f;
        public float dualLeftShotgunFireCooldown = 1.5f;

        public float dualLeftRifleIdleSpeed = 1.0f;
        public float dualLeftRifleWalkSpeed = 1.0f;
        public float dualLeftRifleRunPrepSpeed = 1.0f;
        public float dualLeftRifleRunSpeed = 1.0f;
        public float dualLeftRifleRunAfterSpeed = 1.0f;
        public float dualLeftRifleRunPhaseBlendDuration = 0.04f;
        public float dualLeftRifleFireAnimSpeed = 0.65f;
        public float dualLeftRifleReloadAnimSpeed = 1.0f;
        public float dualLeftRifleEquipAnimSpeed = 1.0f;
        public float dualLeftRifleUnequipAnimSpeed = 1.0f;
        public float dualLeftRifleFireCooldown = 0.065f;

        // Silah bazlı geçiş yumuşaklığı (State Crossfade) ayarları
        public bool hasTransitionConfigs = false;
        public WeaponAnimationSystem.WeaponTransitionConfig twoHandPistolTransitions = new WeaponAnimationSystem.WeaponTransitionConfig();
        public WeaponAnimationSystem.WeaponTransitionConfig twoHandShotgunTransitions = new WeaponAnimationSystem.WeaponTransitionConfig();
        public WeaponAnimationSystem.WeaponTransitionConfig twoHandRifleTransitions = new WeaponAnimationSystem.WeaponTransitionConfig();
        public WeaponAnimationSystem.WeaponTransitionConfig dualPistolTransitions = new WeaponAnimationSystem.WeaponTransitionConfig();
        public WeaponAnimationSystem.WeaponTransitionConfig dualShotgunTransitions = new WeaponAnimationSystem.WeaponTransitionConfig();
        public WeaponAnimationSystem.WeaponTransitionConfig dualRifleTransitions = new WeaponAnimationSystem.WeaponTransitionConfig();

        // Sol Tabanca (Dual_Pistol) F8 canlı el hizası ofsetleri
        public bool hasLeftPistolSocketFineOffset = false;
        public Vector3 leftPistolSocketFinePos = Vector3.zero;
        public Vector3 leftPistolSocketFineRot = Vector3.zero;
    }

    private Player1 _player;
    private WeaponAnimationSystem _animSys;
    private Vector3 _leftPistolFinePos = Vector3.zero;
    private Vector3 _leftPistolFineRot = Vector3.zero;

    private bool _showMenu = false;
    private int _selectedWeaponTab = 0; // 0: AK-74, 1: Pompali, 2: Tabanca, 3: Cift Silah
    private int _dualSubWeaponTab = 1;  // 0: AK-74, 1: Pompali, 2: Tabanca
    private int _dualHandEditMode = 1;  // 0: Sol Tekli Silah, 1: Sag Tekli Silah, 2: Ikisi (Senkron)
    private int _pendingWeaponTab = -1;
    private int _pendingDualSubWeaponTab = -1;
    private int _pendingDualHandEditMode = -1;
    private bool _resetScrollOnLayout = false;
    private Rect _windowRect = new Rect(20, 20, 575, 680);
    private Vector2 _scrollPos = Vector2.zero;
    private float _saveFeedbackTimer = 0f;
    private string _saveFeedbackMessage = "✓ Hız ayarları kaydedildi! (Play modundan çıkınca da korunur)";
    private string _startupBaselineJson = "";
    private OnGuiRelay _guiRelay;
    private WeaponMagazineReload _cachedRifleMag;
    private GameObject _cachedRifleMagOwner;
    private WeaponMagazineReload _cachedPistolMag;
    private GameObject _cachedPistolMagOwner;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        _guiRelay = OnGuiRelay.Create(gameObject, DrawGuiInternal, true);
    }

    void Start()
    {
        CacheReferences();
        if (loadSavedSettingsOnStart && PlayerPrefs.HasKey(PrefsKey))
        {
            ImportFromJson(PlayerPrefs.GetString(PrefsKey));
        }

        if (!PlayerPrefs.HasKey(FireRateMigrationKey) && _player != null)
        {
            _player.Fire_Cooldown_Rifle = 0.065f;
            PlayerPrefs.SetInt(FireRateMigrationKey, 1);
            if (PlayerPrefs.HasKey(PrefsKey))
            {
                PlayerPrefs.SetString(PrefsKey, ExportToJson());
            }
            PlayerPrefs.Save();
        }
        _startupBaselineJson = ExportToJson();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void CacheReferences()
    {
        if (_player == null) _player = GetComponent<Player1>() ?? FindFirstObjectByType<Player1>();
        if (_animSys == null) _animSys = GetComponent<WeaponAnimationSystem>() ?? WeaponAnimationSystem.Instance ?? FindFirstObjectByType<WeaponAnimationSystem>();
    }

    private WeaponMagazineReload GetRifleMagazineReload()
    {
        CacheReferences();
        if (_player == null) return null;

        GameObject owner = _player.Rifle != null ? _player.Rifle : _player.Dual_Rifle;
        if (_cachedRifleMagOwner == owner && _cachedRifleMag != null)
        {
            return !_cachedRifleMag.isPistol ? _cachedRifleMag : null;
        }

        WeaponMagazineReload mag = null;
        if (_player.Rifle != null)
        {
            mag = _player.Rifle.GetComponentInChildren<WeaponMagazineReload>(true);
        }
        if (mag == null && _player.Dual_Rifle != null)
        {
            mag = _player.Dual_Rifle.GetComponentInChildren<WeaponMagazineReload>(true);
        }
        _cachedRifleMagOwner = owner;
        _cachedRifleMag = mag;
        return (mag != null && !mag.isPistol) ? mag : null;
    }

    private WeaponMagazineReload GetPistolMagazineReload()
    {
        CacheReferences();
        if (_player == null) return null;

        GameObject owner = _player.Pistol != null ? _player.Pistol : _player.Dual_Pistol;
        if (_cachedPistolMagOwner == owner && _cachedPistolMag != null)
        {
            return _cachedPistolMag.isPistol ? _cachedPistolMag : null;
        }

        WeaponMagazineReload mag = null;
        if (_player.Pistol != null)
        {
            mag = _player.Pistol.GetComponentInChildren<WeaponMagazineReload>(true);
        }
        if (mag == null && _player.Dual_Pistol != null)
        {
            mag = _player.Dual_Pistol.GetComponentInChildren<WeaponMagazineReload>(true);
        }
        _cachedPistolMagOwner = owner;
        _cachedPistolMag = mag;
        return (mag != null && mag.isPistol) ? mag : null;
    }

    private void ApplyPhysicalMagDropToPistols(bool enabled)
    {
        CacheReferences();
        if (_player == null) return;
        if (_player.Pistol != null)
        {
            var mag = _player.Pistol.GetComponentInChildren<WeaponMagazineReload>(true);
            if (mag != null && mag.isPistol) mag.dropPhysicalMagazine = enabled;
        }
        if (_player.Dual_Pistol != null)
        {
            var mag = _player.Dual_Pistol.GetComponentInChildren<WeaponMagazineReload>(true);
            if (mag != null && mag.isPistol) mag.dropPhysicalMagazine = enabled;
        }
    }

    private static bool IsFiniteVec3(Vector3 v)
    {
        return !float.IsNaN(v.x) && !float.IsInfinity(v.x)
            && !float.IsNaN(v.y) && !float.IsInfinity(v.y)
            && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
    }

    public void ReapplySavedLeftPistolFineOffset()
    {
        CacheReferences();
        if (_player == null || _player.Dual_Pistol == null) return;
        FPSWeaponSocket sock = _player.Dual_Pistol.GetComponent<FPSWeaponSocket>();
        if (sock == null) return;
        sock.liveFinePositionOffset = _leftPistolFinePos;
        sock.liveFineRotationOffset = _leftPistolFineRot;
        sock.ApplyOffsets();
    }

    private void ApplyRifleMagazineSpeed(float speed)
    {
        float clamped = Mathf.Clamp(speed, 0.10f, 3.00f);
        CacheReferences();
        if (_player == null) return;

        if (_player.Rifle != null)
        {
            var mag = _player.Rifle.GetComponentInChildren<WeaponMagazineReload>(true);
            if (mag != null && !mag.isPistol)
            {
                mag.useIndependentAnimationSpeed = true;
                mag.animationSpeed = clamped;
            }
        }

        if (_player.Dual_Rifle != null)
        {
            var dualMag = _player.Dual_Rifle.GetComponentInChildren<WeaponMagazineReload>(true);
            if (dualMag != null && !dualMag.isPistol)
            {
                dualMag.useIndependentAnimationSpeed = true;
                dualMag.animationSpeed = clamped;
            }
        }
    }

    void Update()
    {
        if (_saveFeedbackTimer > 0f)
        {
            _saveFeedbackTimer = Mathf.Max(0f, _saveFeedbackTimer - Time.unscaledDeltaTime);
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

    private void SetMenuVisible(bool visible)
    {
        _showMenu = visible;
        if (_guiRelay != null) _guiRelay.SetActive(_showMenu && enableInGameMenu);
        if (_showMenu)
        {
            CacheReferences();
            if (_player != null)
            {
                if (_player.Dual_Weapon_Mode) _selectedWeaponTab = 3;
                else if (_player.Right_Gun_ID == 1) _selectedWeaponTab = 2;
                else if (_player.Right_Gun_ID == 2) _selectedWeaponTab = 1;
                else if (_player.Right_Gun_ID == 3) _selectedWeaponTab = 0;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!WeaponSwaySystem.IsMenuOpen && !WeaponVFXManager.IsMenuOpen && !EnemyArenaSpawnerUI.IsMenuOpen && !AudioTweakUI.IsMenuOpen
                 && (Player1.Instance == null || !Player1.Instance.IsDead))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    // =========================================================================
    // KAYDETME / YÜKLEME (JSON + PLAY MODE -> EDITOR AKTARIMI)
    // =========================================================================

    public string ExportToJson()
    {
        CacheReferences();
        RifleAnimSpeedSaveData data = new RifleAnimSpeedSaveData();
        if (_animSys != null)
        {
            data.rifleIdleSpeed = _animSys.rifleIdleSpeed;
            data.rifleWalkSpeed = _animSys.rifleWalkSpeed;
            data.rifleRunPrepSpeed = _animSys.rifleRunPrepSpeed;
            data.rifleRunSpeed = _animSys.rifleRunSpeed;
            data.rifleRunAfterSpeed = _animSys.rifleRunAfterSpeed;
            data.rifleRunPhaseBlendDuration = _animSys.rifleRunPhaseBlendDuration;
            data.rifleFireAnimSpeed = _animSys.rifleFireAnimSpeed;
            data.rifleReloadAnimSpeed = _animSys.rifleReloadAnimSpeed;
            data.rifleEquipAnimSpeed = _animSys.rifleEquipAnimSpeed;

            data.shotgunIdleSpeed = _animSys.shotgunIdleSpeed;
            data.shotgunWalkSpeed = _animSys.shotgunWalkSpeed;
            data.shotgunRunPrepSpeed = _animSys.shotgunRunPrepSpeed;
            data.shotgunRunSpeed = _animSys.shotgunRunSpeed;
            data.shotgunRunAfterSpeed = _animSys.shotgunRunAfterSpeed;
            data.shotgunRunPhaseBlendDuration = _animSys.shotgunRunPhaseBlendDuration;
            data.shotgunFireAnimSpeed = _animSys.shotgunFireAnimSpeed;
            data.shotgunReloadPrepBeforeSpeed = _animSys.shotgunReloadPrepBeforeSpeed;
            data.shotgunReloadInsertSpeed = _animSys.shotgunReloadInsertSpeed;
            data.shotgunReloadPrepAfterSpeed = _animSys.shotgunReloadPrepAfterSpeed;
            data.shotgunEquipAnimSpeed = _animSys.shotgunEquipAnimSpeed;

            data.pistolIdleSpeed = _animSys.pistolIdleSpeed;
            data.pistolWalkSpeed = _animSys.pistolWalkSpeed;
            data.pistolRunSpeed = _animSys.pistolRunSpeed;
            var twoHandPistolTr = _animSys.GetTransitionConfig(false, 1);
            data.pistolRunTransitionDuration = twoHandPistolTr.runTransition;
            data.pistolFireAnimSpeed = _animSys.pistolAnimSpeed;
            data.pistolReloadAnimSpeed = _animSys.pistolReloadAnimSpeed;
            data.leftTwoHandPistolReloadAnimSpeed = _animSys.leftTwoHandPistolReloadAnimSpeed;
            data.pistolEquipAnimSpeed = _animSys.pistolEquipAnimSpeed;
            data.pistolUnequipAnimSpeed = _animSys.pistolUnequipAnimSpeed;
            data.pistolEquipFadeOutDuration = twoHandPistolTr.equipFadeOut;

            data.hasTransitionConfigs = true;
            data.twoHandPistolTransitions = CloneSyncedTransition(_animSys.GetTransitionConfig(false, 1));
            data.twoHandShotgunTransitions = CloneSyncedTransition(_animSys.GetTransitionConfig(false, 2));
            data.twoHandRifleTransitions = CloneSyncedTransition(_animSys.GetTransitionConfig(false, 3));
            data.dualPistolTransitions = CloneSyncedTransition(_animSys.GetTransitionConfig(true, 1));
            data.dualShotgunTransitions = CloneSyncedTransition(_animSys.GetTransitionConfig(true, 2));
            data.dualRifleTransitions = CloneSyncedTransition(_animSys.GetTransitionConfig(true, 3));

            data.hasDualSettings = true;
            data.enableIndependentDualWeaponClips = _animSys.enableIndependentDualWeaponClips;
            data.hideArmsInDualRifle = _animSys.hideArmsInDualRifle;
            data.dualWieldBlendDuration = _animSys.dualWieldBlendDuration;
            data.dualReloadUnequipSpeedMultiplier = _animSys.dualReloadUnequipSpeedMultiplier;
            data.dualReloadEquipSpeedMultiplier = _animSys.dualReloadEquipSpeedMultiplier;
            data.dualReloadModeBlendDuration = _animSys.dualReloadModeBlendDuration;
            data.dualRightHandSpeedMultiplier = _animSys.dualRightHandSpeedMultiplier;
            data.dualLeftHandSpeedMultiplier = _animSys.dualLeftHandSpeedMultiplier;

            var dp = _animSys.GetDualWeaponSpeeds(1, false);
            data.dualPistolIdleSpeed = dp.idleSpeed;
            data.dualPistolWalkSpeed = dp.walkSpeed;
            data.dualPistolRunPrepSpeed = dp.runPrepSpeed;
            data.dualPistolRunSpeed = dp.runSpeed;
            data.dualPistolRunAfterSpeed = dp.runAfterSpeed;
            data.dualPistolRunPhaseBlendDuration = dp.runPhaseBlendDuration;
            data.dualPistolFireAnimSpeed = dp.fireAnimSpeed;
            data.dualPistolReloadAnimSpeed = dp.reloadAnimSpeed;
            data.hasDualPistolReloadHold = true;
            data.dualPistolReloadHoldDuration = dp.reloadBottomHoldDuration;
            data.dualPistolEquipAnimSpeed = dp.equipAnimSpeed;
            data.dualPistolUnequipAnimSpeed = dp.unequipAnimSpeed;

            var ds = _animSys.GetDualWeaponSpeeds(2, false);
            data.dualShotgunIdleSpeed = ds.idleSpeed;
            data.dualShotgunWalkSpeed = ds.walkSpeed;
            data.dualShotgunRunPrepSpeed = ds.runPrepSpeed;
            data.dualShotgunRunSpeed = ds.runSpeed;
            data.dualShotgunRunAfterSpeed = ds.runAfterSpeed;
            data.dualShotgunRunPhaseBlendDuration = ds.runPhaseBlendDuration;
            data.dualShotgunFireAnimSpeed = ds.fireAnimSpeed;
            data.dualShotgunReloadAnimSpeed = ds.reloadAnimSpeed;
            data.dualShotgunEquipAnimSpeed = ds.equipAnimSpeed;
            data.dualShotgunUnequipAnimSpeed = ds.unequipAnimSpeed;

            var dr = _animSys.GetDualWeaponSpeeds(3, false);
            data.dualRifleIdleSpeed = dr.idleSpeed;
            data.dualRifleWalkSpeed = dr.walkSpeed;
            data.dualRifleRunPrepSpeed = dr.runPrepSpeed;
            data.dualRifleRunSpeed = dr.runSpeed;
            data.dualRifleRunAfterSpeed = dr.runAfterSpeed;
            data.dualRifleRunPhaseBlendDuration = dr.runPhaseBlendDuration;
            data.dualRifleFireAnimSpeed = dr.fireAnimSpeed;
            data.dualRifleReloadAnimSpeed = dr.reloadAnimSpeed;
            data.dualRifleEquipAnimSpeed = dr.equipAnimSpeed;
            data.dualRifleUnequipAnimSpeed = dr.unequipAnimSpeed;

            data.hasDualLeftHandConfigs = true;
            var dlp = _animSys.GetDualWeaponSpeeds(1, true);
            data.dualLeftPistolIdleSpeed = dlp.idleSpeed;
            data.dualLeftPistolWalkSpeed = dlp.walkSpeed;
            data.dualLeftPistolRunPrepSpeed = dlp.runPrepSpeed;
            data.dualLeftPistolRunSpeed = dlp.runSpeed;
            data.dualLeftPistolRunAfterSpeed = dlp.runAfterSpeed;
            data.dualLeftPistolRunPhaseBlendDuration = dlp.runPhaseBlendDuration;
            data.dualLeftPistolFireAnimSpeed = dlp.fireAnimSpeed;
            data.dualLeftPistolReloadAnimSpeed = dlp.reloadAnimSpeed;
            data.dualLeftPistolReloadHoldDuration = dlp.reloadBottomHoldDuration;
            data.dualLeftPistolEquipAnimSpeed = dlp.equipAnimSpeed;
            data.dualLeftPistolUnequipAnimSpeed = dlp.unequipAnimSpeed;

            var dls = _animSys.GetDualWeaponSpeeds(2, true);
            data.dualLeftShotgunIdleSpeed = dls.idleSpeed;
            data.dualLeftShotgunWalkSpeed = dls.walkSpeed;
            data.dualLeftShotgunRunPrepSpeed = dls.runPrepSpeed;
            data.dualLeftShotgunRunSpeed = dls.runSpeed;
            data.dualLeftShotgunRunAfterSpeed = dls.runAfterSpeed;
            data.dualLeftShotgunRunPhaseBlendDuration = dls.runPhaseBlendDuration;
            data.dualLeftShotgunFireAnimSpeed = dls.fireAnimSpeed;
            data.dualLeftShotgunReloadAnimSpeed = dls.reloadAnimSpeed;
            data.dualLeftShotgunEquipAnimSpeed = dls.equipAnimSpeed;
            data.dualLeftShotgunUnequipAnimSpeed = dls.unequipAnimSpeed;

            var dlr = _animSys.GetDualWeaponSpeeds(3, true);
            data.dualLeftRifleIdleSpeed = dlr.idleSpeed;
            data.dualLeftRifleWalkSpeed = dlr.walkSpeed;
            data.dualLeftRifleRunPrepSpeed = dlr.runPrepSpeed;
            data.dualLeftRifleRunSpeed = dlr.runSpeed;
            data.dualLeftRifleRunAfterSpeed = dlr.runAfterSpeed;
            data.dualLeftRifleRunPhaseBlendDuration = dlr.runPhaseBlendDuration;
            data.dualLeftRifleFireAnimSpeed = dlr.fireAnimSpeed;
            data.dualLeftRifleReloadAnimSpeed = dlr.reloadAnimSpeed;
            data.dualLeftRifleEquipAnimSpeed = dlr.equipAnimSpeed;
            data.dualLeftRifleUnequipAnimSpeed = dlr.unequipAnimSpeed;
        }
        if (_player != null)
        {
            data.rifleFireCooldown = _player.Fire_Cooldown_Rifle;
            data.rifleReloadDuration = _player.Rifle_Reload_Duration;
            data.shotgunFireCooldown = _player.Fire_Cooldown_Shotgun;
            data.pistolFireCooldown = _player.Fire_Cooldown_Pistol;
            data.pistolReloadDuration = _player.Pistol_Reload_Duration;
            data.leftTwoHandPistolReloadDuration = _player.Left_TwoHand_Pistol_Reload_Duration;

            data.hasDualSettings = true;
            data.dualPistolFireCooldown = _player.Dual_Fire_Cooldown_Pistol;
            data.dualShotgunFireCooldown = _player.Dual_Fire_Cooldown_Shotgun;
            data.dualRifleFireCooldown = _player.Dual_Fire_Cooldown_Rifle;
            data.dualLeftPistolFireCooldown = _player.Dual_Left_Fire_Cooldown_Pistol;
            data.dualLeftShotgunFireCooldown = _player.Dual_Left_Fire_Cooldown_Shotgun;
            data.dualLeftRifleFireCooldown = _player.Dual_Left_Fire_Cooldown_Rifle;
            data.dualPistolReloadDuration = _player.Dual_Reload_Duration_Pistol;
            data.dualShotgunReloadDuration = _player.Dual_Reload_Duration_Shotgun;
            data.dualRifleReloadDuration = _player.Dual_Reload_Duration_Rifle;
        }
        var rifleMag = GetRifleMagazineReload();
        if (rifleMag != null)
        {
            data.rifleMagazineAnimSpeed = rifleMag.animationSpeed;
        }
        var pistolMag = GetPistolMagazineReload();
        if (pistolMag != null)
        {
            data.hasPhysicalMagDropSetting = true;
            data.dropPhysicalMagazine = pistolMag.dropPhysicalMagazine;
        }
        WeaponSwaySystem sway = WeaponSwaySystem.Instance != null ? WeaponSwaySystem.Instance : FindFirstObjectByType<WeaponSwaySystem>();
        if (sway != null)
        {
            data.hasPistolTremorSettings = true;
            data.pistolTremorEnabled = sway.pistolTremorEnabled;
            data.pistolFireTremorIntensity = sway.pistolFireTremorIntensity;
            data.pistolFireTremorFrequency = sway.pistolFireTremorFrequency;
        }
        data.hasLeftPistolSocketFineOffset = true;
        data.leftPistolSocketFinePos = _leftPistolFinePos;
        data.leftPistolSocketFineRot = _leftPistolFineRot;
        return JsonUtility.ToJson(data);
    }

    private static WeaponAnimationSystem.WeaponTransitionConfig CloneSyncedTransition(WeaponAnimationSystem.WeaponTransitionConfig src)
    {
        WeaponAnimationSystem.WeaponTransitionConfig copy = src.Clone();
        copy.hasReloadStateTransitions = true;
        copy.reloadFadeIn = copy.reloadFromIdleFadeIn;
        copy.reloadFadeOut = copy.reloadToIdleFadeOut;
        return copy;
    }

    private static WeaponAnimationSystem.WeaponTransitionConfig SanitizeTransitionConfig(
        WeaponAnimationSystem.WeaponTransitionConfig incoming,
        WeaponAnimationSystem.WeaponTransitionConfig fallback)
    {
        if (incoming == null || incoming.IsUninitializedZero())
        {
            return fallback.Clone();
        }
        WeaponAnimationSystem.WeaponTransitionConfig c = incoming.Clone();
        c.idleTransition = c.idleTransition > 0.005f ? Mathf.Clamp(c.idleTransition, 0.01f, 0.50f) : fallback.idleTransition;
        c.walkTransition = c.walkTransition > 0.005f ? Mathf.Clamp(c.walkTransition, 0.01f, 0.50f) : fallback.walkTransition;
        c.runTransition = c.runTransition > 0.005f ? Mathf.Clamp(c.runTransition, 0.01f, 0.50f) : fallback.runTransition;
        c.fireFadeIn = Mathf.Clamp(c.fireFadeIn, 0f, 0.25f);
        c.fireFadeOut = Mathf.Clamp(c.fireFadeOut, 0f, 0.40f);
        c.fireFromRunTransition = incoming.fireFromRunTransition > 0.005f
            ? Mathf.Clamp(incoming.fireFromRunTransition, 0.02f, 0.30f)
            : fallback.fireFromRunTransition;
        c.generalSmoothness = incoming.generalSmoothness > 0.005f
            ? Mathf.Clamp(incoming.generalSmoothness, 0.01f, 0.40f)
            : c.idleTransition;
        c.reloadFadeIn = Mathf.Clamp(c.reloadFadeIn, 0f, 0.30f);
        c.reloadFadeOut = Mathf.Clamp(c.reloadFadeOut, 0f, 0.40f);
        c.equipFadeIn = Mathf.Clamp(c.equipFadeIn, 0f, 0.30f);
        c.equipFadeOut = Mathf.Clamp(c.equipFadeOut, 0f, 0.45f);
        c.unequipFadeIn = Mathf.Clamp(c.unequipFadeIn, 0f, 0.30f);
        c.unequipFadeOut = Mathf.Clamp(c.unequipFadeOut, 0f, 0.30f);
        c.interruptFadeOut = c.interruptFadeOut > 0.005f ? Mathf.Clamp(c.interruptFadeOut, 0.01f, 0.30f) : fallback.interruptFadeOut;
        if (!incoming.hasReloadStateTransitions)
        {
            float baseIn = Mathf.Clamp(c.reloadFadeIn, 0f, 0.40f);
            float baseOut = Mathf.Clamp(c.reloadFadeOut, 0f, 0.40f);
            float baseInt = c.interruptFadeOut > 0.005f ? Mathf.Clamp(c.interruptFadeOut, 0.01f, 0.40f) : fallback.reloadInterruptFadeOut;
            c.reloadFromIdleFadeIn = baseIn;
            c.reloadFromWalkFadeIn = baseIn;
            c.reloadFromRunFadeIn = Mathf.Max(baseIn, fallback.reloadFromRunFadeIn);
            c.reloadFromFireFadeIn = baseIn;
            c.reloadToIdleFadeOut = baseOut;
            c.reloadToWalkFadeOut = baseOut;
            c.reloadToRunFadeOut = baseOut;
            c.reloadInterruptFadeOut = baseInt;
            c.hasReloadStateTransitions = true;
        }
        else
        {
            c.reloadFromIdleFadeIn = Mathf.Clamp(c.reloadFromIdleFadeIn, 0f, 0.40f);
            c.reloadFromWalkFadeIn = Mathf.Clamp(c.reloadFromWalkFadeIn, 0f, 0.40f);
            c.reloadFromRunFadeIn = Mathf.Clamp(c.reloadFromRunFadeIn, 0f, 0.40f);
            c.reloadFromFireFadeIn = Mathf.Clamp(c.reloadFromFireFadeIn, 0f, 0.40f);
            c.reloadToIdleFadeOut = Mathf.Clamp(c.reloadToIdleFadeOut, 0f, 0.40f);
            c.reloadToWalkFadeOut = Mathf.Clamp(c.reloadToWalkFadeOut, 0f, 0.40f);
            c.reloadToRunFadeOut = Mathf.Clamp(c.reloadToRunFadeOut, 0f, 0.40f);
            c.reloadInterruptFadeOut = c.reloadInterruptFadeOut > 0.005f
                ? Mathf.Clamp(c.reloadInterruptFadeOut, 0.01f, 0.40f)
                : fallback.reloadInterruptFadeOut;
            c.reloadFadeIn = c.reloadFromIdleFadeIn;
            c.reloadFadeOut = c.reloadToIdleFadeOut;
        }
        return c;
    }

    private void ApplyRifleData(RifleAnimSpeedSaveData data)
    {
        if (data == null) return;
        if (_animSys != null)
        {
            _animSys.rifleIdleSpeed = data.rifleIdleSpeed;
            _animSys.rifleWalkSpeed = data.rifleWalkSpeed;
            _animSys.rifleRunPrepSpeed = data.rifleRunPrepSpeed;
            _animSys.rifleRunSpeed = data.rifleRunSpeed;
            _animSys.rifleRunAfterSpeed = data.rifleRunAfterSpeed;
            _animSys.rifleRunPhaseBlendDuration = data.rifleRunPhaseBlendDuration;
            _animSys.rifleFireAnimSpeed = data.rifleFireAnimSpeed;
            _animSys.rifleReloadAnimSpeed = data.rifleReloadAnimSpeed;
            _animSys.rifleEquipAnimSpeed = data.rifleEquipAnimSpeed;

            if (data.hasTransitionConfigs)
            {
                _animSys.GetTransitionConfig(false, 3).CopyFrom(
                    SanitizeTransitionConfig(data.twoHandRifleTransitions, WeaponAnimationSystem.WeaponTransitionConfig.CreateDefaultTwoHandRifle()));
            }
        }
        if (_player != null)
        {
            _player.Fire_Cooldown_Rifle = data.rifleFireCooldown;
            _player.Rifle_Reload_Duration = data.rifleReloadDuration;
        }
        float magSpeed = data.rifleMagazineAnimSpeed > 0.01f ? data.rifleMagazineAnimSpeed : 1.0f;
        ApplyRifleMagazineSpeed(magSpeed);
    }

    private void ApplyShotgunData(RifleAnimSpeedSaveData data)
    {
        if (data == null) return;
        if (_animSys != null)
        {
            _animSys.shotgunIdleSpeed = data.shotgunIdleSpeed > 0.01f ? data.shotgunIdleSpeed : 1.0f;
            _animSys.shotgunWalkSpeed = data.shotgunWalkSpeed > 0.01f ? data.shotgunWalkSpeed : 1.0f;
            _animSys.shotgunRunPrepSpeed = data.shotgunRunPrepSpeed > 0.01f ? data.shotgunRunPrepSpeed : 1.0f;
            _animSys.shotgunRunSpeed = data.shotgunRunSpeed > 0.01f ? data.shotgunRunSpeed : 1.0f;
            _animSys.shotgunRunAfterSpeed = data.shotgunRunAfterSpeed > 0.01f ? data.shotgunRunAfterSpeed : 1.0f;
            _animSys.shotgunRunPhaseBlendDuration = data.shotgunRunPhaseBlendDuration > 0.001f ? data.shotgunRunPhaseBlendDuration : 0.04f;
            _animSys.shotgunFireAnimSpeed = data.shotgunFireAnimSpeed > 0.01f ? data.shotgunFireAnimSpeed : 1.0f;
            _animSys.shotgunReloadPrepBeforeSpeed = data.shotgunReloadPrepBeforeSpeed > 0.01f ? data.shotgunReloadPrepBeforeSpeed : 1.0f;
            _animSys.shotgunReloadInsertSpeed = data.shotgunReloadInsertSpeed > 0.01f ? data.shotgunReloadInsertSpeed : 1.0f;
            _animSys.shotgunReloadPrepAfterSpeed = data.shotgunReloadPrepAfterSpeed > 0.01f ? data.shotgunReloadPrepAfterSpeed : 1.0f;
            _animSys.shotgunEquipAnimSpeed = data.shotgunEquipAnimSpeed > 0.01f ? data.shotgunEquipAnimSpeed : 1.0f;

            if (data.hasTransitionConfigs)
            {
                _animSys.GetTransitionConfig(false, 2).CopyFrom(
                    SanitizeTransitionConfig(data.twoHandShotgunTransitions, WeaponAnimationSystem.WeaponTransitionConfig.CreateDefaultTwoHandShotgun()));
            }
        }
        if (_player != null && data.shotgunFireCooldown > 0.01f)
        {
            _player.Fire_Cooldown_Shotgun = data.shotgunFireCooldown;
        }
    }

    private void ApplyPistolData(RifleAnimSpeedSaveData data)
    {
        if (data == null) return;
        if (_animSys != null)
        {
            if (data.pistolIdleSpeed > 0.01f) _animSys.pistolIdleSpeed = data.pistolIdleSpeed;
            if (data.pistolWalkSpeed > 0.01f) _animSys.pistolWalkSpeed = data.pistolWalkSpeed;
            if (data.pistolRunSpeed > 0.01f) _animSys.pistolRunSpeed = data.pistolRunSpeed;
            if (data.pistolRunTransitionDuration > 0.001f) _animSys.pistolRunTransitionDuration = data.pistolRunTransitionDuration;
            if (data.pistolFireAnimSpeed > 0.01f) _animSys.pistolAnimSpeed = data.pistolFireAnimSpeed;
            if (data.pistolReloadAnimSpeed > 0.01f) _animSys.pistolReloadAnimSpeed = data.pistolReloadAnimSpeed;
            if (data.leftTwoHandPistolReloadAnimSpeed > 0.01f) _animSys.leftTwoHandPistolReloadAnimSpeed = data.leftTwoHandPistolReloadAnimSpeed;
            if (data.pistolEquipAnimSpeed > 0.01f) _animSys.pistolEquipAnimSpeed = data.pistolEquipAnimSpeed;
            if (data.pistolUnequipAnimSpeed > 0.01f) _animSys.pistolUnequipAnimSpeed = data.pistolUnequipAnimSpeed;
            if (data.pistolEquipFadeOutDuration > 0.01f) _animSys.pistolEquipFadeOutDuration = Mathf.Clamp(data.pistolEquipFadeOutDuration, 0.04f, 0.40f);

            var pistolTr = _animSys.GetTransitionConfig(false, 1);
            if (data.hasTransitionConfigs)
            {
                pistolTr.CopyFrom(
                    SanitizeTransitionConfig(data.twoHandPistolTransitions, WeaponAnimationSystem.WeaponTransitionConfig.CreateDefaultTwoHandPistol()));
            }
            else
            {
                if (data.pistolRunTransitionDuration > 0.001f) pistolTr.runTransition = Mathf.Clamp(data.pistolRunTransitionDuration, 0.01f, 0.50f);
                if (data.pistolEquipFadeOutDuration > 0.01f) pistolTr.equipFadeOut = Mathf.Clamp(data.pistolEquipFadeOutDuration, 0f, 0.45f);
            }
        }
        if (_player != null)
        {
            if (data.pistolFireCooldown > 0.01f) _player.Fire_Cooldown_Pistol = data.pistolFireCooldown;
            if (data.pistolReloadDuration > 0.05f) _player.Pistol_Reload_Duration = data.pistolReloadDuration;
            if (data.leftTwoHandPistolReloadDuration > 0.05f) _player.Left_TwoHand_Pistol_Reload_Duration = data.leftTwoHandPistolReloadDuration;
        }
        if (data.hasPhysicalMagDropSetting)
        {
            ApplyPhysicalMagDropToPistols(data.dropPhysicalMagazine);
        }
        if (data.hasLeftPistolSocketFineOffset)
        {
            Vector3 p = IsFiniteVec3(data.leftPistolSocketFinePos) ? data.leftPistolSocketFinePos : Vector3.zero;
            Vector3 r = IsFiniteVec3(data.leftPistolSocketFineRot) ? data.leftPistolSocketFineRot : Vector3.zero;
            _leftPistolFinePos = new Vector3(
                Mathf.Clamp(p.x, -0.5f, 0.5f),
                Mathf.Clamp(p.y, -0.5f, 0.5f),
                Mathf.Clamp(p.z, -0.5f, 0.5f));
            _leftPistolFineRot = new Vector3(
                Mathf.Clamp(r.x, -180f, 180f),
                Mathf.Clamp(r.y, -180f, 180f),
                Mathf.Clamp(r.z, -180f, 180f));
            ReapplySavedLeftPistolFineOffset();
        }
        if (data.hasPistolTremorSettings)
        {
            WeaponSwaySystem sway = WeaponSwaySystem.Instance != null ? WeaponSwaySystem.Instance : FindFirstObjectByType<WeaponSwaySystem>();
            if (sway != null)
            {
                sway.pistolTremorEnabled = data.pistolTremorEnabled;
                sway.pistolFireTremorIntensity = Mathf.Clamp(data.pistolFireTremorIntensity, 0f, 2.5f);
                sway.pistolFireTremorFrequency = Mathf.Clamp(data.pistolFireTremorFrequency, 18f, 60f);
            }
        }
    }

    private void ApplyDualWieldData(RifleAnimSpeedSaveData data)
    {
        if (data == null || !data.hasDualSettings) return;
        if (_animSys != null)
        {
            _animSys.SetIndependentDualWeaponClipsEnabled(data.enableIndependentDualWeaponClips);
            _animSys.SetHideArmsInDualRifle(data.hideArmsInDualRifle);
            if (data.dualWieldBlendDuration > 0.01f) _animSys.dualWieldBlendDuration = data.dualWieldBlendDuration;
            if (data.dualReloadUnequipSpeedMultiplier > 0.01f) _animSys.dualReloadUnequipSpeedMultiplier = data.dualReloadUnequipSpeedMultiplier;
            if (data.dualReloadEquipSpeedMultiplier > 0.01f) _animSys.dualReloadEquipSpeedMultiplier = data.dualReloadEquipSpeedMultiplier;
            if (data.dualReloadModeBlendDuration > 0.001f) _animSys.dualReloadModeBlendDuration = data.dualReloadModeBlendDuration;
            if (data.dualRightHandSpeedMultiplier > 0.05f) _animSys.dualRightHandSpeedMultiplier = data.dualRightHandSpeedMultiplier;
            if (data.dualLeftHandSpeedMultiplier > 0.05f) _animSys.dualLeftHandSpeedMultiplier = data.dualLeftHandSpeedMultiplier;

            var dp = _animSys.GetDualWeaponSpeeds(1, false);
            if (data.dualPistolIdleSpeed > 0.01f) dp.idleSpeed = data.dualPistolIdleSpeed;
            if (data.dualPistolWalkSpeed > 0.01f) dp.walkSpeed = data.dualPistolWalkSpeed;
            if (data.dualPistolRunPrepSpeed > 0.01f) dp.runPrepSpeed = data.dualPistolRunPrepSpeed;
            if (data.dualPistolRunSpeed > 0.01f) dp.runSpeed = data.dualPistolRunSpeed;
            if (data.dualPistolRunAfterSpeed > 0.01f) dp.runAfterSpeed = data.dualPistolRunAfterSpeed;
            if (data.dualPistolRunPhaseBlendDuration > 0.001f) dp.runPhaseBlendDuration = data.dualPistolRunPhaseBlendDuration;
            if (data.dualPistolFireAnimSpeed > 0.01f) dp.fireAnimSpeed = data.dualPistolFireAnimSpeed;
            if (data.dualPistolReloadAnimSpeed > 0.01f) dp.reloadAnimSpeed = data.dualPistolReloadAnimSpeed;
            if (data.leftTwoHandPistolReloadAnimSpeed > 0.01f) _animSys.leftTwoHandPistolReloadAnimSpeed = data.leftTwoHandPistolReloadAnimSpeed;
            if (data.hasDualPistolReloadHold) dp.reloadBottomHoldDuration = Mathf.Clamp(data.dualPistolReloadHoldDuration, 0f, 2.50f);
            if (data.dualPistolEquipAnimSpeed > 0.01f) dp.equipAnimSpeed = data.dualPistolEquipAnimSpeed;
            if (data.dualPistolUnequipAnimSpeed > 0.01f) dp.unequipAnimSpeed = data.dualPistolUnequipAnimSpeed;

            var ds = _animSys.GetDualWeaponSpeeds(2, false);
            if (data.dualShotgunIdleSpeed > 0.01f) ds.idleSpeed = data.dualShotgunIdleSpeed;
            if (data.dualShotgunWalkSpeed > 0.01f) ds.walkSpeed = data.dualShotgunWalkSpeed;
            if (data.dualShotgunRunPrepSpeed > 0.01f) ds.runPrepSpeed = data.dualShotgunRunPrepSpeed;
            if (data.dualShotgunRunSpeed > 0.01f) ds.runSpeed = data.dualShotgunRunSpeed;
            if (data.dualShotgunRunAfterSpeed > 0.01f) ds.runAfterSpeed = data.dualShotgunRunAfterSpeed;
            if (data.dualShotgunRunPhaseBlendDuration > 0.001f) ds.runPhaseBlendDuration = data.dualShotgunRunPhaseBlendDuration;
            if (data.dualShotgunFireAnimSpeed > 0.01f) ds.fireAnimSpeed = data.dualShotgunFireAnimSpeed;
            if (data.dualShotgunReloadAnimSpeed > 0.01f) ds.reloadAnimSpeed = data.dualShotgunReloadAnimSpeed;
            if (data.dualShotgunEquipAnimSpeed > 0.01f) ds.equipAnimSpeed = data.dualShotgunEquipAnimSpeed;
            if (data.dualShotgunUnequipAnimSpeed > 0.01f) ds.unequipAnimSpeed = data.dualShotgunUnequipAnimSpeed;

            var dr = _animSys.GetDualWeaponSpeeds(3, false);
            if (data.dualRifleIdleSpeed > 0.01f) dr.idleSpeed = data.dualRifleIdleSpeed;
            if (data.dualRifleWalkSpeed > 0.01f) dr.walkSpeed = data.dualRifleWalkSpeed;
            if (data.dualRifleRunPrepSpeed > 0.01f) dr.runPrepSpeed = data.dualRifleRunPrepSpeed;
            if (data.dualRifleRunSpeed > 0.01f) dr.runSpeed = data.dualRifleRunSpeed;
            if (data.dualRifleRunAfterSpeed > 0.01f) dr.runAfterSpeed = data.dualRifleRunAfterSpeed;
            if (data.dualRifleRunPhaseBlendDuration > 0.001f) dr.runPhaseBlendDuration = data.dualRifleRunPhaseBlendDuration;
            if (data.dualRifleFireAnimSpeed > 0.01f) dr.fireAnimSpeed = data.dualRifleFireAnimSpeed;
            if (data.dualRifleReloadAnimSpeed > 0.01f) dr.reloadAnimSpeed = data.dualRifleReloadAnimSpeed;
            if (data.dualRifleEquipAnimSpeed > 0.01f) dr.equipAnimSpeed = data.dualRifleEquipAnimSpeed;
            if (data.dualRifleUnequipAnimSpeed > 0.01f) dr.unequipAnimSpeed = data.dualRifleUnequipAnimSpeed;

            var dlp = _animSys.GetDualWeaponSpeeds(1, true);
            var dls = _animSys.GetDualWeaponSpeeds(2, true);
            var dlr = _animSys.GetDualWeaponSpeeds(3, true);
            if (!data.hasDualLeftHandConfigs)
            {
                dlp.CopyFrom(dp);
                dls.CopyFrom(ds);
                dlr.CopyFrom(dr);
            }
            else
            {
                dlp.idleSpeed = data.dualLeftPistolIdleSpeed > 0.01f ? data.dualLeftPistolIdleSpeed : dp.idleSpeed;
                dlp.walkSpeed = data.dualLeftPistolWalkSpeed > 0.01f ? data.dualLeftPistolWalkSpeed : dp.walkSpeed;
                dlp.runPrepSpeed = data.dualLeftPistolRunPrepSpeed > 0.01f ? data.dualLeftPistolRunPrepSpeed : dp.runPrepSpeed;
                dlp.runSpeed = data.dualLeftPistolRunSpeed > 0.01f ? data.dualLeftPistolRunSpeed : dp.runSpeed;
                dlp.runAfterSpeed = data.dualLeftPistolRunAfterSpeed > 0.01f ? data.dualLeftPistolRunAfterSpeed : dp.runAfterSpeed;
                dlp.runPhaseBlendDuration = data.dualLeftPistolRunPhaseBlendDuration > 0.001f ? data.dualLeftPistolRunPhaseBlendDuration : dp.runPhaseBlendDuration;
                dlp.fireAnimSpeed = data.dualLeftPistolFireAnimSpeed > 0.01f ? data.dualLeftPistolFireAnimSpeed : dp.fireAnimSpeed;
                dlp.reloadAnimSpeed = data.dualLeftPistolReloadAnimSpeed > 0.01f ? data.dualLeftPistolReloadAnimSpeed : dp.reloadAnimSpeed;
                dlp.reloadBottomHoldDuration = Mathf.Clamp(data.dualLeftPistolReloadHoldDuration, 0f, 2.50f);
                dlp.equipAnimSpeed = data.dualLeftPistolEquipAnimSpeed > 0.01f ? data.dualLeftPistolEquipAnimSpeed : dp.equipAnimSpeed;
                dlp.unequipAnimSpeed = data.dualLeftPistolUnequipAnimSpeed > 0.01f ? data.dualLeftPistolUnequipAnimSpeed : dp.unequipAnimSpeed;

                dls.idleSpeed = data.dualLeftShotgunIdleSpeed > 0.01f ? data.dualLeftShotgunIdleSpeed : ds.idleSpeed;
                dls.walkSpeed = data.dualLeftShotgunWalkSpeed > 0.01f ? data.dualLeftShotgunWalkSpeed : ds.walkSpeed;
                dls.runPrepSpeed = data.dualLeftShotgunRunPrepSpeed > 0.01f ? data.dualLeftShotgunRunPrepSpeed : ds.runPrepSpeed;
                dls.runSpeed = data.dualLeftShotgunRunSpeed > 0.01f ? data.dualLeftShotgunRunSpeed : ds.runSpeed;
                dls.runAfterSpeed = data.dualLeftShotgunRunAfterSpeed > 0.01f ? data.dualLeftShotgunRunAfterSpeed : ds.runAfterSpeed;
                dls.runPhaseBlendDuration = data.dualLeftShotgunRunPhaseBlendDuration > 0.001f ? data.dualLeftShotgunRunPhaseBlendDuration : ds.runPhaseBlendDuration;
                dls.fireAnimSpeed = data.dualLeftShotgunFireAnimSpeed > 0.01f ? data.dualLeftShotgunFireAnimSpeed : ds.fireAnimSpeed;
                dls.reloadAnimSpeed = data.dualLeftShotgunReloadAnimSpeed > 0.01f ? data.dualLeftShotgunReloadAnimSpeed : ds.reloadAnimSpeed;
                dls.equipAnimSpeed = data.dualLeftShotgunEquipAnimSpeed > 0.01f ? data.dualLeftShotgunEquipAnimSpeed : ds.equipAnimSpeed;
                dls.unequipAnimSpeed = data.dualLeftShotgunUnequipAnimSpeed > 0.01f ? data.dualLeftShotgunUnequipAnimSpeed : ds.unequipAnimSpeed;

                dlr.idleSpeed = data.dualLeftRifleIdleSpeed > 0.01f ? data.dualLeftRifleIdleSpeed : dr.idleSpeed;
                dlr.walkSpeed = data.dualLeftRifleWalkSpeed > 0.01f ? data.dualLeftRifleWalkSpeed : dr.walkSpeed;
                dlr.runPrepSpeed = data.dualLeftRifleRunPrepSpeed > 0.01f ? data.dualLeftRifleRunPrepSpeed : dr.runPrepSpeed;
                dlr.runSpeed = data.dualLeftRifleRunSpeed > 0.01f ? data.dualLeftRifleRunSpeed : dr.runSpeed;
                dlr.runAfterSpeed = data.dualLeftRifleRunAfterSpeed > 0.01f ? data.dualLeftRifleRunAfterSpeed : dr.runAfterSpeed;
                dlr.runPhaseBlendDuration = data.dualLeftRifleRunPhaseBlendDuration > 0.001f ? data.dualLeftRifleRunPhaseBlendDuration : dr.runPhaseBlendDuration;
                dlr.fireAnimSpeed = data.dualLeftRifleFireAnimSpeed > 0.01f ? data.dualLeftRifleFireAnimSpeed : dr.fireAnimSpeed;
                dlr.reloadAnimSpeed = data.dualLeftRifleReloadAnimSpeed > 0.01f ? data.dualLeftRifleReloadAnimSpeed : dr.reloadAnimSpeed;
                dlr.equipAnimSpeed = data.dualLeftRifleEquipAnimSpeed > 0.01f ? data.dualLeftRifleEquipAnimSpeed : dr.equipAnimSpeed;
                dlr.unequipAnimSpeed = data.dualLeftRifleUnequipAnimSpeed > 0.01f ? data.dualLeftRifleUnequipAnimSpeed : dr.unequipAnimSpeed;
            }

            if (data.hasTransitionConfigs)
            {
                _animSys.GetTransitionConfig(true, 1).CopyFrom(
                    SanitizeTransitionConfig(data.dualPistolTransitions, WeaponAnimationSystem.WeaponTransitionConfig.CreateDefaultDualPistol()));
                _animSys.GetTransitionConfig(true, 2).CopyFrom(
                    SanitizeTransitionConfig(data.dualShotgunTransitions, WeaponAnimationSystem.WeaponTransitionConfig.CreateDefaultDualShotgun()));
                _animSys.GetTransitionConfig(true, 3).CopyFrom(
                    SanitizeTransitionConfig(data.dualRifleTransitions, WeaponAnimationSystem.WeaponTransitionConfig.CreateDefaultDualRifle()));
            }
        }
        if (_player != null)
        {
            if (data.dualPistolFireCooldown > 0.01f) _player.Dual_Fire_Cooldown_Pistol = data.dualPistolFireCooldown;
            if (data.dualShotgunFireCooldown > 0.01f) _player.Dual_Fire_Cooldown_Shotgun = data.dualShotgunFireCooldown;
            if (data.dualRifleFireCooldown > 0.01f) _player.Dual_Fire_Cooldown_Rifle = data.dualRifleFireCooldown;
            if (!data.hasDualLeftHandConfigs)
            {
                _player.Dual_Left_Fire_Cooldown_Pistol = _player.Dual_Fire_Cooldown_Pistol;
                _player.Dual_Left_Fire_Cooldown_Shotgun = _player.Dual_Fire_Cooldown_Shotgun;
                _player.Dual_Left_Fire_Cooldown_Rifle = _player.Dual_Fire_Cooldown_Rifle;
            }
            else
            {
                _player.Dual_Left_Fire_Cooldown_Pistol = data.dualLeftPistolFireCooldown > 0.01f ? data.dualLeftPistolFireCooldown : _player.Dual_Fire_Cooldown_Pistol;
                _player.Dual_Left_Fire_Cooldown_Shotgun = data.dualLeftShotgunFireCooldown > 0.01f ? data.dualLeftShotgunFireCooldown : _player.Dual_Fire_Cooldown_Shotgun;
                _player.Dual_Left_Fire_Cooldown_Rifle = data.dualLeftRifleFireCooldown > 0.01f ? data.dualLeftRifleFireCooldown : _player.Dual_Fire_Cooldown_Rifle;
            }
            if (data.dualPistolReloadDuration > 0.05f) _player.Dual_Reload_Duration_Pistol = data.dualPistolReloadDuration;
            if (data.leftTwoHandPistolReloadDuration > 0.05f) _player.Left_TwoHand_Pistol_Reload_Duration = data.leftTwoHandPistolReloadDuration;
            if (data.dualShotgunReloadDuration > 0.05f) _player.Dual_Reload_Duration_Shotgun = data.dualShotgunReloadDuration;
            if (data.dualRifleReloadDuration > 0.05f) _player.Dual_Reload_Duration_Rifle = data.dualRifleReloadDuration;
        }
        if (data.hasPhysicalMagDropSetting)
        {
            ApplyPhysicalMagDropToPistols(data.dropPhysicalMagazine);
        }
        if (data.hasLeftPistolSocketFineOffset)
        {
            Vector3 p = IsFiniteVec3(data.leftPistolSocketFinePos) ? data.leftPistolSocketFinePos : Vector3.zero;
            Vector3 r = IsFiniteVec3(data.leftPistolSocketFineRot) ? data.leftPistolSocketFineRot : Vector3.zero;
            _leftPistolFinePos = new Vector3(
                Mathf.Clamp(p.x, -0.5f, 0.5f),
                Mathf.Clamp(p.y, -0.5f, 0.5f),
                Mathf.Clamp(p.z, -0.5f, 0.5f));
            _leftPistolFineRot = new Vector3(
                Mathf.Clamp(r.x, -180f, 180f),
                Mathf.Clamp(r.y, -180f, 180f),
                Mathf.Clamp(r.z, -180f, 180f));
            ReapplySavedLeftPistolFineOffset();
        }
    }

    public void ImportFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        RifleAnimSpeedSaveData data = JsonUtility.FromJson<RifleAnimSpeedSaveData>(json);
        if (data == null) return;

        CacheReferences();
        ApplyRifleData(data);
        ApplyShotgunData(data);
        ApplyPistolData(data);
        ApplyDualWieldData(data);
    }

    public void SaveSettings()
    {
        string json = ExportToJson();
        _startupBaselineJson = json;
        PlayerPrefs.SetString(PrefsKey, json);
        PlayerPrefs.Save();

#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(EditorPendingSaveKey, json);
#endif
        _saveFeedbackMessage = "✓ Hız ayarları kaydedildi! (Play modundan çıkınca da korunur)";
        _saveFeedbackTimer = 2.0f;
    }

    private void ResetRifleFields()
    {
        if (_animSys != null)
        {
            _animSys.rifleIdleSpeed = 1.0f;
            _animSys.rifleWalkSpeed = 1.0f;
            _animSys.rifleRunPrepSpeed = 1.0f;
            _animSys.rifleRunSpeed = 1.0f;
            _animSys.rifleRunAfterSpeed = 1.0f;
            _animSys.rifleRunPhaseBlendDuration = 0.04f;
            _animSys.rifleFireAnimSpeed = 0.65f;
            _animSys.rifleReloadAnimSpeed = 1.0f;
            _animSys.rifleEquipAnimSpeed = 1.0f;
        }
        if (_player != null)
        {
            _player.Fire_Cooldown_Rifle = 0.065f;
            _player.Rifle_Reload_Duration = 1.4f;
        }
        ApplyRifleMagazineSpeed(1.0f);
    }

    private void ResetShotgunFields()
    {
        if (_animSys != null)
        {
            _animSys.shotgunIdleSpeed = 1.0f;
            _animSys.shotgunWalkSpeed = 1.0f;
            _animSys.shotgunRunPrepSpeed = 1.0f;
            _animSys.shotgunRunSpeed = 1.0f;
            _animSys.shotgunRunAfterSpeed = 1.0f;
            _animSys.shotgunRunPhaseBlendDuration = 0.04f;
            _animSys.shotgunFireAnimSpeed = 1.0f;
            _animSys.shotgunReloadPrepBeforeSpeed = 1.0f;
            _animSys.shotgunReloadInsertSpeed = 1.0f;
            _animSys.shotgunReloadPrepAfterSpeed = 1.0f;
            _animSys.shotgunEquipAnimSpeed = 1.0f;
        }
        if (_player != null)
        {
            _player.Fire_Cooldown_Shotgun = 1.5f;
        }
    }

    private void ResetPistolFields()
    {
        if (_animSys != null)
        {
            _animSys.pistolIdleSpeed = 1.0f;
            _animSys.pistolWalkSpeed = 1.0f;
            _animSys.pistolRunSpeed = 1.0f;
            _animSys.pistolRunTransitionDuration = 0.12f;
            _animSys.pistolAnimSpeed = 1.0f;
            _animSys.pistolReloadAnimSpeed = 0.28f;
            _animSys.leftTwoHandPistolReloadAnimSpeed = 0.35f;
            _animSys.pistolEquipAnimSpeed = 1.0f;
            _animSys.pistolUnequipAnimSpeed = 1.0f;
            _animSys.pistolEquipFadeOutDuration = 0.16f;
        }
        if (_player != null)
        {
            _player.Fire_Cooldown_Pistol = 0.15f;
            _player.Pistol_Reload_Duration = 2.08f;
            _player.Left_TwoHand_Pistol_Reload_Duration = 1.88f;
        }
        ApplyPhysicalMagDropToPistols(true);
        WeaponSwaySystem sway = WeaponSwaySystem.Instance != null ? WeaponSwaySystem.Instance : FindFirstObjectByType<WeaponSwaySystem>();
        if (sway != null)
        {
            sway.pistolTremorEnabled = true;
            sway.pistolFireTremorIntensity = 1.15f;
            sway.pistolFireTremorFrequency = 38f;
        }
    }

    private void ResetDualWieldFields()
    {
        if (_animSys != null)
        {
            _animSys.SetIndependentDualWeaponClipsEnabled(true);
            _animSys.SetHideArmsInDualRifle(false);
            _animSys.dualWieldBlendDuration = 0.14f;
            _animSys.dualReloadUnequipSpeedMultiplier = 1.65f;
            _animSys.dualReloadEquipSpeedMultiplier = 1.65f;
            _animSys.dualReloadModeBlendDuration = 0.09f;
            _animSys.dualRightHandSpeedMultiplier = 1.0f;
            _animSys.dualLeftHandSpeedMultiplier = 1.0f;

            ResetDualConfig(_animSys.GetDualWeaponSpeeds(1, false), 1.0f);
            _animSys.GetDualWeaponSpeeds(1, false).reloadBottomHoldDuration = 0.55f;
            _animSys.leftTwoHandPistolReloadAnimSpeed = 0.35f;
            ResetDualConfig(_animSys.GetDualWeaponSpeeds(2, false), 1.0f);
            ResetDualConfig(_animSys.GetDualWeaponSpeeds(3, false), 0.65f);

            ResetDualConfig(_animSys.GetDualWeaponSpeeds(1, true), 1.0f);
            _animSys.GetDualWeaponSpeeds(1, true).reloadBottomHoldDuration = 0.55f;
            ResetDualConfig(_animSys.GetDualWeaponSpeeds(2, true), 1.0f);
            ResetDualConfig(_animSys.GetDualWeaponSpeeds(3, true), 0.65f);
        }
        if (_player != null)
        {
            _player.Dual_Fire_Cooldown_Pistol = 0.15f;
            _player.Dual_Fire_Cooldown_Shotgun = 1.5f;
            _player.Dual_Fire_Cooldown_Rifle = 0.065f;
            _player.Dual_Left_Fire_Cooldown_Pistol = 0.15f;
            _player.Dual_Left_Fire_Cooldown_Shotgun = 1.5f;
            _player.Dual_Left_Fire_Cooldown_Rifle = 0.065f;
            _player.Dual_Reload_Duration_Pistol = 1.8f;
            _player.Left_TwoHand_Pistol_Reload_Duration = 1.88f;
            _player.Dual_Reload_Duration_Shotgun = 1.6f;
            _player.Dual_Reload_Duration_Rifle = 1.6f;
        }
        _leftPistolFinePos = Vector3.zero;
        _leftPistolFineRot = Vector3.zero;
        ReapplySavedLeftPistolFineOffset();
    }

    private static void ResetDualConfig(WeaponAnimationSystem.DualWieldWeaponSpeedConfig cfg, float fireSpeed)
    {
        if (cfg == null) return;
        cfg.idleSpeed = 1.0f;
        cfg.walkSpeed = 1.0f;
        cfg.runPrepSpeed = 1.0f;
        cfg.runSpeed = 1.0f;
        cfg.runAfterSpeed = 1.0f;
        cfg.runPhaseBlendDuration = 0.04f;
        cfg.fireAnimSpeed = fireSpeed;
        cfg.reloadAnimSpeed = 1.0f;
        cfg.equipAnimSpeed = 1.0f;
        cfg.unequipAnimSpeed = 1.0f;
    }

    public void ResetActiveWeaponDefaults()
    {
        CacheReferences();
        string savedJson = PlayerPrefs.HasKey(PrefsKey) ? PlayerPrefs.GetString(PrefsKey, "") : "";
        if (string.IsNullOrEmpty(savedJson)) savedJson = _startupBaselineJson;

        RifleAnimSpeedSaveData data = !string.IsNullOrEmpty(savedJson)
            ? JsonUtility.FromJson<RifleAnimSpeedSaveData>(savedJson)
            : null;

        if (data != null)
        {
            if (_selectedWeaponTab == 3) ApplyDualWieldData(data);
            else if (_selectedWeaponTab == 2) ApplyPistolData(data);
            else if (_selectedWeaponTab == 1) ApplyShotgunData(data);
            else ApplyRifleData(data);
        }

        _saveFeedbackMessage = "✓ Bu silah son kaydedilen ayarlarına döndürüldü!";
        _saveFeedbackTimer = 2.0f;
    }

    public void ResetDefaults()
    {
        CacheReferences();
        string savedJson = PlayerPrefs.HasKey(PrefsKey) ? PlayerPrefs.GetString(PrefsKey, "") : "";
        if (string.IsNullOrEmpty(savedJson)) savedJson = _startupBaselineJson;
        if (!string.IsNullOrEmpty(savedJson))
        {
            ImportFromJson(savedJson);
        }
        _saveFeedbackMessage = "✓ Tüm silahlar son kaydedilen ayarlarına döndürüldü!";
        _saveFeedbackTimer = 2.0f;
    }

    // =========================================================================
    // CANLI OYUN İÇİ ARAYÜZÜ (F8)
    // =========================================================================

    private void ApplyPendingUiChangesBeforeLayout()
    {
        if (_pendingWeaponTab >= 0)
        {
            _selectedWeaponTab = _pendingWeaponTab;
            _pendingWeaponTab = -1;
        }
        if (_pendingDualSubWeaponTab >= 0)
        {
            _dualSubWeaponTab = _pendingDualSubWeaponTab;
            _pendingDualSubWeaponTab = -1;
        }
        if (_pendingDualHandEditMode >= 0)
        {
            _dualHandEditMode = _pendingDualHandEditMode;
            _pendingDualHandEditMode = -1;
        }
        if (_resetScrollOnLayout)
        {
            _scrollPos = Vector2.zero;
            _resetScrollOnLayout = false;
        }
    }

    private void DrawGuiInternal()
    {
        if (!_showMenu || !enableInGameMenu) return;

        if (Event.current.type == EventType.Layout)
        {
            ApplyPendingUiChangesBeforeLayout();
        }

        float maxH = Mathf.Max(320f, Screen.height - 40f);
        float maxW = Mathf.Max(350f, Screen.width - 40f);
        _windowRect.width = Mathf.Min(575f, maxW);
        _windowRect.height = Mathf.Min(680f, maxH);
        _windowRect.x = Mathf.Clamp(_windowRect.x, 10f, Mathf.Max(10f, Screen.width - _windowRect.width - 10f));
        _windowRect.y = Mathf.Clamp(_windowRect.y, 10f, Mathf.Max(10f, Screen.height - _windowRect.height - 10f));

        GUI.backgroundColor = new Color(0.11f, 0.14f, 0.17f, 0.96f);
        _windowRect = GUI.Window(997, _windowRect, DrawTweakWindow, "🔫 SİLAH ANİMASYON HIZ MERKEZİ [F8]");
    }

    private void DrawTweakWindow(int windowID)
    {
        CacheReferences();
        GUILayout.Space(4);

        // Üst Silah Seçim Sekmeleri (AK-74 | Pompalı | Tabanca | Çift Silah)
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = _selectedWeaponTab == 0 ? new Color(0.28f, 0.72f, 0.95f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("🔫 AK-74", GUILayout.Height(28)))
        {
            _pendingWeaponTab = 0;
            _resetScrollOnLayout = true;
        }

        GUI.backgroundColor = _selectedWeaponTab == 1 ? new Color(0.95f, 0.56f, 0.24f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("💥 Pompalı", GUILayout.Height(28)))
        {
            _pendingWeaponTab = 1;
            _resetScrollOnLayout = true;
        }

        GUI.backgroundColor = _selectedWeaponTab == 2 ? new Color(0.32f, 0.82f, 0.56f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("🔫 Tabanca", GUILayout.Height(28)))
        {
            _pendingWeaponTab = 2;
            _resetScrollOnLayout = true;
        }

        GUI.backgroundColor = _selectedWeaponTab == 3 ? new Color(0.84f, 0.36f, 0.88f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("⚔️ Çift Silah", GUILayout.Height(28)))
        {
            _pendingWeaponTab = 3;
            _resetScrollOnLayout = true;
        }
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        GUILayout.Space(4);

        // Üst durum bilgisi ve silah seçim kısayolu
        string status = _selectedWeaponTab == 3
            ? (_animSys != null ? _animSys.GetDualDebugStatusLabel() : "-")
            : (_animSys != null ? _animSys.GetActiveMovementStatusLabel() : "-");
        string ammoInfo = "-";
        if (_player != null)
        {
            if (_selectedWeaponTab == 3)
                ammoInfo = $"L:{GetAmmoSummaryForGun(_player.Left_Gun_ID, true)} | R:{GetAmmoSummaryForGun(_player.Right_Gun_ID, false)}";
            else if (_selectedWeaponTab == 2)
                ammoInfo = $"{_player.Right_Current_Bullet_Pistol} / {_player.Total_Pistol_Ammo}";
            else if (_selectedWeaponTab == 1)
                ammoInfo = $"{_player.Right_Current_Bullet_Shotgun} / {_player.Total_Shotgun_Ammo}";
            else
                ammoInfo = $"{_player.Right_Current_Bullet_Rifle} / {_player.Total_Rifle_Ammo}";
        }

        GUILayout.BeginHorizontal();
        GUILayout.Label($"<b>Durum:</b> {status}");
        GUILayout.FlexibleSpace();
        GUILayout.Label($"<b>Mermi:</b> {ammoInfo}");
        GUI.color = new Color(0.55f, 0.95f, 0.55f);
        if (GUILayout.Button("📦 +Mermi", GUILayout.Width(82), GUILayout.Height(20)))
        {
            if (_player != null)
            {
                if (_selectedWeaponTab == 3)
                {
                    _player.RefillPistolAmmoForTest(120);
                    _player.RefillShotgunAmmoForTest(120);
                    _player.RefillRifleAmmoForTest(900);
                }
                else if (_selectedWeaponTab == 2)
                {
                    _player.RefillPistolAmmoForTest(120);
                }
                else if (_selectedWeaponTab == 1)
                {
                    _player.RefillShotgunAmmoForTest(120);
                }
                else
                {
                    _player.RefillRifleAmmoForTest(900);
                }
            }
        }
        GUI.color = Color.white;
        GUILayout.EndHorizontal();

        if (_selectedWeaponTab == 0 && _player != null && (_player.Dual_Weapon_Mode || _player.Right_Gun_ID != 3))
        {
            GUI.color = new Color(1f, 0.78f, 0.30f);
            if (GUILayout.Button("🔫 AK-74'e Geç (Test İçin Silahı Eline Al)"))
            {
                if (_player.Dual_Weapon_Mode) _player.ExitDualWieldToTwoHanded();
                _player.SwitchToWeaponForTest(3);
            }
            GUI.color = Color.white;
        }
        else if (_selectedWeaponTab == 1 && _player != null && (_player.Dual_Weapon_Mode || _player.Right_Gun_ID != 2))
        {
            GUI.color = new Color(1f, 0.78f, 0.30f);
            if (GUILayout.Button("💥 Pompalıya Geç (Test İçin Silahı Eline Al)"))
            {
                if (_player.Dual_Weapon_Mode) _player.ExitDualWieldToTwoHanded();
                _player.SwitchToWeaponForTest(2);
            }
            GUI.color = Color.white;
        }
        else if (_selectedWeaponTab == 2 && _player != null && (_player.Dual_Weapon_Mode || _player.Right_Gun_ID != 1))
        {
            GUI.color = new Color(1f, 0.78f, 0.30f);
            if (GUILayout.Button("🔫 Tabancaya Geç (Test İçin Silahı Eline Al)"))
            {
                if (_player.Dual_Weapon_Mode) _player.ExitDualWieldToTwoHanded();
                _player.SwitchToWeaponForTest(1);
            }
            GUI.color = Color.white;
        }

        GUILayout.Space(4);

        if (_animSys != null)
        {
            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

            if (_selectedWeaponTab == 0)
            {
                DrawRifleControls();
            }
            else if (_selectedWeaponTab == 1)
            {
                DrawShotgunControls();
            }
            else if (_selectedWeaponTab == 2)
            {
                DrawPistolControls();
            }
            else
            {
                DrawDualWieldControls();
            }

            GUILayout.EndScrollView();
        }
        else
        {
            GUILayout.Label("WeaponAnimationSystem bulunamadı!");
        }

        if (_saveFeedbackTimer > 0f)
        {
            GUI.color = new Color(0.45f, 1f, 0.55f);
            GUILayout.Label($"<b>{_saveFeedbackMessage}</b>");
            GUI.color = Color.white;
        }

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        GUI.color = new Color(0.35f, 0.85f, 0.45f);
        if (GUILayout.Button("💾 KAYDET"))
        {
            SaveSettings();
        }

        GUI.color = new Color(0.95f, 0.75f, 0.30f);
        if (GUILayout.Button("🔄 BU SİLAHI SIFIRLA"))
        {
            ResetActiveWeaponDefaults();
        }

        GUI.color = Color.white;
        if (GUILayout.Button("KAPAT [F8]"))
        {
            SetMenuVisible(false);
        }
        GUILayout.EndHorizontal();

        GUI.DragWindow(new Rect(0, 0, 10000, 24));
    }

    private void DrawRifleControls()
    {
        // KATEGORI 1: DURUŞ VE SPRINT (WASD)
        GUILayout.Label("<b>=== 🧍 DURUŞ & SPRINT (WASD) ===</b>");
        DrawSlider("Idle (Durma) Hızı", ref _animSys.rifleIdleSpeed, 0.10f, 3.00f, "F2", "x");
        DrawSlider("Sprint / Yürüme (WASD) Hızı", ref _animSys.rifleWalkSpeed, 0.10f, 3.00f, "F2", "x");

        GUILayout.Space(8);

        // KATEGORI 2: KOŞMA (SHIFT + WASD - 3 AŞAMA)
        GUILayout.Label("<b>=== 🏃 KOŞMA (SHIFT + WASD — 3 AŞAMA) ===</b>");
        float prepDur = _animSys.GetRiflePrepClipLength() / Mathf.Max(0.05f, _animSys.rifleRunPrepSpeed);
        DrawSlider($"1. Hazırlık (Prep) [{prepDur:F2}s]", ref _animSys.rifleRunPrepSpeed, 0.10f, 3.00f, "F2", "x");
        DrawSlider("2. Koşu (Running) Hızı", ref _animSys.rifleRunSpeed, 0.10f, 3.00f, "F2", "x");
        float afterDur = _animSys.GetRifleAfterClipLength() / Mathf.Max(0.05f, _animSys.rifleRunAfterSpeed);
        DrawSlider($"3. Çıkış (After) [{afterDur:F2}s]", ref _animSys.rifleRunAfterSpeed, 0.10f, 3.00f, "F2", "x");

        GUILayout.Space(8);

        // KATEGORI 3: AKSİYONLAR (ATEŞ / RELOAD / ÇEKME / BIRAKMA)
        GUILayout.Label("<b>=== 💥 AKSİYONLAR (ATEŞ / RELOAD / ÇEKME / BIRAKMA) ===</b>");
        float fireDur = _animSys.GetRifleFireClipLength() / Mathf.Max(0.05f, _animSys.rifleFireAnimSpeed);
        DrawSliderWithTest(
            $"Ateş (Fire) [{fireDur:F2}s]", ref _animSys.rifleFireAnimSpeed, 0.10f, 3.00f,
            "🔥 Test", new Color(1f, 0.55f, 0.30f),
            () => { EnsureRifleEquipped(); _animSys.PlayFire(); });

        if (_player != null)
        {
            int rpm = Mathf.RoundToInt(60f / Mathf.Max(0.01f, _player.Fire_Cooldown_Rifle));
            DrawSlider($"Atış Aralığı [{rpm} RPM]", ref _player.Fire_Cooldown_Rifle, 0.025f, 0.30f, "F3", "s");
        }

        float reloadClipLen = _animSys.GetRifleReloadClipLength();
        float prevReloadSpeed = _animSys.rifleReloadAnimSpeed;
        float computedReloadDur = reloadClipLen / Mathf.Max(0.05f, _animSys.rifleReloadAnimSpeed);
        DrawSliderWithTest(
            $"Reload (Kol Animasyonu) [{computedReloadDur:F2}s]", ref _animSys.rifleReloadAnimSpeed, 0.10f, 3.00f,
            "🔄 Test", new Color(0.45f, 0.85f, 1f),
            () =>
            {
                EnsureRifleEquipped();
                float dur = _player != null ? _player.Rifle_Reload_Duration : (reloadClipLen / Mathf.Max(0.05f, _animSys.rifleReloadAnimSpeed));
                _animSys.PlayReloadWithDuration(dur);
                GetRifleMagazineReload()?.StartReload(dur);
            });
        bool speedChanged = !Mathf.Approximately(prevReloadSpeed, _animSys.rifleReloadAnimSpeed);
        if (speedChanged && _player != null)
        {
            _player.Rifle_Reload_Duration = reloadClipLen / Mathf.Max(0.05f, _animSys.rifleReloadAnimSpeed);
        }
        if (_player != null)
        {
            // Kullanıcı Player1 Inspector'dan süreyi değiştirdiyse uyumlu göster
            float prevDur = _player.Rifle_Reload_Duration;
            DrawSlider("Reload Süre Kilidi (Sn)", ref _player.Rifle_Reload_Duration, 0.30f, 4.00f, "F2", "s");
            if (!speedChanged && !Mathf.Approximately(prevDur, _player.Rifle_Reload_Duration))
            {
                _animSys.rifleReloadAnimSpeed = reloadClipLen / Mathf.Max(0.05f, _player.Rifle_Reload_Duration);
            }
        }

        GUILayout.Space(4);
        GUILayout.Label("<b>--- 📦 ŞARJÖR OBJESİ (TAMAMEN BAĞIMSIZ) ---</b>");
        WeaponMagazineReload rifleMag = GetRifleMagazineReload();
        if (rifleMag != null)
        {
            float magDur = rifleMag.GetIndependentEffectiveDuration();
            float magSpeed = rifleMag.animationSpeed;
            DrawSliderWithTest(
                $"Şarjör Hareket Hızı [{magDur:F2}s]", ref magSpeed, 0.10f, 3.00f,
                "📦 Test", new Color(0.35f, 0.95f, 0.85f),
                () => { EnsureRifleEquipped(); GetRifleMagazineReload()?.StartReload(); });
            if (!Mathf.Approximately(magSpeed, rifleMag.animationSpeed))
            {
                ApplyRifleMagazineSpeed(magSpeed);
            }
        }
        else
        {
            GUILayout.Label("<i>(AK-74 üzerinde WeaponMagazineReload bulunamadı)</i>");
        }

        DrawSliderWithTest(
            "Silah Çekme (Equip) Hızı", ref _animSys.rifleEquipAnimSpeed, 0.10f, 3.00f,
            "🎯 Test", new Color(0.78f, 0.65f, 1f),
            () => { EnsureRifleEquipped(); _animSys.PlayEquip(); });

        DrawTransitionControls(_animSys.GetTransitionConfig(false, 3), showUnequip: false);
    }

    private void DrawShotgunControls()
    {
        // KATEGORI 1: DURUŞ VE SPRINT (WASD)
        GUILayout.Label("<b>=== 🧍 DURUŞ & SPRINT (WASD) ===</b>");
        DrawSlider("Idle (Durma) Hızı", ref _animSys.shotgunIdleSpeed, 0.10f, 3.00f, "F2", "x");
        DrawSlider("Sprint / Yürüme (WASD) Hızı", ref _animSys.shotgunWalkSpeed, 0.10f, 3.00f, "F2", "x");

        GUILayout.Space(8);

        // KATEGORI 2: KOŞMA (SHIFT + WASD - 3 AŞAMA)
        GUILayout.Label("<b>=== 🏃 KOŞMA (SHIFT + WASD — 3 AŞAMA) ===</b>");
        float prepDur = _animSys.GetShotgunPrepClipLength() / Mathf.Max(0.05f, _animSys.shotgunRunPrepSpeed);
        DrawSlider($"1. Hazırlık (Prep) [{prepDur:F2}s]", ref _animSys.shotgunRunPrepSpeed, 0.10f, 3.00f, "F2", "x");
        DrawSlider("2. Koşu (Running) Hızı", ref _animSys.shotgunRunSpeed, 0.10f, 3.00f, "F2", "x");
        float afterDur = _animSys.GetShotgunAfterClipLength() / Mathf.Max(0.05f, _animSys.shotgunRunAfterSpeed);
        DrawSlider($"3. Çıkış (After) [{afterDur:F2}s]", ref _animSys.shotgunRunAfterSpeed, 0.10f, 3.00f, "F2", "x");

        GUILayout.Space(8);

        // KATEGORI 3: AKSİYONLAR (ATEŞ / 3 AŞAMALI RELOAD / ÇEKME)
        GUILayout.Label("<b>=== 💥 AKSİYONLAR (ATEŞ / RELOAD / ÇEKME) ===</b>");
        float fireDur = _animSys.GetShotgunFireClipLength() / Mathf.Max(0.05f, _animSys.shotgunFireAnimSpeed);
        DrawSliderWithTest(
            $"Ateş (Fire) [{fireDur:F2}s]", ref _animSys.shotgunFireAnimSpeed, 0.10f, 3.00f,
            "🔥 Test", new Color(1f, 0.55f, 0.30f),
            () => { EnsureShotgunEquipped(); _animSys.PlayFire(); });

        if (_player != null)
        {
            DrawSlider("Atış Aralığı (Cooldown)", ref _player.Fire_Cooldown_Shotgun, 0.20f, 3.00f, "F2", "s");
        }

        float beforeDur = _animSys.GetShotgunReloadBeforeClipLength() / Mathf.Max(0.05f, _animSys.shotgunReloadPrepBeforeSpeed);
        DrawSliderWithTest(
            $"Reload 1. Hazırlık (Before) [{beforeDur:F2}s]", ref _animSys.shotgunReloadPrepBeforeSpeed, 0.10f, 3.00f,
            "🔄 Test", new Color(0.45f, 0.85f, 1f),
            () => { EnsureShotgunEquipped(); _animSys.PlayShotgunPrepBefore(); });

        float insertDur = _animSys.GetShotgunReloadInsertClipLength() / Mathf.Max(0.05f, _animSys.shotgunReloadInsertSpeed);
        DrawSliderWithTest(
            $"Reload 2. Fişek Takma (Insert) [{insertDur:F2}s]", ref _animSys.shotgunReloadInsertSpeed, 0.10f, 3.00f,
            "🔄 Test", new Color(0.35f, 0.95f, 0.85f),
            () => { EnsureShotgunEquipped(); _animSys.PlayShotgunReloadInsert(); });

        float afterPumpDur = _animSys.GetShotgunReloadAfterClipLength() / Mathf.Max(0.05f, _animSys.shotgunReloadPrepAfterSpeed);
        DrawSliderWithTest(
            $"Reload 3. Pompalama (After) [{afterPumpDur:F2}s]", ref _animSys.shotgunReloadPrepAfterSpeed, 0.10f, 3.00f,
            "🔄 Test", new Color(0.40f, 0.78f, 1f),
            () => { EnsureShotgunEquipped(); _animSys.PlayShotgunPrepAfter(); });

        DrawSliderWithTest(
            "Silah Çekme (Equip) Hızı", ref _animSys.shotgunEquipAnimSpeed, 0.10f, 3.00f,
            "🎯 Test", new Color(0.78f, 0.65f, 1f),
            () => { EnsureShotgunEquipped(); _animSys.PlayEquip(); });

        DrawTransitionControls(_animSys.GetTransitionConfig(false, 2), showUnequip: false);
    }

    private void DrawPistolControls()
    {
        // KATEGORI 1: DURUŞ VE SPRINT (WASD)
        GUILayout.Label("<b>=== 🧍 DURUŞ & SPRINT (WASD) ===</b>");
        DrawSlider("Idle (Durma) Hızı", ref _animSys.pistolIdleSpeed, 0.10f, 3.00f, "F2", "x");
        DrawSlider("Sprint / Yürüme (WASD) Hızı", ref _animSys.pistolWalkSpeed, 0.10f, 3.00f, "F2", "x");

        GUILayout.Space(8);

        // KATEGORI 2: KOŞMA (SHIFT + WASD)
        GUILayout.Label("<b>=== 🏃 KOŞMA (SHIFT + WASD) ===</b>");
        DrawSlider("Koşu (Run) Hızı", ref _animSys.pistolRunSpeed, 0.10f, 3.00f, "F2", "x");

        GUILayout.Space(8);

        // KATEGORI 3: AKSİYONLAR (ATEŞ / RELOAD / ÇEKME / BIRAKMA)
        GUILayout.Label("<b>=== 💥 AKSİYONLAR (ATEŞ / RELOAD / ÇEKME / BIRAKMA) ===</b>");
        float fireDur = _animSys.GetPistolFireClipLength() / Mathf.Max(0.10f, _animSys.pistolAnimSpeed);
        DrawSliderWithTest(
            $"Ateş (Fire) [{fireDur:F2}s]", ref _animSys.pistolAnimSpeed, 0.10f, 3.00f,
            "🔥 Test", new Color(1f, 0.55f, 0.30f),
            () => { EnsurePistolEquipped(); _animSys.PlayFire(); });

        if (_player != null)
        {
            int rpm = Mathf.RoundToInt(60f / Mathf.Max(0.01f, _player.Fire_Cooldown_Pistol));
            DrawSlider($"Atış Aralığı [{rpm} RPM]", ref _player.Fire_Cooldown_Pistol, 0.05f, 0.80f, "F3", "s");
        }

        float reloadClipLen = _animSys.GetPistolReloadClipLength();
        float prevReloadSpeed = _animSys.pistolReloadAnimSpeed;
        float computedReloadDur = reloadClipLen / Mathf.Max(0.05f, _animSys.pistolReloadAnimSpeed);
        DrawSliderWithTest(
            $"Reload (Kol Animasyonu) [{computedReloadDur:F2}s]", ref _animSys.pistolReloadAnimSpeed, 0.10f, 3.00f,
            "🔄 Test", new Color(0.45f, 0.85f, 1f),
            () =>
            {
                EnsurePistolEquipped();
                float dur = _player != null ? _player.Pistol_Reload_Duration : (reloadClipLen / Mathf.Max(0.05f, _animSys.pistolReloadAnimSpeed));
                _animSys.PlayReloadWithDuration(dur);
                GetPistolMagazineReload()?.StartReload(dur);
            });
        bool speedChanged = !Mathf.Approximately(prevReloadSpeed, _animSys.pistolReloadAnimSpeed);
        if (speedChanged && _player != null)
        {
            _player.Pistol_Reload_Duration = reloadClipLen / Mathf.Max(0.05f, _animSys.pistolReloadAnimSpeed);
        }
        if (_player != null)
        {
            float prevDur = _player.Pistol_Reload_Duration;
            DrawSlider("Reload Süre Kilidi (Sn)", ref _player.Pistol_Reload_Duration, 0.25f, 4.00f, "F2", "s");
            if (!speedChanged && !Mathf.Approximately(prevDur, _player.Pistol_Reload_Duration))
            {
                _animSys.pistolReloadAnimSpeed = reloadClipLen / Mathf.Max(0.05f, _player.Pistol_Reload_Duration);
            }
        }

        var pistolMagUi = GetPistolMagazineReload();
        if (pistolMagUi != null)
        {
            bool prevDrop = pistolMagUi.dropPhysicalMagazine;
            bool nextDrop = GUILayout.Toggle(prevDrop, " Fiziksel Şarjör Düşürme (Rigidbody)");
            if (nextDrop != prevDrop)
            {
                ApplyPhysicalMagDropToPistols(nextDrop);
            }
        }

        float equipDur = _animSys.GetPistolEquipClipLength() / Mathf.Max(0.05f, _animSys.pistolEquipAnimSpeed);
        DrawSliderWithTest(
            $"Silah Çekme (Equip) [{equipDur:F2}s]", ref _animSys.pistolEquipAnimSpeed, 0.10f, 3.00f,
            "🎯 Test", new Color(0.78f, 0.65f, 1f),
            () => { EnsurePistolEquipped(); _animSys.PlayEquip(); });

        float unequipDur = _animSys.GetPistolUnequipClipLength() / Mathf.Max(0.05f, _animSys.pistolUnequipAnimSpeed);
        DrawSliderWithTest(
            $"Silah Bırakma (Unequip) [{unequipDur:F2}s]", ref _animSys.pistolUnequipAnimSpeed, 0.10f, 6.00f,
            "📤 Test", new Color(0.95f, 0.65f, 0.85f),
            () => { EnsurePistolEquipped(); _animSys.PlayUnequip(); });

        DrawTransitionControls(_animSys.GetTransitionConfig(false, 1), showUnequip: true);

        WeaponSwaySystem sway = WeaponSwaySystem.Instance != null ? WeaponSwaySystem.Instance : FindFirstObjectByType<WeaponSwaySystem>();
        if (sway != null)
        {
            GUILayout.Space(8);
            GUILayout.Label("<b>=== 📳 PROSEDÜREL ATEŞ TİTREMESİ (2 EL TABANCA) ===</b>");
            sway.pistolTremorEnabled = GUILayout.Toggle(sway.pistolTremorEnabled, " Ateş Titremesini Aktif Et");
            if (sway.pistolTremorEnabled)
            {
                DrawSliderWithTest(
                    "Ateş Titreme Şiddeti", ref sway.pistolFireTremorIntensity, 0.00f, 2.50f,
                    "🔥 Test", new Color(1f, 0.55f, 0.30f),
                    () => { EnsurePistolEquipped(); _animSys.PlayFire(); });
                DrawSlider("Ateş Titreme Frekansı", ref sway.pistolFireTremorFrequency, 18f, 60f, "F0", " Hz");
            }
        }
    }

    private void EnsureRifleEquipped()
    {
        if (_player != null)
        {
            if (_player.Dual_Weapon_Mode) _player.ExitDualWieldToTwoHanded();
            if (_player.Right_Gun_ID != 3) _player.SwitchToWeaponForTest(3);
        }
    }

    private void EnsureShotgunEquipped()
    {
        if (_player != null)
        {
            if (_player.Dual_Weapon_Mode) _player.ExitDualWieldToTwoHanded();
            if (_player.Right_Gun_ID != 2) _player.SwitchToWeaponForTest(2);
        }
    }

    private void EnsurePistolEquipped()
    {
        if (_player != null)
        {
            if (_player.Dual_Weapon_Mode) _player.ExitDualWieldToTwoHanded();
            if (_player.Right_Gun_ID != 1) _player.SwitchToWeaponForTest(1);
        }
    }

    private string GetAmmoSummaryForGun(int gunId, bool isLeft)
    {
        if (_player == null) return "-";
        if (gunId == 1) return (isLeft ? _player.Left_Current_Bullet_Pistol : _player.Right_Current_Bullet_Pistol).ToString();
        if (gunId == 2) return (isLeft ? _player.Left_Current_Bullet_Shotgun : _player.Right_Current_Bullet_Shotgun).ToString();
        return (isLeft ? _player.Left_Current_Bullet_Rifle : _player.Right_Current_Bullet_Rifle).ToString();
    }

    private void DrawDualWieldControls()
    {
        GUILayout.Label("<b>=== ⚔️ ÇİFT SİLAH MODU & KOMBİNASYON ===</b>");

        if (_player != null)
        {
            GUILayout.BeginHorizontal();
            if (_player.Dual_Weapon_Mode)
            {
                GUI.color = new Color(0.95f, 0.65f, 0.35f);
                if (GUILayout.Button("🤲 2 Elli Moda Dön (Normal)", GUILayout.Height(26)))
                {
                    _player.ExitDualWieldToTwoHanded();
                }
            }
            else
            {
                GUI.color = new Color(0.45f, 0.95f, 0.55f);
                if (GUILayout.Button("⚔️ Çift Silah Modunu Aç", GUILayout.Height(26)))
                {
                    _player.SetDualLoadoutForTest(_player.Right_Gun_ID, _player.Left_Gun_ID);
                }
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            DrawDualHandSelectorRow("Sol El:", true);
            DrawDualHandSelectorRow("Sağ El:", false);
        }

        GUILayout.Space(4);
        bool prevIndep = _animSys.enableIndependentDualWeaponClips;
        bool nextIndep = GUILayout.Toggle(prevIndep, " Bağımsız Silah Animasyonu (Elden Serbest .blend klibi)");
        if (nextIndep != prevIndep)
        {
            _animSys.SetIndependentDualWeaponClipsEnabled(nextIndep);
        }

        bool prevHideRifleArms = _animSys.hideArmsInDualRifle;
        bool nextHideRifleArms = GUILayout.Toggle(prevHideRifleArms, " 🙈 AK-47 (Çift Silah): Elleri/Kolları Gizle (Sadece AK-47)");
        if (nextHideRifleArms != prevHideRifleArms)
        {
            _animSys.SetHideArmsInDualRifle(nextHideRifleArms);
        }

        DrawSlider("Çift Silah Geçiş Yumuşaklığı", ref _animSys.dualWieldBlendDuration, 0.04f, 0.40f, "F2", "s");
        DrawSlider("Sol El Genel Hız Çarpanı", ref _animSys.dualLeftHandSpeedMultiplier, 0.50f, 2.00f, "F2", "x");
        DrawSlider("Sağ El Genel Hız Çarpanı", ref _animSys.dualRightHandSpeedMultiplier, 0.50f, 2.00f, "F2", "x");

        GUILayout.Space(6);
        GUILayout.Label("<b>=== 🔄 ÇİFT EL RELOAD (2 ELLİ GEÇİŞ) ===</b>");
        DrawSlider("Reload Diğer Silahı İndirme (Unequip) Hızı", ref _animSys.dualReloadUnequipSpeedMultiplier, 0.50f, 4.00f, "F2", "x");
        DrawSlider("Reload Diğer Silahı Kaldırma (Equip) Hızı", ref _animSys.dualReloadEquipSpeedMultiplier, 0.50f, 4.00f, "F2", "x");
        DrawSlider("Reload 2 Elli Geçiş Yumuşaklığı", ref _animSys.dualReloadModeBlendDuration, 0.02f, 0.30f, "F2", "s");

        GUILayout.Space(8);
        GUILayout.Label("<b>=== 🎛️ ÇİFT EL SİLAH HIZLARI ===</b>");
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = _dualSubWeaponTab == 0 ? new Color(0.28f, 0.72f, 0.95f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("🔫 AK-74", GUILayout.Height(24))) _pendingDualSubWeaponTab = 0;
        GUI.backgroundColor = _dualSubWeaponTab == 1 ? new Color(0.95f, 0.56f, 0.24f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("💥 Pompalı", GUILayout.Height(24))) _pendingDualSubWeaponTab = 1;
        GUI.backgroundColor = _dualSubWeaponTab == 2 ? new Color(0.32f, 0.82f, 0.56f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("🔫 Tabanca", GUILayout.Height(24))) _pendingDualSubWeaponTab = 2;
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        GUILayout.Space(3);
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = _dualHandEditMode == 0 ? new Color(0.95f, 0.48f, 0.65f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("🤚 Sol Tekli Silah", GUILayout.Height(23))) _pendingDualHandEditMode = 0;
        GUI.backgroundColor = _dualHandEditMode == 1 ? new Color(0.38f, 0.78f, 0.98f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("✋ Sağ Tekli Silah", GUILayout.Height(23))) _pendingDualHandEditMode = 1;
        GUI.backgroundColor = _dualHandEditMode == 2 ? new Color(0.84f, 0.42f, 0.92f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("⚔️ İkisi (Senkron)", GUILayout.Height(23))) _pendingDualHandEditMode = 2;
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        int gunId = _dualSubWeaponTab == 0 ? 3 : (_dualSubWeaponTab == 1 ? 2 : 1);
        var rightCfg = _animSys.GetDualWeaponSpeeds(gunId, false);
        var leftCfg = _animSys.GetDualWeaponSpeeds(gunId, true);
        bool syncBoth = _dualHandEditMode == 2;
        bool refLeft = _dualHandEditMode == 0;
        var cfg = refLeft ? leftCfg : rightCfg;
        string handTag = _dualHandEditMode == 0 ? "Sol" : (_dualHandEditMode == 1 ? "Sağ" : "Dual");

        if (_dualHandEditMode == 0)
        {
            if (GUILayout.Button("📋 Sağ Tekli Ayarlarını Sola Kopyala", GUILayout.Height(20)))
            {
                leftCfg.CopyFrom(rightCfg);
                if (_player != null)
                {
                    if (gunId == 1) _player.Dual_Left_Fire_Cooldown_Pistol = _player.Dual_Fire_Cooldown_Pistol;
                    else if (gunId == 2) _player.Dual_Left_Fire_Cooldown_Shotgun = _player.Dual_Fire_Cooldown_Shotgun;
                    else _player.Dual_Left_Fire_Cooldown_Rifle = _player.Dual_Fire_Cooldown_Rifle;
                }
            }
        }
        else if (_dualHandEditMode == 1)
        {
            if (GUILayout.Button("📋 Sol Tekli Ayarlarını Sağa Kopyala", GUILayout.Height(20)))
            {
                rightCfg.CopyFrom(leftCfg);
                if (_player != null)
                {
                    if (gunId == 1) _player.Dual_Fire_Cooldown_Pistol = _player.Dual_Left_Fire_Cooldown_Pistol;
                    else if (gunId == 2) _player.Dual_Fire_Cooldown_Shotgun = _player.Dual_Left_Fire_Cooldown_Shotgun;
                    else _player.Dual_Fire_Cooldown_Rifle = _player.Dual_Left_Fire_Cooldown_Rifle;
                }
            }
        }

        GUILayout.Space(4);
        GUILayout.Label($"<b>--- 🧍 DURUŞ & HAREKET ({handTag}) ---</b>");
        DrawDualSyncedSlider($"{handTag} Idle (Durma) Hızı", ref cfg.idleSpeed, ref leftCfg.idleSpeed, syncBoth, 0.10f, 3.00f);
        DrawDualSyncedSlider($"{handTag} Sprint / Yürüme Hızı", ref cfg.walkSpeed, ref leftCfg.walkSpeed, syncBoth, 0.10f, 3.00f);
        if (gunId != 1)
        {
            float prepLen = _animSys.GetDualClipLength(refLeft, gunId, "runPrep");
            float prepDur = prepLen / Mathf.Max(0.05f, cfg.runPrepSpeed);
            DrawDualSyncedSlider($"{handTag} 1. Hazırlık (Prep) [{prepDur:F2}s]", ref cfg.runPrepSpeed, ref leftCfg.runPrepSpeed, syncBoth, 0.10f, 3.00f);
        }
        DrawDualSyncedSlider($"{handTag} Koşu (Running) Hızı", ref cfg.runSpeed, ref leftCfg.runSpeed, syncBoth, 0.10f, 3.00f);
        if (gunId != 1)
        {
            float afterLen = _animSys.GetDualClipLength(refLeft, gunId, "runAfter");
            float afterDur = afterLen / Mathf.Max(0.05f, cfg.runAfterSpeed);
            DrawDualSyncedSlider($"{handTag} 3. Çıkış (After) [{afterDur:F2}s]", ref cfg.runAfterSpeed, ref leftCfg.runAfterSpeed, syncBoth, 0.10f, 3.00f);
        }

        GUILayout.Space(6);
        GUILayout.Label($"<b>--- 💥 ATEŞ, RELOAD & ÇEKME ({handTag}) ---</b>");
        float fireLen = _animSys.GetDualClipLength(refLeft, gunId, "fire");
        float fireDur = fireLen / Mathf.Max(0.05f, cfg.fireAnimSpeed);
        float prevDualFire = cfg.fireAnimSpeed;
        DrawDualSliderWithTest(
            $"{handTag} Ateş Anim [{fireDur:F2}s]", ref cfg.fireAnimSpeed, 0.10f, 6.00f,
            _dualHandEditMode, "🔥", new Color(1f, 0.55f, 0.30f),
            () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: false); _animSys.PlayFire(true); },
            () => { EnsureDualSubWeaponEquipped(gunId, needLeft: false, needRight: true); _animSys.PlayFire(false); },
            () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: true); _animSys.PlayFire(true); _animSys.PlayFire(false); });
        if (syncBoth && !Mathf.Approximately(prevDualFire, cfg.fireAnimSpeed))
        {
            leftCfg.fireAnimSpeed = cfg.fireAnimSpeed;
        }

        if (_player != null)
        {
            if (gunId == 3)
            {
                if (refLeft)
                {
                    int rpm = Mathf.RoundToInt(60f / Mathf.Max(0.01f, _player.Dual_Left_Fire_Cooldown_Rifle));
                    DrawSlider($"{handTag} Atış Aralığı [{rpm} RPM]", ref _player.Dual_Left_Fire_Cooldown_Rifle, 0.025f, 0.30f, "F3", "s");
                }
                else
                {
                    int rpm = Mathf.RoundToInt(60f / Mathf.Max(0.01f, _player.Dual_Fire_Cooldown_Rifle));
                    float prevCd = _player.Dual_Fire_Cooldown_Rifle;
                    DrawSlider($"{handTag} Atış Aralığı [{rpm} RPM]", ref _player.Dual_Fire_Cooldown_Rifle, 0.025f, 0.30f, "F3", "s");
                    if (syncBoth && !Mathf.Approximately(prevCd, _player.Dual_Fire_Cooldown_Rifle))
                        _player.Dual_Left_Fire_Cooldown_Rifle = _player.Dual_Fire_Cooldown_Rifle;
                }
            }
            else if (gunId == 2)
            {
                if (refLeft)
                {
                    DrawSlider($"{handTag} Atış Aralığı (Cooldown)", ref _player.Dual_Left_Fire_Cooldown_Shotgun, 0.20f, 3.00f, "F2", "s");
                }
                else
                {
                    float prevCd = _player.Dual_Fire_Cooldown_Shotgun;
                    DrawSlider($"{handTag} Atış Aralığı (Cooldown)", ref _player.Dual_Fire_Cooldown_Shotgun, 0.20f, 3.00f, "F2", "s");
                    if (syncBoth && !Mathf.Approximately(prevCd, _player.Dual_Fire_Cooldown_Shotgun))
                        _player.Dual_Left_Fire_Cooldown_Shotgun = _player.Dual_Fire_Cooldown_Shotgun;
                }
            }
            else
            {
                if (refLeft)
                {
                    int rpm = Mathf.RoundToInt(60f / Mathf.Max(0.01f, _player.Dual_Left_Fire_Cooldown_Pistol));
                    DrawSlider($"{handTag} Atış Aralığı [{rpm} RPM]", ref _player.Dual_Left_Fire_Cooldown_Pistol, 0.05f, 0.80f, "F3", "s");
                }
                else
                {
                    int rpm = Mathf.RoundToInt(60f / Mathf.Max(0.01f, _player.Dual_Fire_Cooldown_Pistol));
                    float prevCd = _player.Dual_Fire_Cooldown_Pistol;
                    DrawSlider($"{handTag} Atış Aralığı [{rpm} RPM]", ref _player.Dual_Fire_Cooldown_Pistol, 0.05f, 0.80f, "F3", "s");
                    if (syncBoth && !Mathf.Approximately(prevCd, _player.Dual_Fire_Cooldown_Pistol))
                        _player.Dual_Left_Fire_Cooldown_Pistol = _player.Dual_Fire_Cooldown_Pistol;
                }
            }
        }

        if (gunId == 1)
        {
            if (_dualHandEditMode == 1)
            {
                float rightClipLen = _animSys.GetPistolReloadClipLength();
                float prevRightSpd = _animSys.pistolReloadAnimSpeed;
                float computedRightDur = rightClipLen / Mathf.Max(0.05f, _animSys.pistolReloadAnimSpeed);
                DrawDualSliderWithTest(
                    $"Sağ El 2H Reload [{computedRightDur:F2}s]", ref _animSys.pistolReloadAnimSpeed, 0.10f, 3.00f,
                    _dualHandEditMode, "🔄", new Color(0.45f, 0.85f, 1f),
                    () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: false); _player?.TriggerDualTwoHandReloadForTest(reloadRight: false, reloadLeft: true); },
                    () => { EnsureDualSubWeaponEquipped(gunId, needLeft: false, needRight: true); _player?.TriggerDualTwoHandReloadForTest(reloadRight: true, reloadLeft: false); },
                    () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: true); _player?.TriggerDualTwoHandReloadForTest(reloadRight: true, reloadLeft: true); });
                bool rightSpdChanged = !Mathf.Approximately(prevRightSpd, _animSys.pistolReloadAnimSpeed);
                if (rightSpdChanged && _player != null)
                {
                    _player.Pistol_Reload_Duration = Mathf.Clamp(rightClipLen / Mathf.Max(0.05f, _animSys.pistolReloadAnimSpeed), 0.25f, 4.00f);
                }
                if (_player != null)
                {
                    float prevRightDur = _player.Pistol_Reload_Duration;
                    DrawSlider("Sağ El 2H Reload Süre Kilidi (Sn)", ref _player.Pistol_Reload_Duration, 0.25f, 4.00f, "F2", "s");
                    if (!rightSpdChanged && !Mathf.Approximately(prevRightDur, _player.Pistol_Reload_Duration))
                    {
                        _animSys.pistolReloadAnimSpeed = Mathf.Clamp(rightClipLen / Mathf.Max(0.05f, _player.Pistol_Reload_Duration), 0.10f, 3.00f);
                    }
                }
            }
            else
            {
                float leftClipLen = _animSys.GetLeftTwoHandPistolReloadClipLength();
                float prevLeftSpd = _animSys.leftTwoHandPistolReloadAnimSpeed;
                float computedLeftDur = leftClipLen / Mathf.Max(0.05f, _animSys.leftTwoHandPistolReloadAnimSpeed);
                string reloadLabel = syncBoth ? $"Dual 2H Reload [{computedLeftDur:F2}s]" : $"Sol El 2H Reload [{computedLeftDur:F2}s]";
                string reloadLockLabel = syncBoth ? "Dual 2H Reload Süre Kilidi (Sn)" : "Sol El 2H Reload Süre Kilidi (Sn)";
                DrawDualSliderWithTest(
                    reloadLabel, ref _animSys.leftTwoHandPistolReloadAnimSpeed, 0.17f, 2.63f,
                    _dualHandEditMode, "🔄", new Color(0.45f, 0.85f, 1f),
                    () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: false); _player?.TriggerDualTwoHandReloadForTest(reloadRight: false, reloadLeft: true); },
                    () => { EnsureDualSubWeaponEquipped(gunId, needLeft: false, needRight: true); _player?.TriggerDualTwoHandReloadForTest(reloadRight: true, reloadLeft: false); },
                    () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: true); _player?.TriggerDualTwoHandReloadForTest(reloadRight: true, reloadLeft: true); });
                bool leftSpdChanged = !Mathf.Approximately(prevLeftSpd, _animSys.leftTwoHandPistolReloadAnimSpeed);
                if (leftSpdChanged)
                {
                    float syncedDur = Mathf.Clamp(leftClipLen / Mathf.Max(0.05f, _animSys.leftTwoHandPistolReloadAnimSpeed), 0.25f, 4.00f);
                    if (_player != null) _player.Left_TwoHand_Pistol_Reload_Duration = syncedDur;
                    if (syncBoth)
                    {
                        float rightClipLen = _animSys.GetPistolReloadClipLength();
                        if (_player != null) _player.Pistol_Reload_Duration = syncedDur;
                        _animSys.pistolReloadAnimSpeed = Mathf.Clamp(rightClipLen / Mathf.Max(0.05f, syncedDur), 0.10f, 3.00f);
                    }
                }
                if (_player != null)
                {
                    float prevLeftDur = _player.Left_TwoHand_Pistol_Reload_Duration;
                    DrawSlider(reloadLockLabel, ref _player.Left_TwoHand_Pistol_Reload_Duration, 0.25f, 4.00f, "F2", "s");
                    if (!leftSpdChanged && !Mathf.Approximately(prevLeftDur, _player.Left_TwoHand_Pistol_Reload_Duration))
                    {
                        float dur = _player.Left_TwoHand_Pistol_Reload_Duration;
                        _animSys.leftTwoHandPistolReloadAnimSpeed = Mathf.Clamp(leftClipLen / Mathf.Max(0.05f, dur), 0.17f, 2.63f);
                        if (syncBoth)
                        {
                            float rightClipLen = _animSys.GetPistolReloadClipLength();
                            _player.Pistol_Reload_Duration = dur;
                            _animSys.pistolReloadAnimSpeed = Mathf.Clamp(rightClipLen / Mathf.Max(0.05f, dur), 0.10f, 3.00f);
                        }
                    }
                }
            }

            var pistolMagDualUi = GetPistolMagazineReload();
            if (pistolMagDualUi != null)
            {
                bool prevDropDual = pistolMagDualUi.dropPhysicalMagazine;
                bool nextDropDual = GUILayout.Toggle(prevDropDual, " Fiziksel Şarjör Düşürme (Rigidbody)");
                if (nextDropDual != prevDropDual)
                {
                    ApplyPhysicalMagDropToPistols(nextDropDual);
                }
            }

            if (_dualHandEditMode != 1)
            {
                GUILayout.Space(6);
                GUILayout.Label("<b>--- 🔧 SOL TABANCA (Dual_Pistol) EL HİZASI ---</b>");
                Vector3 prevFinePos = _leftPistolFinePos;
                Vector3 prevFineRot = _leftPistolFineRot;
                DrawSlider("Konum X", ref _leftPistolFinePos.x, -0.25f, 0.25f, "F4", " m");
                DrawSlider("Konum Y", ref _leftPistolFinePos.y, -0.25f, 0.25f, "F4", " m");
                DrawSlider("Konum Z", ref _leftPistolFinePos.z, -0.25f, 0.25f, "F4", " m");
                DrawSlider("Açı Pitch (X)", ref _leftPistolFineRot.x, -180f, 180f, "F1", "°");
                DrawSlider("Açı Yaw (Y)", ref _leftPistolFineRot.y, -180f, 180f, "F1", "°");
                DrawSlider("Açı Roll (Z)", ref _leftPistolFineRot.z, -180f, 180f, "F1", "°");
                if (prevFinePos != _leftPistolFinePos || prevFineRot != _leftPistolFineRot)
                {
                    _player?.EnsureDualWeaponModels();
                    ReapplySavedLeftPistolFineOffset();
                }
                if (GUILayout.Button("↺ Hizayı Sıfırla", GUILayout.Height(22)))
                {
                    _leftPistolFinePos = Vector3.zero;
                    _leftPistolFineRot = Vector3.zero;
                    ReapplySavedLeftPistolFineOffset();
                }
            }
        }
        else if (gunId == 3)
        {
            float rifleReloadLen = _animSys.GetRifleReloadClipLength();
            float prevRifleReloadSpd = _animSys.rifleReloadAnimSpeed;
            float computedRifleDur = rifleReloadLen / Mathf.Max(0.05f, _animSys.rifleReloadAnimSpeed);
            DrawDualSliderWithTest(
                $"AK-74 2H Reload [{computedRifleDur:F2}s]", ref _animSys.rifleReloadAnimSpeed, 0.10f, 3.00f,
                _dualHandEditMode, "🔄", new Color(0.45f, 0.85f, 1f),
                () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: false); _player?.TriggerDualTwoHandReloadForTest(reloadRight: false, reloadLeft: true); },
                () => { EnsureDualSubWeaponEquipped(gunId, needLeft: false, needRight: true); _player?.TriggerDualTwoHandReloadForTest(reloadRight: true, reloadLeft: false); },
                () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: true); _player?.TriggerDualTwoHandReloadForTest(reloadRight: true, reloadLeft: true); });
            if (!Mathf.Approximately(prevRifleReloadSpd, _animSys.rifleReloadAnimSpeed) && _player != null)
            {
                _player.Rifle_Reload_Duration = rifleReloadLen / Mathf.Max(0.05f, _animSys.rifleReloadAnimSpeed);
            }
        }
        else
        {
            DrawDualSliderWithTest(
                "Pompalı 2H Fişek Takma Hızı", ref _animSys.shotgunReloadInsertSpeed, 0.10f, 3.00f,
                _dualHandEditMode, "🔄", new Color(0.45f, 0.85f, 1f),
                () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: false); _player?.TriggerDualTwoHandReloadForTest(reloadRight: false, reloadLeft: true); },
                () => { EnsureDualSubWeaponEquipped(gunId, needLeft: false, needRight: true); _player?.TriggerDualTwoHandReloadForTest(reloadRight: true, reloadLeft: false); },
                () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: true); _player?.TriggerDualTwoHandReloadForTest(reloadRight: true, reloadLeft: true); });
        }

        float prevDualEquip = cfg.equipAnimSpeed;
        DrawDualSliderWithTest(
            $"{handTag} Çekme (Equip) Hızı", ref cfg.equipAnimSpeed, 0.10f, 5.00f,
            _dualHandEditMode, "🎯", new Color(0.78f, 0.65f, 1f),
            () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: false); _animSys.PlayDualEquip(true); },
            () => { EnsureDualSubWeaponEquipped(gunId, needLeft: false, needRight: true); _animSys.PlayDualEquip(false); },
            () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: true); _animSys.PlayDualEquip(true); _animSys.PlayDualEquip(false); });
        if (syncBoth && !Mathf.Approximately(prevDualEquip, cfg.equipAnimSpeed))
        {
            leftCfg.equipAnimSpeed = cfg.equipAnimSpeed;
        }

        float prevDualUnequip = cfg.unequipAnimSpeed;
        DrawDualSliderWithTest(
            $"{handTag} İndirme (Unequip) Hızı", ref cfg.unequipAnimSpeed, 0.10f, 6.00f,
            _dualHandEditMode, "📥", new Color(0.95f, 0.65f, 0.85f),
            () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: false); _animSys.PlayDualHandUnequip(true); },
            () => { EnsureDualSubWeaponEquipped(gunId, needLeft: false, needRight: true); _animSys.PlayDualHandUnequip(false); },
            () => { EnsureDualSubWeaponEquipped(gunId, needLeft: true, needRight: true); _animSys.PlayDualHandUnequip(true); _animSys.PlayDualHandUnequip(false); });
        if (syncBoth && !Mathf.Approximately(prevDualUnequip, cfg.unequipAnimSpeed))
        {
            leftCfg.unequipAnimSpeed = cfg.unequipAnimSpeed;
        }

        DrawTransitionControls(_animSys.GetTransitionConfig(true, gunId), showUnequip: true);
    }

    private void DrawDualHandSelectorRow(string label, bool isLeftHand)
    {
        int activeId = isLeftHand ? _player.Left_Gun_ID : _player.Right_Gun_ID;
        GUILayout.BeginHorizontal();
        GUILayout.Label($"<b>{label}</b>", GUILayout.Width(52));

        GUI.backgroundColor = activeId == 1 ? new Color(0.32f, 0.82f, 0.56f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("Tabanca"))
        {
            int rId = isLeftHand ? _player.Right_Gun_ID : 1;
            int lId = isLeftHand ? 1 : _player.Left_Gun_ID;
            _player.SetDualLoadoutForTest(rId, lId);
        }

        GUI.backgroundColor = activeId == 2 ? new Color(0.95f, 0.56f, 0.24f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("Pompalı"))
        {
            int rId = isLeftHand ? _player.Right_Gun_ID : 2;
            int lId = isLeftHand ? 2 : _player.Left_Gun_ID;
            _player.SetDualLoadoutForTest(rId, lId);
        }

        GUI.backgroundColor = activeId == 3 ? new Color(0.28f, 0.72f, 0.95f) : new Color(0.28f, 0.30f, 0.34f);
        if (GUILayout.Button("AK-74"))
        {
            int rId = isLeftHand ? _player.Right_Gun_ID : 3;
            int lId = isLeftHand ? 3 : _player.Left_Gun_ID;
            _player.SetDualLoadoutForTest(rId, lId);
        }

        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();
    }

    private void SetDualReloadDurationForGun(int gunId, float dur)
    {
        if (_player == null) return;
        float clamped = Mathf.Clamp(dur, 0.25f, 4.0f);
        if (gunId == 1) _player.Dual_Reload_Duration_Pistol = clamped;
        else if (gunId == 2) _player.Dual_Reload_Duration_Shotgun = clamped;
        else _player.Dual_Reload_Duration_Rifle = clamped;
    }

    private void EnsureDualSubWeaponEquipped(int gunId, bool needLeft, bool needRight)
    {
        if (_player == null) return;
        int targetR = needRight ? gunId : _player.Right_Gun_ID;
        int targetL = needLeft ? gunId : _player.Left_Gun_ID;
        if (!_player.Dual_Weapon_Mode || _player.Right_Gun_ID != targetR || _player.Left_Gun_ID != targetL)
        {
            _player.SetDualLoadoutForTest(targetR, targetL);
        }
    }

    private void DrawTransitionControls(WeaponAnimationSystem.WeaponTransitionConfig tr, bool showUnequip)
    {
        if (tr == null) return;
        GUILayout.Space(6);
        float val = tr.GetUnifiedSmoothness();
        float prev = val;
        DrawSlider("🌊 Animasyon Geçiş Yumuşaklığı", ref val, 0.01f, 0.40f, "F3", "s");
        if (!Mathf.Approximately(prev, val))
        {
            tr.ApplyUnifiedSmoothness(val);
            if (_animSys != null)
            {
                float runPhase = Mathf.Clamp(val * 0.35f, 0.01f, 0.25f);
                if (tr == _animSys.GetTransitionConfig(false, 1))
                {
                    _animSys.pistolRunTransitionDuration = tr.runTransition;
                    _animSys.pistolEquipFadeOutDuration = tr.equipFadeOut;
                }
                else if (tr == _animSys.GetTransitionConfig(false, 2))
                {
                    _animSys.shotgunRunPhaseBlendDuration = runPhase;
                }
                else if (tr == _animSys.GetTransitionConfig(false, 3))
                {
                    _animSys.rifleRunPhaseBlendDuration = runPhase;
                }
                else if (tr == _animSys.GetTransitionConfig(true, 1))
                {
                    _animSys.GetDualWeaponSpeeds(1, false).runPhaseBlendDuration = runPhase;
                    _animSys.GetDualWeaponSpeeds(1, true).runPhaseBlendDuration = runPhase;
                }
                else if (tr == _animSys.GetTransitionConfig(true, 2))
                {
                    _animSys.GetDualWeaponSpeeds(2, false).runPhaseBlendDuration = runPhase;
                    _animSys.GetDualWeaponSpeeds(2, true).runPhaseBlendDuration = runPhase;
                }
                else if (tr == _animSys.GetTransitionConfig(true, 3))
                {
                    _animSys.GetDualWeaponSpeeds(3, false).runPhaseBlendDuration = runPhase;
                    _animSys.GetDualWeaponSpeeds(3, true).runPhaseBlendDuration = runPhase;
                }
            }
        }

        if (_animSys != null && (tr == _animSys.GetTransitionConfig(false, 1) || tr == _animSys.GetTransitionConfig(true, 1)))
        {
            DrawSlider("🏃 Depardan Ateşe Geçiş", ref tr.fireFromRunTransition, 0.02f, 0.30f, "F3", "s");
        }
    }

    private static void DrawSlider(string label, ref float val, float min, float max, string format = "F2", string suffix = "")
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label($"{label}: {val.ToString(format)}{suffix}", GUILayout.Width(220));
        val = GUILayout.HorizontalSlider(val, min, max);
        GUILayout.EndHorizontal();
    }

    private static void DrawDualSyncedSlider(string label, ref float activeVal, ref float leftMirrorVal, bool syncBoth, float min, float max, string format = "F2", string suffix = "x")
    {
        float prev = activeVal;
        DrawSlider(label, ref activeVal, min, max, format, suffix);
        if (syncBoth && !Mathf.Approximately(prev, activeVal))
        {
            leftMirrorVal = activeVal;
        }
    }

    private static void DrawSliderWithTest(string label, ref float val, float min, float max, string btnLabel, Color btnColor, Action onTest, string format = "F2", string suffix = "x", float btnWidth = 76f)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label($"{label}: {val.ToString(format)}{suffix}", GUILayout.Width(220));
        val = GUILayout.HorizontalSlider(val, min, max);
        Color prev = GUI.color;
        GUI.color = btnColor;
        if (GUILayout.Button(btnLabel, GUILayout.Width(btnWidth), GUILayout.Height(20)))
        {
            onTest?.Invoke();
        }
        GUI.color = prev;
        GUILayout.EndHorizontal();
    }

    private static void DrawDualSliderWithTest(string label, ref float val, float min, float max, int handMode, string icon, Color btnColor, Action onLeftTest, Action onRightTest, Action onBothTest, string format = "F2", string suffix = "x")
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label($"{label}: {val.ToString(format)}{suffix}", GUILayout.Width(215));
        val = GUILayout.HorizontalSlider(val, min, max);
        Color prev = GUI.color;
        GUI.color = btnColor;
        if (handMode == 0)
        {
            if (GUILayout.Button($"{icon} Sol", GUILayout.Width(66), GUILayout.Height(20)))
            {
                onLeftTest?.Invoke();
            }
        }
        else if (handMode == 1)
        {
            if (GUILayout.Button($"{icon} Sağ", GUILayout.Width(66), GUILayout.Height(20)))
            {
                onRightTest?.Invoke();
            }
        }
        else
        {
            if (GUILayout.Button("Sol", GUILayout.Width(38), GUILayout.Height(20)))
            {
                onLeftTest?.Invoke();
            }
            if (GUILayout.Button("Sağ", GUILayout.Width(38), GUILayout.Height(20)))
            {
                onRightTest?.Invoke();
            }
            if (GUILayout.Button("İkisi", GUILayout.Width(40), GUILayout.Height(20)))
            {
                onBothTest?.Invoke();
            }
        }
        GUI.color = prev;
        GUILayout.EndHorizontal();
    }
}
