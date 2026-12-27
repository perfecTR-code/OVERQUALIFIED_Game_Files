using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Düşman Sağlık, Sendeleme (Stagger), Ölüm Fiziği ve Slow-Mo / Yakın Mesafe Can Ödülü Yöneticisi.
/// </summary>
[DisallowMultipleComponent]
public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("=== SAĞLIK VE DENGE ===")]
    public float maxHealth = 90f;

    [Tooltip("Açıksa düşman hasar/kan/ragdoll tepkisi alır ama canı bitip ölmez")]
    public bool isImmortal = false;

    [Tooltip("Bu kadar hasar biriktiğinde düşman kısa süre sendeler (Stagger)")]
    public float staggerDamageThreshold = 35f;

    [Tooltip("Sendeleme birikiminin saniyede sönümlenme hızı")]
    public float staggerDecayPerSecond = 25f;

    [Tooltip("Peş peşe vuruş animasyonları arası minimum süre (sn) — pompalı saçmalarında spami önler")]
    public float hitReactMinInterval = 0.12f;

    [Header("=== ÖLÜM VE VURUŞ HİSSİ ===")]
    [Tooltip("Ölüm anındaki savrulma kuvveti çarpanı")]
    public float deathImpulseMultiplier = 1.0f;

    [Tooltip("Cesedin sahnede kalma süresi (saniye; 0 = hiç kaybolmaz)")]
    public float corpseLifetime = 45f;

    [Tooltip("Kafa vuruşu veya pompalıyla öldürmede mikro hitstop süresi (sn)")]
    public float killHitstopDuration = 0f;

    [Header("=== ÖLDÜRME ÖDÜLLERİ (SİNERJİ) ===")]
    [Tooltip("Normal öldürmede oyuncuya verilen Slow-Mo odak enerjisi")]
    public float slowMoEnergyOnKill = 22f;

    [Tooltip("Headshot öldürmede oyuncuya verilen Slow-Mo odak enerjisi")]
    public float slowMoEnergyOnHeadshotKill = 35f;

    [Tooltip("ULTRAKILL tarzı: Yakın mesafede öldürmede oyuncuya can kazandır")]
    public bool enableCloseRangeHeal = true;
    public float closeRangeHealRadius = 6.5f;
    public float closeRangeHealAmount = 12f;

    [Header("=== BÖLGESEL VURUŞ & OLASILIKLAR ===")]
    [Tooltip("Kapalıyken omuz/bacak/kasık mermi düşüşü ve kasık ölüm animasyonları oyunda hiç tetiklenmez (dosyalar silinmez)")]
    public bool enableBulletSpecialFallReactions = false;

    [Tooltip("Kapalıyken Omuz/Bacak/Kasık düşüş animasyonları kendi kendine ragdoll'a girmez; tam oynayıp yerden kalkma animasyonuna geçer (sadece tekme/ölüm ragdoll yapar)")]
    public bool autoRagdollOnAnimatedFall = false;

    [Tooltip("Omuza mermi gelince Shoulder Hit And Fall animasyonunun tetiklenme olasılığı")]
    [Range(0f, 1f)]
    public float shoulderFallChance = 0f;

    [Tooltip("Kasığa mermi veya tekme gelince Kick To The Groin animasyonunun tetiklenme olasılığı")]
    [Range(0f, 1f)]
    public float groinReactionChance = 0f;

    [Tooltip("Bacağa mermi gelince ayağı takılıp düşme animasyonunun tetiklenme olasılığı")]
    [Range(0f, 1f)]
    public float legTripChance = 0f;

    [Tooltip("Can oranı bunun altındayken kasığa vuruş olursa direkt ölüm animasyonuyla ölür")]
    [Range(0f, 1f)]
    public float groinFatalHealthThreshold = 0.45f;

    [Tooltip("Özel düşüş animasyonları arası minimum bekleme süresi (sn)")]
    public float specialReactionCooldown = 3.2f;

    [Tooltip("Omuz/Bacak düşüş animasyonunun Ragdoll'a devretme süresi (sn)")]
    public float animatedFallToRagdollDelay = 0.42f;

    [Tooltip("Kasık tepkisi animasyonunun Ragdoll'a devretme süresi (sn)")]
    public float groinToRagdollDelay = 0.68f;

    [Tooltip("Hibrit ölüm animasyonunun Ragdoll'a devretme süresi (sn)")]
    public float hybridDeathAnimDuration = 0.28f;

    [Tooltip("Mermiyle düşüp ragdoll'a geçince yerde kalma süresi (sn)")]
    public float nonKickKnockdownDuration = 2.2f;

    [Tooltip("Yüksek canda kasığa mermi yiyip ragdoll'a geçince yerde kalma süresi (sn)")]
    public float groinKnockdownDuration = 3.2f;

    [Header("=== EKRAN ÜSTÜ CAN BARI ===")]
    public bool showWorldHealthBar = true;

    public bool IsDead => _isDead;
    public bool IsInAnimatedFall => _animatedFallActive;
    public bool IsInPendingSpecialFall => _pendingRagdollActive || _animatedFallActive;
    public float CurrentHealth => _currentHealth;
    public float HealthNormalized => maxHealth > 0.001f ? Mathf.Clamp01(_currentHealth / maxHealth) : 0f;

    private float _currentHealth;
    private float _recentStaggerDamage;
    private float _lastHitReactTime = -10f;
    private bool _isDead = false;

    private float _nextSpecialReactionTime = -100f;
    private bool _animatedFallActive = false;
    private bool _animatedFallEnteredState = false;
    private float _animatedFallElapsed = 0f;
    private bool _pendingRagdollActive = false;
    private bool _pendingRagdollIsFatal = false;
    private float _pendingRagdollTimer = 0f;
    private float _pendingRagdollDuration = 2.2f;
    private Vector3 _pendingRagdollImpulse = Vector3.zero;
    private Vector3 _pendingRagdollHitPoint = Vector3.zero;

    private EnemyAI _ai;
    private EnemyVisualBridge _visual;
    private EnemyRagdollController _ragdoll;
    private EnemyGoreSystem _gore;
    private Rigidbody _rb;
    private NavMeshAgent _agent;
    private static Camera s_CachedMainCam;
    internal bool _animSettingsApplied;

    private static readonly System.Collections.Generic.List<EnemyHealth> s_HealthBarEntries = new System.Collections.Generic.List<EnemyHealth>(32);
    private static OnGuiRelay s_HealthBarRelay;
    private bool _registeredForHealthBar;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticHealthBars()
    {
        s_HealthBarEntries.Clear();
        s_HealthBarRelay = null;
        s_CachedMainCam = null;
    }

    private void SyncHealthBarRegistration()
    {
        bool shouldShow = showWorldHealthBar && !_isDead && _currentHealth < maxHealth - 0.01f && isActiveAndEnabled;
        if (shouldShow && !_registeredForHealthBar)
        {
            _registeredForHealthBar = true;
            s_HealthBarEntries.Add(this);
            EnsureHealthBarRelay();
            if (s_HealthBarRelay != null) s_HealthBarRelay.SetActive(true);
        }
        else if (!shouldShow && _registeredForHealthBar)
        {
            _registeredForHealthBar = false;
            s_HealthBarEntries.Remove(this);
            if (s_HealthBarEntries.Count == 0 && s_HealthBarRelay != null)
            {
                s_HealthBarRelay.SetActive(false);
            }
        }
    }

    private static void EnsureHealthBarRelay()
    {
        if (s_HealthBarRelay != null) return;
        GameObject host = new GameObject("_EnemyHealthBarsGui");
        host.hideFlags = HideFlags.DontSave;
        if (Application.isPlaying) DontDestroyOnLoad(host);
        s_HealthBarRelay = OnGuiRelay.Create(host, DrawAllWorldHealthBars, false);
    }

    private void Awake()
    {
        _currentHealth = Mathf.Max(1f, maxHealth);
        _ai = GetComponent<EnemyAI>();
        _visual = GetComponent<EnemyVisualBridge>();
        _ragdoll = GetComponent<EnemyRagdollController>();
        _gore = GetComponent<EnemyGoreSystem>();
        if (_gore == null)
        {
            _gore = gameObject.AddComponent<EnemyGoreSystem>();
        }
        _rb = GetComponent<Rigidbody>();
        _agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        if (!_animSettingsApplied && EnemyAnimationControlUI.Instance != null)
        {
            EnemyAnimationControlUI.Instance.ApplySettingsToEnemy(gameObject);
        }
    }

    private void OnEnable()
    {
        SyncHealthBarRegistration();
    }

    private void OnDisable()
    {
        if (_registeredForHealthBar)
        {
            _registeredForHealthBar = false;
            s_HealthBarEntries.Remove(this);
            if (s_HealthBarEntries.Count == 0 && s_HealthBarRelay != null)
            {
                s_HealthBarRelay.SetActive(false);
            }
        }
    }

    private void OnDestroy()
    {
        if (_registeredForHealthBar)
        {
            _registeredForHealthBar = false;
            s_HealthBarEntries.Remove(this);
            if (s_HealthBarEntries.Count == 0 && s_HealthBarRelay != null)
            {
                s_HealthBarRelay.SetActive(false);
            }
        }
        EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.Instance;
        if (blood != null)
        {
            blood.OnEnemyDestroyed(gameObject.GetInstanceID());
        }
    }

    public void TriggerTestShoulderFall()
    {
        if (_isDead || IsInPendingSpecialFall) return;
        if (_ragdoll != null && _ragdoll.IsRagdolledOrRecovering) return;
        _ai?.SetExternalLock(true);
        _visual?.TriggerShoulderFall();
        BeginNonFatalAnimatedFall(animatedFallToRagdollDelay, nonKickKnockdownDuration, -transform.forward * 4.5f + Vector3.up * 1.2f, transform.position + Vector3.up * 1.3f);
    }

    public void TriggerTestGroinHit()
    {
        if (_isDead || IsInPendingSpecialFall) return;
        if (_ragdoll != null && _ragdoll.IsRagdolledOrRecovering) return;
        _ai?.SetExternalLock(true);
        _visual?.TriggerGroinHit();
        BeginNonFatalAnimatedFall(groinToRagdollDelay, groinKnockdownDuration, -transform.forward * 2.5f + Vector3.up * 0.8f, transform.position + Vector3.up * 0.9f);
    }

    public void TriggerTestHitReact(int hitStyle = 0)
    {
        if (_isDead || IsInPendingSpecialFall) return;
        if (_ragdoll != null && _ragdoll.IsRagdolledOrRecovering) return;
        _visual?.TriggerHitReact(hitStyle);
    }

    public void InitializeHealth(float newMaxHealth)
    {
        maxHealth = Mathf.Max(1f, newMaxHealth);
        _currentHealth = maxHealth;
        _recentStaggerDamage = 0f;
        _isDead = false;
        _pendingRagdollActive = false;
        _animatedFallActive = false;
        _animatedFallEnteredState = false;
        _animatedFallElapsed = 0f;
        if (_gore != null) _gore.ResetGoreState();
        SyncHealthBarRegistration();
    }

    public void CancelAnimatedFall()
    {
        _animatedFallActive = false;
        _animatedFallEnteredState = false;
        _animatedFallElapsed = 0f;
        if (_pendingRagdollActive && !_pendingRagdollIsFatal)
        {
            _pendingRagdollActive = false;
        }
    }

    private void BeginNonFatalAnimatedFall(float ragdollDelay, float groundDuration, Vector3 impulse, Vector3 hitPoint)
    {
        if (autoRagdollOnAnimatedFall)
        {
            SchedulePendingRagdoll(ragdollDelay, false, groundDuration, impulse, hitPoint);
            return;
        }

        _animatedFallActive = true;
        _animatedFallEnteredState = false;
        _animatedFallElapsed = 0f;
    }

    public void SetImmortal(bool immortal)
    {
        isImmortal = immortal;
        if (isImmortal && !_isDead)
        {
            _currentHealth = Mathf.Max(1f, maxHealth);
        }
    }

    private void Update()
    {
        if (_pendingRagdollActive)
        {
            _pendingRagdollTimer -= Time.deltaTime;
            if (_pendingRagdollTimer <= 0f)
            {
                _pendingRagdollActive = false;
                if (_ragdoll != null && _ragdoll.HasRagdollSetup)
                {
                    if (_pendingRagdollIsFatal || _isDead)
                    {
                        _ragdoll.EnterRagdollDead(_pendingRagdollImpulse, _pendingRagdollHitPoint);
                    }
                    else
                    {
                        _ragdoll.EnterRagdollKnockdown(_pendingRagdollImpulse, _pendingRagdollHitPoint, _pendingRagdollDuration, enableWallSlam: false);
                    }
                }
            }
        }

        if (_isDead) return;

        if (_animatedFallActive)
        {
            _animatedFallElapsed += Time.deltaTime;
            if (_ragdoll != null && _ragdoll.IsRagdolledOrRecovering)
            {
                _animatedFallActive = false;
                _animatedFallEnteredState = false;
            }
            else
            {
                float normTime = 0f;
                bool inFall = _visual != null && _visual.IsPlayingAnimatedFallAnim(out normTime);
                if (inFall)
                {
                    _animatedFallEnteredState = true;
                }

                if ((inFall && normTime >= 0.85f) || (!inFall && _animatedFallEnteredState) || _animatedFallElapsed >= 4.5f)
                {
                    _animatedFallActive = false;
                    _animatedFallEnteredState = false;

                    if (_ragdoll != null && _ragdoll.HasRagdollSetup)
                    {
                        _ragdoll.BeginAnimatedStandUpFromCurrentPose();
                    }
                    else
                    {
                        _visual?.SetFullBodyOverride(false);
                        _ai?.NotifyFinishedGetUp(0.4f, 0.2f);
                    }
                }
            }
        }

        if (_recentStaggerDamage > 0f)
        {
            _recentStaggerDamage = Mathf.Max(0f, _recentStaggerDamage - staggerDecayPerSecond * Time.deltaTime);
        }
    }

    public void TriggerExternalTripFall(Vector3 forwardDir)
    {
        if (!enableBulletSpecialFallReactions) return;
        if (_isDead || IsInPendingSpecialFall) return;
        if (_ragdoll != null && _ragdoll.IsRagdolledOrRecovering) return;

        _nextSpecialReactionTime = Time.time + specialReactionCooldown;
        _ai?.SetExternalLock(true);
        _visual?.TriggerLegTrip();

        Vector3 push = (forwardDir.sqrMagnitude > 0.01f ? forwardDir.normalized : transform.forward) * 3.8f + Vector3.up * 0.4f;
        BeginNonFatalAnimatedFall(
            ragdollDelay: animatedFallToRagdollDelay,
            groundDuration: nonKickKnockdownDuration,
            impulse: push,
            hitPoint: transform.position + Vector3.up * 0.6f);
    }

    private void SchedulePendingRagdoll(float delay, bool isFatal, float groundDuration, Vector3 impulse, Vector3 hitPoint)
    {
        _pendingRagdollActive = true;
        _pendingRagdollIsFatal = isFatal;
        _pendingRagdollTimer = Mathf.Max(0.05f, delay);
        _pendingRagdollDuration = groundDuration;
        _pendingRagdollImpulse = impulse;
        _pendingRagdollHitPoint = hitPoint;
    }

    public DamageResult TakeDamage(DamageInfo info)
    {
        if (_isDead || info.amount <= 0f)
        {
            return default;
        }

        if (!isImmortal)
        {
            _currentHealth -= info.amount;
        }
        else
        {
            _currentHealth = Mathf.Max(1f, maxHealth);
        }
        _recentStaggerDamage += info.amount;
        SyncHealthBarRegistration();

        if (_visual != null)
        {
            _visual.SpawnHitSparks(
                info.hitPoint,
                info.hitNormal,
                info.isHeadshot,
                info.hitDirection,
                info.weaponId,
                !isImmortal && _currentHealth <= 0f);
        }

        bool isAlreadyDowned = _ragdoll != null && _ragdoll.IsDownedInRagdoll;
        bool isKick = info.weaponId == PlayerKickController.KickWeaponId || info.weaponId == PlayerKickController.KickHazardWeaponId;

        if (!isKick)
        {
            Transform woundBone = _ragdoll != null
                ? _ragdoll.ResolveVisualBoneForHit(info.hitBoneBody, info.hitBoneName, info.hitPoint)
                : transform;
            EnemyBloodVFXSystem.EnsureInstance().SpawnBodyBulletWound(gameObject, woundBone, info.hitPoint, info.hitNormal);
        }

        if (enableBulletSpecialFallReactions && !isAlreadyDowned && !IsInPendingSpecialFall && info.hitZone == EnemyHitZone.Groin)
        {
            if (Random.value <= groinReactionChance)
            {
                bool shouldBeFatal = !isImmortal && (_currentHealth <= 0f || HealthNormalized <= groinFatalHealthThreshold || isKick);
                if (shouldBeFatal)
                {
                    _currentHealth = 0f;
                    bool healedGroin = HandleDeath(info, overrideDeathType: 3);
                    return new DamageResult
                    {
                        didHit = true,
                        isHeadshot = info.isHeadshot,
                        killed = true,
                        healedPlayer = healedGroin,
                        appliedDamage = info.amount,
                        hitPoint = info.hitPoint
                    };
                }

                _nextSpecialReactionTime = Time.time + specialReactionCooldown;
                _ai?.SetExternalLock(true);
                _visual?.TriggerGroinHit();
                Vector3 groinPush = ComputeImpulseVelocity(info, 2.8f);
                BeginNonFatalAnimatedFall(groinToRagdollDelay, groinKnockdownDuration, groinPush, info.hitPoint);

                return new DamageResult
                {
                    didHit = true,
                    isHeadshot = info.isHeadshot,
                    killed = false,
                    appliedDamage = info.amount,
                    hitPoint = info.hitPoint
                };
            }
        }

        EnemyGoreSystem.GoreLimb severedLimb = EnemyGoreSystem.GoreLimb.None;
        bool forceFatalFromSever = false;
        bool wouldBeFatal = !isImmortal && _currentHealth <= 0f;
        if (_gore != null && _gore.EvaluateHitGore(info, wouldBeFatal, out severedLimb, out forceFatalFromSever))
        {
            _gore.SeverLimb(severedLimb, info.hitPoint, info.hitDirection, info.weaponId);
        }

        if (!isImmortal && (wouldBeFatal || forceFatalFromSever))
        {
            _currentHealth = 0f;
            bool healed = HandleDeath(info, -1, severedLimb);
            return new DamageResult
            {
                didHit = true,
                isHeadshot = info.isHeadshot,
                killed = true,
                healedPlayer = healed,
                appliedDamage = info.amount,
                hitPoint = info.hitPoint
            };
        }

        if (isAlreadyDowned)
        {
            Vector3 twitch = ComputeImpulseVelocity(info, 3.2f);
            _ragdoll.ApplyExternalImpulse(twitch, info.hitPoint);
            return new DamageResult
            {
                didHit = true,
                isHeadshot = info.isHeadshot,
                killed = false,
                appliedDamage = info.amount,
                hitPoint = info.hitPoint
            };
        }

        if (enableBulletSpecialFallReactions && !isKick && !IsInPendingSpecialFall && (_ragdoll == null || !_ragdoll.IsRagdolledOrRecovering) && Time.time >= _nextSpecialReactionTime)
        {
            if (info.hitZone == EnemyHitZone.Shoulder && Random.value <= shoulderFallChance)
            {
                _nextSpecialReactionTime = Time.time + specialReactionCooldown;
                _ai?.SetExternalLock(true);
                _visual?.TriggerShoulderFall();
                BeginNonFatalAnimatedFall(animatedFallToRagdollDelay, nonKickKnockdownDuration, ComputeImpulseVelocity(info, 4.5f), info.hitPoint);

                return new DamageResult
                {
                    didHit = true,
                    isHeadshot = info.isHeadshot,
                    killed = false,
                    appliedDamage = info.amount,
                    hitPoint = info.hitPoint
                };
            }

            if (info.hitZone == EnemyHitZone.Legs && Random.value <= legTripChance)
            {
                _nextSpecialReactionTime = Time.time + specialReactionCooldown;
                _ai?.SetExternalLock(true);
                _visual?.TriggerLegTrip();
                BeginNonFatalAnimatedFall(animatedFallToRagdollDelay, nonKickKnockdownDuration, ComputeImpulseVelocity(info, 4.0f), info.hitPoint);

                return new DamageResult
                {
                    didHit = true,
                    isHeadshot = info.isHeadshot,
                    killed = false,
                    appliedDamage = info.amount,
                    hitPoint = info.hitPoint
                };
            }
        }

        bool shouldStagger = _recentStaggerDamage >= staggerDamageThreshold;
        if (shouldStagger)
        {
            _recentStaggerDamage = 0f;
        }

        if (shouldStagger || (Time.time - _lastHitReactTime) >= hitReactMinInterval)
        {
            _lastHitReactTime = Time.time;
            int hitStyle = 0;
            if (_ai != null)
            {
                float spd = _ai.CurrentNormalizedSpeed;
                hitStyle = spd >= 0.70f ? 2 : (spd >= 0.15f ? 1 : 0);
            }
            if (_visual != null)
            {
                _visual.TriggerHitReact(hitStyle);
                _visual.TriggerProceduralHitFlinch(info.hitDirection, info.hitZone);
            }
        }

        _ai?.OnDamaged(info, shouldStagger);

        return new DamageResult
        {
            didHit = true,
            isHeadshot = info.isHeadshot,
            killed = false,
            appliedDamage = info.amount,
            hitPoint = info.hitPoint
        };
    }

    private Vector3 ComputeImpulseVelocity(DamageInfo info, float baseSpeed)
    {
        Vector3 dir = info.hitDirection.sqrMagnitude > 0.001f ? info.hitDirection.normalized : -transform.forward;
        dir.y = Mathf.Max(0.20f, dir.y + 0.25f);
        dir.Normalize();
        float forceScale = Mathf.Max(0.5f, info.impulseForce * 0.25f) * deathImpulseMultiplier;
        return dir * (baseSpeed * Mathf.Clamp(forceScale, 0.75f, 2.2f));
    }

    private bool HandleDeath(DamageInfo info, int overrideDeathType = -1, EnemyGoreSystem.GoreLimb severedLimb = EnemyGoreSystem.GoreLimb.None)
    {
        _isDead = true;
        CancelAnimatedFall();
        _pendingRagdollActive = false;

        Vector3 inheritedVel = _ai != null ? _ai.CurrentWorldVelocity : Vector3.zero;
        _ai?.OnDeath(info);

        bool hasRagdoll = _ragdoll != null && _ragdoll.HasRagdollSetup;
        bool isKickKill = info.weaponId == PlayerKickController.KickWeaponId || info.weaponId == PlayerKickController.KickHazardWeaponId;
        bool isShotgun = info.weaponId == 2;
        bool isFullBodyBlast = isKickKill || isShotgun;

        float baseSpeed = isKickKill ? 15.5f : (isShotgun ? 11.5f : (info.weaponId == 0 ? 5.2f : 6.8f));
        if (!isKickKill && info.isHeadshot) baseSpeed *= 1.22f;
        float impulseSpeed = baseSpeed * deathImpulseMultiplier;

        Vector3 knockDir = info.hitDirection.sqrMagnitude > 0.001f
            ? info.hitDirection.normalized
            : -transform.forward;
        if (isKickKill)
        {
            knockDir.y = Mathf.Max(0.24f, knockDir.y + 0.28f);
        }
        else
        {
            knockDir.y = Mathf.Clamp(knockDir.y + 0.04f, -0.35f, 0.25f);
        }
        knockDir.Normalize();
        Vector3 ragdollVel = knockDir * impulseSpeed;

        if (hasRagdoll)
        {
            // Ölüm anında hiç animasyon/donma beklemeden Frame 0'da fizik motorunu devreye al
            _ragdoll.EnterRagdollDead(
                ragdollVel,
                info.hitPoint,
                info.hitBoneBody,
                inheritedVel,
                info.hitZone,
                isFullBodyBlast);

            if (_gore != null && _gore.enableRdr2Agony && !isKickKill &&
                severedLimb != EnemyGoreSystem.GoreLimb.Head && !info.isHeadshot)
            {
                bool shouldAgony = severedLimb != EnemyGoreSystem.GoreLimb.None
                    || Random.value <= _gore.nonSeverBodyAgonyChance;
                if (shouldAgony)
                {
                    float minDur = Mathf.Min(_gore.agonyDurationRange.x, _gore.agonyDurationRange.y);
                    float maxDur = Mathf.Max(_gore.agonyDurationRange.x, _gore.agonyDurationRange.y);
                    _ragdoll.BeginAgonyBleedout(Random.Range(minDur, maxDur));
                }
            }
        }
        else
        {
            _visual?.TriggerDeath(0);

            foreach (Collider col in GetComponentsInChildren<Collider>(true))
            {
                col.gameObject.layer = 2;
            }
            foreach (EnemyHitbox hb in GetComponentsInChildren<EnemyHitbox>(true))
            {
                if (hb.isHeadshot)
                {
                    Collider headCol = hb.GetComponent<Collider>();
                    if (headCol != null) headCol.enabled = false;
                }
            }

            if (_agent != null && _agent.enabled)
            {
                if (_agent.isOnNavMesh)
                {
                    _agent.isStopped = true;
                }
                _agent.enabled = false;
            }

            if (_rb != null)
            {
                _rb.isKinematic = false;
                _rb.useGravity = true;
                _rb.constraints = RigidbodyConstraints.None;
                _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

                _rb.AddForce(ragdollVel, ForceMode.Impulse);

                Vector3 spinAxis = Vector3.Cross(Vector3.up, knockDir);
                if (spinAxis.sqrMagnitude < 0.01f) spinAxis = transform.right;
                _rb.AddTorque(spinAxis.normalized * (info.isHeadshot || isKickKill ? 11f : 7f), ForceMode.Impulse);
            }
        }

        // Slow-Mo enerji ödülü ve yakın mesafe can ödülü
        if (SlowMotionController.Instance != null)
        {
            float energyReward = info.isHeadshot ? slowMoEnergyOnHeadshotKill : slowMoEnergyOnKill;
            SlowMotionController.Instance.AddEnergy(energyReward);

            if ((info.isHeadshot || info.weaponId == 2 || isKickKill) && killHitstopDuration > 0.005f)
            {
                SlowMotionController.Instance.TriggerHitstop(killHitstopDuration);
            }
        }

        bool healed = false;
        if (enableCloseRangeHeal && Player1.Instance != null && !Player1.Instance.IsDead)
        {
            float distToPlayer = Vector3.Distance(transform.position, Player1.Instance.transform.position);
            if (distToPlayer <= closeRangeHealRadius)
            {
                Player1.Instance.Heal(closeRangeHealAmount);
                healed = true;
            }
        }

        EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
        if (blood != null && blood.enableBloodVfx)
        {
            Transform torso = _ragdoll != null && _ragdoll.hipsBone != null ? _ragdoll.hipsBone : transform;
            blood.SpawnCorpseBloodPool(torso, transform.position);
        }

        if (corpseLifetime > 0.05f && !GoreTestArenaController.IsArenaPersistenceActive)
        {
            Destroy(gameObject, corpseLifetime);
        }
        SyncHealthBarRegistration();
        return healed;
    }

    private static void DrawAllWorldHealthBars()
    {
        if (s_HealthBarEntries.Count == 0)
        {
            if (s_HealthBarRelay != null) s_HealthBarRelay.SetActive(false);
            return;
        }

        if (Event.current.type != EventType.Repaint)
            return;

        if (Cursor.lockState != CursorLockMode.Locked
            || EnemyArenaSpawnerUI.IsMenuOpen
            || RifleAnimationTweakUI.IsMenuOpen
            || WeaponSwaySystem.IsMenuOpen
            || WeaponVFXManager.IsMenuOpen
            || AudioTweakUI.IsMenuOpen)
            return;

        if (s_CachedMainCam == null || !s_CachedMainCam.isActiveAndEnabled)
        {
            s_CachedMainCam = Camera.main;
            if (s_CachedMainCam == null && CameraShake.Instance != null)
            {
                s_CachedMainCam = CameraShake.Instance.GetComponent<Camera>();
            }
        }
        if (s_CachedMainCam == null) return;

        Color prev = GUI.color;
        Texture2D tex = Texture2D.whiteTexture;
        const float w = 46f;
        const float h = 5f;
        Color bgCol = new Color(0.05f, 0.05f, 0.08f, 0.80f);
        Color fillCol = new Color(0.92f, 0.20f, 0.20f, 0.95f);

        for (int i = s_HealthBarEntries.Count - 1; i >= 0; i--)
        {
            EnemyHealth eh = s_HealthBarEntries[i];
            if (eh == null || !eh.showWorldHealthBar || eh._isDead || eh._currentHealth >= eh.maxHealth - 0.01f)
            {
                if (eh != null) eh._registeredForHealthBar = false;
                s_HealthBarEntries.RemoveAt(i);
                continue;
            }

            Vector3 anchorPos = eh._ragdoll != null ? eh._ragdoll.GetRagdollWorldPosition() : eh.transform.position;
            float heightOffset = (eh._ragdoll != null && eh._ragdoll.IsDownedInRagdoll) ? 0.95f : 2.3f;
            Vector3 worldTop = anchorPos + Vector3.up * heightOffset;
            Vector3 screenPos = s_CachedMainCam.WorldToScreenPoint(worldTop);
            if (screenPos.z <= 0.1f || screenPos.z > 35f)
                continue;

            float guiX = screenPos.x;
            float guiY = Screen.height - screenPos.y;
            float bgX = guiX - w * 0.5f;

            GUI.color = bgCol;
            GUI.DrawTexture(new Rect(bgX - 1f, guiY - 1f, w + 2f, h + 2f), tex);

            GUI.color = fillCol;
            GUI.DrawTexture(new Rect(bgX, guiY, w * eh.HealthNormalized, h), tex);
        }

        GUI.color = prev;
        if (s_HealthBarEntries.Count == 0 && s_HealthBarRelay != null)
        {
            s_HealthBarRelay.SetActive(false);
        }
    }
}
