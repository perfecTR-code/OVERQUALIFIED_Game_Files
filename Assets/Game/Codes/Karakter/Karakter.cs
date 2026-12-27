using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Player1 : MonoBehaviour
{
    public static Player1 Instance { get; private set; }

    [Header("Fizik Ayarları")]
    public float pushForce = 500f;

    [Header("Anahtarlar ve UI")]
    public bool RedKey = false;
    public Image Health_Image;

    // SİLAH GÖRSELLERİ (ICONS)
    public GameObject Left_Pistol_Image;
    public GameObject Right_Pistol_Image;
    public GameObject Left_Rifle_Image;
    public GameObject Right_Rifle_Image;
    public GameObject Left_Shotgun_Image;
    public GameObject Right_Shotgun_Image;

    // MERMİ YAZILARI (TEXT MESH PRO)
    public TextMeshProUGUI Left_Shotgun_Current;
    public TextMeshProUGUI Left_Shotgun_Total;
    public TextMeshProUGUI Left_Rifle_Current;
    public TextMeshProUGUI Left_Rifle_Total;
    public TextMeshProUGUI Left_Pistol_Current;
    public TextMeshProUGUI Left_Pistol_Total;
    public TextMeshProUGUI Right_Shotgun_Current;
    public TextMeshProUGUI Right_Shotgun_Total;
    public TextMeshProUGUI Right_Rifle_Current;
    public TextMeshProUGUI Right_Rifle_Total;
    public TextMeshProUGUI Right_Pistol_Current;
    public TextMeshProUGUI Right_Pistol_Total;

    [Header("Sağlık Ayarları")]
    public float Current_Health = 100f;
    public float Max_Health = 100f;
    public float Enemy_Damage_Amount = 10f;
    private bool Is_Dead = false;

    [Header("Mühimmat ve Silah Ayarları")]
    public bool Dual_Weapon_Mode = false;

    // --- ÖNEMLİ: Buraya Main Camera'yı sürükle ---
    public Transform Fire_Point;

    public float Spread_Width;
    public float Spread_Height;
    public int Pellet_Count;

    // MODEL REFERANSLARI (SAĞ EL / ANA SİLAHLAR)
    public GameObject Pistol;
    public GameObject Rifle;
    public GameObject Shotgun;

    // MODEL REFERANSLARI (SOL EL / DUAL SİLAHLAR)
    // NOT: Bu objelerin içinde sadece SOL silah olmalı!
    public GameObject Dual_Pistol;
    public GameObject Dual_Rifle;
    public GameObject Dual_Shotgun;

    // SİLAH ID'LERİ (1:Pistol, 2:Shotgun, 3:Rifle)
    public int Right_Gun_ID = 1;
    public int Left_Gun_ID = 1;

    public GameObject Bullet;
    public Transform Bullet_Coordinate;
    public float Bullet_Speed = 40f;

    // CEPTEKİ TOPLAM MERMİ
    public int Total_Pistol_Ammo = 500;
    public int Total_Rifle_Ammo = 900;
    public int Total_Shotgun_Ammo = 30;

    // ŞARJÖRDEKİ MERMİLER (SOL)
    public int Left_Current_Bullet_Pistol = 20;
    public int Left_Current_Bullet_Shotgun = 6;
    public int Left_Current_Bullet_Rifle = 30;

    // ŞARJÖRDEKİ MERMİLER (SAĞ)
    public int Right_Current_Bullet_Pistol = 20;
    public int Right_Current_Bullet_Shotgun = 6;
    public int Right_Current_Bullet_Rifle = 30;

    // KAPASİTE SINIRLARI
    public int Max_Bullet_Rifle_Magazine = 30;
    public int Max_Bullet_Pistol_Magazine = 20;
    public int Max_Bullet_Shotgun_Magazine = 6;

    // COOLDOWN SÜRELERİ
    public float Fire_Cooldown_Rifle = 0.065f; // Seri AK-74 otomatik atış aralığı (~923 RPM)
    public float Fire_Cooldown_Shotgun = 1.5f;
    public float Fire_Cooldown_Pistol = 0.25f; // Kullanıcı talebi: Tabanca animasyonu yarı hıza çekildi (0.25s)

    [Header("Reload Süreleri (Saniye)")]
    [Tooltip("Tabanca (Pistol) şarjör doldurma süresi (saniye). Animasyon, şarjör hareketi ve mermi dolumu bu süreye kilitlenir.")]
    [Range(0.5f, 5.0f)]
    public float Pistol_Reload_Duration = 2.08f;
    [Tooltip("Çift silah modunda sol el 2 elli tabanca reload süresi (saniye)")]
    public float Left_TwoHand_Pistol_Reload_Duration = 1.88f;

    [Tooltip("Tüfek (Rifle / AK-74) şarjör doldurma süresi (saniye).")]
    [Range(0.5f, 5.0f)]
    public float Rifle_Reload_Duration = 1.40f;

    [Header("=== ÇİFT SİLAH (DUAL WIELD) ATEŞ & RELOAD SÜRELERİ ===")]
    public float Dual_Fire_Cooldown_Pistol = 0.15f;
    public float Dual_Fire_Cooldown_Shotgun = 1.5f;
    public float Dual_Fire_Cooldown_Rifle = 0.065f;
    public float Dual_Left_Fire_Cooldown_Pistol = 0.15f;
    public float Dual_Left_Fire_Cooldown_Shotgun = 1.5f;
    public float Dual_Left_Fire_Cooldown_Rifle = 0.065f;
    public float Dual_Reload_Duration_Pistol = 1.8f;
    public float Dual_Reload_Duration_Shotgun = 1.6f;
    public float Dual_Reload_Duration_Rifle = 1.6f;

    // ZAMANLAYICILAR
    private float Next_Fire_Time_Right = 0f;
    private float Next_Fire_Time_Left = 0f;
    private float Next_Reload_Time = 0f;
    private PistolSlide _cachedLeftPistolSlide;
    private GameObject _cachedLeftPistolSlideOwner;
    private Camera _cachedMainCam;
    private readonly GameObject[] _cachedMuzzleOwners = new GameObject[6];
    private readonly Transform[] _cachedMuzzlePoints = new Transform[6];

    private int _prevLPistolCur = int.MinValue, _prevLPistolTot = int.MinValue;
    private int _prevRPistolCur = int.MinValue, _prevRPistolTot = int.MinValue;
    private int _prevLRifleCur = int.MinValue, _prevLRifleTot = int.MinValue;
    private int _prevRRifleCur = int.MinValue, _prevRRifleTot = int.MinValue;
    private int _prevLShotgunCur = int.MinValue, _prevLShotgunTot = int.MinValue;
    private int _prevRShotgunCur = int.MinValue, _prevRShotgunTot = int.MinValue;
    private Coroutine shotgunReloadCoroutine = null;
    private bool isShotgunReloading = false;
    private bool _shotgunReloadInterruptRequested = false;
    private bool _shotgunFireQueuedAfterReload = false;
    private Coroutine activeReloadCoroutine = null;
    private bool isMagazineReloading = false;

    // Çift silah (Dual-Wield) bağımsız sağ / sol el reload durumları
    private Coroutine _rightDualReloadCoroutine = null;
    private Coroutine _leftDualReloadCoroutine = null;
    private bool _isRightDualMagazineReloading = false;
    private bool _isLeftDualMagazineReloading = false;
    private bool _isRightDualShotgunReloading = false;
    private bool _isLeftDualShotgunReloading = false;
    private bool _rightDualShotgunInterruptRequested = false;
    private bool _leftDualShotgunInterruptRequested = false;
    private bool _rightDualShotgunFireQueued = false;
    private bool _leftDualShotgunFireQueued = false;

    // Çift silah (Dual-Wield) 2 elli birleşik reload durumları
    private Coroutine _dualTwoHandReloadCoroutine = null;
    private bool _isDualTwoHandReloadActive = false;
    private bool _dualTwoHandReloadInTempTwoHand = false;
    private bool _dualTwoHandShotgunStepActive = false;
    private bool _dualTwoHandShotgunInterruptRequested = false;
    private bool _dualTwoHandShotgunFireQueuedLeft = false;
    private bool _dualTwoHandShotgunFireQueuedRight = false;

    public bool IsRightDualReloading => _isRightDualMagazineReloading || _isRightDualShotgunReloading;
    public bool IsLeftDualReloading => _isLeftDualMagazineReloading || _isLeftDualShotgunReloading;
    public bool IsReloading => isMagazineReloading || isShotgunReloading || IsRightDualReloading || IsLeftDualReloading || _isDualTwoHandReloadActive;

    [Header("Koşu ve Ateş Dinamikleri (Sprint Mechanics)")]
    private bool _sprintInterruptedByFire = false;
    private bool _requireShiftReleaseBeforeSprintCancel = false;
    private int _reloadStartFrame = -1;
    private KarakterKontroluDuzeltilmis _moveController;

    /// <summary>
    /// Karakterin şu an hızlı koşu (sprint) yapmasına izin var mı?
    /// Reload yaparken veya ateşle koşu kesildiğinde (Shift'e tekrar basılana dek) false döner.
    /// </summary>
    public bool IsSprintAllowed
    {
        get
        {
            if (IsReloading) return false;
            if (_sprintInterruptedByFire) return false;
            return true;
        }
    }

    /// <summary>
    /// Koşuyu anında hem fiziksel hareket hızı hem animasyon olarak keser (bekleme süresi yok).
    /// </summary>
    public void InterruptSprint()
    {
        _sprintInterruptedByFire = true;

        if (Weapon_Anim_System != null && Weapon_Anim_System.CurrentMovementState == PlayerMovementState.Run)
        {
            Weapon_Anim_System.SetMovementState(PlayerMovementState.Walk);
        }
    }

    private void NotifyReloadStarted()
    {
        _reloadStartFrame = Time.frameCount;
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        bool isMovingNow = (Mathf.Abs(h) > 0.05f || Mathf.Abs(v) > 0.05f);
        _requireShiftReleaseBeforeSprintCancel = Input.GetKey(KeyCode.LeftShift) && isMovingNow;

        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.SetMovementState(isMovingNow ? PlayerMovementState.Walk : PlayerMovementState.Idle);
        }
    }

    [Header("Animasyon Ayarlari")]
    [Tooltip("Pure C# Kod Tabanlı Animasyon Sistemi (Playables API)")]
    public WeaponAnimationSystem Weapon_Anim_System;
    public Animator Player_Arms_Animator;

    [Tooltip("Tabanca sürgüsüne (slide) PistolSlide scripti eklendikten sonra buraya sürükle")]
    public PistolSlide Pistol_Slide_Script;

    [Header("Ses Sistemi (Audio Playback)")]
    public WeaponAudioSystem AudioSystem;

    [Header("VFX Sistemi (Muzzle Flash & Impacts)")]
    public WeaponVFXManager VFXManager;

    [Header("Silah Sallanma Sistemi (Procedural Sway)")]
    public WeaponSwaySystem SwaySystem;

    [Header("AK-74 Canlı Animasyon Hız Arayüzü (F8)")]
    public RifleAnimationTweakUI RifleAnimUI;

    [Header("Kayma, Parkur, Zaman Yavaşlatma & Ses Arayüzü")]
    public PlayerSlideController SlideController;
    public SlowMotionController SlowMoController;
    public PlayerKickController KickController;
    public WeaponWallAvoidance WallAvoidance;
    public ArmatureDepthTweakUI ArmatureDepthUI;
    public DynamicCrosshairSystem CrosshairSystem;
    public AudioTweakUI AudioUI;

    [Header("Silah Hasarları (Düşman Çatışması)")]
    public float Damage_Pistol = 28f;
    public float Damage_Shotgun_PerPellet = 18f;
    public float Damage_Rifle = 19f;

    [Header("Test / Koruma")]
    [Tooltip("Açıkken oyuncu hasar almaz ve ölmez (God Mode / Sonsuz Can)")]
    public bool infiniteHealth = false;

    public bool IsDead => Is_Dead;

    private readonly RaycastHit[] _shootHitBuffer = new RaycastHit[32];
    private int _lastPhysicsSyncFrame = -1;

    // Sol el dual silahları aynalamak için uyanış (rest) pozisyonu önbelleği
    private bool _restPoseCached = false;
    private Transform _handR;
    private Transform _handL;
    private Transform _mirrorSpace;
    private Matrix4x4 _restHandRLocalToWorld;
    private Matrix4x4 _restHandLWorldToLocal;

    void Awake()
    {
        Instance = this;
        CacheHandRestTransforms();

        if (GetComponent<EnemyCombatManager>() == null && EnemyCombatManager.Instance == null)
        {
            gameObject.AddComponent<EnemyCombatManager>();
        }
        if (GetComponent<EnemyArenaSpawnerUI>() == null && EnemyArenaSpawnerUI.Instance == null)
        {
            gameObject.AddComponent<EnemyArenaSpawnerUI>();
        }
        if (GetComponent<CombatFeedbackUI>() == null && CombatFeedbackUI.Instance == null)
        {
            gameObject.AddComponent<CombatFeedbackUI>();
        }
        if (KickController == null)
        {
            KickController = GetComponent<PlayerKickController>() ?? PlayerKickController.Instance ?? gameObject.AddComponent<PlayerKickController>();
        }
        if (WallAvoidance == null)
        {
            WallAvoidance = GetComponent<WeaponWallAvoidance>() ?? WeaponWallAvoidance.Instance ?? gameObject.AddComponent<WeaponWallAvoidance>();
        }
        if (ArmatureDepthUI == null)
        {
            ArmatureDepthUI = GetComponent<ArmatureDepthTweakUI>() ?? ArmatureDepthTweakUI.Instance ?? gameObject.AddComponent<ArmatureDepthTweakUI>();
        }
        if (CrosshairSystem == null)
        {
            CrosshairSystem = GetComponent<DynamicCrosshairSystem>() ?? DynamicCrosshairSystem.Instance ?? gameObject.AddComponent<DynamicCrosshairSystem>();
        }
        if (AudioUI == null)
        {
            AudioUI = GetComponent<AudioTweakUI>() ?? AudioTweakUI.Instance ?? gameObject.AddComponent<AudioTweakUI>();
        }
        if (_moveController == null)
        {
            _moveController = GetComponent<KarakterKontroluDuzeltilmis>();
        }
        if (GetComponent<FPSWeaponOverlayCamera>() == null && FPSWeaponOverlayCamera.Instance == null)
        {
            gameObject.AddComponent<FPSWeaponOverlayCamera>();
        }
    }

    void Start()
    {
        // Karakter hiyerarşisindeki silah/model collider'larının kapsülle çarpışıp drop/hitch yapmasını önle
        var myCollider = GetComponent<Collider>();
        foreach (var col in GetComponentsInChildren<Collider>(true))
        {
            if (col != myCollider) col.enabled = false;
        }

        var rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        AutoBindWeapons();

        if (Weapon_Anim_System == null)
        {
            Weapon_Anim_System = GetComponent<WeaponAnimationSystem>();
        }
        if (Weapon_Anim_System == null)
        {
            Weapon_Anim_System = GetComponentInChildren<WeaponAnimationSystem>(true);
        }
        if (Weapon_Anim_System == null)
        {
            Weapon_Anim_System = WeaponAnimationSystem.Instance;
        }
        if (Weapon_Anim_System == null)
        {
            Weapon_Anim_System = gameObject.AddComponent<WeaponAnimationSystem>();
        }

        if (AudioSystem == null)
        {
            AudioSystem = GetComponent<WeaponAudioSystem>();
        }
        if (AudioSystem == null)
        {
            AudioSystem = GetComponentInChildren<WeaponAudioSystem>(true);
        }
        if (AudioSystem == null)
        {
            AudioSystem = WeaponAudioSystem.Instance;
        }
        if (AudioSystem == null)
        {
            AudioSystem = gameObject.AddComponent<WeaponAudioSystem>();
        }

        if (VFXManager == null)
        {
            VFXManager = GetComponent<WeaponVFXManager>();
        }
        if (VFXManager == null)
        {
            VFXManager = GetComponentInChildren<WeaponVFXManager>(true);
        }
        if (VFXManager == null)
        {
            VFXManager = WeaponVFXManager.Instance;
        }
        if (VFXManager == null)
        {
            VFXManager = gameObject.AddComponent<WeaponVFXManager>();
        }

        if (SwaySystem == null)
        {
            SwaySystem = GetComponent<WeaponSwaySystem>();
        }
        if (SwaySystem == null)
        {
            SwaySystem = GetComponentInChildren<WeaponSwaySystem>(true);
        }
        if (SwaySystem == null)
        {
            SwaySystem = WeaponSwaySystem.Instance;
        }
        if (SwaySystem == null)
        {
            SwaySystem = gameObject.AddComponent<WeaponSwaySystem>();
        }

        if (RifleAnimUI == null)
        {
            RifleAnimUI = GetComponent<RifleAnimationTweakUI>();
        }
        if (RifleAnimUI == null)
        {
            RifleAnimUI = GetComponentInChildren<RifleAnimationTweakUI>(true);
        }
        if (RifleAnimUI == null)
        {
            RifleAnimUI = RifleAnimationTweakUI.Instance;
        }
        if (RifleAnimUI == null)
        {
            RifleAnimUI = gameObject.AddComponent<RifleAnimationTweakUI>();
        }

        if (SlideController == null)
        {
            SlideController = GetComponent<PlayerSlideController>();
        }
        if (SlideController == null)
        {
            SlideController = GetComponentInChildren<PlayerSlideController>(true);
        }
        if (SlideController == null)
        {
            SlideController = PlayerSlideController.Instance;
        }
        if (SlideController == null)
        {
            SlideController = gameObject.AddComponent<PlayerSlideController>();
        }

        if (SlowMoController == null)
        {
            SlowMoController = GetComponent<SlowMotionController>();
        }
        if (SlowMoController == null)
        {
            SlowMoController = GetComponentInChildren<SlowMotionController>(true);
        }
        if (SlowMoController == null)
        {
            SlowMoController = SlowMotionController.Instance;
        }
        if (SlowMoController == null)
        {
            SlowMoController = gameObject.AddComponent<SlowMotionController>();
        }

        if (GetComponent<EnemyCombatManager>() == null && EnemyCombatManager.Instance == null)
        {
            gameObject.AddComponent<EnemyCombatManager>();
        }
        if (GetComponent<EnemyArenaSpawnerUI>() == null && EnemyArenaSpawnerUI.Instance == null)
        {
            gameObject.AddComponent<EnemyArenaSpawnerUI>();
        }
        if (GetComponent<CombatFeedbackUI>() == null && CombatFeedbackUI.Instance == null)
        {
            gameObject.AddComponent<CombatFeedbackUI>();
        }
        if (KickController == null)
        {
            KickController = GetComponent<PlayerKickController>() ?? PlayerKickController.Instance ?? gameObject.AddComponent<PlayerKickController>();
        }
        if (WallAvoidance == null)
        {
            WallAvoidance = GetComponent<WeaponWallAvoidance>() ?? WeaponWallAvoidance.Instance ?? gameObject.AddComponent<WeaponWallAvoidance>();
        }
        if (ArmatureDepthUI == null)
        {
            ArmatureDepthUI = GetComponent<ArmatureDepthTweakUI>() ?? ArmatureDepthTweakUI.Instance ?? gameObject.AddComponent<ArmatureDepthTweakUI>();
        }
        if (CrosshairSystem == null)
        {
            CrosshairSystem = GetComponent<DynamicCrosshairSystem>() ?? DynamicCrosshairSystem.Instance ?? gameObject.AddComponent<DynamicCrosshairSystem>();
        }
        if (AudioUI == null)
        {
            AudioUI = GetComponent<AudioTweakUI>() ?? AudioTweakUI.Instance ?? gameObject.AddComponent<AudioTweakUI>();
        }
        if (_moveController == null)
        {
            _moveController = GetComponent<KarakterKontroluDuzeltilmis>();
        }
        if (GetComponent<FPSWeaponOverlayCamera>() == null && FPSWeaponOverlayCamera.Instance == null)
        {
            gameObject.AddComponent<FPSWeaponOverlayCamera>();
        }
        if (GetComponent<DualWieldWheelUI>() == null && DualWieldWheelUI.Instance == null)
        {
            gameObject.AddComponent<DualWieldWheelUI>();
        }

        if (Player_Arms_Animator == null)
        {
            Player_Arms_Animator = GetComponentInChildren<Animator>(true);
        }

        if (Pistol_Slide_Script == null && Pistol != null)
        {
            Pistol_Slide_Script = Pistol.GetComponentInChildren<PistolSlide>(true);
        }
        if (Pistol_Slide_Script == null)
        {
            Pistol_Slide_Script = GetComponentInChildren<PistolSlide>(true);
        }
        EnsureDualWeaponModels();
        SyncDualWeaponObjectsToAnimSystem();
        if (Max_Bullet_Pistol_Magazine < 20) Max_Bullet_Pistol_Magazine = 20;
        if (Left_Current_Bullet_Pistol < Max_Bullet_Pistol_Magazine) Left_Current_Bullet_Pistol = Max_Bullet_Pistol_Magazine;
        if (Right_Current_Bullet_Pistol < Max_Bullet_Pistol_Magazine) Right_Current_Bullet_Pistol = Max_Bullet_Pistol_Magazine;
        if (Total_Pistol_Ammo < 500) Total_Pistol_Ammo = 500;
        Image_Amount_Measurer(Health_Image, Current_Health, Max_Health);
        UpdateAllAmmoUI();
        RefreshWeaponState();

        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.SetWeapon(Right_Gun_ID, playEquip: false);
            if (Dual_Weapon_Mode)
            {
                Weapon_Anim_System.SetDualWieldMode(true, Right_Gun_ID, Left_Gun_ID, playLeftEquip: false, playRightEquip: false);
            }
        }
    }

    private void CacheHandRestTransforms()
    {
        if (_restPoseCached) return;

        Transform searchRoot = Camera.main != null ? Camera.main.transform : transform;
        Transform[] all = searchRoot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null) continue;
            if (_handR == null && t.name.Equals("hand_L.R", System.StringComparison.OrdinalIgnoreCase)) _handR = t;
            if (_handL == null && t.name.Equals("hand_L.L", System.StringComparison.OrdinalIgnoreCase)) _handL = t;
        }

        if (_handR != null && _handL != null)
        {
            _mirrorSpace = Camera.main != null ? Camera.main.transform : transform;
            _restHandRLocalToWorld = _handR.localToWorldMatrix;
            _restHandLWorldToLocal = _handL.worldToLocalMatrix;
            _restPoseCached = true;
        }
    }

    private static bool IsValidDualWeaponObject(GameObject go)
    {
        return go != null && go.GetComponent<FPSWeaponSocket>() != null;
    }

    public void EnsureDualWeaponModels()
    {
        if (!_restPoseCached) CacheHandRestTransforms();
        if (_handL == null) return;

        if (!IsValidDualWeaponObject(Dual_Pistol) && Pistol != null)
        {
            Dual_Pistol = CreateMirroredLeftWeapon("Dual_Pistol", Pistol);
        }
        if (!IsValidDualWeaponObject(Dual_Shotgun) && Shotgun != null)
        {
            Dual_Shotgun = CreateMirroredLeftWeapon("Dual_Shotgun", Shotgun);
        }
        if (!IsValidDualWeaponObject(Dual_Rifle) && Rifle != null)
        {
            Dual_Rifle = CreateMirroredLeftWeapon("Dual_Rifle", Rifle);
        }
        RifleAnimationTweakUI.Instance?.ReapplySavedLeftPistolFineOffset();
    }

    private GameObject CreateMirroredLeftWeapon(string targetName, GameObject rightSource)
    {
        if (rightSource == null || _handL == null) return null;

        Transform existing = null;
        for (int i = 0; i < _handL.childCount; i++)
        {
            if (_handL.GetChild(i).name == targetName)
            {
                existing = _handL.GetChild(i);
                break;
            }
        }

        if (existing != null)
        {
            FPSWeaponSocket existingSocket = existing.GetComponent<FPSWeaponSocket>();
            if (existingSocket != null)
            {
                if (targetName == "Dual_Shotgun")
                {
                    WeaponMagazineReload strayMag = existing.GetComponent<WeaponMagazineReload>();
                    if (strayMag != null) Destroy(strayMag);
                }
                existingSocket.targetBoneName = "hand_L.L";
                existingSocket.ApplyOffsets();
                existingSocket.DisableColliders();
                FPSWeaponOverlayCamera.AssignViewmodelLayer(existing.gameObject);
                existing.gameObject.SetActive(false);
                return existing.gameObject;
            }
        }

        GameObject clone = existing != null
            ? existing.gameObject
            : Instantiate(rightSource, _handL, false);
        clone.name = targetName;

        if (existing == null)
        {
            WeaponMagazineReload magReload = clone.GetComponent<WeaponMagazineReload>();
            if (magReload != null)
            {
                if (targetName == "Dual_Shotgun")
                {
                    Destroy(magReload);
                }
                else
                {
                    magReload.isPistol = (targetName == "Dual_Pistol");
                    magReload.mirrorHorizontalX = true;
                    WeaponMagazineReload srcMag = rightSource.GetComponent<WeaponMagazineReload>();
                    if (srcMag != null)
                    {
                        magReload.SyncOriginScaleFrom(srcMag);
                    }
                }
            }
        }

        FPSWeaponSocket srcSocket = rightSource.GetComponent<FPSWeaponSocket>();
        FPSWeaponSocket dstSocket = clone.GetComponent<FPSWeaponSocket>();
        if (dstSocket == null) dstSocket = clone.AddComponent<FPSWeaponSocket>();

        Vector3 srcPos = srcSocket != null ? srcSocket.positionOffset : rightSource.transform.localPosition;
        Vector3 srcEuler = srcSocket != null ? srcSocket.rotationOffset : rightSource.transform.localEulerAngles;
        Vector3 srcScale = srcSocket != null ? srcSocket.scaleOffset : rightSource.transform.localScale;
        if (srcScale == Vector3.zero) srcScale = rightSource.transform.localScale;

        Quaternion srcRot = Quaternion.Euler(srcEuler);

        Vector3 leftPos = srcPos;
        Vector3 leftEuler = srcEuler;

        if (_restPoseCached && _mirrorSpace != null)
        {
            Vector3 worldPosR = _restHandRLocalToWorld.MultiplyPoint3x4(srcPos);
            Vector3 worldFwdR = _restHandRLocalToWorld.MultiplyVector(srcRot * Vector3.forward).normalized;
            Vector3 worldUpR = _restHandRLocalToWorld.MultiplyVector(srcRot * Vector3.up).normalized;

            Vector3 mPos = _mirrorSpace.InverseTransformPoint(worldPosR);
            Vector3 mFwd = _mirrorSpace.InverseTransformDirection(worldFwdR);
            Vector3 mUp = _mirrorSpace.InverseTransformDirection(worldUpR);

            mPos.x = -mPos.x;
            mFwd.x = -mFwd.x;
            mUp.x = -mUp.x;

            Vector3 worldPosL = _mirrorSpace.TransformPoint(mPos);
            Vector3 worldFwdL = _mirrorSpace.TransformDirection(mFwd).normalized;
            Vector3 worldUpL = _mirrorSpace.TransformDirection(mUp).normalized;

            leftPos = _restHandLWorldToLocal.MultiplyPoint3x4(worldPosL);
            Vector3 localFwdL = _restHandLWorldToLocal.MultiplyVector(worldFwdL).normalized;
            Vector3 localUpL = _restHandLWorldToLocal.MultiplyVector(worldUpL).normalized;

            if (localFwdL.sqrMagnitude > 0.0001f && localUpL.sqrMagnitude > 0.0001f)
            {
                leftEuler = Quaternion.LookRotation(localFwdL, localUpL).eulerAngles;
            }
        }
        else
        {
            leftPos = new Vector3(-srcPos.x, srcPos.y, srcPos.z);
        }

        dstSocket.targetBoneName = "hand_L.L";
        dstSocket.positionOffset = leftPos;
        dstSocket.rotationOffset = leftEuler;
        dstSocket.scaleOffset = srcScale;
        dstSocket.ApplyOffsets();
        dstSocket.DisableColliders();

        FPSWeaponOverlayCamera.AssignViewmodelLayer(clone);
        clone.SetActive(false);
        return clone;
    }

    private void SyncDualWeaponObjectsToAnimSystem()
    {
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.RegisterDualWeaponObjects(Pistol, Shotgun, Rifle, Dual_Pistol, Dual_Shotgun, Dual_Rifle);
        }
    }

    public void EquipLeftHandWeapon(int gunID)
    {
        if (Is_Dead) return;
        gunID = Mathf.Clamp(gunID, 1, 3);
        bool wasDual = Dual_Weapon_Mode;

        if (Weapon_Anim_System != null)
        {
            if (!wasDual && Weapon_Anim_System.IsTwoHandActionLocked) return;
            if (wasDual && Weapon_Anim_System.IsDualHandActionLocked(true)) return;
        }

        if (wasDual)
        {
            CancelDualHandReload(isLeftHand: true, instantAnimStop: false);
            if (Left_Gun_ID == 1 && gunID != 1 && Weapon_Anim_System != null && Weapon_Anim_System.HasDualUnequipClip(true, 1))
            {
                Weapon_Anim_System.PlayDualHandUnequip(true, onComplete: () =>
                {
                    if (Is_Dead || !Dual_Weapon_Mode) return;
                    EnsureDualWeaponModels();
                    SyncDualWeaponObjectsToAnimSystem();
                    Left_Gun_ID = gunID;
                    Dual_Weapon_Mode = true;
                    RefreshWeaponState(cancelAllReloads: false);
                    Weapon_Anim_System.SetDualWieldMode(true, Right_Gun_ID, Left_Gun_ID, playLeftEquip: true, playRightEquip: false);
                    if (AudioSystem != null)
                    {
                        AudioSystem.PlayEquip(gunID);
                    }
                });
                return;
            }
        }
        else
        {
            CancelAllReloads(instantAnimStop: false);
        }
        EnsureDualWeaponModels();
        SyncDualWeaponObjectsToAnimSystem();

        Left_Gun_ID = gunID;
        Dual_Weapon_Mode = true;
        RefreshWeaponState(cancelAllReloads: !wasDual);

        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.SetDualWieldMode(true, Right_Gun_ID, Left_Gun_ID, playLeftEquip: true, playRightEquip: !wasDual);
        }
        if (AudioSystem != null)
        {
            AudioSystem.PlayEquip(gunID);
        }
    }

    public void ExitDualWieldToTwoHanded()
    {
        if (Is_Dead || !Dual_Weapon_Mode) return;
        if (Weapon_Anim_System != null && Weapon_Anim_System.IsAnyHandActionLocked) return;

        CancelAllReloads(instantAnimStop: false);
        if (Weapon_Anim_System != null && Left_Gun_ID == 1 && Weapon_Anim_System.HasDualUnequipClip(true, 1))
        {
            Weapon_Anim_System.PlayDualHandUnequip(true, onComplete: () =>
            {
                if (Is_Dead || !Dual_Weapon_Mode) return;
                Dual_Weapon_Mode = false;
                RefreshWeaponState(cancelAllReloads: false);
                Weapon_Anim_System.SetDualWieldMode(false, Right_Gun_ID, Left_Gun_ID);
                if (AudioSystem != null)
                {
                    AudioSystem.PlayEquip(Right_Gun_ID);
                }
            });
            return;
        }
        Dual_Weapon_Mode = false;
        RefreshWeaponState();

        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.SetDualWieldMode(false, Right_Gun_ID, Left_Gun_ID);
        }
        if (AudioSystem != null)
        {
            AudioSystem.PlayEquip(Right_Gun_ID);
        }
    }

    void AutoBindWeapons()
    {
        // 1. Placeholder küpleri kapat
        Transform camTr = Camera.main != null ? Camera.main.transform : transform.Find("Camera");
        if (camTr != null)
        {
            for (int i = 0; i < camTr.childCount; i++)
            {
                Transform c = camTr.GetChild(i);
                if (c.GetComponent<MeshFilter>() != null && (c.name == "Pistol" || c.name == "Shotgun" || c.name == "Rifle"))
                {
                    c.gameObject.SetActive(false);
                }
            }
        }

        // 2. Eksik veya küp referansları gerçek silah modelleriyle bağla (hand_L.R altındaki gerçek silahlar)
        Transform searchRoot = camTr != null ? camTr : transform;
        Transform[] allTransforms = searchRoot.GetComponentsInChildren<Transform>(true);

        // Tabanca (Pistol_L)
        if (Pistol == null || (Pistol.GetComponent<MeshFilter>() != null && Pistol.name == "Pistol"))
        {
            foreach (var t in allTransforms)
            {
                if (t.name == "Pistol_L") { Pistol = t.gameObject; break; }
            }
        }

        // Pompalı (ShotGun_C - kullanıcının istediği asıl shotgun)
        if (Shotgun == null || (Shotgun.GetComponent<MeshFilter>() != null && Shotgun.name == "Shotgun") || Shotgun.name.Contains("ShotGun_F"))
        {
            foreach (var t in allTransforms)
            {
                if (t.name == "ShotGun_C" || t.name == "Shotgun_C") { Shotgun = t.gameObject; break; }
            }
        }

        // Tüfek (AK74 - kullanıcının istediği asıl rifle)
        if (Rifle == null || (Rifle.GetComponent<MeshFilter>() != null && Rifle.name == "Rifle"))
        {
            foreach (var t in allTransforms)
            {
                if (t.name == "AK74") { Rifle = t.gameObject; break; }
            }
        }

        // Fazlalık ShotGun_F objesi varsa kesinlikle kapat
        foreach (var t in allTransforms)
        {
            if (t.name == "ShotGun_F" || t.name == "Shotgun_F")
            {
                t.gameObject.SetActive(false);
            }
        }
    }

    void Update()
    {
        if (Is_Dead) return;

        bool menuBlocking = Cursor.lockState != CursorLockMode.Locked
                            || PauseMenuUI.IsPaused
                            || DualWieldWheelUI.IsMenuOpen
                            || WeaponSwaySystem.IsMenuOpen
                            || WeaponVFXManager.IsMenuOpen
                            || RifleAnimationTweakUI.IsMenuOpen
                            || EnemyArenaSpawnerUI.IsMenuOpen
                            || AudioTweakUI.IsMenuOpen;

        if (!menuBlocking)
        {
            // 1. RELOAD (R TUŞU)
            if (Input.GetKeyDown(KeyCode.R))
            {
                HandleReload();
            }

            // 2. MOD DEĞİŞTİRME (X TUŞU - Opsiyonel hızlı geçiş; TAB ana çark)
            if (Input.GetKeyDown(KeyCode.X))
            {
                if (Dual_Weapon_Mode) ExitDualWieldToTwoHanded();
                else EquipLeftHandWeapon(Left_Gun_ID);
            }

            // 3. SAĞ EL SİLAH SEÇİMİ (1-2-3)
            if (Input.GetKeyDown(KeyCode.Alpha1)) ChangeGunInput(1);
            if (Input.GetKeyDown(KeyCode.Alpha2)) ChangeGunInput(2);
            if (Input.GetKeyDown(KeyCode.Alpha3)) ChangeGunInput(3);
        }

        // 5. HAREKET ANIMASYONU (WASD & Shift)
        HandleMovementAnimation();

        // 4. ATEŞ ETME MANTIĞI
        HandleShooting();
    }

    void HandleMovementAnimation()
    {
        bool menuBlocking = Cursor.lockState != CursorLockMode.Locked
                            || PauseMenuUI.IsPaused
                            || DualWieldWheelUI.IsMenuOpen
                            || WeaponSwaySystem.IsMenuOpen
                            || WeaponVFXManager.IsMenuOpen
                            || RifleAnimationTweakUI.IsMenuOpen
                            || EnemyArenaSpawnerUI.IsMenuOpen
                            || AudioTweakUI.IsMenuOpen;

        if (menuBlocking)
        {
            if (Weapon_Anim_System != null)
            {
                Weapon_Anim_System.LocomotionTempoScale = 1f;
                Weapon_Anim_System.SetMovementState(PlayerMovementState.Idle);
            }
            return;
        }

        if (_moveController == null) _moveController = GetComponent<KarakterKontroluDuzeltilmis>();

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        bool isMoving = (Mathf.Abs(h) > 0.05f || Mathf.Abs(v) > 0.05f);
        bool sprintDirAllowed = (_moveController == null || !_moveController.sprintForwardOnly || v > 0.1f);

        bool shiftDown = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift);
        // Kullanıcı ateşe basıp koşuyu kestiğinde, Shift tuşuna YENİDEN bastığı an beklemesiz koşuya döner!
        if (shiftDown)
        {
            _sprintInterruptedByFire = false;
        }

        // Shift basılı mı ve toparlanma süresi doldu mu?
        bool isCrouchingLow = PlayerSlideController.IsCrouchingLow;
        bool shiftHeld = !isCrouchingLow && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));

        if (!IsReloading || !shiftHeld)
        {
            _requireShiftReleaseBeforeSprintCancel = false;
        }

        bool blockedByWall = _moveController != null && _moveController.IsMoveBlockedByWall;
        bool sprintSlowedByWall = _moveController != null && _moveController.IsSprintSuppressedBySlowSpeed;

        // Reload sirasinda kosmak yasak; oyuncu kosmaya (Shift + hareket) gecerse tum silahlarda (Pompali dahil) reload iptal edilip kosuya gecilir
        if (IsReloading
            && Time.frameCount != _reloadStartFrame
            && isMoving
            && !blockedByWall
            && !sprintSlowedByWall
            && sprintDirAllowed
            && shiftHeld
            && !PlayerSlideController.IsSlidingActive
            && (!_requireShiftReleaseBeforeSprintCancel || shiftDown))
        {
            if (Weapon_Anim_System != null)
            {
                Weapon_Anim_System.SetMovementState(PlayerMovementState.Run);
            }
            CancelAllReloads(instantAnimStop: false);
            _sprintInterruptedByFire = false;
            _requireShiftReleaseBeforeSprintCancel = false;
        }

        bool canSprint = isMoving && !blockedByWall && !sprintSlowedByWall && sprintDirAllowed && shiftHeld && IsSprintAllowed;

        PlayerMovementState moveState = PlayerMovementState.Idle;
        if (PlayerSlideController.IsSlidingActive || blockedByWall)
        {
            moveState = PlayerMovementState.Idle;
        }
        else if (isMoving)
        {
            moveState = canSprint ? PlayerMovementState.Run : PlayerMovementState.Walk;
        }

        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.LocomotionTempoScale = _moveController != null ? _moveController.LocomotionTempoScale : 1f;
            Weapon_Anim_System.SetMovementState(moveState);
        }
    }

    // --- INPUT VE SİLAH DEĞİŞİMİ ---
    void ChangeGunInput(int selectedID, bool forceRightHand = false, bool skipUnequip = false)
    {
        if (Weapon_Anim_System != null)
        {
            if (!Dual_Weapon_Mode && Weapon_Anim_System.IsTwoHandActionLocked) return;
            if (Dual_Weapon_Mode && Weapon_Anim_System.IsDualHandActionLocked(false)) return;
        }

        if (Dual_Weapon_Mode)
        {
            if (_isDualTwoHandReloadActive)
            {
                CancelAllReloads(instantAnimStop: false);
            }
            else
            {
                CancelDualHandReload(isLeftHand: false, instantAnimStop: false);
            }
        }
        else
        {
            CancelAllReloads(instantAnimStop: false);

            if (!skipUnequip && Right_Gun_ID == 1 && selectedID != 1 && Weapon_Anim_System != null && Weapon_Anim_System.pistolUnequip != null)
            {
                int targetID = selectedID;
                Weapon_Anim_System.PlayUnequip(() =>
                {
                    if (this == null || Is_Dead || Dual_Weapon_Mode) return;
                    CompleteTwoHandWeaponSwitch(targetID);
                });
                return;
            }
        }

        // Sol el TAB radyal çarkıyla seçildiği için 1-2-3 her zaman ana (Sağ) eli değiştirir
        Right_Gun_ID = selectedID;

        RefreshWeaponState(cancelAllReloads: !Dual_Weapon_Mode);
        if (Weapon_Anim_System != null)
        {
            if (Dual_Weapon_Mode)
            {
                SyncDualWeaponObjectsToAnimSystem();
                Weapon_Anim_System.SetDualHandWeapon(isLeftHand: false, Right_Gun_ID, playEquip: true);
            }
            else
            {
                Weapon_Anim_System.SetWeapon(Right_Gun_ID, playEquip: true);
            }
        }
        if (AudioSystem != null)
        {
            AudioSystem.PlayEquip(selectedID);
        }
    }

    private void CompleteTwoHandWeaponSwitch(int selectedID)
    {
        Right_Gun_ID = selectedID;
        RefreshWeaponState(cancelAllReloads: true);
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.SetWeapon(Right_Gun_ID, playEquip: true);
        }
        if (AudioSystem != null)
        {
            AudioSystem.PlayEquip(selectedID);
        }
    }

    public void SwitchToWeaponForTest(int gunID)
    {
        ChangeGunInput(gunID, forceRightHand: true, skipUnequip: true);
    }

    public void SetDualLoadoutForTest(int rightGunId, int leftGunId)
    {
        if (Is_Dead) return;
        Right_Gun_ID = Mathf.Clamp(rightGunId, 1, 3);
        EquipLeftHandWeapon(Mathf.Clamp(leftGunId, 1, 3));
    }

    public float GetDualReloadDuration(int gunID)
    {
        if (gunID == 1) return Mathf.Max(0.25f, Dual_Reload_Duration_Pistol);
        if (gunID == 2) return Mathf.Max(0.25f, Dual_Reload_Duration_Shotgun);
        return Mathf.Max(0.25f, Dual_Reload_Duration_Rifle);
    }

    public void RefillRifleAmmoForTest(int reserveAmount = 900)
    {
        Total_Rifle_Ammo = reserveAmount;
        Right_Current_Bullet_Rifle = Max_Bullet_Rifle_Magazine;
        Left_Current_Bullet_Rifle = Max_Bullet_Rifle_Magazine;
        UpdateAllAmmoUI();
    }

    public void RefillShotgunAmmoForTest(int reserveAmount = 120)
    {
        Total_Shotgun_Ammo = reserveAmount;
        Right_Current_Bullet_Shotgun = Max_Bullet_Shotgun_Magazine;
        Left_Current_Bullet_Shotgun = Max_Bullet_Shotgun_Magazine;
        UpdateAllAmmoUI();
    }

    public void RefillPistolAmmoForTest(int reserveAmount = 500)
    {
        Total_Pistol_Ammo = reserveAmount;
        Right_Current_Bullet_Pistol = Max_Bullet_Pistol_Magazine;
        Left_Current_Bullet_Pistol = Max_Bullet_Pistol_Magazine;
        UpdateAllAmmoUI();
    }

    // --- ATEŞ ETME KONTROLCÜSÜ ---
    void HandleShooting()
    {
        if (Time.frameCount == FPSCamera.LastCursorLockFrame
            || Time.frameCount <= PauseMenuUI.LastResumeFrame + 1
            || Time.frameCount <= DualWieldWheelUI.LastCloseFrame + 1
            || PauseMenuUI.IsPaused
            || DualWieldWheelUI.IsMenuOpen
            || Cursor.lockState != CursorLockMode.Locked
            || Time.timeScale <= 0.0001f
            || WeaponWallAvoidance.IsWeaponBlockedStatic
            || WeaponSwaySystem.IsMenuOpen
            || WeaponVFXManager.IsMenuOpen
            || RifleAnimationTweakUI.IsMenuOpen
            || EnemyArenaSpawnerUI.IsMenuOpen
            || AudioTweakUI.IsMenuOpen)
            return;

        bool fire1Pressed = Input.GetMouseButtonDown(0);
        bool fire1Held = Input.GetMouseButton(0);
        bool fire2Pressed = Dual_Weapon_Mode && Input.GetMouseButtonDown(1);
        bool fire2Held = Dual_Weapon_Mode && Input.GetMouseButton(1);

        if (Dual_Weapon_Mode)
        {
            if (_isDualTwoHandReloadActive)
            {
                if (_dualTwoHandShotgunStepActive && (fire1Pressed || fire2Pressed))
                {
                    _dualTwoHandShotgunInterruptRequested = true;
                    if (fire1Pressed) _dualTwoHandShotgunFireQueuedLeft = true;
                    if (fire2Pressed) _dualTwoHandShotgunFireQueuedRight = true;
                }
                return;
            }

            // SOL EL (SOL TIK) - Sağ elden tamamen bağımsız çalışır
            if (_isLeftDualShotgunReloading)
            {
                if (fire1Pressed)
                {
                    _leftDualShotgunInterruptRequested = true;
                    _leftDualShotgunFireQueued = true;
                }
            }
            else if (!_isLeftDualMagazineReloading && (fire1Held || fire1Pressed))
            {
                TryFireWeapon(Left_Gun_ID, true);
            }

            // SAĞ EL (SAĞ TIK) - Sol el reload yaparken dahi ateş edebilir
            if (_isRightDualShotgunReloading)
            {
                if (fire2Pressed)
                {
                    _rightDualShotgunInterruptRequested = true;
                    _rightDualShotgunFireQueued = true;
                }
            }
            else if (!_isRightDualMagazineReloading && (fire2Held || fire2Pressed))
            {
                TryFireWeapon(Right_Gun_ID, false);
            }
            return;
        }

        // Sadece tekli modda pompalı fişek doldururken sol tıka basılırsa mevcut fişek + tüfeği koyma animasyonu bittikten hemen sonra ateş eder.
        if (isShotgunReloading)
        {
            if (fire1Pressed)
            {
                _shotgunReloadInterruptRequested = true;
                _shotgunFireQueuedAfterReload = true;
            }
            return;
        }

        if (IsReloading)
        {
            return;
        }

        // SOL TIK (FIRE 1) - Tekli Mod (Sağ El)
        if (fire1Held || fire1Pressed)
        {
            TryFireWeapon(Right_Gun_ID, false);
        }
    }

    void TryFireWeapon(int gunID, bool isLeftHand)
    {
        bool isAutomatic = (gunID == 3); // Sadece Rifle otomatiktir

        int mouseBtn = (!Dual_Weapon_Mode || isLeftHand) ? 0 : 1;

        // Tuşa basıldı mı? (Otomatikse GetMouseButton, değilse GetMouseButtonDown — Ctrl asla ateş etmez)
        bool trigger = isAutomatic ? Input.GetMouseButton(mouseBtn) : Input.GetMouseButtonDown(mouseBtn);

        if (!trigger) return;

        if (Weapon_Anim_System != null && Weapon_Anim_System.IsHandActionLocked(isLeftHand))
        {
            return;
        }

        // Ateşe basıldığı an (ateş gerçekleşsin veya tetiklensin) koşu hem fiziksel hız hem animasyon olarak derhal kesilir!
        InterruptSprint();

        // Zamanlayıcı Kontrolü
        float nextFireTime = isLeftHand ? Next_Fire_Time_Left : Next_Fire_Time_Right;
        if (Time.time < nextFireTime) return;

        // Ateşle
        if (gunID == 1) Fire_Pistol(isLeftHand);
        else if (gunID == 2) Fire_Shotgun(isLeftHand);
        else if (gunID == 3) Fire_Rifle(isLeftHand);
    }

    // --- FİZİKSEL ATEŞLEME ---
    void Fire_Pistol(bool isLeftHand)
    {
        if (Weapon_Anim_System != null && Weapon_Anim_System.IsHandActionLocked(isLeftHand)) return;

        if (isLeftHand)
        {
            if (Left_Current_Bullet_Pistol <= 0)
            {
                AudioSystem?.PlayDryFire(1);
                return;
            }
            if (!GoreTestArenaController.IsArenaInfiniteAmmoActive)
                Left_Current_Bullet_Pistol--;
        }
        else
        {
            if (Right_Current_Bullet_Pistol <= 0)
            {
                AudioSystem?.PlayDryFire(1);
                return;
            }
            if (!GoreTestArenaController.IsArenaInfiniteAmmoActive)
                Right_Current_Bullet_Pistol--;
        }

        AudioSystem?.PlayFire(1, isLeftHand);
        (VFXManager ?? WeaponVFXManager.Instance)?.TriggerMuzzleFlash(1, isLeftHand);
        GetCrosshairSpreadRay(1, isLeftHand, out Vector3 pistolOrigin, out Vector3 pistolDir);
        DamageResult pistolHit = PerformRaycast(pistolOrigin, pistolDir, 1);
        EnemyCombatManager.NotifyGunshot(transform.position);
        if (pistolHit.didHit)
        {
            CombatFeedbackUI.Instance?.NotifyHit(pistolHit.isHeadshot, pistolHit.killed, pistolHit.healedPlayer);
        }
        CameraShake.Instance?.ShakePistol(isLeftHand);
        (CrosshairSystem ?? DynamicCrosshairSystem.Instance)?.NotifyFire(1);
        SetCooldown(Dual_Weapon_Mode ? (isLeftHand ? Dual_Left_Fire_Cooldown_Pistol : Dual_Fire_Cooldown_Pistol) : Fire_Cooldown_Pistol, isLeftHand);
        UpdateAllAmmoUI();
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.PlayFire(isLeftHand);
        }
        // Sürgü animasyonunu tetikle (hem çift elde hem 2 elli animasyonlu tabanca klibinde sürgü .blend'den gelir)
        bool slideDrivenByAnim = Weapon_Anim_System != null
            && (Weapon_Anim_System.IsDualWeaponAnimated(isLeftHand) || Weapon_Anim_System.IsTwoHandedPistolSlideClipActive);
        if (!slideDrivenByAnim)
        {
            if (isLeftHand && Dual_Pistol != null)
            {
                if (_cachedLeftPistolSlideOwner != Dual_Pistol || _cachedLeftPistolSlide == null)
                {
                    _cachedLeftPistolSlideOwner = Dual_Pistol;
                    _cachedLeftPistolSlide = Dual_Pistol != null ? Dual_Pistol.GetComponentInChildren<PistolSlide>(true) : null;
                }
                if (_cachedLeftPistolSlide != null) _cachedLeftPistolSlide.Fire();
            }
            else
            {
                if (Pistol_Slide_Script != null)
                    Pistol_Slide_Script.Fire();
                else if (Pistol != null)
                {
                    Pistol_Slide_Script = Pistol.GetComponentInChildren<PistolSlide>(true);
                    if (Pistol_Slide_Script != null) Pistol_Slide_Script.Fire();
                }
            }
        }
    }

    void Fire_Rifle(bool isLeftHand)
    {
        if (isLeftHand)
        {
            if (Left_Current_Bullet_Rifle <= 0)
            {
                AudioSystem?.PlayDryFire(3);
                return;
            }
            if (!GoreTestArenaController.IsArenaInfiniteAmmoActive)
                Left_Current_Bullet_Rifle--;
        }
        else
        {
            if (Right_Current_Bullet_Rifle <= 0)
            {
                AudioSystem?.PlayDryFire(3);
                return;
            }
            if (!GoreTestArenaController.IsArenaInfiniteAmmoActive)
                Right_Current_Bullet_Rifle--;
        }

        AudioSystem?.PlayFire(3, isLeftHand);
        (VFXManager ?? WeaponVFXManager.Instance)?.TriggerMuzzleFlash(3, isLeftHand);
        GetCrosshairSpreadRay(3, isLeftHand, out Vector3 rifleOrigin, out Vector3 spreadDir);
        DamageResult rifleHit = PerformRaycast(rifleOrigin, spreadDir, 3);
        EnemyCombatManager.NotifyGunshot(transform.position);
        if (rifleHit.didHit)
        {
            CombatFeedbackUI.Instance?.NotifyHit(rifleHit.isHeadshot, rifleHit.killed, rifleHit.healedPlayer);
        }
        CameraShake.Instance?.ShakeRifle(isLeftHand);
        (CrosshairSystem ?? DynamicCrosshairSystem.Instance)?.NotifyFire(3);
        SetCooldown(Dual_Weapon_Mode ? (isLeftHand ? Dual_Left_Fire_Cooldown_Rifle : Dual_Fire_Cooldown_Rifle) : Fire_Cooldown_Rifle, isLeftHand);
        UpdateAllAmmoUI();
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.PlayFire(isLeftHand);
        }
    }

    void Fire_Shotgun(bool isLeftHand)
    {
        if (Weapon_Anim_System != null && Weapon_Anim_System.IsHandActionLocked(isLeftHand)) return;

        if (isLeftHand)
        {
            if (Left_Current_Bullet_Shotgun <= 0)
            {
                AudioSystem?.PlayDryFire(2);
                return;
            }
            if (!GoreTestArenaController.IsArenaInfiniteAmmoActive)
                Left_Current_Bullet_Shotgun--;
        }
        else
        {
            if (Right_Current_Bullet_Shotgun <= 0)
            {
                AudioSystem?.PlayDryFire(2);
                return;
            }
            if (!GoreTestArenaController.IsArenaInfiniteAmmoActive)
                Right_Current_Bullet_Shotgun--;
        }

        AudioSystem?.PlayFire(2, isLeftHand);
        (VFXManager ?? WeaponVFXManager.Instance)?.TriggerMuzzleFlash(2, isLeftHand);
        bool anyHit = false;
        bool anyHeadshot = false;
        bool anyKill = false;
        bool anyCloseKill = false;
        for (int i = 0; i < Pellet_Count; i++)
        {
            GetCrosshairSpreadRay(2, isLeftHand, out Vector3 sgOrigin, out Vector3 spreadDir, refreshCameraTransform: (i == 0));
            DamageResult pelletHit = PerformRaycast(sgOrigin, spreadDir, 2);
            if (pelletHit.didHit)
            {
                anyHit = true;
                anyHeadshot |= pelletHit.isHeadshot;
                if (pelletHit.killed)
                {
                    anyKill = true;
                    anyCloseKill |= pelletHit.healedPlayer;
                }
            }
        }
        EnemyCombatManager.NotifyGunshot(transform.position);
        if (anyHit)
        {
            CombatFeedbackUI.Instance?.NotifyHit(anyHeadshot, anyKill, anyCloseKill);
        }
        CameraShake.Instance?.ShakeShotgun(isLeftHand);
        (CrosshairSystem ?? DynamicCrosshairSystem.Instance)?.NotifyFire(2);
        SetCooldown(Dual_Weapon_Mode ? (isLeftHand ? Dual_Left_Fire_Cooldown_Shotgun : Dual_Fire_Cooldown_Shotgun) : Fire_Cooldown_Shotgun, isLeftHand);
        UpdateAllAmmoUI();
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.PlayFire(isLeftHand);
        }
    }

    private Transform GetWeaponMuzzlePoint(int gunID, bool isLeftHand)
    {
        int slotIdx = Mathf.Clamp(gunID - 1, 0, 2) + (isLeftHand ? 3 : 0);
        GameObject weaponObj = null;
        if (isLeftHand)
        {
            if (gunID == 1) weaponObj = Dual_Pistol;
            else if (gunID == 2) weaponObj = Dual_Shotgun;
            else weaponObj = Dual_Rifle;
        }
        else
        {
            if (gunID == 1) weaponObj = Pistol;
            else if (gunID == 2) weaponObj = Shotgun;
            else weaponObj = Rifle;
        }

        if (weaponObj == null) return null;
        if (_cachedMuzzleOwners[slotIdx] == weaponObj && _cachedMuzzlePoints[slotIdx] != null)
        {
            return _cachedMuzzlePoints[slotIdx];
        }
        if (_cachedMainCam == null || !_cachedMainCam.isActiveAndEnabled)
        {
            _cachedMainCam = Camera.main;
        }
        Transform camTr = _cachedMainCam != null ? _cachedMainCam.transform : transform;
        Transform muzzle = WeaponMuzzlePoint.EnsureMuzzlePoint(weaponObj, camTr);
        _cachedMuzzleOwners[slotIdx] = weaponObj;
        _cachedMuzzlePoints[slotIdx] = muzzle;
        return muzzle;
    }

    void GetCrosshairSpreadRay(int gunID, bool isLeftHand, out Vector3 origin, out Vector3 direction, bool refreshCameraTransform = true)
    {
        DynamicCrosshairSystem cross = CrosshairSystem != null ? CrosshairSystem : DynamicCrosshairSystem.Instance;
        Vector2 offsetPx;
        if (cross != null)
        {
            offsetPx = cross.SampleSpreadOffsetPixels(gunID);
        }
        else
        {
            bool lowerHalf = (gunID == 1) && !Dual_Weapon_Mode;
            float fallbackRadius = gunID == 2 ? 22f : (gunID == 3 ? 9.5f : 7f);
            float r = fallbackRadius * Mathf.Sqrt(Random.value);
            float angle = lowerHalf ? Random.Range(Mathf.PI, Mathf.PI * 2f) : Random.Range(0f, Mathf.PI * 2f);
            offsetPx = new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
        }

        if (!WeaponWallAvoidance.ShouldShootFromMuzzleStatic && CameraShake.Instance != null)
        {
            Ray ray = CameraShake.Instance.GetVisualAimRay(offsetPx, refreshCameraTransform);
            origin = ray.origin;
            direction = ray.direction.sqrMagnitude > 0.0001f ? ray.direction.normalized : transform.forward;
            return;
        }

        GetAimRayAndAxes(gunID, isLeftHand, out origin, out Vector3 fwd, out Vector3 right, out Vector3 up);
        if (_cachedMainCam == null || !_cachedMainCam.isActiveAndEnabled) _cachedMainCam = Camera.main;
        float fovDeg = _cachedMainCam != null ? _cachedMainCam.fieldOfView : 60f;
        float pxToTan = (2f * Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad)) / Mathf.Max(1f, Screen.height);
        Vector3 dir = fwd + right * (offsetPx.x * pxToTan) + up * (offsetPx.y * pxToTan);
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : fwd;
    }

    void GetAimRayAndAxes(int gunID, bool isLeftHand, out Vector3 origin, out Vector3 forward, out Vector3 right, out Vector3 up)
    {
        if (WeaponWallAvoidance.ShouldShootFromMuzzleStatic)
        {
            Transform muzzle = GetWeaponMuzzlePoint(gunID, isLeftHand);
            if (muzzle != null)
            {
                forward = muzzle.forward.sqrMagnitude > 0.0001f ? muzzle.forward.normalized : transform.forward;
                right = muzzle.right;
                up = muzzle.up;
                // Namlu duvarla iç içeyse ray'ın duvarı atlamaması için 12 cm geriden başlat
                origin = muzzle.position - forward * 0.12f;
                return;
            }
        }

        GetAimRayAndAxes(out origin, out forward, out right, out up);
    }

    void GetAimRayAndAxes(out Vector3 origin, out Vector3 forward, out Vector3 right, out Vector3 up)
    {
        if (CameraShake.Instance != null)
        {
            Ray aimRay = CameraShake.Instance.GetVisualAimRay();
            origin = aimRay.origin;
            forward = aimRay.direction.sqrMagnitude > 0.0001f ? aimRay.direction.normalized : CameraShake.Instance.transform.forward;
            right = CameraShake.Instance.transform.right;
            up = CameraShake.Instance.transform.up;
            return;
        }

        if (Fire_Point != null)
        {
            origin = Fire_Point.position;
            forward = Fire_Point.forward;
            right = Fire_Point.right;
            up = Fire_Point.up;
            return;
        }

        origin = transform.position + Vector3.up * 1.5f;
        forward = transform.forward;
        right = transform.right;
        up = transform.up;
    }

    DamageResult PerformRaycast(Vector3 origin, Vector3 dir, int gunType)
    {
        if (_lastPhysicsSyncFrame != Time.frameCount)
        {
            Physics.SyncTransforms();
            _lastPhysicsSyncFrame = Time.frameCount;
        }

        Vector3 normDir = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;
        int hitCount = Physics.RaycastNonAlloc(
            origin,
            normDir,
            _shootHitBuffer,
            100f,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        RaycastHit closestHit = default;
        bool hasHit = false;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit candidate = _shootHitBuffer[i];
            if (candidate.collider == null) continue;
            if (IsNonSurfaceVfxOrGoreCollider(candidate.collider)) continue;
            if (candidate.collider.transform == transform || candidate.collider.transform.IsChildOf(transform)) continue;

            if (candidate.distance < closestDist)
            {
                closestDist = candidate.distance;
                closestHit = candidate;
                hasHit = true;
            }
        }

        if (!hasHit) return default;

        IDamageable damageable = closestHit.collider.GetComponent<IDamageable>()
                                 ?? closestHit.collider.GetComponentInParent<IDamageable>();

        if (damageable != null && !damageable.IsDead)
        {
            float baseDamage = gunType == 1
                ? Damage_Pistol
                : (gunType == 2 ? Damage_Shotgun_PerPellet : Damage_Rifle);

            DamageInfo dmgInfo = new DamageInfo
            {
                amount = baseDamage,
                hitPoint = closestHit.point,
                hitNormal = closestHit.normal,
                hitDirection = normDir,
                impulseForce = pushForce,
                weaponId = gunType,
                isHeadshot = false,
                instigator = gameObject
            };

            DamageResult result = damageable.TakeDamage(dmgInfo);
#if UNITY_EDITOR
            Debug.DrawLine(origin, closestHit.point, gunType == 2 ? Color.red : Color.yellow, 0.1f);
#endif
            AudioSystem?.PlayImpact(closestHit.point, closestHit.normal, closestHit.collider);
            return result;
        }

        if (damageable != null && damageable.IsDead)
        {
            EnemyHitbox deadHitbox = closestHit.collider.GetComponent<EnemyHitbox>();
            EnemyRagdollController deadRag = closestHit.collider.GetComponentInParent<EnemyRagdollController>();
            if (deadRag != null && deadRag.HasRagdollSetup)
            {
                Rigidbody boneRb = deadHitbox != null && deadHitbox.AttachedBoneBody != null
                    ? deadHitbox.AttachedBoneBody
                    : closestHit.collider.GetComponent<Rigidbody>();
                deadRag.ApplyBulletCorpseHit(
                    boneRb,
                    normDir,
                    closestHit.point,
                    gunType,
                    deadHitbox != null && deadHitbox.isHeadshot);
            }
            else if (closestHit.collider.attachedRigidbody != null && !closestHit.collider.attachedRigidbody.isKinematic)
            {
                closestHit.collider.attachedRigidbody.AddForceAtPosition(normDir * pushForce, closestHit.point, ForceMode.Impulse);
            }

            EnemyGoreSystem deadGore = closestHit.collider.GetComponentInParent<EnemyGoreSystem>();
            if (deadGore != null && deadHitbox != null)
            {
                deadGore.TryCorpseDismember(
                    deadHitbox.gameObject.name,
                    deadHitbox.hitZone,
                    deadHitbox.isHeadshot,
                    closestHit.point,
                    normDir,
                    gunType);
            }

#if UNITY_EDITOR
            Debug.DrawLine(origin, closestHit.point, gunType == 2 ? Color.red : Color.yellow, 0.1f);
#endif
            AudioSystem?.PlayImpact(closestHit.point, closestHit.normal, closestHit.collider);
            return default;
        }

        GorePhysicsPiece gorePiece = closestHit.collider.GetComponentInParent<GorePhysicsPiece>();
        if (gorePiece != null)
        {
            gorePiece.OnBulletHit(closestHit.point, closestHit.normal, normDir, gunType);
            if (AudioSystem != null)
            {
                AudioSystem.PlayImpact(closestHit.point, closestHit.normal, closestHit.collider);
            }
            return default;
        }

        Rigidbody hitRb = closestHit.collider.GetComponent<Rigidbody>();
        if (hitRb != null) hitRb.AddForceAtPosition(normDir * pushForce, closestHit.point);

#if UNITY_EDITOR
        Color c = (gunType == 2) ? Color.red : Color.yellow;
        Debug.DrawLine(origin, closestHit.point, c, 0.1f);
#endif

        AudioSystem?.PlayImpact(closestHit.point, closestHit.normal, closestHit.collider);
        WeaponVFXManager vfx = VFXManager != null ? VFXManager : WeaponVFXManager.Instance;
        if (vfx != null && !IsEnemyOrPropNoBulletHoleCollider(closestHit.collider))
        {
            vfx.TriggerImpact(closestHit.point, closestHit.normal, closestHit.collider, gunType);
        }
        return default;
    }

    private static bool IsNonSurfaceVfxOrGoreCollider(Collider col)
    {
        if (col == null || col.gameObject.layer == 2) return true;
        if (col.GetComponentInParent<GorePhysicsPiece>() != null) return false;
        string n = col.name;
        return n.StartsWith("CS_Blood", System.StringComparison.Ordinal)
            || n.StartsWith("Blood", System.StringComparison.Ordinal)
            || n.StartsWith("_BodyBulletWound", System.StringComparison.Ordinal)
            || n.StartsWith("_Gore", System.StringComparison.Ordinal)
            || n.StartsWith("_Severed", System.StringComparison.Ordinal)
            || n.StartsWith("_PoppedHelmet", System.StringComparison.Ordinal);
    }

    private static bool IsEnemyOrPropNoBulletHoleCollider(Collider col)
    {
        if (col == null || col.gameObject.layer == 2) return true;
        if (col.CompareTag("Enemy")) return true;
        string n = col.name;
        if (n.StartsWith("CS_Blood", System.StringComparison.Ordinal)
            || n.StartsWith("Blood", System.StringComparison.Ordinal)
            || n.StartsWith("_BodyBulletWound", System.StringComparison.Ordinal)
            || n.StartsWith("_Gore", System.StringComparison.Ordinal)
            || n.StartsWith("_Severed", System.StringComparison.Ordinal)
            || n.StartsWith("_PoppedHelmet", System.StringComparison.Ordinal))
        {
            return true;
        }
        return col.GetComponentInParent<GorePhysicsPiece>() != null
            || col.GetComponentInParent<EnemyHealth>() != null
            || col.GetComponentInParent<EnemyRagdollController>() != null
            || col.GetComponentInParent<EnemyAI>() != null
            || col.GetComponentInParent<EnemyGoreSystem>() != null
            || col.GetComponentInParent<EnemyHitbox>() != null
            || col.GetComponentInParent<EnemyWeaponSocket>() != null;
    }

    Vector3 GetSpreadDirection(Vector3 forward, Vector3 right, Vector3 up, float w, float h)
    {
        return forward + (right * Random.Range(-w, w)) + (up * Random.Range(-h, h));
    }

    void SetCooldown(float duration, bool isLeftHand)
    {
        if (isLeftHand) Next_Fire_Time_Left = Time.time + duration;
        else Next_Fire_Time_Right = Time.time + duration;
    }

    // --- SİLAH RELOAD KONTROLÜ (MERMİ DOLUYSA YAPILAMAZ) ---
    bool CanReloadGun(int gunID, bool isLeftHand)
    {
        if (gunID == 1) // Pistol
        {
            int current = isLeftHand ? Left_Current_Bullet_Pistol : Right_Current_Bullet_Pistol;
            return current < Max_Bullet_Pistol_Magazine && Total_Pistol_Ammo > 0;
        }
        else if (gunID == 2) // Shotgun
        {
            int current = isLeftHand ? Left_Current_Bullet_Shotgun : Right_Current_Bullet_Shotgun;
            return current < Max_Bullet_Shotgun_Magazine && Total_Shotgun_Ammo > 0;
        }
        else if (gunID == 3) // Rifle
        {
            int current = isLeftHand ? Left_Current_Bullet_Rifle : Right_Current_Bullet_Rifle;
            return current < Max_Bullet_Rifle_Magazine && Total_Rifle_Ammo > 0;
        }
        return false;
    }

    int GetCurrentMagAmmo(int gunID, bool isLeftHand)
    {
        if (gunID == 1) return isLeftHand ? Left_Current_Bullet_Pistol : Right_Current_Bullet_Pistol;
        if (gunID == 2) return isLeftHand ? Left_Current_Bullet_Shotgun : Right_Current_Bullet_Shotgun;
        if (gunID == 3) return isLeftHand ? Left_Current_Bullet_Rifle : Right_Current_Bullet_Rifle;
        return 0;
    }

    bool HasAmmoForFireInput(bool fire1, bool fire2)
    {
        if (Dual_Weapon_Mode)
        {
            if (fire1 && GetCurrentMagAmmo(Left_Gun_ID, true) > 0) return true;
            if (fire2 && GetCurrentMagAmmo(Right_Gun_ID, false) > 0) return true;
            return false;
        }
        return fire1 && GetCurrentMagAmmo(Right_Gun_ID, false) > 0;
    }

    public void CancelDualHandReload(bool isLeftHand, bool instantAnimStop = true)
    {
        if (isLeftHand)
        {
            if (_leftDualReloadCoroutine != null)
            {
                StopCoroutine(_leftDualReloadCoroutine);
                _leftDualReloadCoroutine = null;
            }
            _isLeftDualMagazineReloading = false;
            _isLeftDualShotgunReloading = false;
            _leftDualShotgunInterruptRequested = false;
            _leftDualShotgunFireQueued = false;

            if (Dual_Pistol != null)
            {
                WeaponMagazineReload pMag = Dual_Pistol.GetComponentInChildren<WeaponMagazineReload>(true);
                if (pMag != null) pMag.CancelReload();
            }
            if (Dual_Rifle != null)
            {
                WeaponMagazineReload rMag = Dual_Rifle.GetComponentInChildren<WeaponMagazineReload>(true);
                if (rMag != null) rMag.CancelReload();
            }

            if (Weapon_Anim_System != null)
            {
                Weapon_Anim_System.InterruptDualHandAction(true, smooth: !instantAnimStop);
            }

            Next_Fire_Time_Left = Mathf.Min(Next_Fire_Time_Left, Time.time);

            if (AudioSystem != null && !IsRightDualReloading && !isShotgunReloading && !isMagazineReloading)
            {
                AudioSystem.StopReloadAudio();
            }
        }
        else
        {
            if (_rightDualReloadCoroutine != null)
            {
                StopCoroutine(_rightDualReloadCoroutine);
                _rightDualReloadCoroutine = null;
            }
            _isRightDualMagazineReloading = false;
            _isRightDualShotgunReloading = false;
            _rightDualShotgunInterruptRequested = false;
            _rightDualShotgunFireQueued = false;

            if (Pistol != null)
            {
                WeaponMagazineReload pMag = Pistol.GetComponentInChildren<WeaponMagazineReload>(true);
                if (pMag != null) pMag.CancelReload();
            }
            if (Rifle != null)
            {
                WeaponMagazineReload rMag = Rifle.GetComponentInChildren<WeaponMagazineReload>(true);
                if (rMag != null) rMag.CancelReload();
            }

            if (Weapon_Anim_System != null)
            {
                Weapon_Anim_System.InterruptDualHandAction(false, smooth: !instantAnimStop);
            }

            Next_Fire_Time_Right = Mathf.Min(Next_Fire_Time_Right, Time.time);

            if (AudioSystem != null && !IsLeftDualReloading && !isShotgunReloading && !isMagazineReloading)
            {
                AudioSystem.StopReloadAudio();
            }
        }
    }

    /// <summary>
    /// Tabanca, Pompalı veya Tüfek için aktif tüm reload işlemlerini, kol animasyonunu,
    /// şarjör hareketini ve reload seslerini anında iptal eder.
    /// </summary>
    public void CancelAllReloads(bool instantAnimStop = true)
    {
        if (_dualTwoHandReloadCoroutine != null)
        {
            StopCoroutine(_dualTwoHandReloadCoroutine);
            _dualTwoHandReloadCoroutine = null;
        }
        bool wasInTempTwoHand = _dualTwoHandReloadInTempTwoHand;
        bool wasDualTwoHandActive = _isDualTwoHandReloadActive;
        _isDualTwoHandReloadActive = false;
        _dualTwoHandReloadInTempTwoHand = false;
        _dualTwoHandShotgunStepActive = false;
        _dualTwoHandShotgunInterruptRequested = false;
        _dualTwoHandShotgunFireQueuedLeft = false;
        _dualTwoHandShotgunFireQueuedRight = false;

        if (Pistol != null)
        {
            WeaponMagazineReload pMag = Pistol.GetComponentInChildren<WeaponMagazineReload>(true);
            if (pMag != null) pMag.CancelReload();
        }
        if (Rifle != null)
        {
            WeaponMagazineReload rMag = Rifle.GetComponentInChildren<WeaponMagazineReload>(true);
            if (rMag != null) rMag.CancelReload();
        }
        if (Dual_Pistol != null)
        {
            WeaponMagazineReload dpMag = Dual_Pistol.GetComponentInChildren<WeaponMagazineReload>(true);
            if (dpMag != null) dpMag.CancelReload();
        }
        if (Dual_Rifle != null)
        {
            WeaponMagazineReload drMag = Dual_Rifle.GetComponentInChildren<WeaponMagazineReload>(true);
            if (drMag != null) drMag.CancelReload();
        }

        if (shotgunReloadCoroutine != null)
        {
            StopCoroutine(shotgunReloadCoroutine);
            shotgunReloadCoroutine = null;
        }
        isShotgunReloading = false;
        _shotgunReloadInterruptRequested = false;
        _shotgunFireQueuedAfterReload = false;

        if (activeReloadCoroutine != null)
        {
            StopCoroutine(activeReloadCoroutine);
            activeReloadCoroutine = null;
        }
        isMagazineReloading = false;
        _requireShiftReleaseBeforeSprintCancel = false;

        CancelDualHandReload(false, instantAnimStop);
        CancelDualHandReload(true, instantAnimStop);

        bool exitedTempTwoHand = false;
        if (Dual_Weapon_Mode && (wasInTempTwoHand || wasDualTwoHandActive))
        {
            RestoreDualWeaponModelsVisual();
            if (wasInTempTwoHand && Weapon_Anim_System != null)
            {
                Weapon_Anim_System.ExitTemporaryTwoHandReload(Right_Gun_ID, Left_Gun_ID, playLeftEquip: false, playRightEquip: false);
                exitedTempTwoHand = true;
            }
        }

        Next_Reload_Time = Time.time;

        if (Weapon_Anim_System != null && (instantAnimStop || !exitedTempTwoHand))
        {
            Weapon_Anim_System.InterruptAction(smooth: !instantAnimStop);
        }

        if (AudioSystem != null)
        {
            AudioSystem.StopReloadAudio();
        }

        Next_Fire_Time_Right = Mathf.Min(Next_Fire_Time_Right, Time.time);
        Next_Fire_Time_Left = Mathf.Min(Next_Fire_Time_Left, Time.time);
    }

    // --- RELOAD SİSTEMİ (DOLUYKEN ENGELLEMELİ & ZAMANLI & ÇİFT EL BAĞIMSIZ) ---
    void HandleReload()
    {
        if (Dual_Weapon_Mode)
        {
            if (IsReloading || Time.time < Next_Reload_Time) return;
            if (Weapon_Anim_System != null
                && (Weapon_Anim_System.IsDualHandActionLocked(false) || Weapon_Anim_System.IsDualHandActionLocked(true)))
            {
                return;
            }

            bool canReloadRightDual = CanReloadGun(Right_Gun_ID, false);
            bool canReloadLeftDual = CanReloadGun(Left_Gun_ID, true);
            if (!canReloadRightDual && !canReloadLeftDual) return;

            if (_dualTwoHandReloadCoroutine != null) StopCoroutine(_dualTwoHandReloadCoroutine);
            _dualTwoHandReloadCoroutine = StartCoroutine(DualTwoHandReloadRoutine(canReloadRightDual, canReloadLeftDual, isTestOverride: false));
            Next_Reload_Time = Time.time + 0.05f;
            NotifyReloadStarted();
            return;
        }

        // 1. Zaten reload yapılıyorsa tekrar basılmasını engelle
        if (IsReloading || Time.time < Next_Reload_Time) return;
        if (Weapon_Anim_System != null && Weapon_Anim_System.IsTwoHandActionLocked) return;

        // 2. Mermi silahın içinde tam doluyken veya yedek mermi yokken reload YAPMA (Her silah tipi için geçerli)
        bool canReloadRight = CanReloadGun(Right_Gun_ID, false);
        if (!canReloadRight)
        {
            return;
        }

        // Pompalı için çok aşamalı tek tek fişek doldurma mantığı (Tekli Mod)
        if (Right_Gun_ID == 2)
        {
            if (shotgunReloadCoroutine != null) StopCoroutine(shotgunReloadCoroutine);
            shotgunReloadCoroutine = StartCoroutine(ShotgunReloadRoutine());
            NotifyReloadStarted();
            return;
        }

        float reloadDuration = Right_Gun_ID == 1 ? Pistol_Reload_Duration : Rifle_Reload_Duration;

        if (activeReloadCoroutine != null) StopCoroutine(activeReloadCoroutine);
        activeReloadCoroutine = StartCoroutine(MagazineReloadRoutine(true, false, Right_Gun_ID, Left_Gun_ID, reloadDuration));
        NotifyReloadStarted();
    }

    public void TriggerDualTwoHandReloadForTest(bool reloadRight, bool reloadLeft)
    {
        if (Is_Dead || !Dual_Weapon_Mode) return;
        if (!reloadRight && !reloadLeft) return;

        CancelAllReloads(instantAnimStop: false);
        _dualTwoHandReloadCoroutine = StartCoroutine(DualTwoHandReloadRoutine(reloadRight, reloadLeft, isTestOverride: true));
        Next_Reload_Time = Time.time + 0.05f;
        NotifyReloadStarted();
    }

    private void SetWeaponModelsForTemporaryTwoHandReload(int twoHandGunId, bool isLeftHand = false)
    {
        if (isLeftHand)
        {
            if (Pistol != null) Pistol.SetActive(false);
            if (Shotgun != null) Shotgun.SetActive(false);
            if (Rifle != null) Rifle.SetActive(false);

            if (Dual_Pistol != null) Dual_Pistol.SetActive(twoHandGunId == 1);
            if (Dual_Shotgun != null) Dual_Shotgun.SetActive(twoHandGunId == 2);
            if (Dual_Rifle != null) Dual_Rifle.SetActive(twoHandGunId == 3);
        }
        else
        {
            if (Pistol != null) Pistol.SetActive(twoHandGunId == 1);
            if (Shotgun != null) Shotgun.SetActive(twoHandGunId == 2);
            if (Rifle != null) Rifle.SetActive(twoHandGunId == 3);

            if (Dual_Pistol != null) Dual_Pistol.SetActive(false);
            if (Dual_Shotgun != null) Dual_Shotgun.SetActive(false);
            if (Dual_Rifle != null) Dual_Rifle.SetActive(false);
        }
    }

    private void SetLeftDualWeaponsActive(bool active)
    {
        if (Dual_Pistol != null) Dual_Pistol.SetActive(active && Dual_Weapon_Mode && Left_Gun_ID == 1);
        if (Dual_Shotgun != null) Dual_Shotgun.SetActive(active && Dual_Weapon_Mode && Left_Gun_ID == 2);
        if (Dual_Rifle != null) Dual_Rifle.SetActive(active && Dual_Weapon_Mode && Left_Gun_ID == 3);
    }

    private void RestoreDualWeaponModelsVisual()
    {
        if (Pistol != null) Pistol.SetActive(Right_Gun_ID == 1);
        if (Shotgun != null) Shotgun.SetActive(Right_Gun_ID == 2);
        if (Rifle != null) Rifle.SetActive(Right_Gun_ID == 3);

        SetLeftDualWeaponsActive(true);
    }

    private void TriggerTwoHandMagazineReloadForGun(int gunID, float duration, bool isLeftHand = false)
    {
        if (gunID == 2) return;
        GameObject weaponObj = isLeftHand
            ? (gunID == 1 ? Dual_Pistol : (gunID == 3 ? Dual_Rifle : null))
            : (gunID == 1 ? Pistol : (gunID == 3 ? Rifle : null));
        if (weaponObj == null) return;

        WeaponMagazineReload magReload = weaponObj.GetComponentInChildren<WeaponMagazineReload>(true);
        if (magReload == null)
        {
            magReload = weaponObj.AddComponent<WeaponMagazineReload>();
        }
        magReload.isPistol = (gunID == 1);
        magReload.mirrorHorizontalX = isLeftHand;
        magReload.useLeftTwoHandFinalPistolTrack = (gunID == 1 && isLeftHand);
        magReload.StartReload(duration);
    }

    private IEnumerator DualTwoHandReloadRoutine(bool doRight, bool doLeft, bool isTestOverride)
    {
        _isDualTwoHandReloadActive = true;
        _dualTwoHandReloadInTempTwoHand = false;
        _dualTwoHandShotgunStepActive = false;
        _dualTwoHandShotgunInterruptRequested = false;
        _dualTwoHandShotgunFireQueuedLeft = false;
        _dualTwoHandShotgunFireQueuedRight = false;

        float equipMult = Weapon_Anim_System != null ? Mathf.Max(0.25f, Weapon_Anim_System.dualReloadEquipSpeedMultiplier) : 1.65f;

        if (doRight)
        {
            // 1. Sol eldeki silah anında gizlenir (unequip yok) ve sağ silah yumuşak geçişle 2 elli reload'a başlar
            _dualTwoHandReloadInTempTwoHand = true;
            SetWeaponModelsForTemporaryTwoHandReload(Right_Gun_ID);
            Weapon_Anim_System?.EnterTemporaryTwoHandReload(Right_Gun_ID, blendDuration: 0.13f);

            IEnumerator rightStep = RunTwoHandReloadStepForDual(isLeftTarget: false, Right_Gun_ID, isTestOverride);
            while (rightStep.MoveNext()) yield return rightStep.Current;

            bool continueToLeft = doLeft
                && !_dualTwoHandShotgunInterruptRequested
                && (isTestOverride || CanReloadGun(Left_Gun_ID, true));

            if (continueToLeft)
            {
                // Sağ silah reload bitince idle'a dönmeden anında kaybolsun (CS tarzı) ve sol silah hemen 2 elli reload'a başlasın
                _dualTwoHandReloadInTempTwoHand = true;
                SetWeaponModelsForTemporaryTwoHandReload(Left_Gun_ID, isLeftHand: true);
                Weapon_Anim_System?.EnterTemporaryTwoHandReload(Left_Gun_ID, blendDuration: 0.10f, mirroredForLeftHand: true);

                IEnumerator leftStep = RunTwoHandReloadStepForDual(isLeftTarget: true, Left_Gun_ID, isTestOverride);
                while (leftStep.MoveNext()) yield return leftStep.Current;

                // Dual moda dön & sağ silahı kamera sarsıntısız yumuşak Equip ile geri kaldır
                _dualTwoHandReloadInTempTwoHand = false;
                RestoreDualWeaponModelsVisual();
                Weapon_Anim_System?.ExitTemporaryTwoHandReload(Right_Gun_ID, Left_Gun_ID, playLeftEquip: false, playRightEquip: true, equipSpeedMultiplier: equipMult, blendDuration: 0.14f, suppressEquipCameraShake: true, holdExitPose: true);
                float eDurR = Weapon_Anim_System != null ? Weapon_Anim_System.GetDualHandEquipDuration(false, equipMult) : 0f;
                if (eDurR > 0.01f) yield return new WaitForSeconds(eDurR);
            }
            else
            {
                // Dual moda dön & sol silahı kamera sarsıntısız yumuşak Equip ile geri kaldır
                _dualTwoHandReloadInTempTwoHand = false;
                RestoreDualWeaponModelsVisual();
                Weapon_Anim_System?.ExitTemporaryTwoHandReload(Right_Gun_ID, Left_Gun_ID, playLeftEquip: true, playRightEquip: false, equipSpeedMultiplier: equipMult, blendDuration: 0.14f, suppressEquipCameraShake: true, holdExitPose: true);
                float eDurL = Weapon_Anim_System != null ? Weapon_Anim_System.GetDualHandEquipDuration(true, equipMult) : 0f;
                if (eDurL > 0.01f) yield return new WaitForSeconds(eDurL);
            }
        }
        else if (doLeft)
        {
            // Sağ silah anında gizlenir (unequip yok) ve sol silah yumuşak geçişle kendi sol elinde 2 elli reload'a başlar
            _dualTwoHandReloadInTempTwoHand = true;
            SetWeaponModelsForTemporaryTwoHandReload(Left_Gun_ID, isLeftHand: true);
            Weapon_Anim_System?.EnterTemporaryTwoHandReload(Left_Gun_ID, blendDuration: 0.13f, mirroredForLeftHand: true);

            IEnumerator leftStep = RunTwoHandReloadStepForDual(isLeftTarget: true, Left_Gun_ID, isTestOverride);
            while (leftStep.MoveNext()) yield return leftStep.Current;

            // Dual moda dön & sağ silahı kamera sarsıntısız yumuşak Equip ile geri kaldır
            _dualTwoHandReloadInTempTwoHand = false;
            RestoreDualWeaponModelsVisual();
            Weapon_Anim_System?.ExitTemporaryTwoHandReload(Right_Gun_ID, Left_Gun_ID, playLeftEquip: false, playRightEquip: true, equipSpeedMultiplier: equipMult, blendDuration: 0.14f, suppressEquipCameraShake: true, holdExitPose: true);
            float eDurR = Weapon_Anim_System != null ? Weapon_Anim_System.GetDualHandEquipDuration(false, equipMult) : 0f;
            if (eDurR > 0.01f) yield return new WaitForSeconds(eDurR);
        }

        bool queuedLeft = _dualTwoHandShotgunFireQueuedLeft;
        bool queuedRight = _dualTwoHandShotgunFireQueuedRight;
        _isDualTwoHandReloadActive = false;
        _dualTwoHandReloadInTempTwoHand = false;
        _dualTwoHandShotgunStepActive = false;
        _dualTwoHandShotgunInterruptRequested = false;
        _dualTwoHandShotgunFireQueuedLeft = false;
        _dualTwoHandShotgunFireQueuedRight = false;
        _dualTwoHandReloadCoroutine = null;
        Next_Reload_Time = Time.time + 0.05f;

        if (!Is_Dead
            && Dual_Weapon_Mode
            && !WeaponWallAvoidance.IsWeaponBlockedStatic
            && Cursor.lockState == CursorLockMode.Locked
            && Time.timeScale > 0.0001f)
        {
            if (queuedLeft && GetCurrentMagAmmo(Left_Gun_ID, true) > 0)
            {
                Next_Fire_Time_Left = Time.time;
                InterruptSprint();
                if (Left_Gun_ID == 1) Fire_Pistol(true);
                else if (Left_Gun_ID == 2) Fire_Shotgun(true);
                else if (Left_Gun_ID == 3) Fire_Rifle(true);
            }
            if (queuedRight && GetCurrentMagAmmo(Right_Gun_ID, false) > 0)
            {
                Next_Fire_Time_Right = Time.time;
                InterruptSprint();
                if (Right_Gun_ID == 1) Fire_Pistol(false);
                else if (Right_Gun_ID == 2) Fire_Shotgun(false);
                else if (Right_Gun_ID == 3) Fire_Rifle(false);
            }
        }
    }

    private IEnumerator RunTwoHandReloadStepForDual(bool isLeftTarget, int gunId, bool isTestOverride)
    {
        if (gunId == 2)
        {
            _dualTwoHandShotgunStepActive = true;
            _dualTwoHandShotgunInterruptRequested = false;

            if (Weapon_Anim_System != null)
            {
                Weapon_Anim_System.PlayShotgunPrepBefore();
            }
            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.ShotgunPrep);
            }

            float prepBeforeTime = Weapon_Anim_System != null ? Weapon_Anim_System.GetShotgunPrepBeforeDuration() : 0.13f;
            yield return new WaitForSeconds(prepBeforeTime);

            bool insertedAny = false;
            while ((isLeftTarget ? Left_Current_Bullet_Shotgun : Right_Current_Bullet_Shotgun) < Max_Bullet_Shotgun_Magazine && Total_Shotgun_Ammo > 0)
            {
                int currentMag = isLeftTarget ? Left_Current_Bullet_Shotgun : Right_Current_Bullet_Shotgun;
                if (_dualTwoHandShotgunInterruptRequested && currentMag > 0)
                    break;

                if (Weapon_Anim_System != null)
                {
                    Weapon_Anim_System.PlayShotgunReloadInsert();
                }

                float insertTime = Weapon_Anim_System != null ? Weapon_Anim_System.GetShotgunInsertDuration() : 0.17f;
                yield return new WaitForSeconds(insertTime * 0.65f);

                AudioSystem?.PlayShotgunInsert();
                if (CameraShake.Instance != null)
                {
                    CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.ShotgunShellInsert);
                }

                if (Total_Shotgun_Ammo > 0)
                {
                    if (isLeftTarget) Left_Current_Bullet_Shotgun++;
                    else Right_Current_Bullet_Shotgun++;
                    Total_Shotgun_Ammo--;
                    insertedAny = true;
                    UpdateAllAmmoUI();
                }

                float remaining = insertTime * 0.35f;
                if (remaining > 0f)
                {
                    yield return new WaitForSeconds(remaining);
                }

                if (_dualTwoHandShotgunInterruptRequested)
                    break;
            }

            // Test butonuna dolu şarjörle basılırsa en az 1 görsel fişek animasyonu oynat
            if (isTestOverride && !insertedAny)
            {
                if (Weapon_Anim_System != null) Weapon_Anim_System.PlayShotgunReloadInsert();
                float insertTime = Weapon_Anim_System != null ? Weapon_Anim_System.GetShotgunInsertDuration() : 0.17f;
                yield return new WaitForSeconds(insertTime * 0.65f);
                AudioSystem?.PlayShotgunInsert();
                float remaining = insertTime * 0.35f;
                if (remaining > 0f) yield return new WaitForSeconds(remaining);
            }

            if (Weapon_Anim_System != null)
            {
                Weapon_Anim_System.PlayShotgunPrepAfter();
            }
            AudioSystem?.PlayShotgunPump();
            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.ShotgunPump);
            }

            float prepAfterTime = Weapon_Anim_System != null ? Weapon_Anim_System.GetShotgunPrepAfterDuration() : 0.31f;
            yield return new WaitForSeconds(prepAfterTime);
            _dualTwoHandShotgunStepActive = false;
            yield break;
        }

        float reloadDuration = gunId == 1
            ? (isLeftTarget ? Left_TwoHand_Pistol_Reload_Duration : Pistol_Reload_Duration)
            : Rifle_Reload_Duration;
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.PlayReloadWithDuration(reloadDuration);
        }
        TriggerTwoHandMagazineReloadForGun(gunId, reloadDuration, isLeftTarget);

        float elapsed = 0f;
        while (elapsed < reloadDuration)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (isLeftTarget)
        {
            if (gunId == 1) ReloadSingleMagazine(ref Left_Current_Bullet_Pistol, ref Total_Pistol_Ammo, Max_Bullet_Pistol_Magazine);
            else if (gunId == 3) ReloadSingleMagazine(ref Left_Current_Bullet_Rifle, ref Total_Rifle_Ammo, Max_Bullet_Rifle_Magazine);
        }
        else
        {
            if (gunId == 1) ReloadSingleMagazine(ref Right_Current_Bullet_Pistol, ref Total_Pistol_Ammo, Max_Bullet_Pistol_Magazine);
            else if (gunId == 3) ReloadSingleMagazine(ref Right_Current_Bullet_Rifle, ref Total_Rifle_Ammo, Max_Bullet_Rifle_Magazine);
        }
        UpdateAllAmmoUI();
    }

    IEnumerator DualMagazineReloadRoutine(bool isLeftHand, int gunId, float duration)
    {
        if (isLeftHand) _isLeftDualMagazineReloading = true;
        else _isRightDualMagazineReloading = true;

        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.PlayDualHandReloadWithDuration(isLeftHand, duration);
        }

        TriggerMagazineReload(gunId, isLeftHand, duration);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (isLeftHand)
        {
            if (gunId == 1) ReloadSingleMagazine(ref Left_Current_Bullet_Pistol, ref Total_Pistol_Ammo, Max_Bullet_Pistol_Magazine);
            else if (gunId == 2) ReloadSingleMagazine(ref Left_Current_Bullet_Shotgun, ref Total_Shotgun_Ammo, Max_Bullet_Shotgun_Magazine);
            else if (gunId == 3) ReloadSingleMagazine(ref Left_Current_Bullet_Rifle, ref Total_Rifle_Ammo, Max_Bullet_Rifle_Magazine);
            _isLeftDualMagazineReloading = false;
            _leftDualReloadCoroutine = null;
        }
        else
        {
            if (gunId == 1) ReloadSingleMagazine(ref Right_Current_Bullet_Pistol, ref Total_Pistol_Ammo, Max_Bullet_Pistol_Magazine);
            else if (gunId == 2) ReloadSingleMagazine(ref Right_Current_Bullet_Shotgun, ref Total_Shotgun_Ammo, Max_Bullet_Shotgun_Magazine);
            else if (gunId == 3) ReloadSingleMagazine(ref Right_Current_Bullet_Rifle, ref Total_Rifle_Ammo, Max_Bullet_Rifle_Magazine);
            _isRightDualMagazineReloading = false;
            _rightDualReloadCoroutine = null;
        }

        UpdateAllAmmoUI();
    }

    IEnumerator DualShotgunReloadRoutine(bool isLeftHand)
    {
        if (isLeftHand)
        {
            _isLeftDualShotgunReloading = true;
            _leftDualShotgunInterruptRequested = false;
            _leftDualShotgunFireQueued = false;
        }
        else
        {
            _isRightDualShotgunReloading = true;
            _rightDualShotgunInterruptRequested = false;
            _rightDualShotgunFireQueued = false;
        }

        // 1. Hazırlık (PrepBefore)
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.PlayDualShotgunPrepBefore(isLeftHand);
        }
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.ShotgunPrep);
        }

        float prepBeforeTime = Weapon_Anim_System != null ? Weapon_Anim_System.GetDualShotgunPrepBeforeDuration(isLeftHand) : 0.17f;
        yield return new WaitForSeconds(prepBeforeTime);

        // 2. Fişekleri teker teker doldur (o elin tuşuna basılırsa mevcut fişek + PrepAfter bitince ateş eder)
        while ((isLeftHand ? Left_Current_Bullet_Shotgun : Right_Current_Bullet_Shotgun) < Max_Bullet_Shotgun_Magazine && Total_Shotgun_Ammo > 0)
        {
            bool interruptRequested = isLeftHand ? _leftDualShotgunInterruptRequested : _rightDualShotgunInterruptRequested;
            int currentMag = isLeftHand ? Left_Current_Bullet_Shotgun : Right_Current_Bullet_Shotgun;
            if (interruptRequested && currentMag > 0)
                break;

            if (Weapon_Anim_System != null)
            {
                Weapon_Anim_System.PlayDualShotgunReloadInsert(isLeftHand);
            }

            float insertTime = Weapon_Anim_System != null ? Weapon_Anim_System.GetDualShotgunInsertDuration(isLeftHand) : 0.45f;

            yield return new WaitForSeconds(insertTime * 0.65f);

            if (AudioSystem != null) AudioSystem.PlayShotgunInsert();
            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.ShotgunShellInsert);
            }

            if (Total_Shotgun_Ammo > 0)
            {
                if (isLeftHand) Left_Current_Bullet_Shotgun++;
                else Right_Current_Bullet_Shotgun++;
                Total_Shotgun_Ammo--;
                UpdateAllAmmoUI();
            }

            float remaining = insertTime * 0.35f;
            if (remaining > 0f)
            {
                yield return new WaitForSeconds(remaining);
            }

            interruptRequested = isLeftHand ? _leftDualShotgunInterruptRequested : _rightDualShotgunInterruptRequested;
            if (interruptRequested)
                break;
        }

        // 3. Pompalama / çıkış hazırlığı (PrepAfter)
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.PlayDualShotgunPrepAfter(isLeftHand);
        }
        if (AudioSystem != null) AudioSystem.PlayShotgunPump();
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.ShotgunPump);
        }

        float prepAfterTime = Weapon_Anim_System != null ? Weapon_Anim_System.GetDualShotgunPrepAfterDuration(isLeftHand) : 0.25f;
        yield return new WaitForSeconds(prepAfterTime);

        bool fireNow;
        if (isLeftHand)
        {
            fireNow = _leftDualShotgunFireQueued;
            _isLeftDualShotgunReloading = false;
            _leftDualShotgunInterruptRequested = false;
            _leftDualShotgunFireQueued = false;
            _leftDualReloadCoroutine = null;
        }
        else
        {
            fireNow = _rightDualShotgunFireQueued;
            _isRightDualShotgunReloading = false;
            _rightDualShotgunInterruptRequested = false;
            _rightDualShotgunFireQueued = false;
            _rightDualReloadCoroutine = null;
        }

        int finalMag = isLeftHand ? Left_Current_Bullet_Shotgun : Right_Current_Bullet_Shotgun;
        int activeHandGun = isLeftHand ? Left_Gun_ID : Right_Gun_ID;

        if (fireNow
            && !Is_Dead
            && Dual_Weapon_Mode
            && activeHandGun == 2
            && finalMag > 0
            && !WeaponWallAvoidance.IsWeaponBlockedStatic
            && Cursor.lockState == CursorLockMode.Locked
            && Time.timeScale > 0.0001f)
        {
            if (isLeftHand) Next_Fire_Time_Left = Time.time;
            else Next_Fire_Time_Right = Time.time;
            InterruptSprint();
            Fire_Shotgun(isLeftHand);
        }
    }

    IEnumerator MagazineReloadRoutine(bool reloadRight, bool reloadLeft, int rightGunId, int leftGunId, float duration)
    {
        isMagazineReloading = true;

        if (Weapon_Anim_System != null)
        {
            if (Dual_Weapon_Mode)
            {
                Weapon_Anim_System.PlayDualReloadWithDuration(reloadRight, reloadLeft, duration);
            }
            else
            {
                Weapon_Anim_System.PlayReloadWithDuration(duration);
            }
        }

        if (reloadRight) TriggerMagazineReload(rightGunId, false, duration);
        if (reloadLeft) TriggerMagazineReload(leftGunId, true, duration);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (reloadLeft)
        {
            if (leftGunId == 1) ReloadSingleMagazine(ref Left_Current_Bullet_Pistol, ref Total_Pistol_Ammo, Max_Bullet_Pistol_Magazine);
            else if (leftGunId == 2) ReloadSingleMagazine(ref Left_Current_Bullet_Shotgun, ref Total_Shotgun_Ammo, Max_Bullet_Shotgun_Magazine);
            else if (leftGunId == 3) ReloadSingleMagazine(ref Left_Current_Bullet_Rifle, ref Total_Rifle_Ammo, Max_Bullet_Rifle_Magazine);
        }

        if (reloadRight)
        {
            if (rightGunId == 1) ReloadSingleMagazine(ref Right_Current_Bullet_Pistol, ref Total_Pistol_Ammo, Max_Bullet_Pistol_Magazine);
            else if (rightGunId == 2) ReloadSingleMagazine(ref Right_Current_Bullet_Shotgun, ref Total_Shotgun_Ammo, Max_Bullet_Shotgun_Magazine);
            else if (rightGunId == 3) ReloadSingleMagazine(ref Right_Current_Bullet_Rifle, ref Total_Rifle_Ammo, Max_Bullet_Rifle_Magazine);
        }

        UpdateAllAmmoUI();
        isMagazineReloading = false;
        activeReloadCoroutine = null;
        Next_Reload_Time = Time.time + 0.05f;
    }

    // --- ÇOK AŞAMALI TEK TEK FİŞEK DOLDURMA (SHOTGUN) ---
    IEnumerator ShotgunReloadRoutine()
    {
        isShotgunReloading = true;
        _shotgunReloadInterruptRequested = false;
        _shotgunFireQueuedAfterReload = false;

        // 1. Doldurma hazırlığı (Preparation Before)
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.PlayShotgunPrepBefore();
        }
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.ShotgunPrep);
        }

        float prepBeforeTime = Weapon_Anim_System != null ? Weapon_Anim_System.GetShotgunPrepBeforeDuration() : 0.13f;
        yield return new WaitForSeconds(prepBeforeTime);

        // 2. Fişekleri teker teker doldur (sol tık istendiyse mevcut fişek yerleştirme bitince dur)
        while (Right_Current_Bullet_Shotgun < Max_Bullet_Shotgun_Magazine && Total_Shotgun_Ammo > 0)
        {
            if (_shotgunReloadInterruptRequested && Right_Current_Bullet_Shotgun > 0)
                break;

            if (Weapon_Anim_System != null)
            {
                Weapon_Anim_System.PlayShotgunReloadInsert();
            }

            float insertTime = Weapon_Anim_System != null ? Weapon_Anim_System.GetShotgunInsertDuration() : 0.17f;

            // Fişeğin namlu tüpüne oturduğu an (~%65 süre)
            yield return new WaitForSeconds(insertTime * 0.65f);

            AudioSystem?.PlayShotgunInsert();
            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.ShotgunShellInsert);
            }
            Right_Current_Bullet_Shotgun++;
            Total_Shotgun_Ammo--;
            UpdateAllAmmoUI();

            // Kalan yerleştirme animasyonu süresi
            float remaining = insertTime * 0.35f;
            if (remaining > 0f)
            {
                yield return new WaitForSeconds(remaining);
            }

            if (_shotgunReloadInterruptRequested)
                break;
        }

        // 3. Pompalama ve hazırlık (Preparation After / Tüfeği koyma animasyonu)
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.PlayShotgunPrepAfter();
        }
        AudioSystem?.PlayShotgunPump();
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.ShotgunPump);
        }

        float prepAfterTime = Weapon_Anim_System != null ? Weapon_Anim_System.GetShotgunPrepAfterDuration() : 0.31f;
        yield return new WaitForSeconds(prepAfterTime);

        isShotgunReloading = false;
        shotgunReloadCoroutine = null;

        bool fireNow = _shotgunFireQueuedAfterReload;
        _shotgunReloadInterruptRequested = false;
        _shotgunFireQueuedAfterReload = false;

        if (fireNow
            && !Is_Dead
            && !Dual_Weapon_Mode
            && Right_Gun_ID == 2
            && Right_Current_Bullet_Shotgun > 0
            && !WeaponWallAvoidance.IsWeaponBlockedStatic
            && Cursor.lockState == CursorLockMode.Locked
            && Time.timeScale > 0.0001f)
        {
            Next_Fire_Time_Right = Time.time;
            InterruptSprint();
            Fire_Shotgun(false);
        }
    }

    void InterruptShotgunReload()
    {
        if (!isShotgunReloading) return;
        CancelAllReloads(instantAnimStop: true);
    }

    void TriggerMagazineReload(int gunID, bool isLeftHand, float duration)
    {
        // Pompalı için kutu şarjör yok; çift el animasyonlu silahlarda şarjör .blend klibiyle hareket eder
        if (gunID == 2) return;
        if (Dual_Weapon_Mode && Weapon_Anim_System != null && Weapon_Anim_System.IsDualWeaponAnimated(isLeftHand))
        {
            return;
        }

        GameObject weaponObj = null;
        if (isLeftHand)
        {
            if (gunID == 1) weaponObj = Dual_Pistol;
            else if (gunID == 3) weaponObj = Dual_Rifle;
        }
        else
        {
            if (gunID == 1) weaponObj = Pistol;
            else if (gunID == 3) weaponObj = Rifle;
        }

        if (weaponObj != null)
        {
            var magReload = weaponObj.GetComponentInChildren<WeaponMagazineReload>(true);
            if (magReload == null)
            {
                magReload = weaponObj.AddComponent<WeaponMagazineReload>();
            }
            magReload.useLeftTwoHandFinalPistolTrack = false;
            magReload.StartReload(duration);
        }
    }

    bool ReloadSingleMagazine(ref int current, ref int total, int max)
    {
        if (current >= max || total <= 0) return false;

        int needed = max - current;

        if (total >= needed)
        {
            total -= needed;
            current += needed;
        }
        else
        {
            current += total;
            total = 0;
        }

        return true;
    }

    // --- GÖRSEL VE UI GÜNCELLEME ---
    void RefreshWeaponState(bool cancelAllReloads = true)
    {
        if (cancelAllReloads)
        {
            CancelAllReloads(instantAnimStop: false);
        }

        // 1. SİLAH MODELLERİNİ AÇ/KAPA (SADECE SEÇİLEN SİLAH GÖZÜKÜR, DİĞERLERİ ANINDA KAPANIR)
        Transform searchRoot = Camera.main != null ? Camera.main.transform : transform;
        if (Pistol == null || Shotgun == null || Rifle == null || Shotgun.name.Contains("ShotGun_F"))
        {
            Transform[] all = searchRoot.GetComponentsInChildren<Transform>(true);
            foreach (var t in all)
            {
                if (Pistol == null && t.name == "Pistol_L") Pistol = t.gameObject;
                if ((Shotgun == null || Shotgun.name.Contains("ShotGun_F")) && (t.name == "ShotGun_C" || t.name == "Shotgun_C")) Shotgun = t.gameObject;
                if (Rifle == null && t.name == "AK74") Rifle = t.gameObject;
            }
        }

        if (Pistol != null) Pistol.SetActive(Right_Gun_ID == 1);
        if (Shotgun != null) Shotgun.SetActive(Right_Gun_ID == 2);
        if (Rifle != null) Rifle.SetActive(Right_Gun_ID == 3);

        if (Dual_Pistol != null) Dual_Pistol.SetActive(Dual_Weapon_Mode && Left_Gun_ID == 1);
        if (Dual_Shotgun != null) Dual_Shotgun.SetActive(Dual_Weapon_Mode && Left_Gun_ID == 2);
        if (Dual_Rifle != null) Dual_Rifle.SetActive(Dual_Weapon_Mode && Left_Gun_ID == 3);

        // 2. UI İKONLARINI AÇ/KAPA
        if (Left_Pistol_Image != null) Left_Pistol_Image.SetActive(false);
        if (Right_Pistol_Image != null) Right_Pistol_Image.SetActive(false);
        if (Left_Rifle_Image != null) Left_Rifle_Image.SetActive(false);
        if (Right_Rifle_Image != null) Right_Rifle_Image.SetActive(false);
        if (Left_Shotgun_Image != null) Left_Shotgun_Image.SetActive(false);
        if (Right_Shotgun_Image != null) Right_Shotgun_Image.SetActive(false);

        // Sağ Tarafı Aç
        if (Right_Gun_ID == 1 && Right_Pistol_Image != null) Right_Pistol_Image.SetActive(true);
        else if (Right_Gun_ID == 2 && Right_Shotgun_Image != null) Right_Shotgun_Image.SetActive(true);
        else if (Right_Gun_ID == 3 && Right_Rifle_Image != null) Right_Rifle_Image.SetActive(true);

        // Sol Tarafı Aç (Dual ise)
        if (Dual_Weapon_Mode)
        {
            if (Left_Gun_ID == 1 && Left_Pistol_Image != null) Left_Pistol_Image.SetActive(true);
            else if (Left_Gun_ID == 2 && Left_Shotgun_Image != null) Left_Shotgun_Image.SetActive(true);
            else if (Left_Gun_ID == 3 && Left_Rifle_Image != null) Left_Rifle_Image.SetActive(true);
        }

        UpdateAllAmmoUI();
    }

    void UpdateAllAmmoUI()
    {
        UpdateAmmoTmpIfChanged(Left_Pistol_Current, Left_Current_Bullet_Pistol, ref _prevLPistolCur);
        UpdateAmmoTmpIfChanged(Left_Pistol_Total, Total_Pistol_Ammo, ref _prevLPistolTot);

        UpdateAmmoTmpIfChanged(Right_Pistol_Current, Right_Current_Bullet_Pistol, ref _prevRPistolCur);
        UpdateAmmoTmpIfChanged(Right_Pistol_Total, Total_Pistol_Ammo, ref _prevRPistolTot);

        UpdateAmmoTmpIfChanged(Left_Rifle_Current, Left_Current_Bullet_Rifle, ref _prevLRifleCur);
        UpdateAmmoTmpIfChanged(Left_Rifle_Total, Total_Rifle_Ammo, ref _prevLRifleTot);

        UpdateAmmoTmpIfChanged(Right_Rifle_Current, Right_Current_Bullet_Rifle, ref _prevRRifleCur);
        UpdateAmmoTmpIfChanged(Right_Rifle_Total, Total_Rifle_Ammo, ref _prevRRifleTot);

        UpdateAmmoTmpIfChanged(Left_Shotgun_Current, Left_Current_Bullet_Shotgun, ref _prevLShotgunCur);
        UpdateAmmoTmpIfChanged(Left_Shotgun_Total, Total_Shotgun_Ammo, ref _prevLShotgunTot);

        UpdateAmmoTmpIfChanged(Right_Shotgun_Current, Right_Current_Bullet_Shotgun, ref _prevRShotgunCur);
        UpdateAmmoTmpIfChanged(Right_Shotgun_Total, Total_Shotgun_Ammo, ref _prevRShotgunTot);
    }

    private static void UpdateAmmoTmpIfChanged(TextMeshProUGUI tmp, int value, ref int prevValue)
    {
        if (tmp == null || prevValue == value) return;
        prevValue = value;
        tmp.SetText("{0}", value);
    }

    private void Image_Amount_Measurer(Image imageUI, float currentVal, float maxVal)
    {
        if (imageUI != null) imageUI.fillAmount = currentVal / maxVal;
    }

    public void SetInfiniteHealth(bool enabled)
    {
        infiniteHealth = enabled;
        if (enabled && !Is_Dead)
        {
            Current_Health = Max_Health;
            Image_Amount_Measurer(Health_Image, Current_Health, Max_Health);
        }
    }

    public void Heal(float amount)
    {
        if (Is_Dead || amount <= 0f) return;
        Current_Health = Mathf.Min(Max_Health, Current_Health + amount);
        Image_Amount_Measurer(Health_Image, Current_Health, Max_Health);
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, default);
    }

    public void TakeDamage(float amount, Vector3 hitDirection)
    {
        if (Is_Dead) return;
        if (infiniteHealth)
        {
            Current_Health = Max_Health;
            Image_Amount_Measurer(Health_Image, Current_Health, Max_Health);
            return;
        }
        Current_Health -= amount;
        if (Current_Health <= 0f)
        {
            Current_Health = 0f;
            Is_Dead = true;
            CancelAllReloads(instantAnimStop: true);
            if (Weapon_Anim_System != null) Weapon_Anim_System.ForceStopAllActionsOnDeath();
            AudioSystem?.StopReloadAudio();
            SlideController?.ForceStopOnDeath();
            KickController?.ForceStopOnDeath();
            WallAvoidance?.ForceStopOnDeath();
            ArmatureDepthUI?.ForceCloseOnDeath();
            CrosshairSystem?.ForceResetOnDeath();
            if (DualWieldWheelUI.Instance != null) DualWieldWheelUI.Instance.CancelAndClose();
        }
        Image_Amount_Measurer(Health_Image, Current_Health, Max_Health);
        CameraShake.Instance?.ShakeDamage(amount / 20f, hitDirection);
    }
}