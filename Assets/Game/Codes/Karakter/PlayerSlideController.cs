using UnityEngine;

/// <summary>
/// FPS Kayma (Slide) ve Kayma-Zıplama (Slide-Jump) Kontrolcüsü.
/// Momentum artışı, alçalan kapsül çarpıştırıcısı, alçak tavan koruması (Headroom Check),
/// yokuş aşağı hız kazanımı ve pürüzsüz kamera eğimi/FOV efektleri sağlar.
/// </summary>
[DisallowMultipleComponent]
public class PlayerSlideController : MonoBehaviour
{
    public static PlayerSlideController Instance { get; private set; }

    public static bool IsSlidingActive => Instance != null && Instance.IsSliding;
    public static bool IsCrouchingLow => Instance != null && (Instance.IsSliding || Instance.IsForcedCrouch);
    public static float CurrentSlideRoll => Instance != null ? Instance.CurrentRollAngle : 0f;
    public static float CurrentSlidePitch => Instance != null ? Instance._currentPitch : 0f;

    [Header("=== KONTROL AYARLARI (INPUT) ===")]
    [Tooltip("Ana kayma tuşu")]
    public KeyCode slideKey = KeyCode.C;

    [Tooltip("Alternatif kayma tuşu (devre dışı bırakmak için None)")]
    public KeyCode altSlideKey = KeyCode.None;

    [Tooltip("Açıkken sadece koşarken (Shift + WASD) C tuşuyla kayma başlar; normal yürürken kaymaz")]
    public bool requireSprintToSlide = true;

    [Tooltip("Kapalı = Tek basışta tam kayma, Açık = Basılı tutulduğu sürece kayar")]
    public bool holdToSlide = false;

    [Header("=== HIZ VE ZAMANLAMA ===")]
    [Tooltip("Kayma başlangıç minimum hızı (m/s)")]
    public float slideInitialSpeed = 23f;

    [Tooltip("Mevcut koşu/yürüme hızına eklenen kayma ivmesi")]
    public float slideEntryBonusSpeed = 5f;

    [Tooltip("Ulaşılabilecek maksimum kayma hızı (m/s)")]
    public float slideMaxSpeed = 27f;

    [Tooltip("Kayma bitimindeki hedef çıkış hızı")]
    public float slideEndSpeed = 4.8f;

    [Tooltip("Düz zeminde kayma süresi (saniye)")]
    public float slideDuration = 0.78f;

    [Tooltip("Kaymayı erken kesmeden önce gereken minimum süre")]
    public float minSlideTime = 0.18f;

    [Tooltip("İki kayma arasındaki bekleme süresi (cooldown)")]
    public float slideCooldown = 0.40f;

    [Tooltip("Hareket yönü verilmediğinde kayma için gereken minimum zemin hızı")]
    public float minSpeedToSlide = 3.5f;

    [Tooltip("Kayarken sağa/sola hafif yön kırma gücü")]
    public float slideSteerStrength = 2.6f;

    [Tooltip("Yokuş aşağı kayarken eklenen ivme")]
    public float slopeBoostAccel = 14f;

    [Tooltip("Bir duvara çarpıldığında kaymayı durduracak hız eşiği")]
    public float wallStopSpeedThreshold = 3.0f;

    [Header("=== KAYMA-ZIPLAMA (SLIDE-JUMP) & HAVA MOMENTUMU ===")]
    [Tooltip("Kayarken zıplandığında yatay momentumu koruma/artırma çarpanı")]
    public float slideJumpHorizontalBoost = 1.12f;

    [Tooltip("Kayarken zıplama dikey hızı")]
    public float slideJumpUpVelocity = 12f;

    [Tooltip("Havada süzülürken WASD ile yön kontrol gücü")]
    public float airControlAccel = 22f;

    [Tooltip("Havada yatay momentum sönümlenme katsayısı")]
    public float airMomentumDrag = 0.45f;

    [Tooltip("Platform kenarından çıktıktan hemen sonra tolerans süresi (Coyote Time)")]
    public float coyoteTime = 0.12f;

    [Header("=== ÇARPIŞTIRICI VE EĞİLME (COLLIDER & CROUCH) ===")]
    [Tooltip("Kayarken kapsül yüksekliği (normal 2.0m)")]
    public float slideColliderHeight = 1.0f;

    [Tooltip("Alçak tavan altında sıkışıp çömelme modunda yürüme hız çarpanı")]
    [Range(0.25f, 0.9f)]
    public float crouchSpeedMultiplier = 0.55f;

    [Tooltip("Kapsül ve kamera çökme yumuşatma hızı")]
    public float enterBlendSpeed = 11.5f;

    [Tooltip("Kapsül ve kamera doğrulma yumuşatma hızı")]
    public float exitBlendSpeed = 7.8f;

    [Header("=== KAMERA VE SES HİSSİ ===")]
    [Tooltip("Kayarken kamera yüksekliği düşüşü (metre)")]
    public float slideCameraDropY = -0.78f;

    [Tooltip("Kayarken kameranın yana yatma açısı (derece)")]
    public float slideCameraRollAngle = 3.2f;

    [Tooltip("Kayarken FOV genişleme miktarı (derece)")]
    public float slideFOVBoost = 6.5f;

    [Tooltip("Kayma başlangıcında hafif kamera sarsıntısı (Trauma)")]
    [Range(0f, 0.5f)]
    public float slideEntryTrauma = 0.14f;

    [Header("=== DISHONORED AGIRLIK & ZEMIN HISSI ===")]
    [Tooltip("Kayma boyunca kameranın yavaş yavaş ek olarak biraz daha aşağı oturması (metre, negatif)")]
    [Range(-0.40f, 0f)]
    public float slideProgressiveExtraDropY = -0.18f;

    [Tooltip("Kayarken hafif geriye yaslanma kamera açısı (derece, negatif = hafif yukarı bakış)")]
    [Range(-6f, 0f)]
    public float slideLeanBackPitch = -2.4f;

    [Tooltip("Kayma boyunca kameranın çok hafif sağa-sola salınma açısı (derece)")]
    [Range(0f, 4f)]
    public float slideSwayRollAmplitude = 1.35f;

    [Tooltip("Kayma sırasında hıza bağlı zemin sürtünme mikro-titreşim çarpanı")]
    [Range(0f, 2f)]
    public float slideFrictionRumbleWeight = 1.0f;

    [Tooltip("Kayarken duvara veya katı engele çarpınca kaymayı anında iptal et")]
    public bool cancelSlideOnWallHit = true;

    public void ResetDishonoredSlideDefaults()
    {
        slideEndSpeed = 4.8f;
        enterBlendSpeed = 11.5f;
        exitBlendSpeed = 7.8f;
        slideCameraDropY = -0.78f;
        slideCameraRollAngle = 3.2f;
        slideFOVBoost = 6.5f;
        slideProgressiveExtraDropY = -0.18f;
        slideLeanBackPitch = -2.4f;
        slideSwayRollAmplitude = 1.35f;
        slideFrictionRumbleWeight = 1.0f;
        cancelSlideOnWallHit = true;
    }

    [Tooltip("İsteğe bağlı özel kayma sürtünme sesi (boşsa kodla sentezlenir)")]
    public AudioClip customSlideClip;

    [Range(0f, 1f)]
    public float slideAudioVolume = 0.42f;

    public bool IsSliding => _isSliding;
    public bool IsForcedCrouch => _isForcedCrouch;
    public bool IsGrounded { get; private set; } = true;
    public bool IsCarryingAirMomentum => _isCarryingAirMomentum;
    public float SlideBlend => _slideBlend;
    public float CurrentRollAngle => _currentRoll;
    public float CurrentSlideSpeedNormalized => _isSliding ? Mathf.Clamp01(_currentSlideSpeed / Mathf.Max(6f, _entrySlideSpeed)) : 0f;
    public float CurrentSlideProgress => _isSliding ? Mathf.Clamp01(_slideElapsed / Mathf.Max(0.1f, slideDuration)) : 0f;
    public float CrouchSpeedMultiplier => crouchSpeedMultiplier;
    public AudioClip ProceduralSlideClip => _proceduralSlideClip;

    private Rigidbody _rb;
    private CapsuleCollider _capsule;
    private KarakterKontroluDuzeltilmis _moveController;

    private bool _capsuleCached = false;
    private float _standingHeight = 2f;
    private float _standingRadius = 0.5f;
    private Vector3 _standingCenter = Vector3.zero;

    private bool _isSliding = false;
    private bool _isForcedCrouch = false;
    private bool _endSlideRequested = false;
    private bool _pendingSlideJump = false;
    private bool _isCarryingAirMomentum = false;

    private float _slideElapsed = 0f;
    private float _slideAirborneTime = 0f;
    private float _nextSlideAllowedTime = 0f;
    private float _lastGroundedTime = -10f;
    private float _airMomentumStartTime = -10f;

    private Vector3 _slideDirection = Vector3.forward;
    private float _entrySlideSpeed = 23f;
    private float _currentSlideSpeed = 0f;

    private float _slideBlend = 0f;
    private float _slideFovBlend = 0f;
    private float _targetRoll = 0f;
    private float _currentRoll = 0f;

    private float _slideSinkProgress = 0f;
    private float _currentPitch = 0f;
    private float _slideSwayRoll = 0f;
    private float _slideImpactPosY = 0f;
    private float _slideImpactPosVelY = 0f;
    private float _slideImpactPitch = 0f;
    private float _slideImpactPitchVel = 0f;
    private float _slideRumbleTime = 0f;
    private float _slideRumbleSeed = 37.4f;
    private Vector3 _slideRumblePos = Vector3.zero;
    private int _groundedCacheFrame = -1;
    private float _groundedCacheFixedTime = -1f;
    private bool _cachedIsGrounded = false;
    private Vector3 _cachedGroundNormal = Vector3.up;
    private Collider _cachedGroundCollider = null;
    private float _lastAppliedCapsuleHeight = -1f;

    public Vector3 LastGroundNormal => _cachedGroundNormal;
    public Collider LastGroundCollider => _cachedGroundCollider;
    private Vector3 _slideRumbleRot = Vector3.zero;

    private AudioSource _slideAudioSource;
    private AudioClip _proceduralSlideClip;

    private readonly Collider[] _overlapBuffer = new Collider[16];
    private readonly RaycastHit[] _raycastBuffer = new RaycastHit[8];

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

        _rb = GetComponent<Rigidbody>();
        _capsule = GetComponent<CapsuleCollider>();
        _moveController = GetComponent<KarakterKontroluDuzeltilmis>();
        _slideRumbleSeed = Random.Range(10f, 500f);

        // Eski sahne kayıtlarında CTRL kalmışsa temizle: kayma sadece C ile çalışsın
        if (slideKey == KeyCode.LeftControl || slideKey == KeyCode.RightControl)
        {
            slideKey = KeyCode.C;
        }
        if (altSlideKey == KeyCode.LeftControl || altSlideKey == KeyCode.RightControl || altSlideKey == KeyCode.C)
        {
            altSlideKey = KeyCode.None;
        }

        if (_capsule != null)
        {
            _standingHeight = _capsule.height;
            _standingRadius = _capsule.radius;
            _standingCenter = _capsule.center;
            _capsuleCached = true;
        }

        SetupAudio();
    }

    private void SetupAudio()
    {
        _slideAudioSource = gameObject.AddComponent<AudioSource>();
        _slideAudioSource.spatialBlend = 0f;
        _slideAudioSource.playOnAwake = false;
        _slideAudioSource.loop = false;
        _slideAudioSource.priority = 40;

        _proceduralSlideClip = CreateProceduralSlideClip();
    }

    private AudioClip CreateProceduralSlideClip()
    {
        const int sampleRate = 22050;
        const float duration = 0.85f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(1337);
        float lowPass = 0f;
        float midPass = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)(sampleCount - 1);
            float attack = Mathf.Clamp01(t / 0.08f);
            float release = Mathf.Clamp01((1f - t) / 0.35f);
            float env = attack * release;

            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lowPass = Mathf.Lerp(lowPass, white, 0.14f);
            midPass = Mathf.Lerp(midPass, white, 0.42f) - lowPass * 0.5f;

            samples[i] = (lowPass * 0.65f + midPass * 0.35f) * env * 0.32f;
        }

        AudioClip clip = AudioClip.Create("_ProceduralSlideWhoosh", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private bool IsGroundColliderIgnored(Collider col)
    {
        if (col == null || col == _capsule || col.transform.IsChildOf(transform)) return true;
        if (col.CompareTag("Enemy")) return true;
        return col.GetComponentInParent<EnemyHealth>() != null
               || col.GetComponentInParent<EnemyAI>() != null;
    }

    public bool CheckGrounded()
    {
        if (_groundedCacheFrame == Time.frameCount && Mathf.Approximately(_groundedCacheFixedTime, Time.fixedTime))
        {
            return _cachedIsGrounded;
        }
        _groundedCacheFrame = Time.frameCount;
        _groundedCacheFixedTime = Time.fixedTime;

        float radius = _capsule != null ? _capsule.radius : _standingRadius;
        float bottomY = _standingCenter.y - _standingHeight * 0.5f;

        Vector3 rayOrigin = transform.TransformPoint(new Vector3(_standingCenter.x, bottomY + radius * 0.5f, _standingCenter.z));
        float rayDist = radius * 0.5f + 0.14f;
        int rayHits = Physics.RaycastNonAlloc(
            rayOrigin,
            Vector3.down,
            _raycastBuffer,
            rayDist,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < rayHits; i++)
        {
            RaycastHit hit = _raycastBuffer[i];
            if (IsGroundColliderIgnored(hit.collider))
                continue;
            if (hit.normal.y > 0.4f)
            {
                _cachedIsGrounded = true;
                _cachedGroundNormal = hit.normal;
                _cachedGroundCollider = hit.collider;
                return true;
            }
        }

        Vector3 sphereOrigin = transform.TransformPoint(new Vector3(_standingCenter.x, bottomY + radius, _standingCenter.z));
        float sphereCastDist = radius * 0.28f + 0.12f;
        int sphereHits = Physics.SphereCastNonAlloc(
            sphereOrigin,
            radius * 0.72f,
            Vector3.down,
            _raycastBuffer,
            sphereCastDist,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < sphereHits; i++)
        {
            RaycastHit hit = _raycastBuffer[i];
            if (IsGroundColliderIgnored(hit.collider))
                continue;
            if (hit.distance > 0.0001f && hit.normal.y > 0.4f)
            {
                _cachedIsGrounded = true;
                _cachedGroundNormal = hit.normal;
                _cachedGroundCollider = hit.collider;
                return true;
            }
        }

        _cachedIsGrounded = false;
        _cachedGroundNormal = Vector3.up;
        _cachedGroundCollider = null;
        return false;
    }

    private bool TryGetGroundHit(out Vector3 groundNormal)
    {
        groundNormal = Vector3.up;
        float radius = _capsule != null ? _capsule.radius : _standingRadius;
        float bottomY = _standingCenter.y - _standingHeight * 0.5f;
        Vector3 castOrigin = transform.TransformPoint(new Vector3(_standingCenter.x, bottomY + radius, _standingCenter.z));
        float castDist = radius * 0.5f + 0.28f;

        int hitCount = Physics.SphereCastNonAlloc(
            castOrigin,
            radius * 0.80f,
            Vector3.down,
            _raycastBuffer,
            castDist,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        bool found = false;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = _raycastBuffer[i];
            Collider col = hit.collider;
            if (IsGroundColliderIgnored(col))
                continue;

            if (hit.normal.y > 0.35f && hit.distance > 0.0001f && hit.distance < closestDist)
            {
                closestDist = hit.distance;
                groundNormal = hit.normal;
                found = true;
            }
        }

        return found;
    }

    public bool HasCeilingObstruction()
    {
        float radius = _capsule != null ? _capsule.radius : _standingRadius;
        float checkRadius = radius * 0.90f;
        float bottomY = _standingCenter.y - _standingHeight * 0.5f;
        float crouchedTopY = bottomY + Mathf.Max(slideColliderHeight, radius * 2f);
        float standingTopY = bottomY + _standingHeight - 0.01f;

        if (standingTopY <= crouchedTopY)
            return false;

        Vector3 point1 = transform.TransformPoint(new Vector3(_standingCenter.x, crouchedTopY - checkRadius * 0.2f, _standingCenter.z));
        Vector3 point2 = transform.TransformPoint(new Vector3(_standingCenter.x, Mathf.Max(crouchedTopY, standingTopY - checkRadius), _standingCenter.z));

        int hitCount = Physics.OverlapCapsuleNonAlloc(
            point1,
            point2,
            checkRadius,
            _overlapBuffer,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = _overlapBuffer[i];
            if (IsGroundColliderIgnored(col))
                continue;
            return true;
        }

        return false;
    }

    private void Update()
    {
        if (Time.timeScale <= 0.0001f)
            return;

        bool groundedNow = CheckGrounded();
        IsGrounded = groundedNow;
        if (groundedNow)
        {
            _lastGroundedTime = Time.time;
        }

        bool menuBlocking = Cursor.lockState != CursorLockMode.Locked
                            || WeaponSwaySystem.IsMenuOpen
                            || WeaponVFXManager.IsMenuOpen
                            || RifleAnimationTweakUI.IsMenuOpen
                            || EnemyArenaSpawnerUI.IsMenuOpen
                            || AudioTweakUI.IsMenuOpen
                            || (Player1.Instance != null && Player1.Instance.IsDead);

        if (!menuBlocking)
        {
            HandleSlideInput(groundedNow);
        }
        else if (holdToSlide && _isSliding && _slideElapsed >= minSlideTime)
        {
            _endSlideRequested = true;
        }

        if (!_isSliding)
        {
            if (_isForcedCrouch)
            {
                if (!HasCeilingObstruction())
                {
                    _isForcedCrouch = false;
                }
            }
            else if (_slideBlend > 0.05f && HasCeilingObstruction())
            {
                _isForcedCrouch = true;
            }
        }

        UpdateBlendsAndCollider();
        UpdateSlideAudioPitch();
        ApplyCameraChannels();
    }

    private void HandleSlideInput(bool groundedNow)
    {
        bool pressedDown = Input.GetKeyDown(slideKey) || (altSlideKey != KeyCode.None && Input.GetKeyDown(altSlideKey));
        bool held = Input.GetKey(slideKey) || (altSlideKey != KeyCode.None && Input.GetKey(altSlideKey));

        if (_isSliding)
        {
            if (holdToSlide)
            {
                if (!held && _slideElapsed >= minSlideTime)
                {
                    _endSlideRequested = true;
                }
            }
            else if (pressedDown && _slideElapsed >= minSlideTime)
            {
                _endSlideRequested = true;
            }
            return;
        }

        if (_isForcedCrouch || Time.time < _nextSlideAllowedTime)
            return;

        bool canGroundStart = groundedNow || (Time.time - _lastGroundedTime <= coyoteTime);
        if (!canGroundStart)
            return;

        bool wantsSlide = pressedDown || (holdToSlide && held);
        if (!wantsSlide)
            return;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 inputDir = (transform.right * h + transform.forward * v);
        inputDir.y = 0f;

        bool isSprintingNow = _moveController != null
            ? _moveController.IsSprinting
            : (Input.GetKey(KeyCode.LeftShift) && inputDir.sqrMagnitude >= 0.01f && (Player1.Instance == null || Player1.Instance.IsSprintAllowed));

        if (requireSprintToSlide && !isSprintingNow)
            return;

        Vector3 horizVel = _rb != null
            ? new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z)
            : Vector3.zero;
        float currentHorizSpeed = horizVel.magnitude;

        if (inputDir.sqrMagnitude < 0.01f && currentHorizSpeed < minSpeedToSlide)
            return;

        Vector3 dir = inputDir.sqrMagnitude >= 0.01f
            ? inputDir.normalized
            : (currentHorizSpeed > 0.1f ? horizVel.normalized : transform.forward);

        StartSlide(dir, h, currentHorizSpeed);
    }

    private void StartSlide(Vector3 direction, float horizontalInput, float currentHorizSpeed)
    {
        _isSliding = true;
        _isForcedCrouch = false;
        _endSlideRequested = false;
        _pendingSlideJump = false;
        _isCarryingAirMomentum = false;
        _slideElapsed = 0f;
        _slideAirborneTime = 0f;
        _slideSinkProgress = 0f;
        _slideRumbleTime = 0f;

        _slideImpactPosVelY = Mathf.Min(_slideImpactPosVelY, -0.72f);
        _slideImpactPitchVel = Mathf.Max(_slideImpactPitchVel, 14.0f);

        _slideDirection = direction.normalized;
        _entrySlideSpeed = Mathf.Clamp(
            Mathf.Max(slideInitialSpeed, currentHorizSpeed + slideEntryBonusSpeed),
            slideInitialSpeed,
            slideMaxSpeed);
        _currentSlideSpeed = _entrySlideSpeed;

        if (horizontalInput > 0.1f) _targetRoll = slideCameraRollAngle;
        else if (horizontalInput < -0.1f) _targetRoll = -slideCameraRollAngle;
        else _targetRoll = -slideCameraRollAngle;

        if (CameraShake.Instance != null && slideEntryTrauma > 0.001f)
        {
            CameraShake.Instance.AddTrauma(slideEntryTrauma);
        }

        PlaySlideAudio();
    }

    private void PlaySlideAudio()
    {
        if (_slideAudioSource == null || slideAudioVolume <= 0.001f)
            return;

        AudioClip clip = customSlideClip != null ? customSlideClip : _proceduralSlideClip;
        if (clip == null) return;

        _slideAudioSource.Stop();
        _slideAudioSource.clip = clip;
        _slideAudioSource.volume = slideAudioVolume;
        _slideAudioSource.pitch = SlowMotionController.CurrentAudioPitch;
        _slideAudioSource.Play();
    }

    private void StopSlideAudio()
    {
        if (_slideAudioSource != null && _slideAudioSource.isPlaying)
        {
            _slideAudioSource.Stop();
        }
    }

    private void UpdateSlideAudioPitch()
    {
        if (_slideAudioSource != null && _slideAudioSource.isPlaying)
        {
            _slideAudioSource.pitch = SlowMotionController.CurrentAudioPitch;
        }
    }

    public bool TryRequestSlideJump()
    {
        if (!_isSliding)
            return false;

        bool canGroundJump = CheckGrounded() || (Time.time - _lastGroundedTime <= coyoteTime);
        if (!canGroundJump || HasCeilingObstruction())
            return false;

        _pendingSlideJump = true;
        return true;
    }

    public bool StepSlidePhysics(Vector3 moveInputDir, float normalMoveSpeed, out Vector3 outVelocity)
    {
        outVelocity = Vector3.zero;
        if (_rb == null)
            return false;

        float fdt = Time.fixedDeltaTime;

        // A. Kayarken zıplama (Slide-Jump)
        if (_pendingSlideJump)
        {
            _pendingSlideJump = false;
            EndSlide(fromWallHit: false, fromSlideJump: true);
            _isForcedCrouch = false;
            _nextSlideAllowedTime = Time.time + slideCooldown * 0.65f;

            _isCarryingAirMomentum = true;
            _airMomentumStartTime = Time.time;

            float boostSpeed = Mathf.Clamp(_currentSlideSpeed * slideJumpHorizontalBoost, normalMoveSpeed, slideMaxSpeed);
            Vector3 horiz = _slideDirection * boostSpeed;
            float upVel = Mathf.Max(_rb.linearVelocity.y, 0f) + slideJumpUpVelocity;
            outVelocity = new Vector3(horiz.x, upVel, horiz.z);
            return true;
        }

        // B. Aktif kayma fiziği
        if (_isSliding)
        {
            bool hasGroundHit = TryGetGroundHit(out Vector3 groundNormal);
            if (!hasGroundHit && !CheckGrounded())
            {
                _slideAirborneTime += fdt;
                if (_slideAirborneTime > Mathf.Max(0.10f, coyoteTime))
                {
                    EndSlide(fromWallHit: false, fromSlideJump: true);
                    _isCarryingAirMomentum = true;
                    _airMomentumStartTime = Time.time;
                    Vector3 ledgeHoriz = _slideDirection * _currentSlideSpeed;
                    outVelocity = new Vector3(ledgeHoriz.x, _rb.linearVelocity.y, ledgeHoriz.z);
                    return true;
                }
            }
            else
            {
                _slideAirborneTime = 0f;
            }

            Vector3 slopeDir = hasGroundHit
                ? Vector3.ProjectOnPlane(_slideDirection, groundNormal).normalized
                : _slideDirection;

            // Hafif yön kırma (Carving)
            Vector3 flatInput = new Vector3(moveInputDir.x, 0f, moveInputDir.z);
            if (flatInput.sqrMagnitude > 0.01f && slideSteerStrength > 0f)
            {
                _slideDirection = Vector3.RotateTowards(
                    _slideDirection,
                    flatInput.normalized,
                    slideSteerStrength * fdt,
                    0f);
                _slideDirection.y = 0f;
                if (_slideDirection.sqrMagnitude > 0.0001f)
                    _slideDirection.Normalize();
            }

            // Yokuş etkisi ve süre bazlı yavaşlama
            float elapsedRate = 1f;
            bool isUphill = hasGroundHit && slopeDir.y > 0.10f;
            if (hasGroundHit && slopeDir.y < -0.08f)
            {
                // Yokuş aşağı: hızlan ve süreyi uzat
                _currentSlideSpeed = Mathf.Min(slideMaxSpeed, _currentSlideSpeed + slopeBoostAccel * (-slopeDir.y) * fdt);
                elapsedRate = 0.45f;
            }
            else if (isUphill)
            {
                // Yokuş yukarı: daha hızlı yavaşla (sahte duvar iptaline düşmesin)
                elapsedRate = 1.65f;
                float minUphillSpeed = Mathf.Max(wallStopSpeedThreshold + 0.35f, slideEndSpeed * 0.6f);
                _currentSlideSpeed = Mathf.Max(minUphillSpeed, _currentSlideSpeed - slopeBoostAccel * slopeDir.y * 0.5f * fdt);
            }

            _slideElapsed += fdt * elapsedRate;

            if (!(hasGroundHit && slopeDir.y < -0.08f))
            {
                float t = Mathf.Clamp01(_slideElapsed / Mathf.Max(0.1f, slideDuration));
                float brakeT = Mathf.Pow(t, 1.65f);
                float curveTargetSpeed = Mathf.Lerp(_entrySlideSpeed, slideEndSpeed, brakeT);
                _currentSlideSpeed = Mathf.MoveTowards(_currentSlideSpeed, curveTargetSpeed, 38f * fdt);
            }

            // Duvara veya katı engele çarpma kontrolü (anında iptal & tok duruş)
            if (cancelSlideOnWallHit)
            {
                bool hitObstacle = HasSlideObstacleAhead();
                if (!hitObstacle && !isUphill && _slideElapsed > 0.045f && _currentSlideSpeed > wallStopSpeedThreshold + 0.5f)
                {
                    float forwardSpeed = Vector3.Dot(new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z), _slideDirection);
                    if (forwardSpeed < Mathf.Max(wallStopSpeedThreshold, _currentSlideSpeed * 0.30f))
                    {
                        hitObstacle = true;
                    }
                }
                if (hitObstacle)
                {
                    EndSlide(fromWallHit: true);
                    outVelocity = new Vector3(_rb.linearVelocity.x * 0.15f, _rb.linearVelocity.y, _rb.linearVelocity.z * 0.15f);
                    return true;
                }
            }
            else
            {
                float actualHorizSpeed = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.z).magnitude;
                if (_slideElapsed > minSlideTime && actualHorizSpeed < wallStopSpeedThreshold)
                {
                    EndSlide();
                    return false;
                }
            }

            if (_slideElapsed >= slideDuration || _endSlideRequested)
            {
                EndSlide();
                return false;
            }

            Vector3 targetHoriz = _slideDirection * _currentSlideSpeed;
            float targetY = _rb.linearVelocity.y;
            if (hasGroundHit && slopeDir.y < -0.05f && targetY <= 0.25f)
            {
                targetY = Mathf.Min(targetY, -2.5f);
            }

            outVelocity = new Vector3(targetHoriz.x, targetY, targetHoriz.z);
            return true;
        }

        // C. Slide-Jump sonrası havada momentum koruma
        if (_isCarryingAirMomentum)
        {
            if (Time.time - _airMomentumStartTime > 0.12f && CheckGrounded() && _rb.linearVelocity.y <= 0.1f)
            {
                _isCarryingAirMomentum = false;
                return false;
            }

            Vector3 currentHoriz = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            float currentMag = currentHoriz.magnitude;

            if (airMomentumDrag > 0f && currentMag > normalMoveSpeed)
            {
                currentMag = Mathf.Max(normalMoveSpeed, currentMag - airMomentumDrag * fdt * 10f);
                if (currentHoriz.sqrMagnitude > 0.0001f)
                    currentHoriz = currentHoriz.normalized * currentMag;
            }

            Vector3 flatInput = new Vector3(moveInputDir.x, 0f, moveInputDir.z);
            if (flatInput.sqrMagnitude > 0.01f)
            {
                float desiredMag = Mathf.Max(normalMoveSpeed, currentMag);
                Vector3 desiredHoriz = flatInput.normalized * desiredMag;
                currentHoriz = Vector3.MoveTowards(currentHoriz, desiredHoriz, airControlAccel * fdt);
            }

            outVelocity = new Vector3(currentHoriz.x, _rb.linearVelocity.y, currentHoriz.z);
            return true;
        }

        return false;
    }

    private bool HasSlideObstacleAhead()
    {
        if (_slideDirection.sqrMagnitude < 0.001f)
            return false;

        float radius = _capsule != null ? _capsule.radius : _standingRadius;
        float bottomY = _standingCenter.y - _standingHeight * 0.5f;
        Vector3 origin = transform.TransformPoint(new Vector3(_standingCenter.x, bottomY + radius * 1.22f, _standingCenter.z));
        float castRadius = radius * 0.76f;
        float castDist = radius * 0.42f + Mathf.Max(0.24f, _currentSlideSpeed * Time.fixedDeltaTime);

        int hitCount = Physics.SphereCastNonAlloc(
            origin,
            castRadius,
            _slideDirection,
            _raycastBuffer,
            castDist,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = _raycastBuffer[i];
            if (hit.distance <= 0.0001f)
                continue;
            Collider col = hit.collider;
            if (IsGroundColliderIgnored(col))
                continue;
            if (hit.normal.y > 0.50f)
                continue;
            if (Vector3.Dot(hit.normal, _slideDirection) < -0.48f)
                return true;
        }

        return false;
    }

    private void EndSlide(bool fromWallHit = false, bool fromSlideJump = false)
    {
        _isSliding = false;
        _endSlideRequested = false;
        _isForcedCrouch = HasCeilingObstruction();
        _nextSlideAllowedTime = Time.time + slideCooldown;

        if (fromWallHit)
        {
            _slideImpactPitchVel += 9.5f;
            _slideImpactPosVelY -= 0.22f;
            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.AddTrauma(0.10f);
            }
        }
        else if (!fromSlideJump)
        {
            _slideImpactPosVelY -= 0.24f;
            _slideImpactPitchVel += 6.5f;
        }

        StopSlideAudio();
    }

    private void UpdateBlendsAndCollider()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);

        bool wantsLow = _isSliding || _isForcedCrouch;
        float targetBlend = wantsLow ? 1f : 0f;
        float blendSpeed = wantsLow ? enterBlendSpeed : exitBlendSpeed;
        _slideBlend = Mathf.Lerp(_slideBlend, targetBlend, 1f - Mathf.Exp(-blendSpeed * dt));
        if (_slideBlend < 0.001f && !wantsLow) _slideBlend = 0f;
        else if (_slideBlend > 0.999f && wantsLow) _slideBlend = 1f;

        float speedNorm = CurrentSlideSpeedNormalized;
        float progress = CurrentSlideProgress;

        if (_isSliding)
        {
            float targetSink = 1f - Mathf.Pow(1f - progress, 1.7f);
            _slideSinkProgress = Mathf.Lerp(_slideSinkProgress, targetSink, 1f - Mathf.Exp(-6.5f * dt));

            float targetPitch = slideLeanBackPitch * Mathf.Lerp(1.0f, 0.35f, Mathf.Pow(progress, 2.2f));
            _currentPitch = Mathf.Lerp(_currentPitch, targetPitch, 1f - Mathf.Exp(-enterBlendSpeed * 0.75f * dt));

            _slideRumbleTime += dt;
            float swayWave = Mathf.Sin(_slideRumbleTime * 5.2f) * 0.72f
                             + (Mathf.PerlinNoise(_slideRumbleSeed + 1.3f, _slideRumbleTime * 2.6f) * 2f - 1f) * 0.28f;
            _slideSwayRoll = Mathf.Lerp(_slideSwayRoll, swayWave * slideSwayRollAmplitude * speedNorm, 1f - Mathf.Exp(-12f * dt));

            if (slideFrictionRumbleWeight > 0.001f)
            {
                float rAmp = slideFrictionRumbleWeight * speedNorm * _slideBlend;
                float tFast = _slideRumbleTime * 22f;
                float tGrain = _slideRumbleTime * 31f;
                float n1 = Mathf.PerlinNoise(_slideRumbleSeed + 3.1f, tFast);
                float n2 = Mathf.PerlinNoise(_slideRumbleSeed + 7.4f, tGrain);
                float n3 = Mathf.PerlinNoise(_slideRumbleSeed + 11.2f, tFast);
                float n4 = Mathf.PerlinNoise(_slideRumbleSeed + 15.8f, tGrain);
                float n5 = Mathf.PerlinNoise(_slideRumbleSeed + 19.6f, tFast);
                _slideRumblePos = new Vector3((n1 * 2f - 1f) * 0.0055f * rAmp, (n2 * 2f - 1f) * 0.0085f * rAmp, 0f);
                _slideRumbleRot = new Vector3((n3 * 2f - 1f) * 0.34f * rAmp, (n4 * 2f - 1f) * 0.16f * rAmp, (n5 * 2f - 1f) * 0.28f * rAmp);
            }
            else
            {
                _slideRumblePos = Vector3.zero;
                _slideRumbleRot = Vector3.zero;
            }
        }
        else
        {
            _slideSinkProgress = Mathf.Lerp(_slideSinkProgress, 0f, 1f - Mathf.Exp(-exitBlendSpeed * dt));
            if (_slideSinkProgress < 0.001f) _slideSinkProgress = 0f;

            _currentPitch = Mathf.Lerp(_currentPitch, 0f, 1f - Mathf.Exp(-exitBlendSpeed * dt));
            if (Mathf.Abs(_currentPitch) < 0.01f) _currentPitch = 0f;

            float decay = 1f - Mathf.Exp(-14f * dt);
            _slideSwayRoll = Mathf.Lerp(_slideSwayRoll, 0f, decay);
            if (Mathf.Abs(_slideSwayRoll) < 0.01f) _slideSwayRoll = 0f;
            _slideRumblePos = Vector3.Lerp(_slideRumblePos, Vector3.zero, decay);
            _slideRumbleRot = Vector3.Lerp(_slideRumbleRot, Vector3.zero, decay);
        }

        // Giriş diz çöküşü, duvar darbesi ve kalkış ağırlık yayı
        if (Mathf.Abs(_slideImpactPosY) >= 0.0001f
            || Mathf.Abs(_slideImpactPosVelY) >= 0.0001f
            || Mathf.Abs(_slideImpactPitch) >= 0.0001f
            || Mathf.Abs(_slideImpactPitchVel) >= 0.0001f)
        {
            const float impactK = 145f;
            const float impactC = 20f;
            float rem = dt;
            while (rem > 0.00001f)
            {
                float s = Mathf.Min(rem, 0.01f);
                _slideImpactPosVelY += (-impactK * _slideImpactPosY - impactC * _slideImpactPosVelY) * s;
                _slideImpactPosY += _slideImpactPosVelY * s;
                _slideImpactPitchVel += (-impactK * _slideImpactPitch - impactC * _slideImpactPitchVel) * s;
                _slideImpactPitch += _slideImpactPitchVel * s;
                rem -= s;
            }
            _slideImpactPosY = Mathf.Clamp(_slideImpactPosY, -0.14f, 0.05f);
            _slideImpactPitch = Mathf.Clamp(_slideImpactPitch, -3.0f, 4.5f);
        }
        else
        {
            _slideImpactPosY = 0f;
            _slideImpactPosVelY = 0f;
            _slideImpactPitch = 0f;
            _slideImpactPitchVel = 0f;
        }

        float targetFovBlend = _isSliding ? Mathf.Lerp(0.35f, 1.0f, speedNorm) : 0f;
        float fovSpeed = _isSliding ? enterBlendSpeed : exitBlendSpeed * 0.85f;
        _slideFovBlend = Mathf.Lerp(_slideFovBlend, targetFovBlend, 1f - Mathf.Exp(-fovSpeed * dt));
        if (_slideFovBlend < 0.001f && !_isSliding) _slideFovBlend = 0f;

        float desiredRoll = _isSliding ? _targetRoll : 0f;
        _currentRoll = Mathf.Lerp(_currentRoll, desiredRoll, 1f - Mathf.Exp(-enterBlendSpeed * dt));
        if (Mathf.Abs(_currentRoll) < 0.01f && desiredRoll == 0f) _currentRoll = 0f;

        if (_capsule != null && _capsuleCached)
        {
            float targetSlideH = Mathf.Max(slideColliderHeight, _standingRadius * 2f);
            float h = Mathf.Lerp(_standingHeight, targetSlideH, _slideBlend);
            if (Mathf.Abs(h - _lastAppliedCapsuleHeight) > 0.0001f)
            {
                _lastAppliedCapsuleHeight = h;
                float cy = _standingCenter.y - (_standingHeight - h) * 0.5f;
                _capsule.height = h;
                _capsule.center = new Vector3(_standingCenter.x, cy, _standingCenter.z);
            }
        }
    }

    private void ApplyCameraChannels()
    {
        if (CameraShake.Instance == null) return;

        float effectiveDropY = slideCameraDropY;
        float minSafeDropY = -1.2f;
        if (_capsule != null && _capsuleCached)
        {
            float bottomY = _standingCenter.y - _standingHeight * 0.5f;
            float crouchedTopY = bottomY + Mathf.Max(slideColliderHeight, _standingRadius * 2f);
            float maxCamLocalY = crouchedTopY - 0.14f;
            float safeDropY = maxCamLocalY - CameraShake.Instance.InitialLocalPos.y;
            effectiveDropY = Mathf.Min(slideCameraDropY, safeDropY);
            minSafeDropY = (bottomY + 0.26f) - CameraShake.Instance.InitialLocalPos.y;
        }

        float rawTotalY = effectiveDropY * _slideBlend + slideProgressiveExtraDropY * _slideSinkProgress + _slideImpactPosY + _slideRumblePos.y;
        rawTotalY = Mathf.Max(rawTotalY, minSafeDropY);

        CameraShake.Instance.ExternalPosOffset = new Vector3(_slideRumblePos.x, rawTotalY, 0f);
        CameraShake.Instance.ExternalRotOffset = new Vector3(
            _currentPitch + _slideImpactPitch + _slideRumbleRot.x,
            _slideRumbleRot.y,
            _currentRoll + _slideSwayRoll + _slideRumbleRot.z);
        CameraShake.Instance.SlideFOVOffset = slideFOVBoost * _slideFovBlend;
        CameraShake.Instance.SuppressHeadBob = _isSliding || _isForcedCrouch;
        CameraShake.Instance.SuppressSprintFOV = _isSliding || _isForcedCrouch;
    }

    private void ResetColliderAndCamera()
    {
        if (Instance != null && Instance != this)
            return;

        _isSliding = false;
        _isForcedCrouch = false;
        _endSlideRequested = false;
        _pendingSlideJump = false;
        _isCarryingAirMomentum = false;
        _slideAirborneTime = 0f;
        _slideBlend = 0f;
        _slideFovBlend = 0f;
        _currentRoll = 0f;
        _slideSinkProgress = 0f;
        _currentPitch = 0f;
        _slideSwayRoll = 0f;
        _slideImpactPosY = 0f;
        _slideImpactPosVelY = 0f;
        _slideImpactPitch = 0f;
        _slideImpactPitchVel = 0f;
        _slideRumbleTime = 0f;
        _slideRumblePos = Vector3.zero;
        _slideRumbleRot = Vector3.zero;

        StopSlideAudio();

        if (_capsule != null && _capsuleCached)
        {
            _capsule.height = _standingHeight;
            _capsule.center = _standingCenter;
        }

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.ExternalPosOffset = Vector3.zero;
            CameraShake.Instance.ExternalRotOffset = Vector3.zero;
            CameraShake.Instance.SlideFOVOffset = 0f;
            CameraShake.Instance.SuppressHeadBob = false;
            CameraShake.Instance.SuppressSprintFOV = false;
        }
    }

    public void CancelAirMomentum()
    {
        _isCarryingAirMomentum = false;
    }

    public void ForceStopOnDeath()
    {
        ResetColliderAndCamera();
    }

    private void OnDisable()
    {
        ResetColliderAndCamera();
    }

    private void OnDestroy()
    {
        ResetColliderAndCamera();

        if (_proceduralSlideClip != null)
        {
            Destroy(_proceduralSlideClip);
            _proceduralSlideClip = null;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
}
