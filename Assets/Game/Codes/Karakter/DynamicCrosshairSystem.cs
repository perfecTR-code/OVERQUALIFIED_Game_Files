using System;
using UnityEngine;

[Serializable]
public class CrosshairWeaponProfile
{
    public string weaponName = "Tabanca";

    [Header("Sekil ve Boyut")]
    [Range(3f, 28f)] public float lineLength = 9f;
    [Range(1f, 5f)] public float lineThickness = 2.0f;
    [Range(2f, 36f)] public float baseGap = 7f;
    public bool showCenterDot = true;
    [Range(1.5f, 7f)] public float centerDotSize = 2.5f;

    [Header("Ates Acilmasi (Fire Bloom)")]
    [Range(0.5f, 20f)] public float fireBloomKick = 6.5f;
    [Range(5f, 70f)] public float maxFireBloom = 28f;
    [Range(8f, 80f)] public float bloomExpandSpeed = 38f;
    [Range(5f, 80f)] public float bloomRecoverySpeed = 36f;

    [Header("Hareket ve Kosu Tepkisi")]
    [Range(0f, 20f)] public float walkBloom = 3.5f;
    [Range(0f, 40f)] public float sprintBloom = 12f;
    [Range(0f, 40f)] public float airBloom = 15f;
    [Range(0f, 30f)] public float slideBloom = 8f;
    [Range(0f, 12f)] public float sprintBobAmplitude = 3.2f;
    [Range(0.15f, 1f)] public float sprintAlpha = 0.72f;

    [Header("Kamera Sway (2. Derece Yay)")]
    [Range(0f, 40f)] public float lookSwayX = 16f;
    [Range(0f, 35f)] public float lookSwayY = 12f;
    [Range(0f, 75f)] public float maxSwayOffsetX = 34f;
    [Range(0f, 55f)] public float maxSwayOffsetY = 24f;
    [Range(0f, 25f)] public float strafeSwayX = 7f;
    [Range(4f, 30f)] public float swaySpringFrequency = 16f;
    [Range(0.30f, 1.35f)] public float swaySpringDamping = 0.68f;

    [Header("Reload Tepkisi")]
    [Range(0f, 30f)] public float reloadGapBonus = 11f;
    [Range(0.10f, 1f)] public float reloadLineAlpha = 0.35f;
    [Range(0f, 540f)] public float reloadRotateSpeed = 240f;

    public CrosshairWeaponProfile Clone()
    {
        return new CrosshairWeaponProfile
        {
            weaponName = weaponName,
            lineLength = lineLength,
            lineThickness = lineThickness,
            baseGap = baseGap,
            showCenterDot = showCenterDot,
            centerDotSize = centerDotSize,
            fireBloomKick = fireBloomKick,
            maxFireBloom = maxFireBloom,
            bloomExpandSpeed = bloomExpandSpeed,
            bloomRecoverySpeed = bloomRecoverySpeed,
            walkBloom = walkBloom,
            sprintBloom = sprintBloom,
            airBloom = airBloom,
            slideBloom = slideBloom,
            sprintBobAmplitude = sprintBobAmplitude,
            sprintAlpha = sprintAlpha,
            lookSwayX = lookSwayX,
            lookSwayY = lookSwayY,
            maxSwayOffsetX = maxSwayOffsetX,
            maxSwayOffsetY = maxSwayOffsetY,
            strafeSwayX = strafeSwayX,
            swaySpringFrequency = swaySpringFrequency,
            swaySpringDamping = swaySpringDamping,
            reloadGapBonus = reloadGapBonus,
            reloadLineAlpha = reloadLineAlpha,
            reloadRotateSpeed = reloadRotateSpeed
        };
    }

    public bool IsUninitializedZero()
    {
        return lineLength <= 0.01f && lineThickness <= 0.01f && swaySpringFrequency <= 0.01f;
    }

    public static CrosshairWeaponProfile CreateCoDModernPistol()
    {
        return new CrosshairWeaponProfile
        {
            weaponName = "Tabanca",
            lineLength = 9f,
            lineThickness = 2.0f,
            baseGap = 7f,
            showCenterDot = true,
            centerDotSize = 2.5f,
            fireBloomKick = 6.5f,
            maxFireBloom = 28f,
            bloomExpandSpeed = 38f,
            bloomRecoverySpeed = 36f,
            walkBloom = 3.5f,
            sprintBloom = 12f,
            airBloom = 15f,
            slideBloom = 8f,
            sprintBobAmplitude = 3.2f,
            sprintAlpha = 0.72f,
            lookSwayX = 16f,
            lookSwayY = 12f,
            maxSwayOffsetX = 34f,
            maxSwayOffsetY = 24f,
            strafeSwayX = 7f,
            swaySpringFrequency = 16f,
            swaySpringDamping = 0.68f,
            reloadGapBonus = 11f,
            reloadLineAlpha = 0.35f,
            reloadRotateSpeed = 240f
        };
    }

    public static CrosshairWeaponProfile CreateCoDModernShotgun()
    {
        return new CrosshairWeaponProfile
        {
            weaponName = "Pompali",
            lineLength = 12f,
            lineThickness = 2.2f,
            baseGap = 18f,
            showCenterDot = true,
            centerDotSize = 3.0f,
            fireBloomKick = 12f,
            maxFireBloom = 42f,
            bloomExpandSpeed = 32f,
            bloomRecoverySpeed = 24f,
            walkBloom = 5f,
            sprintBloom = 15f,
            airBloom = 18f,
            slideBloom = 9f,
            sprintBobAmplitude = 4.2f,
            sprintAlpha = 0.65f,
            lookSwayX = 12f,
            lookSwayY = 9f,
            maxSwayOffsetX = 28f,
            maxSwayOffsetY = 20f,
            strafeSwayX = 5.5f,
            swaySpringFrequency = 12f,
            swaySpringDamping = 0.72f,
            reloadGapBonus = 14f,
            reloadLineAlpha = 0.35f,
            reloadRotateSpeed = 200f
        };
    }

    public static CrosshairWeaponProfile CreateCoDModernRifle()
    {
        return new CrosshairWeaponProfile
        {
            weaponName = "Tufek (AK-74)",
            lineLength = 10f,
            lineThickness = 2.0f,
            baseGap = 9.5f,
            showCenterDot = true,
            centerDotSize = 2.5f,
            fireBloomKick = 4.8f,
            maxFireBloom = 34f,
            bloomExpandSpeed = 40f,
            bloomRecoverySpeed = 32f,
            walkBloom = 4.5f,
            sprintBloom = 14f,
            airBloom = 17f,
            slideBloom = 8.5f,
            sprintBobAmplitude = 3.8f,
            sprintAlpha = 0.68f,
            lookSwayX = 13.5f,
            lookSwayY = 10f,
            maxSwayOffsetX = 30f,
            maxSwayOffsetY = 22f,
            strafeSwayX = 6.5f,
            swaySpringFrequency = 14f,
            swaySpringDamping = 0.70f,
            reloadGapBonus = 12f,
            reloadLineAlpha = 0.35f,
            reloadRotateSpeed = 220f
        };
    }

    public static CrosshairWeaponProfile CreateCoDModernForGun(int gunId)
    {
        if (gunId == 2) return CreateCoDModernShotgun();
        if (gunId == 3) return CreateCoDModernRifle();
        return CreateCoDModernPistol();
    }

    public static CrosshairWeaponProfile CreateTightCompetitiveForGun(int gunId)
    {
        CrosshairWeaponProfile p = CreateCoDModernForGun(gunId);
        p.lineLength = Mathf.Clamp(p.lineLength * 0.80f, 3f, 28f);
        p.baseGap = Mathf.Clamp(p.baseGap * 0.72f, 2f, 36f);
        p.fireBloomKick = Mathf.Clamp(p.fireBloomKick * 0.75f, 0.5f, 20f);
        p.maxFireBloom = Mathf.Clamp(p.maxFireBloom * 0.75f, 5f, 70f);
        p.bloomRecoverySpeed = Mathf.Clamp(p.bloomRecoverySpeed * 1.35f, 5f, 80f);
        p.lookSwayX = Mathf.Clamp(p.lookSwayX * 0.55f, 0f, 40f);
        p.lookSwayY = Mathf.Clamp(p.lookSwayY * 0.55f, 0f, 35f);
        p.maxSwayOffsetX = Mathf.Clamp(p.maxSwayOffsetX * 0.60f, 0f, 75f);
        p.maxSwayOffsetY = Mathf.Clamp(p.maxSwayOffsetY * 0.60f, 0f, 55f);
        p.strafeSwayX = Mathf.Clamp(p.strafeSwayX * 0.55f, 0f, 25f);
        p.swaySpringFrequency = Mathf.Clamp(p.swaySpringFrequency * 1.25f, 4f, 30f);
        p.sprintBobAmplitude = Mathf.Clamp(p.sprintBobAmplitude * 0.55f, 0f, 12f);
        return p;
    }

    public static CrosshairWeaponProfile CreateLooseBodycamForGun(int gunId)
    {
        CrosshairWeaponProfile p = CreateCoDModernForGun(gunId);
        p.lookSwayX = Mathf.Clamp(p.lookSwayX * 1.50f, 0f, 40f);
        p.lookSwayY = Mathf.Clamp(p.lookSwayY * 1.50f, 0f, 35f);
        p.maxSwayOffsetX = Mathf.Clamp(p.maxSwayOffsetX * 1.55f, 0f, 75f);
        p.maxSwayOffsetY = Mathf.Clamp(p.maxSwayOffsetY * 1.55f, 0f, 55f);
        p.strafeSwayX = Mathf.Clamp(p.strafeSwayX * 1.45f, 0f, 25f);
        p.swaySpringFrequency = Mathf.Clamp(p.swaySpringFrequency * 0.75f, 4f, 30f);
        p.swaySpringDamping = Mathf.Clamp(p.swaySpringDamping * 0.85f, 0.30f, 1.35f);
        p.sprintBobAmplitude = Mathf.Clamp(p.sprintBobAmplitude * 1.45f, 0f, 12f);
        return p;
    }
}

/// <summary>
/// Call of Duty Tarzi Dinamik & Oynak Crosshair Sistemi.
/// Ortada nokta + 4 kollu '+' cizgileri, ates acilmasi, kosu/hareket salinimi,
/// 2. derece yay fizikli kamera sway'i (saga cevirince saga oynama) ve reload animasyonu saglar.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(60)]
public class DynamicCrosshairSystem : MonoBehaviour
{
    public const string PrefsKey = "DynamicCrosshair_ConfigV1";
    public const string EditorPendingSaveKey = "DynamicCrosshair_PendingEditorSave";
    private const float MaxSubStep = 0.008f;

    public static DynamicCrosshairSystem Instance { get; private set; }

    public Vector2 CurrentScreenCenter { get; private set; }

    [Header("=== GENEL CROSSHAIR AYARLARI ===")]
    public bool enableCrosshair = true;
    public bool enableSway = true;
    [Tooltip("Kapali = Kamera saga dondugunde crosshair de saga oynar (CoD hissi)")]
    public bool invertSwayDirection = false;
    public bool showOutline = false;
    [Tooltip("0: Donen + Genisleyen | 1: Nefes Alan + Solan | 2: Nokta + Mini Bar")]
    [Range(0, 2)] public int reloadReactionMode = 0;
    [Tooltip("0: Beyaz | 1: Neon Yesil | 2: Turkuaz | 3: Altin Sari | 4: Turuncu")]
    [Range(0, 4)] public int colorPresetIndex = 0;
    [Range(0.2f, 1.0f)] public float globalOpacity = 1.0f;
    public bool loadSavedSettingsOnStart = true;

    [Header("=== SILAH BAZLI CROSSHAIR PROFILLERI ===")]
    public CrosshairWeaponProfile tabancaProfili = CrosshairWeaponProfile.CreateCoDModernPistol();
    public CrosshairWeaponProfile pompaliProfili = CrosshairWeaponProfile.CreateCoDModernShotgun();
    public CrosshairWeaponProfile tufekProfili = CrosshairWeaponProfile.CreateCoDModernRifle();

    [Serializable]
    private class CrosshairSaveData
    {
        public int version = 1;
        public bool enableCrosshair = true;
        public bool enableSway = true;
        public bool invertSwayDirection = false;
        public bool showOutline = false;
        public int reloadReactionMode = 0;
        public int colorPresetIndex = 0;
        public float globalOpacity = 1.0f;
        public CrosshairWeaponProfile pistol;
        public CrosshairWeaponProfile shotgun;
        public CrosshairWeaponProfile rifle;
    }

    private Player1 _player;
    private Rigidbody _rb;
    private FPSCamera _fpsCamera;
    private KarakterKontroluDuzeltilmis _moveController;
    private PlayerSlideController _slideController;

    private float _prevCamPitch;
    private float _prevBodyYaw;
    private bool _hasPrevLookAngles;

    private Vector2 _smoothLookVel;
    private Vector2 _currentSway;
    private Vector2 _swayVel;
    private Vector2 _sprintBobOffset;
    private float _sprintBobTimer;
    private float _sprintBlend;

    private float _targetFireBloom;
    private float _currentFireBloom;
    private float _currentMoveBloom;

    private float _reloadBlend;
    private float _reloadAngle;
    private float _testReloadTimer;
    private string _startupBaselineJson = "";
    private OnGuiRelay _guiRelay;
    private float _nextRefRetryTime;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        EnsureProfilesInitialized();
        CurrentScreenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        if (loadSavedSettingsOnStart && PlayerPrefs.HasKey(PrefsKey))
        {
            ImportFromJson(PlayerPrefs.GetString(PrefsKey));
        }
        _startupBaselineJson = ExportToJson();
        _guiRelay = OnGuiRelay.Create(gameObject, DrawGuiInternal, false);
    }

    private void Start()
    {
        CacheReferences();
    }

    private void CacheReferences()
    {
        if (_player == null) _player = GetComponent<Player1>() ?? Player1.Instance ?? FindFirstObjectByType<Player1>();
        if (_rb == null) _rb = GetComponent<Rigidbody>() ?? GetComponentInParent<Rigidbody>();
        if (_fpsCamera == null) _fpsCamera = GetComponentInChildren<FPSCamera>(true) ?? FindFirstObjectByType<FPSCamera>();
        if (_moveController == null) _moveController = GetComponent<KarakterKontroluDuzeltilmis>() ?? GetComponentInParent<KarakterKontroluDuzeltilmis>() ?? FindFirstObjectByType<KarakterKontroluDuzeltilmis>();
        if (_slideController == null) _slideController = GetComponent<PlayerSlideController>() ?? PlayerSlideController.Instance ?? FindFirstObjectByType<PlayerSlideController>();
    }

    public void EnsureProfilesInitialized()
    {
        if (tabancaProfili == null || tabancaProfili.IsUninitializedZero())
            tabancaProfili = CrosshairWeaponProfile.CreateCoDModernPistol();
        if (pompaliProfili == null || pompaliProfili.IsUninitializedZero())
            pompaliProfili = CrosshairWeaponProfile.CreateCoDModernShotgun();
        if (tufekProfili == null || tufekProfili.IsUninitializedZero())
            tufekProfili = CrosshairWeaponProfile.CreateCoDModernRifle();
    }

    public CrosshairWeaponProfile GetProfile(int gunId)
    {
        EnsureProfilesInitialized();
        if (gunId == 2) return pompaliProfili;
        if (gunId == 3) return tufekProfili;
        return tabancaProfili;
    }

    public void SetProfile(int gunId, CrosshairWeaponProfile profile)
    {
        if (profile == null) return;
        EnsureProfilesInitialized();
        if (gunId == 2) pompaliProfili = profile;
        else if (gunId == 3) tufekProfili = profile;
        else tabancaProfili = profile;
    }

    public bool IsTopArmHiddenForGun(int gunId)
    {
        return (gunId == 1) && (_player == null || !_player.Dual_Weapon_Mode);
    }

    public float GetLiveSpreadRadiusPixels(int gunId)
    {
        CrosshairWeaponProfile p = GetProfile(gunId);
        float gap = (p != null ? p.baseGap : 8f) + _currentFireBloom + _currentMoveBloom;
        float radius = (gunId == 2 && p != null) ? (gap + p.lineLength * 0.35f) : gap;
        return Mathf.Max(2f, radius);
    }

    /// <summary>
    /// Canli crosshair alani icinde homojen dagilimli piksel sapmasi dondurur.
    /// Kamera ekran uzayi: +X sag, +Y yukari. 2 elli tabancada ust centik gizli oldugundan alt yarim daire kullanilir.
    /// </summary>
    public Vector2 SampleSpreadOffsetPixels(int gunId)
    {
        bool lowerHalfCircle = IsTopArmHiddenForGun(gunId);
        float radius = GetLiveSpreadRadiusPixels(gunId);
        float r = radius * Mathf.Sqrt(UnityEngine.Random.value);
        float angle = lowerHalfCircle
            ? UnityEngine.Random.Range(Mathf.PI, Mathf.PI * 2f)
            : UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        return new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
    }

    public void NotifyFire(int gunId)
    {
        CrosshairWeaponProfile p = GetProfile(gunId);
        if (p == null) return;
        _targetFireBloom = Mathf.Clamp(_targetFireBloom + p.fireBloomKick, 0f, p.maxFireBloom);
    }

    public void TriggerTestFire(int gunId)
    {
        NotifyFire(gunId);
    }

    public void TriggerTestReload(float duration = 1.6f)
    {
        _testReloadTimer = Mathf.Max(0.3f, duration);
    }

    public void TriggerTestSway(float impulseX = 32f)
    {
        if (!enableSway) return;
        _swayVel.x += impulseX * (invertSwayDirection ? -10f : 10f);
        _swayVel.y -= Mathf.Abs(impulseX) * 3.5f;
    }

    private void LateUpdate()
    {
        if ((_player == null || _fpsCamera == null) && Time.unscaledTime >= _nextRefRetryTime)
        {
            _nextRefRetryTime = Time.unscaledTime + 0.5f;
            CacheReferences();
        }

        if (_guiRelay != null)
        {
            _guiRelay.SetActive(!ShouldHideCrosshair());
        }

        if (_player != null && _player.IsDead)
        {
            ForceResetOnDeath();
            return;
        }

        if (Time.timeScale <= 0.0001f)
            return;

        float scaledDt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.033f);
        float unscaledDt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0001f, 0.033f);
        float dt = (Time.timeScale < 0.999f) ? Mathf.Lerp(scaledDt, unscaledDt, 0.65f) : scaledDt;
        float lookDt = (_fpsCamera != null) ? Mathf.Clamp(_fpsCamera.LastLookDeltaTime, 0.0001f, 0.033f) : dt;

        if (_testReloadTimer > 0f)
        {
            _testReloadTimer = Mathf.Max(0f, _testReloadTimer - unscaledDt);
        }

        int gunId = (_player != null) ? _player.Right_Gun_ID : 1;
        if (WeaponSwaySystem.Instance != null && WeaponSwaySystem.Instance.IsCrosshairTabActive)
        {
            gunId = WeaponSwaySystem.Instance.PreviewCrosshairGunId;
        }
        CrosshairWeaponProfile p = GetProfile(gunId);
        if (p == null) return;

        // 1. Ates Acilmasi & Toparlanma (Fire Bloom)
        _targetFireBloom = Mathf.MoveTowards(_targetFireBloom, 0f, p.bloomRecoverySpeed * dt);
        float bloomSpeed = _targetFireBloom > _currentFireBloom ? p.bloomExpandSpeed : p.bloomRecoverySpeed;
        _currentFireBloom = Mathf.Lerp(_currentFireBloom, _targetFireBloom, 1f - Mathf.Exp(-bloomSpeed * dt));

        // 2. Hareket, Kosu, Kayma & Tekme Acilmasi + Kosu Salinimi
        bool isGrounded = _slideController == null || _slideController.IsGrounded;
        bool isSliding = PlayerSlideController.IsSlidingActive;
        bool isKicking = PlayerKickController.IsKickingActive;

        float horizSpeed = _rb != null ? new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.z).magnitude : 0f;
        float walkSpeedRef = _moveController != null ? Mathf.Max(4f, _moveController.charspeed) : 10f;
        float moveNorm = Mathf.Clamp01(horizSpeed / walkSpeedRef);

        bool isSprinting = _moveController != null
            ? _moveController.IsSprinting
            : ((Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
               && (_player == null || _player.IsSprintAllowed)
               && horizSpeed > 2.5f);

        float targetMoveBloom = 0f;
        if (!isGrounded)
        {
            targetMoveBloom += p.airBloom;
        }
        if (isSliding)
        {
            targetMoveBloom += p.slideBloom;
        }
        else if (isSprinting)
        {
            targetMoveBloom += p.sprintBloom;
        }
        else
        {
            targetMoveBloom += p.walkBloom * moveNorm;
        }
        if (isKicking)
        {
            targetMoveBloom += p.walkBloom * 1.15f;
        }
        _currentMoveBloom = Mathf.Lerp(_currentMoveBloom, targetMoveBloom, 1f - Mathf.Exp(-12f * dt));

        bool sprintVisualActive = isSprinting && isGrounded && !isSliding && horizSpeed > 2.5f;
        _sprintBlend = Mathf.Lerp(_sprintBlend, sprintVisualActive ? 1f : 0f, 1f - Mathf.Exp(-10f * dt));
        if (_sprintBlend > 0.01f && p.sprintBobAmplitude > 0.01f)
        {
            _sprintBobTimer = (_sprintBobTimer + scaledDt * 12.5f) % (4f * Mathf.PI);
            float sx = Mathf.Sin(_sprintBobTimer * 0.5f) * p.sprintBobAmplitude * _sprintBlend;
            float sy = Mathf.Abs(Mathf.Cos(_sprintBobTimer * 0.5f)) * (p.sprintBobAmplitude * 0.65f) * _sprintBlend;
            _sprintBobOffset = new Vector2(sx, sy);
        }
        else
        {
            _sprintBobOffset = Vector2.Lerp(_sprintBobOffset, Vector2.zero, 1f - Mathf.Exp(-14f * dt));
        }

        // 3. Kamera Donus & Strafe Sway (2. Derece Yay)
        bool menuBlocking = Cursor.lockState != CursorLockMode.Locked
                            || DualWieldWheelUI.IsMenuOpen
                            || WeaponSwaySystem.IsMenuOpen
                            || WeaponVFXManager.IsMenuOpen
                            || RifleAnimationTweakUI.IsMenuOpen
                            || EnemyArenaSpawnerUI.IsMenuOpen
                            || AudioTweakUI.IsMenuOpen;

        Vector2 lookDelta = menuBlocking ? Vector2.zero : ReadLookDelta();
        Vector2 rawNormVel = (lookDelta / lookDt) / 140f;
        _smoothLookVel = Vector2.Lerp(_smoothLookVel, rawNormVel, 1f - Mathf.Exp(-26f * dt));

        Vector2 targetSway = Vector2.zero;
        if (enableSway)
        {
            float sign = invertSwayDirection ? -1f : 1f;
            float strafeInput = menuBlocking ? 0f : Input.GetAxisRaw("Horizontal");

            float swayX = SoftClamp(_smoothLookVel.x * p.lookSwayX * sign, p.maxSwayOffsetX) + (strafeInput * p.strafeSwayX * sign);
            float swayY = SoftClamp(-_smoothLookVel.y * p.lookSwayY * sign, p.maxSwayOffsetY);
            targetSway = new Vector2(swayX, swayY);
        }

        StepSpring2D(ref _currentSway, ref _swayVel, targetSway, p.swaySpringFrequency, p.swaySpringDamping, unscaledDt);

        // 4. Reload Durumu & Donus Acisi
        bool reloading = (_player != null && _player.IsReloading) || _testReloadTimer > 0f;
        _reloadBlend = Mathf.Lerp(_reloadBlend, reloading ? 1f : 0f, 1f - Mathf.Exp(-12f * unscaledDt));

        if (reloading && reloadReactionMode == 0 && p.reloadRotateSpeed > 0.01f)
        {
            _reloadAngle = (_reloadAngle + p.reloadRotateSpeed * unscaledDt) % 360f;
        }
        else
        {
            float nearest90 = Mathf.Round(_reloadAngle / 90f) * 90f;
            _reloadAngle = Mathf.Lerp(_reloadAngle, nearest90, 1f - Mathf.Exp(-16f * unscaledDt));
            if (_reloadBlend < 0.02f && Mathf.Abs(_reloadAngle - nearest90) < 0.1f)
            {
                _reloadAngle = 0f;
            }
        }

        CurrentScreenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) + _currentSway + _sprintBobOffset;
    }

    private Vector2 ReadLookDelta()
    {
        if (_fpsCamera != null)
        {
            return _fpsCamera.LastLookDelta;
        }

        Transform camTr = Camera.main != null ? Camera.main.transform : transform;
        float pitch = camTr.localEulerAngles.x;
        if (pitch > 180f) pitch -= 360f;
        float yaw = _player != null ? _player.transform.eulerAngles.y : camTr.eulerAngles.y;

        if (!_hasPrevLookAngles)
        {
            _prevCamPitch = pitch;
            _prevBodyYaw = yaw;
            _hasPrevLookAngles = true;
            return Vector2.zero;
        }

        float deltaYaw = Mathf.DeltaAngle(_prevBodyYaw, yaw);
        float deltaPitch = _prevCamPitch - pitch;
        _prevCamPitch = pitch;
        _prevBodyYaw = yaw;
        return new Vector2(deltaYaw, deltaPitch);
    }

    private static float SoftClamp(float val, float max)
    {
        if (max <= 0.0001f) return 0f;
        return max * (float)Math.Tanh(val / max);
    }

    private static void StepSpring2D(ref Vector2 value, ref Vector2 velocity, Vector2 target, float freq, float dampingRatio, float dt)
    {
        float omega = Mathf.Clamp(freq, 2f, 35f);
        float zeta = Mathf.Clamp(dampingRatio, 0.25f, 2.0f);

        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / MaxSubStep), 1, 6);
        float subDt = dt / steps;
        float k = omega * omega;
        float c = 2f * zeta * omega;

        for (int i = 0; i < steps; i++)
        {
            Vector2 accel = (target - value) * k - velocity * c;
            velocity += accel * subDt;
            value += velocity * subDt;
        }
    }

    private Color GetCrosshairBaseColor()
    {
        switch (colorPresetIndex)
        {
            case 1: return new Color(0.28f, 1.00f, 0.48f, 1f); // Neon Yesil
            case 2: return new Color(0.28f, 0.94f, 1.00f, 1f); // Turkuaz
            case 3: return new Color(1.00f, 0.85f, 0.24f, 1f); // Altin Sari
            case 4: return new Color(1.00f, 0.45f, 0.18f, 1f); // Turuncu
            default: return Color.white;
        }
    }

    private bool ShouldHideCrosshair()
    {
        if (!enableCrosshair) return true;
        if (_player != null && _player.IsDead) return true;

        if (PauseMenuUI.IsPaused
            || DualWieldWheelUI.IsMenuOpen
            || AudioTweakUI.IsMenuOpen
            || EnemyArenaSpawnerUI.IsMenuOpen
            || RifleAnimationTweakUI.IsMenuOpen
            || WeaponVFXManager.IsMenuOpen
            || ArmatureDepthTweakUI.IsMenuOpen)
        {
            return true;
        }

        if (WeaponSwaySystem.Instance != null && WeaponSwaySystem.Instance.IsOwnMenuOpen && !WeaponSwaySystem.Instance.IsCrosshairTabActive)
        {
            return true;
        }

        return false;
    }

    private void DrawGuiInternal()
    {
        if (Event.current.type != EventType.Repaint || ShouldHideCrosshair())
            return;

        int gunId = (_player != null) ? _player.Right_Gun_ID : 1;
        if (WeaponSwaySystem.Instance != null && WeaponSwaySystem.Instance.IsCrosshairTabActive)
        {
            gunId = WeaponSwaySystem.Instance.PreviewCrosshairGunId;
        }
        CrosshairWeaponProfile p = GetProfile(gunId);
        if (p == null) return;

        Vector2 center = CurrentScreenCenter;
        float cx = center.x;
        float cy = center.y;

        float sprintAlphaMult = Mathf.Lerp(1f, p.sprintAlpha, _sprintBlend);
        float reloadAlphaMult = 1f;
        float reloadGap = p.reloadGapBonus * _reloadBlend;

        if (_reloadBlend > 0.01f)
        {
            if (reloadReactionMode == 0)
            {
                reloadAlphaMult = Mathf.Lerp(1f, p.reloadLineAlpha, _reloadBlend);
            }
            else if (reloadReactionMode == 1)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8.5f);
                reloadGap = p.reloadGapBonus * (0.65f + 0.55f * pulse) * _reloadBlend;
                reloadAlphaMult = Mathf.Lerp(1f, Mathf.Lerp(p.reloadLineAlpha * 0.75f, 0.85f, pulse), _reloadBlend);
            }
            else // Mode 2: Nokta + Mini Bar
            {
                reloadAlphaMult = Mathf.Lerp(1f, 0.14f, _reloadBlend);
            }
        }

        float lineAlpha = Mathf.Clamp01(globalOpacity * sprintAlphaMult * reloadAlphaMult);
        float dotAlpha = Mathf.Clamp01(globalOpacity);
        float gap = p.baseGap + _currentFireBloom + _currentMoveBloom + reloadGap;
        float len = p.lineLength;
        float thick = p.lineThickness;

        Color baseCol = GetCrosshairBaseColor();
        Color lineCol = new Color(baseCol.r, baseCol.g, baseCol.b, lineAlpha);
        Color dotCol = new Color(baseCol.r, baseCol.g, baseCol.b, dotAlpha);

        bool isTwoHandPistol = IsTopArmHiddenForGun(gunId);

        Color prevColor = GUI.color;
        Matrix4x4 prevMatrix = GUI.matrix;

        // 1. '+' Kollari (Reload Mod 0'da doner, 2 elli tabancada ust kol gizli)
        if (Mathf.Abs(_reloadAngle) > 0.05f)
        {
            GUIUtility.RotateAroundPivot(_reloadAngle, new Vector2(cx, cy));
        }

        DrawCrossArms(cx, cy, gap, len, thick, lineCol, hideTopArm: isTwoHandPistol);

        GUI.matrix = prevMatrix;

        // 2. Reload Mod 2 Mini Bar (noktanin altinda Reload animasyonu)
        if (reloadReactionMode == 2 && _reloadBlend > 0.05f)
        {
            float barW = 36f;
            float barH = 3.5f;
            float barY = cy + 12f;
            float fillPhase = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);

            GUI.color = new Color(baseCol.r, baseCol.g, baseCol.b, globalOpacity * _reloadBlend);
            GUI.DrawTexture(new Rect(cx - barW * 0.5f, barY, barW * Mathf.Lerp(0.20f, 1f, fillPhase), barH), Texture2D.whiteTexture);
        }

        // 3. Merkez Nokta (Her zaman tam nisangah merkezinde & donmeden sabit)
        if (p.showCenterDot)
        {
            float d = p.centerDotSize;
            GUI.color = dotCol;
            GUI.DrawTexture(new Rect(cx - d * 0.5f, cy - d * 0.5f, d, d), Texture2D.whiteTexture);
        }

        GUI.color = prevColor;
        GUI.matrix = prevMatrix;
    }

    private static void DrawCrossArms(float cx, float cy, float gap, float len, float thick, Color col, bool hideTopArm)
    {
        GUI.color = col;

        // Ust kol (2 elli tabancada gizlenir)
        if (!hideTopArm)
        {
            GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy - gap - len, thick, len), Texture2D.whiteTexture);
        }
        // Alt kol
        GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy + gap, thick, len), Texture2D.whiteTexture);
        // Sol kol
        GUI.DrawTexture(new Rect(cx - gap - len, cy - thick * 0.5f, len, thick), Texture2D.whiteTexture);
        // Sag kol
        GUI.DrawTexture(new Rect(cx + gap, cy - thick * 0.5f, len, thick), Texture2D.whiteTexture);
    }

    public void ForceResetOnDeath()
    {
        _targetFireBloom = 0f;
        _currentFireBloom = 0f;
        _currentMoveBloom = 0f;
        _currentSway = Vector2.zero;
        _swayVel = Vector2.zero;
        _smoothLookVel = Vector2.zero;
        _hasPrevLookAngles = false;
        _sprintBobOffset = Vector2.zero;
        _sprintBobTimer = 0f;
        _sprintBlend = 0f;
        _reloadBlend = 0f;
        _reloadAngle = 0f;
        _testReloadTimer = 0f;
        CurrentScreenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
    }

    private void OnDisable()
    {
        if (Instance != null && Instance != this) return;
        ForceResetOnDeath();
    }

    private void OnDestroy()
    {
        if (Instance != null && Instance != this) return;
        ForceResetOnDeath();
        if (Instance == this) Instance = null;
    }

    // =========================================================================
    // KAYDETME VE YUKLEME (JSON + PLAY MODE -> EDITOR AKTARIMI)
    // =========================================================================

    public string ExportToJson()
    {
        EnsureProfilesInitialized();
        CrosshairSaveData data = new CrosshairSaveData
        {
            version = 1,
            enableCrosshair = enableCrosshair,
            enableSway = enableSway,
            invertSwayDirection = invertSwayDirection,
            showOutline = false,
            reloadReactionMode = Mathf.Clamp(reloadReactionMode, 0, 2),
            colorPresetIndex = Mathf.Clamp(colorPresetIndex, 0, 4),
            globalOpacity = Mathf.Clamp(globalOpacity, 0.2f, 1.0f),
            pistol = tabancaProfili.Clone(),
            shotgun = pompaliProfili.Clone(),
            rifle = tufekProfili.Clone()
        };
        return JsonUtility.ToJson(data);
    }

    public void ImportFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;

        CrosshairSaveData data = null;
        try
        {
            data = JsonUtility.FromJson<CrosshairSaveData>(json);
        }
        catch
        {
            return;
        }

        if (data == null || data.version < 1) return;

        enableCrosshair = data.enableCrosshair;
        enableSway = data.enableSway;
        invertSwayDirection = data.invertSwayDirection;
        showOutline = false;
        reloadReactionMode = Mathf.Clamp(data.reloadReactionMode, 0, 2);
        colorPresetIndex = Mathf.Clamp(data.colorPresetIndex, 0, 4);
        globalOpacity = data.globalOpacity > 0.01f ? Mathf.Clamp(data.globalOpacity, 0.2f, 1.0f) : 1.0f;

        tabancaProfili = SanitizeProfile(data.pistol, 1);
        pompaliProfili = SanitizeProfile(data.shotgun, 2);
        tufekProfili = SanitizeProfile(data.rifle, 3);
    }

    private static CrosshairWeaponProfile SanitizeProfile(CrosshairWeaponProfile incoming, int gunId)
    {
        if (incoming == null || incoming.IsUninitializedZero())
        {
            return CrosshairWeaponProfile.CreateCoDModernForGun(gunId);
        }

        CrosshairWeaponProfile fallback = CrosshairWeaponProfile.CreateCoDModernForGun(gunId);
        CrosshairWeaponProfile p = incoming.Clone();

        if (string.IsNullOrEmpty(p.weaponName)) p.weaponName = fallback.weaponName;
        p.lineLength = p.lineLength > 0.01f ? Mathf.Clamp(p.lineLength, 3f, 28f) : fallback.lineLength;
        p.lineThickness = p.lineThickness > 0.01f ? Mathf.Clamp(p.lineThickness, 1f, 5f) : fallback.lineThickness;
        p.baseGap = p.baseGap > 0.01f ? Mathf.Clamp(p.baseGap, 2f, 36f) : fallback.baseGap;
        p.centerDotSize = p.centerDotSize > 0.01f ? Mathf.Clamp(p.centerDotSize, 1.5f, 7f) : fallback.centerDotSize;

        p.fireBloomKick = p.fireBloomKick > 0.01f ? Mathf.Clamp(p.fireBloomKick, 0.5f, 20f) : fallback.fireBloomKick;
        p.maxFireBloom = p.maxFireBloom > 0.01f ? Mathf.Clamp(p.maxFireBloom, 5f, 70f) : fallback.maxFireBloom;
        p.bloomExpandSpeed = p.bloomExpandSpeed > 0.01f ? Mathf.Clamp(p.bloomExpandSpeed, 8f, 80f) : fallback.bloomExpandSpeed;
        p.bloomRecoverySpeed = p.bloomRecoverySpeed > 0.01f ? Mathf.Clamp(p.bloomRecoverySpeed, 5f, 80f) : fallback.bloomRecoverySpeed;

        p.walkBloom = Mathf.Clamp(p.walkBloom, 0f, 20f);
        p.sprintBloom = Mathf.Clamp(p.sprintBloom, 0f, 40f);
        p.airBloom = Mathf.Clamp(p.airBloom, 0f, 40f);
        p.slideBloom = Mathf.Clamp(p.slideBloom, 0f, 30f);
        p.sprintBobAmplitude = Mathf.Clamp(p.sprintBobAmplitude, 0f, 12f);
        p.sprintAlpha = p.sprintAlpha > 0.01f ? Mathf.Clamp(p.sprintAlpha, 0.15f, 1f) : fallback.sprintAlpha;

        p.lookSwayX = Mathf.Clamp(p.lookSwayX, 0f, 40f);
        p.lookSwayY = Mathf.Clamp(p.lookSwayY, 0f, 35f);
        p.maxSwayOffsetX = Mathf.Clamp(p.maxSwayOffsetX, 0f, 75f);
        p.maxSwayOffsetY = Mathf.Clamp(p.maxSwayOffsetY, 0f, 55f);
        p.strafeSwayX = Mathf.Clamp(p.strafeSwayX, 0f, 25f);
        p.swaySpringFrequency = p.swaySpringFrequency > 0.01f ? Mathf.Clamp(p.swaySpringFrequency, 4f, 30f) : fallback.swaySpringFrequency;
        p.swaySpringDamping = p.swaySpringDamping > 0.01f ? Mathf.Clamp(p.swaySpringDamping, 0.30f, 1.35f) : fallback.swaySpringDamping;

        p.reloadGapBonus = Mathf.Clamp(p.reloadGapBonus, 0f, 30f);
        p.reloadLineAlpha = p.reloadLineAlpha > 0.01f ? Mathf.Clamp(p.reloadLineAlpha, 0.10f, 1f) : fallback.reloadLineAlpha;
        p.reloadRotateSpeed = Mathf.Clamp(p.reloadRotateSpeed, 0f, 540f);
        return p;
    }

    public void SaveSettings()
    {
        string json = ExportToJson();
        _startupBaselineJson = json;
        PlayerPrefs.SetString(PrefsKey, json);
        PlayerPrefs.Save();

#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(EditorPendingSaveKey, json);
#endif
    }

    public void RevertToLastSaved()
    {
        string savedJson = PlayerPrefs.HasKey(PrefsKey) ? PlayerPrefs.GetString(PrefsKey, "") : "";
        if (string.IsNullOrEmpty(savedJson))
        {
            savedJson = _startupBaselineJson;
        }
        if (!string.IsNullOrEmpty(savedJson))
        {
            ImportFromJson(savedJson);
        }
    }

    public void ResetAllToCoDModern()
    {
        enableCrosshair = true;
        enableSway = true;
        invertSwayDirection = false;
        showOutline = false;
        reloadReactionMode = 0;
        colorPresetIndex = 0;
        globalOpacity = 1.0f;
        tabancaProfili = CrosshairWeaponProfile.CreateCoDModernPistol();
        pompaliProfili = CrosshairWeaponProfile.CreateCoDModernShotgun();
        tufekProfili = CrosshairWeaponProfile.CreateCoDModernRifle();
        SaveSettings();
    }
}
