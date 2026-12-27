using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Temiz, modüler ve yüksek performanslı FPS Ses Sistemi (Pure C# Audio System)
/// Karakter, silahlar, şarjör mekaniği, ayak sesleri ve 3D mermi vuruşlarını yönetir.
/// GUI veya ekran menüleri İÇERMEZ; tüm ayarlar standart Unity Inspector üzerinden yönetilir.
/// </summary>
[DisallowMultipleComponent]
public class WeaponAudioSystem : MonoBehaviour
{
    public static WeaponAudioSystem Instance { get; private set; }

    [Header("=== TABANCA (PISTOL) SESLERİ ===")]
    [Tooltip("Tabanca ateş sesi (Tok, çevik 9mm sesi)")]
    public AudioClip pistolFireClip;
    [Tooltip("Tabanca sürgü çekme / kayma sesi")]
    public AudioClip pistolSlideClip;
    [Tooltip("Boş tetik düşürme sesi (Mermi bittiğinde)")]
    public AudioClip pistolDryFireClip;
    [Range(0f, 1f)] public float pistolVolume = 0.90f;

    [Header("=== POMPALI (SHOTGUN) SESLERİ ===")]
    [Tooltip("Pompalı ateş sesi (Ağır 12-gauge patlama)")]
    public AudioClip shotgunFireClip;
    [Tooltip("Pompalama mekanizma sesi (Pump forward/backward)")]
    public AudioClip shotgunPumpClip;
    [Tooltip("Fişek yuvaya itme / doldurma sesi (Shell insert)")]
    public AudioClip shotgunInsertClip;
    [Tooltip("Pompalı boş tetik sesi")]
    public AudioClip shotgunDryFireClip;
    [Range(0f, 1f)] public float shotgunVolume = 1.0f;

    [Header("=== TÜFEK (RIFLE / AK-74) SESLERİ ===")]
    [Tooltip("Tüfek otomatik ateş sesi (Ritmik, tok ve sert)")]
    public AudioClip rifleFireClip;
    [Tooltip("Tüfek boş tetik sesi")]
    public AudioClip rifleDryFireClip;
    [Range(0f, 1f)] public float rifleVolume = 0.85f;

    [Header("=== TARET (TURRET) SESLERİ ===")]
    [Tooltip("Taret kurulum / açılma servo sesi")]
    public AudioClip turretDeployClip;
    [Tooltip("Taret otomatik seri ateş sesi")]
    public AudioClip turretFireClip;
    [Tooltip("Taret motor / namlu dönüş sesi")]
    public AudioClip turretMotorClip;
    [Range(0f, 1f)] public float turretVolume = 0.95f;

    [Header("=== ŞARJÖR VE MEKANİZMA (RELOAD & HANDLING) ===")]
    [Tooltip("Şarjör çıkarma / yuvadan düşme sesi")]
    public AudioClip magOutClip;
    [Tooltip("Şarjör takma / yuvaya oturma sesi")]
    public AudioClip magInClip;
    [Tooltip("Kurma kolu / sürgü çekme sesi")]
    public AudioClip boltCockClip;
    [Tooltip("Silah çekme / kuşanma foley sesi")]
    public AudioClip weaponEquipClip;
    [Tooltip("Silah sallantısı / kıyafet hışırtısı")]
    public AudioClip weaponRustleClip;
    [Range(0f, 1f)] public float handlingVolume = 0.80f;

    [Header("=== AYAK SESLERİ (FOOTSTEPS) ===")]
    public AudioClip footstepConcreteClip;
    public AudioClip footstepMetalClip;
    public AudioClip footstepWoodClip;
    public AudioClip footstepDirtClip;
    public AudioClip landClip;
    [Range(0f, 1f)] public float footstepVolume = 0.70f;
    [Tooltip("Yürüyüş adım aralığı (saniye)")]
    public float walkStepInterval = 0.44f;
    [Tooltip("Hızlı koşu adım aralığı (saniye)")]
    public float sprintStepInterval = 0.28f;

    [Header("=== MERMİ VURUŞ SESLERİ (3D BULLET IMPACTS) ===")]
    public AudioClip impactConcreteClip;
    public AudioClip impactMetalClip;
    public AudioClip impactFleshClip;
    public AudioClip impactWoodClip;
    [Range(0f, 1f)] public float impactVolume = 0.85f;

    [Header("=== ORGANİK ÇEŞİTLİLİK (PITCH RANDOMIZATION) ===")]
    [Range(0f, 0.15f)] public float firePitchVariation = 0.035f;
    [Range(0f, 0.20f)] public float footstepPitchVariation = 0.06f;

    // Ses Çalma Kaynakları (AudioSources)
    private AudioSource _weaponAudioSource;
    private AudioSource _handlingAudioSource;
    private AudioSource _reloadAudioSource;
    private AudioSource _footstepAudioSource;

    // Durum Değişkenleri
    private Rigidbody _playerRb;
    private KarakterKontroluDuzeltilmis _moveController;
    private float _lastAppliedSlowMoPitch = -1f;
    private GameObject _impactPoolRoot;
    private readonly System.Collections.Generic.Dictionary<int, int> _surfaceTypeCache = new System.Collections.Generic.Dictionary<int, int>(128);
    // Surface codes: 0=Concrete, 1=Metal, 2=Wood, 3=Dirt, 4=Flesh
    private CameraShake _subscribedCameraShake;
    private float _nextFootstepTime = 0f;
    private float _lastStrideAudioTime = -10f;
    private bool _wasGrounded = true;
    private float _lastDryFireTime = 0f;

    // 3D Vuruş Sesleri için Küçük Havuz (Audio Pooling)
    private const int IMPACT_POOL_SIZE = 10;
    private AudioSource[] _impactSources;
    private int _currentImpactIndex = 0;

    // Zaman yavaşlatma (Slow-Mo) temel pitch hafızası
    private float _baseWeaponPitch = 1f;
    private float _baseHandlingPitch = 1f;
    private float _baseReloadPitch = 1f;
    private float _baseFootstepPitch = 1f;
    private readonly float[] _baseImpactPitches = new float[IMPACT_POOL_SIZE];

    void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this)
        {
            Destroy(this);
            return;
        }

        SetupAudioSources();
        _playerRb = GetComponent<Rigidbody>();
        if (_playerRb == null) _playerRb = GetComponentInParent<Rigidbody>();
        _moveController = GetComponent<KarakterKontroluDuzeltilmis>();
        if (_moveController == null) _moveController = GetComponentInParent<KarakterKontroluDuzeltilmis>();

#if UNITY_EDITOR
        AutoBindDefaultClipsIfEmpty();
#endif
    }

    void Reset()
    {
#if UNITY_EDITOR
        AutoBindDefaultClipsIfEmpty();
#endif
    }

    void SetupAudioSources()
    {
        // 1. Silah Ateş Kaynağı (2D, Yüksek Öncelik, Net ve Tok)
        _weaponAudioSource = gameObject.AddComponent<AudioSource>();
        _weaponAudioSource.spatialBlend = 0f; // 2D (Karakterin kulaklarında dolgun)
        _weaponAudioSource.playOnAwake = false;
        _weaponAudioSource.priority = 0; // En yüksek öncelik

        // 2. Mekanizma / Genel Handling Kaynağı
        _handlingAudioSource = gameObject.AddComponent<AudioSource>();
        _handlingAudioSource.spatialBlend = 0f;
        _handlingAudioSource.playOnAwake = false;
        _handlingAudioSource.priority = 32;

        // 2b. Şarjör / Doldurma Kaynağı (Reload iptalinde tek seferde kesilebilir)
        _reloadAudioSource = gameObject.AddComponent<AudioSource>();
        _reloadAudioSource.spatialBlend = 0f;
        _reloadAudioSource.playOnAwake = false;
        _reloadAudioSource.priority = 30;

        // 3. Ayak Sesi Kaynağı
        _footstepAudioSource = gameObject.AddComponent<AudioSource>();
        _footstepAudioSource.spatialBlend = 0.15f;
        _footstepAudioSource.playOnAwake = false;
        _footstepAudioSource.priority = 64;

        // 4. 3D Vuruş Kaynakları Havuzu (her kaynak ayrı child obje ki konumlar birbirini taşımasın)
        _impactPoolRoot = new GameObject("_ImpactAudioPoolRoot");
        _impactSources = new AudioSource[IMPACT_POOL_SIZE];
        for (int i = 0; i < IMPACT_POOL_SIZE; i++)
        {
            GameObject slotGo = new GameObject("ImpactSrc_" + i);
            slotGo.transform.SetParent(_impactPoolRoot.transform, false);
            var src = slotGo.AddComponent<AudioSource>();
            src.spatialBlend = 1.0f; // Tam 3D
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 2f;
            src.maxDistance = 45f;
            src.playOnAwake = false;
            _impactSources[i] = src;
            _baseImpactPitches[i] = 1f;
        }
    }

    void Update()
    {
        EnsureStrideSubscription();
        ApplySlowMoAudioPitch();
        HandleFootsteps();
    }

    void OnDisable()
    {
        if (_subscribedCameraShake != null)
        {
            _subscribedCameraShake.OnStrideFootstep -= OnCameraStrideFootstep;
            _subscribedCameraShake = null;
        }
    }

    void OnDestroy()
    {
        if (_subscribedCameraShake != null)
        {
            _subscribedCameraShake.OnStrideFootstep -= OnCameraStrideFootstep;
            _subscribedCameraShake = null;
        }
        if (_impactPoolRoot != null)
        {
            Destroy(_impactPoolRoot);
            _impactPoolRoot = null;
        }
        _surfaceTypeCache.Clear();
        if (Instance == this) Instance = null;
    }

    private void EnsureStrideSubscription()
    {
        CameraShake cs = CameraShake.Instance;
        if (cs == _subscribedCameraShake) return;
        if (_subscribedCameraShake != null)
        {
            _subscribedCameraShake.OnStrideFootstep -= OnCameraStrideFootstep;
        }
        _subscribedCameraShake = cs;
        if (_subscribedCameraShake != null)
        {
            _subscribedCameraShake.OnStrideFootstep += OnCameraStrideFootstep;
        }
    }

    private void OnCameraStrideFootstep(bool isSprinting, float stepStrength)
    {
        if (Time.timeScale <= 0.0001f || PlayerSlideController.IsSlidingActive) return;
        if (Player1.Instance != null && Player1.Instance.IsDead) return;
        if (Time.time - _lastStrideAudioTime < 0.12f) return;

        bool isGrounded = false;
        Collider groundCollider = null;
        if (PlayerSlideController.Instance != null)
        {
            isGrounded = PlayerSlideController.Instance.CheckGrounded();
            groundCollider = PlayerSlideController.Instance.LastGroundCollider;
        }
        else
        {
            int hitCount = Physics.RaycastNonAlloc(
                transform.position + Vector3.up * 0.1f,
                Vector3.down,
                _footstepHitBuffer,
                1.35f,
                Physics.AllLayers,
                QueryTriggerInteraction.Ignore);

            float closestDist = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit candidate = _footstepHitBuffer[i];
                if (candidate.collider == null || candidate.collider.transform == transform || candidate.collider.transform.IsChildOf(transform))
                    continue;
                if (candidate.distance < closestDist)
                {
                    closestDist = candidate.distance;
                    groundCollider = candidate.collider;
                    isGrounded = true;
                }
            }
        }
        if (!isGrounded) return;

        _lastStrideAudioTime = Time.time;
        PlayFootstep(groundCollider, isSprinting);
    }

    private void ApplySlowMoAudioPitch()
    {
        float mult = SlowMotionController.CurrentAudioPitch;
        if (Mathf.Abs(mult - _lastAppliedSlowMoPitch) < 0.0005f) return;
        _lastAppliedSlowMoPitch = mult;

        if (_weaponAudioSource != null) _weaponAudioSource.pitch = _baseWeaponPitch * mult;
        if (_handlingAudioSource != null) _handlingAudioSource.pitch = _baseHandlingPitch * mult;
        if (_reloadAudioSource != null) _reloadAudioSource.pitch = _baseReloadPitch * mult;
        if (_footstepAudioSource != null) _footstepAudioSource.pitch = _baseFootstepPitch * mult;

        if (_impactSources != null)
        {
            for (int i = 0; i < _impactSources.Length; i++)
            {
                if (_impactSources[i] != null)
                {
                    _impactSources[i].pitch = _baseImpactPitches[i] * mult;
                }
            }
        }
    }

    // ==========================================
    // SİLAH ATEŞLEME (FIRE)
    // ==========================================

    /// <summary>
    /// Silah ateş sesini çalar.
    /// gunID: 1 = Pistol, 2 = Shotgun, 3 = Rifle, 4 = Turret
    /// </summary>
    public void PlayFire(int gunID, bool isLeftHand = false)
    {
        AudioClip clipToPlay = null;
        float vol = 1.0f;

        switch (gunID)
        {
            case 1: // Pistol
                clipToPlay = pistolFireClip;
                vol = pistolVolume;
                break;
            case 2: // Shotgun
                clipToPlay = shotgunFireClip;
                vol = shotgunVolume;
                break;
            case 3: // Rifle
                clipToPlay = rifleFireClip;
                vol = rifleVolume;
                break;
            case 4: // Turret
                clipToPlay = turretFireClip != null ? turretFireClip : rifleFireClip;
                vol = turretVolume;
                break;
        }

        if (clipToPlay != null && _weaponAudioSource != null)
        {
            // İki el ayrı veya seri atışlarda hafif pitch ve pan farkı (Genişlik hissi)
            float pitchOffset = Random.Range(-firePitchVariation, firePitchVariation);
            if (isLeftHand) pitchOffset += 0.015f;

            _baseWeaponPitch = 1.0f + pitchOffset;
            _weaponAudioSource.pitch = _baseWeaponPitch * SlowMotionController.CurrentAudioPitch;
            _weaponAudioSource.panStereo = isLeftHand ? -0.15f : 0.15f;
            _weaponAudioSource.PlayOneShot(clipToPlay, vol);
        }
    }

    // ==========================================
    // BOŞ TETİK (DRY FIRE)
    // ==========================================

    public void PlayDryFire(int gunID)
    {
        // Tetik basılı tutulduğunda aşırı sarmayı önlemek için kısa cooldown (0.2s)
        if (Time.time < _lastDryFireTime + 0.2f) return;
        _lastDryFireTime = Time.time;

        AudioClip clip = pistolDryFireClip;
        if (gunID == 2 && shotgunDryFireClip != null) clip = shotgunDryFireClip;
        else if (gunID == 3 && rifleDryFireClip != null) clip = rifleDryFireClip;

        if (clip != null && _handlingAudioSource != null)
        {
            _baseHandlingPitch = Random.Range(0.97f, 1.03f);
            _handlingAudioSource.pitch = _baseHandlingPitch * SlowMotionController.CurrentAudioPitch;
            _handlingAudioSource.panStereo = 0f;
            _handlingAudioSource.PlayOneShot(clip, handlingVolume);
        }
    }

    // ==========================================
    // ŞARJÖR VE MEKANİZMA (RELOAD / COCK / PUMP)
    // ==========================================

    public void PlayMagOut(int gunID)
    {
        if (magOutClip != null && _reloadAudioSource != null)
        {
            _baseReloadPitch = Random.Range(0.98f, 1.02f);
            _reloadAudioSource.pitch = _baseReloadPitch * SlowMotionController.CurrentAudioPitch;
            _reloadAudioSource.PlayOneShot(magOutClip, handlingVolume);
        }
    }

    public void PlayMagIn(int gunID)
    {
        if (magInClip != null && _reloadAudioSource != null)
        {
            _baseReloadPitch = Random.Range(0.98f, 1.02f);
            _reloadAudioSource.pitch = _baseReloadPitch * SlowMotionController.CurrentAudioPitch;
            _reloadAudioSource.PlayOneShot(magInClip, handlingVolume);
        }
    }

    public void PlayBoltCock(int gunID)
    {
        AudioClip clip = boltCockClip != null ? boltCockClip : pistolSlideClip;
        if (clip != null && _reloadAudioSource != null)
        {
            _baseReloadPitch = Random.Range(0.97f, 1.03f);
            _reloadAudioSource.pitch = _baseReloadPitch * SlowMotionController.CurrentAudioPitch;
            _reloadAudioSource.PlayOneShot(clip, handlingVolume);
        }
    }

    public void PlayShotgunPump()
    {
        AudioClip clip = shotgunPumpClip != null ? shotgunPumpClip : boltCockClip;
        if (clip != null && _reloadAudioSource != null)
        {
            _baseReloadPitch = Random.Range(0.96f, 1.02f);
            _reloadAudioSource.pitch = _baseReloadPitch * SlowMotionController.CurrentAudioPitch;
            _reloadAudioSource.PlayOneShot(clip, handlingVolume);
        }
    }

    public void PlayShotgunInsert()
    {
        AudioClip clip = shotgunInsertClip != null ? shotgunInsertClip : magInClip;
        if (clip != null && _reloadAudioSource != null)
        {
            _baseReloadPitch = Random.Range(1.05f, 1.15f);
            _reloadAudioSource.pitch = _baseReloadPitch * SlowMotionController.CurrentAudioPitch;
            _reloadAudioSource.PlayOneShot(clip, handlingVolume * 0.9f);
        }
    }

    /// <summary>
    /// Devam eden tüm şarjör/doldurma/pompalama seslerini anında keser.
    /// </summary>
    public void StopReloadAudio()
    {
        if (_reloadAudioSource != null)
        {
            _reloadAudioSource.Stop();
        }
    }

    public void PlayEquip(int gunID)
    {
        if (weaponEquipClip != null && _handlingAudioSource != null)
        {
            _baseHandlingPitch = Random.Range(0.97f, 1.03f);
            _handlingAudioSource.pitch = _baseHandlingPitch * SlowMotionController.CurrentAudioPitch;
            _handlingAudioSource.PlayOneShot(weaponEquipClip, handlingVolume * 0.75f);
        }

        if (weaponRustleClip != null && _handlingAudioSource != null)
        {
            _handlingAudioSource.PlayOneShot(weaponRustleClip, handlingVolume * 0.5f);
        }
    }

    public void PlayTurretDeploy()
    {
        if (turretDeployClip != null && _handlingAudioSource != null)
        {
            _baseHandlingPitch = 1.0f;
            _handlingAudioSource.pitch = _baseHandlingPitch * SlowMotionController.CurrentAudioPitch;
            _handlingAudioSource.PlayOneShot(turretDeployClip, turretVolume);
        }
    }

    // ==========================================
    // AYAK SESLERİ VE ZIPLAMA (FOOTSTEPS & LANDING)
    // ==========================================

    private readonly RaycastHit[] _footstepHitBuffer = new RaycastHit[8];

    void HandleFootsteps()
    {
        if (Time.timeScale <= 0.0001f)
            return;

        // Karakterin yatay hızını hesapla
        Vector3 vel = Vector3.zero;
        if (_playerRb != null)
        {
#if UNITY_6000_0_OR_NEWER
            vel = _playerRb.linearVelocity;
#else
            vel = _playerRb.velocity;
#endif
        }

        float horizontalSpeed = new Vector2(vel.x, vel.z).magnitude;

        // Kendi CapsuleCollider'ını (özellikle çömelme/kaymada) filtreleyen yer kontrolü
        bool isGrounded = false;
        Collider groundCollider = null;
        if (PlayerSlideController.Instance != null)
        {
            isGrounded = PlayerSlideController.Instance.CheckGrounded();
            groundCollider = PlayerSlideController.Instance.LastGroundCollider;
        }
        else
        {
            int hitCount = Physics.RaycastNonAlloc(
                transform.position + Vector3.up * 0.1f,
                Vector3.down,
                _footstepHitBuffer,
                1.35f,
                Physics.AllLayers,
                QueryTriggerInteraction.Ignore);

            float closestDist = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit candidate = _footstepHitBuffer[i];
                if (candidate.collider == null || candidate.collider.transform == transform || candidate.collider.transform.IsChildOf(transform))
                    continue;

                if (candidate.distance < closestDist)
                {
                    closestDist = candidate.distance;
                    groundCollider = candidate.collider;
                    isGrounded = true;
                }
            }
        }

        // Zıplamadan sonra yere iniş (Landing) kontrolü
        if (isGrounded && !_wasGrounded)
        {
            PlayLand();
        }
        _wasGrounded = isGrounded;

        if (PlayerSlideController.IsSlidingActive) return;

        // Wolfenstein adim-kilitli kamera surucusu aktifken ayak sesleri dogrudan topuk vurus karesinde tetiklenir
        if (_subscribedCameraShake != null && _subscribedCameraShake.IsStrideStepDriverActive) return;

        if (!isGrounded || horizontalSpeed < 0.8f) return;

        // Koşma kontrolü ve gerçek hıza göre adım temposu
        if (_moveController == null) _moveController = GetComponent<KarakterKontroluDuzeltilmis>() ?? GetComponentInParent<KarakterKontroluDuzeltilmis>();
        float sprintSpeedThreshold = _moveController != null
            ? Mathf.Lerp(_moveController.charspeed, _moveController.charspeed * _moveController.sprintMultiplier, 0.22f)
            : 11f;
        bool isSprinting = _moveController != null
            ? (_moveController.IsSprinting && !_moveController.IsSprintSuppressedBySlowSpeed && !_moveController.IsMoveBlockedByWall && horizontalSpeed > sprintSpeedThreshold)
            : (!PlayerSlideController.IsCrouchingLow && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) && horizontalSpeed > sprintSpeedThreshold);
        float tempo = _moveController != null ? Mathf.Clamp(_moveController.LocomotionTempoScale, 0.42f, 1.15f) : 1f;
        float interval = (isSprinting ? sprintStepInterval : walkStepInterval) / tempo;
        _nextFootstepTime = Mathf.Min(_nextFootstepTime, Time.time + interval);

        if (Time.time >= _nextFootstepTime)
        {
            _nextFootstepTime = Time.time + interval;
            PlayFootstep(groundCollider, isSprinting);
        }
    }

    private static bool ContainsCI(string source, string term)
    {
        return !string.IsNullOrEmpty(source) && source.IndexOf(term, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private int GetCachedSurfaceType(Collider surfaceCol)
    {
        if (surfaceCol == null) return 0;
        int id = surfaceCol.GetInstanceID();
        if (_surfaceTypeCache.TryGetValue(id, out int cached))
        {
            return cached;
        }

        int type = 0;
        string objName = surfaceCol.name;
        if (surfaceCol.CompareTag("Enemy")
            || ContainsCI(objName, "enemy")
            || ContainsCI(objName, "zombie")
            || surfaceCol.GetComponentInParent<EnemyHealth>() != null)
        {
            type = 4; // Flesh
        }
        else
        {
            string matName = "";
            if (surfaceCol.sharedMaterial != null) matName = surfaceCol.sharedMaterial.name;
            else
            {
                var rend = surfaceCol.GetComponent<Renderer>();
                if (rend != null && rend.sharedMaterial != null) matName = rend.sharedMaterial.name;
            }

            if (ContainsCI(matName, "metal") || ContainsCI(matName, "iron") || ContainsCI(matName, "steel") || ContainsCI(matName, "grate"))
                type = 1;
            else if (ContainsCI(matName, "wood") || ContainsCI(matName, "plank") || ContainsCI(matName, "parquet"))
                type = 2;
            else if (ContainsCI(matName, "dirt") || ContainsCI(matName, "grass") || ContainsCI(matName, "gravel") || ContainsCI(matName, "mud"))
                type = 3;
            else if (ContainsCI(matName, "flesh") || ContainsCI(matName, "body") || ContainsCI(matName, "meat"))
                type = 4;
        }

        _surfaceTypeCache[id] = type;
        return type;
    }

    private AudioClip ResolveFootstepClip(Collider surfaceCol)
    {
        int type = GetCachedSurfaceType(surfaceCol);
        if (type == 1 && footstepMetalClip != null) return footstepMetalClip;
        if (type == 2 && footstepWoodClip != null) return footstepWoodClip;
        if (type == 3 && footstepDirtClip != null) return footstepDirtClip;
        return footstepConcreteClip;
    }

    void PlayFootstep(Collider groundCol, bool isSprinting)
    {
        AudioClip clip = ResolveFootstepClip(groundCol);
        if (clip != null && _footstepAudioSource != null)
        {
            _baseFootstepPitch = Random.Range(1.0f - footstepPitchVariation, 1.0f + footstepPitchVariation);
            _footstepAudioSource.pitch = _baseFootstepPitch * SlowMotionController.CurrentAudioPitch;
            float vol = footstepVolume * (isSprinting ? 1.15f : 0.85f);
            _footstepAudioSource.PlayOneShot(clip, vol);
        }

        if (EnemyBloodVFXSystem.Instance != null)
        {
            EnemyBloodVFXSystem.Instance.NotifyPlayerFootstep(transform.position, transform.forward, groundCol);
        }
    }

    public bool PlayWallFootstep(Collider wallCol)
    {
        AudioClip clip = ResolveFootstepClip(wallCol);
        if (clip == null || _footstepAudioSource == null)
            return false;

        _baseFootstepPitch = Random.Range(1.04f - footstepPitchVariation, 1.12f + footstepPitchVariation);
        _footstepAudioSource.pitch = _baseFootstepPitch * SlowMotionController.CurrentAudioPitch;
        _footstepAudioSource.PlayOneShot(clip, footstepVolume * 0.95f);
        return true;
    }

    public void PlayLand()
    {
        AudioClip clip = landClip != null ? landClip : footstepConcreteClip;
        if (clip != null && _footstepAudioSource != null)
        {
            _baseFootstepPitch = Random.Range(0.92f, 0.98f);
            _footstepAudioSource.pitch = _baseFootstepPitch * SlowMotionController.CurrentAudioPitch;
            _footstepAudioSource.PlayOneShot(clip, footstepVolume * 1.2f);
        }

        if (EnemyBloodVFXSystem.Instance != null)
        {
            EnemyBloodVFXSystem.Instance.NotifyPlayerFootstep(transform.position, transform.forward, null);
        }
    }

    // ==========================================
    // 3D MERMİ VURUŞ SESLERİ (BULLET IMPACTS)
    // ==========================================

    public void PlayImpact(Vector3 hitPoint, Vector3 normal, Collider hitCollider)
    {
        int type = GetCachedSurfaceType(hitCollider);
        AudioClip clip = impactConcreteClip;
        if (type == 4 && impactFleshClip != null) clip = impactFleshClip;
        else if (type == 1 && impactMetalClip != null) clip = impactMetalClip;
        else if (type == 2 && impactWoodClip != null) clip = impactWoodClip;

        if (clip != null && _impactSources != null && _impactSources.Length > 0)
        {
            int impactSlot = _currentImpactIndex;
            var src = _impactSources[impactSlot];
            _currentImpactIndex = (impactSlot + 1) % IMPACT_POOL_SIZE;

            src.transform.position = hitPoint + normal * 0.05f;
            float basePitch = Random.Range(0.95f, 1.08f);
            _baseImpactPitches[impactSlot] = basePitch;
            src.pitch = basePitch * SlowMotionController.CurrentAudioPitch;
            src.PlayOneShot(clip, impactVolume);
        }
    }

#if UNITY_EDITOR
    /// <summary>
    /// Editörde klip slotları boşsa projedeki Assets/Game/Audio/ seslerini otomatik bağlar.
    /// </summary>
    public void AutoBindDefaultClipsIfEmpty()
    {
        if (pistolFireClip == null) pistolFireClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Pistol/Pistol_Fire_Suppressed.ogg");
        if (pistolSlideClip == null) pistolSlideClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Common/Weapon_Racking_Slide.ogg");
        if (pistolDryFireClip == null) pistolDryFireClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Common/Dry_Fire_Empty_Chamber.ogg");

        if (shotgunFireClip == null) shotgunFireClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Shotgun/Shotgun_Fire_Blast.ogg");
        if (shotgunPumpClip == null) shotgunPumpClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Shotgun/Shotgun_Pump_Mechanism.wav");
        if (shotgunInsertClip == null) shotgunInsertClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Common/Mag_In.ogg");
        if (shotgunDryFireClip == null) shotgunDryFireClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Common/Dry_Fire_Empty_Chamber.ogg");

        if (rifleFireClip == null) rifleFireClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Rifle/Rifle_Fire_Assault.ogg");
        if (rifleDryFireClip == null) rifleDryFireClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Common/Dry_Fire_Empty_Chamber.ogg");

        if (turretDeployClip == null) turretDeployClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Turret/Turret_Deploy_Motor.wav");

        if (magOutClip == null) magOutClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Common/Mag_Out.ogg");
        if (magInClip == null) magInClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Common/Mag_In.ogg");
        if (boltCockClip == null) boltCockClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Common/Weapon_Racking_Slide.ogg");
        if (weaponEquipClip == null) weaponEquipClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Common/Weapon_Draw_Equip.ogg");
        if (weaponRustleClip == null) weaponRustleClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Weapons/Common/Weapon_Cloth_Rustle.wav");

        if (footstepConcreteClip == null) footstepConcreteClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Footsteps/Footstep_Concrete.ogg");
        if (footstepMetalClip == null) footstepMetalClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Footsteps/Footstep_Metal.ogg");
        if (footstepWoodClip == null) footstepWoodClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Footsteps/Footstep_Wood.ogg");
        if (footstepDirtClip == null) footstepDirtClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Footsteps/Footstep_Dirt.ogg");

        if (impactConcreteClip == null) impactConcreteClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Impacts/Impact_Concrete.ogg");
        if (impactMetalClip == null) impactMetalClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Impacts/Impact_Metal.wav");
        if (impactFleshClip == null) impactFleshClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Impacts/Impact_Flesh.ogg");
        if (impactWoodClip == null) impactWoodClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/Impacts/Impact_Wood.ogg");
    }
#endif
}
