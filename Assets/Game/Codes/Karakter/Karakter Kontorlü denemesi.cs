using UnityEngine;

public class KarakterKontroluDuzeltilmis : MonoBehaviour
{
    public bool RedKey = false;
    [Header("Hareket & Zıplama")]
    public float charspeed = 10f;
    public float sprintMultiplier = 2f;
    public float JumpVelocity = 12f;

    [Header("Hareket Ağırlığı & İvme (CoD Tarzı - Kaymasız)")]
    [Tooltip("Yerde yürüme başlangıç ivmesi (Düşük = daha ağır başlangıç, Yüksek = daha seri)")]
    [Range(20f, 250f)] public float groundAcceleration = 74f;
    [Tooltip("Tuşları bırakınca durma / boot-plant sürtünme freni (Yüksek = sıfır kayma)")]
    [Range(40f, 600f)] public float groundDeceleration = 320f;
    [Tooltip("Koşu başlangıç ivmesi (Sprint'te ağır hızlanma)")]
    [Range(15f, 200f)] public float sprintAcceleration = 55f;
    [Tooltip("Ters yöne (A<->D, W<->S) dönerken uygulanan ekstra frenleme/ağırlık çarpanı")]
    [Range(1.0f, 4.0f)] public float counterDirectionMultiplier = 2.2f;
    [Tooltip("Yan yürüyüş (A/D strafe) hız oranı (1.0 = ileri ile aynı)")]
    [Range(0.55f, 1.0f)] public float strafeSpeedMultiplier = 0.84f;
    [Tooltip("Geri yürüyüş (S) hız oranı")]
    [Range(0.50f, 1.0f)] public float backwardSpeedMultiplier = 0.76f;
    [Tooltip("Açıkken sadece ileri (W veya çapraz ileri) basılıyken koşulur")]
    public bool sprintForwardOnly = true;
    [Tooltip("Silah ağırlığının hareket hızına ve ivmesine etkisi (0 = kapalı, 1 = doğal)")]
    [Range(0f, 1.5f)] public float weaponWeightInfluence = 1.0f;
    [Tooltip("Havadayken yön değiştirme ivmesi")]
    [Range(5f, 80f)] public float airAcceleration = 18f;
    [Tooltip("Havadayken tuş bırakılınca yavaşlama sürtünmesi")]
    [Range(0f, 30f)] public float airDeceleration = 2f;

    [Header("Zıplama Hissi & İniş Ağırlığı")]
    [Tooltip("Yere indikten sonraki anlık ağırlık yavaşlaması oranı")]
    [Range(0f, 0.6f)] public float landingRecoverySlowdown = 0.25f;
    [Tooltip("Yere inişte kamera çöküş/ağırlık darbesi çarpanı")]
    [Range(0f, 2.0f)] public float landingCameraDipAmount = 1.0f;
    [Tooltip("Platform kenarından ayrıldıktan sonra zıplama toleransı (sn)")]
    [Range(0f, 0.25f)] public float coyoteTime = 0.10f;
    [Tooltip("Yere değmeden hemen önce basılan Space tuşunu hafızada tutma süresi (sn)")]
    [Range(0f, 0.25f)] public float jumpBufferTime = 0.12f;

    private Rigidbody physicalbody;
    private CapsuleCollider _capsule;
    private Player1 player1;
    private FPSCamera _fpsCamera;
    private Vector3 movement;
    private float _rawHorizontalInput = 0f;
    private float _rawVerticalInput = 0f;
    private bool _isMenuBlocking = false;

    // Shift'e basılıp basılmadığını burada saklayacağız
    private bool isSprinting = false;
    private bool isColliding = false;
    private PlayerSlideController slideController;

    private bool _wasGroundedLastTick = true;
    private float _lastAirborneVelY = 0f;
    private float _coyoteTimer = 0f;
    private float _jumpBufferTimer = 0f;
    private float _landingRecoveryTimer = 0f;
    private float _landingRecoveryDuration = 0.1f;
    private float _landingImpactFactor = 0f;
    private readonly RaycastHit[] _slopeHitBuffer = new RaycastHit[8];

    // Duvar engeli & hıza göre adım/kol temposu takibi
    private float _moveInputActiveTime = 0f;
    private float _sprintInputActiveTime = 0f;
    private float _lowSpeedBlockTimer = 0f;
    private float _slowSprintTimer = 0f;
    private bool _hadRealMotionSinceInput = false;
    private bool _hadRealSprintMotion = false;

    public bool IsGrounded => slideController != null ? slideController.CheckGrounded() : isColliding;
    public bool IsSprinting => isSprinting;
    public float CurrentHorizontalSpeed { get; private set; }
    public bool IsMoveBlockedByWall { get; private set; }
    public bool IsSprintSuppressedBySlowSpeed { get; private set; }
    public float LocomotionTempoScale { get; private set; } = 1f;

    public void ApplyCoDTacticalPreset()
    {
        groundAcceleration = 74f;
        groundDeceleration = 320f;
        sprintAcceleration = 55f;
        counterDirectionMultiplier = 2.2f;
        strafeSpeedMultiplier = 0.84f;
        backwardSpeedMultiplier = 0.76f;
        airAcceleration = 18f;
        airDeceleration = 2f;
        sprintForwardOnly = true;
        weaponWeightInfluence = 1.0f;
        landingRecoverySlowdown = 0.25f;
        landingCameraDipAmount = 1.0f;
    }

    public void ApplyCoDHeavyPreset()
    {
        groundAcceleration = 58f;
        groundDeceleration = 300f;
        sprintAcceleration = 42f;
        counterDirectionMultiplier = 2.0f;
        strafeSpeedMultiplier = 0.76f;
        backwardSpeedMultiplier = 0.68f;
        airAcceleration = 14f;
        airDeceleration = 2f;
        sprintForwardOnly = true;
        weaponWeightInfluence = 1.3f;
        landingRecoverySlowdown = 0.35f;
        landingCameraDipAmount = 1.35f;
    }

    public void ApplyCoDAggressivePreset()
    {
        groundAcceleration = 110f;
        groundDeceleration = 380f;
        sprintAcceleration = 85f;
        counterDirectionMultiplier = 2.6f;
        strafeSpeedMultiplier = 0.92f;
        backwardSpeedMultiplier = 0.84f;
        airAcceleration = 26f;
        airDeceleration = 3f;
        sprintForwardOnly = true;
        weaponWeightInfluence = 0.6f;
        landingRecoverySlowdown = 0.12f;
        landingCameraDipAmount = 0.75f;
    }

    private void OnCollisionEnter(Collision collision)
    {
        UpdateFloorCollision(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        UpdateFloorCollision(collision);
    }

    private void OnCollisionExit(Collision collision)
    {
        isColliding = false;
    }

    private void UpdateFloorCollision(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                isColliding = true;
                return;
            }
        }
    }

    void Start()
    {
        if (charspeed <= 0.01f) charspeed = 10f;
        if (sprintMultiplier <= 0.01f) sprintMultiplier = 2f;
        if (JumpVelocity <= 0.01f) JumpVelocity = 12f;

        physicalbody = GetComponent<Rigidbody>();
        _capsule = GetComponent<CapsuleCollider>();
        player1 = GetComponent<Player1>();
        _fpsCamera = GetComponentInChildren<FPSCamera>(true);
        slideController = GetComponent<PlayerSlideController>();
        if (physicalbody != null)
        {
            // Kamera dönüşü ve hareket sırasında fizik-render micro-stutter (drop) olmasını önler
            physicalbody.interpolation = RigidbodyInterpolation.Interpolate;
            physicalbody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }
        _wasGroundedLastTick = IsGrounded;
    }

    void Update()
    {
        if (slideController == null) slideController = GetComponent<PlayerSlideController>();

        bool isDead = player1 != null && player1.IsDead;
        _isMenuBlocking = isDead
                          || Time.timeScale <= 0.0001f
                          || Cursor.lockState != CursorLockMode.Locked
                          || PauseMenuUI.IsPaused
                          || DualWieldWheelUI.IsMenuOpen
                          || WeaponSwaySystem.IsMenuOpen
                          || WeaponVFXManager.IsMenuOpen
                          || RifleAnimationTweakUI.IsMenuOpen
                          || EnemyArenaSpawnerUI.IsMenuOpen
                          || AudioTweakUI.IsMenuOpen
                          || TuningProfileManager.IsMenuOpen
                          || ArmatureDepthTweakUI.IsMenuOpen
                          || EnemyAnimationControlUI.IsMenuOpen;

        if (_jumpBufferTimer > 0f)
        {
            _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - Time.deltaTime);
        }

        if (_isMenuBlocking)
        {
            movement = Vector3.zero;
            _rawHorizontalInput = 0f;
            _rawVerticalInput = 0f;
            isSprinting = false;
            _jumpBufferTimer = 0f;
            ResetLocomotionTrackers();
            return;
        }

        // 1. ADIM: Tüm Girdileri (Input) Update içinde al
        float VerticalInput = Input.GetAxisRaw("Vertical");
        float HorizontalInput = Input.GetAxisRaw("Horizontal");
        _rawHorizontalInput = HorizontalInput;
        _rawVerticalInput = VerticalInput;

        // Hareket yönünü anlık kamera yatay ekseninden hesapla (FixedUpdate MoveRotation gecikmesinden etkilenmez)
        Vector3 moveForward = _fpsCamera != null ? _fpsCamera.PlanarForward : transform.forward;
        Vector3 moveRight = _fpsCamera != null ? _fpsCamera.PlanarRight : transform.right;
        Vector3 RawMovement = ((HorizontalInput * moveRight) + (VerticalInput * moveForward));
        bool hasMovement = (RawMovement != Vector3.zero);

        bool isCrouchingLow = slideController != null && (slideController.IsSliding || slideController.IsForcedCrouch);

        // Shift tuşuna basılı tutuluyor mu, ileri yön koşuluna uyuyor mu ve Player1 koşuya izin veriyor mu?
        // Koşarken ateş edildiğinde Player1 IsSprintAllowed'ı false yapar ve karakterin hızı anında normal yürüme hızına iner!
        bool shiftHeld = !isCrouchingLow && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        bool sprintDirAllowed = !sprintForwardOnly || VerticalInput > 0.1f;
        if (player1 != null)
        {
            isSprinting = shiftHeld && hasMovement && sprintDirAllowed && player1.IsSprintAllowed;
        }
        else
        {
            isSprinting = shiftHeld && hasMovement && sprintDirAllowed;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (slideController != null && slideController.IsSliding)
            {
                slideController.TryRequestSlideJump();
                _jumpBufferTimer = 0f;
            }
            else if (slideController == null || !slideController.IsForcedCrouch)
            {
                _jumpBufferTimer = jumpBufferTime;
            }
        }

        if (hasMovement)
        {
            movement = RawMovement.normalized;
        }
        else
        {
            movement = Vector3.zero;
        }

        UpdateWallBlockAndTempo(Time.deltaTime, hasMovement);
    }

    private void ResetLocomotionTrackers()
    {
        _moveInputActiveTime = 0f;
        _sprintInputActiveTime = 0f;
        _lowSpeedBlockTimer = 0f;
        _slowSprintTimer = 0f;
        _hadRealMotionSinceInput = false;
        _hadRealSprintMotion = false;
        IsMoveBlockedByWall = false;
        IsSprintSuppressedBySlowSpeed = false;
        LocomotionTempoScale = 1f;
    }

    private void UpdateWallBlockAndTempo(float dt, bool hasMovement)
    {
        if (dt <= 0.00001f) return;

        float horizSpeed = physicalbody != null
            ? new Vector2(physicalbody.linearVelocity.x, physicalbody.linearVelocity.z).magnitude
            : 0f;
        CurrentHorizontalSpeed = horizSpeed;

        bool isSlidingNow = slideController != null && slideController.IsSliding;
        if (!hasMovement || isSlidingNow)
        {
            _moveInputActiveTime = 0f;
            _sprintInputActiveTime = 0f;
            _lowSpeedBlockTimer = 0f;
            _slowSprintTimer = 0f;
            _hadRealMotionSinceInput = false;
            _hadRealSprintMotion = false;
            IsMoveBlockedByWall = false;
            IsSprintSuppressedBySlowSpeed = false;
            LocomotionTempoScale = Mathf.Lerp(LocomotionTempoScale, 1f, 1f - Mathf.Exp(-14f * dt));
            return;
        }

        _moveInputActiveTime += dt;
        bool isForcedCrouch = slideController != null && slideController.IsForcedCrouch;
        float walkRef = Mathf.Max(2f, charspeed);
        GetWeaponWeightMultipliers(out float weaponSpdMult, out float weaponAccMult);

        float baseTargetSpeed = (isForcedCrouch
            ? Mathf.Max(1.2f, charspeed * slideController.CrouchSpeedMultiplier)
            : walkRef) * weaponSpdMult;

        float blockSpeed = Mathf.Min(1.15f, baseTargetSpeed * 0.28f);
        float unblockSpeed = Mathf.Max(blockSpeed + 0.15f, Mathf.Min(1.65f, baseTargetSpeed * 0.42f));

        if (horizSpeed > Mathf.Max(unblockSpeed + 0.35f, baseTargetSpeed * 0.50f))
        {
            _hadRealMotionSinceInput = true;
        }

        float effWalkAccel = Mathf.Max(15f, groundAcceleration * weaponAccMult);
        float walkRampGrace = Mathf.Clamp((unblockSpeed / effWalkAccel) + 0.10f, 0.14f, 0.45f);
        bool groundedNow = IsGrounded;

        // 1. Duvara dik çarpma / tamamen tıkanma tespiti (yalnızca yerdeyken)
        if (!groundedNow)
        {
            _lowSpeedBlockTimer = Mathf.Max(0f, _lowSpeedBlockTimer - dt * 2f);
            if (horizSpeed > unblockSpeed)
            {
                IsMoveBlockedByWall = false;
            }
        }
        else if (horizSpeed < blockSpeed)
        {
            _lowSpeedBlockTimer += dt;
            if ((_hadRealMotionSinceInput && _lowSpeedBlockTimer >= 0.055f)
                || (!_hadRealMotionSinceInput && _moveInputActiveTime >= walkRampGrace))
            {
                IsMoveBlockedByWall = true;
            }
        }
        else if (horizSpeed > unblockSpeed)
        {
            _lowSpeedBlockTimer = 0f;
            IsMoveBlockedByWall = false;
        }
        else
        {
            _lowSpeedBlockTimer = Mathf.Max(0f, _lowSpeedBlockTimer - dt * 2f);
        }

        // 2. Koşarken duvara çapraz sürtünüp yürüme hızına düşme tespiti
        float effSprintAccel = Mathf.Max(12f, sprintAcceleration * weaponAccMult);
        float walkTarget = walkRef * weaponSpdMult;
        float sprintTarget = Mathf.Max(walkTarget + 0.4f, walkRef * sprintMultiplier * 0.92f * weaponSpdMult);
        float sprintMinSpeed = Mathf.Lerp(walkTarget, sprintTarget, 0.20f);
        float sprintResumeSpeed = Mathf.Lerp(walkTarget, sprintTarget, 0.36f);
        float sprintRampGrace = Mathf.Clamp((sprintResumeSpeed / effSprintAccel) + 0.12f, 0.28f, 0.78f);

        if (isSprinting && !IsMoveBlockedByWall)
        {
            _sprintInputActiveTime += dt;

            if (horizSpeed >= sprintResumeSpeed)
            {
                _hadRealSprintMotion = true;
                _slowSprintTimer = 0f;
                IsSprintSuppressedBySlowSpeed = false;
            }
            else if (groundedNow && horizSpeed < sprintMinSpeed)
            {
                _slowSprintTimer += dt;
                if ((_hadRealSprintMotion && _slowSprintTimer >= 0.06f)
                    || (!_hadRealSprintMotion && _sprintInputActiveTime >= sprintRampGrace))
                {
                    IsSprintSuppressedBySlowSpeed = true;
                }
            }
            else
            {
                _slowSprintTimer = Mathf.Max(0f, _slowSprintTimer - dt * 2f);
            }
        }
        else
        {
            _sprintInputActiveTime = 0f;
            _slowSprintTimer = 0f;
            _hadRealSprintMotion = false;
            IsSprintSuppressedBySlowSpeed = false;
        }

        // 3. Gerçek hıza paralel adım / kol temposu ölçeği
        bool visualRun = isSprinting && !IsSprintSuppressedBySlowSpeed && !IsMoveBlockedByWall;
        float refSpeed = visualRun
            ? Mathf.Max(2.5f, charspeed * sprintMultiplier)
            : walkRef;
        if (isForcedCrouch)
        {
            refSpeed = Mathf.Max(1.2f, charspeed * slideController.CrouchSpeedMultiplier);
        }

        float rawTempo = horizSpeed / refSpeed;

        // Açık alanda ilk kalkış anında (engele takılmamışken) ağır çekim başlamaması için ivme oranlı kalkış tabanı
        bool inStartRamp = (!visualRun && !_hadRealMotionSinceInput && _moveInputActiveTime < walkRampGrace)
                           || (visualRun && !_hadRealSprintMotion && _sprintInputActiveTime < sprintRampGrace);
        if (inStartRamp && !IsMoveBlockedByWall)
        {
            rawTempo = Mathf.Max(rawTempo, 0.88f);
        }

        float targetTempo = IsMoveBlockedByWall ? 0.45f : Mathf.Clamp(rawTempo, 0.38f, 1.15f);
        LocomotionTempoScale = Mathf.Lerp(LocomotionTempoScale, targetTempo, 1f - Mathf.Exp(-15f * dt));
    }

    private float ComputeDirectionalSpeedMultiplier(bool sprinting)
    {
        float absH = Mathf.Abs(_rawHorizontalInput);
        float absV = Mathf.Abs(_rawVerticalInput);
        if (absH < 0.05f && absV < 0.05f) return 1f;

        Vector2 dir2D = new Vector2(_rawHorizontalInput, _rawVerticalInput).normalized;
        if (sprinting)
        {
            return Mathf.Lerp(1f, 0.92f, Mathf.Abs(dir2D.x));
        }

        float verticalMult = dir2D.y < 0f ? Mathf.Clamp(backwardSpeedMultiplier, 0.50f, 1.0f) : 1f;
        float strafeMult = Mathf.Clamp(strafeSpeedMultiplier, 0.55f, 1.0f);
        float vx = dir2D.x * strafeMult;
        float vy = dir2D.y * verticalMult;
        return Mathf.Sqrt(vx * vx + vy * vy);
    }

    private void GetWeaponWeightMultipliers(out float speedMult, out float accelMult)
    {
        float baseSpeed = 1f;
        float baseAccel = 1f;

        if (player1 != null)
        {
            switch (player1.Right_Gun_ID)
            {
                case 1: // Tabanca
                    baseSpeed = 1.03f;
                    baseAccel = 1.08f;
                    break;
                case 2: // Pompalı
                    baseSpeed = 0.95f;
                    baseAccel = 0.92f;
                    break;
                case 3: // AK-74
                default:
                    baseSpeed = 1.00f;
                    baseAccel = 1.00f;
                    break;
            }

            if (player1.Dual_Weapon_Mode)
            {
                baseSpeed -= 0.02f;
                baseAccel -= 0.04f;
            }
        }

        float influence = Mathf.Clamp(weaponWeightInfluence, 0f, 1.5f);
        speedMult = Mathf.Max(0.65f, 1f + (baseSpeed - 1f) * influence);
        accelMult = Mathf.Max(0.55f, 1f + (baseAccel - 1f) * influence);
    }

    private bool IsOnWalkableSlope()
    {
        if (slideController != null && slideController.CheckGrounded())
        {
            float ny = slideController.LastGroundNormal.y;
            return ny > 0.65f && ny < 0.999f;
        }

        float radius = _capsule != null ? _capsule.radius : 0.5f;
        float height = _capsule != null ? _capsule.height : 2f;
        Vector3 center = _capsule != null ? _capsule.center : Vector3.zero;
        float bottomY = center.y - height * 0.5f;

        Vector3 origin = transform.TransformPoint(new Vector3(center.x, bottomY + radius * 0.5f, center.z));
        float dist = radius * 0.5f + 0.18f;

        int hits = Physics.RaycastNonAlloc(origin, Vector3.down, _slopeHitBuffer, dist, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits; i++)
        {
            RaycastHit hit = _slopeHitBuffer[i];
            Collider col = hit.collider;
            if (col == null
                || col == _capsule
                || col.transform.IsChildOf(transform)
                || col.GetComponentInParent<EnemyHealth>() != null
                || col.GetComponentInParent<EnemyAI>() != null)
                continue;
            if (hit.normal.y > 0.65f && hit.normal.y < 0.999f)
                return true;
        }
        return false;
    }

    private void FixedUpdate()
    {
        if (physicalbody == null) return;
        physicalbody.angularVelocity = Vector3.zero;

        float fdt = Time.fixedDeltaTime;

        // 2. ADIM: Fiziği burada uygula
        if (player1 != null && player1.IsDead)
        {
            physicalbody.linearVelocity = new Vector3(0f, physicalbody.linearVelocity.y, 0f);
            return;
        }

        if (slideController == null) slideController = GetComponent<PlayerSlideController>();

        bool isCrouchingLow = slideController != null && slideController.IsForcedCrouch;
        float currentSpeed = charspeed;
        if (isCrouchingLow)
        {
            currentSpeed = charspeed * slideController.CrouchSpeedMultiplier;
        }
        else if (isSprinting && (player1 == null || player1.IsSprintAllowed))
        {
            currentSpeed = charspeed * sprintMultiplier;
        }

        if (slideController != null && slideController.StepSlidePhysics(movement, currentSpeed, out Vector3 slideVel))
        {
            physicalbody.linearVelocity = slideVel;
            if (slideController.IsSliding)
            {
                _jumpBufferTimer = 0f;
            }
            _wasGroundedLastTick = IsGrounded;
            if (!_wasGroundedLastTick) _lastAirborneVelY = Mathf.Min(_lastAirborneVelY, slideVel.y);
            return;
        }

        bool grounded = IsGrounded;
        if (grounded)
        {
            _coyoteTimer = coyoteTime;
            if (!_wasGroundedLastTick && _lastAirborneVelY < -3.5f)
            {
                float impact = Mathf.Clamp01((-_lastAirborneVelY - 3.5f) / 14f);
                if (CameraShake.Instance != null && landingCameraDipAmount > 0.001f)
                {
                    CameraShake.Instance.TriggerLandingImpulse(impact * landingCameraDipAmount);
                }
                _landingRecoveryDuration = Mathf.Lerp(0.07f, 0.16f, impact);
                _landingRecoveryTimer = _landingRecoveryDuration;
                _landingImpactFactor = impact;
            }
            _lastAirborneVelY = 0f;
        }
        else
        {
            _coyoteTimer = Mathf.Max(0f, _coyoteTimer - fdt);
            _lastAirborneVelY = Mathf.Min(_lastAirborneVelY, physicalbody.linearVelocity.y);
        }
        _wasGroundedLastTick = grounded;

        if (_landingRecoveryTimer > 0f)
        {
            _landingRecoveryTimer = Mathf.Max(0f, _landingRecoveryTimer - fdt);
        }

        if (_isMenuBlocking && grounded)
        {
            physicalbody.linearVelocity = new Vector3(0f, physicalbody.linearVelocity.y, 0f);
            return;
        }

        // Hız ve ivme çarpanları
        bool activeSprint = !isCrouchingLow && isSprinting && (player1 == null || player1.IsSprintAllowed);
        currentSpeed = isCrouchingLow
            ? charspeed * slideController.CrouchSpeedMultiplier
            : (activeSprint ? charspeed * sprintMultiplier : charspeed);

        GetWeaponWeightMultipliers(out float weaponSpeedMult, out float weaponAccelMult);
        float dirSpeedMult = ComputeDirectionalSpeedMultiplier(activeSprint);
        float effectiveSpeed = currentSpeed * dirSpeedMult * weaponSpeedMult;

        if (_landingRecoveryTimer > 0f && _landingRecoveryDuration > 0.001f && landingRecoverySlowdown > 0.001f && !isCrouchingLow)
        {
            float recoveryFrac = _landingRecoveryTimer / _landingRecoveryDuration;
            effectiveSpeed *= Mathf.Max(0.35f, 1f - landingRecoverySlowdown * _landingImpactFactor * recoveryFrac);
        }

        Vector3 currentHoriz = new Vector3(physicalbody.linearVelocity.x, 0f, physicalbody.linearVelocity.z);
        Vector3 nextHoriz;
        float nextY = physicalbody.linearVelocity.y;

        bool wantsJump = _jumpBufferTimer > 0f
                         && (grounded || _coyoteTimer > 0f)
                         && !isCrouchingLow;

        if (grounded)
        {
            if (movement.sqrMagnitude <= 0.001f)
            {
                // Kaymasız boot-plant durma freni
                float brakeRate = groundDeceleration + currentHoriz.magnitude * 4.5f;
                nextHoriz = Vector3.MoveTowards(currentHoriz, Vector3.zero, brakeRate * fdt);
                if (nextHoriz.sqrMagnitude < 0.85f * 0.85f)
                {
                    nextHoriz = Vector3.zero;
                }

                // Rampa/eğimde sabit dururken aşağı kaymayı engelle
                if (nextHoriz == Vector3.zero && !wantsJump && _jumpBufferTimer <= 0f && nextY <= 0.05f && IsOnWalkableSlope())
                {
                    physicalbody.linearVelocity = Vector3.zero;
                    physicalbody.AddForce(-Physics.gravity, ForceMode.Acceleration);
                    return;
                }
            }
            else
            {
                // Hareketi hedef yön ve yan sapma (skating) bileşenlerine ayır
                float along = Vector3.Dot(currentHoriz, movement);
                Vector3 lateral = currentHoriz - movement * along;

                // Yanal sürüklenmeyi hızlıca söndür (buzda kayma hissini yok eder)
                lateral = Vector3.MoveTowards(lateral, Vector3.zero, groundDeceleration * 0.85f * fdt);

                float nextAlong;
                if (along < 0f)
                {
                    // Ters yöne dönerken önce güçlü fren uygula, sıfırı geçince yeni yöne ivmelen
                    float counterBrake = groundDeceleration * Mathf.Clamp(counterDirectionMultiplier * 0.55f, 0.7f, 1.8f);
                    float maxBrakeStep = counterBrake * fdt;
                    if (-along <= maxBrakeStep)
                    {
                        float remainingRatio = maxBrakeStep > 0.0001f ? (maxBrakeStep + along) / maxBrakeStep : 0f;
                        float accelRate = (activeSprint ? sprintAcceleration : groundAcceleration) * weaponAccelMult;
                        nextAlong = Mathf.MoveTowards(0f, effectiveSpeed, accelRate * fdt * remainingRatio);
                    }
                    else
                    {
                        nextAlong = along + maxBrakeStep;
                    }
                }
                else if (along > effectiveSpeed)
                {
                    // Shift bırakıldığında (Sprint -> Walk) veya kayma sonrası yavaşlama: frenle in
                    nextAlong = Mathf.MoveTowards(along, effectiveSpeed, groundDeceleration * 0.65f * fdt);
                }
                else
                {
                    // Normal ağırlıklı hızlanma
                    float accelRate = (activeSprint ? sprintAcceleration : groundAcceleration) * weaponAccelMult;
                    nextAlong = Mathf.MoveTowards(along, effectiveSpeed, accelRate * fdt);
                }

                nextHoriz = movement * nextAlong + lateral;
            }
        }
        else
        {
            // Havada sınırlı kontrol ve mevcut momentumu koruma
            if (movement.sqrMagnitude > 0.001f)
            {
                float currentMag = currentHoriz.magnitude;
                float desiredAirSpeed = (currentMag > effectiveSpeed && Vector3.Dot(currentHoriz.normalized, movement) > 0f)
                    ? currentMag
                    : effectiveSpeed;
                Vector3 targetAirHoriz = movement * desiredAirSpeed;
                nextHoriz = Vector3.MoveTowards(currentHoriz, targetAirHoriz, airAcceleration * fdt);
            }
            else
            {
                nextHoriz = Vector3.MoveTowards(currentHoriz, Vector3.zero, airDeceleration * fdt);
            }
        }

        if (wantsJump)
        {
            nextY = Mathf.Max(nextY, 0f) + JumpVelocity;
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _landingRecoveryTimer = 0f;
            _wasGroundedLastTick = false;
        }

        physicalbody.linearVelocity = new Vector3(nextHoriz.x, nextY, nextHoriz.z);
    }
}