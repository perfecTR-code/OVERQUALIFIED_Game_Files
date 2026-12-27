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
/// Ateş edildiğinde kamera bakış açısını ve crosshair'ı kalıcı olarak kaydıran silah geri tepme profili.
/// İsteğe bağlı olarak küçük bir kısmını geri toparlar (recoveryRatio = 0 ise tam yeni yerinde kalır).
/// </summary>
[System.Serializable]
public class PersistentRecoilProfile
{
    public string weaponName = "Weapon";

    [Range(0f, 6f)]
    public float pitchKick = 0.75f;

    [Range(0f, 3f)]
    public float yawKick = 0.25f;

    [Range(0f, 1f)]
    public float dualHandYawBias = 0.65f;

    [Range(8f, 60f)]
    public float kickSnappiness = 34f;

    [Range(0f, 1f)]
    public float recoveryRatio = 0.0f;

    [Range(2f, 25f)]
    public float recoverySpeed = 9f;

    public PersistentRecoilProfile Clone()
    {
        return (PersistentRecoilProfile)MemberwiseClone();
    }

    public bool IsUninitializedZero()
    {
        return string.IsNullOrEmpty(weaponName)
               && kickSnappiness <= 0.01f
               && recoverySpeed <= 0.01f;
    }

    public static PersistentRecoilProfile CreateIdealPistol()
    {
        return new PersistentRecoilProfile
        {
            weaponName = "Tabanca (Pistol)",
            pitchKick = 0.75f,
            yawKick = 0.25f,
            dualHandYawBias = 0.65f,
            kickSnappiness = 34f,
            recoveryRatio = 0.0f,
            recoverySpeed = 9f
        };
    }

    public static PersistentRecoilProfile CreateIdealShotgun()
    {
        return new PersistentRecoilProfile
        {
            weaponName = "Pompali (Shotgun)",
            pitchKick = 2.15f,
            yawKick = 0.55f,
            dualHandYawBias = 0.65f,
            kickSnappiness = 28f,
            recoveryRatio = 0.0f,
            recoverySpeed = 7f
        };
    }

    public static PersistentRecoilProfile CreateIdealRifle()
    {
        return new PersistentRecoilProfile
        {
            weaponName = "Tufek (AK-74)",
            pitchKick = 0.60f,
            yawKick = 0.38f,
            dualHandYawBias = 0.65f,
            kickSnappiness = 32f,
            recoveryRatio = 0.0f,
            recoverySpeed = 9f
        };
    }

    public static PersistentRecoilProfile CreateIdealForGun(int gunId)
    {
        if (gunId == 2) return CreateIdealShotgun();
        if (gunId == 3) return CreateIdealRifle();
        return CreateIdealPistol();
    }

    public static PersistentRecoilProfile CreateHybridCoDForGun(int gunId)
    {
        PersistentRecoilProfile p = CreateIdealForGun(gunId);
        p.pitchKick = Mathf.Clamp(p.pitchKick * 1.25f, 0f, 6f);
        p.recoveryRatio = 0.30f;
        return p;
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
    public float strafeRoll = 0f;

    [Header("=== YÜRÜYÜŞ (WALK) ===")]
    [Tooltip("Yürüyüş adım hızı (frekans)")]
    [Range(3f, 30f)]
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
    [Range(0f, 6f)]
    public float walkPitch = 0.48f;

    [Tooltip("Yürürken omuz hareketine bağlı hafif yatay sapma (Yaw - Derece)")]
    [Range(0f, 4f)]
    public float walkYaw = 0.25f;

    [Header("=== KOŞU (SPRINT) ===")]
    [Tooltip("Koşu adım hızı (frekans)")]
    [Range(4f, 36f)]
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
    [Range(0f, 8f)]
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
            strafeRoll = 0f,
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
            strafeRoll = 0f,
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
            strafeRoll = 0f,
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

    public static CameraHeadBobProfile CreateIdealGlobal()
    {
        return new CameraHeadBobProfile
        {
            weaponName = "Genel (Tum Silahlar)",
            overallMultiplier = 1.0f,
            bobDamping = 14f,
            strafeRoll = 0f,
            walkFrequency = 11.5f,
            walkPosX = 0.022f,
            walkPosY = 0.034f,
            walkRoll = 0.90f,
            walkPitch = 0.65f,
            walkYaw = 0.25f,
            sprintFrequency = 16.5f,
            sprintPosX = 0.044f,
            sprintPosY = 0.062f,
            sprintRoll = 1.95f,
            sprintPitch = 1.35f,
            sprintYaw = 0.65f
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
        p.strafeRoll = 0f;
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
        p.strafeRoll = 0f;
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
[DefaultExecutionOrder(20)]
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

    [Header("=== BLENDER ANİMASYON KAMERA TİTREŞİMİ ===")]
    [Tooltip("Silah animasyonlarındaki Armature/camera kemiğinden gelen Blender kamera hareketini uygula")]
    public bool enableAnimationCameraShake = true;

    [Tooltip("Blender animasyon kamera hareketi şiddet çarpanı")]
    [Range(0f, 2.5f)]
    public float animCameraShakeIntensity = 1.0f;

    [Tooltip("İki elli tabanca ateşinde Blender kamera kemiği aktifken kodsal (prosedürel) tabanca sarsıntısını kapat")]
    public bool suppressProceduralPistolFireWhenAnimated = true;

    [Tooltip("Eski prosedürel (kodsal) ateş kamera geri tepme sallantısını aç/kapat (Varsayılan kapalı — Blender kamerası için)")]
    public bool enableProceduralFireRecoil = false;

    [Tooltip("Kamera sallanırken/geri çekilirken Armature (kollar) kamerayla birlikte yapışık dönmesin — kafa ve kollar bağımsız hareket etsin")]
    public bool decoupleArmatureFromAnimCamera = true;

    [Tooltip("Animasyonlu kamera posZ hareketini FOV değişimine de yansıt (Kapalı = sadece kamera geri çekilir, FOV sabit kalır)")]
    public bool enableAnimCameraFovKick = false;

    [Header("=== ANİMASYON KAMERA STATE GEÇİŞ YUMUŞAKLIĞI ===")]
    [Tooltip("Idle / Walk / Run hareket durumları arası kamera shake geçiş yumuşaklığı (sn)")]
    [Range(0f, 0.50f)]
    public float animCamLocomotionBlendDuration = 0.16f;

    [Tooltip("Ateş (Fire) durumuna geçerken kamera shake giriş yumuşaklığı (sn)")]
    [Range(0f, 0.15f)]
    public float animCamFireBlendInDuration = 0.015f;

    [Tooltip("Reload / Equip / Unequip aksiyonlarına girerken kamera shake geçiş yumuşaklığı (sn)")]
    [Range(0f, 0.35f)]
    public float animCamActionBlendInDuration = 0.06f;

    [Tooltip("Ateş / Reload / Equip bitip hareket durumuna dönerken kamera shake çıkış yumuşaklığı (sn)")]
    [Range(0f, 0.45f)]
    public float animCamActionBlendOutDuration = 0.14f;

    [Tooltip("Kamera eğrisi olan state'ten eğrisiz state'e (0'a) dönüş yumuşaklığı (sn)")]
    [Range(0f, 0.45f)]
    public float animCamExitToZeroDuration = 0.18f;

    [Header("=== KALICI ATEŞ GERİ TEPME (CROSSHAIR KAYMASI) ===")]
    [Tooltip("Ateş edince kamera ve crosshair hafifçe yukarı/yana kayıp yeni yerinde kalır")]
    public bool enablePersistentFireRecoil = true;
    public PersistentRecoilProfile tabancaKaliciTepme = PersistentRecoilProfile.CreateIdealPistol();
    public PersistentRecoilProfile pompaliKaliciTepme = PersistentRecoilProfile.CreateIdealShotgun();
    public PersistentRecoilProfile tufekKaliciTepme = PersistentRecoilProfile.CreateIdealRifle();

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

    [Header("=== KAFA SALLANTISI (HEAD BOBBING) ===")]
    [Tooltip("Yürürken ve koşarken kafa sallantısını aktif et")]
    public bool enableHeadBob = true;

    [Tooltip("Tüm silahlar için tek ortak (global) state-by-state kamera bob profili kullan")]
    public bool useGlobalLocomotionBob = true;

    [Tooltip("Tüm silahlar için ortak yürüyüş/koşu kamera sallantı profili")]
    public CameraHeadBobProfile globalBobProfili = CameraHeadBobProfile.CreateIdealGlobal();

    [Tooltip("Tabanca (Pistol) taşırken kamera yürüyüş/koşu sallantısı")]
    public CameraHeadBobProfile tabancaBobProfili = CameraHeadBobProfile.CreateIdealPistol();

    [Tooltip("Pompalı (Shotgun) taşırken kamera yürüyüş/koşu sallantısı")]
    public CameraHeadBobProfile pompaliBobProfili = CameraHeadBobProfile.CreateIdealShotgun();

    [Tooltip("Tüfek (AK-74) taşırken kamera yürüyüş/koşu sallantısı")]
    public CameraHeadBobProfile tufekBobProfili = CameraHeadBobProfile.CreateIdealRifle();

    [Header("=== WOLFENSTEIN AGIRLIKLI YURUYUS & SALINIM ===")]
    [Tooltip("Wolfenstein tarzı ağırlıklı yana yatış, adım çöküşü, kalkış/duruş topuk koyma ve ayak sesi senkronunu aç/kapat")]
    public bool enableWolfensteinLocomotionFeel = true;

    [Tooltip("A/D yan yürüyüşte (strafe) gerçek hıza bağlı kamera yana yatma açısı (Derece; 2.0-2.5 dengeli Wolfenstein)")]
    [Range(0f, 6f)]
    public float wolfensteinStrafeRoll = 1.15f;

    [Tooltip("Her adımda topuk yere değdiği an oluşan ağırlık çöküşü / kafa vuruşu çarpanı")]
    [Range(0f, 2f)]
    public float wolfensteinStepImpactWeight = 1.0f;

    [Tooltip("Ani duruşta (topuk koyma) ve sert kalkışta hissedilen gövde oturma ağırlığı çarpanı")]
    [Range(0f, 2f)]
    public float wolfensteinStopPlantWeight = 1.0f;

    [Tooltip("Blender yürüyüş/koşu kamera eğrisi aktifken eklenecek Wolfenstein prosedürel salınım oranı (hibrit uyum)")]
    [Range(0f, 1f)]
    public float wolfensteinHybridAnimCamScale = 0.80f;

    [Tooltip("Her adımda Pistol_Fire_Fixed kamera titreşiminin çok hafif bir mikro-darbesini uygula (0 = kapalı)")]
    [Range(0f, 1f)]
    public float wolfensteinStepMicroTremor = 0.22f;

    [Tooltip("Yürürken ve koşarken adım yükselme/düşme sıklığı çarpanı (yüksek = daha sık adım)")]
    [Range(0.5f, 3.0f)]
    public float wolfensteinStepCadenceMultiplier = 1.0f;

    public event System.Action<bool, float> OnStrideFootstep;
    public bool IsStrideStepDriverActive { get; private set; }
    public float CurrentStepPhase => bobTimer;
    public float CurrentStepSprintBlend => bobSprintBlend;
    public float CurrentStepSpeedFactor { get; private set; }
    public bool IsStepBobbingActive { get; private set; }
    public float CurrentStepFrequency { get; private set; }
    public int LastStepFootSign => _lastStepFootSign;

    public CameraHeadBobProfile GetActiveGlobalBobProfile()
    {
        if (globalBobProfili == null || globalBobProfili.IsUninitializedZero())
        {
            globalBobProfili = CameraHeadBobProfile.CreateIdealGlobal();
        }
        return globalBobProfili;
    }

    public void ResetWolfensteinFeelToDefaults()
    {
        enableWolfensteinLocomotionFeel = true;
        wolfensteinStrafeRoll = 1.15f;
        wolfensteinStepImpactWeight = 1.0f;
        wolfensteinStopPlantWeight = 1.0f;
        wolfensteinHybridAnimCamScale = 0.80f;
        wolfensteinStepMicroTremor = 0.22f;
        wolfensteinStepCadenceMultiplier = useGlobalLocomotionBob ? 1.0f : 1.75f;
        if (useGlobalLocomotionBob)
        {
            globalBobProfili = CameraHeadBobProfile.CreateIdealGlobal();
        }
    }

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
    public Vector3 KickPosOffset { get; set; }
    public Vector3 KickRotOffset { get; set; }
    public float KickFOVOffset { get; set; }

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

    // CoD Yere iniş ağırlık yayı (Landing Weight Dip)
    private Vector3 _landingPosOffset = Vector3.zero;
    private Vector3 _landingPosVel = Vector3.zero;
    private Vector3 _landingRotOffset = Vector3.zero;
    private Vector3 _landingRotVel = Vector3.zero;

    // Kafa sallantısı durumu
    private float bobTimer = 0f;
    private float _prevBobTimer = 0f;
    private int _lastStepFootSign = 1;
    private float bobSprintBlend = 0f;
    private Vector3 currentBobPos = Vector3.zero;
    private Vector3 currentBobRot = Vector3.zero;

    // Wolfenstein ağırlıklı yürüyüş, strafe roll ve topuk koyma yayları
    private float _wolfStrafeRoll = 0f;
    private float _wolfStrafeRollVel = 0f;
    private Vector3 _wolfInertiaPos = Vector3.zero;
    private Vector3 _wolfInertiaPosVel = Vector3.zero;
    private Vector3 _wolfInertiaRot = Vector3.zero;
    private Vector3 _wolfInertiaRotVel = Vector3.zero;
    private Vector3 _prevWorldHorizVel = Vector3.zero;
    private bool _wasPhysicallyMovingForPlant = false;
    private float _lastPlantImpulseTime = -10f;
    private float _wolfStepTremorTimer = -1f;
    private float _wolfStepTremorAmp = 0f;
    private int _wolfStepTremorFootSign = 1;
    private Vector3 _wolfStepTremorRot = Vector3.zero;
    private const float WolfStepTremorDuration = 0.125f;

    // Dinamik FOV
    private Camera targetCamera;
    private float targetConcussiveFOV = 0f;
    private float currentConcussiveFOV = 0f;
    private float _smoothedDynamicFOV = 75f;

    // Screen FX & Vinyet
    private float currentFlashAlpha = 0f;
    private Texture2D vignetteTexture;

    // Karakter referansları
    private Player1 cachedPlayer;
    private Rigidbody cachedRigidbody;
    private KarakterKontroluDuzeltilmis cachedMoveController;
    private PlayerSlideController cachedSlideController;

    // Blender animasyonlu Armature/camera kemiği sürücüsü
    private Transform _animCameraBone;
    private Quaternion _animCamRestLocalRot = Quaternion.identity;
    private Quaternion _animCamRestInMainCam = Quaternion.identity;
    private bool _hasAnimCamRest = false;
    private Quaternion _currentAnimCamRot = Quaternion.identity;
    private Vector3 _currentAnimCamPos = Vector3.zero;
    private bool _animCamBoneActiveThisFrame = false;
    private float _currentAnimCamAngleDeg = 0f;
    private float _lastPeakAnimCamAngleDeg = 0f;
    private float _lastPeakHoldTimer = 0f;
    private string _lastAnimClipName = "";
    private string _prevAnimClipName = "";
    private float _prevAnimClipTime = -1f;
    private Vector3 _prevRawAnimEuler = Vector3.zero;
    private Vector3 _prevRawAnimPos = Vector3.zero;
    private Vector3 _interruptCarryEuler = Vector3.zero;
    private Vector3 _interruptCarryPos = Vector3.zero;
    private Vector3 _stateTransitionOffsetEuler = Vector3.zero;
    private Vector3 _stateTransitionOffsetPos = Vector3.zero;
    private float _stateTransitionDecayDuration = 0.14f;
    private Vector3 _lastAppliedAnimEuler = Vector3.zero;
    private Vector3 _lastAppliedAnimPos = Vector3.zero;
    private bool _animCamIsLocomotionLoop = false;

    // Kalıcı ateş geri tepme durumu (x = yawRight, y = pitchUp)
    private Vector2 _pendingAimKick = Vector2.zero;
    private Vector2 _recoverableAimKick = Vector2.zero;
    private float _activePersistentSnap = 34f;
    private float _activePersistentRecoverySpeed = 9f;
    private float _persistentRecoveryDelay = 0f;

    public bool IsAnimatedCameraBoneActive => _animCamBoneActiveThisFrame;
    public bool HasResolvedAnimatedCameraBone => _hasAnimCamRest;
    public bool HasAnimatedCameraDatabase => AnimatedCameraCurveDatabase.LoadedClipCount > 0;
    public int LoadedAnimCameraClipCount => AnimatedCameraCurveDatabase.LoadedClipCount;
    public string LastAnimCameraClipName => _lastAnimClipName;
    public float CurrentAnimCameraAngleDeg => _currentAnimCamAngleDeg;
    public float LastPeakAnimCameraAngleDeg => _lastPeakAnimCamAngleDeg;
    public float CurrentAnimCameraArmaturePullbackZ =>
        (enableAnimationCameraShake && animCameraShakeIntensity > 0.001f)
            ? Mathf.Clamp(-_currentAnimCamPos.z, -0.15f, 0.45f)
            : 0f;
    public Quaternion CurrentAnimCameraRot => _currentAnimCamRot;
    public Vector3 CurrentAnimCameraPos => _currentAnimCamPos;
    public bool ShouldDecoupleArmatureThisFrame =>
        decoupleArmatureFromAnimCamera && enableAnimationCameraShake && _animCamBoneActiveThisFrame;
    public string AnimatedCameraBoneName => _animCameraBone != null ? _animCameraBone.name : "Bulunamadi";

    public Vector3 InitialLocalPos => initialLocalPos;
    private FPSCamera cachedFPSCamera;
    private Vector3 initialLocalPos;
    private float seed;

    private const string PistolFireClipName = "Pistol_Fire_Fixed";
    private OnGuiRelay _guiRelay;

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
        EnsurePersistentRecoilProfilesInitialized();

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
        _smoothedDynamicFOV = baseFOV;

        initialLocalPos = transform.localPosition;
        seed = Random.value * 1000f;

        cachedPlayer = GetComponentInParent<Player1>();
        cachedRigidbody = GetComponentInParent<Rigidbody>();
        cachedMoveController = GetComponentInParent<KarakterKontroluDuzeltilmis>();
        _guiRelay = OnGuiRelay.Create(gameObject, DrawGuiInternal, false);
        cachedSlideController = GetComponentInParent<PlayerSlideController>();

        GenerateVignetteTexture();
    }

    private void Start()
    {
        ResolveAnimatedCameraBone();
    }

    private void ResolveAnimatedCameraBone()
    {
        if (_hasAnimCamRest && _animCameraBone != null)
        {
            return;
        }

        Transform armsRoot = null;
        WeaponAnimationSystem animSys = WeaponAnimationSystem.Instance;
        if (animSys != null && animSys.targetAnimator != null)
        {
            armsRoot = animSys.targetAnimator.transform;
        }
        else if (cachedPlayer != null && cachedPlayer.Player_Arms_Animator != null)
        {
            armsRoot = cachedPlayer.Player_Arms_Animator.transform;
        }

        if (armsRoot == null)
        {
            return;
        }

        Transform found = armsRoot.Find("Armature/camera");
        if (found == null)
        {
            Transform[] children = armsRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] != null && children[i].name == "camera")
                {
                    found = children[i];
                    break;
                }
            }
        }

        if (found == null)
        {
            return;
        }

        _animCameraBone = found;
        _animCamRestLocalRot = _animCameraBone.localRotation;

        Quaternion q = _animCamRestLocalRot;
        Transform cur = _animCameraBone.parent;
        bool reachedMainCam = false;
        while (cur != null)
        {
            if (cur == transform)
            {
                reachedMainCam = true;
                break;
            }
            if (cur.name != "WeaponSwayPivot")
            {
                q = cur.localRotation * q;
            }
            cur = cur.parent;
        }

        _animCamRestInMainCam = reachedMainCam
            ? q
            : (Quaternion.Inverse(transform.rotation) * _animCameraBone.rotation);
        _hasAnimCamRest = true;
    }

    private static bool IsAnimCamActionClip(string clipName)
    {
        if (string.IsNullOrEmpty(clipName)) return false;
        return clipName.IndexOf("Fire", System.StringComparison.OrdinalIgnoreCase) >= 0
               || clipName.IndexOf("Reload", System.StringComparison.OrdinalIgnoreCase) >= 0
               || clipName.IndexOf("Equip", System.StringComparison.OrdinalIgnoreCase) >= 0
               || clipName.IndexOf("Unequip", System.StringComparison.OrdinalIgnoreCase) >= 0
               || clipName.IndexOf("RunPrep", System.StringComparison.OrdinalIgnoreCase) >= 0
               || clipName.IndexOf("RunAfter", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private float ResolveAnimCamTransitionDuration(string prevClip, string nextClip)
    {
        if (string.IsNullOrEmpty(nextClip))
        {
            return Mathf.Clamp(animCamExitToZeroDuration, 0f, 0.45f);
        }
        if (nextClip.IndexOf("Fire", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return Mathf.Clamp(animCamFireBlendInDuration, 0f, 0.15f);
        }
        if (IsAnimCamActionClip(nextClip))
        {
            if (nextClip.IndexOf("Equip", System.StringComparison.OrdinalIgnoreCase) >= 0
                || nextClip.IndexOf("Unequip", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return Mathf.Min(Mathf.Clamp(animCamActionBlendInDuration, 0f, 0.35f), 0.02f);
            }
            return Mathf.Clamp(animCamActionBlendInDuration, 0f, 0.35f);
        }
        if (!string.IsNullOrEmpty(prevClip) && IsAnimCamActionClip(prevClip))
        {
            return Mathf.Clamp(animCamActionBlendOutDuration, 0f, 0.45f);
        }
        return Mathf.Clamp(animCamLocomotionBlendDuration, 0f, 0.50f);
    }

    private void UpdateAnimatedCameraBone()
    {
        if (_lastPeakHoldTimer > 0f)
        {
            _lastPeakHoldTimer -= Time.unscaledDeltaTime;
            if (_lastPeakHoldTimer <= 0f)
            {
                _lastPeakAnimCamAngleDeg = 0f;
            }
        }

        bool isDead = cachedPlayer != null && cachedPlayer.IsDead;
        if (!enableAnimationCameraShake || animCameraShakeIntensity <= 0.001f || isDead)
        {
            _currentAnimCamRot = Quaternion.identity;
            _currentAnimCamPos = Vector3.zero;
            _animCamBoneActiveThisFrame = false;
            _currentAnimCamAngleDeg = 0f;
            _prevAnimClipName = "";
            _prevAnimClipTime = -1f;
            _prevRawAnimEuler = Vector3.zero;
            _prevRawAnimPos = Vector3.zero;
            _interruptCarryEuler = Vector3.zero;
            _interruptCarryPos = Vector3.zero;
            _stateTransitionOffsetEuler = Vector3.zero;
            _stateTransitionOffsetPos = Vector3.zero;
            _lastAppliedAnimEuler = Vector3.zero;
            _lastAppliedAnimPos = Vector3.zero;
            _animCamIsLocomotionLoop = false;
            return;
        }

        float carryDecay = Mathf.Exp(-26f * Time.deltaTime);
        _interruptCarryEuler *= carryDecay;
        _interruptCarryPos *= carryDecay;
        if (_interruptCarryEuler.sqrMagnitude < 0.00001f) _interruptCarryEuler = Vector3.zero;
        if (_interruptCarryPos.sqrMagnitude < 0.00000001f) _interruptCarryPos = Vector3.zero;

        WeaponAnimationSystem animSys = WeaponAnimationSystem.Instance;
        if (animSys != null && animSys.TryEvaluateActiveCameraPose(out Vector3 animEulerDeg, out Vector3 animPosMeters, out string clipName, out float clipTime, out bool clipIsLooping))
        {
            if (!clipIsLooping && clipName == _prevAnimClipName && clipTime < _prevAnimClipTime - 0.008f)
            {
                _interruptCarryEuler.x = Mathf.Clamp(_interruptCarryEuler.x + _prevRawAnimEuler.x, -1.5f, 1.5f);
                _interruptCarryEuler.y = Mathf.Clamp(_interruptCarryEuler.y + _prevRawAnimEuler.y, -1.5f, 1.5f);
                _interruptCarryEuler.z = Mathf.Clamp(_interruptCarryEuler.z + _prevRawAnimEuler.z, -1.5f, 1.5f);
                _interruptCarryPos = Vector3.ClampMagnitude(_interruptCarryPos + _prevRawAnimPos, 0.015f);
            }

            Vector3 targetEuler = (animEulerDeg + _interruptCarryEuler) * animCameraShakeIntensity;
            targetEuler.x = Mathf.Clamp(targetEuler.x, -25f, 25f);
            targetEuler.y = Mathf.Clamp(targetEuler.y, -25f, 25f);
            targetEuler.z = Mathf.Clamp(targetEuler.z, -25f, 25f);

            Vector3 targetPos = (animPosMeters + _interruptCarryPos) * animCameraShakeIntensity;
            targetPos.x = Mathf.Clamp(targetPos.x, -0.08f, 0.08f);
            targetPos.y = Mathf.Clamp(targetPos.y, -0.08f, 0.08f);
            targetPos.z = Mathf.Clamp(targetPos.z, -0.45f, 0.45f);

            if (!string.Equals(clipName, _prevAnimClipName, System.StringComparison.Ordinal))
            {
                float blendDur = ResolveAnimCamTransitionDuration(_prevAnimClipName, clipName);
                if (blendDur > 0.002f)
                {
                    _stateTransitionOffsetEuler = Vector3.ClampMagnitude(_lastAppliedAnimEuler - targetEuler, 18f);
                    _stateTransitionOffsetPos = Vector3.ClampMagnitude(_lastAppliedAnimPos - targetPos, 0.18f);
                    _stateTransitionDecayDuration = blendDur;
                }
                else
                {
                    _stateTransitionOffsetEuler = Vector3.zero;
                    _stateTransitionOffsetPos = Vector3.zero;
                }
            }

            if (_stateTransitionDecayDuration > 0.002f)
            {
                float transDecay = Mathf.Exp(-Time.deltaTime * (4.6f / _stateTransitionDecayDuration));
                _stateTransitionOffsetEuler *= transDecay;
                _stateTransitionOffsetPos *= transDecay;
                if (_stateTransitionOffsetEuler.sqrMagnitude < 0.00001f) _stateTransitionOffsetEuler = Vector3.zero;
                if (_stateTransitionOffsetPos.sqrMagnitude < 0.00000001f) _stateTransitionOffsetPos = Vector3.zero;
            }
            else
            {
                _stateTransitionOffsetEuler = Vector3.zero;
                _stateTransitionOffsetPos = Vector3.zero;
            }

            _prevAnimClipName = clipName;
            _prevAnimClipTime = clipTime;
            _prevRawAnimEuler = animEulerDeg;
            _prevRawAnimPos = animPosMeters;

            Vector3 scaledEuler = targetEuler + _stateTransitionOffsetEuler;
            scaledEuler.x = Mathf.Clamp(scaledEuler.x, -25f, 25f);
            scaledEuler.y = Mathf.Clamp(scaledEuler.y, -25f, 25f);
            scaledEuler.z = Mathf.Clamp(scaledEuler.z, -25f, 25f);

            Vector3 scaledPos = targetPos + _stateTransitionOffsetPos;
            scaledPos.x = Mathf.Clamp(scaledPos.x, -0.08f, 0.08f);
            scaledPos.y = Mathf.Clamp(scaledPos.y, -0.08f, 0.08f);
            scaledPos.z = Mathf.Clamp(scaledPos.z, -0.45f, 0.45f);

            _lastAppliedAnimEuler = scaledEuler;
            _lastAppliedAnimPos = scaledPos;

            _currentAnimCamRot = Quaternion.Euler(scaledEuler);
            _currentAnimCamPos = scaledPos;
            _lastAnimClipName = clipName;
            _currentAnimCamAngleDeg = scaledEuler.magnitude;
            _animCamBoneActiveThisFrame = _currentAnimCamAngleDeg > 0.01f || _currentAnimCamPos.sqrMagnitude > 0.000001f;
            _animCamIsLocomotionLoop = clipIsLooping && _animCamBoneActiveThisFrame;
            if (_currentAnimCamAngleDeg >= _lastPeakAnimCamAngleDeg)
            {
                _lastPeakAnimCamAngleDeg = _currentAnimCamAngleDeg;
                _lastPeakHoldTimer = 2.5f;
            }
            return;
        }

        if (!string.IsNullOrEmpty(_prevAnimClipName))
        {
            float exitDur = Mathf.Clamp(animCamExitToZeroDuration, 0f, 0.45f);
            if (exitDur > 0.002f)
            {
                _stateTransitionOffsetEuler = Vector3.ClampMagnitude(_lastAppliedAnimEuler, 18f);
                _stateTransitionOffsetPos = Vector3.ClampMagnitude(_lastAppliedAnimPos, 0.18f);
                _stateTransitionDecayDuration = exitDur;
            }
            else
            {
                _stateTransitionOffsetEuler = Vector3.zero;
                _stateTransitionOffsetPos = Vector3.zero;
            }
        }

        if (_stateTransitionDecayDuration > 0.002f)
        {
            float transDecay = Mathf.Exp(-Time.deltaTime * (4.6f / _stateTransitionDecayDuration));
            _stateTransitionOffsetEuler *= transDecay;
            _stateTransitionOffsetPos *= transDecay;
            if (_stateTransitionOffsetEuler.sqrMagnitude < 0.00001f) _stateTransitionOffsetEuler = Vector3.zero;
            if (_stateTransitionOffsetPos.sqrMagnitude < 0.00000001f) _stateTransitionOffsetPos = Vector3.zero;
        }
        else
        {
            _stateTransitionOffsetEuler = Vector3.zero;
            _stateTransitionOffsetPos = Vector3.zero;
        }

        _prevAnimClipName = "";
        _prevAnimClipTime = -1f;
        _prevRawAnimEuler = Vector3.zero;
        _prevRawAnimPos = Vector3.zero;
        _animCamIsLocomotionLoop = false;

        Vector3 combinedEuler = _interruptCarryEuler * animCameraShakeIntensity + _stateTransitionOffsetEuler;
        Vector3 combinedPos = _interruptCarryPos * animCameraShakeIntensity + _stateTransitionOffsetPos;
        if (combinedEuler.sqrMagnitude > 0.0001f || combinedPos.sqrMagnitude > 0.0000001f)
        {
            _lastAppliedAnimEuler = combinedEuler;
            _lastAppliedAnimPos = combinedPos;
            _currentAnimCamRot = Quaternion.Euler(combinedEuler);
            _currentAnimCamPos = combinedPos;
            _currentAnimCamAngleDeg = combinedEuler.magnitude;
            _animCamBoneActiveThisFrame = true;
            return;
        }

        _lastAppliedAnimEuler = Vector3.zero;
        _lastAppliedAnimPos = Vector3.zero;
        _currentAnimCamRot = Quaternion.identity;
        _currentAnimCamPos = Vector3.zero;
        _animCamBoneActiveThisFrame = false;
        _currentAnimCamAngleDeg = 0f;
        _animCamIsLocomotionLoop = false;
    }

    private void OnValidate()
    {
        EnsureBobProfilesInitialized();
        EnsurePersistentRecoilProfilesInitialized();
        if (targetCamera == null) targetCamera = GetComponent<Camera>();
        if (targetCamera != null)
        {
            targetCamera.fieldOfView = baseFOV;
        }
        if (WeaponSwaySystem.Instance != null)
        {
            WeaponSwaySystem.Instance.ClearAnimatedCameraDecoupling();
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
        EnsurePersistentRecoilProfilesInitialized();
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

    public void EnsurePersistentRecoilProfilesInitialized()
    {
        if (tabancaKaliciTepme == null || tabancaKaliciTepme.IsUninitializedZero())
            tabancaKaliciTepme = PersistentRecoilProfile.CreateIdealPistol();
        if (pompaliKaliciTepme == null || pompaliKaliciTepme.IsUninitializedZero())
            pompaliKaliciTepme = PersistentRecoilProfile.CreateIdealShotgun();
        if (tufekKaliciTepme == null || tufekKaliciTepme.IsUninitializedZero())
            tufekKaliciTepme = PersistentRecoilProfile.CreateIdealRifle();
    }

    public PersistentRecoilProfile GetPersistentRecoilProfile(int gunId)
    {
        EnsurePersistentRecoilProfilesInitialized();
        if (gunId == 2) return pompaliKaliciTepme;
        if (gunId == 3) return tufekKaliciTepme;
        return tabancaKaliciTepme;
    }

    public void SetPersistentRecoilProfile(int gunId, PersistentRecoilProfile profile)
    {
        if (profile == null) return;
        if (gunId == 2) pompaliKaliciTepme = profile;
        else if (gunId == 3) tufekKaliciTepme = profile;
        else tabancaKaliciTepme = profile;
    }

    public void ResetPersistentRecoilProfilesToIdeal()
    {
        tabancaKaliciTepme = PersistentRecoilProfile.CreateIdealPistol();
        pompaliKaliciTepme = PersistentRecoilProfile.CreateIdealShotgun();
        tufekKaliciTepme = PersistentRecoilProfile.CreateIdealRifle();
    }

    public void SetBaseFOV(float newFov)
    {
        baseFOV = Mathf.Clamp(newFov, 45f, 105f);
        _smoothedDynamicFOV = baseFOV;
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
        _wolfStrafeRoll = 0f;
        _wolfStrafeRollVel = 0f;
        _wolfInertiaPos = Vector3.zero;
        _wolfInertiaPosVel = Vector3.zero;
        _wolfInertiaRot = Vector3.zero;
        _wolfInertiaRotVel = Vector3.zero;
        _wolfStepTremorTimer = -1f;
        _wolfStepTremorAmp = 0f;
        _wolfStepTremorRot = Vector3.zero;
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
        _smoothedDynamicFOV = baseFOV;
        currentFlashAlpha = 0f;
        KickPosOffset = Vector3.zero;
        KickRotOffset = Vector3.zero;
        KickFOVOffset = 0f;
        _currentAnimCamRot = Quaternion.identity;
        _currentAnimCamPos = Vector3.zero;
        _animCamBoneActiveThisFrame = false;
        _currentAnimCamAngleDeg = 0f;
        _prevAnimClipName = "";
        _prevAnimClipTime = -1f;
        _prevRawAnimEuler = Vector3.zero;
        _prevRawAnimPos = Vector3.zero;
        _interruptCarryEuler = Vector3.zero;
        _interruptCarryPos = Vector3.zero;
        _animCamIsLocomotionLoop = false;
        _pendingAimKick = Vector2.zero;
        _recoverableAimKick = Vector2.zero;
        _persistentRecoveryDelay = 0f;

        transform.localPosition = initialLocalPos;
        float basePitch = cachedFPSCamera != null ? cachedFPSCamera.CurrentPitch : 0f;
        float baseYaw = cachedFPSCamera != null ? cachedFPSCamera.CurrentLocalYawOffset : 0f;
        transform.localRotation = Quaternion.Euler(basePitch, baseYaw, 0f);
        if (targetCamera != null)
        {
            targetCamera.fieldOfView = baseFOV;
        }
        if (WeaponSwaySystem.Instance != null)
        {
            WeaponSwaySystem.Instance.ClearAnimatedCameraDecoupling();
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

        // 2C. Yere iniş ağırlık yayı
        UpdateLandingSpring(dt);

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

        // 4B. Blender Animasyon Kamera Kemiği (Armature/camera) katkısı
        UpdateAnimatedCameraBone();

        // 4C. Kalıcı ateş geri tepmesini kamera bakış açısına işle (crosshair yeni yerinde kalır)
        UpdatePersistentAimKick(dt);

        // 5. Kameraya yerel rotasyon ve pozisyonu birleştirip uygula
        Quaternion baseRot = (cachedFPSCamera != null) ? Quaternion.Euler(cachedFPSCamera.CurrentPitch, cachedFPSCamera.CurrentLocalYawOffset, 0f) : transform.localRotation;
        Vector3 animCamWorldPos = baseRot * _currentAnimCamPos;
        Vector3 totalPosOffset = currentBobPos + _wolfInertiaPos + currentRecoilPos + _reloadCurrentPos + _lastShakePosOffset + animCamWorldPos + ExternalPosOffset + KickPosOffset + _landingPosOffset;
        Vector3 totalRotOffset = currentBobRot + _wolfInertiaRot + _wolfStepTremorRot + new Vector3(0f, 0f, _wolfStrafeRoll) + currentRecoilRot + _reloadCurrentRot + _lastShakeRotOffset + ExternalRotOffset + KickRotOffset + _landingRotOffset;

        transform.localPosition = initialLocalPos + totalPosOffset;
        transform.localRotation = baseRot * _currentAnimCamRot * Quaternion.Euler(totalRotOffset);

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
        return GetVisualAimRay(Vector2.zero, refreshCameraTransform: true);
    }

    public Ray GetVisualAimRay(Vector2 screenPixelOffset, bool refreshCameraTransform = true)
    {
        if (refreshCameraTransform)
        {
            Quaternion baseRot = (cachedFPSCamera != null)
                ? Quaternion.Euler(cachedFPSCamera.CurrentPitch, cachedFPSCamera.CurrentLocalYawOffset, 0f)
                : transform.localRotation;
            Vector3 animCamWorldPos = baseRot * _currentAnimCamPos;
            Vector3 totalPosOffset = currentBobPos + _wolfInertiaPos + currentRecoilPos + _reloadCurrentPos + _lastShakePosOffset + animCamWorldPos + ExternalPosOffset + KickPosOffset + _landingPosOffset;
            Vector3 totalRotOffset = currentBobRot + _wolfInertiaRot + _wolfStepTremorRot + new Vector3(0f, 0f, _wolfStrafeRoll) + currentRecoilRot + _reloadCurrentRot + _lastShakeRotOffset + ExternalRotOffset + KickRotOffset + _landingRotOffset;

            transform.localPosition = initialLocalPos + totalPosOffset;
            transform.localRotation = baseRot * _currentAnimCamRot * Quaternion.Euler(totalRotOffset);

            // 5B. Kafa (Kamera) ve Kollar (Armature) bağımsızlığı: aynı karede sıfır gecikmeli ters dönüşüm
            if (WeaponSwaySystem.Instance != null)
            {
                if (decoupleArmatureFromAnimCamera && enableAnimationCameraShake && _animCamBoneActiveThisFrame)
                {
                    WeaponSwaySystem.Instance.ApplyAnimatedCameraDecoupling(_currentAnimCamRot, _currentAnimCamPos);
                }
                else
                {
                    WeaponSwaySystem.Instance.ClearAnimatedCameraDecoupling();
                }
            }
        }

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
            screenPt += screenPixelOffset;
            screenPt.x = Mathf.Clamp(screenPt.x, 1f, Mathf.Max(1f, Screen.width - 1f));
            screenPt.y = Mathf.Clamp(screenPt.y, 1f, Mathf.Max(1f, Screen.height - 1f));
            return cam.ScreenPointToRay(screenPt);
        }

        float fallbackTan = (2f * Mathf.Tan(30f * Mathf.Deg2Rad)) / Mathf.Max(1f, Screen.height);
        Vector3 fallbackDir = transform.forward
            + transform.right * (screenPixelOffset.x * fallbackTan)
            + transform.up * (screenPixelOffset.y * fallbackTan);
        return new Ray(transform.position, fallbackDir.sqrMagnitude > 0.0001f ? fallbackDir.normalized : transform.forward);
    }

    /// <summary>
    /// Yere sert iniş anında CoD tarzı ağırlık çöküşü ve hafif baş eğimi uygular.
    /// </summary>
    public void TriggerLandingImpulse(float strength)
    {
        if (strength <= 0.001f || (cachedPlayer != null && cachedPlayer.IsDead)) return;
        float s = Mathf.Clamp(strength, 0f, 2f);
        _landingPosVel.y -= 0.72f * s;
        _landingRotVel.x += 24f * s;
        _landingRotVel.z += (Random.value > 0.5f ? 1f : -1f) * 8f * s;
    }

    private void UpdateLandingSpring(float dt)
    {
        if (cachedPlayer != null && cachedPlayer.IsDead)
        {
            _landingPosOffset = Vector3.zero;
            _landingPosVel = Vector3.zero;
            _landingRotOffset = Vector3.zero;
            _landingRotVel = Vector3.zero;
            return;
        }

        if (_landingPosOffset.sqrMagnitude < 0.0000001f
            && _landingPosVel.sqrMagnitude < 0.00001f
            && _landingRotOffset.sqrMagnitude < 0.00001f
            && _landingRotVel.sqrMagnitude < 0.0001f)
        {
            _landingPosOffset = Vector3.zero;
            _landingPosVel = Vector3.zero;
            _landingRotOffset = Vector3.zero;
            _landingRotVel = Vector3.zero;
            return;
        }

        const float stiffness = 190f;
        const float damping = 24f;
        float remaining = Mathf.Min(dt, 0.05f);
        const float maxSubStep = 0.01f;

        while (remaining > 0.00001f)
        {
            float step = Mathf.Min(remaining, maxSubStep);
            _landingPosVel += (-stiffness * _landingPosOffset - damping * _landingPosVel) * step;
            _landingPosOffset += _landingPosVel * step;
            _landingRotVel += (-stiffness * _landingRotOffset - damping * _landingRotVel) * step;
            _landingRotOffset += _landingRotVel * step;
            remaining -= step;
        }

        _landingPosOffset.y = Mathf.Clamp(_landingPosOffset.y, -0.14f, 0.03f);
        _landingRotOffset.x = Mathf.Clamp(_landingRotOffset.x, -3f, 6f);
        _landingRotOffset.z = Mathf.Clamp(_landingRotOffset.z, -4f, 4f);
    }

    /// <summary>
    /// Silah bazlı Wolfenstein tarzı ağırlıklı adım eğrisi + adım-kilitli topuk darbesi +
    /// strafe yana yatışı + kalkış/duruş topuk koyma (boot-plant) yayları.
    /// </summary>
    private void UpdateHeadBob(float dt)
    {
        if (dt <= 0.00001f)
            return;

        int activeGunId = cachedPlayer != null ? cachedPlayer.Right_Gun_ID : 1;
        CameraHeadBobProfile profile = useGlobalLocomotionBob ? GetActiveGlobalBobProfile() : GetBobProfile(activeGunId);
        float activeDamping = profile != null ? Mathf.Max(1f, profile.bobDamping) : 12f;
        bool isDead = cachedPlayer != null && cachedPlayer.IsDead;

        if (isDead)
        {
            float offBlend = 1f - Mathf.Exp(-activeDamping * dt);
            currentBobPos = Vector3.Lerp(currentBobPos, Vector3.zero, offBlend);
            currentBobRot = Vector3.Lerp(currentBobRot, Vector3.zero, offBlend);
            bobSprintBlend = Mathf.Lerp(bobSprintBlend, 0f, 1f - Mathf.Exp(-10f * dt));
            _wolfStrafeRoll = 0f;
            _wolfStrafeRollVel = 0f;
            _wolfInertiaPos = Vector3.zero;
            _wolfInertiaPosVel = Vector3.zero;
            _wolfInertiaRot = Vector3.zero;
            _wolfInertiaRotVel = Vector3.zero;
            _prevWorldHorizVel = Vector3.zero;
            _wasPhysicallyMovingForPlant = false;
            _wolfStepTremorTimer = -1f;
            _wolfStepTremorAmp = 0f;
            _wolfStepTremorRot = Vector3.zero;
            IsStrideStepDriverActive = false;
            IsStepBobbingActive = false;
            CurrentStepSpeedFactor = 0f;
            CurrentStepFrequency = 0f;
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

        Vector3 worldHoriz = Vector3.zero;
        Vector3 planarRight = cachedFPSCamera != null
            ? cachedFPSCamera.PlanarRight
            : (cachedPlayer != null ? cachedPlayer.transform.right : transform.right);
        Vector3 planarFwd = cachedFPSCamera != null
            ? cachedFPSCamera.PlanarForward
            : (cachedPlayer != null ? cachedPlayer.transform.forward : transform.forward);
        Vector2 localHorizVel = Vector2.zero;
        float horizSpeed = 0f;
        if (cachedRigidbody != null)
        {
            worldHoriz = new Vector3(cachedRigidbody.linearVelocity.x, 0f, cachedRigidbody.linearVelocity.z);
            horizSpeed = worldHoriz.magnitude;
            localHorizVel.x = Vector3.Dot(worldHoriz, planarRight);
            localHorizVel.y = Vector3.Dot(worldHoriz, planarFwd);
        }

        float walkRef = cachedMoveController != null ? Mathf.Max(1f, cachedMoveController.charspeed) : 10f;
        bool isPhysicallyMoving = cachedRigidbody != null ? (horizSpeed > 0.35f) : hasInput;
        bool isBobbing = isGrounded && isPhysicallyMoving;
        float speedFactor = cachedRigidbody != null ? Mathf.Clamp01(horizSpeed / (walkRef * 0.65f)) : (hasInput ? 1f : 0f);

        bool isSprinting = allowInput && isBobbing && (cachedMoveController != null
            ? (cachedMoveController.IsSprinting && !cachedMoveController.IsSprintSuppressedBySlowSpeed && !cachedMoveController.IsMoveBlockedByWall)
            : ((Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
               && (cachedPlayer == null || cachedPlayer.IsSprintAllowed)));

        // --- A. WOLFENSTEIN STRAFE YATISI & KALKIS/DURUS TOPUK KOYMA ---
        float cadenceScale = enableWolfensteinLocomotionFeel
            ? Mathf.Clamp(wolfensteinStepCadenceMultiplier, 0.5f, 3.0f)
            : 1f;
        if (enableWolfensteinLocomotionFeel && !SuppressHeadBob)
        {
            // 1. Gercek yanal hiza bagli yumusak kamera yatisi (A/D strafe roll)
            float latNorm = Mathf.Clamp(localHorizVel.x / Mathf.Max(2f, walkRef), -1.25f, 1.25f);
            float effectiveStrafeRoll = wolfensteinStrafeRoll + (profile != null ? profile.strafeRoll : 0f);
            float targetRoll = -latNorm * effectiveStrafeRoll * (isGrounded ? 1f : 0.45f);

            const float rollK = 145f;
            const float rollC = 21f;
            float rollRem = Mathf.Min(dt, 0.05f);
            while (rollRem > 0.00001f)
            {
                float s = Mathf.Min(rollRem, 0.01f);
                _wolfStrafeRollVel += ((targetRoll - _wolfStrafeRoll) * rollK - _wolfStrafeRollVel * rollC) * s;
                _wolfStrafeRoll += _wolfStrafeRollVel * s;
                rollRem -= s;
            }
            _wolfStrafeRoll = Mathf.Clamp(_wolfStrafeRoll, -6.5f, 6.5f);

            // 2. Kalkis egimi & ani durus topuk koyma (dunya uzayinda ivme — hizli fare donusu sahte darbe uretmez)
            Vector3 worldAccel = (worldHoriz - _prevWorldHorizVel) / Mathf.Max(0.004f, dt);
            float prevSpeed = _prevWorldHorizVel.magnitude;
            bool stoppedHard = isGrounded
                               && prevSpeed > 2.6f
                               && ((_wasPhysicallyMovingForPlant && !isPhysicallyMoving)
                                   || ((prevSpeed - horizSpeed > 1.0f)
                                       && worldAccel.sqrMagnitude > 35f * 35f
                                       && Vector3.Dot(worldAccel, _prevWorldHorizVel) < -0.5f * prevSpeed * 35f));

            if (stoppedHard && wolfensteinStopPlantWeight > 0.001f && Time.time - _lastPlantImpulseTime > 0.14f)
            {
                _lastPlantImpulseTime = Time.time;
                float plantStr = Mathf.Clamp01(prevSpeed / Mathf.Max(4f, walkRef * 1.45f)) * wolfensteinStopPlantWeight;
                Vector3 stopDirWorld = _prevWorldHorizVel / Mathf.Max(0.001f, prevSpeed);
                Vector2 stopDir = new Vector2(Vector3.Dot(stopDirWorld, planarRight), Vector3.Dot(stopDirWorld, planarFwd));
                _wolfInertiaPosVel.y -= 0.78f * plantStr;
                _wolfInertiaPosVel.x += stopDir.x * 0.12f * plantStr;
                _wolfInertiaPosVel.z += stopDir.y * 0.18f * plantStr;
                _wolfInertiaRotVel.x += (5.5f + stopDir.y * 12.5f) * plantStr;
                _wolfInertiaRotVel.z -= stopDir.x * 4.5f * plantStr;
            }

            float fwdLean = isGrounded ? Mathf.Clamp(localHorizVel.y / Mathf.Max(4f, walkRef * 1.8f), -0.6f, 1.0f) : 0f;
            Vector3 targetInertiaPos = Vector3.zero;
            Vector3 targetInertiaRot = new Vector3(fwdLean * 0.35f * wolfensteinStopPlantWeight, 0f, 0f);

            float springCadence = Mathf.Lerp(1f, cadenceScale, 0.55f);
            float inertK = 140f * springCadence;
            float inertC = 19.5f * Mathf.Sqrt(springCadence);
            float inRem = Mathf.Min(dt, 0.05f);
            while (inRem > 0.00001f)
            {
                float s = Mathf.Min(inRem, 0.01f);
                _wolfInertiaPosVel += ((targetInertiaPos - _wolfInertiaPos) * inertK - _wolfInertiaPosVel * inertC) * s;
                _wolfInertiaPos += _wolfInertiaPosVel * s;
                _wolfInertiaRotVel += ((targetInertiaRot - _wolfInertiaRot) * inertK - _wolfInertiaRotVel * inertC) * s;
                _wolfInertiaRot += _wolfInertiaRotVel * s;
                inRem -= s;
            }

            _wolfInertiaPos.x = Mathf.Clamp(_wolfInertiaPos.x, -0.055f, 0.055f);
            _wolfInertiaPos.y = Mathf.Clamp(_wolfInertiaPos.y, -0.11f, 0.055f);
            _wolfInertiaPos.z = Mathf.Clamp(_wolfInertiaPos.z, -0.06f, 0.06f);
            _wolfInertiaRot.x = Mathf.Clamp(_wolfInertiaRot.x, -4.0f, 5.5f);
            _wolfInertiaRot.y = Mathf.Clamp(_wolfInertiaRot.y, -2.5f, 2.5f);
            _wolfInertiaRot.z = Mathf.Clamp(_wolfInertiaRot.z, -2.8f, 2.8f);
        }
        else
        {
            float decay = 1f - Mathf.Exp(-14f * dt);
            _wolfStrafeRoll = Mathf.Lerp(_wolfStrafeRoll, 0f, decay);
            _wolfStrafeRollVel = 0f;
            _wolfInertiaPos = Vector3.Lerp(_wolfInertiaPos, Vector3.zero, decay);
            _wolfInertiaPosVel = Vector3.zero;
            _wolfInertiaRot = Vector3.Lerp(_wolfInertiaRot, Vector3.zero, decay);
            _wolfInertiaRotVel = Vector3.zero;
            _wolfStepTremorTimer = -1f;
            _wolfStepTremorAmp = 0f;
            _wolfStepTremorRot = Vector3.Lerp(_wolfStepTremorRot, Vector3.zero, decay);
        }

        _prevWorldHorizVel = worldHoriz;
        _wasPhysicallyMovingForPlant = isPhysicallyMoving;

        // --- B. HIBRIT WOLFENSTEIN ADIM SALINIMI & ADIM-KILITLI AYAK SESI ---
        bool animCamLoopActive = enableAnimationCameraShake && animCameraShakeIntensity > 0.001f && _animCamIsLocomotionLoop;
        float hybridScale = animCamLoopActive
            ? (enableWolfensteinLocomotionFeel ? Mathf.Clamp01(wolfensteinHybridAnimCamScale) : 0f)
            : 1f;

        if (!enableHeadBob || SuppressHeadBob || profile == null)
        {
            float offBlend = 1f - Mathf.Exp(-activeDamping * dt);
            currentBobPos = Vector3.Lerp(currentBobPos, Vector3.zero, offBlend);
            currentBobRot = Vector3.Lerp(currentBobRot, Vector3.zero, offBlend);
            bobSprintBlend = Mathf.Lerp(bobSprintBlend, 0f, 1f - Mathf.Exp(-10f * dt));
            _wolfStepTremorTimer = -1f;
            _wolfStepTremorAmp = 0f;
            _wolfStepTremorRot = Vector3.zero;
            IsStrideStepDriverActive = false;
            IsStepBobbingActive = false;
            CurrentStepSpeedFactor = 0f;
            CurrentStepFrequency = 0f;
            return;
        }

        bobSprintBlend = Mathf.Lerp(bobSprintBlend, isSprinting ? 1f : 0f, 1f - Mathf.Exp(-10f * dt));

        float tempo = cachedMoveController != null ? Mathf.Clamp(cachedMoveController.LocomotionTempoScale, 0.45f, 1.15f) : 1f;
        float activeFreq = Mathf.Lerp(profile.walkFrequency, profile.sprintFrequency, bobSprintBlend) * tempo * cadenceScale;
        float activePosX = Mathf.Lerp(profile.walkPosX, profile.sprintPosX, bobSprintBlend);
        float activePosY = Mathf.Lerp(profile.walkPosY, profile.sprintPosY, bobSprintBlend);
        float activeRoll = Mathf.Lerp(profile.walkRoll, profile.sprintRoll, bobSprintBlend);
        float activePitch = Mathf.Lerp(profile.walkPitch, profile.sprintPitch, bobSprintBlend);
        float activeYaw = Mathf.Lerp(profile.walkYaw, profile.sprintYaw, bobSprintBlend);
        float mult = profile.overallMultiplier * hybridScale;

        Vector3 targetBobPos = Vector3.zero;
        Vector3 targetBobRot = Vector3.zero;
        bool strideDriven = enableWolfensteinLocomotionFeel && isBobbing;
        IsStrideStepDriverActive = strideDriven;
        IsStepBobbingActive = isBobbing && !PlayerSlideController.IsSlidingActive;
        CurrentStepSpeedFactor = isBobbing ? speedFactor : 0f;
        CurrentStepFrequency = activeFreq;

        if (isBobbing)
        {
            _prevBobTimer = bobTimer;
            bobTimer = (bobTimer + dt * activeFreq) % (4f * Mathf.PI);

            // Topuk yere degis anini (PI = sol ayak, 3*PI = sag ayak) tam yakala
            bool crossedLeft = (_prevBobTimer < Mathf.PI && bobTimer >= Mathf.PI);
            bool crossedRight = (_prevBobTimer < 3f * Mathf.PI && bobTimer >= 3f * Mathf.PI);
            if (enableWolfensteinLocomotionFeel && (crossedLeft || crossedRight))
            {
                _lastStepFootSign = crossedLeft ? -1 : 1;
                float stepWeight = wolfensteinStepImpactWeight * speedFactor;
                if (stepWeight > 0.001f)
                {
                    _wolfInertiaPosVel.y -= (isSprinting ? 0.82f : 0.46f) * stepWeight;
                    _wolfInertiaRotVel.x += (isSprinting ? 18.0f : 9.5f) * stepWeight;
                    _wolfInertiaRotVel.z += _lastStepFootSign * (isSprinting ? 4.8f : 2.5f) * stepWeight;
                }
                if (wolfensteinStepMicroTremor > 0.001f && !PlayerSlideController.IsSlidingActive)
                {
                    _wolfStepTremorTimer = 0f;
                    _wolfStepTremorFootSign = _lastStepFootSign;
                    _wolfStepTremorAmp = wolfensteinStepMicroTremor * (isSprinting ? 0.90f : 0.55f) * speedFactor;
                }
                OnStrideFootstep?.Invoke(isSprinting, speedFactor);
            }

            float halfSin = Mathf.Sin(bobTimer * 0.5f);
            float fullCos = Mathf.Cos(bobTimer);

            // Asimetrik Wolfenstein agirlikli adim egrisi (ustte yumusak suzulme, dipte tok basma)
            float rawDrop = (1f - fullCos) * 0.5f;
            float shapedDrop = enableWolfensteinLocomotionFeel ? Mathf.Pow(rawDrop, 1.38f) : rawDrop;

            if (enableWolfensteinLocomotionFeel)
            {
                float vertHybrid = (animCamLoopActive && wolfensteinHybridAnimCamScale > 0.05f)
                    ? Mathf.Max(hybridScale, 0.72f)
                    : hybridScale;
                float vertImpactScale = Mathf.Clamp(0.5f + 0.5f * wolfensteinStepImpactWeight, 0.4f, 1.8f);
                float vertMult = profile.overallMultiplier * vertHybrid * vertImpactScale;
                float centeredWave = shapedDrop - 0.28f;

                targetBobPos.x = halfSin * activePosX * speedFactor * vertMult * Mathf.Lerp(1.85f, 2.35f, bobSprintBlend);
                targetBobPos.y = -centeredWave * activePosY * speedFactor * vertMult * Mathf.Lerp(1.65f, 1.85f, bobSprintBlend);

                float subtleVerticalPitchPlay = -Mathf.Sin(bobTimer) * Mathf.Lerp(0.10f, 0.20f, bobSprintBlend) * speedFactor * vertHybrid * vertImpactScale;
                targetBobRot.x = centeredWave * activePitch * speedFactor * vertMult * Mathf.Lerp(1.55f, 1.75f, bobSprintBlend) + subtleVerticalPitchPlay;
                float strideYaw = useGlobalLocomotionBob ? activeYaw : Mathf.Lerp(0.32f, Mathf.Max(activeYaw, 0.85f), bobSprintBlend);
                targetBobRot.y = halfSin * strideYaw * speedFactor * vertMult;
                targetBobRot.z = -halfSin * activeRoll * speedFactor * mult * 0.70f;
            }
            else
            {
                targetBobPos.x = halfSin * activePosX * speedFactor * mult;
                targetBobPos.y = -shapedDrop * activePosY * speedFactor * mult;
                targetBobRot.x = shapedDrop * activePitch * speedFactor * mult;
                targetBobRot.y = halfSin * activeYaw * speedFactor * mult;
                targetBobRot.z = -halfSin * activeRoll * speedFactor * mult;
            }
        }
        else if (currentBobPos.sqrMagnitude < 0.000001f && currentBobRot.sqrMagnitude < 0.0001f)
        {
            bobTimer = 0f;
            _prevBobTimer = 0f;
        }

        if (!enableWolfensteinLocomotionFeel || SuppressHeadBob || PlayerSlideController.IsSlidingActive || wolfensteinStepMicroTremor <= 0.001f)
        {
            _wolfStepTremorTimer = -1f;
            _wolfStepTremorAmp = 0f;
            _wolfStepTremorRot = Vector3.zero;
        }
        else if (_wolfStepTremorTimer >= 0f)
        {
            _wolfStepTremorTimer += dt;
            if (_wolfStepTremorTimer >= WolfStepTremorDuration)
            {
                _wolfStepTremorTimer = -1f;
                _wolfStepTremorAmp = 0f;
                _wolfStepTremorRot = Vector3.zero;
            }
            else
            {
                Vector3 rawTremor;
                if (AnimatedCameraCurveDatabase.TryEvaluate(PistolFireClipName, _wolfStepTremorTimer, out Vector3 fireEuler))
                {
                    rawTremor = new Vector3(
                        fireEuler.x * _wolfStepTremorAmp,
                        fireEuler.y * _wolfStepTremorAmp * _wolfStepTremorFootSign,
                        fireEuler.z * _wolfStepTremorAmp * 0.60f * _wolfStepTremorFootSign);
                }
                else
                {
                    float env = Mathf.Exp(-24f * _wolfStepTremorTimer);
                    float wave = Mathf.Sin(_wolfStepTremorTimer * 188f) * env;
                    rawTremor = new Vector3(
                        -0.75f * wave * _wolfStepTremorAmp,
                        0.06f * wave * _wolfStepTremorAmp * _wolfStepTremorFootSign,
                        0.24f * wave * _wolfStepTremorAmp * _wolfStepTremorFootSign);
                }

                _wolfStepTremorRot = new Vector3(
                    Mathf.Clamp(rawTremor.x, -0.8f, 0.8f),
                    Mathf.Clamp(rawTremor.y, -0.35f, 0.35f),
                    Mathf.Clamp(rawTremor.z, -0.45f, 0.45f));
            }
        }

        float effectiveDamping = (enableWolfensteinLocomotionFeel && isBobbing)
            ? Mathf.Max(activeDamping * cadenceScale, 26f)
            : activeDamping;
        float blend = 1f - Mathf.Exp(-effectiveDamping * dt);
        currentBobPos = Vector3.Lerp(currentBobPos, targetBobPos, blend);
        currentBobRot = Vector3.Lerp(currentBobRot, targetBobRot, blend);
    }

    /// <summary>
    /// Koşma ve ateş etme anlarında dinamik FOV değişimi
    /// </summary>
    private void UpdateDynamicFOV(float dt)
    {
        float animCamFovOffset = (enableAnimationCameraShake && enableAnimCameraFovKick)
            ? Mathf.Clamp(-_currentAnimCamPos.z * 85f, -2.5f, 7.5f)
            : 0f;

        if (!enableDynamicFOV || targetCamera == null)
        {
            targetConcussiveFOV = 0f;
            currentConcussiveFOV = 0f;
            _smoothedDynamicFOV = baseFOV;
            if (targetCamera != null)
            {
                float desired = Mathf.Clamp(baseFOV + animCamFovOffset, 35f, 120f);
                if (Mathf.Abs(targetCamera.fieldOfView - desired) > 0.0001f)
                    targetCamera.fieldOfView = desired;
            }
            UpdateVignetteGuiRelay();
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
            ? (cachedMoveController.IsSprinting && !cachedMoveController.IsMoveBlockedByWall && !cachedMoveController.IsSprintSuppressedBySlowSpeed)
            : (isMoving && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
               && (cachedPlayer == null || cachedPlayer.IsSprintAllowed)));

        float effectiveBaseFOV = baseFOV;

        float targetFOV = effectiveBaseFOV + (isSprinting ? sprintFOVOffset : 0f) + SlideFOVOffset + KickFOVOffset + SlowMoFOVOffset + currentConcussiveFOV;
        _smoothedDynamicFOV = Mathf.Lerp(_smoothedDynamicFOV, targetFOV, 1f - Mathf.Exp(-fovTransitionSpeed * dt));
        float finalFov = Mathf.Clamp(_smoothedDynamicFOV + animCamFovOffset, 35f, 120f);
        if (Mathf.Abs(targetCamera.fieldOfView - finalFov) > 0.0001f)
        {
            targetCamera.fieldOfView = finalFov;
        }
        UpdateVignetteGuiRelay();
    }

    private void UpdateVignetteGuiRelay()
    {
        if (_guiRelay == null) return;
        bool lowHealthActive = enableLowHealthVignette && vignetteTexture != null && cachedPlayer != null
            && cachedPlayer.Max_Health > 0f
            && cachedPlayer.Current_Health > 0f
            && (cachedPlayer.Current_Health / cachedPlayer.Max_Health) <= lowHealthThreshold;
        bool flashActive = enableDamageFlash && currentFlashAlpha > 0.005f;
        bool slowMoActive = vignetteTexture != null && SlowMoVignetteIntensity > 0.005f;
        _guiRelay.SetActive(lowHealthActive || flashActive || slowMoActive);
    }

    /// <summary>
    /// Hasar anında ekran flaşı, düşük can vinyeti ve slow-mo kenar efektini çizer
    /// </summary>
    private void DrawGuiInternal()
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

        WeaponAnimationSystem animSys = WeaponAnimationSystem.Instance;
        bool isDualReload = animSys != null ? animSys.IsDualWieldActive : (cachedPlayer != null && cachedPlayer.Dual_Weapon_Mode);
        bool hasAnimReloadCurve = isDualReload
            ? AnimatedCameraCurveDatabase.HasClip("Right_Pistol_Reload")
            : AnimatedCameraCurveDatabase.HasClip("Pistol_Reload_Fixed");
        if (enableAnimationCameraShake
            && animCameraShakeIntensity > 0.001f
            && (type == ReloadImpulseType.PistolMagOut
                || type == ReloadImpulseType.PistolMagIn
                || type == ReloadImpulseType.PistolRack)
            && hasAnimReloadCurve)
        {
            return;
        }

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

    private void ApplyPersistentAimKick(int gunId, bool isLeftHand)
    {
        if (!enablePersistentFireRecoil) return;

        PersistentRecoilProfile p = GetPersistentRecoilProfile(gunId);
        if (p == null) return;

        float pitchUp = p.pitchKick * Random.Range(0.88f, 1.12f);
        float yawRight;

        bool isDual = cachedPlayer != null && cachedPlayer.Dual_Weapon_Mode;
        if (isDual && p.dualHandYawBias > 0.01f)
        {
            float handSign = isLeftHand ? -1f : 1f;
            float randYaw = Random.Range(-p.yawKick, p.yawKick);
            float biasedYaw = handSign * p.yawKick * Random.Range(0.45f, 1.0f);
            yawRight = Mathf.Lerp(randYaw, biasedYaw, Mathf.Clamp01(p.dualHandYawBias));
        }
        else
        {
            yawRight = Random.Range(-p.yawKick, p.yawKick);
        }

        _pendingAimKick += new Vector2(yawRight, pitchUp);
        _pendingAimKick = new Vector2(
            Mathf.Clamp(_pendingAimKick.x, -12f, 12f),
            Mathf.Clamp(_pendingAimKick.y, -6f, 16f));

        if (p.recoveryRatio > 0.001f)
        {
            float rec = Mathf.Clamp01(p.recoveryRatio);
            _recoverableAimKick += new Vector2(yawRight * rec, pitchUp * rec);
            _recoverableAimKick = new Vector2(
                Mathf.Clamp(_recoverableAimKick.x, -12f, 12f),
                Mathf.Clamp(_recoverableAimKick.y, -6f, 16f));
            _persistentRecoveryDelay = 0.065f;
        }
        else
        {
            _recoverableAimKick = Vector2.zero;
        }

        _activePersistentSnap = Mathf.Clamp(p.kickSnappiness, 8f, 60f);
        _activePersistentRecoverySpeed = Mathf.Clamp(p.recoverySpeed, 2f, 25f);
    }

    private void UpdatePersistentAimKick(float dt)
    {
        if (cachedFPSCamera == null || dt <= 0.00001f || Time.timeScale <= 0.0001f)
            return;

        if (cachedPlayer != null && cachedPlayer.IsDead)
        {
            _pendingAimKick = Vector2.zero;
            _recoverableAimKick = Vector2.zero;
            _persistentRecoveryDelay = 0f;
            return;
        }

        // Oyuncu fareyi ters yöne çektiyse otomatik geri dönüşü anında iptal et
        Vector2 playerLook = cachedFPSCamera.LastLookDelta;
        if (_recoverableAimKick.y > 0f && playerLook.y < -0.001f)
        {
            _recoverableAimKick.y = Mathf.Max(0f, _recoverableAimKick.y + playerLook.y);
        }
        else if (_recoverableAimKick.y < 0f && playerLook.y > 0.001f)
        {
            _recoverableAimKick.y = Mathf.Min(0f, _recoverableAimKick.y + playerLook.y);
        }

        if (Mathf.Abs(_recoverableAimKick.x) > 0.0001f
            && Mathf.Abs(playerLook.x) > 0.001f
            && Mathf.Sign(playerLook.x) == -Mathf.Sign(_recoverableAimKick.x))
        {
            _recoverableAimKick.x = Mathf.MoveTowards(_recoverableAimKick.x, 0f, Mathf.Abs(playerLook.x));
        }

        if (_pendingAimKick.sqrMagnitude > 0.000001f)
        {
            float t = 1f - Mathf.Exp(-_activePersistentSnap * dt);
            Vector2 step = _pendingAimKick * t;
            if ((_pendingAimKick - step).sqrMagnitude < 0.000004f)
            {
                step = _pendingAimKick;
            }
            _pendingAimKick -= step;
            cachedFPSCamera.AddAimKick(step.y, step.x);
        }

        if (_persistentRecoveryDelay > 0f)
        {
            _persistentRecoveryDelay = Mathf.Max(0f, _persistentRecoveryDelay - dt);
        }
        else if (_recoverableAimKick.sqrMagnitude > 0.000001f)
        {
            float rt = 1f - Mathf.Exp(-_activePersistentRecoverySpeed * dt);
            Vector2 recStep = _recoverableAimKick * rt;
            if ((_recoverableAimKick - recStep).sqrMagnitude < 0.000004f)
            {
                recStep = _recoverableAimKick;
            }
            _recoverableAimKick -= recStep;
            cachedFPSCamera.AddAimKick(-recStep.y, -recStep.x);
        }
    }

    /// <summary>
    /// Tabanca (Pistol): Inspector'daki tabancaProfili değerlerini uygular
    /// </summary>
    public void ShakePistol(bool isLeftHand = false)
    {
        ApplyPersistentAimKick(1, isLeftHand);
        if (!enableProceduralFireRecoil)
        {
            return;
        }
        bool isDual = cachedPlayer != null && cachedPlayer.Dual_Weapon_Mode;
        bool hasAnimCurveForHand = isDual
            ? AnimatedCameraCurveDatabase.HasClip(isLeftHand ? "Left_Pistol_Fire" : "Right_Pistol_Fire")
            : (!isLeftHand && (HasAnimatedCameraDatabase || _hasAnimCamRest));
        if (enableAnimationCameraShake
            && animCameraShakeIntensity > 0.001f
            && suppressProceduralPistolFireWhenAnimated
            && hasAnimCurveForHand)
        {
            return;
        }
        ApplyRecoilProfile(tabancaProfili, isLeftHand);
    }

    /// <summary>
    /// Pompalı (Shotgun): Inspector'daki pompaliProfili değerlerini uygular
    /// </summary>
    public void ShakeShotgun(bool isLeftHand = false)
    {
        ApplyPersistentAimKick(2, isLeftHand);
        if (!enableProceduralFireRecoil)
        {
            return;
        }
        bool isDual = cachedPlayer != null && cachedPlayer.Dual_Weapon_Mode;
        string shotAnimKey = isDual
            ? (isLeftHand ? "Left_Shotgun_Fire" : "Right_Shotgun_Fire")
            : "Shotgun_Fire_Fixed";
        if (enableAnimationCameraShake
            && animCameraShakeIntensity > 0.001f
            && suppressProceduralPistolFireWhenAnimated
            && AnimatedCameraCurveDatabase.HasClip(shotAnimKey))
        {
            return;
        }
        ApplyRecoilProfile(pompaliProfili, isLeftHand);
    }

    /// <summary>
    /// Otomatik Tüfek / AK-47: Inspector'daki tufekProfili değerlerini uygular
    /// </summary>
    public void ShakeRifle(bool isLeftHand = false)
    {
        ApplyPersistentAimKick(3, isLeftHand);
        if (!enableProceduralFireRecoil)
        {
            return;
        }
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

