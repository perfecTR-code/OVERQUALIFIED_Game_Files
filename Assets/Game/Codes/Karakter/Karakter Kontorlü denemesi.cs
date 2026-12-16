using UnityEngine;

public class KarakterKontroluDuzeltilmis : MonoBehaviour
{
    public bool RedKey = false;
    [Header("Hareket & Zıplama")]
    public float charspeed = 10f;
    public float sprintMultiplier = 2f;
    public float JumpVelocity = 12f;

    [Header("Hareket Ağırlığı & İvme (Weight & Inertia)")]
    [Tooltip("Yerde hızlanma ivmesi (Düşük = daha ağır başlangıç, Yüksek = daha seri)")]
    [Range(15f, 140f)] public float groundAcceleration = 55f;
    [Tooltip("Tuşları bırakınca durma / sürtünme freni")]
    [Range(15f, 160f)] public float groundDeceleration = 68f;
    [Tooltip("Ters yöne (A<->D, W<->S) dönerken uygulanan ekstra frenleme/ağırlık çarpanı")]
    [Range(1.0f, 2.5f)] public float counterDirectionMultiplier = 1.35f;
    [Tooltip("Yan yürüyüş (A/D strafe) hız oranı (1.0 = ileri ile aynı, 0.88 = hafif ağırlıklı)")]
    [Range(0.65f, 1.0f)] public float strafeSpeedMultiplier = 0.88f;
    [Tooltip("Havadayken yön değiştirme ivmesi")]
    [Range(5f, 80f)] public float airAcceleration = 22f;
    [Tooltip("Havadayken tuş bırakılınca yavaşlama sürtünmesi")]
    [Range(0f, 30f)] public float airDeceleration = 4f;

    private Rigidbody physicalbody;
    private Player1 player1;
    private FPSCamera _fpsCamera;
    private Vector3 movement;
    private float _rawHorizontalInput = 0f;
    private float _rawVerticalInput = 0f;

    // Shift'e basılıp basılmadığını burada saklayacağız
    private bool isSprinting = false;
    private bool isJumpingright = false;
    private bool isColliding = false;
    private PlayerSlideController slideController;

    public bool IsGrounded => slideController != null ? slideController.CheckGrounded() : isColliding;
    public bool IsSprinting => isSprinting;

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
        player1 = GetComponent<Player1>();
        _fpsCamera = GetComponentInChildren<FPSCamera>(true);
        slideController = GetComponent<PlayerSlideController>();
        if (physicalbody != null)
        {
            // Kamera dönüşü ve hareket sırasında fizik-render micro-stutter (drop) olmasını önler
            physicalbody.interpolation = RigidbodyInterpolation.Interpolate;
            physicalbody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }
    }

    void Update()
    {
        if (slideController == null) slideController = GetComponent<PlayerSlideController>();

        bool isDead = player1 != null && player1.IsDead;
        bool menuBlocking = isDead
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
        if (menuBlocking)
        {
            movement = Vector3.zero;
            _rawHorizontalInput = 0f;
            _rawVerticalInput = 0f;
            isSprinting = false;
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

        // Shift tuşuna basılı tutuluyor mu ve Player1 koşuya izin veriyor mu?
        // Koşarken ateş edildiğinde Player1 IsSprintAllowed'ı false yapar ve karakterin hızı anında normal yürüme hızına iner!
        bool shiftHeld = !isCrouchingLow && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        if (player1 != null)
        {
            isSprinting = shiftHeld && hasMovement && player1.IsSprintAllowed;
        }
        else
        {
            isSprinting = shiftHeld && hasMovement;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (slideController != null && slideController.IsSliding)
            {
                slideController.TryRequestSlideJump();
            }
            else if ((slideController == null || !slideController.IsForcedCrouch) && IsGrounded)
            {
                isJumpingright = true;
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
    }

    private void FixedUpdate()
    {
        if (physicalbody == null) return;
        physicalbody.angularVelocity = Vector3.zero;

        // 2. ADIM: Fiziği burada uygula
        if (player1 != null && player1.IsDead)
        {
            physicalbody.linearVelocity = new Vector3(0f, physicalbody.linearVelocity.y, 0f);
            return;
        }

        if (slideController == null) slideController = GetComponent<PlayerSlideController>();

        float currentSpeed = charspeed;

        // Koşuluyorsa hızı 2 ile çarp; ateş edildiyse veya koşu kesildiyse anında normal yürüme hızına düşür
        if (slideController != null && slideController.IsForcedCrouch)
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
            isJumpingright = false;
            return;
        }

        if (slideController != null && slideController.IsForcedCrouch)
        {
            currentSpeed = charspeed * slideController.CrouchSpeedMultiplier;
        }

        bool grounded = IsGrounded;
        float absH = Mathf.Abs(_rawHorizontalInput);
        float absV = Mathf.Abs(_rawVerticalInput);
        float effectiveSpeed = currentSpeed;
        if (!isSprinting && absH > 0.05f)
        {
            float strafeWeight = absH / Mathf.Max(0.001f, absH + absV);
            effectiveSpeed *= Mathf.Lerp(1f, Mathf.Clamp(strafeSpeedMultiplier, 0.5f, 1f), strafeWeight);
        }

        Vector3 currentHoriz = new Vector3(physicalbody.linearVelocity.x, 0f, physicalbody.linearVelocity.z);
        Vector3 targetHoriz = movement * effectiveSpeed;

        float rate;
        if (movement.sqrMagnitude > 0.001f)
        {
            rate = grounded ? groundAcceleration : airAcceleration;
            if (grounded && currentHoriz.sqrMagnitude > 0.25f)
            {
                float dot = Vector3.Dot(currentHoriz.normalized, movement);
                if (dot < -0.1f)
                {
                    rate *= Mathf.Max(1f, counterDirectionMultiplier);
                }
            }
            if (grounded && !isSprinting && absV < 0.05f && absH > 0.05f)
            {
                rate *= 0.85f;
            }
        }
        else
        {
            rate = grounded ? groundDeceleration : airDeceleration;
        }

        float step = rate * Time.fixedDeltaTime;
        Vector3 nextHoriz = Vector3.MoveTowards(currentHoriz, targetHoriz, step);
        if (grounded && movement.sqrMagnitude > 0.001f)
        {
            float expBlend = 1f - Mathf.Exp(-(rate / Mathf.Max(2f, effectiveSpeed)) * 1.45f * Time.fixedDeltaTime);
            Vector3 expHoriz = Vector3.Lerp(currentHoriz, targetHoriz, expBlend);
            nextHoriz = Vector3.Lerp(nextHoriz, expHoriz, 0.35f);
        }

        float nextY = physicalbody.linearVelocity.y;
        if (isJumpingright == true)
        {
            nextY = Mathf.Max(nextY, 0f) + JumpVelocity;
            isJumpingright = false;
        }

        physicalbody.linearVelocity = new Vector3(nextHoriz.x, nextY, nextHoriz.z);
    }
}