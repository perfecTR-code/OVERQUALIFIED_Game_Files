using System;
using UnityEngine;

[Serializable]
public class WeaponWallProfile
{
    public string weaponName = "Tabanca";

    [Tooltip("Duvar algilamaya ve silahi kaldirmaya baslama mesafesi (metre)")]
    [Range(0.65f, 3.00f)]
    public float startDistance = 1.05f;

    [Tooltip("Silahin tam yukari kalkmis (%100) pozisyona ulastigi duvar mesafesi (metre)")]
    [Range(0.40f, 2.60f)]
    public float fullRaiseDistance = 0.58f;

    [Tooltip("Namlu tarama kuresi yaricapi (metre)")]
    [Range(0.05f, 0.35f)]
    public float probeRadius = 0.11f;

    [Tooltip("Silahin yukari dogru kalkma acisi (derece)")]
    [Range(15f, 85f)]
    public float raisePitchAngle = 52f;

    [Tooltip("Duvara yaklasip silah kalkarken Armature'un kameraya dogru geri cekilme mesafesi (metre)")]
    [Range(0f, 0.70f)]
    public float pullbackDistance = 0.08f;

    [Tooltip("Duvar pozunda silah kalkarken Armature'un asagi inme miktari (metre; 0 = sabit, pozitif = asagi indirir)")]
    [Range(0f, 0.80f)]
    public float armatureDropY = 0f;

    public WeaponWallProfile Clone()
    {
        return new WeaponWallProfile
        {
            weaponName = weaponName,
            startDistance = startDistance,
            fullRaiseDistance = fullRaiseDistance,
            probeRadius = probeRadius,
            raisePitchAngle = raisePitchAngle,
            pullbackDistance = pullbackDistance,
            armatureDropY = armatureDropY
        };
    }

    public bool IsUninitializedZero()
    {
        return startDistance <= 0.01f && fullRaiseDistance <= 0.01f && raisePitchAngle <= 0.01f;
    }

    public static WeaponWallProfile CreateDefaultPistol()
    {
        return new WeaponWallProfile
        {
            weaponName = "Tabanca",
            startDistance = 1.05f,
            fullRaiseDistance = 0.58f,
            probeRadius = 0.11f,
            raisePitchAngle = 52f,
            pullbackDistance = 0.08f,
            armatureDropY = 0f
        };
    }

    public static WeaponWallProfile CreateDefaultShotgun()
    {
        return new WeaponWallProfile
        {
            weaponName = "Pompali",
            startDistance = 1.75f,
            fullRaiseDistance = 1.02f,
            probeRadius = 0.14f,
            raisePitchAngle = 58f,
            pullbackDistance = 0.22f,
            armatureDropY = 0.22f
        };
    }

    public static WeaponWallProfile CreateDefaultRifle()
    {
        return new WeaponWallProfile
        {
            weaponName = "Tufek (AK-74)",
            startDistance = 1.65f,
            fullRaiseDistance = 0.96f,
            probeRadius = 0.13f,
            raisePitchAngle = 58f,
            pullbackDistance = 0.11f,
            armatureDropY = 0f
        };
    }

    public static WeaponWallProfile CreateDefaultForGun(int gunId)
    {
        if (gunId == 2) return CreateDefaultShotgun();
        if (gunId == 3) return CreateDefaultRifle();
        return CreateDefaultPistol();
    }
}

/// <summary>
/// Call of Duty tarzi Silah Duvar Kacinmasi (Weapon Wall Avoidance).
/// Kameradan ileri uzanan namlu taramasiyla silaha gore ayarlanan mesafede silahi yukari kaldirip geri ceker.
/// Varsayilan olarak silah kalkikken ates etme, reload ve diger eylemlere izin verir.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(45)]
public class WeaponWallAvoidance : MonoBehaviour
{
    public static WeaponWallAvoidance Instance { get; private set; }
    public static bool IsWeaponBlockedStatic => Instance != null && Instance.IsWeaponBlocked;
    public static bool ShouldShootFromMuzzleStatic => Instance != null && Instance.ShouldShootFromMuzzle;

    [Header("=== GENEL KONTROL ===")]
    [Tooltip("Duvara yaklasinca silahi yukari kaldirma sistemini ac/kapat")]
    public bool enableWallAvoidance = true;

    [Tooltip("Kapali = Silah kaldirilmisken ates/reload yapilabilir | Acik = Cok yakinken ates engellenir")]
    public bool blockFireWhenNearWall = false;

    [Tooltip("Acik = Silah engele yaklasip yukari kalktiginda mermi silah ucundaki MuzzlePoint'ten namlu yonune ateslenir")]
    public bool shootFromMuzzleWhenRaised = true;

    [Tooltip("Merminin kameradan degil MuzzlePoint'ten cikmaya baslayacagi minimum duvar kalkma orani (0..1)")]
    [Range(0.05f, 0.90f)]
    public float muzzleFireThreshold = 0.15f;

    public bool ShouldShootFromMuzzle => enableWallAvoidance && shootFromMuzzleWhenRaised && ObstructionFactor >= muzzleFireThreshold;

    [Tooltip("Ekranda anlik duvar mesafesi ve kalkma yuzdesi HUD'unu goster")]
    public bool showLiveDistanceHud = false;

    [Tooltip("Engel olarak algilanacak fizik katmanlari")]
    public LayerMask obstacleMask = Physics.DefaultRaycastLayers;

    [Header("=== SILAH BAZLI MESAFE PROFILLERI ===")]
    public WeaponWallProfile tabancaDuvarProfili = WeaponWallProfile.CreateDefaultPistol();
    public WeaponWallProfile pompaliDuvarProfili = WeaponWallProfile.CreateDefaultShotgun();
    public WeaponWallProfile tufekDuvarProfili = WeaponWallProfile.CreateDefaultRifle();

    [Header("=== ORTAK POZ, HIZ VE ESİK AYARLARI ===")]
    [Tooltip("Silahin yatay bukulme acisi (derece)")]
    [Range(-35f, 35f)]
    public float raiseYawAngle = -8f;

    [Tooltip("Silahin yana yatis acisi (derece)")]
    [Range(-35f, 35f)]
    public float raiseRollAngle = 14f;

    [Tooltip("Yukari bukulme sirasinda dikey konum telafisi (metre)")]
    [Range(-0.15f, 0.15f)]
    public float verticalOffset = -0.055f;

    [Tooltip("Yukari bukulme sirasinda yatay konum telafisi (metre)")]
    [Range(-0.15f, 0.15f)]
    public float horizontalOffset = -0.035f;

    [Tooltip("Duvara yaklasinca silahi yukari kaldirma hizi")]
    [Range(4f, 35f)]
    public float raiseSpeed = 16f;

    [Tooltip("Duvardan uzaklasinca silahi normal nisana indirme hizi")]
    [Range(4f, 35f)]
    public float lowerSpeed = 11f;

    [Tooltip("Ates engelleme aciksa, atesin kesilecegi minimum kaldirma orani (0..1)")]
    [Range(0.15f, 0.95f)]
    public float blockFireThreshold = 0.45f;

    public float ObstructionFactor { get; private set; }
    public bool IsWeaponBlocked { get; private set; }
    public Vector3 CurrentPosOffset { get; private set; }
    public Vector3 CurrentRotOffset { get; private set; }
    public bool ForcePreviewWallRaise { get; set; }

    public float LastDetectedDistance { get; private set; } = float.PositiveInfinity;
    public bool HasWallInRange { get; private set; }
    public float ActiveStartDistance { get; private set; } = 1.65f;
    public float ActiveFullRaiseDistance { get; private set; } = 0.96f;
    public float ActiveProbeDistance { get; private set; } = 3.5f;

    private Player1 _player;
    private Transform _cachedCamTransform;
    private OnGuiRelay _guiRelay;
    private readonly RaycastHit[] _castBuffer = new RaycastHit[16];
    private readonly RaycastHit[] _rayBuffer = new RaycastHit[16];
    private readonly Collider[] _overlapBuffer = new Collider[16];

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

        EnsureProfilesInitialized();
        _player = GetComponent<Player1>();
    }

    public void EnsureProfilesInitialized()
    {
        if (tabancaDuvarProfili == null || tabancaDuvarProfili.IsUninitializedZero())
            tabancaDuvarProfili = WeaponWallProfile.CreateDefaultPistol();
        if (pompaliDuvarProfili == null || pompaliDuvarProfili.IsUninitializedZero())
            pompaliDuvarProfili = WeaponWallProfile.CreateDefaultShotgun();
        if (tufekDuvarProfili == null || tufekDuvarProfili.IsUninitializedZero())
            tufekDuvarProfili = WeaponWallProfile.CreateDefaultRifle();
    }

    public WeaponWallProfile GetProfile(int gunId)
    {
        EnsureProfilesInitialized();
        if (gunId == 2) return pompaliDuvarProfili;
        if (gunId == 3) return tufekDuvarProfili;
        return tabancaDuvarProfili;
    }

    public void SetProfile(int gunId, WeaponWallProfile profile)
    {
        if (profile == null) return;
        EnsureProfilesInitialized();
        if (gunId == 2) pompaliDuvarProfili = profile;
        else if (gunId == 3) tufekDuvarProfili = profile;
        else tabancaDuvarProfili = profile;
    }

    public void ResetProfilesToDefault()
    {
        tabancaDuvarProfili = WeaponWallProfile.CreateDefaultPistol();
        pompaliDuvarProfili = WeaponWallProfile.CreateDefaultShotgun();
        tufekDuvarProfili = WeaponWallProfile.CreateDefaultRifle();
    }

    public int GetActiveWeaponId()
    {
        EnsureProfilesInitialized();
        if (_player == null)
            return 3;

        int rightId = Mathf.Clamp(_player.Right_Gun_ID, 1, 3);
        if (_player.Dual_Weapon_Mode)
        {
            int leftId = Mathf.Clamp(_player.Left_Gun_ID, 1, 3);
            WeaponWallProfile rightP = GetProfile(rightId);
            WeaponWallProfile leftP = GetProfile(leftId);
            if (leftP != null && (rightP == null || leftP.startDistance > rightP.startDistance))
                return leftId;
        }
        return rightId;
    }

    private WeaponWallProfile GetActiveProfile()
    {
        return GetProfile(GetActiveWeaponId()) ?? tufekDuvarProfili;
    }

    private void LateUpdate()
    {
        if (_guiRelay == null) _guiRelay = OnGuiRelay.Create(gameObject, DrawGuiInternal, false);
        _guiRelay.SetActive(showLiveDistanceHud && (_player == null || !_player.IsDead));

        if (_player == null) _player = Player1.Instance ?? GetComponent<Player1>();
        if (_player != null && _player.IsDead)
        {
            ForceStopOnDeath();
            return;
        }

        if (Time.timeScale <= 0.0001f)
            return;

        WeaponWallProfile activeProfile = GetActiveProfile();
        float targetFactor = EvaluateTargetObstruction(activeProfile);
        float scaledDt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.033f);
        float unscaledDt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0001f, 0.033f);
        float dt = (Time.timeScale < 0.999f)
            ? Mathf.Lerp(scaledDt, unscaledDt, 0.65f)
            : scaledDt;

        float blendSpeed = targetFactor > ObstructionFactor ? raiseSpeed : lowerSpeed;
        ObstructionFactor = Mathf.Lerp(ObstructionFactor, targetFactor, 1f - Mathf.Exp(-blendSpeed * dt));

        if (ObstructionFactor < 0.001f && targetFactor <= 0f)
        {
            ObstructionFactor = 0f;
        }

        float poseT = Mathf.SmoothStep(0f, 1f, ObstructionFactor);
        float dualSymmetry = (_player != null && _player.Dual_Weapon_Mode) ? 0f : 1f;
        float pitch = activeProfile != null ? activeProfile.raisePitchAngle : 56f;
        float pullback = activeProfile != null ? activeProfile.pullbackDistance : 0.10f;
        float dropY = activeProfile != null ? activeProfile.armatureDropY : 0f;

        CurrentPosOffset = new Vector3(horizontalOffset * dualSymmetry, verticalOffset - dropY, -pullback) * poseT;
        CurrentRotOffset = new Vector3(-pitch, raiseYawAngle * dualSymmetry, raiseRollAngle * dualSymmetry) * poseT;

        if (!enableWallAvoidance || !blockFireWhenNearWall)
        {
            IsWeaponBlocked = false;
        }
        else if (!IsWeaponBlocked && ObstructionFactor >= blockFireThreshold)
        {
            IsWeaponBlocked = true;
        }
        else if (IsWeaponBlocked && ObstructionFactor <= Mathf.Max(0.05f, blockFireThreshold - 0.08f))
        {
            IsWeaponBlocked = false;
        }
    }

    private float EvaluateTargetObstruction(WeaponWallProfile activeProfile)
    {
        float startDist = Mathf.Clamp(activeProfile.startDistance, 0.65f, 3.00f);
        float fullDist = Mathf.Clamp(activeProfile.fullRaiseDistance, 0.40f, startDist - 0.08f);
        float radius = Mathf.Clamp(activeProfile.probeRadius, 0.05f, 0.35f);

        ActiveStartDistance = startDist;
        ActiveFullRaiseDistance = fullDist;

        bool needDiagnosticRange = showLiveDistanceHud || ArmatureDepthTweakUI.IsMenuOpen;
        float probeDist = needDiagnosticRange ? Mathf.Max(startDist + 1.5f, 3.5f) : startDist;
        ActiveProbeDistance = probeDist;

        if (!enableWallAvoidance && !needDiagnosticRange)
        {
            HasWallInRange = false;
            LastDetectedDistance = float.PositiveInfinity;
            return 0f;
        }

        Transform camTf = ResolveCameraTransform();
        Vector3 origin = camTf.position;
        Vector3 dir = camTf.forward;

        float closestDist = float.MaxValue;
        bool hasHit = false;

        // 1. Ön çakışma kontrolü (dar kapı/köşelerde SphereCast distance==0 kör noktasını kapatır, kamera arkasını yoksayar)
        Vector3 overlapCenter = origin + dir * (radius * 0.65f);
        int overlapCount = Physics.OverlapSphereNonAlloc(
            overlapCenter,
            radius,
            _overlapBuffer,
            obstacleMask,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < overlapCount; i++)
        {
            Collider col = _overlapBuffer[i];
            if (IsIgnoredCollider(col, camTf)) continue;
            // Non-convex MeshCollider AABB icinde yanlis 0.00m temas uretmemesi icin yalnizca kesin ClosestPoint destekli collider'larda Overlap al
            if (!(col is BoxCollider || col is SphereCollider || col is CapsuleCollider || (col is MeshCollider mc && mc.convex)))
                continue;

            Vector3 closest = col.ClosestPoint(origin);
            Vector3 toPt = closest - origin;
            float forwardProj = Vector3.Dot(toPt, dir);
            if (forwardProj < -0.02f) continue;

            Vector3 approxNormal = toPt.sqrMagnitude > 0.0001f ? -toPt.normalized : -dir;
            if (IsLowFloorSurface(approxNormal, closest, origin)) continue;

            float surfaceDist = Mathf.Max(0f, forwardProj);
            if (surfaceDist < closestDist)
            {
                closestDist = surfaceDist;
                hasHit = true;
            }
        }

        // 2. İleri SphereCast taraması
        int castHits = Physics.SphereCastNonAlloc(
            origin,
            radius,
            dir,
            _castBuffer,
            probeDist,
            obstacleMask,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < castHits; i++)
        {
            RaycastHit hit = _castBuffer[i];
            if (hit.distance <= 0.0001f) continue;
            if (IsIgnoredCollider(hit.collider, camTf)) continue;
            if (IsLowFloorSurface(hit.normal, hit.point, origin)) continue;

            float surfaceDist = Mathf.Max(0f, Vector3.Dot(hit.point - origin, dir));
            if (surfaceDist < closestDist)
            {
                closestDist = surfaceDist;
                hasHit = true;
            }
        }

        // 3. Merkez çizgi Raycast
        int rayHits = Physics.RaycastNonAlloc(
            origin,
            dir,
            _rayBuffer,
            probeDist,
            obstacleMask,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < rayHits; i++)
        {
            RaycastHit hit = _rayBuffer[i];
            if (IsIgnoredCollider(hit.collider, camTf)) continue;
            if (IsLowFloorSurface(hit.normal, hit.point, origin)) continue;

            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                hasHit = true;
            }
        }

        HasWallInRange = hasHit;
        LastDetectedDistance = hasHit ? closestDist : float.PositiveInfinity;

        if (!enableWallAvoidance)
            return 0f;

        if (ForcePreviewWallRaise)
            return 1f;

        if (!hasHit || closestDist >= startDist)
            return 0f;

        return 1f - Mathf.InverseLerp(fullDist, startDist, closestDist);
    }

    private Transform ResolveCameraTransform()
    {
        if (_cachedCamTransform != null && _cachedCamTransform.gameObject.activeInHierarchy)
            return _cachedCamTransform;
        Camera cam = Camera.main;
        if (cam != null)
        {
            _cachedCamTransform = cam.transform;
            return _cachedCamTransform;
        }
        if (CameraShake.Instance != null)
        {
            _cachedCamTransform = CameraShake.Instance.transform;
            return _cachedCamTransform;
        }
        return transform;
    }

    private static bool IsLowFloorSurface(Vector3 normal, Vector3 hitPoint, Vector3 camOrigin)
    {
        return normal.y > 0.68f && hitPoint.y < camOrigin.y - 0.30f;
    }

    private bool IsIgnoredCollider(Collider col, Transform camTf)
    {
        if (col == null || !col.enabled) return true;
        if (col.transform == transform || col.transform.IsChildOf(transform)) return true;
        if (camTf != null && (col.transform == camTf || col.transform.IsChildOf(camTf))) return true;
        if (col.CompareTag("Enemy")) return true;
        if (col.GetComponentInParent<EnemyHealth>() != null) return true;
        return false;
    }

    public void ForceStopOnDeath()
    {
        ForcePreviewWallRaise = false;
        ObstructionFactor = 0f;
        IsWeaponBlocked = false;
        HasWallInRange = false;
        LastDetectedDistance = float.PositiveInfinity;
        CurrentPosOffset = Vector3.zero;
        CurrentRotOffset = Vector3.zero;
    }

    private void OnDisable()
    {
        if (Instance != null && Instance != this) return;
        ForceStopOnDeath();
    }

    private void OnDestroy()
    {
        if (Instance != null && Instance != this) return;
        ForceStopOnDeath();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void DrawGuiInternal()
    {
        if (!showLiveDistanceHud || Event.current.type != EventType.Repaint)
            return;

        if (_player != null && _player.IsDead)
            return;

        Color prevColor = GUI.color;
        Color prevBg = GUI.backgroundColor;

        float w = 265f;
        float h = 68f;
        float x = Screen.width - w - 16f;
        float y = 16f;

        GUI.color = new Color(0.06f, 0.08f, 0.12f, 0.78f);
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);

        WeaponWallProfile p = GetActiveProfile();
        string weaponLabel = p != null ? p.weaponName : "Silah";
        string distText = HasWallInRange ? $"{LastDetectedDistance:F2} m" : $"Acik (>{ActiveProbeDistance:F1}m)";
        int pct = Mathf.RoundToInt(ObstructionFactor * 100f);

        GUI.color = ObstructionFactor > 0.02f ? new Color(1f, 0.80f, 0.30f, 1f) : new Color(0.75f, 0.92f, 1f, 1f);
        GUI.Label(new Rect(x + 8f, y + 4f, w - 16f, 20f), $"{weaponLabel} | Duvar: {distText} ({pct}%)");

        GUI.color = new Color(0.85f, 0.88f, 0.94f, 0.95f);
        GUI.Label(new Rect(x + 8f, y + 23f, w - 16f, 18f), $"Basla: {ActiveStartDistance:F2}m | Tam: {ActiveFullRaiseDistance:F2}m");

        Rect barBg = new Rect(x + 8f, y + 45f, w - 16f, 14f);
        GUI.color = new Color(0.18f, 0.22f, 0.28f, 0.95f);
        GUI.DrawTexture(barBg, Texture2D.whiteTexture);

        GUI.color = IsWeaponBlocked
            ? new Color(1f, 0.35f, 0.25f, 1f)
            : (ObstructionFactor > 0.02f ? new Color(0.98f, 0.72f, 0.22f, 1f) : new Color(0.32f, 0.85f, 0.55f, 1f));
        GUI.DrawTexture(new Rect(barBg.x, barBg.y, barBg.width * Mathf.Clamp01(ObstructionFactor), barBg.height), Texture2D.whiteTexture);

        GUI.color = prevColor;
        GUI.backgroundColor = prevBg;
    }

    private void OnDrawGizmosSelected()
    {
        EnsureProfilesInitialized();
        WeaponWallProfile p = GetActiveProfile();
        if (p == null) return;

        Transform camTf = ResolveCameraTransform();
        Vector3 origin = camTf.position;
        Vector3 dir = camTf.forward;

        Color prevGizmoColor = Gizmos.color;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin, origin + dir * p.startDistance);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(origin + dir * p.startDistance, p.probeRadius);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(origin + dir * p.fullRaiseDistance, p.probeRadius);
        Gizmos.color = prevGizmoColor;
    }
}
