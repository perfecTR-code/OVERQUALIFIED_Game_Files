using System;
using UnityEngine;

/// <summary>
/// Tek bir silah tipine ozel prosedurel sallanma (Weapon Sway) profili.
/// Kamera donus eylemsizligi, Bodycam serbest namlu kaymasi, strafe yatisi,
/// ziplama/inme agirligi ve organik nefes salinimi parametrelerini icerir.
/// </summary>
[Serializable]
public class WeaponSwayProfile
{
    public string weaponName = "Weapon";

    [Header("=== GENEL SIDDET ===")]
    [Tooltip("Bu silahin tum sallanma efektlerini carpan ana guc katsayisi")]
    [Range(0f, 2.5f)]
    public float overallIntensity = 1.0f;

    [Header("=== KAMERA DONUS SAVRULMASI (POZISYON - METRE) ===")]
    [Tooltip("Yatay kamera donusunde silahin yana kayma hassasiyeti")]
    [Range(0f, 0.12f)]
    public float lookPosX = 0.028f;

    [Tooltip("Yatay kaymanin ust siniri (Metre)")]
    [Range(0.01f, 0.2f)]
    public float maxLookPosX = 0.07f;

    [Tooltip("Dikey kamera donusunde silahin asagi/yukari kayma hassasiyeti")]
    [Range(0f, 0.12f)]
    public float lookPosY = 0.022f;

    [Tooltip("Dikey kaymanin ust siniri (Metre)")]
    [Range(0.01f, 0.2f)]
    public float maxLookPosY = 0.055f;

    [Tooltip("Hizli saga/sola donuste silahin hafifce geriye (omza) cekilme orani")]
    [Range(0f, 1.0f)]
    public float turnPullbackZ = 0.28f;

    [Header("=== KAMERA DONUS SAVRULMASI (NAMLU ACI & BILEK YATISI - DERECE) ===")]
    [Tooltip("Yatay donuste namlunun geriden gelme / savrulma acisi (Yaw)")]
    [Range(0f, 18f)]
    public float lookRotYaw = 5.5f;

    [Tooltip("Maksimum yatay namlu savrulma acisi (Derece)")]
    [Range(1f, 25f)]
    public float maxLookRotYaw = 13f;

    [Tooltip("Yukari/asagi bakarken namlunun geriden gelme egimi (Pitch)")]
    [Range(0f, 15f)]
    public float lookRotPitch = 4.2f;

    [Tooltip("Maksimum dikey namlu savrulma acisi (Derece)")]
    [Range(1f, 22f)]
    public float maxLookRotPitch = 10f;

    [Tooltip("Saga/sola donuste bilegin ve silahin kendi ekseninde yatisi (Roll tilt)")]
    [Range(0f, 18f)]
    public float lookRotRoll = 5.8f;

    [Tooltip("Maksimum bilek yatisi acisi (Derece)")]
    [Range(1f, 25f)]
    public float maxLookRotRoll = 13f;

    [Header("=== BODYCAM SERBEST NAMLU KAYMASI (FREE-AIM DRIFT) ===")]
    [Tooltip("Kamerayi cevirdiginde silahin bir sure kameradan bagimsiz eksende asili kalip sonradan merkeze donme orani")]
    [Range(0f, 2.0f)]
    public float bodycamDriftAmount = 0.78f;

    [Tooltip("Bodycam serbest kaymasinin cikabilecegi maksimum aci (Derece)")]
    [Range(0f, 15f)]
    public float bodycamMaxAngle = 6.2f;

    [Tooltip("Bodycam kaymasinin kameranin merkezine tekrar odaklanma hizi")]
    [Range(1f, 15f)]
    public float bodycamRecenterSpeed = 4.8f;

    [Header("=== YAY FIZIGI & AGIRLIK (SPRING-DAMPER) ===")]
    [Tooltip("Yay sertligi / tepki hizi (Dusuk = agir silah hissi, Yuksek = seri CoD hissi)")]
    [Range(4f, 30f)]
    public float springFrequency = 13.5f;

    [Tooltip("Yay sonumleme orani (<1 = hafif yaylanma/overshoot, 1 = kritik sonumleme)")]
    [Range(0.35f, 1.4f)]
    public float springDamping = 0.66f;

    [Header("=== HAREKET & YANA YATIS (STRAFE / WALK INERTIA) ===")]
    [Tooltip("A/D ile yan yururken silahin ters yone kaymasi (Metre)")]
    [Range(0f, 0.06f)]
    public float strafePosX = 0.018f;

    [Tooltip("A/D ile yan yururken silahin hafifce yana yatisi (Roll - Derece)")]
    [Range(0f, 10f)]
    public float strafeTiltRoll = 3.6f;

    [Tooltip("A/D ile yan yururken namlunun hafifce aci almasi (Yaw - Derece)")]
    [Range(0f, 5f)]
    public float strafeYawOffset = 1.6f;

    [Tooltip("Ileri/geri (W/S) giderken silahin derinlik kaymasi (Metre)")]
    [Range(0f, 0.05f)]
    public float forwardPosZ = 0.014f;

    [Tooltip("Ileri/geri (W/S) giderken namlu egimi (Pitch - Derece)")]
    [Range(0f, 5f)]
    public float forwardPitch = 1.1f;

    [Header("=== ZIPLAMA, NEFES VE YURUYUS SALINIMI ===")]
    [Tooltip("Ziplarken silahin yukari/asagi suzulmesi ve yere inince agirlik cokmesi")]
    [Range(0f, 2.5f)]
    public float jumpSwayAmount = 1.10f;

    [Tooltip("Dururken nefes alma konumsal salinimi (Metre)")]
    [Range(0f, 0.015f)]
    public float breathPosAmount = 0.0035f;

    [Tooltip("Dururken nefes alma acisal salinimi (Derece)")]
    [Range(0f, 3f)]
    public float breathRotAmount = 0.60f;

    [Tooltip("Nefes alma hizi")]
    [Range(0.3f, 3.5f)]
    public float breathSpeed = 1.15f;

    [Tooltip("Yururken animasyona ek prosedurel 8-cizme salinimi")]
    [Range(0f, 2.0f)]
    public float walkBobAmount = 0.48f;

    [Tooltip("Reload veya Equip sirasinda sarjor animasyonunu bozmamak icin sway azaltma carpani")]
    [Range(0f, 1f)]
    public float actionSwayMultiplier = 0.40f;

    public WeaponSwayProfile Clone()
    {
        return (WeaponSwayProfile)MemberwiseClone();
    }

    public static WeaponSwayProfile CreateIdealPistol()
    {
        return new WeaponSwayProfile
        {
            weaponName = "Tabanca (Pistol)",
            overallIntensity = 1.0f,
            lookPosX = 0.022f,
            maxLookPosX = 0.055f,
            lookPosY = 0.018f,
            maxLookPosY = 0.045f,
            turnPullbackZ = 0.22f,
            lookRotYaw = 4.2f,
            maxLookRotYaw = 10f,
            lookRotPitch = 3.2f,
            maxLookRotPitch = 8f,
            lookRotRoll = 4.8f,
            maxLookRotRoll = 11f,
            bodycamDriftAmount = 0.55f,
            bodycamMaxAngle = 4.5f,
            bodycamRecenterSpeed = 6.5f,
            springFrequency = 17.5f,
            springDamping = 0.74f,
            strafePosX = 0.014f,
            strafeTiltRoll = 2.6f,
            strafeYawOffset = 1.2f,
            forwardPosZ = 0.010f,
            forwardPitch = 0.8f,
            jumpSwayAmount = 0.85f,
            breathPosAmount = 0.0028f,
            breathRotAmount = 0.45f,
            breathSpeed = 1.35f,
            walkBobAmount = 0.35f,
            actionSwayMultiplier = 0.40f
        };
    }

    public static WeaponSwayProfile CreateIdealShotgun()
    {
        return new WeaponSwayProfile
        {
            weaponName = "Pompali (Shotgun)",
            overallIntensity = 1.15f,
            lookPosX = 0.038f,
            maxLookPosX = 0.090f,
            lookPosY = 0.030f,
            maxLookPosY = 0.075f,
            turnPullbackZ = 0.35f,
            lookRotYaw = 7.2f,
            maxLookRotYaw = 16f,
            lookRotPitch = 5.4f,
            maxLookRotPitch = 12.5f,
            lookRotRoll = 7.5f,
            maxLookRotRoll = 16f,
            bodycamDriftAmount = 1.05f,
            bodycamMaxAngle = 8.5f,
            bodycamRecenterSpeed = 3.8f,
            springFrequency = 10.5f,
            springDamping = 0.58f,
            strafePosX = 0.024f,
            strafeTiltRoll = 4.8f,
            strafeYawOffset = 2.2f,
            forwardPosZ = 0.018f,
            forwardPitch = 1.6f,
            jumpSwayAmount = 1.45f,
            breathPosAmount = 0.0045f,
            breathRotAmount = 0.85f,
            breathSpeed = 0.95f,
            walkBobAmount = 0.65f,
            actionSwayMultiplier = 0.35f
        };
    }

    public static WeaponSwayProfile CreateIdealRifle()
    {
        return new WeaponSwayProfile
        {
            weaponName = "Tufek (AK-74)",
            overallIntensity = 1.0f,
            lookPosX = 0.028f,
            maxLookPosX = 0.070f,
            lookPosY = 0.022f,
            maxLookPosY = 0.055f,
            turnPullbackZ = 0.28f,
            lookRotYaw = 5.5f,
            maxLookRotYaw = 13f,
            lookRotPitch = 4.2f,
            maxLookRotPitch = 10f,
            lookRotRoll = 5.8f,
            maxLookRotRoll = 13f,
            bodycamDriftAmount = 0.78f,
            bodycamMaxAngle = 6.2f,
            bodycamRecenterSpeed = 4.8f,
            springFrequency = 13.5f,
            springDamping = 0.66f,
            strafePosX = 0.018f,
            strafeTiltRoll = 3.6f,
            strafeYawOffset = 1.6f,
            forwardPosZ = 0.014f,
            forwardPitch = 1.1f,
            jumpSwayAmount = 1.10f,
            breathPosAmount = 0.0035f,
            breathRotAmount = 0.60f,
            breathSpeed = 1.15f,
            walkBobAmount = 0.48f,
            actionSwayMultiplier = 0.40f
        };
    }

    public static WeaponSwayProfile CreateIdealForGun(int gunId)
    {
        if (gunId == 2) return CreateIdealShotgun();
        if (gunId == 3) return CreateIdealRifle();
        return CreateIdealPistol();
    }

    public static WeaponSwayProfile CreateHeavyBodycamForGun(int gunId)
    {
        WeaponSwayProfile p = CreateIdealForGun(gunId);
        p.overallIntensity = Mathf.Clamp(p.overallIntensity * 1.25f, 0f, 2.5f);
        p.lookPosX = Mathf.Clamp(p.lookPosX * 1.35f, 0f, 0.12f);
        p.lookPosY = Mathf.Clamp(p.lookPosY * 1.35f, 0f, 0.12f);
        p.lookRotYaw = Mathf.Clamp(p.lookRotYaw * 1.45f, 0f, 18f);
        p.lookRotPitch = Mathf.Clamp(p.lookRotPitch * 1.35f, 0f, 15f);
        p.lookRotRoll = Mathf.Clamp(p.lookRotRoll * 1.45f, 0f, 18f);
        p.maxLookRotYaw = Mathf.Clamp(p.maxLookRotYaw * 1.35f, 1f, 25f);
        p.maxLookRotPitch = Mathf.Clamp(p.maxLookRotPitch * 1.35f, 1f, 22f);
        p.maxLookRotRoll = Mathf.Clamp(p.maxLookRotRoll * 1.35f, 1f, 25f);
        p.bodycamDriftAmount = Mathf.Clamp(p.bodycamDriftAmount * 1.65f, 0f, 2.0f);
        p.bodycamMaxAngle = Mathf.Clamp(p.bodycamMaxAngle * 1.45f, 0f, 15f);
        p.bodycamRecenterSpeed = Mathf.Clamp(p.bodycamRecenterSpeed * 0.65f, 1f, 15f);
        p.springFrequency = Mathf.Clamp(p.springFrequency * 0.72f, 4f, 30f);
        p.springDamping = Mathf.Clamp(p.springDamping * 0.84f, 0.35f, 1.4f);
        p.walkBobAmount = Mathf.Clamp(p.walkBobAmount * 1.35f, 0f, 2.0f);
        return p;
    }

    public static WeaponSwayProfile CreateSnappyCoDForGun(int gunId)
    {
        WeaponSwayProfile p = CreateIdealForGun(gunId);
        p.overallIntensity = Mathf.Clamp(p.overallIntensity * 0.90f, 0f, 2.5f);
        p.lookPosX = Mathf.Clamp(p.lookPosX * 0.82f, 0f, 0.12f);
        p.lookPosY = Mathf.Clamp(p.lookPosY * 0.82f, 0f, 0.12f);
        p.lookRotYaw = Mathf.Clamp(p.lookRotYaw * 0.78f, 0f, 18f);
        p.lookRotPitch = Mathf.Clamp(p.lookRotPitch * 0.78f, 0f, 15f);
        p.lookRotRoll = Mathf.Clamp(p.lookRotRoll * 0.85f, 0f, 18f);
        p.bodycamDriftAmount = Mathf.Clamp(p.bodycamDriftAmount * 0.35f, 0f, 2.0f);
        p.bodycamRecenterSpeed = Mathf.Clamp(p.bodycamRecenterSpeed * 1.6f, 1f, 15f);
        p.springFrequency = Mathf.Clamp(p.springFrequency * 1.35f, 4f, 30f);
        p.springDamping = Mathf.Clamp(p.springDamping * 1.15f, 0.35f, 1.4f);
        return p;
    }
}

/// <summary>
/// Call of Duty + Bodycam Tarzi Prosedurel Silah Sallanma Sistemi (WeaponSwaySystem).
/// Animasyon klipinden tamamen bagimsiz olarak 2. derece yay fizigi, Bodycam serbest namlu kaymasi,
/// bilek yatisi (Roll), strafe eylemsizligi, ziplama/inme agirligi ve organik nefes salinimi uygular.
/// F9 tusuyla acilan oyun ici canli arayuzden ve Inspector'dan her silah ayri ayri ayarlanabilir.
/// </summary>
[DefaultExecutionOrder(50)]
public class WeaponSwaySystem : MonoBehaviour
{
    private const string PrefsKey = "WeaponSwaySystem_ConfigV1";
    private const string EditorPendingSaveKey = "WeaponSway_PendingEditorSave";
    private const string CharPrefsKey = "CharacterControl_ConfigV1";
    private const string CharEditorPendingSaveKey = "CharacterControl_PendingEditorSave";
    private const string DefaultCamUpgradePrefsKey = "OVERQUALIFIED_CamDefaults75_126_V1";
    private const float MaxSubStep = 0.008f;

    public static WeaponSwaySystem Instance { get; private set; }
    public bool IsOwnMenuOpen => _showMenu;
    public bool IsCrosshairTabActive => _showMenu && _selectedCategoryTab == 3;
    public int PreviewCrosshairGunId => _selectedTabGunId;
    public static bool IsMenuOpen => (Instance != null && Instance._showMenu) || ArmatureDepthTweakUI.IsMenuOpen;

    [Header("=== GENEL SWAY KONTROLU ===")]
    [Tooltip("Prosedurel silah sallanmasini ac/kapat")]
    public bool enableSway = true;

    [Tooltip("Silahin kamera onundeki donme ekseni (Kamera lokal uzayinda gogus/onkol merkezi)")]
    public Vector3 pivotLocalOffset = new Vector3(0f, -0.15f, 0.12f);

    [Tooltip("Kapali = Gercekci eylemsizlik (silah donusun gerisinden gelir) | Acik = Ters/kirbac hissi")]
    public bool invertLookSway = false;

    [Tooltip("Opsiyonel kol kok objesi (Bos birakilirsa HandWithGloves otomatik bulunur)")]
    public Transform armsRootOverride;

    [Header("=== SILAH BAZLI PROFILLER ===")]
    public WeaponSwayProfile tabancaProfili = WeaponSwayProfile.CreateIdealPistol();
    public WeaponSwayProfile pompaliProfili = WeaponSwayProfile.CreateIdealShotgun();
    public WeaponSwayProfile tufekProfili = WeaponSwayProfile.CreateIdealRifle();

    [Header("=== CANLI AYAR MENUSU (IN-GAME UI - F9) ===")]
    [Tooltip("Oyun ici kontrol panelini acma/kapatma tusu")]
    public KeyCode menuToggleKey = KeyCode.F9;
    public bool enableInGameMenu = true;
    public bool loadSavedSettingsOnStart = true;

    [Serializable]
    private class SwaySaveData
    {
        public bool enableSway;
        public bool invertLookSway;
        public WeaponSwayProfile pistol;
        public WeaponSwayProfile shotgun;
        public WeaponSwayProfile rifle;
    }

    [Serializable]
    private class CharacterControlSaveData
    {
        public int version = 4;
        public bool infiniteHealth = false;

        // Kamera Bob & Dinamik FOV & Reload Titresimi
        public bool enableHeadBob = true;
        public bool enableDynamicFOV = true;
        public bool hasReloadShakeSettings = false;
        public bool enableReloadCameraShake = true;
        public float reloadShakeIntensity = 1.0f;
        public CameraHeadBobProfile pistolBob;
        public CameraHeadBobProfile shotgunBob;
        public CameraHeadBobProfile rifleBob;

        // Hareket & Ziplama
        public float charspeed = 10f;
        public float sprintMultiplier = 2f;
        public float jumpVelocity = 12f;
        public float crouchSpeedMultiplier = 0.55f;
        public float sprintRecoveryCooldown = 0.35f;

        // Kamera & Fare
        public float mouseSensitivity = 126f;
        public bool mouseSmoothing = false;
        public float mouseSmoothSpeed = 24f;
        public bool invertY = false;
        public float baseFOV = 75f;
        public float sprintFOVOffset = 6f;
        public float fovTransitionSpeed = 10f;
        public float slowMoLookCompensation = 0.85f;

        // Kayma (Slide)
        public bool holdToSlide = false;
        public float slideInitialSpeed = 23f;
        public float slideMaxSpeed = 27f;
        public float slideDuration = 0.78f;
        public float slideCooldown = 0.40f;
        public float slideRollAngle = 7f;
        public float slideFOVBoost = 9f;
        public float slideJumpBoost = 1.12f;
        public float slideJumpUpVel = 12f;

        // Duvar Kosusu (Wall-Run & Extra Air Jump)
        public bool enableWallRun = true;
        public bool wallRunShowHud = true;
        public float wallRunMinSpeed = 16.5f;
        public float wallRunMaxSpeed = 24f;
        public float wallRunMaxDuration = 1.85f;
        public float wallRunGravity = 3.2f;
        public float wallRunCameraRoll = 14f;
        public float wallRunFOVBoost = 7.5f;
        public float wallJumpUpVelocity = 12.5f;
        public float wallJumpSideForce = 11.5f;
        public float airJumpUpVelocity = 11.5f;
        public int extraJumpsAfterWallRun = 1;
        public int baseAirJumps = 0;

        // Zaman Yavaslatma (Slow-Mo)
        public bool slowMoToggleMode = true;
        public bool slowMoInfiniteEnergy = false;
        public bool slowMoShowHud = true;
        public float slowTimeScale = 0.25f;
        public float slowMoDrainPerSec = 26f;
        public float slowMoRegenPerSec = 16f;
        public float slowMoFOVOffset = -4.5f;

        // Tekme (Kick)
        public bool enableKick = true;
        public bool showKickLegVisual = true;
        public float kickCooldown = 0.55f;
        public float kickRange = 2.85f;
        public float kickDamage = 55f;
        public float kickKnockback = 13.5f;
        public float propLaunchForce = 24f;
        public float kickCameraPunch = 1.0f;
        public float kickWeaponDip = 1.0f;
    }

    // Pivot ve bilesen referanslari
    private Transform _armsRoot;
    private Transform _swayPivot;
    private Vector3 _basePivotLocalPos;
    private FPSCamera _fpsCamera;
    private CameraShake _cameraShake;
    private KarakterKontroluDuzeltilmis _moveController;
    private PlayerSlideController _slideController;
    private PlayerWallRunController _wallRunController;
    private PlayerKickController _kickController;
    private WeaponWallAvoidance _wallAvoidance;
    private DynamicCrosshairSystem _crosshairSystem;
    private SlowMotionController _slowMoController;
    private Player1 _player;
    private Rigidbody _rb;

    // Fallback look takibi (FPSCamera yoksa)
    private float _prevCamPitch;
    private float _prevBodyYaw;
    private bool _hasPrevLookAngles;

    // Yay fizigi durum degiskenleri
    private Vector3 _currentPos = Vector3.zero;
    private Vector3 _posVel = Vector3.zero;
    private Vector3 _currentRot = Vector3.zero;
    private Vector3 _rotVel = Vector3.zero;

    private Vector2 _smoothLookVel = Vector2.zero;
    private Vector2 _bodycamDrift = Vector2.zero;
    private float _prevVelY = 0f;
    private float _walkBobTimer = 0f;
    private float _actionBlend = 1f;
    private float _seed = 0f;

    // UI durum degiskenleri
    private bool _showMenu = false;
    private int _selectedCategoryTab = 0; // 0: Silah Sway, 1: Kamera Bob, 2: Karakter, 3: Crosshair
    private int _selectedTabGunId = 1;
    private int _lastSyncedPlayerGunId = -1;
    private int _pendingCategoryTab = -1;
    private int _pendingTabGunId = -1;
    private bool _resetScrollOnLayout = false;
    private Rect _windowRect = new Rect(400, 20, 510, 650);
    private Vector2 _scrollPos = Vector2.zero;
    private float _saveFeedbackTimer = 0f;
    private string _saveFeedbackMessage = "";

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        _seed = UnityEngine.Random.value * 500f;
        EnsureProfilesInitialized();

        if (loadSavedSettingsOnStart && PlayerPrefs.HasKey(PrefsKey))
        {
            ImportFromJson(PlayerPrefs.GetString(PrefsKey));
        }
    }

    void Start()
    {
        CacheReferences();
        if (loadSavedSettingsOnStart && PlayerPrefs.HasKey(CharPrefsKey))
        {
            ImportCharacterAndBobFromJson(PlayerPrefs.GetString(CharPrefsKey));
        }

        if (!PlayerPrefs.HasKey(DefaultCamUpgradePrefsKey))
        {
            if (_fpsCamera != null)
            {
                _fpsCamera.fareHassasiyeti = 126f;
                _fpsCamera.SetFieldOfView(75f);
            }
            if (_cameraShake != null)
            {
                _cameraShake.SetBaseFOV(75f);
            }
            PlayerPrefs.SetInt(DefaultCamUpgradePrefsKey, 1);
            SaveSettings();
        }

        EnsureSwayPivot();
        if (_player != null)
        {
            _selectedTabGunId = Mathf.Clamp(_player.Right_Gun_ID, 1, 3);
            _lastSyncedPlayerGunId = _selectedTabGunId;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void EnsureProfilesInitialized()
    {
        if (tabancaProfili == null) tabancaProfili = WeaponSwayProfile.CreateIdealPistol();
        if (pompaliProfili == null) pompaliProfili = WeaponSwayProfile.CreateIdealShotgun();
        if (tufekProfili == null) tufekProfili = WeaponSwayProfile.CreateIdealRifle();
    }

    private void CacheReferences()
    {
        if (_player == null) _player = GetComponent<Player1>() ?? GetComponentInParent<Player1>() ?? FindFirstObjectByType<Player1>();
        if (_rb == null) _rb = GetComponent<Rigidbody>() ?? GetComponentInParent<Rigidbody>();
        if (_fpsCamera == null) _fpsCamera = GetComponentInChildren<FPSCamera>(true) ?? FindFirstObjectByType<FPSCamera>();
        if (_cameraShake == null) _cameraShake = GetComponentInChildren<CameraShake>(true) ?? (_fpsCamera != null ? _fpsCamera.GetComponent<CameraShake>() : null) ?? FindFirstObjectByType<CameraShake>();
        if (_moveController == null) _moveController = GetComponent<KarakterKontroluDuzeltilmis>() ?? GetComponentInParent<KarakterKontroluDuzeltilmis>() ?? FindFirstObjectByType<KarakterKontroluDuzeltilmis>();
        if (_slideController == null) _slideController = GetComponent<PlayerSlideController>() ?? GetComponentInParent<PlayerSlideController>() ?? FindFirstObjectByType<PlayerSlideController>();
        if (_wallRunController == null) _wallRunController = GetComponent<PlayerWallRunController>() ?? GetComponentInParent<PlayerWallRunController>() ?? FindFirstObjectByType<PlayerWallRunController>();
        if (_kickController == null) _kickController = GetComponent<PlayerKickController>() ?? GetComponentInParent<PlayerKickController>() ?? FindFirstObjectByType<PlayerKickController>();
        if (_wallAvoidance == null) _wallAvoidance = GetComponent<WeaponWallAvoidance>() ?? GetComponentInParent<WeaponWallAvoidance>() ?? WeaponWallAvoidance.Instance ?? FindFirstObjectByType<WeaponWallAvoidance>();
        if (_crosshairSystem == null) _crosshairSystem = GetComponent<DynamicCrosshairSystem>() ?? GetComponentInParent<DynamicCrosshairSystem>() ?? DynamicCrosshairSystem.Instance ?? FindFirstObjectByType<DynamicCrosshairSystem>();
        if (_slowMoController == null) _slowMoController = GetComponent<SlowMotionController>() ?? GetComponentInParent<SlowMotionController>() ?? FindFirstObjectByType<SlowMotionController>();
    }

    /// <summary>
    /// HandWithGloves objesi local origin'i karakterin ayaklarinda (y = -2) tuttugu icin
    /// dogrudan kol objesini dondurmek silahi ekrandan firlatir. Bunun yerine Kamera altinda
    /// onkol/gogus hizasinda temiz bir WeaponSwayPivot olusturulur ve kol objesi bunun altina alinir.
    /// </summary>
    private void EnsureSwayPivot()
    {
        if (_swayPivot != null && _armsRoot != null) return;

        if (_armsRoot == null)
        {
            if (armsRootOverride != null) _armsRoot = armsRootOverride;
            else if (WeaponAnimationSystem.Instance != null && WeaponAnimationSystem.Instance.targetAnimator != null)
                _armsRoot = WeaponAnimationSystem.Instance.targetAnimator.transform;
            else if (_player != null && _player.Player_Arms_Animator != null)
                _armsRoot = _player.Player_Arms_Animator.transform;
            else
            {
                Animator anim = GetComponentInChildren<Animator>(true);
                if (anim != null) _armsRoot = anim.transform;
                else
                {
                    GameObject armsGo = GameObject.Find("HandWithGloves");
                    if (armsGo != null) _armsRoot = armsGo.transform;
                }
            }
        }

        if (_armsRoot == null) return;

        Transform parent = _armsRoot.parent;
        if (parent != null && parent.name == "WeaponSwayPivot")
        {
            _swayPivot = parent;
            _basePivotLocalPos = _swayPivot.localPosition;
            return;
        }

        Transform camParent = parent != null ? parent : (_fpsCamera != null ? _fpsCamera.transform : null);
        if (camParent == null) return;

        GameObject pivotGo = new GameObject("WeaponSwayPivot");
        _swayPivot = pivotGo.transform;
        _swayPivot.SetParent(camParent, false);
        _swayPivot.localPosition = pivotLocalOffset;
        _swayPivot.localRotation = Quaternion.identity;
        _swayPivot.localScale = Vector3.one;

        _armsRoot.SetParent(_swayPivot, true);
        _basePivotLocalPos = pivotLocalOffset;
    }

    void Update()
    {
        if (_saveFeedbackTimer > 0f)
        {
            _saveFeedbackTimer = Mathf.Max(0f, _saveFeedbackTimer - Time.unscaledDeltaTime);
        }

        // Oyuncu 1-2-3 tuslariyla silah degistirdiginde menudeki sekmeyi senkronize et
        if (_player != null && _player.Right_Gun_ID != _lastSyncedPlayerGunId)
        {
            _lastSyncedPlayerGunId = _player.Right_Gun_ID;
            _selectedTabGunId = Mathf.Clamp(_lastSyncedPlayerGunId, 1, 3);
        }

        if (Player1.Instance != null && Player1.Instance.IsDead)
        {
            if (_showMenu) _showMenu = false;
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
        if (_showMenu)
        {
            if (_player != null) _selectedTabGunId = Mathf.Clamp(_player.Right_Gun_ID, 1, 3);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!ArmatureDepthTweakUI.IsMenuOpen && !WeaponVFXManager.IsMenuOpen && !RifleAnimationTweakUI.IsMenuOpen && !EnemyArenaSpawnerUI.IsMenuOpen && !AudioTweakUI.IsMenuOpen
                 && (Player1.Instance == null || !Player1.Instance.IsDead))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void LateUpdate()
    {
        if (_swayPivot == null || _armsRoot == null)
        {
            CacheReferences();
            EnsureSwayPivot();
            if (_swayPivot == null) return;
        }

        float scaledDt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.033f);
        float unscaledDt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0001f, 0.033f);
        float dt = (Time.timeScale > 0.0001f && Time.timeScale < 0.999f)
            ? Mathf.Lerp(scaledDt, unscaledDt, 0.65f)
            : scaledDt;
        float lookDt = (_fpsCamera != null) ? Mathf.Clamp(_fpsCamera.LastLookDeltaTime, 0.0001f, 0.033f) : dt;

        int activeGunId = _player != null ? _player.Right_Gun_ID : 1;
        WeaponSwayProfile profile = GetProfile(activeGunId);

        bool isDead = _player != null && _player.IsDead;
        if (!enableSway || profile == null || isDead)
        {
            StepSpring(ref _currentPos, ref _posVel, Vector3.zero, 16f, 0.9f, dt);
            StepSpring(ref _currentRot, ref _rotVel, Vector3.zero, 16f, 0.9f, dt);
            ApplyPivotTransform();
            return;
        }

        bool menuBlocking = Cursor.lockState != CursorLockMode.Locked || IsMenuOpen || WeaponVFXManager.IsMenuOpen || RifleAnimationTweakUI.IsMenuOpen || EnemyArenaSpawnerUI.IsMenuOpen || AudioTweakUI.IsMenuOpen;
        Vector2 lookDelta = menuBlocking ? Vector2.zero : ReadLookDelta();

        Vector3 targetPos = Vector3.zero;
        Vector3 targetRot = Vector3.zero;

        EvaluateLookInertia(lookDelta, lookDt, profile, ref targetPos, ref targetRot);
        EvaluateBodycamDrift(lookDelta, dt, profile, ref targetPos, ref targetRot);
        EvaluateMovementTilt(menuBlocking, dt, profile, ref targetPos, ref targetRot);
        EvaluateJumpAndLanding(dt, profile, ref targetPos, ref targetRot);
        EvaluateBreathingAndWalkBob(scaledDt, profile, ref targetPos, ref targetRot);

        if (PlayerSlideController.IsSlidingActive)
        {
            targetRot.z += PlayerSlideController.CurrentSlideRoll * 0.55f;
            targetPos.y -= 0.012f;
        }
        else if (PlayerWallRunController.IsWallRunningActive)
        {
            targetRot.z += PlayerWallRunController.CurrentWallRunRoll * 0.40f;
        }

        if (_kickController != null && _kickController.WeaponDipNormalized > 0.001f)
        {
            float wallAtten = 1f - (_wallAvoidance != null ? _wallAvoidance.ObstructionFactor * 0.85f : 0f);
            float dip = _kickController.WeaponDipNormalized * _kickController.weaponDipStrength * wallAtten;
            targetPos.y -= 0.095f * dip;
            targetPos.z -= 0.065f * dip;
            targetRot.x += 18f * dip;
            targetRot.z -= 11f * dip;
        }

        // Reload / Equip aksiyonlarinda sarjor animasyonunu korumak icin yumusak azaltma
        bool actionActive = WeaponAnimationSystem.Instance != null && WeaponAnimationSystem.Instance.IsActionPlaying();
        float targetActionBlend = actionActive ? profile.actionSwayMultiplier : 1f;
        _actionBlend = Mathf.Lerp(_actionBlend, targetActionBlend, 1f - Mathf.Exp(-14f * dt));

        float scale = profile.overallIntensity * _actionBlend;
        targetPos *= scale;
        targetRot *= scale;

        StepSpring(ref _currentPos, ref _posVel, targetPos, profile.springFrequency, profile.springDamping, dt);
        StepSpring(ref _currentRot, ref _rotVel, targetRot, profile.springFrequency, profile.springDamping, dt);
        ApplyPivotTransform();
    }

    private Vector2 ReadLookDelta()
    {
        if (_fpsCamera != null)
        {
            return _fpsCamera.LastLookDelta;
        }

        Transform camTr = Camera.main != null ? Camera.main.transform : transform;
        float pitch = camTr.localEulerAngles.x;
        if (pitch > 180f) pitch -= 360f;
        float yaw = (_player != null ? _player.transform.eulerAngles.y : camTr.eulerAngles.y);

        if (!_hasPrevLookAngles)
        {
            _prevCamPitch = pitch;
            _prevBodyYaw = yaw;
            _hasPrevLookAngles = true;
            return Vector2.zero;
        }

        float deltaYaw = Mathf.DeltaAngle(_prevBodyYaw, yaw);
        float deltaPitch = _prevCamPitch - pitch;
        _prevCamPitch = pitch;
        _prevBodyYaw = yaw;
        return new Vector2(deltaYaw, deltaPitch);
    }

    private void EvaluateLookInertia(Vector2 lookDelta, float dt, WeaponSwayProfile p, ref Vector3 targetPos, ref Vector3 targetRot)
    {
        Vector2 rawNormVel = (lookDelta / dt) / 150f;
        float velSmooth = 1f - Mathf.Exp(-28f * dt);
        _smoothLookVel = Vector2.Lerp(_smoothLookVel, rawNormVel, velSmooth);

        float sign = invertLookSway ? -1f : 1f;
        float lookPosX = SoftClamp(-_smoothLookVel.x * p.lookPosX * sign, p.maxLookPosX);
        float lookPosY = SoftClamp(-_smoothLookVel.y * p.lookPosY * sign, p.maxLookPosY);
        float lookPosZ = -Mathf.Abs(lookPosX) * p.turnPullbackZ;

        targetPos.x += lookPosX;
        targetPos.y += lookPosY;
        targetPos.z += lookPosZ;

        targetRot.y += SoftClamp(-_smoothLookVel.x * p.lookRotYaw * sign, p.maxLookRotYaw);
        targetRot.x += SoftClamp(_smoothLookVel.y * p.lookRotPitch * sign, p.maxLookRotPitch);
        targetRot.z += SoftClamp(_smoothLookVel.x * p.lookRotRoll * sign, p.maxLookRotRoll);
    }

    private void EvaluateBodycamDrift(Vector2 lookDelta, float dt, WeaponSwayProfile p, ref Vector3 targetPos, ref Vector3 targetRot)
    {
        if (p.bodycamDriftAmount <= 0.001f || p.bodycamMaxAngle <= 0.001f)
        {
            _bodycamDrift = Vector2.Lerp(_bodycamDrift, Vector2.zero, 1f - Mathf.Exp(-10f * dt));
            return;
        }

        float sign = invertLookSway ? -1f : 1f;
        _bodycamDrift.x = SoftClamp(_bodycamDrift.x - lookDelta.x * 0.12f * p.bodycamDriftAmount * sign, p.bodycamMaxAngle);
        _bodycamDrift.y = SoftClamp(_bodycamDrift.y + lookDelta.y * 0.09f * p.bodycamDriftAmount * sign, p.bodycamMaxAngle * 0.75f);

        float recenter = 1f - Mathf.Exp(-p.bodycamRecenterSpeed * dt);
        _bodycamDrift = Vector2.Lerp(_bodycamDrift, Vector2.zero, recenter);

        targetRot.y += _bodycamDrift.x;
        targetRot.x += _bodycamDrift.y;
        targetRot.z -= _bodycamDrift.x * 0.45f;

        targetPos.x += _bodycamDrift.x * 0.0032f;
        targetPos.y -= _bodycamDrift.y * 0.0025f;
    }

    private void EvaluateMovementTilt(bool menuBlocking, float dt, WeaponSwayProfile p, ref Vector3 targetPos, ref Vector3 targetRot)
    {
        float h = menuBlocking ? 0f : Input.GetAxisRaw("Horizontal");
        float v = menuBlocking ? 0f : Input.GetAxisRaw("Vertical");

        targetPos.x += -h * p.strafePosX;
        targetPos.z += -v * p.forwardPosZ;

        targetRot.x += v * p.forwardPitch;
        targetRot.y += h * p.strafeYawOffset;
        targetRot.z += -h * p.strafeTiltRoll;
    }

    private void EvaluateJumpAndLanding(float dt, WeaponSwayProfile p, ref Vector3 targetPos, ref Vector3 targetRot)
    {
        if (_rb == null || p.jumpSwayAmount <= 0.001f)
            return;

        float velY = _rb.linearVelocity.y;
        targetPos.y += SoftClamp(-velY * 0.0035f * p.jumpSwayAmount, 0.045f);
        targetRot.x += SoftClamp(velY * 0.55f * p.jumpSwayAmount, 6.5f);

        // Yere inis darbesini tespit et ve yay hizina ani agirlik sok
        if (_prevVelY < -2.5f && velY > -0.6f)
        {
            float impact = Mathf.Clamp(-_prevVelY / 10f, 0.25f, 1.5f) * p.jumpSwayAmount * p.overallIntensity * _actionBlend;
            _posVel.y -= impact * 0.45f;
            _rotVel.x += impact * 42f;
            _rotVel.z += (UnityEngine.Random.value > 0.5f ? 1f : -1f) * impact * 22f;
        }

        _prevVelY = velY;
    }

    private void EvaluateBreathingAndWalkBob(float dt, WeaponSwayProfile p, ref Vector3 targetPos, ref Vector3 targetRot)
    {
        float t = Time.time * p.breathSpeed + _seed;
        if (_slideController == null) _slideController = PlayerSlideController.Instance;
        bool isSprinting = _moveController != null
            ? _moveController.IsSprinting
            : ((Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
               && (_player == null || _player.IsSprintAllowed)
               && _rb != null
               && new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.z).sqrMagnitude > 4f);
        float breathAtten = isSprinting ? 0.35f : 1f;

        float noiseX = (Mathf.PerlinNoise(_seed + 1.7f, t * 0.65f) - 0.5f) * 2f;
        float noiseY = (Mathf.PerlinNoise(_seed + 5.3f, t * 0.72f) - 0.5f) * 2f;

        float breathSin = Mathf.Sin(t * 1.4f);
        float breathCos = Mathf.Cos(t * 0.85f);

        targetPos.x += (breathCos * 0.55f + noiseX * 0.45f) * p.breathPosAmount * breathAtten;
        targetPos.y += (breathSin * 0.65f + noiseY * 0.35f) * p.breathPosAmount * breathAtten;

        targetRot.x += (breathSin * 0.6f + noiseY * 0.4f) * p.breathRotAmount * breathAtten;
        targetRot.y += (breathCos * 0.5f + noiseX * 0.5f) * p.breathRotAmount * 0.75f * breathAtten;
        targetRot.z += -breathCos * p.breathRotAmount * 0.4f * breathAtten;

        // Yuruyus / depar sirasinda eklenti 8-cizme sallanmasi
        if (p.walkBobAmount > 0.001f && _rb != null)
        {
            Vector2 horizVel = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.z);
            float speedMag = horizVel.magnitude;
            bool grounded = (_slideController != null && _slideController.isActiveAndEnabled)
                ? _slideController.IsGrounded
                : Mathf.Abs(_rb.linearVelocity.y) < 1.2f;

            if (speedMag > 0.6f && grounded && !PlayerSlideController.IsSlidingActive && !PlayerWallRunController.IsWallRunningActive)
            {
                float speedNorm = Mathf.Clamp01(speedMag / 16f);
                float bobRate = isSprinting ? 13.5f : 9.0f;
                _walkBobTimer += dt * bobRate;

                float sinBob = Mathf.Sin(_walkBobTimer);
                float cosBob = Mathf.Cos(_walkBobTimer * 2f);

                targetPos.x += sinBob * 0.0085f * p.walkBobAmount * speedNorm;
                targetPos.y += (cosBob - 1f) * 0.0045f * p.walkBobAmount * speedNorm;

                targetRot.z += -sinBob * 1.35f * p.walkBobAmount * speedNorm;
                targetRot.x += cosBob * 0.65f * p.walkBobAmount * speedNorm;
            }
            else
            {
                _walkBobTimer = Mathf.MoveTowards(_walkBobTimer, 0f, dt * 4f);
            }
        }
    }

    private static float SoftClamp(float val, float max)
    {
        if (max <= 0.0001f) return 0f;
        return max * (float)Math.Tanh(val / max);
    }

    private static void StepSpring(ref Vector3 value, ref Vector3 velocity, Vector3 target, float freq, float dampingRatio, float dt)
    {
        float omega = Mathf.Clamp(freq, 2f, 35f);
        float zeta = Mathf.Clamp(dampingRatio, 0.25f, 2.0f);

        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / MaxSubStep), 1, 6);
        float subDt = dt / steps;
        float k = omega * omega;
        float c = 2f * zeta * omega;

        for (int i = 0; i < steps; i++)
        {
            Vector3 accel = (target - value) * k - velocity * c;
            velocity += accel * subDt;
            value += velocity * subDt;
        }
    }

    private void ApplyPivotTransform()
    {
        if (_swayPivot == null) return;
        bool isDead = _player != null && _player.IsDead;
        bool wallActive = _wallAvoidance != null && !isDead;
        Vector3 wallPos = wallActive ? _wallAvoidance.CurrentPosOffset : Vector3.zero;
        Vector3 wallRot = wallActive ? _wallAvoidance.CurrentRotOffset : Vector3.zero;

        float armatureDepthZ = (!isDead && ArmatureDepthTweakUI.Instance != null)
            ? ArmatureDepthTweakUI.Instance.GetEffectiveDepthOffsetZ(wallActive ? _wallAvoidance.ObstructionFactor : 0f)
            : 0f;

        Vector3 localPos = _basePivotLocalPos + _currentPos + wallPos;
        localPos.z += armatureDepthZ;

        if (wallActive && _wallAvoidance.ObstructionFactor > 0.01f)
        {
            localPos.z = Mathf.Max(-0.85f, localPos.z);
        }

        _swayPivot.localPosition = localPos;
        _swayPivot.localRotation = Quaternion.Euler(wallRot) * Quaternion.Euler(_currentRot);
    }

    public WeaponSwayProfile GetProfile(int gunId)
    {
        if (gunId == 2) return pompaliProfili;
        if (gunId == 3) return tufekProfili;
        return tabancaProfili;
    }

    public void SetProfile(int gunId, WeaponSwayProfile profile)
    {
        if (profile == null) return;
        if (gunId == 2) pompaliProfili = profile;
        else if (gunId == 3) tufekProfili = profile;
        else tabancaProfili = profile;
    }

    // =========================================================================
    // KAYDETME VE YUKLEME (JSON + PLAY MODE -> EDITOR AKTARIMI)
    // =========================================================================

    public string ExportToJson()
    {
        EnsureProfilesInitialized();
        SwaySaveData data = new SwaySaveData
        {
            enableSway = enableSway,
            invertLookSway = invertLookSway,
            pistol = tabancaProfili.Clone(),
            shotgun = pompaliProfili.Clone(),
            rifle = tufekProfili.Clone()
        };
        return JsonUtility.ToJson(data);
    }

    public void ImportFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        SwaySaveData data = JsonUtility.FromJson<SwaySaveData>(json);
        if (data == null) return;

        enableSway = data.enableSway;
        invertLookSway = data.invertLookSway;
        if (data.pistol != null) tabancaProfili = data.pistol;
        if (data.shotgun != null) pompaliProfili = data.shotgun;
        if (data.rifle != null) tufekProfili = data.rifle;
    }

    public string ExportCharacterAndBobToJson()
    {
        CacheReferences();
        CharacterControlSaveData data = new CharacterControlSaveData();
        data.version = 4;

        if (_cameraShake != null)
        {
            _cameraShake.EnsureBobProfilesInitialized();
            data.enableHeadBob = _cameraShake.enableHeadBob;
            data.enableDynamicFOV = _cameraShake.enableDynamicFOV;
            data.hasReloadShakeSettings = true;
            data.enableReloadCameraShake = _cameraShake.enableReloadCameraShake;
            data.reloadShakeIntensity = _cameraShake.reloadShakeIntensity;
            data.pistolBob = _cameraShake.GetBobProfile(1).Clone();
            data.shotgunBob = _cameraShake.GetBobProfile(2).Clone();
            data.rifleBob = _cameraShake.GetBobProfile(3).Clone();
            data.baseFOV = _cameraShake.baseFOV;
            data.sprintFOVOffset = _cameraShake.sprintFOVOffset;
            data.fovTransitionSpeed = _cameraShake.fovTransitionSpeed;
        }

        if (_moveController != null)
        {
            data.charspeed = _moveController.charspeed;
            data.sprintMultiplier = _moveController.sprintMultiplier;
            data.jumpVelocity = _moveController.JumpVelocity;
        }

        if (_player != null)
        {
            data.sprintRecoveryCooldown = _player.Sprint_Recovery_Cooldown;
            data.infiniteHealth = _player.infiniteHealth;
        }

        if (_fpsCamera != null)
        {
            data.mouseSensitivity = _fpsCamera.fareHassasiyeti;
            data.mouseSmoothing = false;
            data.mouseSmoothSpeed = _fpsCamera.yumusatmaHizi;
            data.invertY = _fpsCamera.fareTersY;
            data.slowMoLookCompensation = _fpsCamera.slowMoLookCompensation;
            if (_cameraShake == null)
            {
                data.baseFOV = _fpsCamera.fieldOfView;
            }
        }

        if (_slideController != null)
        {
            data.crouchSpeedMultiplier = _slideController.crouchSpeedMultiplier;
            data.holdToSlide = _slideController.holdToSlide;
            data.slideInitialSpeed = _slideController.slideInitialSpeed;
            data.slideMaxSpeed = _slideController.slideMaxSpeed;
            data.slideDuration = _slideController.slideDuration;
            data.slideCooldown = _slideController.slideCooldown;
            data.slideRollAngle = _slideController.slideCameraRollAngle;
            data.slideFOVBoost = _slideController.slideFOVBoost;
            data.slideJumpBoost = _slideController.slideJumpHorizontalBoost;
            data.slideJumpUpVel = _slideController.slideJumpUpVelocity;
        }

        if (_wallRunController != null)
        {
            data.enableWallRun = _wallRunController.enableWallRun;
            data.wallRunShowHud = _wallRunController.showParkourHud;
            data.wallRunMinSpeed = _wallRunController.wallRunMinSpeed;
            data.wallRunMaxSpeed = _wallRunController.wallRunMaxSpeed;
            data.wallRunMaxDuration = _wallRunController.wallRunMaxDuration;
            data.wallRunGravity = _wallRunController.wallRunGravity;
            data.wallRunCameraRoll = _wallRunController.wallRunCameraRoll;
            data.wallRunFOVBoost = _wallRunController.wallRunFOVBoost;
            data.wallJumpUpVelocity = _wallRunController.wallJumpUpVelocity;
            data.wallJumpSideForce = _wallRunController.wallJumpSideForce;
            data.airJumpUpVelocity = _wallRunController.airJumpUpVelocity;
            data.extraJumpsAfterWallRun = _wallRunController.extraJumpsAfterWallRun;
            data.baseAirJumps = _wallRunController.baseAirJumps;
        }

        if (_slowMoController != null)
        {
            data.slowMoToggleMode = _slowMoController.toggleMode;
            data.slowMoInfiniteEnergy = _slowMoController.infiniteEnergy;
            data.slowMoShowHud = _slowMoController.showHudBar;
            data.slowTimeScale = _slowMoController.slowTimeScale;
            data.slowMoDrainPerSec = _slowMoController.drainPerSecond;
            data.slowMoRegenPerSec = _slowMoController.regenPerSecond;
            data.slowMoFOVOffset = _slowMoController.slowMoFOVOffset;
        }

        if (_kickController != null)
        {
            data.enableKick = _kickController.enableKick;
            data.showKickLegVisual = _kickController.showPrototypeLegVisual;
            data.kickCooldown = _kickController.kickCooldown;
            data.kickRange = _kickController.kickRange;
            data.kickDamage = _kickController.enemyDamage;
            data.kickKnockback = _kickController.enemyKnockbackForce;
            data.propLaunchForce = _kickController.propLaunchForce;
            data.kickCameraPunch = _kickController.cameraPunchStrength;
            data.kickWeaponDip = _kickController.weaponDipStrength;
        }

        return JsonUtility.ToJson(data);
    }

    public void ImportCharacterAndBobFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;

        CharacterControlSaveData data = null;
        try
        {
            data = JsonUtility.FromJson<CharacterControlSaveData>(json);
        }
        catch
        {
            return;
        }

        if (data == null || data.version <= 0) return;

        CacheReferences();

        if (_cameraShake != null)
        {
            _cameraShake.enableHeadBob = data.enableHeadBob;
            _cameraShake.enableDynamicFOV = data.enableDynamicFOV;
            if (data.hasReloadShakeSettings)
            {
                _cameraShake.enableReloadCameraShake = data.enableReloadCameraShake;
                _cameraShake.reloadShakeIntensity = Mathf.Clamp(data.reloadShakeIntensity, 0f, 2.5f);
            }
            _cameraShake.SetBobProfile(1, SanitizeBobProfile(data.pistolBob, 1));
            _cameraShake.SetBobProfile(2, SanitizeBobProfile(data.shotgunBob, 2));
            _cameraShake.SetBobProfile(3, SanitizeBobProfile(data.rifleBob, 3));

            float fov = data.baseFOV > 0.01f ? Mathf.Clamp(data.baseFOV, 45f, 105f) : 75f;
            _cameraShake.SetBaseFOV(fov);
            _cameraShake.sprintFOVOffset = Mathf.Clamp(data.sprintFOVOffset, 0f, 20f);
            _cameraShake.fovTransitionSpeed = data.fovTransitionSpeed > 0.01f ? Mathf.Clamp(data.fovTransitionSpeed, 2f, 25f) : 10f;
        }
        else if (_fpsCamera != null)
        {
            float fov = data.baseFOV > 0.01f ? Mathf.Clamp(data.baseFOV, 45f, 105f) : 75f;
            _fpsCamera.SetFieldOfView(fov);
        }

        if (_moveController != null)
        {
            _moveController.charspeed = data.charspeed > 0.01f ? Mathf.Clamp(data.charspeed, 3f, 25f) : 10f;
            _moveController.sprintMultiplier = data.sprintMultiplier > 0.01f ? Mathf.Clamp(data.sprintMultiplier, 1.1f, 3.5f) : 2f;
            _moveController.JumpVelocity = data.jumpVelocity > 0.01f ? Mathf.Clamp(data.jumpVelocity, 4f, 24f) : 12f;
        }

        if (_player != null)
        {
            _player.Sprint_Recovery_Cooldown = Mathf.Clamp(data.sprintRecoveryCooldown, 0f, 1.5f);
            _player.SetInfiniteHealth(data.infiniteHealth);
        }

        if (_fpsCamera != null)
        {
            _fpsCamera.fareHassasiyeti = data.mouseSensitivity > 0.01f ? Mathf.Clamp(data.mouseSensitivity, 15f, 300f) : 126f;
            _fpsCamera.fareYumusatma = false;
            _fpsCamera.yumusatmaHizi = data.mouseSmoothSpeed > 0.01f ? Mathf.Clamp(data.mouseSmoothSpeed, 5f, 35f) : 24f;
            _fpsCamera.fareTersY = data.invertY;
            _fpsCamera.slowMoLookCompensation = Mathf.Clamp01(data.slowMoLookCompensation);
        }

        if (_slideController != null)
        {
            _slideController.crouchSpeedMultiplier = data.crouchSpeedMultiplier > 0.01f ? Mathf.Clamp(data.crouchSpeedMultiplier, 0.25f, 0.90f) : 0.55f;
            _slideController.holdToSlide = data.holdToSlide;

            float slideInit = data.slideInitialSpeed > 0.01f ? Mathf.Clamp(data.slideInitialSpeed, 10f, 40f) : 23f;
            float slideMax = data.slideMaxSpeed > 0.01f ? Mathf.Clamp(data.slideMaxSpeed, 12f, 45f) : 27f;
            slideMax = Mathf.Max(slideInit, slideMax);
            _slideController.slideInitialSpeed = slideInit;
            _slideController.slideMaxSpeed = slideMax;

            _slideController.slideDuration = data.slideDuration > 0.01f ? Mathf.Clamp(data.slideDuration, 0.25f, 2.0f) : 0.78f;
            _slideController.slideCooldown = Mathf.Clamp(data.slideCooldown, 0f, 1.5f);
            _slideController.slideCameraRollAngle = Mathf.Clamp(data.slideRollAngle, 0f, 18f);
            _slideController.slideFOVBoost = Mathf.Clamp(data.slideFOVBoost, 0f, 20f);
            _slideController.slideJumpHorizontalBoost = data.slideJumpBoost > 0.01f ? Mathf.Clamp(data.slideJumpBoost, 0.8f, 1.6f) : 1.12f;
            _slideController.slideJumpUpVelocity = data.slideJumpUpVel > 0.01f ? Mathf.Clamp(data.slideJumpUpVel, 4f, 24f) : 12f;
        }

        if (data.version >= 2 && _wallRunController != null)
        {
            _wallRunController.enableWallRun = data.enableWallRun;
            _wallRunController.showParkourHud = data.wallRunShowHud;

            float wallMin = data.wallRunMinSpeed > 0.01f ? Mathf.Clamp(data.wallRunMinSpeed, 10f, 30f) : 16.5f;
            float wallMax = data.wallRunMaxSpeed > 0.01f ? Mathf.Clamp(data.wallRunMaxSpeed, 12f, 35f) : 24f;
            wallMax = Mathf.Max(wallMin, wallMax);
            _wallRunController.wallRunMinSpeed = wallMin;
            _wallRunController.wallRunMaxSpeed = wallMax;

            _wallRunController.wallRunMaxDuration = data.wallRunMaxDuration > 0.01f ? Mathf.Clamp(data.wallRunMaxDuration, 0.5f, 4.5f) : 1.85f;
            _wallRunController.wallRunGravity = Mathf.Clamp(data.wallRunGravity, 0f, 12f);
            _wallRunController.wallRunCameraRoll = Mathf.Clamp(data.wallRunCameraRoll, 0f, 25f);
            _wallRunController.wallRunFOVBoost = Mathf.Clamp(data.wallRunFOVBoost, 0f, 18f);
            _wallRunController.wallJumpUpVelocity = data.wallJumpUpVelocity > 0.01f ? Mathf.Clamp(data.wallJumpUpVelocity, 6f, 24f) : 12.5f;
            _wallRunController.wallJumpSideForce = data.wallJumpSideForce > 0.01f ? Mathf.Clamp(data.wallJumpSideForce, 4f, 24f) : 11.5f;
            _wallRunController.airJumpUpVelocity = data.airJumpUpVelocity > 0.01f ? Mathf.Clamp(data.airJumpUpVelocity, 6f, 24f) : 11.5f;
            _wallRunController.extraJumpsAfterWallRun = Mathf.Clamp(data.extraJumpsAfterWallRun, 0, 3);
            _wallRunController.baseAirJumps = Mathf.Clamp(data.baseAirJumps, 0, 2);
        }

        if (_slowMoController != null)
        {
            _slowMoController.toggleMode = data.slowMoToggleMode;
            _slowMoController.infiniteEnergy = data.slowMoInfiniteEnergy;
            _slowMoController.showHudBar = data.slowMoShowHud;
            _slowMoController.slowTimeScale = data.slowTimeScale > 0.01f ? Mathf.Clamp(data.slowTimeScale, 0.05f, 0.85f) : 0.25f;
            _slowMoController.drainPerSecond = data.slowMoDrainPerSec > 0.01f ? Mathf.Clamp(data.slowMoDrainPerSec, 5f, 80f) : 26f;
            _slowMoController.regenPerSecond = data.slowMoRegenPerSec > 0.01f ? Mathf.Clamp(data.slowMoRegenPerSec, 5f, 60f) : 16f;
            _slowMoController.slowMoFOVOffset = Mathf.Clamp(data.slowMoFOVOffset, -15f, 5f);
        }

        if (data.version >= 3 && _kickController != null)
        {
            _kickController.enableKick = data.enableKick;
            _kickController.showPrototypeLegVisual = data.showKickLegVisual;
            _kickController.kickCooldown = data.kickCooldown > 0.01f ? Mathf.Clamp(data.kickCooldown, 0.25f, 1.5f) : 0.55f;
            _kickController.kickRange = data.kickRange > 0.01f ? Mathf.Clamp(data.kickRange, 1.5f, 4.5f) : 2.85f;
            _kickController.enemyDamage = data.kickDamage > 0.01f ? Mathf.Clamp(data.kickDamage, 10f, 150f) : 55f;
            _kickController.enemyKnockbackForce = data.kickKnockback > 0.01f ? Mathf.Clamp(data.kickKnockback, 4f, 28f) : 13.5f;
            _kickController.propLaunchForce = data.propLaunchForce > 0.01f ? Mathf.Clamp(data.propLaunchForce, 5f, 55f) : 24f;
            _kickController.cameraPunchStrength = Mathf.Clamp(data.kickCameraPunch, 0f, 2.5f);
            _kickController.weaponDipStrength = Mathf.Clamp(data.kickWeaponDip, 0f, 2.0f);
        }
    }

    private static CameraHeadBobProfile SanitizeBobProfile(CameraHeadBobProfile incoming, int gunId)
    {
        if (incoming == null || incoming.IsUninitializedZero())
        {
            return CameraHeadBobProfile.CreateIdealForGun(gunId);
        }

        CameraHeadBobProfile fallback = CameraHeadBobProfile.CreateIdealForGun(gunId);
        CameraHeadBobProfile p = incoming.Clone();

        if (string.IsNullOrEmpty(p.weaponName)) p.weaponName = fallback.weaponName;
        p.overallMultiplier = Mathf.Clamp(p.overallMultiplier, 0f, 2.5f);
        p.bobDamping = p.bobDamping > 0.01f ? Mathf.Clamp(p.bobDamping, 3f, 25f) : fallback.bobDamping;
        p.strafeRoll = Mathf.Clamp(p.strafeRoll, 0f, 6f);
        p.walkFrequency = p.walkFrequency > 0.01f ? Mathf.Clamp(p.walkFrequency, 3f, 20f) : fallback.walkFrequency;
        p.walkPosX = Mathf.Clamp(p.walkPosX, 0f, 0.12f);
        p.walkPosY = Mathf.Clamp(p.walkPosY, 0f, 0.12f);
        p.walkRoll = Mathf.Clamp(p.walkRoll, 0f, 6f);
        p.walkPitch = Mathf.Clamp(p.walkPitch, 0f, 4f);
        p.sprintFrequency = p.sprintFrequency > 0.01f ? Mathf.Clamp(p.sprintFrequency, 5f, 26f) : fallback.sprintFrequency;
        p.sprintPosX = Mathf.Clamp(p.sprintPosX, 0f, 0.18f);
        p.sprintPosY = Mathf.Clamp(p.sprintPosY, 0f, 0.18f);
        p.sprintRoll = Mathf.Clamp(p.sprintRoll, 0f, 10f);
        p.sprintPitch = Mathf.Clamp(p.sprintPitch, 0f, 6f);
        p.sprintYaw = Mathf.Clamp(p.sprintYaw, 0f, 4f);
        return p;
    }

    public void SaveSettings()
    {
        string swayJson = ExportToJson();
        string charJson = ExportCharacterAndBobToJson();

        PlayerPrefs.SetString(PrefsKey, swayJson);
        PlayerPrefs.SetString(CharPrefsKey, charJson);
        PlayerPrefs.Save();

#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(EditorPendingSaveKey, swayJson);
        UnityEditor.SessionState.SetString(CharEditorPendingSaveKey, charJson);
#endif
        _crosshairSystem?.SaveSettings();
        _saveFeedbackMessage = "✓ Tum Sway, Bob, Karakter & Crosshair ayarlari kaydedildi!";
        _saveFeedbackTimer = 2.5f;
    }

    public void ResetAllToIdeal()
    {
        ResetSwayTabToIdeal();
    }

    public void ResetSwayTabToIdeal()
    {
        enableSway = true;
        invertLookSway = false;
        tabancaProfili = WeaponSwayProfile.CreateIdealPistol();
        pompaliProfili = WeaponSwayProfile.CreateIdealShotgun();
        tufekProfili = WeaponSwayProfile.CreateIdealRifle();

        string json = ExportToJson();
        PlayerPrefs.SetString(PrefsKey, json);
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(EditorPendingSaveKey, json);
#endif
        _saveFeedbackMessage = "✓ Silah Sway ayarlari varsayilana donduruldu!";
        _saveFeedbackTimer = 2.5f;
    }

    public void ResetCameraBobTabToIdeal()
    {
        CacheReferences();
        if (_cameraShake != null)
        {
            _cameraShake.enableHeadBob = true;
            _cameraShake.enableDynamicFOV = true;
            _cameraShake.enableReloadCameraShake = true;
            _cameraShake.reloadShakeIntensity = 1.0f;
            _cameraShake.ResetBobProfilesToIdeal();
        }

        string charJson = ExportCharacterAndBobToJson();
        PlayerPrefs.SetString(CharPrefsKey, charJson);
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(CharEditorPendingSaveKey, charJson);
#endif
        _saveFeedbackMessage = "✓ Kamera Bob ayarlari varsayilana donduruldu!";
        _saveFeedbackTimer = 2.5f;
    }

    public void ResetCharacterTabToDefaults()
    {
        CacheReferences();

        if (_moveController != null)
        {
            _moveController.charspeed = 10f;
            _moveController.sprintMultiplier = 2f;
            _moveController.JumpVelocity = 12f;
        }
        if (_player != null)
        {
            _player.Sprint_Recovery_Cooldown = 0.35f;
        }
        if (_fpsCamera != null)
        {
            _fpsCamera.fareHassasiyeti = 126f;
            _fpsCamera.fareYumusatma = false;
            _fpsCamera.yumusatmaHizi = 24f;
            _fpsCamera.fareTersY = false;
            _fpsCamera.slowMoLookCompensation = 0.85f;
            _fpsCamera.SetFieldOfView(75f);
        }
        if (_cameraShake != null)
        {
            _cameraShake.SetBaseFOV(75f);
            _cameraShake.sprintFOVOffset = 6f;
            _cameraShake.fovTransitionSpeed = 10f;
        }
        if (_slideController != null)
        {
            _slideController.crouchSpeedMultiplier = 0.55f;
            _slideController.holdToSlide = false;
            _slideController.slideInitialSpeed = 23f;
            _slideController.slideMaxSpeed = 27f;
            _slideController.slideDuration = 0.78f;
            _slideController.slideCooldown = 0.40f;
            _slideController.slideCameraRollAngle = 7f;
            _slideController.slideFOVBoost = 9f;
            _slideController.slideJumpHorizontalBoost = 1.12f;
            _slideController.slideJumpUpVelocity = 12f;
        }
        if (_wallRunController != null)
        {
            _wallRunController.enableWallRun = true;
            _wallRunController.showParkourHud = true;
            _wallRunController.wallRunMinSpeed = 16.5f;
            _wallRunController.wallRunMaxSpeed = 24f;
            _wallRunController.wallRunMaxDuration = 1.85f;
            _wallRunController.wallRunGravity = 3.2f;
            _wallRunController.wallRunCameraRoll = 14f;
            _wallRunController.wallRunFOVBoost = 7.5f;
            _wallRunController.wallJumpUpVelocity = 12.5f;
            _wallRunController.wallJumpSideForce = 11.5f;
            _wallRunController.airJumpUpVelocity = 11.5f;
            _wallRunController.extraJumpsAfterWallRun = 1;
            _wallRunController.baseAirJumps = 0;
        }
        if (_slowMoController != null)
        {
            _slowMoController.toggleMode = true;
            _slowMoController.infiniteEnergy = false;
            _slowMoController.showHudBar = true;
            _slowMoController.slowTimeScale = 0.25f;
            _slowMoController.drainPerSecond = 26f;
            _slowMoController.regenPerSecond = 16f;
            _slowMoController.slowMoFOVOffset = -4.5f;
        }
        if (_kickController != null)
        {
            _kickController.enableKick = true;
            _kickController.showPrototypeLegVisual = true;
            _kickController.kickCooldown = 0.55f;
            _kickController.kickRange = 2.85f;
            _kickController.enemyDamage = 55f;
            _kickController.enemyKnockbackForce = 13.5f;
            _kickController.propLaunchForce = 24f;
            _kickController.cameraPunchStrength = 1.0f;
            _kickController.weaponDipStrength = 1.0f;
        }

        string charJson = ExportCharacterAndBobToJson();
        PlayerPrefs.SetString(CharPrefsKey, charJson);
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(CharEditorPendingSaveKey, charJson);
#endif
        _saveFeedbackMessage = "✓ Karakter ayarlari varsayilana donduruldu!";
        _saveFeedbackTimer = 2.5f;
    }

    public void ResetCrosshairTabToDefaults()
    {
        CacheReferences();
        _crosshairSystem?.ResetAllToCoDModern();
        _saveFeedbackMessage = "✓ Crosshair ayarlari CoD Modern varsayilanina donduruldu!";
        _saveFeedbackTimer = 2.5f;
    }

    // =========================================================================
    // CANLI OYUN ICI KONTROL PANELI (F9 ARAYUZU)
    // =========================================================================

    private void ApplyPendingUiChangesBeforeLayout()
    {
        if (_pendingCategoryTab >= 0)
        {
            _selectedCategoryTab = _pendingCategoryTab;
            _pendingCategoryTab = -1;
        }
        if (_pendingTabGunId >= 1)
        {
            _selectedTabGunId = _pendingTabGunId;
            _pendingTabGunId = -1;
        }
        if (_resetScrollOnLayout)
        {
            _scrollPos = Vector2.zero;
            _resetScrollOnLayout = false;
        }
    }

    void OnGUI()
    {
        if (!_showMenu || !enableInGameMenu) return;

        if (Event.current.type == EventType.Layout)
        {
            ApplyPendingUiChangesBeforeLayout();
        }

        float maxH = Mathf.Max(360f, Screen.height - 40f);
        float maxW = Mathf.Max(380f, Screen.width - 40f);
        _windowRect.width = Mathf.Min(510f, maxW);
        _windowRect.height = Mathf.Min(650f, maxH);
        _windowRect.x = Mathf.Clamp(_windowRect.x, 10f, Mathf.Max(10f, Screen.width - _windowRect.width - 10f));
        _windowRect.y = Mathf.Clamp(_windowRect.y, 10f, Mathf.Max(10f, Screen.height - _windowRect.height - 10f));

        Color prevBg = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.11f, 0.13f, 0.18f, 0.96f);
        _windowRect = GUI.Window(998, _windowRect, DrawSwayWindow, "🎮 KARAKTER, KAMERA & SWAY MERKEZI [F9]");
        GUI.backgroundColor = prevBg;
    }

    private void DrawSwayWindow(int windowID)
    {
        GUILayout.Space(4);

        // Ust kategori sekmeleri
        GUILayout.BeginHorizontal();
        DrawCategoryTabButton(0, "🎯 Sway");
        DrawCategoryTabButton(1, "🎥 Kamera Bob");
        DrawCategoryTabButton(2, "🏃 Karakter");
        DrawCategoryTabButton(3, "✚ Crosshair");
        GUILayout.EndHorizontal();

        GUILayout.Space(6);

        if (_selectedCategoryTab == 0)
        {
            DrawSwayTab();
        }
        else if (_selectedCategoryTab == 1)
        {
            DrawCameraBobTab();
        }
        else if (_selectedCategoryTab == 2)
        {
            DrawCharacterTab();
        }
        else
        {
            DrawCrosshairTab();
        }

        if (_saveFeedbackTimer > 0f && !string.IsNullOrEmpty(_saveFeedbackMessage))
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
        if (GUILayout.Button("🔄 SEKMEYI SIFIRLA"))
        {
            if (_selectedCategoryTab == 0) ResetSwayTabToIdeal();
            else if (_selectedCategoryTab == 1) ResetCameraBobTabToIdeal();
            else if (_selectedCategoryTab == 2) ResetCharacterTabToDefaults();
            else ResetCrosshairTabToDefaults();
        }

        GUI.color = Color.white;
        if (GUILayout.Button("KAPAT [F9]"))
        {
            SetMenuVisible(false);
        }
        GUILayout.EndHorizontal();

        GUI.DragWindow(new Rect(0, 0, 10000, 24));
    }

    private void DrawCategoryTabButton(int tabIndex, string label)
    {
        bool selected = _selectedCategoryTab == tabIndex;
        GUI.color = selected ? new Color(0.35f, 0.85f, 1f) : new Color(0.85f, 0.88f, 0.94f);
        if (GUILayout.Button(selected ? $"<b>[{label}]</b>" : label, GUILayout.Height(26)))
        {
            if (_selectedCategoryTab != tabIndex)
            {
                _pendingCategoryTab = tabIndex;
                _resetScrollOnLayout = true;
            }
        }
        GUI.color = Color.white;
    }

    private void DrawSwayTab()
    {
        GUILayout.BeginHorizontal();
        enableSway = GUILayout.Toggle(enableSway, " Sallanma Aktif");
        invertLookSway = GUILayout.Toggle(invertLookSway, " Ters Yon (Lead)");
        GUILayout.EndHorizontal();

        GUILayout.Space(6);

        GUILayout.BeginHorizontal();
        DrawTabButton(1, "1: Tabanca");
        DrawTabButton(2, "2: Pompali");
        DrawTabButton(3, "3: Tufek");
        GUILayout.EndHorizontal();

        DrawSwitchHeldWeaponHint();

        GUILayout.Space(4);
        DrawPresetButtons(_selectedTabGunId);
        GUILayout.Space(6);

        WeaponSwayProfile activeProfile = GetProfile(_selectedTabGunId);
        if (activeProfile != null)
        {
            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

            GUILayout.Label($"<b>--- {activeProfile.weaponName.ToUpperInvariant()} PROFILI ---</b>");
            DrawSlider("Genel Siddet", ref activeProfile.overallIntensity, 0f, 2.5f, "F2", "x");

            GUILayout.Space(6);
            GUILayout.Label("<b>Kamera Donus Savrulmasi</b>");
            DrawSlider("Yatay Kayma (Pos X)", ref activeProfile.lookPosX, 0f, 0.10f, "F3");
            DrawSlider("Dikey Kayma (Pos Y)", ref activeProfile.lookPosY, 0f, 0.10f, "F3");
            DrawSlider("Namlu Yatay (Yaw)", ref activeProfile.lookRotYaw, 0f, 16f, "F1", "°");
            DrawSlider("Namlu Dikey (Pitch)", ref activeProfile.lookRotPitch, 0f, 14f, "F1", "°");
            DrawSlider("Bilek Yatisi (Roll)", ref activeProfile.lookRotRoll, 0f, 16f, "F1", "°");

            GUILayout.Space(6);
            GUILayout.Label("<b>Bodycam Serbest Namlu & Yay Fizigi</b>");
            DrawSlider("Bodycam Serbest Kayma", ref activeProfile.bodycamDriftAmount, 0f, 2.0f, "F2");
            DrawSlider("Bodycam Toparlanma", ref activeProfile.bodycamRecenterSpeed, 1f, 15f, "F1");
            DrawSlider("Yay Sertligi / Hiz", ref activeProfile.springFrequency, 4f, 28f, "F1");
            DrawSlider("Yay Sonumleme", ref activeProfile.springDamping, 0.35f, 1.35f, "F2");

            GUILayout.Space(6);
            GUILayout.Label("<b>Hareket, Ziplama ve Nefes</b>");
            DrawSlider("A/D Yana Yatis (Roll)", ref activeProfile.strafeTiltRoll, 0f, 10f, "F1", "°");
            DrawSlider("A/D Kayma (Pos X)", ref activeProfile.strafePosX, 0f, 0.05f, "F3");
            DrawSlider("Ziplama / Inme Agirligi", ref activeProfile.jumpSwayAmount, 0f, 2.5f, "F2");

            float prevBreathRot = activeProfile.breathRotAmount;
            DrawSlider("Nefes Salinimi", ref activeProfile.breathRotAmount, 0f, 2.5f, "F2", "°");
            if (!Mathf.Approximately(prevBreathRot, activeProfile.breathRotAmount))
            {
                activeProfile.breathPosAmount = activeProfile.breathRotAmount * 0.0058f;
            }

            DrawSlider("Yuruyus Prosedurel Bob", ref activeProfile.walkBobAmount, 0f, 2.0f, "F2");

            GUILayout.EndScrollView();
        }
    }

    private void DrawCameraBobTab()
    {
        CacheReferences();
        if (_cameraShake == null)
        {
            GUILayout.Label("CameraShake bileseni bulunamadi.");
            return;
        }

        GUILayout.BeginHorizontal();
        _cameraShake.enableHeadBob = GUILayout.Toggle(_cameraShake.enableHeadBob, " Kamera Sallantisi Aktif");
        bool prevDynFov = _cameraShake.enableDynamicFOV;
        _cameraShake.enableDynamicFOV = GUILayout.Toggle(_cameraShake.enableDynamicFOV, " Dinamik FOV");
        if (prevDynFov && !_cameraShake.enableDynamicFOV)
        {
            _cameraShake.SetBaseFOV(_cameraShake.baseFOV);
        }
        GUILayout.EndHorizontal();

        _cameraShake.enableReloadCameraShake = GUILayout.Toggle(_cameraShake.enableReloadCameraShake, " Reload Kamera Titresimi (CoD)");
        bool prevGuiEnabled = GUI.enabled;
        GUI.enabled = _cameraShake.enableReloadCameraShake;
        GUILayout.BeginHorizontal();
        GUILayout.Label($"Reload Titresim Siddeti: {_cameraShake.reloadShakeIntensity:F2}x", GUILayout.Width(195));
        _cameraShake.reloadShakeIntensity = GUILayout.HorizontalSlider(_cameraShake.reloadShakeIntensity, 0f, 2.5f);
        GUILayout.EndHorizontal();
        GUI.enabled = prevGuiEnabled;

        GUILayout.Space(6);

        GUILayout.BeginHorizontal();
        DrawTabButton(1, "1: Tabanca");
        DrawTabButton(2, "2: Pompali");
        DrawTabButton(3, "3: Tufek");
        GUILayout.EndHorizontal();

        DrawSwitchHeldWeaponHint();

        GUILayout.Space(4);
        DrawBobPresetButtons(_selectedTabGunId);
        GUILayout.Space(6);

        CameraHeadBobProfile bobProfile = _cameraShake.GetBobProfile(_selectedTabGunId);
        if (bobProfile != null)
        {
            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

            GUILayout.Label($"<b>--- {bobProfile.weaponName.ToUpperInvariant()} KAMERA BOB ---</b>");
            DrawSlider("Genel Siddet", ref bobProfile.overallMultiplier, 0f, 2.5f, "F2", "x");
            DrawSlider("Yumusatma (Damping)", ref bobProfile.bobDamping, 3f, 25f, "F1");
            DrawSlider("A/D Kamera Yatisi (Roll)", ref bobProfile.strafeRoll, 0f, 6f, "F2", "°");

            GUILayout.Space(6);
            GUILayout.Label("<b>Yuruyus (Walk)</b>");
            DrawSlider("Adim Hizi (Frekans)", ref bobProfile.walkFrequency, 3f, 20f, "F1");
            DrawSlider("Yatay Salinim (Pos X)", ref bobProfile.walkPosX, 0f, 0.12f, "F3", " m");
            DrawSlider("Dikey Cokus (Pos Y)", ref bobProfile.walkPosY, 0f, 0.12f, "F3", " m");
            DrawSlider("Yana Yatis (Roll)", ref bobProfile.walkRoll, 0f, 6f, "F2", "°");
            DrawSlider("Bas Sallama (Pitch)", ref bobProfile.walkPitch, 0f, 4f, "F2", "°");

            GUILayout.Space(6);
            GUILayout.Label("<b>Kosu (Sprint)</b>");
            DrawSlider("Kosu Hizi (Frekans)", ref bobProfile.sprintFrequency, 5f, 26f, "F1");
            DrawSlider("Yatay Salinim (Pos X)", ref bobProfile.sprintPosX, 0f, 0.18f, "F3", " m");
            DrawSlider("Dikey Cokus (Pos Y)", ref bobProfile.sprintPosY, 0f, 0.18f, "F3", " m");
            DrawSlider("Yana Yatis (Roll)", ref bobProfile.sprintRoll, 0f, 10f, "F2", "°");
            DrawSlider("Bas Sallama (Pitch)", ref bobProfile.sprintPitch, 0f, 6f, "F2", "°");
            DrawSlider("Omuz Sapmasi (Yaw)", ref bobProfile.sprintYaw, 0f, 4f, "F2", "°");

            GUILayout.EndScrollView();
        }
    }

    private void DrawCharacterTab()
    {
        CacheReferences();

        _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

        if (_player != null)
        {
            GUILayout.Label("<b>--- CAN & TEST KORUMASI ---</b>");
            GUILayout.BeginHorizontal();
            bool prevGod = _player.infiniteHealth;
            GUI.color = prevGod ? new Color(0.45f, 1f, 0.55f) : Color.white;
            bool nextGod = GUILayout.Toggle(prevGod, " 🛡️ Sonsuz Can (Olumsuzluk / God Mode)", GUILayout.Width(270));
            GUI.color = Color.white;
            if (nextGod != prevGod)
            {
                _player.SetInfiniteHealth(nextGod);
            }
            if (GUILayout.Button("❤️ Cani Full'e", GUILayout.Width(105), GUILayout.Height(22)))
            {
                _player.Heal(9999f);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
        }

        GUILayout.Label("<b>--- HAREKET & ZIPLAMA ---</b>");
        if (_moveController != null)
        {
            DrawSlider("Yurume Hizi", ref _moveController.charspeed, 3f, 25f, "F1", " m/s");
            DrawSlider("Kosu Carpani", ref _moveController.sprintMultiplier, 1.1f, 3.5f, "F2", "x");
            DrawSlider("Ziplama Gucu", ref _moveController.JumpVelocity, 4f, 24f, "F1", " m/s");
        }
        if (_slideController != null)
        {
            DrawSlider("Cokme Hiz Carpani", ref _slideController.crouchSpeedMultiplier, 0.25f, 0.90f, "F2", "x");
        }
        if (_player != null)
        {
            DrawSlider("Ates Sonrasi Kosu Gecikmesi", ref _player.Sprint_Recovery_Cooldown, 0f, 1.5f, "F2", " sn");
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>--- KAMERA & FARE ---</b>");
        if (_fpsCamera != null)
        {
            DrawSlider("Fare Hassasiyeti", ref _fpsCamera.fareHassasiyeti, 15f, 300f, "F0");
            _fpsCamera.fareTersY = GUILayout.Toggle(_fpsCamera.fareTersY, " Ters Y (Invert)");
            GUI.color = new Color(0.65f, 0.95f, 0.72f);
            GUILayout.Label("Ham 1:1 Fare Girisi Aktif (Yumusatma / Ivme Kapali)");
            GUI.color = Color.white;
            DrawSlider("Slow-Mo Fare Telafisi", ref _fpsCamera.slowMoLookCompensation, 0f, 1f, "F2");
        }

        if (_cameraShake != null || _fpsCamera != null)
        {
            float fovVal = _cameraShake != null ? _cameraShake.baseFOV : _fpsCamera.fieldOfView;
            float prevFov = fovVal;
            DrawSlider("Temel FOV", ref fovVal, 45f, 105f, "F0", "°");
            if (!Mathf.Approximately(prevFov, fovVal))
            {
                if (_cameraShake != null) _cameraShake.SetBaseFOV(fovVal);
                else _fpsCamera.SetFieldOfView(fovVal);
            }
        }

        if (_cameraShake != null)
        {
            DrawSlider("Kosu FOV Genislemesi", ref _cameraShake.sprintFOVOffset, 0f, 20f, "F1", "°");
            DrawSlider("FOV Gecis Hizi", ref _cameraShake.fovTransitionSpeed, 2f, 25f, "F1");
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>--- KAYMA (SLIDE) ---</b>");
        if (_slideController != null)
        {
            _slideController.holdToSlide = GUILayout.Toggle(_slideController.holdToSlide, " Basili Tutarak Kay (Hold)");

            DrawSlider("Baslangic Hizi", ref _slideController.slideInitialSpeed, 10f, 40f, "F1", " m/s");
            if (_slideController.slideInitialSpeed > _slideController.slideMaxSpeed)
            {
                _slideController.slideMaxSpeed = _slideController.slideInitialSpeed;
            }

            DrawSlider("Maksimum Hiz", ref _slideController.slideMaxSpeed, 12f, 45f, "F1", " m/s");
            if (_slideController.slideMaxSpeed < _slideController.slideInitialSpeed)
            {
                _slideController.slideInitialSpeed = _slideController.slideMaxSpeed;
            }

            DrawSlider("Kayma Suresi", ref _slideController.slideDuration, 0.25f, 2.0f, "F2", " sn");
            DrawSlider("Bekleme (Cooldown)", ref _slideController.slideCooldown, 0f, 1.5f, "F2", " sn");
            DrawSlider("Kayma Roll Acisi", ref _slideController.slideCameraRollAngle, 0f, 18f, "F1", "°");
            DrawSlider("Kayma FOV Artisi", ref _slideController.slideFOVBoost, 0f, 20f, "F1", "°");
            DrawSlider("Slide-Jump Hiz Carpani", ref _slideController.slideJumpHorizontalBoost, 0.80f, 1.60f, "F2", "x");
            DrawSlider("Slide-Jump Ziplama", ref _slideController.slideJumpUpVelocity, 4f, 24f, "F1", " m/s");
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>--- DUVAR KOSUSU (WALL-RUN) ---</b>");
        if (_wallRunController != null)
        {
            GUILayout.BeginHorizontal();
            _wallRunController.enableWallRun = GUILayout.Toggle(_wallRunController.enableWallRun, " Duvar Kosusu Aktif");
            _wallRunController.showParkourHud = GUILayout.Toggle(_wallRunController.showParkourHud, " Parkur HUD");
            GUILayout.EndHorizontal();

            DrawSlider("Min Akis Hizi", ref _wallRunController.wallRunMinSpeed, 10f, 30f, "F1", " m/s");
            if (_wallRunController.wallRunMinSpeed > _wallRunController.wallRunMaxSpeed)
            {
                _wallRunController.wallRunMaxSpeed = _wallRunController.wallRunMinSpeed;
            }

            DrawSlider("Max Akis Hizi", ref _wallRunController.wallRunMaxSpeed, 12f, 35f, "F1", " m/s");
            if (_wallRunController.wallRunMaxSpeed < _wallRunController.wallRunMinSpeed)
            {
                _wallRunController.wallRunMinSpeed = _wallRunController.wallRunMaxSpeed;
            }

            DrawSlider("Max Sure", ref _wallRunController.wallRunMaxDuration, 0.5f, 4.5f, "F2", " sn");
            DrawSlider("Yercekimi", ref _wallRunController.wallRunGravity, 0f, 12f, "F2");
            DrawSlider("Kamera Roll", ref _wallRunController.wallRunCameraRoll, 0f, 25f, "F1", "°");
            DrawSlider("FOV Artisi", ref _wallRunController.wallRunFOVBoost, 0f, 18f, "F1", "°");
            DrawSlider("Wall-Jump Yukari", ref _wallRunController.wallJumpUpVelocity, 6f, 24f, "F1", " m/s");
            DrawSlider("Wall-Jump Yana", ref _wallRunController.wallJumpSideForce, 4f, 24f, "F1", " m/s");
            DrawSlider("Hava Ziplama Gucu", ref _wallRunController.airJumpUpVelocity, 6f, 24f, "F1", " m/s");

            float extraJumpsFloat = _wallRunController.extraJumpsAfterWallRun;
            DrawSlider("Duvar Sonrasi Ek Ziplama", ref extraJumpsFloat, 0f, 3f, "F0");
            _wallRunController.extraJumpsAfterWallRun = Mathf.RoundToInt(extraJumpsFloat);

            float baseAirJumpsFloat = _wallRunController.baseAirJumps;
            DrawSlider("Taban Hava Ziplamasi", ref baseAirJumpsFloat, 0f, 2f, "F0");
            _wallRunController.baseAirJumps = Mathf.RoundToInt(baseAirJumpsFloat);
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>--- ZAMAN YAVASLATMA (SLOW-MO) ---</b>");
        if (_slowMoController != null)
        {
            GUILayout.BeginHorizontal();
            _slowMoController.toggleMode = GUILayout.Toggle(_slowMoController.toggleMode, " Ac-Kapa");
            _slowMoController.infiniteEnergy = GUILayout.Toggle(_slowMoController.infiniteEnergy, " Sinirsiz Enerji");
            _slowMoController.showHudBar = GUILayout.Toggle(_slowMoController.showHudBar, " HUD Bar");
            GUILayout.EndHorizontal();

            DrawSlider("Yavas Zaman Orani", ref _slowMoController.slowTimeScale, 0.05f, 0.85f, "F2", "x");
            DrawSlider("Enerji Harcama (/sn)", ref _slowMoController.drainPerSecond, 5f, 80f, "F1");
            DrawSlider("Enerji Yenilenme (/sn)", ref _slowMoController.regenPerSecond, 5f, 60f, "F1");
            DrawSlider("Slow-Mo FOV Zoom", ref _slowMoController.slowMoFOVOffset, -15f, 5f, "F1", "°");
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>--- TEKME (KICK [F / V]) ---</b>");
        if (_kickController != null)
        {
            GUILayout.BeginHorizontal();
            _kickController.enableKick = GUILayout.Toggle(_kickController.enableKick, " Tekme Aktif");
            _kickController.showPrototypeLegVisual = GUILayout.Toggle(_kickController.showPrototypeLegVisual, " Prototip Bacak");
            GUILayout.EndHorizontal();

            DrawSlider("Bekleme (Cooldown)", ref _kickController.kickCooldown, 0.25f, 1.5f, "F2", " sn");
            DrawSlider("Tekme Menzili", ref _kickController.kickRange, 1.5f, 4.5f, "F2", " m");
            DrawSlider("Dusman Hasari", ref _kickController.enemyDamage, 10f, 150f, "F0");
            DrawSlider("Savurma Gucu", ref _kickController.enemyKnockbackForce, 4f, 28f, "F1");
            DrawSlider("Obje Firlatma", ref _kickController.propLaunchForce, 5f, 55f, "F1");
            DrawSlider("Kamera Darbesi", ref _kickController.cameraPunchStrength, 0f, 2.5f, "F2", "x");
            DrawSlider("Silah Egilmesi", ref _kickController.weaponDipStrength, 0f, 2.0f, "F2", "x");
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>--- CROSSHAIR & NISANGAH ---</b>");
        GUI.color = new Color(0.45f, 0.95f, 0.75f);
        if (GUILayout.Button("✚ Crosshair & Nisangah Ayarlarina Git", GUILayout.Height(28)))
        {
            _pendingCategoryTab = 3;
            _resetScrollOnLayout = true;
        }

        GUILayout.Space(6);
        GUILayout.Label("<b>--- SILAH DUVAR KALDIRMA & ARMATUR [F5] ---</b>");
        GUI.color = new Color(0.55f, 0.90f, 1f);
        if (GUILayout.Button("🧱 [F5] Silah Duvar Kaldirma & Armatur Panelini Ac", GUILayout.Height(28)))
        {
            var depthUi = ArmatureDepthTweakUI.Instance ?? FindFirstObjectByType<ArmatureDepthTweakUI>();
            if (depthUi != null)
            {
                depthUi.OpenPanel(0);
                SetMenuVisible(false);
            }
        }
        GUI.color = Color.white;

        GUILayout.EndScrollView();
    }

    private void DrawSwitchHeldWeaponHint()
    {
        if (_player == null || _player.Right_Gun_ID == _selectedTabGunId)
            return;

        GUILayout.BeginHorizontal();
        GUI.color = new Color(1f, 0.85f, 0.45f);
        GUILayout.Label("Su an baska silah elde:");
        GUI.color = new Color(0.55f, 0.85f, 1f);
        string btnLabel = _selectedTabGunId == 2
            ? "💥 Pompaliya Gec"
            : (_selectedTabGunId == 3 ? "🔫 Tufege Gec" : "🔫 Tabancaya Gec");
        if (GUILayout.Button(btnLabel, GUILayout.Width(165)))
        {
            _player.SwitchToWeaponForTest(_selectedTabGunId);
            _lastSyncedPlayerGunId = _selectedTabGunId;
        }
        GUI.color = Color.white;
        GUILayout.EndHorizontal();
    }

    private void DrawTabButton(int gunId, string label)
    {
        bool selected = _selectedTabGunId == gunId;
        bool isHeld = _player != null && _player.Right_Gun_ID == gunId;
        string display = isHeld ? $"{label} ★" : label;
        GUI.color = selected ? new Color(0.35f, 0.78f, 1f) : Color.white;
        if (GUILayout.Button(selected ? $"[{display}]" : display))
        {
            _pendingTabGunId = gunId;
        }
        GUI.color = Color.white;
    }

    private void DrawCrosshairTab()
    {
        CacheReferences();
        if (_crosshairSystem == null)
        {
            GUILayout.Label("DynamicCrosshairSystem bileseni bulunamadi.");
            return;
        }

        GUILayout.BeginHorizontal();
        _crosshairSystem.enableCrosshair = GUILayout.Toggle(_crosshairSystem.enableCrosshair, " Crosshair");
        _crosshairSystem.enableSway = GUILayout.Toggle(_crosshairSystem.enableSway, " Sway");
        _crosshairSystem.invertSwayDirection = GUILayout.Toggle(_crosshairSystem.invertSwayDirection, " Ters Sway");
        _crosshairSystem.showOutline = GUILayout.Toggle(_crosshairSystem.showOutline, " Dis Kontur");
        GUILayout.EndHorizontal();

        GUILayout.Space(4);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Renk:", GUILayout.Width(42));
        DrawCrosshairColorBtn(0, "Beyaz");
        DrawCrosshairColorBtn(1, "Yesil");
        DrawCrosshairColorBtn(2, "Turkuaz");
        DrawCrosshairColorBtn(3, "Sari");
        DrawCrosshairColorBtn(4, "Turuncu");
        GUILayout.EndHorizontal();

        DrawSlider("Genel Opaklik", ref _crosshairSystem.globalOpacity, 0.2f, 1.0f, "F2");

        GUILayout.BeginHorizontal();
        GUILayout.Label("Reload Modu:", GUILayout.Width(86));
        DrawCrosshairReloadModeBtn(0, "Donen + Acilan");
        DrawCrosshairReloadModeBtn(1, "Nefes Alan");
        DrawCrosshairReloadModeBtn(2, "Mini Bar");
        GUILayout.EndHorizontal();

        GUILayout.Space(4);
        GUILayout.BeginHorizontal();
        GUI.color = new Color(1f, 0.72f, 0.35f);
        if (GUILayout.Button("💥 Test Atesi")) _crosshairSystem.TriggerTestFire(_selectedTabGunId);
        GUI.color = new Color(0.55f, 0.88f, 1f);
        if (GUILayout.Button("🔄 Test Reload")) _crosshairSystem.TriggerTestReload(1.6f);
        GUI.color = new Color(0.55f, 0.95f, 0.68f);
        if (GUILayout.Button("↔ Test Sway")) _crosshairSystem.TriggerTestSway(32f);
        GUI.color = Color.white;
        GUILayout.EndHorizontal();

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        DrawTabButton(1, "1: Tabanca");
        DrawTabButton(2, "2: Pompali");
        DrawTabButton(3, "3: Tufek");
        GUILayout.EndHorizontal();

        DrawSwitchHeldWeaponHint();
        GUILayout.Space(4);

        // Hazir Profiller
        GUILayout.BeginHorizontal();
        GUI.color = new Color(0.55f, 0.92f, 0.70f);
        if (GUILayout.Button("🎮 CoD Modern"))
        {
            _crosshairSystem.SetProfile(_selectedTabGunId, CrosshairWeaponProfile.CreateCoDModernForGun(_selectedTabGunId));
        }
        GUI.color = new Color(0.55f, 0.75f, 1f);
        if (GUILayout.Button("⚡ Siki Rekabetci"))
        {
            _crosshairSystem.SetProfile(_selectedTabGunId, CrosshairWeaponProfile.CreateTightCompetitiveForGun(_selectedTabGunId));
        }
        GUI.color = new Color(1f, 0.65f, 0.40f);
        if (GUILayout.Button("📹 Oynak Bodycam"))
        {
            _crosshairSystem.SetProfile(_selectedTabGunId, CrosshairWeaponProfile.CreateLooseBodycamForGun(_selectedTabGunId));
        }
        GUI.color = Color.white;
        GUILayout.EndHorizontal();

        GUILayout.Space(6);

        CrosshairWeaponProfile cp = _crosshairSystem.GetProfile(_selectedTabGunId);
        if (cp != null)
        {
            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

            GUILayout.Label($"<b>--- {cp.weaponName.ToUpperInvariant()} CROSSHAIR PROFILI ---</b>");
            cp.showCenterDot = GUILayout.Toggle(cp.showCenterDot, " Ortada Nokta (Center Dot)");
            DrawSlider("Cizgi Uzunlugu", ref cp.lineLength, 3f, 28f, "F1", " px");
            DrawSlider("Cizgi Kalinligi", ref cp.lineThickness, 1f, 5f, "F1", " px");
            DrawSlider("Temel Bosluk (Gap)", ref cp.baseGap, 2f, 36f, "F1", " px");
            bool prevEnabled = GUI.enabled;
            GUI.enabled = cp.showCenterDot;
            DrawSlider("Orta Nokta Boyutu", ref cp.centerDotSize, 1.5f, 7f, "F1", " px");
            GUI.enabled = prevEnabled;

            GUILayout.Space(6);
            GUILayout.Label("<b>Ates Acilmasi & Kapanmasi (Bloom)</b>");
            DrawSlider("Ates Sekmesi (Kick)", ref cp.fireBloomKick, 0.5f, 20f, "F1", " px");
            DrawSlider("Maksimum Acilma", ref cp.maxFireBloom, 5f, 70f, "F1", " px");
            DrawSlider("Acilma Hizi", ref cp.bloomExpandSpeed, 8f, 80f, "F1");
            DrawSlider("Kapanma Hizi", ref cp.bloomRecoverySpeed, 5f, 80f, "F1");

            GUILayout.Space(6);
            GUILayout.Label("<b>Hareket, Kosu & Parkur Tepkisi</b>");
            DrawSlider("Yurume Acilmasi", ref cp.walkBloom, 0f, 20f, "F1", " px");
            DrawSlider("Kosu (Sprint) Acilmasi", ref cp.sprintBloom, 0f, 40f, "F1", " px");
            DrawSlider("Hava Acilmasi", ref cp.airBloom, 0f, 40f, "F1", " px");
            DrawSlider("Kayma / Duvar Acilmasi", ref cp.slideBloom, 0f, 30f, "F1", " px");
            DrawSlider("Kosu Salinimi", ref cp.sprintBobAmplitude, 0f, 12f, "F1", " px");
            DrawSlider("Kosu Opakligi", ref cp.sprintAlpha, 0.15f, 1.0f, "F2");

            GUILayout.Space(6);
            GUILayout.Label("<b>Kamera Sway (Saga Cevirince Saga Oynama)</b>");
            DrawSlider("Yatay Donus Sway X", ref cp.lookSwayX, 0f, 40f, "F1", " px");
            DrawSlider("Dikey Donus Sway Y", ref cp.lookSwayY, 0f, 35f, "F1", " px");
            DrawSlider("Max Yatay Sapma", ref cp.maxSwayOffsetX, 0f, 75f, "F1", " px");
            DrawSlider("Max Dikey Sapma", ref cp.maxSwayOffsetY, 0f, 55f, "F1", " px");
            DrawSlider("Strafe (A/D) Sway", ref cp.strafeSwayX, 0f, 25f, "F1", " px");
            DrawSlider("Yay Hizi (Frekans)", ref cp.swaySpringFrequency, 4f, 30f, "F1");
            DrawSlider("Yay Yumusakligi (Damp)", ref cp.swaySpringDamping, 0.30f, 1.35f, "F2");

            GUILayout.Space(6);
            GUILayout.Label("<b>Reload Tepkisi</b>");
            DrawSlider("Reload Genisleme", ref cp.reloadGapBonus, 0f, 30f, "F1", " px");
            DrawSlider("Reload Soluklugu", ref cp.reloadLineAlpha, 0.10f, 1.0f, "F2");
            DrawSlider("Reload Donus Hizi", ref cp.reloadRotateSpeed, 0f, 540f, "F0", "°/sn");

            GUILayout.EndScrollView();
        }
    }

    private void DrawCrosshairColorBtn(int idx, string label)
    {
        bool sel = _crosshairSystem.colorPresetIndex == idx;
        GUI.color = sel ? new Color(0.35f, 0.85f, 1f) : Color.white;
        if (GUILayout.Button(sel ? $"[{label}]" : label))
        {
            _crosshairSystem.colorPresetIndex = idx;
        }
        GUI.color = Color.white;
    }

    private void DrawCrosshairReloadModeBtn(int modeIdx, string label)
    {
        bool sel = _crosshairSystem.reloadReactionMode == modeIdx;
        GUI.color = sel ? new Color(0.35f, 0.85f, 1f) : Color.white;
        if (GUILayout.Button(sel ? $"[{label}]" : label))
        {
            _crosshairSystem.reloadReactionMode = modeIdx;
        }
        GUI.color = Color.white;
    }

    private void DrawPresetButtons(int gunId)
    {
        GUILayout.BeginHorizontal();
        GUI.color = new Color(0.55f, 0.92f, 0.70f);
        if (GUILayout.Button("🎮 Ideal (Onerilen)"))
        {
            SetProfile(gunId, WeaponSwayProfile.CreateIdealForGun(gunId));
        }

        GUI.color = new Color(1f, 0.65f, 0.40f);
        if (GUILayout.Button("📹 Agir Bodycam"))
        {
            SetProfile(gunId, WeaponSwayProfile.CreateHeavyBodycamForGun(gunId));
        }

        GUI.color = new Color(0.55f, 0.75f, 1f);
        if (GUILayout.Button("⚡ Siki CoD"))
        {
            SetProfile(gunId, WeaponSwayProfile.CreateSnappyCoDForGun(gunId));
        }
        GUI.color = Color.white;
        GUILayout.EndHorizontal();
    }

    private void DrawBobPresetButtons(int gunId)
    {
        if (_cameraShake == null) return;

        GUILayout.BeginHorizontal();
        GUI.color = new Color(0.55f, 0.92f, 0.70f);
        if (GUILayout.Button("🎮 Dengeli (Onerilen)"))
        {
            _cameraShake.SetBobProfile(gunId, CameraHeadBobProfile.CreateIdealForGun(gunId));
        }

        GUI.color = new Color(1f, 0.65f, 0.40f);
        if (GUILayout.Button("📹 Bodycam"))
        {
            _cameraShake.SetBobProfile(gunId, CameraHeadBobProfile.CreateCinematicForGun(gunId));
        }

        GUI.color = new Color(0.55f, 0.75f, 1f);
        if (GUILayout.Button("⚡ Hafif Espor"))
        {
            _cameraShake.SetBobProfile(gunId, CameraHeadBobProfile.CreateSubtleForGun(gunId));
        }
        GUI.color = Color.white;
        GUILayout.EndHorizontal();
    }

    private static void DrawSlider(string label, ref float val, float min, float max, string format = "F2", string suffix = "")
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label($"{label}: {val.ToString(format)}{suffix}", GUILayout.Width(210));
        val = GUILayout.HorizontalSlider(val, min, max);
        GUILayout.EndHorizontal();
    }
}
