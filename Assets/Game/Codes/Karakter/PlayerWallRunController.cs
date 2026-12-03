using UnityEngine;

/// <summary>
/// Ghostrunner / Titanfall Tarzı Duvar Koşusu (Wall-Run), Duvar Zıplaması (Wall-Jump)
/// ve Duvar Sonrası Ekstra Hava Zıplaması (+1 Air Jump) Kontrolcüsü.
/// Sahnedeki herhangi bir dikey duvarda otomatik çalışır; kamera yatışı, FOV artışı,
/// ivme koruyucu hava kontrolü, duvar ayak sesi ve parkur HUD bildirimleri sağlar.
/// </summary>
[DisallowMultipleComponent]
public class PlayerWallRunController : MonoBehaviour
{
    public static PlayerWallRunController Instance { get; private set; }

    public static bool IsWallRunningActive => Instance != null && Instance.IsWallRunning;
    public static float CurrentWallRunRoll => Instance != null ? Instance.CurrentRollAngle : 0f;
    public static int AirJumpsRemainingStatic => Instance != null ? Instance.AirJumpsRemaining : 0;

    [Header("=== GENEL VE DUVAR ALGILAMA ===")]
    [Tooltip("Duvar koşusu ve ekstra hava zıplaması sistemini aktif et")]
    public bool enableWallRun = true;

    [Tooltip("Duvar olarak algılanacak fizik katmanları (Varsayılan: Tüm dikey duvarlar)")]
    public LayerMask wallLayerMask = ~0;

    [Tooltip("Açık = Sadece belirli Tag'e sahip duvarlarda koşulur | Kapalı = Tüm uygun dikey duvarlarda çalışır")]
    public bool requireWallTag = false;

    [Tooltip("requireWallTag açıksa aranacak Tag adı")]
    public string wallTag = "WallRun";

    [Tooltip("Havada sağ/sol duvara tutunma algılama mesafesi (metre)")]
    [Range(0.55f, 1.8f)]
    public float wallCheckDistance = 0.88f;

    [Tooltip("Koşarken duvarla teması koruma kontrol mesafesi (metre)")]
    [Range(0.8f, 2.5f)]
    public float wallStickCheckDistance = 1.25f;

    [Tooltip("Zemine çok yakınken kazara duvara yapışmamak için minimum yükseklik (metre)")]
    [Range(0.1f, 1.5f)]
    public float minHeightAboveGround = 0.35f;

    [Tooltip("Zıpladıktan sonra duvara tutunabilmek için gereken minimum hava süresi (sn)")]
    [Range(0.02f, 0.4f)]
    public float minAirTimeBeforeAttach = 0.07f;

    [Tooltip("Yüzeyin dikey duvar sayılması için maksimum Y normal sapması")]
    [Range(0.05f, 0.5f)]
    public float maxWallNormalY = 0.25f;

    [Tooltip("Aynı duvardan zıpladıktan sonra o duvara tekrar tutunabilme bekleme süresi (sn)")]
    [Range(0.15f, 1.5f)]
    public float sameWallReattachCooldown = 0.45f;

    [Tooltip("Bir duvardan diğer duvara zincirleme geçerken kısa sıfırlama aralığı (sn)")]
    [Range(0.04f, 0.4f)]
    public float wallSwitchCooldown = 0.12f;

    [Header("=== DUVAR KOŞUSU FİZİĞİ ===")]
    [Tooltip("Duvar koşusundaki minimum akış hızı (m/s)")]
    public float wallRunMinSpeed = 16.5f;

    [Tooltip("Duvar koşusunda ulaşılabilecek maksimum hız (m/s)")]
    public float wallRunMaxSpeed = 24f;

    [Tooltip("Duvara girerken mevcut yatay hızı koruma/artırma çarpanı")]
    [Range(0.8f, 1.5f)]
    public float wallRunEntrySpeedKeep = 1.05f;

    [Tooltip("Tek seferde maksimum duvarda kalma süresi (sn)")]
    [Range(0.5f, 4.5f)]
    public float wallRunMaxDuration = 1.85f;

    [Tooltip("Duvara ilk yapışmada hafif yukarı kaldırma desteği")]
    [Range(0f, 6f)]
    public float wallRunInitialUpBoost = 2.0f;

    [Tooltip("Duvar koşusunun ilerleyen kısmında devreye giren hafif yerçekimi")]
    [Range(0f, 12f)]
    public float wallRunGravity = 3.2f;

    [Tooltip("Oyuncuyu duvara nazikçe yapışık tutan iç çekim gücü")]
    [Range(0f, 10f)]
    public float wallStickForce = 2.8f;

    [Tooltip("Engel yüzünden hız bunun altına düşerse duvar koşusu sonlanır")]
    public float wallStopSpeedThreshold = 3.0f;

    [Header("=== WALL-JUMP & GHOSTRUNNER EKSTRA HAVA ZIPLAMASI ===")]
    [Tooltip("Duvardan zıplayınca dikey fırlatma hızı")]
    public float wallJumpUpVelocity = 12.5f;

    [Tooltip("Duvardan yana (duvar normaline doğru) fırlatma hızı")]
    public float wallJumpSideForce = 11.5f;

    [Tooltip("Duvardan zıplayınca ileri hız koruma/artırma çarpanı")]
    [Range(0.85f, 1.4f)]
    public float wallJumpForwardBoost = 1.08f;

    [Tooltip("Duvardan ayrıldıktan sonra hâlâ wall-jump sayılan tolerans süresi (Coyote Time)")]
    [Range(0.05f, 0.35f)]
    public float wallCoyoteTime = 0.16f;

    [Tooltip("Duvar koşusu yapınca kazanılan ekstra havada zıplama hakkı (Ghostrunner = 1)")]
    [Range(0, 3)]
    public int extraJumpsAfterWallRun = 1;

    [Tooltip("Düz zeminden zıplayınca taban hava zıplama hakkı (0 = sadece duvardan sonra verir, 1 = hep çift zıplama)")]
    [Range(0, 2)]
    public int baseAirJumps = 0;

    [Tooltip("Ekstra hava zıplamasının dikey yükselme hızı")]
    public float airJumpUpVelocity = 11.5f;

    [Tooltip("Duvar veya hava zıplaması sonrası WASD yön kırma ivmesi")]
    public float wallAirControlAccel = 28f;

    [Tooltip("Havada yüksek momentumun yavaşça sönümlenme oranı")]
    public float wallAirMomentumDrag = 0.30f;

    [Tooltip("Ekstra hava zıplamasında WASD yönüne anlık hizalanma gücü (0..1)")]
    [Range(0f, 1f)]
    public float airJumpSteerSnap = 0.65f;

    [Header("=== KAMERA, SES VE HUD ===")]
    [Tooltip("Duvar koşusunda kameranın duvarın ters yönüne yatma açısı (derece)")]
    [Range(0f, 25f)]
    public float wallRunCameraRoll = 14f;

    [Tooltip("Duvar koşusunda ekstra görüş açısı genişlemesi (derece)")]
    [Range(0f, 18f)]
    public float wallRunFOVBoost = 7.5f;

    [Tooltip("Kamera yatışı ve FOV yumuşatma hızı")]
    public float cameraBlendSpeed = 13f;

    [Tooltip("Duvara yapışma anındaki hafif sarsıntı (Trauma)")]
    [Range(0f, 0.4f)]
    public float wallRunEntryTrauma = 0.10f;

    [Tooltip("Duvarda koşarken adım sesi aralığı (saniye)")]
    public float wallStepInterval = 0.24f;

    [Tooltip("Ekran altında Parkur / Hava Zıplaması hazır göstergesini göster")]
    public bool showParkourHud = true;

    [Tooltip("İsteğe bağlı özel ses klipleri (boşsa kodla sentezlenir)")]
    public AudioClip customWallAttachClip;
    public AudioClip customWallJumpClip;
    public AudioClip customAirJumpClip;

    [Range(0f, 1f)]
    public float parkourAudioVolume = 0.45f;

    public bool IsWallRunning => _isWallRunning;
    public int WallSide => _wallSide; // -1: Sol duvar, +1: Sağ duvar, 0: Yok
    public float CurrentRollAngle => _currentRoll;
    public int AirJumpsRemaining => _airJumpsRemaining;
    public bool IsCarryingAirMomentum => _isCarryingAirMomentum;
    public bool HasPendingJump => _pendingWallJump || _pendingAirJump;
    public AudioClip ProceduralWallAttachClip => _procAttachClip;
    public AudioClip ProceduralWallJumpClip => _procWallJumpClip;
    public AudioClip ProceduralAirJumpClip => _procAirJumpClip;

    private Rigidbody _rb;
    private CapsuleCollider _capsule;
    private PlayerSlideController _slideController;
    private KarakterKontroluDuzeltilmis _moveController;

    private bool _isWallRunning = false;
    private int _wallSide = 0;
    private Collider _currentWallCollider;
    private Vector3 _wallNormal = Vector3.right;
    private Vector3 _wallForward = Vector3.forward;
    private Vector3 _lastWallHitPoint = Vector3.zero;
    private float _currentWallSpeed = 16.5f;
    private float _wallVerticalVel = 0f;
    private float _wallRunElapsed = 0f;
    private bool _endByDuration = false;

    private bool _pendingWallJump = false;
    private bool _pendingAirJump = false;
    private bool _isCarryingAirMomentum = false;
    private float _airMomentumStartTime = -10f;
    private int _airJumpsRemaining = 0;

    private float _lastGroundedTime = -10f;
    private float _lastWallExitTime = -10f;
    private float _wallCoyoteTimer = 0f;
    private bool _wallCoyoteConsumed = false;

    private Collider _lastWallCollider;
    private Vector3 _lastWallNormal = Vector3.zero;
    private Vector3 _lastWallPoint = Vector3.zero;
    private float _sameWallBlockUntil = 0f;
    private float _anyWallBlockUntil = 0f;

    private float _wallRunBlend = 0f;
    private float _currentRoll = 0f;
    private float _wallBobPhase = 0f;
    private float _nextWallStepTime = 0f;
    private bool _isGroundedCached = false;
    private float _baseParkourPitch = 1f;

    private AudioSource _parkourAudioSource;
    private AudioClip _procAttachClip;
    private AudioClip _procWallJumpClip;
    private AudioClip _procAirJumpClip;
    private AudioClip _procWallStepClip;
    private GUIStyle _hudStyle;

    private readonly RaycastHit[] _rayBuffer = new RaycastHit[12];
    private readonly Vector3[] _probeDirs = new Vector3[2];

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
        _slideController = GetComponent<PlayerSlideController>();
        _moveController = GetComponent<KarakterKontroluDuzeltilmis>();

        _airJumpsRemaining = Mathf.Max(0, baseAirJumps);
        SetupAudio();
    }

    private void SetupAudio()
    {
        _parkourAudioSource = gameObject.AddComponent<AudioSource>();
        _parkourAudioSource.spatialBlend = 0f;
        _parkourAudioSource.playOnAwake = false;
        _parkourAudioSource.priority = 36;

        _procAttachClip = CreateWhooshClip(260f, 110f, 0.14f, 0.28f, "_ProcWallAttach");
        _procWallJumpClip = CreateWhooshClip(180f, 440f, 0.18f, 0.32f, "_ProcWallJump");
        _procAirJumpClip = CreateWhooshClip(320f, 680f, 0.16f, 0.30f, "_ProcAirJump");
        _procWallStepClip = CreateStepClip("_ProcWallStep");
    }

    private static AudioClip CreateWhooshClip(float startFreq, float endFreq, float duration, float amp, string clipName)
    {
        const int sampleRate = 22050;
        int sampleCount = Mathf.Max(64, Mathf.RoundToInt(sampleRate * duration));
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(clipName.GetHashCode());
        float lowPass = 0f;
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)(sampleCount - 1);
            float env = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((1f - t) / 0.55f);

            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            float tone = Mathf.Sin(phase) * 0.45f;

            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lowPass = Mathf.Lerp(lowPass, white, 0.28f);

            samples[i] = (tone + lowPass * 0.75f) * env * amp;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateStepClip(string clipName)
    {
        const int sampleRate = 22050;
        const float duration = 0.075f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rng = new System.Random(4242);
        float lp = 0f;
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)(sampleCount - 1);
            float env = Mathf.Pow(1f - t, 2.2f);
            float freq = Mathf.Lerp(175f, 70f, t);
            phase += 2f * Mathf.PI * freq / sampleRate;

            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = Mathf.Lerp(lp, white, 0.35f);
            samples[i] = (Mathf.Sin(phase) * 0.55f + lp * 0.55f) * env * 0.34f;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void Update()
    {
        if (Time.timeScale <= 0.0001f)
            return;

        if (_slideController == null) _slideController = PlayerSlideController.Instance ?? GetComponent<PlayerSlideController>();
        if (_moveController == null) _moveController = GetComponent<KarakterKontroluDuzeltilmis>();

        bool groundedNow = CheckGroundedFast();
        _isGroundedCached = groundedNow;

        bool canResetOnGround = groundedNow
                                && !_isWallRunning
                                && !_pendingWallJump
                                && !_pendingAirJump
                                && Time.time - _airMomentumStartTime > 0.10f
                                && (_rb == null || _rb.linearVelocity.y <= 0.6f);

        if (groundedNow)
        {
            _lastGroundedTime = Time.time;
            if (canResetOnGround)
            {
                _airJumpsRemaining = Mathf.Max(0, baseAirJumps);
                _wallCoyoteTimer = 0f;
                _wallCoyoteConsumed = false;
                _lastWallCollider = null;
                _sameWallBlockUntil = 0f;
            }
        }

        if (!_isWallRunning && _wallCoyoteTimer > 0f)
        {
            _wallCoyoteTimer = Mathf.Max(0f, _wallCoyoteTimer - Time.deltaTime);
        }

        bool menuBlocking = Cursor.lockState != CursorLockMode.Locked
                            || WeaponSwaySystem.IsMenuOpen
                            || WeaponVFXManager.IsMenuOpen
                            || RifleAnimationTweakUI.IsMenuOpen
                            || EnemyArenaSpawnerUI.IsMenuOpen
                            || AudioTweakUI.IsMenuOpen
                            || (Player1.Instance != null && Player1.Instance.IsDead);

        if (_isWallRunning)
        {
            if (menuBlocking)
            {
                EndWallRun(exitedByJump: false);
            }
            else
            {
                UpdateActiveWallRunVisualsAndInput();
            }
        }
        else if (enableWallRun && !menuBlocking && !groundedNow)
        {
            TryDetectAndAttachWall();
        }

        UpdateAudioPitch();
        ApplyCameraChannels();
    }

    private void UpdateActiveWallRunVisualsAndInput()
    {
        float v = Input.GetAxisRaw("Vertical");
        bool slidePressed = _slideController != null && (Input.GetKeyDown(_slideController.slideKey)
                                                         || (_slideController.altSlideKey != KeyCode.None && Input.GetKeyDown(_slideController.altSlideKey)));
        Vector3 flatForward = new Vector3(transform.forward.x, 0f, transform.forward.z);
        bool turnedBackwards = flatForward.sqrMagnitude > 0.01f && Vector3.Dot(flatForward.normalized, _wallForward) < -0.35f;

        if (v < -0.25f || slidePressed || turnedBackwards)
        {
            EndWallRun(exitedByJump: false);
            return;
        }

        float stepRate = Mathf.Lerp(10.5f, 15.5f, Mathf.Clamp01(_currentWallSpeed / Mathf.Max(1f, wallRunMaxSpeed)));
        _wallBobPhase = (_wallBobPhase + Time.deltaTime * stepRate) % (4f * Mathf.PI);

        if (Time.time >= _nextWallStepTime)
        {
            _nextWallStepTime = Time.time + Mathf.Max(0.12f, wallStepInterval);
            PlayWallStepAudio();
        }
    }

    private void TryDetectAndAttachWall()
    {
        if (PlayerSlideController.IsCrouchingLow)
            return;

        if (Time.time - _lastGroundedTime < minAirTimeBeforeAttach)
            return;

        if (Time.time < _anyWallBlockUntil)
            return;

        if (HasGroundBelow(minHeightAboveGround))
            return;

        float v = Input.GetAxisRaw("Vertical");
        Vector3 horizVel = _rb != null ? new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z) : Vector3.zero;
        float horizSpeed = horizVel.magnitude;

        if (v <= 0.1f && horizSpeed < 5.5f)
            return;
        if (v < -0.1f)
            return;

        Vector3 flatForward = new Vector3(transform.forward.x, 0f, transform.forward.z);
        Vector3 flatRight = new Vector3(transform.right.x, 0f, transform.right.z);
        if (flatForward.sqrMagnitude < 0.001f || flatRight.sqrMagnitude < 0.001f)
            return;

        flatForward.Normalize();
        flatRight.Normalize();

        Vector3 chestOrigin = GetChestProbeOrigin();

        bool foundRight = TryFindWallOnSide(chestOrigin, flatRight, flatForward, out RaycastHit rightHit);
        bool foundLeft = TryFindWallOnSide(chestOrigin, -flatRight, flatForward, out RaycastHit leftHit);

        if (!foundRight && !foundLeft)
            return;

        int chosenSide;
        RaycastHit chosenHit;

        if (foundRight && foundLeft)
        {
            if (rightHit.distance <= leftHit.distance)
            {
                chosenSide = 1;
                chosenHit = rightHit;
            }
            else
            {
                chosenSide = -1;
                chosenHit = leftHit;
            }
        }
        else if (foundRight)
        {
            chosenSide = 1;
            chosenHit = rightHit;
        }
        else
        {
            chosenSide = -1;
            chosenHit = leftHit;
        }

        StartWallRun(chosenHit, chosenSide, flatForward, horizVel);
    }

    private bool TryFindWallOnSide(Vector3 origin, Vector3 sideDir, Vector3 forwardDir, out RaycastHit bestHit)
    {
        bestHit = default;
        float bestDist = float.MaxValue;
        bool found = false;

        _probeDirs[0] = sideDir;
        _probeDirs[1] = (sideDir + forwardDir * 0.52f).normalized;

        for (int d = 0; d < _probeDirs.Length; d++)
        {
            int count = Physics.RaycastNonAlloc(
                origin,
                _probeDirs[d],
                _rayBuffer,
                wallCheckDistance,
                wallLayerMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _rayBuffer[i];
                if (!IsValidWallHit(hit, forwardDir))
                    continue;

                if (hit.distance < bestDist)
                {
                    bestDist = hit.distance;
                    bestHit = hit;
                    found = true;
                }
            }
        }

        return found;
    }

    private bool IsValidWallHit(RaycastHit hit, Vector3 flatForward)
    {
        Collider col = hit.collider;
        if (IsIgnoredWallCollider(col))
            return false;

        if (Mathf.Abs(hit.normal.y) > maxWallNormalY)
            return false;

        Vector3 flatNormal = new Vector3(hit.normal.x, 0f, hit.normal.z);
        if (flatNormal.sqrMagnitude < 0.01f)
            return false;
        flatNormal.Normalize();

        // Duvara tam dik (kafa kafaya) çarparken değil, yan açıyla yaklaşırken tutun
        if (Vector3.Dot(flatForward, -flatNormal) > 0.88f)
            return false;

        if (Time.time < _sameWallBlockUntil)
        {
            if (col == _lastWallCollider && Vector3.Dot(flatNormal, _lastWallNormal) > 0.70f)
                return false;

            if (Vector3.Dot(flatNormal, _lastWallNormal) > 0.94f)
            {
                float planeDelta = Mathf.Abs(Vector3.Dot(hit.point - _lastWallPoint, _lastWallNormal));
                if (planeDelta < 0.85f)
                    return false;
            }
        }

        return true;
    }

    private bool IsIgnoredWallCollider(Collider col)
    {
        if (col == null || col == _capsule || col.transform.IsChildOf(transform))
            return true;

        if (requireWallTag && !col.CompareTag(wallTag))
            return true;

        if (col.GetComponentInParent<EnemyHealth>() != null || col.GetComponentInParent<EnemyAI>() != null)
            return true;

        Rigidbody otherRb = col.attachedRigidbody;
        if (otherRb != null && !otherRb.isKinematic)
            return true;

        return false;
    }

    private void StartWallRun(RaycastHit hit, int side, Vector3 flatForward, Vector3 currentHorizVel)
    {
        _slideController?.CancelAirMomentum();

        _isWallRunning = true;
        _isCarryingAirMomentum = false;
        _pendingWallJump = false;
        _pendingAirJump = false;
        _wallCoyoteTimer = 0f;
        _wallCoyoteConsumed = false;
        _endByDuration = false;

        _wallSide = side;
        _currentWallCollider = hit.collider;
        _lastWallHitPoint = hit.point;
        _wallNormal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
        _wallForward = ComputeWallForward(_wallNormal, flatForward, currentHorizVel);

        float horizSpeed = currentHorizVel.magnitude;
        float minCap = Mathf.Max(4f, wallRunMinSpeed);
        float maxCap = Mathf.Max(minCap, wallRunMaxSpeed);
        _currentWallSpeed = Mathf.Clamp(Mathf.Max(minCap, horizSpeed * wallRunEntrySpeedKeep), minCap, maxCap);

        float currentVelY = _rb != null ? _rb.linearVelocity.y : 0f;
        _wallVerticalVel = Mathf.Clamp(currentVelY * 0.45f, -1.5f, 3.5f) + wallRunInitialUpBoost;
        _wallRunElapsed = 0f;
        _wallBobPhase = 0f;
        _nextWallStepTime = Time.time + 0.08f;

        // Ghostrunner ruhu: Duvara girince ekstra hava zıplaması hakkını garantile / tazele
        _airJumpsRemaining = Mathf.Max(_airJumpsRemaining, Mathf.Max(0, extraJumpsAfterWallRun));

        if (CameraShake.Instance != null && wallRunEntryTrauma > 0.001f)
        {
            CameraShake.Instance.AddTrauma(wallRunEntryTrauma);
        }

        PlayParkourClip(customWallAttachClip != null ? customWallAttachClip : _procAttachClip, 0.85f);
    }

    private Vector3 ComputeWallForward(Vector3 wallNormal, Vector3 preferredDir, Vector3 fallbackVel)
    {
        Vector3 tangentA = Vector3.Cross(wallNormal, Vector3.up);
        if (tangentA.sqrMagnitude < 0.0001f)
            return Vector3.forward;
        tangentA.Normalize();

        Vector3 refDir = preferredDir.sqrMagnitude > 0.01f ? preferredDir : fallbackVel;
        refDir.y = 0f;
        if (refDir.sqrMagnitude < 0.001f)
            refDir = transform.forward;

        return Vector3.Dot(tangentA, refDir) >= 0f ? tangentA : -tangentA;
    }

    public bool TryRequestWallJump()
    {
        if (!enableWallRun)
            return false;

        if (_isWallRunning)
        {
            _pendingWallJump = true;
            return true;
        }

        if (_wallCoyoteTimer > 0f && !_wallCoyoteConsumed)
        {
            _wallCoyoteConsumed = true;
            _wallCoyoteTimer = 0f;
            _pendingWallJump = true;
            return true;
        }

        return false;
    }

    public bool TryRequestAirJump()
    {
        if (!enableWallRun || _isWallRunning || _pendingWallJump)
            return false;

        if (_airJumpsRemaining <= 0)
            return false;

        if (_slideController != null && (_slideController.IsSliding || _slideController.IsForcedCrouch))
            return false;

        _pendingAirJump = true;
        _slideController?.CancelAirMomentum();
        return true;
    }

    public bool StepWallRunPhysics(Vector3 moveInputDir, float normalMoveSpeed, out Vector3 outVelocity)
    {
        outVelocity = Vector3.zero;
        if (_rb == null)
            return false;

        float fdt = Time.fixedDeltaTime;

        // A1. Duvar Zıplaması (Wall-Jump)
        if (_pendingWallJump)
        {
            _pendingWallJump = false;
            _pendingAirJump = false;

            Vector3 flatLook = new Vector3(transform.forward.x, 0f, transform.forward.z);
            Vector3 jumpForward = _wallForward;
            if (flatLook.sqrMagnitude > 0.01f)
            {
                flatLook.Normalize();
                if (Vector3.Dot(flatLook, _wallForward) > 0.10f && Vector3.Dot(flatLook, _wallNormal) > -0.25f)
                {
                    jumpForward = Vector3.Slerp(_wallForward, flatLook, 0.55f).normalized;
                }
            }

            float maxCap = Mathf.Max(wallRunMinSpeed, wallRunMaxSpeed);
            float forwardSpeed = Mathf.Clamp(
                Mathf.Max(normalMoveSpeed, _currentWallSpeed) * wallJumpForwardBoost,
                normalMoveSpeed,
                maxCap * 1.15f);

            Vector3 horiz = jumpForward * forwardSpeed + _wallNormal * wallJumpSideForce;
            float maxJumpHoriz = maxCap * 1.25f;
            if (horiz.magnitude > maxJumpHoriz)
            {
                horiz = horiz.normalized * maxJumpHoriz;
            }

            EndWallRun(exitedByJump: true);
            _isCarryingAirMomentum = true;
            _airMomentumStartTime = Time.time;

            PlayParkourClip(customWallJumpClip != null ? customWallJumpClip : _procWallJumpClip, 1.0f);
            CameraShake.Instance?.ShakeCustom(0.08f, -1.2f, 0f);

            outVelocity = new Vector3(horiz.x, wallJumpUpVelocity, horiz.z);
            return true;
        }

        // A2. Duvar Sonrası Ekstra Hava Zıplaması (Ghostrunner Air Jump)
        if (_pendingAirJump)
        {
            _pendingAirJump = false;
            _wallCoyoteTimer = 0f;
            _wallCoyoteConsumed = true;
            _airJumpsRemaining = Mathf.Max(0, _airJumpsRemaining - 1);

            _slideController?.CancelAirMomentum();
            _isCarryingAirMomentum = true;
            _airMomentumStartTime = Time.time;

            Vector3 curHoriz = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            float speedMag = Mathf.Max(curHoriz.magnitude, normalMoveSpeed);

            Vector3 flatInput = new Vector3(moveInputDir.x, 0f, moveInputDir.z);
            if (flatInput.sqrMagnitude > 0.01f)
            {
                Vector3 targetDir = flatInput.normalized;
                Vector3 curDir = curHoriz.sqrMagnitude > 0.05f ? curHoriz.normalized : targetDir;
                Vector3 blendedDir = Vector3.Slerp(curDir, targetDir, airJumpSteerSnap).normalized;
                curHoriz = blendedDir * speedMag;
            }
            else if (curHoriz.sqrMagnitude < 0.01f)
            {
                curHoriz = Vector3.zero;
            }

            PlayParkourClip(customAirJumpClip != null ? customAirJumpClip : _procAirJumpClip, 1.0f);
            CameraShake.Instance?.ShakeCustom(0.07f, -1.1f, 0f);

            outVelocity = new Vector3(curHoriz.x, airJumpUpVelocity, curHoriz.z);
            return true;
        }

        // B. Aktif Duvar Koşusu Fiziği
        if (_isWallRunning)
        {
            if (!TryReprobeCurrentWall(out RaycastHit wallHit))
            {
                EndWallRun(exitedByJump: false);
                if (_isCarryingAirMomentum)
                {
                    outVelocity = new Vector3(_wallForward.x * _currentWallSpeed, _wallVerticalVel, _wallForward.z * _currentWallSpeed);
                    return true;
                }
                return false;
            }

            Vector3 newNormal = new Vector3(wallHit.normal.x, 0f, wallHit.normal.z);
            if (newNormal.sqrMagnitude > 0.01f && Mathf.Abs(wallHit.normal.y) <= maxWallNormalY)
            {
                _wallNormal = newNormal.normalized;
                _wallForward = ComputeWallForward(_wallNormal, _wallForward, _wallForward);
                _lastWallHitPoint = wallHit.point;
                _currentWallCollider = wallHit.collider;
            }
            else
            {
                EndWallRun(exitedByJump: false);
                if (_isCarryingAirMomentum)
                {
                    outVelocity = new Vector3(_wallForward.x * _currentWallSpeed, _wallVerticalVel, _wallForward.z * _currentWallSpeed);
                    return true;
                }
                return false;
            }

            float actualHorizSpeed = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.z).magnitude;
            if (_wallRunElapsed > 0.14f && actualHorizSpeed < wallStopSpeedThreshold)
            {
                EndWallRun(exitedByJump: false);
                return false;
            }

            if (_wallRunElapsed > 0.12f && CheckGroundedFast() && _wallVerticalVel <= 0.1f)
            {
                EndWallRun(exitedByJump: false);
                return false;
            }

            _wallRunElapsed += fdt;
            if (_wallRunElapsed >= wallRunMaxDuration)
            {
                _endByDuration = true;
                EndWallRun(exitedByJump: false);
                Vector3 pushOff = _wallForward * _currentWallSpeed + _wallNormal * 3.5f;
                outVelocity = new Vector3(pushOff.x, Mathf.Min(_wallVerticalVel, -0.5f), pushOff.z);
                return true;
            }

            float durationRatio = _wallRunElapsed / Mathf.Max(0.2f, wallRunMaxDuration);
            if (durationRatio < 0.35f)
            {
                _wallVerticalVel = Mathf.MoveTowards(_wallVerticalVel, 0f, 5.5f * fdt);
            }
            else
            {
                _wallVerticalVel -= wallRunGravity * fdt;
            }

            float minCap = Mathf.Max(4f, wallRunMinSpeed);
            float maxCap = Mathf.Max(minCap, wallRunMaxSpeed);
            _currentWallSpeed = Mathf.Clamp(_currentWallSpeed, minCap, maxCap);

            float capRadius = _capsule != null ? _capsule.radius : 0.5f;
            float stickPull = wallHit.distance > (capRadius + 0.08f) ? wallStickForce : 0f;
            Vector3 horizVel = _wallForward * _currentWallSpeed - _wallNormal * stickPull;

            outVelocity = new Vector3(horizVel.x, _wallVerticalVel, horizVel.z);
            return true;
        }

        // C. Wall-Jump / Air-Jump Sonrası Hava İvmesi & Kontrolü
        if (_isCarryingAirMomentum)
        {
            if (Time.time - _airMomentumStartTime > 0.12f && CheckGroundedFast() && _rb.linearVelocity.y <= 0.15f)
            {
                _isCarryingAirMomentum = false;
                return false;
            }

            Vector3 currentHoriz = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            float currentMag = currentHoriz.magnitude;

            if (wallAirMomentumDrag > 0f && currentMag > normalMoveSpeed)
            {
                currentMag = Mathf.Max(normalMoveSpeed, currentMag - wallAirMomentumDrag * fdt * 10f);
                if (currentHoriz.sqrMagnitude > 0.0001f)
                    currentHoriz = currentHoriz.normalized * currentMag;
            }

            Vector3 flatInput = new Vector3(moveInputDir.x, 0f, moveInputDir.z);
            if (flatInput.sqrMagnitude > 0.01f)
            {
                float desiredMag = Mathf.Max(normalMoveSpeed, currentMag);
                Vector3 desiredHoriz = flatInput.normalized * desiredMag;
                currentHoriz = Vector3.MoveTowards(currentHoriz, desiredHoriz, wallAirControlAccel * fdt);
            }

            outVelocity = new Vector3(currentHoriz.x, _rb.linearVelocity.y, currentHoriz.z);
            return true;
        }

        return false;
    }

    private bool TryReprobeCurrentWall(out RaycastHit bestHit)
    {
        bestHit = default;
        Vector3 origin = GetChestProbeOrigin();
        int count = Physics.RaycastNonAlloc(
            origin,
            -_wallNormal,
            _rayBuffer,
            wallStickCheckDistance,
            wallLayerMask,
            QueryTriggerInteraction.Ignore);

        float closest = float.MaxValue;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _rayBuffer[i];
            if (IsIgnoredWallCollider(hit.collider))
                continue;

            if (hit.distance < closest)
            {
                closest = hit.distance;
                bestHit = hit;
                found = true;
            }
        }

        return found;
    }

    private void EndWallRun(bool exitedByJump)
    {
        if (!_isWallRunning && !_endByDuration)
            return;

        _isWallRunning = false;
        _endByDuration = false;
        _lastWallExitTime = Time.time;

        _lastWallCollider = _currentWallCollider;
        _lastWallNormal = _wallNormal;
        _lastWallPoint = _lastWallHitPoint;
        _sameWallBlockUntil = Time.time + sameWallReattachCooldown;
        _anyWallBlockUntil = Time.time + wallSwitchCooldown;

        // Duvar koşusundan sonra ekstra hava zıplaması garantilenir
        bool groundedAtExit = CheckGroundedFast();
        _airJumpsRemaining = groundedAtExit
            ? Mathf.Max(0, baseAirJumps)
            : Mathf.Max(_airJumpsRemaining, Mathf.Max(0, extraJumpsAfterWallRun));

        if (!exitedByJump && !groundedAtExit)
        {
            _wallCoyoteTimer = wallCoyoteTime;
            _wallCoyoteConsumed = false;
            _isCarryingAirMomentum = true;
            _airMomentumStartTime = Time.time;
        }
        else
        {
            _wallCoyoteTimer = 0f;
            _wallCoyoteConsumed = true;
        }
    }

    private Vector3 GetChestProbeOrigin()
    {
        if (_capsule == null)
            return transform.position + Vector3.up * 0.25f;

        Vector3 localCenter = _capsule.center;
        return transform.TransformPoint(new Vector3(localCenter.x, localCenter.y + 0.1f, localCenter.z));
    }

    private bool CheckGroundedFast()
    {
        if (_slideController != null && _slideController.isActiveAndEnabled)
            return _slideController.CheckGrounded();

        return HasGroundBelow(0.14f);
    }

    private bool HasGroundBelow(float maxDist)
    {
        float radius = _capsule != null ? _capsule.radius : 0.5f;
        float height = _capsule != null ? _capsule.height : 2.0f;
        Vector3 center = _capsule != null ? _capsule.center : Vector3.zero;
        Vector3 origin = transform.TransformPoint(new Vector3(center.x, center.y - height * 0.5f + 0.1f, center.z));
        float castDist = maxDist + 0.1f;

        int count = Physics.RaycastNonAlloc(origin, Vector3.down, _rayBuffer, castDist, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _rayBuffer[i];
            if (hit.collider == null || hit.collider == _capsule || hit.collider.transform.IsChildOf(transform))
                continue;
            if (hit.normal.y > 0.4f && hit.distance <= castDist + (radius * 0.05f))
                return true;
        }
        return false;
    }

    private void PlayWallStepAudio()
    {
        if (WeaponAudioSystem.Instance != null && WeaponAudioSystem.Instance.PlayWallFootstep(_currentWallCollider))
            return;

        PlayParkourClip(_procWallStepClip, 0.72f);
    }

    private void PlayParkourClip(AudioClip clip, float volumeScale)
    {
        if (_parkourAudioSource == null || clip == null || parkourAudioVolume <= 0.001f)
            return;

        _baseParkourPitch = Random.Range(0.95f, 1.06f);
        _parkourAudioSource.pitch = _baseParkourPitch * SlowMotionController.CurrentAudioPitch;
        _parkourAudioSource.PlayOneShot(clip, parkourAudioVolume * volumeScale);
    }

    private void UpdateAudioPitch()
    {
        if (_parkourAudioSource != null && _parkourAudioSource.isPlaying)
        {
            _parkourAudioSource.pitch = _baseParkourPitch * SlowMotionController.CurrentAudioPitch;
        }
    }

    private void ApplyCameraChannels()
    {
        if (CameraShake.Instance == null) return;

        float udt = Time.timeScale > 0.0001f ? Mathf.Min(Time.unscaledDeltaTime, 0.05f) : 0f;
        float blendFactor = 1f - Mathf.Exp(-Mathf.Max(2f, cameraBlendSpeed) * udt);

        _wallRunBlend = Mathf.Lerp(_wallRunBlend, _isWallRunning ? 1f : 0f, blendFactor);
        if (_wallRunBlend < 0.001f && !_isWallRunning) _wallRunBlend = 0f;

        float desiredRoll = _isWallRunning ? (_wallSide * wallRunCameraRoll) : 0f;
        _currentRoll = Mathf.Lerp(_currentRoll, desiredRoll, blendFactor);
        if (Mathf.Abs(_currentRoll) < 0.01f && !_isWallRunning) _currentRoll = 0f;

        Vector3 wallBobPos = new Vector3(
            Mathf.Sin(_wallBobPhase * 0.5f) * 0.014f,
            (Mathf.Cos(_wallBobPhase) - 1f) * 0.010f,
            0f) * _wallRunBlend;

        CameraShake.Instance.WallRunPosOffset = wallBobPos;
        CameraShake.Instance.WallRunRotOffset = new Vector3(0f, 0f, _currentRoll);
        CameraShake.Instance.WallRunFOVOffset = wallRunFOVBoost * _wallRunBlend;
        CameraShake.Instance.SuppressHeadBobByWallRun = _isWallRunning;
    }

    private void OnGUI()
    {
        if (!showParkourHud || !enableWallRun || Event.current.type != EventType.Repaint)
            return;

        if (Time.timeScale <= 0.0001f
            || Cursor.lockState != CursorLockMode.Locked
            || WeaponSwaySystem.IsMenuOpen
            || WeaponVFXManager.IsMenuOpen
            || RifleAnimationTweakUI.IsMenuOpen
            || EnemyArenaSpawnerUI.IsMenuOpen
            || AudioTweakUI.IsMenuOpen
            || (Player1.Instance != null && Player1.Instance.IsDead))
            return;

        bool showWall = _isWallRunning;
        bool showAirJump = !_isWallRunning && !_isGroundedCached && _airJumpsRemaining > 0;
        if (!showWall && !showAirJump)
            return;

        if (_hudStyle == null)
        {
            _hudStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12,
                fontStyle = FontStyle.Bold
            };
        }

        const float width = 270f;
        const float height = 24f;
        float x = (Screen.width - width) * 0.5f;
        float y = Screen.height - 104f;

        Color prev = GUI.color;
        GUI.color = new Color(0.05f, 0.09f, 0.14f, 0.72f);
        GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);

        string text = showWall
            ? "⟫ DUVAR KOSUSU  [SPACE: ZIPLA]"
            : (_airJumpsRemaining > 1
                ? $"⚡ {_airJumpsRemaining}x HAVA ZIPLAMASI HAZIR [SPACE]"
                : "⚡ HAVA ZIPLAMASI HAZIR [SPACE]");
        _hudStyle.normal.textColor = showWall
            ? new Color(0.95f, 0.98f, 1f, 0.96f)
            : new Color(0.35f, 0.90f, 1f, 0.96f);

        GUI.color = Color.white;
        GUI.Label(new Rect(x, y, width, height), text, _hudStyle);
        GUI.color = prev;
    }

    public void CancelAirMomentum()
    {
        _isCarryingAirMomentum = false;
    }

    private void ResetAllStateAndCamera()
    {
        if (Instance != null && Instance != this)
            return;

        _isWallRunning = false;
        _pendingWallJump = false;
        _pendingAirJump = false;
        _isCarryingAirMomentum = false;
        _wallCoyoteTimer = 0f;
        _wallRunBlend = 0f;
        _currentRoll = 0f;
        _airJumpsRemaining = Mathf.Max(0, baseAirJumps);

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.WallRunPosOffset = Vector3.zero;
            CameraShake.Instance.WallRunRotOffset = Vector3.zero;
            CameraShake.Instance.WallRunFOVOffset = 0f;
            CameraShake.Instance.SuppressHeadBobByWallRun = false;
        }
    }

    public void ForceStopOnDeath()
    {
        ResetAllStateAndCamera();
    }

    private void OnDisable()
    {
        ResetAllStateAndCamera();
    }

    private void OnDestroy()
    {
        ResetAllStateAndCamera();

        if (_procAttachClip != null) Destroy(_procAttachClip);
        if (_procWallJumpClip != null) Destroy(_procWallJumpClip);
        if (_procAirJumpClip != null) Destroy(_procAirJumpClip);
        if (_procWallStepClip != null) Destroy(_procWallStepClip);

        if (Instance == this)
        {
            Instance = null;
        }
    }
}
