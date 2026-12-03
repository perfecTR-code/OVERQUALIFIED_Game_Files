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
    public int Total_Pistol_Ammo = 30;
    public int Total_Rifle_Ammo = 900;
    public int Total_Shotgun_Ammo = 30;

    // ŞARJÖRDEKİ MERMİLER (SOL)
    public int Left_Current_Bullet_Pistol = 7;
    public int Left_Current_Bullet_Shotgun = 6;
    public int Left_Current_Bullet_Rifle = 30;

    // ŞARJÖRDEKİ MERMİLER (SAĞ)
    public int Right_Current_Bullet_Pistol = 7;
    public int Right_Current_Bullet_Shotgun = 6;
    public int Right_Current_Bullet_Rifle = 30;

    // KAPASİTE SINIRLARI
    public int Max_Bullet_Rifle_Magazine = 30;
    public int Max_Bullet_Pistol_Magazine = 7;
    public int Max_Bullet_Shotgun_Magazine = 6;

    // COOLDOWN SÜRELERİ
    public float Fire_Cooldown_Rifle = 0.065f; // Seri AK-74 otomatik atış aralığı (~923 RPM)
    public float Fire_Cooldown_Shotgun = 1.5f;
    public float Fire_Cooldown_Pistol = 0.25f; // Kullanıcı talebi: Tabanca animasyonu yarı hıza çekildi (0.25s)

    [Header("Reload Süreleri (Saniye)")]
    [Tooltip("Tabanca (Pistol) şarjör doldurma süresi (saniye). Animasyon, şarjör hareketi ve mermi dolumu bu süreye kilitlenir.")]
    [Range(0.5f, 5.0f)]
    public float Pistol_Reload_Duration = 2.08f;

    [Tooltip("Tüfek (Rifle / AK-74) şarjör doldurma süresi (saniye).")]
    [Range(0.5f, 5.0f)]
    public float Rifle_Reload_Duration = 1.40f;

    [Header("=== ÇİFT SİLAH (DUAL WIELD) ATEŞ & RELOAD SÜRELERİ ===")]
    public float Dual_Fire_Cooldown_Pistol = 0.15f;
    public float Dual_Fire_Cooldown_Shotgun = 1.5f;
    public float Dual_Fire_Cooldown_Rifle = 0.065f;
    public float Dual_Reload_Duration_Pistol = 1.8f;
    public float Dual_Reload_Duration_Shotgun = 1.6f;
    public float Dual_Reload_Duration_Rifle = 1.6f;

    // ZAMANLAYICILAR
    private float Next_Fire_Time_Right = 0f;
    private float Next_Fire_Time_Left = 0f;
    private float Next_Reload_Time = 0f;
    private Coroutine shotgunReloadCoroutine = null;
    private bool isShotgunReloading = false;
    private bool _shotgunReloadInterruptRequested = false;
    private bool _shotgunFireQueuedAfterReload = false;
    private Coroutine activeReloadCoroutine = null;
    private bool isMagazineReloading = false;

    public bool IsReloading => isMagazineReloading || isShotgunReloading;

    [Header("Koşu ve Ateş Dinamikleri (Sprint Mechanics)")]
    [Tooltip("Hızlı koşarken ateş edildikten sonra tekrar koşuya geçebilmek için toparlanma süresi (saniye)")]
    public float Sprint_Recovery_Cooldown = 0.35f;
    private bool _sprintInterruptedByFire = false;
    private float _nextSprintAllowedTime = 0f;

    /// <summary>
    /// Karakterin şu an hızlı koşu (sprint) yapmasına izin var mı?
    /// Ateş edildiğinde veya toparlanma süresinde false döner.
    /// </summary>
    public bool IsSprintAllowed
    {
        get
        {
            if (_sprintInterruptedByFire) return false;
            if (Time.time < _nextSprintAllowedTime) return false;
            return true;
        }
    }

    /// <summary>
    /// Koşuyu anında hem fiziksel hareket hızı hem animasyon olarak keser.
    /// </summary>
    public void InterruptSprint(float cooldown = -1f)
    {
        _sprintInterruptedByFire = true;
        _nextSprintAllowedTime = Time.time + (cooldown >= 0f ? cooldown : Sprint_Recovery_Cooldown);

        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.SetMovementState(PlayerMovementState.Walk);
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
    public PlayerWallRunController WallRunController;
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
        if (WallRunController == null)
        {
            WallRunController = GetComponent<PlayerWallRunController>() ?? PlayerWallRunController.Instance ?? gameObject.AddComponent<PlayerWallRunController>();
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
        if (WallRunController == null)
        {
            WallRunController = GetComponent<PlayerWallRunController>() ?? PlayerWallRunController.Instance ?? gameObject.AddComponent<PlayerWallRunController>();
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
                Destroy(magReload);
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

        CancelAllReloads(instantAnimStop: false);
        EnsureDualWeaponModels();
        SyncDualWeaponObjectsToAnimSystem();

        Left_Gun_ID = gunID;
        Dual_Weapon_Mode = true;
        RefreshWeaponState();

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

        CancelAllReloads(instantAnimStop: false);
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
                Weapon_Anim_System.SetMovementState(PlayerMovementState.Idle);
            }
            return;
        }

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        bool isMoving = (Mathf.Abs(h) > 0.05f || Mathf.Abs(v) > 0.05f);

        // Kullanıcı ateşe basıp koşuyu kestiğinde, Shift tuşuna YENİDEN basana kadar hızlı koşuya dönemez!
        if (Input.GetKeyDown(KeyCode.LeftShift))
        {
            if (Time.time >= _nextSprintAllowedTime)
            {
                _sprintInterruptedByFire = false;
            }
        }

        // Shift basılı mı ve toparlanma süresi doldu mu?
        bool isCrouchingLow = PlayerSlideController.IsCrouchingLow;
        bool shiftHeld = !isCrouchingLow && Input.GetKey(KeyCode.LeftShift);
        bool canSprint = isMoving && shiftHeld && IsSprintAllowed;

        PlayerMovementState moveState = PlayerMovementState.Idle;
        if (PlayerSlideController.IsSlidingActive)
        {
            moveState = PlayerMovementState.Idle;
        }
        else if (PlayerWallRunController.IsWallRunningActive)
        {
            moveState = IsSprintAllowed ? PlayerMovementState.Run : PlayerMovementState.Walk;
        }
        else if (isMoving)
        {
            moveState = canSprint ? PlayerMovementState.Run : PlayerMovementState.Walk;
        }

        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.SetMovementState(moveState);
        }
    }

    // --- INPUT VE SİLAH DEĞİŞİMİ ---
    void ChangeGunInput(int selectedID, bool forceRightHand = false)
    {
        CancelAllReloads(instantAnimStop: false);

        // Sol el TAB radyal çarkıyla seçildiği için 1-2-3 her zaman ana (Sağ) eli değiştirir
        Right_Gun_ID = selectedID;

        RefreshWeaponState();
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

    public void SwitchToWeaponForTest(int gunID)
    {
        ChangeGunInput(gunID, forceRightHand: true);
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

    public void RefillPistolAmmoForTest(int reserveAmount = 120)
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

        // Reload sırasında ateş edilmez ve reload iptal edilemez.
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

        // SOL TIK (FIRE 1)
        // Dual modda Sol Eli, Tekli modda Sağ Eli (Ana silahı) ateşler
        if (fire1Held || fire1Pressed)
        {
            if (Dual_Weapon_Mode) TryFireWeapon(Left_Gun_ID, true); // Sol El
            else TryFireWeapon(Right_Gun_ID, false); // Sağ El
        }

        // SAĞ TIK (FIRE 2) - Sadece Dual Mod
        if (Dual_Weapon_Mode)
        {
            if (fire2Held || fire2Pressed)
            {
                TryFireWeapon(Right_Gun_ID, false); // Sağ El
            }
        }
    }

    void TryFireWeapon(int gunID, bool isLeftHand)
    {
        bool isAutomatic = (gunID == 3); // Sadece Rifle otomatiktir

        int mouseBtn = (!Dual_Weapon_Mode || isLeftHand) ? 0 : 1;

        // Tuşa basıldı mı? (Otomatikse GetMouseButton, değilse GetMouseButtonDown — Ctrl asla ateş etmez)
        bool trigger = isAutomatic ? Input.GetMouseButton(mouseBtn) : Input.GetMouseButtonDown(mouseBtn);

        if (!trigger) return;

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
        if (isLeftHand)
        {
            if (Left_Current_Bullet_Pistol <= 0)
            {
                AudioSystem?.PlayDryFire(1);
                return;
            }
            Left_Current_Bullet_Pistol--;
        }
        else
        {
            if (Right_Current_Bullet_Pistol <= 0)
            {
                AudioSystem?.PlayDryFire(1);
                return;
            }
            Right_Current_Bullet_Pistol--;
        }

        AudioSystem?.PlayFire(1, isLeftHand);
        (VFXManager ?? WeaponVFXManager.Instance)?.TriggerMuzzleFlash(1, isLeftHand);
        GetAimRayAndAxes(out Vector3 pistolOrigin, out Vector3 pistolForward, out _, out _);
        DamageResult pistolHit = PerformRaycast(pistolOrigin, pistolForward, 1);
        EnemyCombatManager.NotifyGunshot(transform.position);
        if (pistolHit.didHit)
        {
            CombatFeedbackUI.Instance?.NotifyHit(pistolHit.isHeadshot, pistolHit.killed, pistolHit.healedPlayer);
        }
        CameraShake.Instance?.ShakePistol(isLeftHand);
        (CrosshairSystem ?? DynamicCrosshairSystem.Instance)?.NotifyFire(1);
        SetCooldown(Dual_Weapon_Mode ? Dual_Fire_Cooldown_Pistol : Fire_Cooldown_Pistol, isLeftHand);
        UpdateAllAmmoUI();
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.PlayFire(isLeftHand);
        }
        // Sürgü animasyonunu tetikle (çift el animasyonlu silahlarda sürgü kendi .blend klibinden gelir)
        bool dualSlideAnimated = Weapon_Anim_System != null && Weapon_Anim_System.IsDualWeaponAnimated(isLeftHand);
        if (!dualSlideAnimated)
        {
            if (isLeftHand && Dual_Pistol != null)
            {
                var leftSlide = Dual_Pistol.GetComponentInChildren<PistolSlide>(true);
                if (leftSlide != null) leftSlide.Fire();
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
            Left_Current_Bullet_Rifle--;
        }
        else
        {
            if (Right_Current_Bullet_Rifle <= 0)
            {
                AudioSystem?.PlayDryFire(3);
                return;
            }
            Right_Current_Bullet_Rifle--;
        }

        AudioSystem?.PlayFire(3, isLeftHand);
        (VFXManager ?? WeaponVFXManager.Instance)?.TriggerMuzzleFlash(3, isLeftHand);
        GetAimRayAndAxes(out Vector3 rifleOrigin, out Vector3 rifleForward, out Vector3 rifleRight, out Vector3 rifleUp);
        Vector3 spreadDir = GetSpreadDirection(rifleForward, rifleRight, rifleUp, 0.02f, 0.02f);
        DamageResult rifleHit = PerformRaycast(rifleOrigin, spreadDir, 3);
        EnemyCombatManager.NotifyGunshot(transform.position);
        if (rifleHit.didHit)
        {
            CombatFeedbackUI.Instance?.NotifyHit(rifleHit.isHeadshot, rifleHit.killed, rifleHit.healedPlayer);
        }
        CameraShake.Instance?.ShakeRifle(isLeftHand);
        (CrosshairSystem ?? DynamicCrosshairSystem.Instance)?.NotifyFire(3);
        SetCooldown(Dual_Weapon_Mode ? Dual_Fire_Cooldown_Rifle : Fire_Cooldown_Rifle, isLeftHand);
        UpdateAllAmmoUI();
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.PlayFire(isLeftHand);
        }
    }

    void Fire_Shotgun(bool isLeftHand)
    {
        if (isLeftHand)
        {
            if (Left_Current_Bullet_Shotgun <= 0)
            {
                AudioSystem?.PlayDryFire(2);
                return;
            }
            Left_Current_Bullet_Shotgun--;
        }
        else
        {
            if (Right_Current_Bullet_Shotgun <= 0)
            {
                AudioSystem?.PlayDryFire(2);
                return;
            }
            Right_Current_Bullet_Shotgun--;
        }

        AudioSystem?.PlayFire(2, isLeftHand);
        (VFXManager ?? WeaponVFXManager.Instance)?.TriggerMuzzleFlash(2, isLeftHand);
        GetAimRayAndAxes(out Vector3 sgOrigin, out Vector3 sgForward, out Vector3 sgRight, out Vector3 sgUp);
        bool anyHit = false;
        bool anyHeadshot = false;
        bool anyKill = false;
        bool anyCloseKill = false;
        for (int i = 0; i < Pellet_Count; i++)
        {
            Vector3 spreadDir = GetSpreadDirection(sgForward, sgRight, sgUp, Spread_Width, Spread_Height);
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
        SetCooldown(Dual_Weapon_Mode ? Dual_Fire_Cooldown_Shotgun : Fire_Cooldown_Shotgun, isLeftHand);
        UpdateAllAmmoUI();
        if (Weapon_Anim_System != null)
        {
            Weapon_Anim_System.PlayFire(isLeftHand);
        }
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
            Debug.DrawLine(origin, closestHit.point, gunType == 2 ? Color.red : Color.yellow, 0.1f);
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

            Debug.DrawLine(origin, closestHit.point, gunType == 2 ? Color.red : Color.yellow, 0.1f);
            AudioSystem?.PlayImpact(closestHit.point, closestHit.normal, closestHit.collider);
            return default;
        }

        Rigidbody hitRb = closestHit.collider.GetComponent<Rigidbody>();
        if (hitRb != null) hitRb.AddForceAtPosition(normDir * pushForce, closestHit.point);

        Color c = (gunType == 2) ? Color.red : Color.yellow;
        Debug.DrawLine(origin, closestHit.point, c, 0.1f);

        AudioSystem?.PlayImpact(closestHit.point, closestHit.normal, closestHit.collider);
        (VFXManager ?? WeaponVFXManager.Instance)?.TriggerImpact(closestHit.point, closestHit.normal, closestHit.collider, gunType);
        return default;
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

    /// <summary>
    /// Tabanca, Pompalı veya Tüfek için aktif tüm reload işlemlerini, kol animasyonunu,
    /// şarjör hareketini ve reload seslerini anında iptal eder.
    /// </summary>
    public void CancelAllReloads(bool instantAnimStop = true)
    {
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

        Next_Reload_Time = Time.time;

        Weapon_Anim_System?.InterruptAction(smooth: !instantAnimStop);

        Pistol?.GetComponentInChildren<WeaponMagazineReload>(true)?.CancelReload();
        Rifle?.GetComponentInChildren<WeaponMagazineReload>(true)?.CancelReload();
        Dual_Pistol?.GetComponentInChildren<WeaponMagazineReload>(true)?.CancelReload();
        Dual_Rifle?.GetComponentInChildren<WeaponMagazineReload>(true)?.CancelReload();

        AudioSystem?.StopReloadAudio();

        Next_Fire_Time_Right = Mathf.Min(Next_Fire_Time_Right, Time.time);
        Next_Fire_Time_Left = Mathf.Min(Next_Fire_Time_Left, Time.time);
    }

    // --- RELOAD SİSTEMİ (DOLUYKEN ENGELLEMELİ & ZAMANLI) ---
    void HandleReload()
    {
        // 1. Zaten reload yapılıyorsa tekrar basılmasını engelle
        if (IsReloading || Time.time < Next_Reload_Time) return;

        // 2. Mermi silahın içinde tam doluyken veya yedek mermi yokken reload YAPMA (Her silah tipi için geçerli)
        bool canReloadRight = CanReloadGun(Right_Gun_ID, false);
        bool canReloadLeft = Dual_Weapon_Mode && CanReloadGun(Left_Gun_ID, true);

        // Her iki eldeki silah da doluysa hiçbir şey yapma ve animasyona girme!
        if (!canReloadRight && !canReloadLeft)
        {
            return;
        }

        // Pompalı için çok aşamalı tek tek fişek doldurma mantığı (Tekli Mod)
        if (!Dual_Weapon_Mode && Right_Gun_ID == 2)
        {
            if (shotgunReloadCoroutine != null) StopCoroutine(shotgunReloadCoroutine);
            shotgunReloadCoroutine = StartCoroutine(ShotgunReloadRoutine());
            return;
        }

        float reloadDuration;
        if (!Dual_Weapon_Mode && Right_Gun_ID == 1)
        {
            reloadDuration = Pistol_Reload_Duration;
        }
        else if (!Dual_Weapon_Mode && Right_Gun_ID == 3)
        {
            reloadDuration = Rifle_Reload_Duration;
        }
        else
        {
            float rightDur = canReloadRight ? GetDualReloadDuration(Right_Gun_ID) : 0f;
            float leftDur = canReloadLeft ? GetDualReloadDuration(Left_Gun_ID) : 0f;
            reloadDuration = Mathf.Max(0.25f, Mathf.Max(rightDur, leftDur));
        }

        if (activeReloadCoroutine != null) StopCoroutine(activeReloadCoroutine);
        activeReloadCoroutine = StartCoroutine(MagazineReloadRoutine(canReloadRight, canReloadLeft, Right_Gun_ID, Left_Gun_ID, reloadDuration));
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
    void RefreshWeaponState()
    {
        CancelAllReloads(instantAnimStop: false);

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

        // Fazlalık ShotGun_F objesi varsa kesinlikle kapalı tut
        if (searchRoot != null)
        {
            foreach (var t in searchRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "ShotGun_F" || t.name == "Shotgun_F")
                {
                    t.gameObject.SetActive(false);
                }
            }
        }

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
        // Null check yaparak tüm UI'ı güncelle
        if (Left_Pistol_Current) Left_Pistol_Current.text = Left_Current_Bullet_Pistol.ToString();
        if (Left_Pistol_Total) Left_Pistol_Total.text = Total_Pistol_Ammo.ToString();

        if (Right_Pistol_Current) Right_Pistol_Current.text = Right_Current_Bullet_Pistol.ToString();
        if (Right_Pistol_Total) Right_Pistol_Total.text = Total_Pistol_Ammo.ToString();

        if (Left_Rifle_Current) Left_Rifle_Current.text = Left_Current_Bullet_Rifle.ToString();
        if (Left_Rifle_Total) Left_Rifle_Total.text = Total_Rifle_Ammo.ToString();

        if (Right_Rifle_Current) Right_Rifle_Current.text = Right_Current_Bullet_Rifle.ToString();
        if (Right_Rifle_Total) Right_Rifle_Total.text = Total_Rifle_Ammo.ToString();

        if (Left_Shotgun_Current) Left_Shotgun_Current.text = Left_Current_Bullet_Shotgun.ToString();
        if (Left_Shotgun_Total) Left_Shotgun_Total.text = Total_Shotgun_Ammo.ToString();

        if (Right_Shotgun_Current) Right_Shotgun_Current.text = Right_Current_Bullet_Shotgun.ToString();
        if (Right_Shotgun_Total) Right_Shotgun_Total.text = Total_Shotgun_Ammo.ToString();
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
            AudioSystem?.StopReloadAudio();
            SlideController?.ForceStopOnDeath();
            WallRunController?.ForceStopOnDeath();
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