using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Animasyona hazır, hızlı tempolu FPS Tekme (Kick) prototip kontrolcüsü.
/// Özel Blender animasyonu olmadan prototip bacak görseli, kamera darbesi, silah eğilmesi,
/// prosedürel/özel sesler, düşman geri itme + duvara çarpma hasarı, dinamik fizik objesi
/// fırlatma (KickedPropHazard), kapı kırma ve havada duvar sekmesi sağlar.
/// </summary>
[DisallowMultipleComponent]
public class PlayerKickController : MonoBehaviour
{
    public const int KickWeaponId = 99;
    public const int KickHazardWeaponId = 98;

    public static PlayerKickController Instance { get; private set; }
    public static bool IsKickingActive => Instance != null && Instance.IsKicking;

    public enum KickState
    {
        Idle,
        Windup,
        Strike,
        Recovery
    }

    [Header("=== KONTROL VE ZAMANLAMA ===")]
    [Tooltip("Tekme mekaniğini aktif et")]
    public bool enableKick = true;

    [Tooltip("Ana tekme tuşu")]
    public KeyCode primaryKickKey = KeyCode.F;

    [Tooltip("Alternatif tekme tuşu")]
    public KeyCode secondaryKickKey = KeyCode.V;

    [Tooltip("İki tekme arasındaki bekleme süresi (sn)")]
    [Range(0.25f, 1.5f)]
    public float kickCooldown = 0.55f;

    [Tooltip("Tekme öncesi hazırlık (Windup) süresi (sn)")]
    [Range(0.02f, 0.25f)]
    public float windupDuration = 0.055f;

    [Tooltip("Tekme vuruş (Strike) penceresi süresi (sn)")]
    [Range(0.04f, 0.25f)]
    public float strikeDuration = 0.085f;

    [Tooltip("Tekme sonrası toparlanma (Recovery) süresi (sn)")]
    [Range(0.10f, 0.60f)]
    public float recoveryDuration = 0.24f;

    [Header("=== ALGILAMA, HASAR VE FİZİK ===")]
    [Tooltip("Tekme erişim menzili (metre)")]
    [Range(1.5f, 4.5f)]
    public float kickRange = 2.85f;

    [Tooltip("Tekme küre tarama yarıçapı (metre)")]
    [Range(0.20f, 0.90f)]
    public float kickRadius = 0.48f;

    [Tooltip("Düşmana verilen temel tekme hasarı")]
    [Range(10f, 150f)]
    public float enemyDamage = 20f;

    [Tooltip("Düşmanı geri savurma hızı/kuvveti")]
    [Range(4f, 28f)]
    public float enemyKnockbackForce = 13.5f;

    [Tooltip("Düşmanın tekme sonrası sersemleme süresi (sn)")]
    [Range(0.25f, 2.5f)]
    public float enemyStaggerDuration = 0.95f;

    [Tooltip("Tekme sonrası düşmanın Ragdoll halinde yerde kalma süresi (sn)")]
    [Range(0.5f, 8.0f)]
    public float enemyRagdollDuration = 4.0f;

    [Tooltip("Dinamik fizik objelerine uygulanan fırlatma gücü")]
    [Range(5f, 55f)]
    public float propLaunchForce = 24f;

    [Tooltip("Fırlatılan objeye verilen yukarı kaldırma payı")]
    [Range(0f, 0.8f)]
    public float propUpwardLift = 0.28f;

    [Tooltip("Fırlatılan objenin başka düşmana çarpınca vereceği temel hasar")]
    [Range(10f, 120f)]
    public float propHazardDamage = 48f;

    [Tooltip("Havada sabit duvara tekme atıldığında geri sekme hızı")]
    [Range(0f, 16f)]
    public float wallRecoilSpeed = 7.5f;

    [Tooltip("Momentum bonusu için minimum yatay hız (m/s) — Kayma/Duvar Koşusu/Hava otomatik bonus verir")]
    public float momentumSpeedThreshold = 10f;

    [Tooltip("Momentum bonuslu tekme hasar çarpanı")]
    public float momentumDamageMultiplier = 1.35f;

    [Tooltip("Momentum bonuslu savurma çarpanı")]
    public float momentumKnockbackMultiplier = 1.25f;

    [Header("=== GÖRSEL VE KAMERA HİSSİ ===")]
    [Tooltip("Blender animasyonu eklenene kadar geçici FPS tekme botu görselini göster")]
    public bool showPrototypeLegVisual = true;

    [Tooltip("Tekme anında kamera darbesi ve yatış şiddeti")]
    [Range(0f, 2.5f)]
    public float cameraPunchStrength = 1.0f;

    [Tooltip("Tekme anında silahların aşağı dalma/eğilme miktarı")]
    [Range(0f, 2.0f)]
    public float weaponDipStrength = 1.0f;

    [Header("=== İLERİDE EKLENECEK ANİMASYON HOOK ===")]
    [Tooltip("İleride Blender ayak/bacak animasyonu eklendiğinde buraya Animator bağlanır")]
    public Animator kickAnimator;

    [Tooltip("kickAnimator üzerindeki tetikleyici (Trigger) parametre adı")]
    public string kickAnimatorTrigger = "Kick";

    [Header("=== SES AYARLARI ===")]
    [Tooltip("İsteğe bağlı özel tekme savurma (Whoosh) sesi; boşsa prosedürel ses çalar")]
    public AudioClip customWhooshClip;

    [Tooltip("İsteğe bağlı özel tekme darbe (Impact) sesi; boşsa prosedürel ses çalar")]
    public AudioClip customImpactClip;

    [Range(0f, 1f)]
    public float kickAudioVolume = 0.85f;

    public event Action OnKickStarted;
    public event Action<bool> OnKickImpact;
    public event Action OnKickEnded;

    public KickState CurrentState => _state;
    public bool IsKicking => _state != KickState.Idle;
    public float WeaponDipNormalized => _weaponDipNormalized;
    public AudioClip ProceduralWhooshClip => _proceduralWhooshClip;
    public AudioClip ProceduralImpactClip => _proceduralImpactClip;

    private Rigidbody _playerRb;
    private AudioSource _audioSource;
    private AudioClip _proceduralWhooshClip;
    private AudioClip _proceduralImpactClip;

    private Transform _prototypeLegRoot;
    private Transform _prototypeLegPivot;
    private Transform _legParentCam;

    private KickState _state = KickState.Idle;
    private float _stateElapsed = 0f;
    private float _nextKickAllowedTime = 0f;
    private bool _strikeResolvedThisKick = false;

    private float _weaponDipNormalized = 0f;
    private float _currentDamageScale = 1f;
    private float _currentMomentumScale = 1f;

    private Vector3 _camKickPos = Vector3.zero;
    private Vector3 _camKickRot = Vector3.zero;
    private float _camKickFov = 0f;

    private readonly RaycastHit[] _castBuffer = new RaycastHit[24];
    private readonly Collider[] _overlapBuffer = new Collider[24];
    private readonly RaycastHit[] _losBuffer = new RaycastHit[12];
    private readonly List<HitCandidate> _candidates = new List<HitCandidate>(24);
    private readonly HashSet<EnemyHealth> _hitEnemies = new HashSet<EnemyHealth>();
    private readonly HashSet<Rigidbody> _hitBodies = new HashSet<Rigidbody>();

    private struct HitCandidate
    {
        public Collider collider;
        public float distance;
        public Vector3 point;
        public Vector3 normal;
    }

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

        _playerRb = GetComponent<Rigidbody>();
        EnsureAudioSource();
        CreateProceduralClipsUnconditionally();
    }

    private void EnsureAudioSource()
    {
        if (_audioSource != null) return;
        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.loop = false;
        _audioSource.spatialBlend = 0f;
        _audioSource.ignoreListenerPause = false;
    }

    private void CreateProceduralClipsUnconditionally()
    {
        if (_proceduralWhooshClip == null)
        {
            const int sampleRate = 44100;
            int length = (int)(sampleRate * 0.19f);
            float[] samples = new float[length];
            uint rng = 0x51A7BEEFu;
            float lp = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)length;
                rng = rng * 1664525u + 1013904223u;
                float white = ((rng >> 9) & 0x7FFFFF) / (float)0x400000 - 1f;

                float env = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.72f));
                float cutoff = Mathf.Lerp(0.18f, 0.04f, t);
                lp += (white - lp) * cutoff;

                float subSweep = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(175f, 52f, t) * (i / (float)sampleRate));
                samples[i] = Mathf.Clamp((lp * 0.95f + subSweep * 0.25f) * env * 0.85f, -0.95f, 0.95f);
            }

            _proceduralWhooshClip = AudioClip.Create("ProceduralKickWhoosh", length, 1, sampleRate, false);
            _proceduralWhooshClip.SetData(samples, 0);
        }

        if (_proceduralImpactClip == null)
        {
            const int sampleRate = 44100;
            int length = (int)(sampleRate * 0.17f);
            float[] samples = new float[length];
            uint rng = 0x9E3779B9u;
            float lp = 0f;

            for (int i = 0; i < length; i++)
            {
                float sec = i / (float)sampleRate;
                float t = i / (float)length;
                rng = rng * 1664525u + 1013904223u;
                float white = ((rng >> 9) & 0x7FFFFF) / (float)0x400000 - 1f;

                float transientEnv = Mathf.Exp(-t * 28f);
                float bodyEnv = Mathf.Exp(-t * 14f);
                lp += (white - lp) * 0.35f;

                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(145f, 38f, Mathf.Pow(t, 0.45f)) * sec);
                float crack = lp * transientEnv * 0.9f;
                samples[i] = Mathf.Clamp((thump * bodyEnv * 0.95f + crack) * 0.9f, -0.98f, 0.98f);
            }

            _proceduralImpactClip = AudioClip.Create("ProceduralKickImpact", length, 1, sampleRate, false);
            _proceduralImpactClip.SetData(samples, 0);
        }
    }

    private void Update()
    {
        bool blocked = IsInputBlocked();

        if (!blocked && enableKick && _state == KickState.Idle && Time.time >= _nextKickAllowedTime)
        {
            if (Input.GetKeyDown(primaryKickKey) || Input.GetKeyDown(secondaryKickKey))
            {
                StartKick();
            }
        }

        UpdateKickStateMachine(Time.deltaTime);
        UpdateCameraFeedbackChannels(Time.deltaTime);
        UpdatePrototypeLegVisual();
    }

    private bool IsInputBlocked()
    {
        if (WeaponSwaySystem.IsMenuOpen ||
            WeaponVFXManager.IsMenuOpen ||
            RifleAnimationTweakUI.IsMenuOpen ||
            EnemyArenaSpawnerUI.IsMenuOpen ||
            AudioTweakUI.IsMenuOpen)
        {
            return true;
        }

        if (Cursor.lockState != CursorLockMode.Locked || Time.timeScale <= 0.0001f)
        {
            return true;
        }

        if (Player1.Instance != null && Player1.Instance.IsDead)
        {
            return true;
        }

        return false;
    }

    private void StartKick()
    {
        _state = KickState.Windup;
        _stateElapsed = 0f;
        _strikeResolvedThisKick = false;
        _nextKickAllowedTime = Time.time + Mathf.Max(0.15f, kickCooldown);

        bool isSliding = PlayerSlideController.IsSlidingActive;
        bool isAirborne = PlayerSlideController.Instance != null && !PlayerSlideController.Instance.IsGrounded;
        float horizSpeed = _playerRb != null
            ? new Vector3(_playerRb.linearVelocity.x, 0f, _playerRb.linearVelocity.z).magnitude
            : 0f;

        bool hasMomentumBonus = isSliding || isAirborne || horizSpeed >= momentumSpeedThreshold;
        _currentDamageScale = hasMomentumBonus ? momentumDamageMultiplier : 1.0f;
        _currentMomentumScale = hasMomentumBonus ? momentumKnockbackMultiplier : 1.0f;

        PlayKickClip(customWhooshClip != null ? customWhooshClip : _proceduralWhooshClip, 0.94f, 1.08f, 0.95f);

        if (kickAnimator != null && !string.IsNullOrEmpty(kickAnimatorTrigger))
        {
            kickAnimator.SetTrigger(kickAnimatorTrigger);
        }

        _camKickRot = new Vector3(1.8f, -1.2f, 2.2f) * cameraPunchStrength;
        _camKickPos = new Vector3(-0.02f, -0.025f, -0.04f) * cameraPunchStrength;

        OnKickStarted?.Invoke();
    }

    private void UpdateKickStateMachine(float dt)
    {
        if (_state == KickState.Idle)
        {
            _weaponDipNormalized = Mathf.MoveTowards(_weaponDipNormalized, 0f, dt * 10f);
            return;
        }

        _stateElapsed += dt;

        switch (_state)
        {
            case KickState.Windup:
            {
                float dur = Mathf.Max(0.015f, windupDuration);
                float t = Mathf.Clamp01(_stateElapsed / dur);
                _weaponDipNormalized = Mathf.Lerp(0f, 0.72f, t);

                if (_stateElapsed >= dur)
                {
                    _state = KickState.Strike;
                    _stateElapsed = 0f;
                    _weaponDipNormalized = 1.0f;
                    if (!_strikeResolvedThisKick)
                    {
                        _strikeResolvedThisKick = true;
                        ResolveKickStrike();
                    }
                }
                break;
            }

            case KickState.Strike:
            {
                float dur = Mathf.Max(0.02f, strikeDuration);
                _weaponDipNormalized = 1.0f;

                if (_stateElapsed >= dur)
                {
                    _state = KickState.Recovery;
                    _stateElapsed = 0f;
                }
                break;
            }

            case KickState.Recovery:
            {
                float dur = Mathf.Max(0.03f, recoveryDuration);
                float t = Mathf.Clamp01(_stateElapsed / dur);
                _weaponDipNormalized = Mathf.Lerp(1.0f, 0f, t * t);

                if (_stateElapsed >= dur)
                {
                    FinishKick();
                }
                break;
            }
        }
    }

    private void FinishKick()
    {
        _state = KickState.Idle;
        _stateElapsed = 0f;
        _weaponDipNormalized = 0f;
        SetPrototypeLegActive(false);
        OnKickEnded?.Invoke();
    }

    private void ResolveKickStrike()
    {
        Transform camTf = ResolveCameraTransform();
        Vector3 origin = camTf.position;
        Vector3 dir = camTf.forward;

        _candidates.Clear();
        _hitEnemies.Clear();
        _hitBodies.Clear();

        // 1. Yakın mesafe Overlap (SphereCast başlangıç küresi içindeki hedefleri kaçırmamak için)
        Vector3 closeCenter = origin + dir * Mathf.Min(0.55f, kickRange * 0.3f);
        int overlapCount = Physics.OverlapSphereNonAlloc(closeCenter, kickRadius * 1.05f, _overlapBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < overlapCount; i++)
        {
            Collider col = _overlapBuffer[i];
            if (IsIgnoredCollider(col)) continue;

            Vector3 closest = GetSafeClosestPoint(col, origin);
            if (Vector3.Dot(closest - origin, dir) < 0.05f) continue;

            float dist = Vector3.Distance(origin, closest);
            if (dist > kickRange) continue;

            _candidates.Add(new HitCandidate
            {
                collider = col,
                distance = dist,
                point = closest,
                normal = (origin - closest).sqrMagnitude > 0.0001f ? (origin - closest).normalized : -dir
            });
        }

        // 2. İleri SphereCast taraması (distance <= 0 başlangıç çakışmalarını Overlap halleder, Vector3.zero noktasını önler)
        int castCount = Physics.SphereCastNonAlloc(origin, kickRadius, dir, _castBuffer, kickRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < castCount; i++)
        {
            RaycastHit hit = _castBuffer[i];
            if (hit.distance <= 0.0001f) continue;
            if (IsIgnoredCollider(hit.collider)) continue;
            if (Vector3.Dot(hit.point - origin, dir) < 0.05f) continue;

            _candidates.Add(new HitCandidate
            {
                collider = hit.collider,
                distance = hit.distance,
                point = hit.point,
                normal = hit.normal
            });
        }

        _candidates.Sort((a, b) => a.distance.CompareTo(b.distance));

        bool hitEnemy = false;
        bool hitPropOrDoor = false;
        bool hitStaticWall = false;
        Vector3 staticWallNormal = -dir;
        int enemyHits = 0;
        int propHits = 0;

        for (int i = 0; i < _candidates.Count; i++)
        {
            HitCandidate c = _candidates[i];
            if (c.collider == null) continue;
            if (!HasClearKickLineOfSight(origin, c.point, c.collider, c.distance)) continue;

            EnemyHealth enemy = c.collider.GetComponentInParent<EnemyHealth>();
            if (enemy != null)
            {
                if (enemy.IsDead)
                {
                    EnemyRagdollController deadRag = enemy.GetComponent<EnemyRagdollController>();
                    if (deadRag != null && deadRag.HasRagdollSetup && !_hitEnemies.Contains(enemy))
                    {
                        _hitEnemies.Add(enemy);
                        Vector3 puntDir = (dir + Vector3.up * 0.30f).normalized;
                        float puntForce = enemyKnockbackForce * _currentMomentumScale * 1.15f;
                        if (!deadRag.IsDeadRagdoll)
                        {
                            deadRag.EnterRagdollDead(puntDir * puntForce, c.point);
                        }
                        else
                        {
                            deadRag.ApplyExternalImpulse(puntDir * puntForce, c.point);
                        }
                        hitPropOrDoor = true;
                    }
                    continue;
                }

                if (!_hitEnemies.Contains(enemy) && enemyHits < 2)
                {
                    _hitEnemies.Add(enemy);
                    enemyHits++;
                    hitEnemy = true;

                    EnemyHitbox hitBox = c.collider.GetComponent<EnemyHitbox>();
                    EnemyHitZone zone = hitBox != null ? hitBox.hitZone : EnemyHitZone.Chest;

                    Vector3 kickDir = (dir + Vector3.up * 0.16f).normalized;
                    float dmg = enemyDamage * _currentDamageScale;
                    float force = enemyKnockbackForce * _currentMomentumScale;

                    DamageInfo info = new DamageInfo
                    {
                        amount = dmg,
                        hitPoint = c.point,
                        hitNormal = c.normal,
                        hitDirection = kickDir,
                        impulseForce = force,
                        weaponId = KickWeaponId,
                        isHeadshot = false,
                        hitZone = zone,
                        instigator = gameObject
                    };

                    DamageResult res = enemy.TakeDamage(info);
                    if (res.didHit)
                    {
                        if (!res.killed && !enemy.IsInPendingSpecialFall)
                        {
                            EnemyAI ai = enemy.GetComponent<EnemyAI>();
                            if (ai != null)
                            {
                                ai.ApplyKickKnockback(kickDir, force, enemyRagdollDuration);
                            }
                        }

                        CombatFeedbackUI.Instance?.NotifyHit(false, res.killed, res.healedPlayer, KickWeaponId);
                    }
                }
                continue;
            }

            DoorController door = c.collider.GetComponentInParent<DoorController>();
            if (door != null)
            {
                if (!door.opening)
                {
                    door.opening = true;
                }
                hitPropOrDoor = true;
                continue;
            }

            Rigidbody rb = c.collider.attachedRigidbody;
            if (rb != null && !rb.isKinematic && !rb.transform.IsChildOf(transform))
            {
                if (!_hitBodies.Contains(rb) && propHits < 3)
                {
                    _hitBodies.Add(rb);
                    propHits++;
                    hitPropOrDoor = true;

                    Vector3 launchDir = (dir + Vector3.up * propUpwardLift).normalized;
                    float massFactor = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0.25f, rb.mass)), 0.75f, 2.4f);
                    rb.AddForce(launchDir * (propLaunchForce * _currentMomentumScale * massFactor), ForceMode.Impulse);
                    rb.AddTorque(UnityEngine.Random.onUnitSphere * 6.5f, ForceMode.Impulse);

                    KickedPropHazard hazard = rb.GetComponent<KickedPropHazard>() ?? rb.gameObject.AddComponent<KickedPropHazard>();
                    hazard.Arm(propHazardDamage * _currentDamageScale, enemyStaggerDuration, gameObject);
                }
                continue;
            }

            // Sadece dikey/yarı-dikey duvarları sekme duvarı kabul et (kayarken zemine takılıp iptal olmasın)
            if (!hitStaticWall && Mathf.Abs(c.normal.y) < 0.65f)
            {
                hitStaticWall = true;
                staticWallNormal = c.normal;
            }
        }

        bool didHitAny = hitEnemy || hitPropOrDoor || hitStaticWall;

        if (hitStaticWall && !hitEnemy && !hitPropOrDoor && wallRecoilSpeed > 0.1f && _playerRb != null)
        {
            bool isGrounded = PlayerSlideController.Instance == null || PlayerSlideController.Instance.IsGrounded;
            if (!isGrounded)
            {
                Vector3 horizNormal = new Vector3(staticWallNormal.x, 0f, staticWallNormal.z);
                if (horizNormal.sqrMagnitude < 0.01f)
                {
                    horizNormal = new Vector3(-dir.x, 0f, -dir.z);
                }
                if (horizNormal.sqrMagnitude > 0.001f)
                {
                    horizNormal.Normalize();
                    Vector3 v = _playerRb.linearVelocity;
                    v.x = horizNormal.x * wallRecoilSpeed;
                    v.z = horizNormal.z * wallRecoilSpeed;
                    v.y = Mathf.Max(v.y, wallRecoilSpeed * 0.45f);
                    _playerRb.linearVelocity = v;
                }
            }
        }

        // Kamera darbesi (vuruş varsa sert, boşa tekmeyse hafif ileri itme)
        float hitMult = didHitAny ? (hitEnemy ? 1.45f : 1.18f) : 0.72f;
        _camKickRot = new Vector3(-4.8f * hitMult, 2.6f, -3.4f * hitMult) * cameraPunchStrength;
        _camKickPos = new Vector3(0.03f, -0.035f, didHitAny ? -0.11f : 0.055f) * cameraPunchStrength;
        _camKickFov = (didHitAny ? 4.2f : 2.1f) * cameraPunchStrength;

        if (didHitAny)
        {
            PlayKickClip(customImpactClip != null ? customImpactClip : _proceduralImpactClip, 0.92f, 1.07f, 1.0f);
            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.AddTrauma(hitEnemy ? 0.34f : 0.20f);
            }
        }

        OnKickImpact?.Invoke(didHitAny);
    }

    private bool IsIgnoredCollider(Collider col)
    {
        if (col == null || !col.enabled) return true;
        if (col.transform == transform || col.transform.IsChildOf(transform)) return true;
        if (col.GetComponent<EnemyProjectile>() != null) return true;
        return false;
    }

    private static Vector3 GetSafeClosestPoint(Collider col, Vector3 point)
    {
        if (col == null) return point;
        if (col is BoxCollider || col is SphereCollider || col is CapsuleCollider || (col is MeshCollider mc && mc.convex))
        {
            return col.ClosestPoint(point);
        }
        return col.ClosestPointOnBounds(point);
    }

    private bool HasClearKickLineOfSight(Vector3 origin, Vector3 targetPoint, Collider targetCollider, float targetDist)
    {
        if (targetDist <= 0.35f) return true;

        Vector3 toTarget = targetPoint - origin;
        float dist = toTarget.magnitude;
        if (dist <= 0.05f) return true;

        Vector3 dir = toTarget / dist;
        int hits = Physics.RaycastNonAlloc(origin, dir, _losBuffer, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits; i++)
        {
            RaycastHit hit = _losBuffer[i];
            if (IsIgnoredCollider(hit.collider)) continue;
            if (hit.collider == targetCollider) continue;
            if (hit.collider.transform.IsChildOf(targetCollider.transform) || targetCollider.transform.IsChildOf(hit.collider.transform))
                continue;
            if (hit.collider.attachedRigidbody != null && !hit.collider.attachedRigidbody.isKinematic)
                continue;
            if (hit.collider.GetComponentInParent<EnemyHealth>() != null)
                continue;

            if (hit.distance < dist - 0.14f)
            {
                return false;
            }
        }
        return true;
    }

    private void PlayKickClip(AudioClip clip, float minPitch, float maxPitch, float volumeScale)
    {
        if (clip == null) return;
        EnsureAudioSource();
        if (_audioSource == null) return;

        _audioSource.pitch = UnityEngine.Random.Range(minPitch, maxPitch) * SlowMotionController.CurrentAudioPitch;
        _audioSource.PlayOneShot(clip, Mathf.Clamp01(kickAudioVolume * volumeScale));
    }

    private Transform _cachedCamTransform;
    private bool _kickFeedbackZeroed = true;

    private void UpdateCameraFeedbackChannels(float dt)
    {
        bool allZero = _camKickPos.sqrMagnitude < 0.0000001f
            && _camKickRot.sqrMagnitude < 0.00001f
            && Mathf.Abs(_camKickFov) < 0.0001f;

        if (allZero)
        {
            if (!_kickFeedbackZeroed)
            {
                _kickFeedbackZeroed = true;
                _camKickPos = Vector3.zero;
                _camKickRot = Vector3.zero;
                _camKickFov = 0f;
                if (CameraShake.Instance != null)
                {
                    CameraShake.Instance.KickPosOffset = Vector3.zero;
                    CameraShake.Instance.KickRotOffset = Vector3.zero;
                    CameraShake.Instance.KickFOVOffset = 0f;
                }
            }
            return;
        }

        _kickFeedbackZeroed = false;
        float posReturn = dt * 16f;
        float rotReturn = dt * 15f;
        float fovReturn = dt * 14f;

        _camKickPos = Vector3.Lerp(_camKickPos, Vector3.zero, posReturn);
        _camKickRot = Vector3.Lerp(_camKickRot, Vector3.zero, rotReturn);
        _camKickFov = Mathf.Lerp(_camKickFov, 0f, fovReturn);

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.KickPosOffset = _camKickPos;
            CameraShake.Instance.KickRotOffset = _camKickRot;
            CameraShake.Instance.KickFOVOffset = _camKickFov;
        }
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

    private void EnsurePrototypeLegVisual()
    {
        Transform camTf = ResolveCameraTransform();
        if (camTf == null) return;

        if (_prototypeLegRoot == null)
        {
            GameObject rootGo = new GameObject("PrototypeKickLeg_Visual");
            _prototypeLegRoot = rootGo.transform;
            _prototypeLegRoot.SetParent(camTf, false);
            _legParentCam = camTf;

            GameObject pivotGo = new GameObject("LegPivot");
            _prototypeLegPivot = pivotGo.transform;
            _prototypeLegPivot.SetParent(_prototypeLegRoot, false);
            _prototypeLegPivot.localPosition = new Vector3(-0.14f, -0.52f, 0.24f);

            // Alt bacak / kaval kemiği
            GameObject shin = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            shin.name = "PrototypeShin";
            DestroyColliderImmediate(shin);
            shin.transform.SetParent(_prototypeLegPivot, false);
            shin.transform.localPosition = new Vector3(0f, 0.08f, 0.25f);
            shin.transform.localRotation = Quaternion.Euler(76f, 0f, 0f);
            shin.transform.localScale = new Vector3(0.14f, 0.28f, 0.14f);
            ApplyPrototypeColor(shin, new Color(0.16f, 0.18f, 0.21f, 1f));

            // Taktik bot gövdesi
            GameObject boot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boot.name = "PrototypeBoot";
            DestroyColliderImmediate(boot);
            boot.transform.SetParent(_prototypeLegPivot, false);
            boot.transform.localPosition = new Vector3(0f, 0.15f, 0.56f);
            boot.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            boot.transform.localScale = new Vector3(0.16f, 0.13f, 0.29f);
            ApplyPrototypeColor(boot, new Color(0.09f, 0.10f, 0.12f, 1f));

            // Turuncu/metalik taban şeridi (fps okunabilirlik vurgusu)
            GameObject sole = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sole.name = "PrototypeBootSole";
            DestroyColliderImmediate(sole);
            sole.transform.SetParent(boot.transform, false);
            sole.transform.localPosition = new Vector3(0f, -0.42f, 0.02f);
            sole.transform.localScale = new Vector3(1.04f, 0.22f, 1.04f);
            ApplyPrototypeColor(sole, new Color(0.92f, 0.42f, 0.10f, 1f));

            _prototypeLegRoot.gameObject.SetActive(false);
            FPSWeaponOverlayCamera.AssignViewmodelLayer(_prototypeLegRoot.gameObject);
        }
        else if (_legParentCam != camTf)
        {
            _prototypeLegRoot.SetParent(camTf, false);
            _legParentCam = camTf;
            FPSWeaponOverlayCamera.AssignViewmodelLayer(_prototypeLegRoot.gameObject);
        }
    }

    private static void DestroyColliderImmediate(GameObject go)
    {
        if (go == null) return;
        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
            Destroy(col);
        }
    }

    private static MaterialPropertyBlock _sharedPropBlock;

    private static void ApplyPrototypeColor(GameObject go, Color color)
    {
        Renderer r = go != null ? go.GetComponent<Renderer>() : null;
        if (r == null) return;
        if (_sharedPropBlock == null) _sharedPropBlock = new MaterialPropertyBlock();
        r.GetPropertyBlock(_sharedPropBlock);
        _sharedPropBlock.SetColor("_BaseColor", color);
        _sharedPropBlock.SetColor("_Color", color);
        r.SetPropertyBlock(_sharedPropBlock);
    }

    private void SetPrototypeLegActive(bool active)
    {
        if (_prototypeLegRoot != null && _prototypeLegRoot.gameObject.activeSelf != active)
        {
            _prototypeLegRoot.gameObject.SetActive(active);
        }
    }

    private void UpdatePrototypeLegVisual()
    {
        if (!showPrototypeLegVisual || _state == KickState.Idle)
        {
            SetPrototypeLegActive(false);
            return;
        }

        EnsurePrototypeLegVisual();
        if (_prototypeLegPivot == null) return;

        SetPrototypeLegActive(true);

        Vector3 windupPos = new Vector3(-0.22f, -0.68f, 0.10f);
        Vector3 windupRot = new Vector3(32f, 12f, -14f);

        Vector3 strikePos = new Vector3(0.02f, -0.19f, 0.50f);
        Vector3 strikeRot = new Vector3(-22f, -10f, 10f);

        Vector3 restPos = new Vector3(-0.18f, -0.82f, 0.02f);
        Vector3 restRot = new Vector3(45f, 8f, -18f);

        if (_state == KickState.Windup)
        {
            float t = Mathf.Clamp01(_stateElapsed / Mathf.Max(0.015f, windupDuration));
            _prototypeLegPivot.localPosition = Vector3.Lerp(restPos, windupPos, t);
            _prototypeLegPivot.localRotation = Quaternion.Euler(Vector3.Lerp(restRot, windupRot, t));
        }
        else if (_state == KickState.Strike)
        {
            float t = Mathf.Clamp01(_stateElapsed / Mathf.Max(0.02f, strikeDuration));
            float snap = 1f - Mathf.Pow(1f - t, 3f);
            _prototypeLegPivot.localPosition = Vector3.Lerp(windupPos, strikePos, snap);
            _prototypeLegPivot.localRotation = Quaternion.Euler(Vector3.Lerp(windupRot, strikeRot, snap));
        }
        else // Recovery
        {
            float t = Mathf.Clamp01(_stateElapsed / Mathf.Max(0.03f, recoveryDuration));
            float ease = t * t;
            _prototypeLegPivot.localPosition = Vector3.Lerp(strikePos, restPos, ease);
            _prototypeLegPivot.localRotation = Quaternion.Euler(Vector3.Lerp(strikeRot, restRot, ease));
        }
    }

    public void ForceStopOnDeath()
    {
        _state = KickState.Idle;
        _stateElapsed = 0f;
        _weaponDipNormalized = 0f;
        _camKickPos = Vector3.zero;
        _camKickRot = Vector3.zero;
        _camKickFov = 0f;
        SetPrototypeLegActive(false);

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.KickPosOffset = Vector3.zero;
            CameraShake.Instance.KickRotOffset = Vector3.zero;
            CameraShake.Instance.KickFOVOffset = 0f;
        }
    }

    private void OnDisable()
    {
        if (Instance != null && Instance != this) return;
        ForceStopOnDeath();
    }

    private void OnDestroy()
    {
        if (Instance != null && Instance != this) return;
        if (Instance == this)
        {
            Instance = null;
        }
        ForceStopOnDeath();

        if (_prototypeLegRoot != null)
        {
            Destroy(_prototypeLegRoot.gameObject);
            _prototypeLegRoot = null;
            _prototypeLegPivot = null;
        }

        if (_proceduralWhooshClip != null)
        {
            Destroy(_proceduralWhooshClip);
            _proceduralWhooshClip = null;
        }

        if (_proceduralImpactClip != null)
        {
            Destroy(_proceduralImpactClip);
            _proceduralImpactClip = null;
        }
    }
}
