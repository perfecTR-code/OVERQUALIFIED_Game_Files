using UnityEngine;

/// <summary>
/// FPS Kamera Bakış Kontrolcüsü (First Person Shooter Camera Look)
/// Karakterin baş ve gövde dönüşünü mouse girişine göre pürüzsüzce yönetir.
/// Dikey bakış (Pitch) kamerada, yatay bakış (Yaw) karakter gövdesinde uygulanır.
/// Procedural kamera efektleri (Sarsıntı, Geri Tepme, Head Bob) CameraShake bileşeninde LateUpdate'te uygulanır.
/// </summary>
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

    // Kameranın dikey açısını (Pitch) tutan değişken
    private float xRotation = 0f;

    public float CurrentPitch => xRotation;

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
    }

    private void Start()
    {
        if (otomatikImlecKilitle)
        {
            LockCursor();
        }

        // Mevcut dikey açıyı oku ve sınırla
        xRotation = transform.localEulerAngles.x;
        if (xRotation > 180f) xRotation -= 360f;
        xRotation = Mathf.Clamp(xRotation, minDikeyAci, maxDikeyAci);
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
            transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            LastLookDelta = Vector2.zero;
            return;
        }

        float rawMouseX = Input.GetAxisRaw("Mouse X");
        float rawMouseY = Input.GetAxisRaw("Mouse Y");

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

        // 1. Dikey Bakış (Pitch): Sadece Kamera döner
        float prevPitch = xRotation;
        xRotation -= fareY;
        xRotation = Mathf.Clamp(xRotation, minDikeyAci, maxDikeyAci);
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        float appliedPitch = prevPitch - xRotation;
        LastLookDelta = new Vector2(fareX, appliedPitch);

        // 2. Yatay Bakış (Yaw): Karakterin GÖVDESİ döner
        if (oyuncuGovdesi != null)
        {
            oyuncuGovdesi.Rotate(Vector3.up * fareX);
        }
    }

    /// <summary>
    /// Nişangahın yukarı şahlanması (Kalıcı recoil tırmanışı için yardımcı)
    /// </summary>
    public void AddPitchClimb(float climbAmount)
    {
        xRotation -= climbAmount;
        xRotation = Mathf.Clamp(xRotation, minDikeyAci, maxDikeyAci);
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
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
