using UnityEngine;

public class KarakterKontroluDuzeltilmis : MonoBehaviour
{
    public bool RedKey = false;
    [Header("Hareket & Zıplama")]
    public float charspeed = 10f;
    public float sprintMultiplier = 2f;
    public float JumpVelocity = 12f;

    private Rigidbody physicalbody;
    private Player1 player1;
    private Vector3 movement;

    // Shift'e basılıp basılmadığını burada saklayacağız
    private bool isSprinting = false;
    private bool isJumpingright = false;
    private bool isColliding = false;
    private PlayerSlideController slideController;
    private PlayerWallRunController wallRunController;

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
        slideController = GetComponent<PlayerSlideController>();
        wallRunController = GetComponent<PlayerWallRunController>();
        if (physicalbody != null)
        {
            // Kamera dönüşü ve hareket sırasında fizik-render micro-stutter (drop) olmasını önler
            physicalbody.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    void Update()
    {
        if (slideController == null) slideController = GetComponent<PlayerSlideController>();
        if (wallRunController == null) wallRunController = GetComponent<PlayerWallRunController>() ?? PlayerWallRunController.Instance;

        bool isDead = player1 != null && player1.IsDead;
        bool menuBlocking = isDead
                            || Time.timeScale <= 0.0001f
                            || Cursor.lockState != CursorLockMode.Locked
                            || WeaponSwaySystem.IsMenuOpen
                            || WeaponVFXManager.IsMenuOpen
                            || RifleAnimationTweakUI.IsMenuOpen
                            || EnemyArenaSpawnerUI.IsMenuOpen
                            || AudioTweakUI.IsMenuOpen;
        if (menuBlocking)
        {
            movement = Vector3.zero;
            isSprinting = false;
            return;
        }

        // 1. ADIM: Tüm Girdileri (Input) Update içinde al
        float VerticalInput = Input.GetAxisRaw("Vertical");
        float HorizontalInput = Input.GetAxisRaw("Horizontal");

        // Hareket yönünü hesapla
        Vector3 RawMovement = ((HorizontalInput * transform.right) + (VerticalInput * transform.forward));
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
            else if (wallRunController != null && wallRunController.TryRequestWallJump())
            {
                // Duvar zıplaması (Wall-Jump) veya coyote wall-jump kuyruğa alındı
            }
            else if ((slideController == null || !slideController.IsForcedCrouch) && IsGrounded)
            {
                isJumpingright = true;
            }
            else if (wallRunController != null && wallRunController.TryRequestAirJump())
            {
                // Duvar koşusu sonrası ekstra hava zıplaması kuyruğa alındı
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
        // 2. ADIM: Fiziği burada uygula
        if (player1 != null && player1.IsDead)
        {
            if (physicalbody != null)
            {
                physicalbody.linearVelocity = new Vector3(0f, physicalbody.linearVelocity.y, 0f);
            }
            return;
        }

        if (slideController == null) slideController = GetComponent<PlayerSlideController>();
        if (wallRunController == null) wallRunController = GetComponent<PlayerWallRunController>() ?? PlayerWallRunController.Instance;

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

        bool wallRunPriority = wallRunController != null && (wallRunController.IsWallRunning || wallRunController.HasPendingJump);
        if (wallRunPriority && wallRunController.StepWallRunPhysics(movement, currentSpeed, out Vector3 wallFirstVel))
        {
            physicalbody.linearVelocity = wallFirstVel;
            isJumpingright = false;
            return;
        }

        if (slideController != null && slideController.StepSlidePhysics(movement, currentSpeed, out Vector3 slideVel))
        {
            physicalbody.linearVelocity = slideVel;
            isJumpingright = false;
            return;
        }

        if (!wallRunPriority && wallRunController != null && wallRunController.StepWallRunPhysics(movement, currentSpeed, out Vector3 wallVel))
        {
            physicalbody.linearVelocity = wallVel;
            isJumpingright = false;
            return;
        }

        if (slideController != null && slideController.IsForcedCrouch)
        {
            currentSpeed = charspeed * slideController.CrouchSpeedMultiplier;
        }

        Vector3 TargetSpeed = movement * currentSpeed;

        // Y eksenindeki hızı (yerçekimi) koru, yoksa karakter havada asılı kalır veya yavaş düşer
        // NOT: Unity 2022 ve öncesi için 'linearVelocity' yerine 'velocity' kullanın.

        if (isJumpingright == true)
        {
            TargetSpeed.y = Mathf.Max(physicalbody.linearVelocity.y, 0f) + JumpVelocity;
            isJumpingright = false;
        }
        else
        {
            TargetSpeed.y = physicalbody.linearVelocity.y;
        }

        physicalbody.linearVelocity = TargetSpeed;
    }
}