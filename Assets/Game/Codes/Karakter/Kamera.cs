using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// FPS Kamera Bakış Kontrolcüsü (First Person Shooter Camera Look)
/// Karakterin baş ve gövde dönüşünü mouse girişine göre pürüzsüzce yönetir.
/// Dikey bakış (Pitch) kamerada, yatay bakış (Yaw) karakter gövdesinde uygulanır.
/// Procedural kamera efektleri (Sarsıntı, Geri Tepme, Head Bob) CameraShake bileşeninde LateUpdate'te uygulanır.
/// </summary>
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class FPSCamera : MonoBehaviour
{
    [Header("Fare Hassasiyeti & Kontroller")]
    [Tooltip("Farenin dönüş hızı")]
    public float fareHassasiyeti = 126f;

    [Tooltip("Dikey bakış eksenini ters çevir (Invert Y)")]
    public bool fareTersY = false;

    [HideInInspector]
    public bool fareYumusatma = false;

    [HideInInspector]
    public float yumusatmaHizi = 24f;

    [Tooltip("Zaman yavaşlatma sırasında fare dönüş hızını koruma oranı (0 = dünya kadar yavaşlar, 1 = tam gerçek zamanlı nişan)")]
    [Range(0f, 1f)]
    public float slowMoLookCompensation = 0.85f;

    [Header("Bakış Limitleri")]
    [Tooltip("Aşağı bakma limiti (derece)")]
    public float minDikeyAci = -90f;

    [Tooltip("Yukarı bakma limiti (derece)")]
    public float maxDikeyAci = 90f;

    [Header("Hedefler & Referanslar")]
    [Tooltip("Karakterin kendisi / gövdesi (Capsule/Player Transform)")]
    public Transform oyuncuGovdesi;

    [Header("İmleç Yönetimi")]
    [Tooltip("Başlangıçta fare imlecini pencereye kilitle ve gizle")]
    public bool otomatikImlecKilitle = true;

    [Header("Görüş Açısı (Field of View / FOV)")]
    [Tooltip("Kamera görüş açısı (varsayılan 75)")]
    [Range(45f, 105f)]
    public float fieldOfView = 75f;

    private Camera cam;
    private Rigidbody _bodyRb;

    // Kameranın dikey açısını (Pitch) ve gövdenin yatay açısını (Yaw) bağımsız tutan değişkenler
    private float xRotation = 0f;
    private float yRotation = 0f;

    public float CurrentPitch => xRotation;
    public float CurrentYaw => yRotation;
    public float CurrentLocalYawOffset => oyuncuGovdesi != null ? Mathf.DeltaAngle(oyuncuGovdesi.eulerAngles.y, yRotation) : 0f;
    public Vector3 PlanarForward => Quaternion.Euler(0f, yRotation, 0f) * Vector3.forward;
    public Vector3 PlanarRight => Quaternion.Euler(0f, yRotation, 0f) * Vector3.right;

    /// <summary>
    /// Bu karede kameraya uygulanan gercek donus miktari (X: yatay/Yaw derece, Y: dikey/Pitch yukari pozitif derece)
    /// </summary>
    public Vector2 LastLookDelta { get; private set; }
    public float LastLookDeltaTime { get; private set; } = 0.016f;
    public static int LastCursorLockFrame { get; private set; } = -10;

    private void OnValidate()
    {
        fareYumusatma = false;
        if (cam == null) cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.fieldOfView = fieldOfView;
        }
        CameraShake cs = GetComponent<CameraShake>();
        if (cs != null)
        {
            cs.baseFOV = fieldOfView;
        }
    }

    private void Awake()
    {
        fareYumusatma = false;
        if (QualitySettings.maxQueuedFrames > 1)
        {
            QualitySettings.maxQueuedFrames = 1;
        }
        cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.fieldOfView = fieldOfView;
            if (gameObject.CompareTag("Untagged") && Camera.main == null)
            {
                gameObject.tag = "MainCamera";
            }
        }

        // 1. CameraShake bileşeni yoksa otomatik ekle
        if (GetComponent<CameraShake>() == null)
        {
            gameObject.AddComponent<CameraShake>();
        }

        // 2. Oyuncu gövdesi referansı atanmamışsa akıllı otomatik algılama
        if (oyuncuGovdesi == null)
        {
            if (transform.parent != null)
            {
                oyuncuGovdesi = transform.parent;
            }
            else
            {
                var player = Object.FindFirstObjectByType<Player1>();
                if (player != null)
                {
                    oyuncuGovdesi = player.transform;
                }
            }
        }

        CacheBodyRigidbody();
        SyncYawFromBody();
    }

    private void Start()
    {
        CacheBodyRigidbody();
        if (otomatikImlecKilitle)
        {
            LockCursor();
        }

        // Mevcut dikey ve yatay açıyı oku ve sınırla
        xRotation = transform.localEulerAngles.x;
        if (xRotation > 180f) xRotation -= 360f;
        xRotation = Mathf.Clamp(xRotation, minDikeyAci, maxDikeyAci);
        SyncYawFromBody();
    }

    private void CacheBodyRigidbody()
    {
        if (oyuncuGovdesi != null && _bodyRb == null)
        {
            _bodyRb = oyuncuGovdesi.GetComponent<Rigidbody>();
        }
    }

    private void FixedUpdate()
    {
        ApplyBodyYawPhysics();
    }

    private void Update()
    {
        HandleCursorLockInput();
        HandleLookInput();
    }

    /// <summary>
    /// ESC ile imleç serbest bırakma, tıklama ile yeniden kilitleme
    /// </summary>
    private void HandleCursorLockInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && PauseMenuUI.Instance == null)
        {
            UnlockCursor();
        }
        else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked
                 && !PauseMenuUI.IsPaused
                 && !DualWieldWheelUI.IsMenuOpen
                 && !WeaponSwaySystem.IsMenuOpen && !WeaponVFXManager.IsMenuOpen
                 && !RifleAnimationTweakUI.IsMenuOpen && !EnemyArenaSpawnerUI.IsMenuOpen
                 && !AudioTweakUI.IsMenuOpen && !TuningProfileManager.IsMenuOpen
                 && !ArmatureDepthTweakUI.IsMenuOpen && !EnemyAnimationControlUI.IsMenuOpen
                 && (Player1.Instance == null || !Player1.Instance.IsDead))
        {
            LockCursor();
        }
    }

    /// <summary>
    /// Ham 1:1 fare girişini ivme ve yumuşatma olmadan oku, sınırla ve kamera/gövde rotasyonlarını uygula
    /// </summary>
    private void HandleLookInput()
    {
        // İmleç kilitli değilse, tam kilitlenme karesindeyse, harici duraklatma varsa veya oyuncu ölü ise kamera dönmesin
        if (Cursor.lockState != CursorLockMode.Locked
            || Time.frameCount == LastCursorLockFrame
            || Time.frameCount <= PauseMenuUI.LastResumeFrame
            || Time.frameCount <= DualWieldWheelUI.LastCloseFrame
            || PauseMenuUI.IsPaused
            || DualWieldWheelUI.IsMenuOpen
            || Time.timeScale <= 0.0001f
            || (Player1.Instance != null && Player1.Instance.IsDead))
        {
            ApplyCameraLocalRotation();
            LastLookDelta = Vector2.zero;
            return;
        }

        float rawMouseX;
        float rawMouseY;
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 rawDelta = mouse.delta.ReadValue();
            // Unity Legacy InputManager (sensitivity 0.1) ile birebir ayni hassasiyet olcegi (0.05) + sifir Windows ivmesi (Raw Input)
            rawMouseX = rawDelta.x * 0.05f;
            rawMouseY = rawDelta.y * 0.05f;
        }
        else
        {
            rawMouseX = Input.GetAxisRaw("Mouse X");
            rawMouseY = Input.GetAxisRaw("Mouse Y");
        }

        if (Mathf.Approximately(rawMouseX, 0f) && Mathf.Approximately(rawMouseY, 0f))
        {
            ApplyCameraLocalRotation();
            LastLookDelta = Vector2.zero;
            return;
        }

        // Sway sistemleri için kare süresi (kamera hassasiyetine kesinlikle etki etmez)
        float scaledDt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.033f);
        float unscaledDt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0001f, 0.033f);
        LastLookDeltaTime = (Time.timeScale < 0.999f)
            ? Mathf.Lerp(scaledDt, unscaledDt, slowMoLookCompensation)
            : scaledDt;

        // Ham 1:1 Fare Ölçekleme: FPS'ten bağımsız sabit referans adım (1/60) kullanarak ivme/FPS farkını tamamen yok et
        const float ReferenceStep = 1f / 60f;
        float slowMoScale = (Time.timeScale < 0.999f)
            ? Mathf.Lerp(Mathf.Clamp01(Time.timeScale), 1f, slowMoLookCompensation)
            : 1f;

        float degPerUnit = fareHassasiyeti * ReferenceStep * slowMoScale;
        float fareX = rawMouseX * degPerUnit;
        float fareY = rawMouseY * degPerUnit * (fareTersY ? -1f : 1f);

        // Yalnızca Alt-Tab / pencere odak geçişi sıçramalarına karşı geniş güvenlik sınırı (±90°); hızlı flick'leri kesmez
        fareX = Mathf.Clamp(fareX, -90f, 90f);
        fareY = Mathf.Clamp(fareY, -90f, 90f);

        // 1. Dikey Bakış (Pitch) + Anlık Alt-Kare Yatay Ofset (Rigidbody Interpolation'ı bozmadan 1:1 tepki verir)
        float prevPitch = xRotation;
        xRotation -= fareY;
        xRotation = Mathf.Clamp(xRotation, minDikeyAci, maxDikeyAci);

        float appliedPitch = prevPitch - xRotation;
        LastLookDelta = new Vector2(fareX, appliedPitch);

        // 2. Yatay Bakış (Yaw): Birikim yRotation'da tutulur, gövde ise FixedUpdate'te MoveRotation ile döner
        yRotation = Mathf.Repeat(yRotation + fareX, 360f);
        ApplyCameraLocalRotation();
    }

    public void SetYaw(float yawDegrees)
    {
        yRotation = Mathf.Repeat(yawDegrees, 360f);
        ApplyCameraLocalRotation();
    }

    public void SyncYawFromBody()
    {
        if (oyuncuGovdesi != null)
        {
            yRotation = Mathf.Repeat(oyuncuGovdesi.eulerAngles.y, 360f);
        }
    }

    private void ApplyCameraLocalRotation()
    {
        transform.localRotation = Quaternion.Euler(xRotation, CurrentLocalYawOffset, 0f);
    }

    private float _lastAppliedBodyYaw = float.NaN;

    private void ApplyBodyYawPhysics()
    {
        if (oyuncuGovdesi == null) return;
        if (!float.IsNaN(_lastAppliedBodyYaw) && Mathf.Abs(Mathf.DeltaAngle(_lastAppliedBodyYaw, yRotation)) < 0.0001f)
            return;
        _lastAppliedBodyYaw = yRotation;

        CacheBodyRigidbody();
        Quaternion targetRot = Quaternion.Euler(0f, yRotation, 0f);
        if (_bodyRb != null)
        {
            _bodyRb.angularVelocity = Vector3.zero;
            _bodyRb.MoveRotation(targetRot);
        }
        else
        {
            oyuncuGovdesi.rotation = targetRot;
        }
    }

    /// <summary>
    /// Nişangahın yukarı şahlanması (Kalıcı recoil tırmanışı için yardımcı)
    /// </summary>
    public void AddPitchClimb(float climbAmount)
    {
        xRotation -= climbAmount;
        xRotation = Mathf.Clamp(xRotation, minDikeyAci, maxDikeyAci);
        ApplyCameraLocalRotation();
    }

    /// <summary>
    /// Kalıcı ateş geri tepmesi (Pitch yukarı pozitif, Yaw sağa pozitif - derece).
    /// Bakış açısını doğrudan günceller; crosshair yeni hedefte kalır.
    /// </summary>
    public void AddAimKick(float pitchUpDeg, float yawRightDeg)
    {
        xRotation = Mathf.Clamp(xRotation - pitchUpDeg, minDikeyAci, maxDikeyAci);
        yRotation = Mathf.Repeat(yRotation + yawRightDeg, 360f);
        ApplyCameraLocalRotation();
    }

    public void SetFieldOfView(float newFov)
    {
        fieldOfView = Mathf.Clamp(newFov, 45f, 105f);
        if (cam == null) cam = GetComponent<Camera>();
        if (cam != null) cam.fieldOfView = fieldOfView;
        CameraShake cs = GetComponent<CameraShake>();
        if (cs != null) cs.baseFOV = fieldOfView;
    }

    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        LastCursorLockFrame = Time.frameCount;
    }

    public void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
