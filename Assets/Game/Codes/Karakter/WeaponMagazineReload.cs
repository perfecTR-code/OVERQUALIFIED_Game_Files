using System.Collections;
using UnityEngine;

/// <summary>
/// Silah Şarjör Yenileme (Magazine Reload) Sistemi.
/// Tabanca (Pistol_L) veya Tüfek (AK74) objelerine eklenir.
/// 
/// Tabanca için pörtleme (dışa taşma), geri sıçrama ve açı sapması tamamen çözülmüştür:
/// 1. Sol el tabancanın altına uzanır (Frame 0-14, kilitli).
/// 2. Şarjör mekanik olarak yuvadan aşağı ve sola çekilir (Frame 14-20).
/// 3. Şarjör ekran/kamera altına doğru düşerek görüş alanından çıkar (Frame 20-36).
/// 4. Kamera altında yeni şarjör ele alınır ve yuvaya doğru yükselir (Frame 36-44).
/// 5. Yuvaya giriş: X=0, Z=0 ve Rot=0 hizasında, tek bir pürüzsüz yukarı hareketle yuvaya kayar (Frame 44-50).
///    Asla geri çıkmaz, kabza duvarlarını delmez, sürgüden yukarı taşmaz.
/// 6. Şarjör yuvaya tam oturup kilitlenir (Frame 50-72).
/// </summary>
public class WeaponMagazineReload : MonoBehaviour
{
    [System.Serializable]
    public struct KeyframePoint
    {
        public float time;
        public Vector3 posOffset;
        public Vector3 rotOffset;

        public KeyframePoint(float t, Vector3 pos, Vector3 rot)
        {
            time = t;
            posOffset = pos;
            rotOffset = rot;
        }
    }

    [Header("Şarjör Referansı")]
    [Tooltip("Silahın şarjör objesi (Örn: Pistol_L_Mag). Boş bırakılırsa hiyerarşide otomatik aranır.")]
    public Transform magazine;

    [Tooltip("Bu silah bir tabanca mı? (Boşsa isimden otomatik algılanır)")]
    public bool isPistol = true;

    [Tooltip("Sol el simetrik 2 elli reload için yatay (X) eksenini ve yaw/roll açılarını aynalar")]
    public bool mirrorHorizontalX = false;

    [Header("Sol El Final 2 Elli Tabanca Reload")]
    [Tooltip("Açıkken sol el 2 elli tabanca reload için final Blender animasyonundan çıkarılan taze şarjör yolunu kullanır")]
    public bool useLeftTwoHandFinalPistolTrack = false;

    [Header("Fiziksel Şarjör Düşürme (Rigidbody)")]
    [Tooltip("Açıkken şarjör koptuğu anda dünyaya gerçek Rigidbody ile düşen ayrı bir şarjör fırlatılır")]
    public bool dropPhysicalMagazine = true;

    [Tooltip("Yere düşen şarjörün sahnede kalma süresi (saniye)")]
    [Range(2f, 30f)]
    public float droppedMagLifetime = 10f;

    [Tooltip("Şarjörün yuvadan aşağı fırlama hızı (m/s)")]
    [Range(0.2f, 8f)]
    public float dropEjectSpeed = 2.60f;

    [Tooltip("Şarjörün yana doğru hafif savrulma hızı (m/s)")]
    [Range(0f, 2f)]
    public float dropOutwardSpeed = 0.12f;

    [Tooltip("Şarjörün yere hızlı ve tok düşmesi için ekstra aşağı yerçekimi ivmesi (m/s²)")]
    [Range(0f, 35f)]
    public float extraDropGravity = 14f;

    [Header("Mekanik Hareket Ayarları")]
    [Tooltip("Şarjörün toplam animasyon süresi (saniye). Karakter kodundan animasyon klibi süresiyle beslenir.")]
    public float reloadDuration = 2.08f;

    [Header("Bağımsız Şarjör Hareket Hızı (Tüfek / AK-74)")]
    [Tooltip("Açıkken (ve tabanca değilse) şarjör kendi hız çarpanıyla tamamen bağımsız hareket eder.")]
    public bool useIndependentAnimationSpeed = true;

    [Tooltip("1.0x hızda bağımsız şarjör hareketinin baz süresi (saniye)")]
    public float independentBaseDuration = 1.4f;

    [Tooltip("Şarjör hareket hızı çarpanı (1.0 = normal, 2.0 = 2 kat hızlı, 0.5 = yarı hız). Sadece şarjör objesini etkiler.")]
    [Range(0.10f, 3.00f)]
    public float animationSpeed = 1.0f;

    [Tooltip("Şarjörün aşağı düşme derinlik çarpanı (1.0 = Orijinal Blender derinliği)")]
    [Range(0.2f, 2.0f)]
    public float dropDepthMultiplier = 1.0f;

    [Tooltip("Şarjörün sola açılma çarpanı (1.0 = Orijinal Blender sola açılması)")]
    [Range(0.2f, 2.0f)]
    public float dropSpreadMultiplier = 1.0f;

    [Header("Şarjör Boyut ve Pörtlemeyi Önleme Ayarları")]
    [Tooltip("Şarjörün genişlik (X), yükseklik (Y) ve derinlik (Z) ölçek çarpanı. Kabza dışına taşmasını %100 engeller.")]
    public Vector3 magazineScaleMultiplier = new Vector3(0.88f, 0.96f, 0.90f);

    [Tooltip("Şarjör yuvaya girerken üst kısmının sürgüden/namludan taşmasını engelleyen illüzyon modu")]
    public bool enableHalfwayIllusion = true;

    [Tooltip("Şarjörün yuvaya girişinde tepe noktasının aşamayacağı tavan (0 = tam kilit noktası)")]
    public float maxInsertionY = 0f;

    [Header("Geriye Dönük Uyumluluk (Opsiyonel)")]
    [System.Obsolete("Artık kullanılmıyor.")]
    public string handBoneName = "hand_L.L";

    [System.Obsolete("Artık kullanılmıyor.")]
    public Transform handSocket;

    [System.Obsolete("Artık kullanılmıyor.")]
    public float slideOutDistance = 0.05f;

    [System.Obsolete("Artık kullanılmıyor.")]
    public float handAttachNormalized = 0.20f;

    [System.Obsolete("Artık kullanılmıyor.")]
    public float insertStartNormalized = 0.60f;

    [System.Obsolete("Artık kullanılmıyor.")]
    public float lockInNormalized = 0.77f;

    [System.Obsolete("Artık kullanılmıyor.")]
    public Vector3 handLocalPositionOffset = Vector3.zero;

    [System.Obsolete("Artık kullanılmıyor.")]
    public Vector3 handLocalRotationOffset = Vector3.zero;

    [Header("Ses Efektleri (İsteğe Bağlı)")]
    public AudioClip magOutSound;
    public AudioClip magInSound;
    public AudioSource audioSource;

    // Orijinal durum kayıtları (Silah lokalinde kalması için)
    private Transform _originParent;
    private Vector3 _originLocalPos;
    private Quaternion _originLocalRot;
    private Vector3 _originLocalScale;
    private bool _initialized = false;
    private bool _isReloading = false;
    private Coroutine _reloadRoutine;
    private Renderer[] _magazineRenderers;

    private sealed class DroppedMagazineBehaviour : MonoBehaviour
    {
        public float lifetime = 10f;
        public float extraGravity = 14f;
        private int _bounceCount = 0;
        private float _spawnTime;
        private AudioSource _clatterSource;
        private Rigidbody _rb;
        private bool _groundedOnce = false;

        private void Awake()
        {
            _spawnTime = Time.time;
            _rb = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            if (_rb != null && !_rb.IsSleeping() && extraGravity > 0.01f)
            {
                float g = _groundedOnce ? extraGravity * 0.25f : extraGravity;
                _rb.AddForce(Vector3.down * g, ForceMode.Acceleration);
            }
        }

        private void Update()
        {
            if (Time.time - _spawnTime >= lifetime)
            {
                if (pooledReuse)
                {
                    if (_rb != null && !_rb.isKinematic)
                    {
                        _rb.linearVelocity = Vector3.zero;
                        _rb.angularVelocity = Vector3.zero;
                    }
                    gameObject.SetActive(false);
                }
                else
                {
                    Destroy(gameObject);
                }
            }
        }

        [HideInInspector] public bool pooledReuse;

        public void ResetForReuse()
        {
            _spawnTime = Time.time;
            _groundedOnce = false;
            _bounceCount = 0;
        }

        private void OnCollisionEnter(Collision collision)
        {
            _groundedOnce = true;
            if (_bounceCount >= 2) return;
            if (collision.relativeVelocity.magnitude <= 0.75f) return;

            _bounceCount++;
            AudioClip clip = null;
            if (WeaponAudioSystem.Instance != null)
            {
                clip = WeaponAudioSystem.Instance.magOutClip != null
                    ? WeaponAudioSystem.Instance.magOutClip
                    : WeaponAudioSystem.Instance.impactMetalClip;
            }
            if (clip == null) return;

            if (_clatterSource == null)
            {
                _clatterSource = gameObject.AddComponent<AudioSource>();
                _clatterSource.spatialBlend = 1f;
                _clatterSource.minDistance = 1f;
                _clatterSource.maxDistance = 18f;
                _clatterSource.playOnAwake = false;
            }

            _clatterSource.pitch = Random.Range(1.15f, 1.35f) * SlowMotionController.CurrentAudioPitch;
            float vol = _bounceCount == 1 ? 0.38f : 0.22f;
            _clatterSource.PlayOneShot(clip, vol);
        }
    }

    private const float PistolTotalFrames = 72f;
    private const float PistolMagOutNorm = 14f / PistolTotalFrames;         // Frame 14
    private const float PistolMagExitNorm = 20f / PistolTotalFrames;        // Frame 20
    private const float PistolMagPhysicalShowNorm = 32f / PistolTotalFrames; // Frame 32: yeni şarjör alttan gelir
    private const float PistolMagRiseNorm = 36f / PistolTotalFrames;        // Frame 36
    private const float PistolMagInsertStartNorm = 44f / PistolTotalFrames; // Frame 44
    private const float PistolMagLockInNorm = 49f / PistolTotalFrames;      // Frame 49, kilitli Frame 72'ye kadar

    private const float LeftTwoHandPistolTotalFrames = 71f;
    private const float LeftPistolMagOutNorm = 14f / LeftTwoHandPistolTotalFrames;              // Frame 14: fiziksel mag düşer + gizlenir
    private const float LeftPistolMagShowNorm = 20f / LeftTwoHandPistolTotalFrames;             // Frame 20: sağ elde yeni mag belirir
    private const float LeftPistolMagAlignStartNorm = 34f / LeftTwoHandPistolTotalFrames;       // Frame 34: kabza eksenine hizalanmaya başlar
    private const float LeftPistolMagInsertBlendStartNorm = 42f / LeftTwoHandPistolTotalFrames; // Frame 42: kabza ağzında X=0, Z=0, Rot=0 düz giriş
    private const float LeftPistolMagLockInNorm = 50f / LeftTwoHandPistolTotalFrames;           // Frame 50: yuvaya tam kilitlenir

    // Blender'dan çıkarılan çıkış ve aşağı düşüş eğrisi (Frame 0-20 / 79)
    private static readonly KeyframePoint[] PistolEjectTrack = new KeyframePoint[]
    {
        new KeyframePoint(0f / PistolTotalFrames,  new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 0
        new KeyframePoint(1f / PistolTotalFrames,  new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 1
        new KeyframePoint(2f / PistolTotalFrames,  new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 2
        new KeyframePoint(3f / PistolTotalFrames,  new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 3
        new KeyframePoint(4f / PistolTotalFrames,  new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 4
        new KeyframePoint(5f / PistolTotalFrames,  new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 5
        new KeyframePoint(6f / PistolTotalFrames,  new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 6
        new KeyframePoint(7f / PistolTotalFrames,  new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 7
        new KeyframePoint(8f / PistolTotalFrames,  new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 8
        new KeyframePoint(9f / PistolTotalFrames,  new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 9
        new KeyframePoint(10f / PistolTotalFrames, new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 10
        new KeyframePoint(11f / PistolTotalFrames, new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 11
        new KeyframePoint(12f / PistolTotalFrames, new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 12
        new KeyframePoint(13f / PistolTotalFrames, new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 13
        new KeyframePoint(14f / PistolTotalFrames, new Vector3(0.00000f, 0.00000f, 0.00000f), new Vector3(0.00f, 0.00f, 0.00f)), // Frame 14: Şarjör serbest kalır
        new KeyframePoint(15f / PistolTotalFrames, new Vector3(-0.00802f, -0.03309f, -0.00628f), new Vector3(-2.97f, 3.89f, 1.71f)), // Frame 15
        new KeyframePoint(16f / PistolTotalFrames, new Vector3(-0.01222f, -0.10953f, -0.03004f), new Vector3(-4.09f, 3.02f, 1.75f)), // Frame 16
        new KeyframePoint(17f / PistolTotalFrames, new Vector3(-0.02070f, -0.20786f, -0.05895f), new Vector3(-5.52f, 1.79f, 1.92f)), // Frame 17
        new KeyframePoint(18f / PistolTotalFrames, new Vector3(-0.03310f, -0.30432f, -0.08732f), new Vector3(-7.01f, 0.40f, 2.36f)), // Frame 18
        new KeyframePoint(19f / PistolTotalFrames, new Vector3(-0.04689f, -0.37624f, -0.11072f), new Vector3(-8.37f, -0.99f, 3.17f)), // Frame 19
        new KeyframePoint(20f / PistolTotalFrames, new Vector3(-0.05327f, -0.40495f, -0.12046f), new Vector3(-9.43f, -2.25f, 4.35f)), // Frame 20: Görüş alanından çıkar
    };

    void Awake()
    {
        InitializeMagazine();
    }

    void OnEnable()
    {
        InitializeMagazine();
    }

    void OnDisable()
    {
        CancelReload();
    }

    /// <summary>
    /// Şarjörün orijinal durumunu hafızaya alır ve ölçek toleransını ayarlar.
    /// </summary>
    public void InitializeMagazine()
    {
        if (magazine == null)
        {
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child != transform && child.name.ToLower().Contains("mag"))
                {
                    magazine = child;
                    break;
                }
            }
        }

        if (magazine != null && !_initialized)
        {
            _originParent = magazine.parent;
            _originLocalPos = magazine.localPosition;
            _originLocalRot = magazine.localRotation;
            _originLocalScale = magazine.localScale;
            _magazineRenderers = magazine.GetComponentsInChildren<Renderer>(true);
            _initialized = true;

            // Otomatik tabanca algılama
            string n = (gameObject.name + " " + magazine.name).ToLower();
            if (n.Contains("pistol") || n.Contains("tabanca"))
            {
                isPistol = true;
            }

            // Başlangıçta şarjörü kabza içine pörtlemeyecek toleransla oturt
            ApplyScaleMultiplier();
            SetMagazineVisible(true);
        }
        else if (magazine != null && (_magazineRenderers == null || _magazineRenderers.Length == 0))
        {
            _magazineRenderers = magazine.GetComponentsInChildren<Renderer>(true);
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    private void ApplyScaleMultiplier()
    {
        if (magazine != null)
        {
            magazine.localScale = Vector3.Scale(_originLocalScale, magazineScaleMultiplier);
        }
    }

    private void SetMagazineVisible(bool visible)
    {
        if (magazine == null) return;
        if (_magazineRenderers == null || _magazineRenderers.Length == 0)
        {
            _magazineRenderers = magazine.GetComponentsInChildren<Renderer>(true);
        }
        for (int i = 0; i < _magazineRenderers.Length; i++)
        {
            if (_magazineRenderers[i] != null)
            {
                _magazineRenderers[i].enabled = visible;
            }
        }
    }

    private static void SetLayerRecursive(Transform root, int layer)
    {
        if (root == null) return;
        root.gameObject.layer = layer;
        for (int i = 0; i < root.childCount; i++)
        {
            SetLayerRecursive(root.GetChild(i), layer);
        }
    }

    private const int DroppedMagPoolSize = 4;

    private struct PooledDroppedMag
    {
        public GameObject go;
        public Rigidbody rb;
        public BoxCollider box;
        public DroppedMagazineBehaviour beh;
    }

    private static Transform s_CachedPlayerRoot;
    private static Collider[] s_CachedPlayerCols;
    private PooledDroppedMag[] _droppedMagPool;
    private int _nextDroppedMagSlot = 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticMagCache()
    {
        s_CachedPlayerRoot = null;
        s_CachedPlayerCols = null;
    }

    private static Collider[] GetCachedPlayerCols(Transform playerRoot)
    {
        if (playerRoot == null) return null;
        if (s_CachedPlayerRoot != playerRoot || s_CachedPlayerCols == null)
        {
            s_CachedPlayerRoot = playerRoot;
            s_CachedPlayerCols = playerRoot.GetComponentsInChildren<Collider>(true);
        }
        return s_CachedPlayerCols;
    }

    private void SpawnDroppedPhysicalMagazine()
    {
        if (magazine == null) return;

        if (_droppedMagPool == null)
        {
            _droppedMagPool = new PooledDroppedMag[DroppedMagPoolSize];
        }

        Vector3 worldPos = magazine.position;
        Quaternion worldRot = magazine.rotation;
        Vector3 worldScale = magazine.lossyScale;

        int slot = _nextDroppedMagSlot;
        _nextDroppedMagSlot = (_nextDroppedMagSlot + 1) % DroppedMagPoolSize;

        GameObject dropped = _droppedMagPool[slot].go;
        Rigidbody rb = _droppedMagPool[slot].rb;
        DroppedMagazineBehaviour beh = _droppedMagPool[slot].beh;

        if (dropped == null)
        {
            dropped = Instantiate(magazine.gameObject, worldPos, worldRot);
            dropped.name = magazine.gameObject.name + "_Dropped";
            dropped.transform.SetParent(null, true);
            dropped.transform.localScale = worldScale;

            foreach (var comp in dropped.GetComponentsInChildren<WeaponMagazineReload>(true))
            {
                Destroy(comp);
            }

            SetLayerRecursive(dropped.transform, 0);
            foreach (var r in dropped.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = true;
            }

            MeshFilter[] mfs = dropped.GetComponentsInChildren<MeshFilter>(true);
            Bounds localBounds = new Bounds();
            bool hasBounds = false;
            Matrix4x4 worldToDropped = dropped.transform.worldToLocalMatrix;
            for (int i = 0; i < mfs.Length; i++)
            {
                if (mfs[i] == null || mfs[i].sharedMesh == null) continue;
                Bounds mb = mfs[i].sharedMesh.bounds;
                Vector3 c = mb.center;
                Vector3 e = mb.extents;
                Matrix4x4 m = worldToDropped * mfs[i].transform.localToWorldMatrix;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 pt = m.MultiplyPoint3x4(c + Vector3.Scale(e, new Vector3(sx, sy, sz)));
                            if (!hasBounds)
                            {
                                localBounds = new Bounds(pt, Vector3.zero);
                                hasBounds = true;
                            }
                            else
                            {
                                localBounds.Encapsulate(pt);
                            }
                        }
                    }
                }
            }

            BoxCollider box = dropped.AddComponent<BoxCollider>();
            if (hasBounds && localBounds.size.sqrMagnitude > 0.000001f)
            {
                box.center = localBounds.center;
                box.size = new Vector3(
                    Mathf.Max(0.015f, localBounds.size.x),
                    Mathf.Max(0.04f, localBounds.size.y),
                    Mathf.Max(0.02f, localBounds.size.z));
            }
            else
            {
                box.center = Vector3.zero;
                box.size = new Vector3(0.03f, 0.10f, 0.05f);
            }

            Collider[] playerCols = GetCachedPlayerCols(transform.root);
            if (playerCols != null)
            {
                for (int i = 0; i < playerCols.Length; i++)
                {
                    if (playerCols[i] != null && playerCols[i] != box)
                    {
                        Physics.IgnoreCollision(box, playerCols[i], true);
                    }
                }
            }

            rb = dropped.AddComponent<Rigidbody>();
            rb.mass = 0.35f;
            rb.linearDamping = 0.02f;
            rb.angularDamping = 0.55f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            beh = dropped.AddComponent<DroppedMagazineBehaviour>();
            beh.pooledReuse = true;
            _droppedMagPool[slot] = new PooledDroppedMag { go = dropped, rb = rb, box = box, beh = beh };
        }
        else
        {
            dropped.transform.SetParent(null, true);
            dropped.transform.SetPositionAndRotation(worldPos, worldRot);
            dropped.transform.localScale = worldScale;
            dropped.SetActive(true);
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        Rigidbody playerRb = GetComponentInParent<Rigidbody>();
        Vector3 baseVel = playerRb != null ? playerRb.linearVelocity : Vector3.zero;
        Vector3 inheritedVel = new Vector3(baseVel.x * 0.6f, Mathf.Min(0f, baseVel.y), baseVel.z * 0.6f);
        Vector3 outwardAxis = mirrorHorizontalX ? -transform.right : transform.right;
        Vector3 gripDown = -magazine.up;
        if (gripDown.y > -0.25f)
        {
            gripDown = Vector3.Lerp(gripDown, Vector3.down, 0.75f).normalized;
        }
        Vector3 ejectVel = (Vector3.down * (dropEjectSpeed * 0.85f))
                         + (gripDown * (dropEjectSpeed * 0.45f))
                         + (outwardAxis * dropOutwardSpeed);
        rb.linearVelocity = inheritedVel + ejectVel;
        rb.angularVelocity = new Vector3(
            Random.Range(-1.8f, 1.8f),
            Random.Range(-0.8f, 0.8f),
            Random.Range(-2.2f, 2.2f));

        beh.lifetime = Mathf.Clamp(droppedMagLifetime, 2f, 30f);
        beh.extraGravity = extraDropGravity;
        beh.ResetForReuse();
    }

    public Vector3 OriginLocalScale => _originLocalScale;

    public void SyncOriginScaleFrom(WeaponMagazineReload source)
    {
        if (source == null || !source._initialized) return;
        InitializeMagazine();
        _originLocalScale = source._originLocalScale;
        ApplyScaleMultiplier();
    }

    public float GetIndependentEffectiveDuration()
    {
        return Mathf.Max(0.05f, independentBaseDuration) / Mathf.Max(0.05f, animationSpeed);
    }

    public void StartReload()
    {
        StartReload(reloadDuration);
    }

    public void StartReload(float duration)
    {
        if (!gameObject.activeInHierarchy) return;
        if (magazine == null) InitializeMagazine();
        if (magazine == null) return;

        if (_reloadRoutine != null)
        {
            StopCoroutine(_reloadRoutine);
        }

        _reloadRoutine = StartCoroutine(ReloadSequence(duration > 0.05f ? duration : reloadDuration));
    }

    /// <summary>
    /// Şarjör değiştirme sekansını anında iptal eder ve şarjörü yuvaya kilitler.
    /// </summary>
    public void CancelReload()
    {
        if (_reloadRoutine != null)
        {
            StopCoroutine(_reloadRoutine);
            _reloadRoutine = null;
        }

        if (audioSource != null)
        {
            audioSource.Stop();
        }

        if (_initialized && magazine != null)
        {
            if (_originParent != null && magazine.parent != _originParent)
            {
                magazine.SetParent(_originParent, false);
            }

            magazine.localPosition = _originLocalPos;
            magazine.localRotation = _originLocalRot;
            ApplyScaleMultiplier();
            SetMagazineVisible(true);
        }

        _isReloading = false;
    }

    IEnumerator ReloadSequence(float duration)
    {
        _isReloading = true;

        if (_originParent != null && magazine.parent != _originParent)
        {
            magazine.SetParent(_originParent, false);
        }

        magazine.localPosition = _originLocalPos;
        magazine.localRotation = _originLocalRot;
        ApplyScaleMultiplier();
        SetMagazineVisible(true);

        float progress = 0f;
        bool isIndependent = useIndependentAnimationSpeed && !isPistol;
        float baseDuration = isIndependent
            ? Mathf.Max(0.05f, independentBaseDuration)
            : Mathf.Max(0.05f, duration);
        bool playedOutSound = false;
        bool playedInSound = false;
        bool spawnedDroppedMag = false;
        bool magHiddenForDrop = false;

        while (progress < 1f)
        {
            float liveSpeed = isIndependent ? Mathf.Max(0.05f, animationSpeed) : 1.0f;
            progress += (Time.deltaTime * liveSpeed) / baseDuration;
            float t = Mathf.Clamp01(progress);

            if (isPistol && useLeftTwoHandFinalPistolTrack)
            {
                // Sol el final 2 elli tabanca reload:
                // Frame 0..14: Şarjör yuvada
                // Frame 14: Fiziksel Rigidbody şarjör düşer + silahtaki şarjör gizlenir
                // Frame 20..45: Sağ eldeki yeni şarjör Blender'dan alınan eğriyle yuvaya gelir
                // Frame 45..50: Kabza ağzından sıfır sapmayla yuvaya tam kilitlenir
                if (!playedOutSound && t >= LeftPistolMagOutNorm)
                {
                    playedOutSound = true;
                    if (dropPhysicalMagazine && !spawnedDroppedMag)
                    {
                        spawnedDroppedMag = true;
                        SpawnDroppedPhysicalMagazine();
                    }
                    SetMagazineVisible(false);
                    magHiddenForDrop = true;
                    PlayPistolMagOutFeedback();
                }

                if (magHiddenForDrop && t >= LeftPistolMagShowNorm)
                {
                    SetMagazineVisible(true);
                    magHiddenForDrop = false;
                }

                if (t < LeftPistolMagOutNorm || t >= LeftPistolMagLockInNorm)
                {
                    magazine.localPosition = _originLocalPos;
                    magazine.localRotation = _originLocalRot;
                    ApplyScaleMultiplier();
                }
                else if (t < LeftPistolMagShowNorm)
                {
                    magazine.localPosition = _originLocalPos;
                    magazine.localRotation = _originLocalRot;
                    ApplyScaleMultiplier();
                }
                else
                {
                    EvaluateLeftPistolFreshTrack(t, out Vector3 posOffset, out Quaternion rotOffset);
                    magazine.localPosition = _originLocalPos + posOffset;
                    magazine.localRotation = _originLocalRot * rotOffset;

                    Vector3 currentScale = Vector3.Scale(_originLocalScale, magazineScaleMultiplier);
                    if (enableHalfwayIllusion && t >= LeftPistolMagInsertBlendStartNorm && t < LeftPistolMagLockInNorm)
                    {
                        float insertProgress = Mathf.InverseLerp(LeftPistolMagInsertBlendStartNorm, LeftPistolMagLockInNorm, t);
                        currentScale.y *= Mathf.Lerp(1.0f, 0.90f, Mathf.Sin(insertProgress * Mathf.PI));
                    }
                    magazine.localScale = currentScale;
                }

                if (!playedInSound && t >= LeftPistolMagLockInNorm)
                {
                    playedInSound = true;
                    SetMagazineVisible(true);
                    magHiddenForDrop = false;
                    PlayPistolMagInFeedback();
                }
            }
            else if (isPistol)
            {
                // Tabanca (Sağ 2 elli): Fiziksel şarjör düşürme açıkken Frame 14'te fırlatıp gizler, Frame 32'de yeni şarjörü gösterir
                if (!playedOutSound && t >= PistolMagOutNorm)
                {
                    playedOutSound = true;
                    if (dropPhysicalMagazine && !spawnedDroppedMag)
                    {
                        spawnedDroppedMag = true;
                        SpawnDroppedPhysicalMagazine();
                        SetMagazineVisible(false);
                        magHiddenForDrop = true;
                    }
                    PlayPistolMagOutFeedback();
                }

                if (magHiddenForDrop && t >= PistolMagPhysicalShowNorm)
                {
                    SetMagazineVisible(true);
                    magHiddenForDrop = false;
                }

                EvaluatePistolTrack(t, out Vector3 posOffset, out Quaternion rotOffset);
                if (mirrorHorizontalX)
                {
                    posOffset.x = -posOffset.x;
                    Vector3 e = rotOffset.eulerAngles;
                    rotOffset = Quaternion.Euler(e.x, -e.y, -e.z);
                }

                magazine.localPosition = _originLocalPos + posOffset;
                magazine.localRotation = _originLocalRot * rotOffset;

                // Dinamik İllüzyon: Yuvaya girerken üst kısmın sürgüyü delmesini engeller
                Vector3 currentScale = Vector3.Scale(_originLocalScale, magazineScaleMultiplier);
                if (enableHalfwayIllusion && t >= PistolMagInsertStartNorm && t < PistolMagLockInNorm)
                {
                    float insertProgress = Mathf.InverseLerp(PistolMagInsertStartNorm, PistolMagLockInNorm, t);
                    float heightFactor = Mathf.Lerp(1.0f, 0.90f, Mathf.Sin(insertProgress * Mathf.PI));
                    currentScale.y *= heightFactor;
                }
                magazine.localScale = currentScale;

                if (!playedInSound && t >= PistolMagLockInNorm) // Frame 50: Şarjör yuvaya tam oturur
                {
                    playedInSound = true;
                    SetMagazineVisible(true);
                    magHiddenForDrop = false;
                    PlayPistolMagInFeedback();
                }
            }
            else
            {
                // Tüfek (AK-74 vb.): Standart mekanik şarjör akışı
                EvaluateRifleTrack(t, out Vector3 posOffset, out Quaternion rotOffset);
                if (mirrorHorizontalX)
                {
                    posOffset.x = -posOffset.x;
                    Vector3 e = rotOffset.eulerAngles;
                    rotOffset = Quaternion.Euler(e.x, -e.y, -e.z);
                }
                magazine.localPosition = _originLocalPos + posOffset;
                magazine.localRotation = _originLocalRot * rotOffset;
                ApplyScaleMultiplier();

                if (!playedOutSound && t >= 0.20f)
                {
                    playedOutSound = true;
                    if (magOutSound != null && audioSource != null) audioSource.PlayOneShot(magOutSound);
                    else WeaponAudioSystem.Instance?.PlayMagOut(3);
                    if (CameraShake.Instance != null)
                    {
                        CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.RifleMagOut);
                    }
                }

                if (!playedInSound && t >= 0.78f)
                {
                    playedInSound = true;
                    if (magInSound != null && audioSource != null) audioSource.PlayOneShot(magInSound);
                    else WeaponAudioSystem.Instance?.PlayMagIn(3);
                    if (CameraShake.Instance != null)
                    {
                        CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.RifleMagIn);
                    }
                }
            }

            yield return null;
        }

        // Sekans bitti: Yuvaya kusursuz kilitlenmiş orijinal konum
        magazine.localPosition = _originLocalPos;
        magazine.localRotation = _originLocalRot;
        ApplyScaleMultiplier();
        SetMagazineVisible(true);

        _isReloading = false;
        _reloadRoutine = null;
    }

    private void PlayPistolMagOutFeedback()
    {
        if (magOutSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(magOutSound);
        }
        else
        {
            WeaponAudioSystem.Instance?.PlayMagOut(1);
        }
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.PistolMagOut);
        }
    }

    private void PlayPistolMagInFeedback()
    {
        if (magInSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(magInSound);
        }
        else
        {
            WeaponAudioSystem.Instance?.PlayMagIn(1);
        }
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.ApplyReloadImpulse(CameraShake.ReloadImpulseType.PistolMagIn);
        }
    }

    private void EvaluateLeftPistolFreshTrack(float t, out Vector3 posOffset, out Quaternion rotOffset)
    {
        if (t >= LeftPistolMagLockInNorm)
        {
            posOffset = Vector3.zero;
            rotOffset = Quaternion.identity;
            return;
        }

        // Aşama 1 (Frame 20..34): Yeni şarjör sağ elden yukarı doğru yükselir
        Vector3 riseStartPos = new Vector3(0.045f * dropSpreadMultiplier, -0.220f * dropDepthMultiplier, -0.018f);
        Quaternion riseStartRot = Quaternion.Euler(5f, -4f, -4f);
        Vector3 alignStartPos = new Vector3(0.015f * dropSpreadMultiplier, -0.145f * dropDepthMultiplier, -0.006f);
        Quaternion alignStartRot = Quaternion.Euler(2.5f, -1.5f, -1.5f);

        if (t < LeftPistolMagAlignStartNorm)
        {
            float u = Mathf.InverseLerp(LeftPistolMagShowNorm, LeftPistolMagAlignStartNorm, t);
            float s = Mathf.SmoothStep(0f, 1f, u);
            posOffset = Vector3.Lerp(riseStartPos, alignStartPos, s);
            rotOffset = Quaternion.Slerp(riseStartRot, alignStartRot, s);
            return;
        }

        // Aşama 2 (Frame 34..42): Kabza ağzında X=0, Z=0 ve sıfır rotasyona tam hizalanır
        Vector3 mouthPos = new Vector3(0f, -0.090f, 0f);
        if (t < LeftPistolMagInsertBlendStartNorm)
        {
            float u = Mathf.InverseLerp(LeftPistolMagAlignStartNorm, LeftPistolMagInsertBlendStartNorm, t);
            float s = Mathf.SmoothStep(0f, 1f, u);
            posOffset = Vector3.Lerp(alignStartPos, mouthPos, s);
            rotOffset = Quaternion.Slerp(alignStartRot, Quaternion.identity, s);
            return;
        }

        // Aşama 3 (Frame 42..50): X=0, Z=0 ve Rot=0 sabit kalarak kabza rayından dümdüz yuvaya kayar
        {
            float u = Mathf.InverseLerp(LeftPistolMagInsertBlendStartNorm, LeftPistolMagLockInNorm, t);
            float s = Mathf.SmoothStep(0f, 1f, u);
            float y = Mathf.Lerp(-0.090f, 0f, s);
            y = Mathf.Min(y, maxInsertionY);
            posOffset = new Vector3(0f, y, 0f);
            rotOffset = Quaternion.identity;
        }
    }

    private void EvaluatePistolTrack(float t, out Vector3 posOffset, out Quaternion rotOffset)
    {
        // 1. AŞAMA: Kilitli başlangıç veya kilitli bitiş (Frame 0-14 ve 50-79)
        if (t <= PistolMagOutNorm || t >= PistolMagLockInNorm)
        {
            posOffset = Vector3.zero;
            rotOffset = Quaternion.identity;
            return;
        }

        // 2. AŞAMA: Şarjörün yuvadan çıkıp aşağı-sola düşüşü (Frame 14-20)
        if (t < PistolMagExitNorm)
        {
            float norm = Mathf.InverseLerp(PistolMagOutNorm, PistolMagExitNorm, t);
            float frameExact = norm * 6f; // 6 alt kare
            int idxA = Mathf.Clamp(14 + Mathf.FloorToInt(frameExact), 0, PistolEjectTrack.Length - 1);
            int idxB = Mathf.Clamp(idxA + 1, 0, PistolEjectTrack.Length - 1);
            float frac = frameExact - Mathf.Floor(frameExact);

            Vector3 pA = PistolEjectTrack[idxA].posOffset;
            Vector3 pB = PistolEjectTrack[idxB].posOffset;
            Vector3 rA = PistolEjectTrack[idxA].rotOffset;
            Vector3 rB = PistolEjectTrack[idxB].rotOffset;

            pA.x *= dropSpreadMultiplier;
            pB.x *= dropSpreadMultiplier;
            pA.y *= dropDepthMultiplier;
            pB.y *= dropDepthMultiplier;

            posOffset = Vector3.Lerp(pA, pB, frac);
            rotOffset = Quaternion.Euler(Vector3.Lerp(rA, rB, frac));
            return;
        }

        // 3. AŞAMA: Ekranın altında (görüş alanı dışı) kalış ve el değişimi (Frame 20-36)
        if (t < PistolMagRiseNorm)
        {
            float u = Mathf.InverseLerp(PistolMagExitNorm, PistolMagRiseNorm, t);
            // Ekranın altında derinde tutulur
            float y = Mathf.Lerp(-0.405f * dropDepthMultiplier, -0.220f * dropDepthMultiplier, u);
            float x = Mathf.Lerp(-0.053f * dropSpreadMultiplier, -0.020f * dropSpreadMultiplier, u);
            float z = Mathf.Lerp(-0.120f, -0.040f, u);

            posOffset = new Vector3(x, y, z);
            rotOffset = Quaternion.Euler(-8f * (1f - u), 0f, 3f * (1f - u));
            return;
        }

        // 4. AŞAMA: Yeni şarjörün alttan yuva ağzına doğru yükselişi (Frame 36-44)
        if (t < PistolMagInsertStartNorm)
        {
            float u = Mathf.InverseLerp(PistolMagRiseNorm, PistolMagInsertStartNorm, t);
            float s = Mathf.SmoothStep(0f, 1f, u);

            // Yuvanın hemen ağzına (Y = -0.075m) kadar pürüzsüz yükselir ve açısını sıfırlar
            float y = Mathf.Lerp(-0.220f * dropDepthMultiplier, -0.075f, s);
            float x = Mathf.Lerp(-0.020f * dropSpreadMultiplier, 0f, s);
            float z = Mathf.Lerp(-0.040f, 0f, s);

            posOffset = new Vector3(x, y, z);
            rotOffset = Quaternion.Euler(Mathf.Lerp(-4f, 0f, s), 0f, Mathf.Lerp(2f, 0f, s));
            return;
        }

        // 5. AŞAMA: Yuvaya doğrudan giriş (Frame 44-50)
        // DİKKAT: Burada X=0, Z=0 ve Rot=0 kesinlikle korunur!
        // Asla geri sekmez, kabzayı delip sağa sola pörtlemez, tek bir akıcı hat üzerinde yukarı kayar.
        {
            float u = Mathf.InverseLerp(PistolMagInsertStartNorm, PistolMagLockInNorm, t);
            float s = Mathf.SmoothStep(0f, 1f, u);

            float y = Mathf.Lerp(-0.075f, 0f, s);
            y = Mathf.Min(y, maxInsertionY); // Tavanı asla aşamaz

            posOffset = new Vector3(0f, y, 0f);
            rotOffset = Quaternion.identity; // Sıfır rotasyon: Kabza duvarlarını delmeyi imkansız kılar
        }
    }

    private void EvaluateRifleTrack(float t, out Vector3 posOffset, out Quaternion rotOffset)
    {
        if (t <= 0.15f || t >= 0.85f)
        {
            posOffset = Vector3.zero;
            rotOffset = Quaternion.identity;
            return;
        }

        if (t < 0.35f)
        {
            float factor = Mathf.InverseLerp(0.15f, 0.35f, t);
            posOffset = new Vector3(0f, -0.25f * factor, -0.05f * factor);
            rotOffset = Quaternion.Euler(-15f * factor, 0f, 0f);
        }
        else if (t < 0.65f)
        {
            posOffset = new Vector3(0.05f, -0.35f, -0.08f);
            rotOffset = Quaternion.Euler(-20f, 0f, 0f);
        }
        else
        {
            float factor = Mathf.InverseLerp(0.65f, 0.85f, t);
            posOffset = Vector3.Lerp(new Vector3(0f, -0.20f, -0.03f), Vector3.zero, factor);
            rotOffset = Quaternion.Slerp(Quaternion.Euler(-12f, 0f, 0f), Quaternion.identity, factor);
        }
    }

    public bool IsReloading => _isReloading;
}
