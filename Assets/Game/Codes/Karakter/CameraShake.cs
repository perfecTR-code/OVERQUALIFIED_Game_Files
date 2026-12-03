using UnityEngine;

/// <summary>
/// Call of Duty Tarzı Geri Tepme ve Sarsıntı Şablonu (Gun Recoil & Camera Shake Profile)
/// Her silah için açısal (Pitch/Yaw/Roll), konumsal (X/Y/Z), yay dinamikleri (Snappiness/Return),
/// titreşim (Trauma) ve FOV patlama şoku parametrelerini Inspector'dan canlı ayarlamayı sağlar.
/// </summary>
[System.Serializable]
public class GunRecoilProfile
{
    [Header("Açısal Geri Tepme (Rotational Recoil - Derece)")]
    [Tooltip("Yukarı namlu şahlanması (Pitch: Pozitif = Yukarı şahlanma)")]
    public float pitchKick = 2.4f;

    [Tooltip("Yatay namlu sapması aralığı (Yaw: X = En çok sola sapma, Y = En çok sağa sapma)")]
    public Vector2 yawKickRange = new Vector2(-0.5f, 0.5f);

    [Tooltip("Bileğin/namlunun yana burkulma açısı (Roll tilt: Pozitif = Sağa, Negatif = Sola yatış)")]
    public float rollKick = 0.8f;

    [Header("Konumsal Geri Tepme (Positional Recoil - Metre)")]
    [Tooltip("Omuza vuran geriye tepme mesafesi (Z ekseni: Pozitif = Geriye itiş)")]
    public float backwardKickZ = 0.03f;

    [Tooltip("Dikey sekme mesafesi (Y ekseni: Pozitif = Yukarı sıçrama)")]
    public float verticalKickY = 0.004f;

    [Tooltip("Yanal kayma mesafesi (X ekseni: Sağa/Sola hafif deplasman)")]
    public float horizontalKickX = 0.002f;

    [Header("Call of Duty Yay Dinamikleri (Spring Physics)")]
    [Tooltip("Geri tepmenin tepe noktasına fırlama hızı (Snappiness: Yüksek değer = Çok sert, ani ve tok vuruş)")]
    [Range(10f, 80f)]
    public float snappiness = 42f;

    [Tooltip("Silahın tekrar nişan noktasına toparlanma hızı (Return Speed: Yüksek değer = Hızlı toparlanma)")]
    [Range(5f, 50f)]
    public float returnSpeed = 22f;

    [Header("Titreşim & Hava Basıncı (Trauma & FOV Concussion)")]
    [Tooltip("Namlu patlamasının Perlin gürültüsü titreşimi (0..1)")]
    [Range(0f, 1f)]
    public float traumaAmount = 0.2f;

    [Tooltip("Patlama anındaki anlık FOV hava şoku (Negatif = Namlu patlamasıyla ani zoom şoku)")]
    public float concussiveFOVKick = -0.5f;

    public GunRecoilProfile() { }

    public GunRecoilProfile(float pitch, Vector2 yaw, float roll, float kickZ, float kickY, float trauma, float fovKick, float snap, float ret)
    {
        pitchKick = pitch;
        yawKickRange = yaw;
        rollKick = roll;
        backwardKickZ = kickZ;
        verticalKickY = kickY;
        horizontalKickX = 0.002f;
        traumaAmount = trauma;
        concussiveFOVKick = fovKick;
        snappiness = snap;
        returnSpeed = ret;
    }
}

/// <summary>
/// Silah bazlı yürüyüş / koşu kafa sallantısı (Head Bobbing) ve yana yatış profili.
/// Tabanca, Pompalı ve Tüfek için ayrı frekans, konumsal/açısal salınım ve FOV tepkisi sunar.
/// </summary>
[System.Serializable]
public class CameraHeadBobProfile
{
    public string weaponName = "Weapon";

    [Header("=== GENEL ===")]
    [Tooltip("Bu silaha özel kamera sallantısı genel güç çarpanı")]
    [Range(0f, 2.5f)]
    public float overallMultiplier = 1.0f;

    [Tooltip("Durduğunda sallantının sönümlenme yumuşaklığı")]
    [Range(3f, 25f)]
    public float bobDamping = 12f;

    [Tooltip("A/D yan adım atarken kameranın yana yatma açısı (Derece)")]
    [Range(0f, 6f)]
    public float strafeRoll = 1.30f;

    [Header("=== YÜRÜYÜŞ (WALK) ===")]
    [Tooltip("Yürüyüş adım hızı (frekans)")]
    [Range(3f, 20f)]
    public float walkFrequency = 9.6f;

    [Tooltip("Yürürken yatay salınım genliği (Metre)")]
    [Range(0f, 0.12f)]
    public float walkPosX = 0.022f;

    [Tooltip("Yürürken dikey adım çöküşü genliği (Metre)")]
    [Range(0f, 0.12f)]
    public float walkPosY = 0.030f;

    [Tooltip("Yürürken adımla birlikte kamera roll yatışı (Derece)")]
    [Range(0f, 6f)]
    public float walkRoll = 0.90f;

    [Tooltip("Yürürken yukarı/aşağı kafa sallama açısı (Pitch - Derece)")]
    [Range(0f, 4f)]
    public float walkPitch = 0.48f;

    [Header("=== KOŞU (SPRINT) ===")]
    [Tooltip("Koşu adım hızı (frekans)")]
    [Range(5f, 26f)]
    public float sprintFrequency = 14.2f;

    [Tooltip("Koşarken yatay salınım genliği (Metre)")]
    [Range(0f, 0.18f)]
    public float sprintPosX = 0.044f;

    [Tooltip("Koşarken dikey adım çöküşü genliği (Metre)")]
    [Range(0f, 0.18f)]
    public float sprintPosY = 0.060f;

    [Tooltip("Koşarken adımla birlikte kamera roll yatışı (Derece)")]
    [Range(0f, 10f)]
    public float sprintRoll = 2.20f;

    [Tooltip("Koşarken yukarı/aşağı kafa sallama açısı (Pitch - Derece)")]
    [Range(0f, 6f)]
    public float sprintPitch = 1.20f;

    [Tooltip("Koşarken omuz hareketine bağlı hafif yatay sapma (Yaw - Derece)")]
    [Range(0f, 4f)]
    public float sprintYaw = 0.55f;

    public CameraHeadBobProfile Clone()
    {
        return (CameraHeadBobProfile)MemberwiseClone();
    }

    public bool IsUninitializedZero()
    {
        return string.IsNullOrEmpty(weaponName)
               && walkFrequency <= 0.01f
               && sprintFrequency <= 0.01f
               && bobDamping <= 0.01f;
    }

    public static CameraHeadBobProfile CreateIdealPistol()
    {
        return new CameraHeadBobProfile
        {
            weaponName = "Tabanca (Pistol)",
            overallMultiplier = 1.0f,
            bobDamping = 14f,
            strafeRoll = 1.40f,
            walkFrequency = 10.5f,
            walkPosX = 0.018f,
            walkPosY = 0.024f,
            walkRoll = 0.70f,
            walkPitch = 0.35f,
            sprintFrequency = 15.2f,
            sprintPosX = 0.036f,
            sprintPosY = 0.048f,
            sprintRoll = 1.75f,
            sprintPitch = 0.90f,
            sprintYaw = 0.40f
        };
    }

    public static CameraHeadBobProfile CreateIdealShotgun()
    {
        return new CameraHeadBobProfile
        {
            weaponName = "Pompali (Shotgun)",
            overallMultiplier = 1.15f,
            bobDamping = 10f,
            strafeRoll = 1.10f,
            walkFrequency = 8.6f,
            walkPosX = 0.026f,
            walkPosY = 0.036f,
            walkRoll = 1.15f,
            walkPitch = 0.65f,
            sprintFrequency = 13.0f,
            sprintPosX = 0.052f,
            sprintPosY = 0.072f,
            sprintRoll = 2.75f,
            sprintPitch = 1.55f,
            sprintYaw = 0.75f
        };
    }

    public static CameraHeadBobProfile CreateIdealRifle()
    {
        return new CameraHeadBobProfile
        {
            weaponName = "Tufek (AK-74)",
            overallMultiplier = 1.0f,
            bobDamping = 12f,
            strafeRoll = 1.30f,
            walkFrequency = 9.6f,
            walkPosX = 0.022f,
            walkPosY = 0.030f,
            walkRoll = 0.90f,
            walkPitch = 0.48f,
            sprintFrequency = 14.2f,
            sprintPosX = 0.044f,
            sprintPosY = 0.060f,
            sprintRoll = 2.20f,
            sprintPitch = 1.20f,
            sprintYaw = 0.55f
        };
    }

    public static CameraHeadBobProfile CreateIdealForGun(int gunId)
    {
        if (gunId == 2) return CreateIdealShotgun();
        if (gunId == 3) return CreateIdealRifle();
        return CreateIdealPistol();
    }

    public static CameraHeadBobProfile CreateCinematicForGun(int gunId)
    {
        CameraHeadBobProfile p = CreateIdealForGun(gunId);
        p.overallMultiplier = Mathf.Clamp(p.overallMultiplier * 1.35f, 0f, 2.5f);
        p.walkPosX = Mathf.Clamp(p.walkPosX * 1.35f, 0f, 0.12f);
        p.walkPosY = Mathf.Clamp(p.walkPosY * 1.35f, 0f, 0.12f);
        p.walkRoll = Mathf.Clamp(p.walkRoll * 1.35f, 0f, 6f);
        p.walkPitch = Mathf.Clamp(p.walkPitch * 1.35f, 0f, 4f);
        p.sprintPosX = Mathf.Clamp(p.sprintPosX * 1.35f, 0f, 0.18f);
        p.sprintPosY = Mathf.Clamp(p.sprintPosY * 1.35f, 0f, 0.18f);
        p.sprintRoll = Mathf.Clamp(p.sprintRoll * 1.35f, 0f, 10f);
        p.sprintPitch = Mathf.Clamp(p.sprintPitch * 1.35f, 0f, 6f);
        p.sprintYaw = Mathf.Clamp(p.sprintYaw * 1.35f, 0f, 4f);
        p.strafeRoll = Mathf.Clamp(p.strafeRoll * 1.35f, 0f, 6f);
        p.bobDamping = Mathf.Clamp(p.bobDamping * 0.85f, 3f, 25f);
        return p;
    }

    public static CameraHeadBobProfile CreateSubtleForGun(int gunId)
    {
        CameraHeadBobProfile p = CreateIdealForGun(gunId);
        p.overallMultiplier = Mathf.Clamp(p.overallMultiplier * 0.55f, 0f, 2.5f);
        p.walkRoll = Mathf.Clamp(p.walkRoll * 0.60f, 0f, 6f);
        p.walkPitch = Mathf.Clamp(p.walkPitch * 0.60f, 0f, 4f);
        p.sprintRoll = Mathf.Clamp(p.sprintRoll * 0.60f, 0f, 10f);
        p.sprintPitch = Mathf.Clamp(p.sprintPitch * 0.60f, 0f, 6f);
        p.sprintYaw = Mathf.Clamp(p.sprintYaw * 0.60f, 0f, 4f);
        p.strafeRoll = Mathf.Clamp(p.strafeRoll * 0.50f, 0f, 6f);
        p.bobDamping = Mathf.Clamp(p.bobDamping * 1.25f, 3f, 25f);
        return p;
    }
}

/// <summary>
/// FPS Kamera Efektleri ve Sarsıntı Yöneticisi (Camera Shake & Screen FX)
/// Perlin noise trauma sarsıntısı, Call of Duty tarzı yaylı geri tepme (Snappy kick & smooth return),
/// yürüyüş/koşma kafa sallantısı (Lissajous Head Bobbing), dinamik FOV ve hasar görsel efektlerini
/// LateUpdate'te pürüzsüzce kameraya katmanlar halinde uygular.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    public enum ReloadImpulseType
    {
        PistolMagOut,
        PistolMagIn,
        PistolRack,
        RifleMagOut,
        RifleMagIn,
        RifleRack,
        ShotgunPrep,
        ShotgunShellInsert,
        ShotgunPump
    }

    [Header("=== RELOAD KAMERA TİTREŞİMİ (CoD TARZI) ===")]
    [Tooltip("Reload mekanik aşamalarında (şarjör çıkarma/takma, sürgü/pompa) kameraya mikro sarsıntı uygula")]
    public bool enableReloadCameraShake = true;

    [Tooltip("Reload kamera sarsıntı şiddeti çarpanı")]
    [Range(0f, 2.5f)]
    public float reloadShakeIntensity = 1.0f;

    [Header("=== CALL OF DUTY SİLAH GERİ TEPME ŞABLONLARI (PRESETS) ===")]
    [Tooltip("Tabanca (Pistol) için geri tepme, açı ve yay ayarları")]
    public GunRecoilProfile tabancaProfili = new GunRecoilProfile(
        pitch: 2.4f,
        yaw: new Vector2(-0.4f, 0.4f),
        roll: 0.9f,
        kickZ: 0.028f,
        kickY: 0.003f,
        trauma: 0.18f,
        fovKick: -0.4f,
        snap: 45f,
        ret: 26f
    );

    [Tooltip("Pompalı (Shotgun) için tok, sert, omuza vuran ağır geri tepme ve hava şoku")]
    public GunRecoilProfile pompaliProfili = new GunRecoilProfile(
        pitch: 7.2f,
        yaw: new Vector2(-1.5f, 1.5f),
        roll: 2.2f,
        kickZ: 0.095f,
        kickY: 0.014f,
        trauma: 0.65f,
        fovKick: -2.2f,
        snap: 48f,
        ret: 18f
    );

    [Tooltip("Otomatik Tüfek / AK-47 (Rifle) için ritmik, seri tırmanış ve yaylanma ayarları")]
    public GunRecoilProfile tufekProfili = new GunRecoilProfile(
        pitch: 1.55f,
        yaw: new Vector2(-0.65f, 0.65f),
        roll: 0.5f,
        kickZ: 0.022f,
        kickY: 0.002f,
        trauma: 0.15f,
        fovKick: -0.3f,
        snap: 40f,
        ret: 22f
    );

    [Tooltip("Hasar alındığında yönlü / sarsıcı flinch darbesi ayarları")]
    public GunRecoilProfile hasarProfili = new GunRecoilProfile(
        pitch: 4.0f,
        yaw: new Vector2(-3.0f, 3.0f),
        roll: 4.0f,
        kickZ: 0.040f,
        kickY: 0.010f,
        trauma: 0.45f,
        fovKick: 0.0f,
        snap: 38f,
        ret: 16f
    );

    [Header("=== GENEL TİTREŞİM AYARLARI (PERLIN NOISE TRAUMA) ===")]
    [Tooltip("Titreşimin sönümlenme hızı")]
    [Range(1f, 10f)]
    public float traumaDecay = 3.5f;

    [Tooltip("Perlin gürültüsünün frekansı (Titreşim hızı)")]
    public float traumaFrequency = 24f;

    [Tooltip("Trauma non-linear üstel gücü (2 = karesi, COD tarzı organik his)")]
    public float traumaPower = 2f;

    [Tooltip("Maksimum açısal sapma limiti (Derece: Pitch, Yaw, Roll)")]
    public Vector3 maxAngularOffset = new Vector3(8f, 5f, 4f);

    [Tooltip("Maksimum konumsal sapma limiti (Metre: X, Y, Z)")]
    public Vector3 maxPositionalOffset = new Vector3(0.035f, 0.035f, 0.06f);

    [Header("=== KAFA SALLANTISI (SİLAH BAZLI HEAD BOBBING) ===")]
    [Tooltip("Yürürken ve koşarken kafa sallantısını aktif et")]
    public bool enableHeadBob = true;

    [Tooltip("Tabanca (Pistol) taşırken kamera yürüyüş/koşu sallantısı")]
    public CameraHeadBobProfile tabancaBobProfili = CameraHeadBobProfile.CreateIdealPistol();

    [Tooltip("Pompalı (Shotgun) taşırken kamera yürüyüş/koşu sallantısı")]
    public CameraHeadBobProfile pompaliBobProfili = CameraHeadBobProfile.CreateIdealShotgun();

    [Tooltip("Tüfek (AK-74) taşırken kamera yürüyüş/koşu sallantısı")]
    public CameraHeadBobProfile tufekBobProfili = CameraHeadBobProfile.CreateIdealRifle();

    [HideInInspector, Tooltip("Eski yürüyüş adım frekansı (geriye dönük uyumluluk)")]
    public float walkBobSpeed = 9.5f;

    [HideInInspector, Tooltip("Eski koşma adım frekansı (geriye dönük uyumluluk)")]
    public float sprintBobSpeed = 14f;

    [HideInInspector, Tooltip("Eski yürüyüş sallantı genliği")]
    public Vector3 walkBobAmount = new Vector3(0.012f, 0.016f, 0f);

    [HideInInspector, Tooltip("Eski koşma sallantı genliği")]
    public Vector3 sprintBobAmount = new Vector3(0.022f, 0.035f, 0f);

    [HideInInspector, Tooltip("Eski yürüyüş roll açısı")]
    public float walkTiltRoll = 0.45f;

    [HideInInspector, Tooltip("Eski koşma roll açısı")]
    public float sprintTiltRoll = 1.1f;

    [HideInInspector, Tooltip("Eski kafa sallantısı sönümlenme hızı")]
    public float bobDamping = 12f;

    [Header("=== DİNAMİK FOV & EKRAN EFEKTLERİ ===")]
    [Tooltip("Koşarken ve ateş ederken dinamik FOV değişimini aktif et")]
    public bool enableDynamicFOV = true;

    [Tooltip("Temel görüş açısı (Base FOV - varsayılan 75)")]
    [Range(45f, 105f)]
    public float baseFOV = 75f;

    [Tooltip("Koşarken FOV genişleme miktarı (derece)")]
    public float sprintFOVOffset = 6.0f;

    [Tooltip("FOV geçiş yumuşatma hızı")]
    public float fovTransitionSpeed = 10f;

    [Tooltip("Hasar alındığında ekran kırmızı parlamasını aktif et")]
    public bool enableDamageFlash = true;

    [Tooltip("Hasar ekran parlaması rengi")]
    public Color damageFlashColor = new Color(0.85f, 0.04f, 0.04f, 0.45f);

    [Tooltip("Hasar parlamasının sönümlenme hızı")]
    public float flashFadeSpeed = 3.2f;

    [Tooltip("Can kritik seviyeye indiğinde kenarlarda nabız gibi atan vinyet")]
    public bool enableLowHealthVignette = true;

    [Tooltip("Düşük can eşiği (0..1)")]
    [Range(0.1f, 0.5f)]
    public float lowHealthThreshold = 0.30f;

    [Tooltip("Düşük can vinyet rengi")]
    public Color lowHealthColor = new Color(0.75f, 0.02f, 0.02f, 0.38f);

    [Tooltip("Düşük can nabız atış hızı")]
    public float heartbeatSpeed = 5.0f;

    [Tooltip("Zaman yavaşlatma (Slow-Mo) sinematik kenar vinyet rengi")]
    public Color slowMoVignetteColor = new Color(0.08f, 0.42f, 0.72f, 0.36f);

    public Vector3 ExternalPosOffset { get; set; }
    public Vector3 ExternalRotOffset { get; set; }
    public float SlideFOVOffset { get; set; }
    public float SlowMoFOVOffset { get; set; }
    public bool SuppressHeadBob { get; set; }
    public bool SuppressSprintFOV { get; set; }
    public float SlowMoVignetteIntensity { get; set; }
    public Vector3 WallRunPosOffset { get; set; }
    public Vector3 WallRunRotOffset { get; set; }
    public float WallRunFOVOffset { get; set; }
    public Vector3 KickPosOffset { get; set; }
    public Vector3 KickRotOffset { get; set; }
    public float KickFOVOffset { get; set; }
    public bool SuppressHeadBobByWallRun { get; set; }

    // --- Dahili Durum Değişkenleri ---
    private float trauma = 0f;

    // Yaylı açısal geri tepme (Pitch, Yaw, Roll)
    private Vector3 currentRecoilRot = Vector3.zero;
    private Vector3 targetRecoilRot = Vector3.zero;
    private float activeSnappiness = 42f;
    private float activeReturnSpeed = 22f;

    // Yaylı konumsal geri tepme (X, Y, Z)
    private Vector3 currentRecoilPos = Vector3.zero;
    private Vector3 targetRecoilPos = Vector3.zero;

    // CoD Reload yaylı kamera mikro darbeleri
    private Vector3 _reloadTargetRot = Vector3.zero;
    private Vector3 _reloadCurrentRot = Vector3.zero;
    private Vector3 _reloadTargetPos = Vector3.zero;
    private Vector3 _reloadCurrentPos = Vector3.zero;

    // Kafa sallantısı durumu
    private float bobTimer = 0f;
    private float bobSprintBlend = 0f;
    private Vector3 currentBobPos = Vector3.zero;
    private Vector3 currentBobRot = Vector3.zero;

    // Dinamik FOV
    private Camera targetCamera;
    private float targetConcussiveFOV = 0f;
    private float currentConcussiveFOV = 0f;

    // Screen FX & Vinyet
    private float currentFlashAlpha = 0f;
    private Texture2D vignetteTexture;

    // Karakter referansları
    private Player1 cachedPlayer;
    private Rigidbody cachedRigidbody;
    private KarakterKontroluDuzeltilmis cachedMoveController;
    private PlayerSlideController cachedSlideController;

    public Vector3 InitialLocalPos => initialLocalPos;
    private FPSCamera cachedFPSCamera;
    private Vector3 initialLocalPos;
    private float seed;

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

        EnsureBobProfilesInitialized();

        targetCamera = GetComponent<Camera>();
        cachedFPSCamera = GetComponent<FPSCamera>();
        if (targetCamera != null)
        {
            if (cachedFPSCamera != null)
            {
                baseFOV = cachedFPSCamera.fieldOfView;
            }
            targetCamera.fieldOfView = baseFOV;
        }

        initialLocalPos = transform.localPosition;
        seed = Random.value * 1000f;

        cachedPlayer = GetComponentInParent<Player1>();
        cachedRigidbody = GetComponentInParent<Rigidbody>();
        cachedMoveController = GetComponentInParent<KarakterKontroluDuzeltilmis>();
        cachedSlideController = GetComponentInParent<PlayerSlideController>();

        GenerateVignetteTexture();
    }

    private void OnValidate()
    {
        EnsureBobProfilesInitialized();
        if (targetCamera == null) targetCamera = GetComponent<Camera>();
        if (targetCamera != null)
        {
            targetCamera.fieldOfView = baseFOV;
        }
        FPSCamera fpsCam = GetComponent<FPSCamera>();
        if (fpsCam != null)
        {
            fpsCam.fieldOfView = baseFOV;
        }
    }

    public void EnsureBobProfilesInitialized()
    {
        if (tabancaBobProfili == null || tabancaBobProfili.IsUninitializedZero())
            tabancaBobProfili = CameraHeadBobProfile.CreateIdealPistol();
        if (pompaliBobProfili == null || pompaliBobProfili.IsUninitializedZero())
            pompaliBobProfili = CameraHeadBobProfile.CreateIdealShotgun();
        if (tufekBobProfili == null || tufekBobProfili.IsUninitializedZero())
            tufekBobProfili = CameraHeadBobProfile.CreateIdealRifle();
    }

    public CameraHeadBobProfile GetBobProfile(int gunId)
    {
        EnsureBobProfilesInitialized();
        if (gunId == 2) return pompaliBobProfili;
        if (gunId == 3) return tufekBobProfili;
        return tabancaBobProfili;
    }

    public void SetBobProfile(int gunId, CameraHeadBobProfile profile)
    {
        if (profile == null) return;
        if (gunId == 2) pompaliBobProfili = profile;
        else if (gunId == 3) tufekBobProfili = profile;
        else tabancaBobProfili = profile;
    }

    public void ResetBobProfilesToIdeal()
    {
        tabancaBobProfili = CameraHeadBobProfile.CreateIdealPistol();
        pompaliBobProfili = CameraHeadBobProfile.CreateIdealShotgun();
        tufekBobProfili = CameraHeadBobProfile.CreateIdealRifle();
    }

    public void SetBaseFOV(float newFov)
    {
        baseFOV = Mathf.Clamp(newFov, 45f, 105f);
        if (cachedFPSCamera == null) cachedFPSCamera = GetComponent<FPSCamera>();
        if (cachedFPSCamera != null)
        {
            cachedFPSCamera.fieldOfView = baseFOV;
        }
        if (targetCamera == null) targetCamera = GetComponent<Camera>();
        if (targetCamera != null && (!enableDynamicFOV || !Application.isPlaying))
        {
            targetCamera.fieldOfView = baseFOV;
        }
    }

    private void OnDisable()
    {
        if (Instance != null && Instance != this)
            return;

        trauma = 0f;
        bobTimer = 0f;
        bobSprintBlend = 0f;
        currentBobPos = Vector3.zero;
        currentBobRot = Vector3.zero;
        targetRecoilRot = Vector3.zero;
        currentRecoilRot = Vector3.zero;
        targetRecoilPos = Vector3.zero;
        currentRecoilPos = Vector3.zero;
        _reloadTargetRot = Vector3.zero;
        _reloadCurrentRot = Vector3.zero;
        _reloadTargetPos = Vector3.zero;
        _reloadCurrentPos = Vector3.zero;
        targetConcussiveFOV = 0f;
        currentConcussiveFOV = 0f;
        currentFlashAlpha = 0f;
        KickPosOffset = Vector3.zero;
        KickRotOffset = Vector3.zero;
        KickFOVOffset = 0f;

        transform.localPosition = initialLocalPos;
        float basePitch = cachedFPSCamera != null ? cachedFPSCamera.CurrentPitch : 0f;
        transform.localRotation = Quaternion.Euler(basePitch, 0f, 0f);
        if (targetCamera != null)
        {
            targetCamera.fieldOfView = baseFOV;
        }
    }

    private void OnDestroy()
    {
        if (vignetteTexture != null)
        {
            Destroy(vignetteTexture);
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// Harici asset bağımlılığı olmadan kodla oluşturulan sinematik vinyet dokusu
    /// </summary>
    private void GenerateVignetteTexture()
    {
        const int size = 64;
        vignetteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        vignetteTexture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x / (float)(size - 1)) * 2f - 1f;
                float v = (y / (float)(size - 1)) * 2f - 1f;
                float dist = Mathf.Clamp01(Mathf.Sqrt(u * u + v * v));
                float alpha = Mathf.SmoothStep(0.25f, 1.0f, dist);
                vignetteTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        vignetteTexture.Apply();
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;

        // 1. Trauma sönümlenmesi
        if (trauma > 0f)
        {
            trauma = Mathf.Clamp01(trauma - traumaDecay * dt);
        }

        // 2. Yaylı geri tepme toparlanması (Call of Duty damped spring physics)
        targetRecoilRot = Vector3.MoveTowards(targetRecoilRot, Vector3.zero, activeReturnSpeed * dt);
        float rotLerp = 1f - Mathf.Exp(-activeSnappiness * dt);
        currentRecoilRot = Vector3.Lerp(currentRecoilRot, targetRecoilRot, rotLerp);

        targetRecoilPos = Vector3.MoveTowards(targetRecoilPos, Vector3.zero, (activeReturnSpeed * 0.85f) * dt);
        float posLerp = 1f - Mathf.Exp(-(activeSnappiness * 0.9f) * dt);
        currentRecoilPos = Vector3.Lerp(currentRecoilPos, targetRecoilPos, posLerp);

        // 2B. Reload mekanik kamera titreşimleri
        _reloadTargetRot = Vector3.MoveTowards(_reloadTargetRot, Vector3.zero, 11f * dt);
        _reloadCurrentRot = Vector3.Lerp(_reloadCurrentRot, _reloadTargetRot, 1f - Mathf.Exp(-24f * dt));
        _reloadTargetPos = Vector3.MoveTowards(_reloadTargetPos, Vector3.zero, 0.25f * dt);
        _reloadCurrentPos = Vector3.Lerp(_reloadCurrentPos, _reloadTargetPos, 1f - Mathf.Exp(-22f * dt));

        // 3. Head Bobbing hesaplaması
        UpdateHeadBob(dt);

        // 4. Perlin Noise Titreşimi
        _lastShakeRotOffset = Vector3.zero;
        _lastShakePosOffset = Vector3.zero;

        float shakeFactor = Mathf.Pow(trauma, traumaPower);
        if (shakeFactor > 0.0001f)
        {
            float time = Time.time * traumaFrequency;

            _lastShakePosOffset.x = maxPositionalOffset.x * shakeFactor * (Mathf.PerlinNoise(seed + 1.2f, time) * 2f - 1f);
            _lastShakePosOffset.y = maxPositionalOffset.y * shakeFactor * (Mathf.PerlinNoise(seed + 2.4f, time) * 2f - 1f);
            _lastShakePosOffset.z = maxPositionalOffset.z * shakeFactor * (Mathf.PerlinNoise(seed + 3.6f, time) * 2f - 1f);

            _lastShakeRotOffset.x = maxAngularOffset.x * shakeFactor * (Mathf.PerlinNoise(seed + 4.8f, time) * 2f - 1f);
            _lastShakeRotOffset.y = maxAngularOffset.y * shakeFactor * (Mathf.PerlinNoise(seed + 6.0f, time) * 2f - 1f);
            _lastShakeRotOffset.z = maxAngularOffset.z * shakeFactor * (Mathf.PerlinNoise(seed + 7.2f, time) * 2f - 1f);
        }

        // 5. Kameraya yerel rotasyon ve pozisyonu birleştirip uygula
        Vector3 totalPosOffset = currentBobPos + currentRecoilPos + _reloadCurrentPos + _lastShakePosOffset + ExternalPosOffset + WallRunPosOffset + KickPosOffset;
        Vector3 totalRotOffset = currentBobRot + currentRecoilRot + _reloadCurrentRot + _lastShakeRotOffset + ExternalRotOffset + WallRunRotOffset + KickRotOffset;

        transform.localPosition = initialLocalPos + totalPosOffset;
        Quaternion baseRot = (cachedFPSCamera != null) ? Quaternion.Euler(cachedFPSCamera.CurrentPitch, 0f, 0f) : transform.localRotation;
        transform.localRotation = baseRot * Quaternion.Euler(totalRotOffset);

        // 6. Dinamik FOV güncellemesi
        float fovDt = (Time.timeScale > 0.0001f) ? Mathf.Min(Time.unscaledDeltaTime, 0.05f) : 0f;
        UpdateDynamicFOV(fovDt);

        // 7. Hasar parlaması sönümlenmesi
        if (currentFlashAlpha > 0f)
        {
            currentFlashAlpha = Mathf.MoveTowards(currentFlashAlpha, 0f, flashFadeSpeed * dt);
        }
    }

    private Vector3 _lastShakePosOffset = Vector3.zero;
    private Vector3 _lastShakeRotOffset = Vector3.zero;

    /// <summary>
    /// Atış anında FPSCamera.Update() tarafından sıfırlanmış olabilecek kamera açısını
    /// aktif recoil/bob ofsetleriyle senkronlar ve ekrandaki gerçek nişangah merkezinden
    /// (DynamicCrosshairSystem dahil) çıkan dünya ışınını döndürür.
    /// </summary>
    public Ray GetVisualAimRay()
    {
        Vector3 totalPosOffset = currentBobPos + currentRecoilPos + _reloadCurrentPos + _lastShakePosOffset + ExternalPosOffset + WallRunPosOffset + KickPosOffset;
        Vector3 totalRotOffset = currentBobRot + currentRecoilRot + _reloadCurrentRot + _lastShakeRotOffset + ExternalRotOffset + WallRunRotOffset + KickRotOffset;

        transform.localPosition = initialLocalPos + totalPosOffset;
        Quaternion baseRot = (cachedFPSCamera != null)
            ? Quaternion.Euler(cachedFPSCamera.CurrentPitch, 0f, 0f)
            : transform.localRotation;
        transform.localRotation = baseRot * Quaternion.Euler(totalRotOffset);

        Camera cam = targetCamera != null ? targetCamera : GetComponent<Camera>();
        if (cam != null)
        {
            Vector2 screenPt = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            DynamicCrosshairSystem cross = DynamicCrosshairSystem.Instance;
            if (cross != null && cross.isActiveAndEnabled && cross.enableCrosshair)
            {
                Vector2 guiCenter = cross.CurrentScreenCenter;
                if (guiCenter.x > 1f && guiCenter.y > 1f && guiCenter.x < Screen.width - 1f && guiCenter.y < Screen.height - 1f)
                {
                    screenPt = new Vector2(guiCenter.x, Screen.height - guiCenter.y);
                }
            }
            return cam.ScreenPointToRay(screenPt);
        }

        return new Ray(transform.position, transform.forward);
    }

    /// <summary>
    /// Silah bazlı Lissajous eğrisi + Pitch/Roll/Yaw + Strafe yatışlı kafa sallantısı
    /// </summary>
    private void UpdateHeadBob(float dt)
    {
        if (dt <= 0.00001f)
            return;

        int activeGunId = cachedPlayer != null ? cachedPlayer.Right_Gun_ID : 1;
        CameraHeadBobProfile profile = GetBobProfile(activeGunId);
        float activeDamping = profile != null ? Mathf.Max(1f, profile.bobDamping) : 12f;
        bool isDead = cachedPlayer != null && cachedPlayer.IsDead;

        if (!enableHeadBob || SuppressHeadBob || SuppressHeadBobByWallRun || isDead || profile == null)
        {
            float offBlend = 1f - Mathf.Exp(-activeDamping * dt);
            currentBobPos = Vector3.Lerp(currentBobPos, Vector3.zero, offBlend);
            currentBobRot = Vector3.Lerp(currentBobRot, Vector3.zero, offBlend);
            bobSprintBlend = Mathf.Lerp(bobSprintBlend, 0f, 1f - Mathf.Exp(-10f * dt));
            return;
        }

        bool allowInput = Cursor.lockState == CursorLockMode.Locked
                          && !WeaponSwaySystem.IsMenuOpen
                          && !WeaponVFXManager.IsMenuOpen
                          && !RifleAnimationTweakUI.IsMenuOpen
                          && !EnemyArenaSpawnerUI.IsMenuOpen
                          && !AudioTweakUI.IsMenuOpen;
        float h = allowInput ? Input.GetAxisRaw("Horizontal") : 0f;
        float v = allowInput ? Input.GetAxisRaw("Vertical") : 0f;
        bool hasInput = (Mathf.Abs(h) > 0.05f || Mathf.Abs(v) > 0.05f);

        if (cachedSlideController == null) cachedSlideController = PlayerSlideController.Instance;
        bool isGrounded = (cachedSlideController != null && cachedSlideController.isActiveAndEnabled)
            ? cachedSlideController.IsGrounded
            : (cachedMoveController != null
                ? cachedMoveController.IsGrounded
                : (cachedRigidbody == null || Mathf.Abs(cachedRigidbody.linearVelocity.y) < 1.0f));

        float horizSpeed = 0f;
        if (cachedRigidbody != null)
        {
            horizSpeed = new Vector2(cachedRigidbody.linearVelocity.x, cachedRigidbody.linearVelocity.z).magnitude;
        }
        float walkRef = cachedMoveController != null ? Mathf.Max(1f, cachedMoveController.charspeed) : 10f;
        bool isPhysicallyMoving = cachedRigidbody != null ? (horizSpeed > 0.35f) : hasInput;
        bool isBobbing = isGrounded && isPhysicallyMoving;
        float speedFactor = cachedRigidbody != null ? Mathf.Clamp01(horizSpeed / (walkRef * 0.65f)) : (hasInput ? 1f : 0f);

        bool isSprinting = allowInput && isBobbing && (cachedMoveController != null
            ? cachedMoveController.IsSprinting
            : ((Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
               && (cachedPlayer == null || cachedPlayer.IsSprintAllowed)));

        bobSprintBlend = Mathf.Lerp(bobSprintBlend, isSprinting ? 1f : 0f, 1f - Mathf.Exp(-10f * dt));

        float activeFreq = Mathf.Lerp(profile.walkFrequency, profile.sprintFrequency, bobSprintBlend);
        float activePosX = Mathf.Lerp(profile.walkPosX, profile.sprintPosX, bobSprintBlend);
        float activePosY = Mathf.Lerp(profile.walkPosY, profile.sprintPosY, bobSprintBlend);
        float activeRoll = Mathf.Lerp(profile.walkRoll, profile.sprintRoll, bobSprintBlend);
        float activePitch = Mathf.Lerp(profile.walkPitch, profile.sprintPitch, bobSprintBlend);
        float activeYaw = Mathf.Lerp(0f, profile.sprintYaw, bobSprintBlend);
        float mult = profile.overallMultiplier;

        Vector3 targetBobPos = Vector3.zero;
        Vector3 targetBobRot = Vector3.zero;

        if (isBobbing)
        {
            bobTimer = (bobTimer + dt * activeFreq) % (4f * Mathf.PI);
            float halfSin = Mathf.Sin(bobTimer * 0.5f);
            float fullCos = Mathf.Cos(bobTimer);

            targetBobPos.x = halfSin * activePosX * speedFactor * mult;
            targetBobPos.y = (fullCos - 1f) * 0.5f * activePosY * speedFactor * mult;

            targetBobRot.x = (1f - fullCos) * 0.5f * activePitch * speedFactor * mult;
            targetBobRot.y = halfSin * activeYaw * speedFactor * mult;
            targetBobRot.z = -halfSin * activeRoll * speedFactor * mult;
        }
        else if (currentBobPos.sqrMagnitude < 0.000001f && currentBobRot.sqrMagnitude < 0.0001f)
        {
            bobTimer = 0f;
        }

        if (allowInput)
        {
            float strafeAirScale = isGrounded ? 1f : 0.45f;
            targetBobRot.z += -h * profile.strafeRoll * strafeAirScale * mult;
        }

        float blend = 1f - Mathf.Exp(-activeDamping * dt);
        currentBobPos = Vector3.Lerp(currentBobPos, targetBobPos, blend);
        currentBobRot = Vector3.Lerp(currentBobRot, targetBobRot, blend);
    }

    /// <summary>
    /// Koşma ve ateş etme anlarında dinamik FOV değişimi
    /// </summary>
    private void UpdateDynamicFOV(float dt)
    {
        if (!enableDynamicFOV || targetCamera == null)
        {
            targetConcussiveFOV = 0f;
            currentConcussiveFOV = 0f;
            return;
        }

        targetConcussiveFOV = Mathf.MoveTowards(targetConcussiveFOV, 0f, 15f * dt);
        currentConcussiveFOV = Mathf.Lerp(currentConcussiveFOV, targetConcussiveFOV, 1f - Mathf.Exp(-30f * dt));

        bool isDead = cachedPlayer != null && cachedPlayer.IsDead;
        bool allowInput = !isDead
                          && Cursor.lockState == CursorLockMode.Locked
                          && !WeaponSwaySystem.IsMenuOpen
                          && !WeaponVFXManager.IsMenuOpen
                          && !RifleAnimationTweakUI.IsMenuOpen
                          && !EnemyArenaSpawnerUI.IsMenuOpen
                          && !AudioTweakUI.IsMenuOpen;
        float h = allowInput ? Input.GetAxisRaw("Horizontal") : 0f;
        float v = allowInput ? Input.GetAxisRaw("Vertical") : 0f;
        bool isMoving = (Mathf.Abs(h) > 0.05f || Mathf.Abs(v) > 0.05f);
        bool isSprinting = allowInput && !SuppressSprintFOV && (cachedMoveController != null
            ? cachedMoveController.IsSprinting
            : (isMoving && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
               && (cachedPlayer == null || cachedPlayer.IsSprintAllowed)));

        float effectiveBaseFOV = baseFOV;

        float targetFOV = effectiveBaseFOV + (isSprinting ? sprintFOVOffset : 0f) + SlideFOVOffset + WallRunFOVOffset + KickFOVOffset + SlowMoFOVOffset + currentConcussiveFOV;
        targetCamera.fieldOfView = Mathf.Lerp(targetCamera.fieldOfView, targetFOV, 1f - Mathf.Exp(-fovTransitionSpeed * dt));
    }

    /// <summary>
    /// Hasar anında ekran flaşı, düşük can vinyeti ve slow-mo kenar efektini çizer
    /// </summary>
    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        Color prevColor = GUI.color;
        Rect screenRect = new Rect(0, 0, Screen.width, Screen.height);

        // 1. Düşük Can Nabız Vinyeti
        if (enableLowHealthVignette && vignetteTexture != null && cachedPlayer != null && cachedPlayer.Max_Health > 0f)
        {
            float healthRatio = cachedPlayer.Current_Health / cachedPlayer.Max_Health;
            if (healthRatio <= lowHealthThreshold && healthRatio > 0f)
            {
                float dangerFactor = 1f - (healthRatio / lowHealthThreshold);
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * heartbeatSpeed);
                float vignetteAlpha = dangerFactor * pulse * lowHealthColor.a;

                Color c = lowHealthColor;
                c.a = vignetteAlpha;
                GUI.color = c;
                GUI.DrawTexture(screenRect, vignetteTexture, ScaleMode.StretchToFill);
            }
        }

        // 2. Hasar Ekran Flaşı
        if (enableDamageFlash && currentFlashAlpha > 0.005f)
        {
            Color c = damageFlashColor;
            c.a = currentFlashAlpha * damageFlashColor.a;
            GUI.color = c;

            if (vignetteTexture != null)
            {
                GUI.DrawTexture(screenRect, vignetteTexture, ScaleMode.StretchToFill);
            }
            else
            {
                GUI.DrawTexture(screenRect, Texture2D.whiteTexture, ScaleMode.StretchToFill);
            }
        }

        // 3. Zaman Yavaşlatma (Slow-Mo) Sinematik Vinyeti
        if (vignetteTexture != null && SlowMoVignetteIntensity > 0.005f)
        {
            Color c = slowMoVignetteColor;
            c.a = slowMoVignetteColor.a * Mathf.Clamp01(SlowMoVignetteIntensity);
            GUI.color = c;
            GUI.DrawTexture(screenRect, vignetteTexture, ScaleMode.StretchToFill);
        }

        GUI.color = prevColor;
    }

    // =========================================================================
    // MODÜLER PROFİL UYGULAMA VE SİLAH METOTLARI
    // =========================================================================

    /// <summary>
    /// Bir GunRecoilProfile şablonundaki tüm değerleri yay dinamikleriyle kameraya uygular
    /// </summary>
    public void ApplyRecoilProfile(GunRecoilProfile profile, bool isLeftHand = false, float intensityMultiplier = 1f)
    {
        if (profile == null) return;

        // Yay hızlarını profilden çek
        activeSnappiness = profile.snappiness;
        activeReturnSpeed = profile.returnSpeed;

        // Titreşim (Trauma)
        AddTrauma(profile.traumaAmount * intensityMultiplier);

        // Açısal sapmalar (Pitch, Yaw, Roll)
        float pitch = -profile.pitchKick * intensityMultiplier;
        float yaw = Random.Range(profile.yawKickRange.x, profile.yawKickRange.y) * intensityMultiplier;
        float roll = (isLeftHand ? profile.rollKick : -profile.rollKick) * intensityMultiplier;

        targetRecoilRot += new Vector3(pitch, yaw, roll);

        // Konumsal sapmalar (X, Y, Z omuza çarpma)
        float kickZ = profile.backwardKickZ * intensityMultiplier;
        float kickY = profile.verticalKickY * intensityMultiplier;
        float kickX = Random.Range(-profile.horizontalKickX, profile.horizontalKickX) * intensityMultiplier;

        targetRecoilPos += new Vector3(kickX, kickY, kickZ);

        // FOV hava basıncı şoku
        targetConcussiveFOV += profile.concussiveFOVKick * intensityMultiplier;
    }

    /// <summary>
    /// Genel sarsıntı ekleme metodu (0..1)
    /// </summary>
    public void AddTrauma(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    public void ApplyReloadImpulse(ReloadImpulseType type, float customScale = 1f)
    {
        if (!enableReloadCameraShake || reloadShakeIntensity <= 0.001f)
            return;

        float s = reloadShakeIntensity * Mathf.Max(0f, customScale);
        Vector3 rot = Vector3.zero;
        Vector3 pos = Vector3.zero;
        float t = 0f;

        switch (type)
        {
            case ReloadImpulseType.PistolMagOut:
                rot = new Vector3(0.9f, -0.3f, -1.3f);
                pos = new Vector3(0f, -0.008f, -0.006f);
                t = 0.08f;
                break;
            case ReloadImpulseType.PistolMagIn:
                rot = new Vector3(-1.6f, 0.5f, 1.8f);
                pos = new Vector3(0f, 0.012f, -0.014f);
                t = 0.13f;
                break;
            case ReloadImpulseType.PistolRack:
                rot = new Vector3(-1.1f, 0.7f, -1.5f);
                pos = new Vector3(0f, -0.006f, -0.012f);
                t = 0.11f;
                break;
            case ReloadImpulseType.RifleMagOut:
                rot = new Vector3(1.2f, -0.5f, -1.7f);
                pos = new Vector3(0f, -0.011f, -0.008f);
                t = 0.10f;
                break;
            case ReloadImpulseType.RifleMagIn:
                rot = new Vector3(-2.1f, 0.7f, 2.2f);
                pos = new Vector3(0f, 0.016f, -0.020f);
                t = 0.16f;
                break;
            case ReloadImpulseType.RifleRack:
                rot = new Vector3(-1.4f, 1.0f, -2.0f);
                pos = new Vector3(0f, -0.009f, -0.016f);
                t = 0.14f;
                break;
            case ReloadImpulseType.ShotgunPrep:
                rot = new Vector3(0.8f, -0.4f, 1.4f);
                pos = new Vector3(0f, -0.008f, -0.008f);
                t = 0.07f;
                break;
            case ReloadImpulseType.ShotgunShellInsert:
                rot = new Vector3(-1.1f, 0.3f, 1.1f);
                pos = new Vector3(0f, 0.009f, -0.012f);
                t = 0.10f;
                break;
            case ReloadImpulseType.ShotgunPump:
                rot = new Vector3(-2.2f, 0.8f, -2.0f);
                pos = new Vector3(0f, -0.012f, -0.024f);
                t = 0.18f;
                break;
        }

        AddTrauma(t * s);
        _reloadTargetRot += rot * s;
        _reloadTargetRot = new Vector3(
            Mathf.Clamp(_reloadTargetRot.x, -6f, 6f),
            Mathf.Clamp(_reloadTargetRot.y, -6f, 6f),
            Mathf.Clamp(_reloadTargetRot.z, -6f, 6f));
        _reloadTargetPos = Vector3.ClampMagnitude(_reloadTargetPos + pos * s, 0.05f);
    }

    /// <summary>
    /// Tabanca (Pistol): Inspector'daki tabancaProfili değerlerini uygular
    /// </summary>
    public void ShakePistol(bool isLeftHand = false)
    {
        ApplyRecoilProfile(tabancaProfili, isLeftHand);
    }

    /// <summary>
    /// Pompalı (Shotgun): Inspector'daki pompaliProfili değerlerini uygular
    /// </summary>
    public void ShakeShotgun(bool isLeftHand = false)
    {
        ApplyRecoilProfile(pompaliProfili, isLeftHand);
    }

    /// <summary>
    /// Otomatik Tüfek / AK-47: Inspector'daki tufekProfili değerlerini uygular
    /// </summary>
    public void ShakeRifle(bool isLeftHand = false)
    {
        ApplyRecoilProfile(tufekProfili, isLeftHand);
    }

    /// <summary>
    /// Hasar alındığında: Inspector'daki hasarProfili değerlerini ve yönlü flinch uygular
    /// </summary>
    public void ShakeDamage(float severity = 1f, Vector3 hitDirection = default)
    {
        severity = Mathf.Clamp(severity, 0.25f, 3f);
        ApplyRecoilProfile(hasarProfili, false, severity);

        // Eğer hasar yönü verilmişse yönlü flinch ekle
        if (hitDirection != default && hitDirection != Vector3.zero)
        {
            Vector3 localHit = transform.InverseTransformDirection(hitDirection.normalized);
            targetRecoilRot += new Vector3(-localHit.z * 3.5f, -localHit.x * 2.5f, localHit.x * 4.5f) * severity;
        }

        // Ekran flaşı tetikle
        if (enableDamageFlash)
        {
            currentFlashAlpha = Mathf.Clamp01(currentFlashAlpha + 0.65f * Mathf.Clamp01(severity));
        }
    }

    /// <summary>
    /// Geriye dönük uyumluluk için eski ShakeCustom metodu
    /// </summary>
    public void ShakeCustom(float traumaAmount, float pitchKick = 0f, float kickZ = 0f)
    {
        AddTrauma(traumaAmount);
        targetRecoilRot += new Vector3(-pitchKick, 0f, 0f);
        targetRecoilPos += new Vector3(0f, 0f, kickZ);
    }
}

