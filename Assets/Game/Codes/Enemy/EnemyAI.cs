using UnityEngine;
using UnityEngine.AI;

public enum EnemyArchetype
{
    Rusher = 0,     // Üstüne koşan, yanlardan saran ve hamle atan yakın dövüşçü
    Shooter = 1,    // Mesafe koruyan, strafe yapan ve uyarı verip mermi atan nişancı
    Skirmisher = 2  // Yana atılmalı (dash) seri 3'lü atış yapan hızlı akıncı
}

public enum EnemyState
{
    Idle,
    Chase,
    CombatMove,
    Telegraph,
    Attack,
    Stagger,
    KnockedDown,
    Dead
}

/// <summary>
/// Hızlı tempolu Movement-Shooter (Kayma + Slow-Mo + Parkur uyumlu) Düşman Yapay Zekası.
/// NavMesh hazır olduğunda NavMeshAgent ile gezinir, NavMesh yoksa zemin takipli yedek sürüşle hatasız çalışır.
/// </summary>
[DisallowMultipleComponent]
public class EnemyAI : MonoBehaviour
{
    [Header("=== ARKETİP & ALGILAMA ===")]
    public EnemyArchetype archetype = EnemyArchetype.Rusher;
    public float sightRange = 34f;
    [Range(60f, 360f)]
    public float sightAngle = 150f;
    public Transform eyePoint;
    public Transform fireMuzzle;

    [Header("=== HAREKET & MESAFE ===")]
    public float moveSpeed = 9.5f;
    public float turnSpeed = 12f;
    public float preferredRange = 2.0f;
    public float retreatRange = 0f;
    public float attackRange = 4.2f;
    public float separationWeight = 1.6f;

    [Header("=== SALDIRI & TELEGRAPH ===")]
    public float telegraphDuration = 0.28f;
    public float attackCooldown = 1.0f;
    public Color telegraphColor = new Color(1f, 0.22f, 0.14f, 1f);

    [Header("=== YAKIN DÖVÜŞ (RUSHER) ===")]
    public float meleeDamage = 18f;
    public float lungeSpeed = 18f;
    public float lungeDuration = 0.24f;
    public float meleeHitRadius = 2.45f;

    [Header("=== MENZİLLİ ATIS (SHOOTER / SKIRMISHER) ===")]
    public float projectileDamage = 14f;
    public float projectileSpeed = 30f;
    public int burstCount = 1;
    public float burstInterval = 0.12f;
    public float dashCooldown = 3.2f;
    public float dashSpeed = 18f;

    [Header("=== SENDELEME & DİKKAT ===")]
    public float staggerDuration = 0.30f;
    public float lostSightMemoryTime = 8.0f;

    [Header("=== SAKARLIK (CLUMSY TRIP) ===")]
    [Tooltip("Tam hız koşarken kendiliğinden ayağının takılıp düşme olasılığı (saniyede yoklama)")]
    [Range(0f, 1f)]
    public float clumsySprintTripChance = 0f;

    [Tooltip("Yerdeki baygın/ölü düşman veya fırlatılan prop üstünden koşarken takılma olasılığı")]
    [Range(0f, 1f)]
    public float obstacleTripChance = 0f;

    [Tooltip("İki sakarlık düşüşü arasındaki minimum bekleme süresi (sn)")]
    public float clumsyTripCooldown = 6.5f;

    [Header("=== ANİMASYON & ATEŞ SINIRLARI ===")]
    public bool blockFireWhileDownedOrGettingUp = true;
    public bool blockMoveWhileGettingUp = true;
    public bool blockFireDuringHitReact = true;
    public bool cancelBurstOnInterrupt = true;
    public bool stopMovingToFire = false;
    public float postGetUpFireDelay = 1.2f;
    public float postGetUpMoveDelay = 0.35f;
    public float postStaggerFireDelay = 0.45f;
    public float attackCooldownScale = 1.0f;

    public EnemyState CurrentState => _state;
    public float CurrentNormalizedSpeed => _currentNormalizedSpeed;
    public Vector3 CurrentWorldVelocity => _currentWorldVelocity;
    public bool IsKnockedDown => _state == EnemyState.KnockedDown;
    public float FireBlockedRemaining => Mathf.Max(0f, _fireBlockedUntilTime - Time.time);
    public bool IsPoseStudioFrozen => _poseStudioFrozen;

    private EnemyState _state = EnemyState.Idle;
    private bool _poseStudioFrozen = false;
    private NavMeshAgent _agent;
    private EnemyHealth _health;
    private EnemyVisualBridge _visual;
    private EnemyRagdollController _ragdoll;

    private Transform _targetPlayer;
    private Vector3 _lastKnownPlayerPos;
    private float _lastSeenTime = -100f;
    private float _stateTimer = 0f;
    private float _nextAttackAllowedTime = 0f;
    private float _nextDashAllowedTime = 0f;
    private float _staggerTimer = 0f;
    private float _fireBlockedUntilTime = 0f;
    private float _moveBlockedUntilTime = 0f;
    private float _currentNormalizedSpeed = 0f;
    private Vector3 _prevWorldPos;
    private Vector3 _currentWorldVelocity = Vector3.zero;
    private float _nextClumsyTripTime = 2.0f;
    private float _clumsyRollTimer = 0f;
    private float _obstacleCheckTimer = 0f;
    private Vector3 _kickKnockbackVel = Vector3.zero;
    private float _kickKnockbackTimer = 0f;
    private bool _kickWallSlamAvailable = false;

    private int _flankSign = 1;
    private float _flankFlipTimer = 2.0f;
    private Vector3 _dashDirection = Vector3.right;
    private float _dashActiveTimer = 0f;

    // Lunge / Burst çalışma durumu
    private Vector3 _lungeDirection = Vector3.forward;
    private bool _lungeDealtDamage = false;
    private int _burstShotsRemaining = 0;
    private float _burstTimer = 0f;

    private float _navRepathTimer = 0f;
    private float _resolvePlayerRetryTimer = 0f;
    private Rigidbody _targetPlayerRb;
    private Camera _cachedMainCam;
    private float _bloodStepDistAccum = 0f;
    private readonly RaycastHit[] _losHitBuffer = new RaycastHit[12];
    private readonly RaycastHit[] _groundHitBuffer = new RaycastHit[8];
    private readonly Collider[] _tripOverlapBuffer = new Collider[12];

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _health = GetComponent<EnemyHealth>();
        _visual = GetComponent<EnemyVisualBridge>();
        _ragdoll = GetComponent<EnemyRagdollController>();
        _flankSign = (Random.value > 0.5f) ? 1 : -1;
        _flankFlipTimer = Random.Range(1.4f, 3.0f);
        _clumsyRollTimer = Random.Range(0.4f, 1.0f);
        _navRepathTimer = Random.Range(0f, 0.14f);
    }

    private void Start()
    {
        EnemyCombatManager.Instance?.Register(this);
        if (_agent != null && _agent.enabled)
        {
            _agent.updateRotation = false;
            _agent.speed = moveSpeed;
        }
        ResolveTargetPlayer();
        _prevWorldPos = transform.position;
    }

    private void OnDestroy()
    {
        EnemyCombatManager.Instance?.Unregister(this);
    }

    public void ApplyArchetypePreset(EnemyArchetype type)
    {
        archetype = type;
        if (_health == null) _health = GetComponent<EnemyHealth>();
        if (_agent == null) _agent = GetComponent<NavMeshAgent>();

        switch (type)
        {
            case EnemyArchetype.Rusher:
                moveSpeed = 9.5f;
                preferredRange = 1.9f;
                retreatRange = 0f;
                attackRange = 4.3f;
                telegraphDuration = 0.28f;
                attackCooldown = 0.95f;
                meleeDamage = 18f;
                lungeSpeed = 18f;
                burstCount = 0;
                telegraphColor = new Color(1f, 0.16f, 0.12f, 1f);
                _health?.InitializeHealth(90f);
                break;

            case EnemyArchetype.Shooter:
                moveSpeed = 7.2f;
                preferredRange = 14.5f;
                retreatRange = 6.5f;
                attackRange = 26f;
                telegraphDuration = 0.38f;
                attackCooldown = 1.45f;
                projectileDamage = 14f;
                projectileSpeed = 30f;
                burstCount = 1;
                burstInterval = 0.12f;
                telegraphColor = new Color(1f, 0.62f, 0.12f, 1f);
                _health?.InitializeHealth(85f);
                break;

            case EnemyArchetype.Skirmisher:
                moveSpeed = 11.4f;
                preferredRange = 10.5f;
                retreatRange = 5.0f;
                attackRange = 23f;
                telegraphDuration = 0.26f;
                attackCooldown = 1.15f;
                projectileDamage = 10f;
                projectileSpeed = 34f;
                burstCount = 3;
                burstInterval = 0.11f;
                dashCooldown = 3.0f;
                dashSpeed = 19f;
                telegraphColor = new Color(0.75f, 0.28f, 1f, 1f);
                _health?.InitializeHealth(75f);
                break;
        }

        if (_agent != null && _agent.enabled)
        {
            _agent.speed = moveSpeed;
        }

        if (_visual == null) _visual = GetComponent<EnemyVisualBridge>();
        _visual?.SetCombatStance(type != EnemyArchetype.Rusher, false);
    }

    public bool CanAttackNow()
    {
        if (_state == EnemyState.Dead || _state == EnemyState.KnockedDown || _state == EnemyState.Stagger)
            return false;
        if (_health != null && (_health.IsDead || _health.IsInPendingSpecialFall))
            return false;
        if (blockFireWhileDownedOrGettingUp)
        {
            if (_ragdoll != null && _ragdoll.IsRagdolledOrRecovering) return false;
            if (_visual != null && _visual.IsPlayingBlockingFullBodyAnim()) return false;
        }
        if (blockFireDuringHitReact && _visual != null && _visual.IsPlayingHitReactAnim())
            return false;
        if (Time.time < _fireBlockedUntilTime)
            return false;
        return true;
    }

    private void CancelActiveAttack()
    {
        _burstShotsRemaining = 0;
        _burstTimer = 0f;
        _lungeDealtDamage = true;
        _visual?.SetTelegraph(false, telegraphColor);
    }

    public void NotifyFinishedGetUp(float fireDelay, float moveDelay)
    {
        if (_state == EnemyState.Dead) return;
        _fireBlockedUntilTime = Mathf.Max(_fireBlockedUntilTime, Time.time + Mathf.Max(0f, fireDelay));
        _moveBlockedUntilTime = Mathf.Max(_moveBlockedUntilTime, Time.time + Mathf.Max(0f, moveDelay));
        CancelActiveAttack();
        if (_state == EnemyState.KnockedDown)
        {
            TransitionTo(EnemyState.CombatMove);
        }
    }

    public void SetExternalLock(bool locked)
    {
        if (_state == EnemyState.Dead) return;

        if (locked)
        {
            _state = EnemyState.KnockedDown;
            _stateTimer = 0f;
            _kickKnockbackVel = Vector3.zero;
            _kickKnockbackTimer = 0f;
            _kickWallSlamAvailable = false;
            _currentNormalizedSpeed = 0f;
            CancelActiveAttack();
            StopAgentPath();
            _visual?.SetCombatStance(archetype != EnemyArchetype.Rusher, false);
            _visual?.SetLocomotion(0f, 0f, 0f);
        }
        else if (_state == EnemyState.KnockedDown)
        {
            NotifyFinishedGetUp(postGetUpFireDelay, postGetUpMoveDelay);
        }
    }

    public void SetPoseStudioFrozen(bool frozen)
    {
        _poseStudioFrozen = frozen;
        if (frozen)
        {
            CancelActiveAttack();
            StopAgentPath();
            _currentNormalizedSpeed = 0f;
            _kickKnockbackTimer = 0f;
            _kickKnockbackVel = Vector3.zero;
        }
        else
        {
            _visual?.SetPoseStudioOverride(false);
        }
    }

    public void FireStudioTestBullet()
    {
        Vector3 muzzlePos = fireMuzzle != null
            ? fireMuzzle.position
            : (transform.position + Vector3.up * 1.35f + transform.forward * 0.6f);
        Vector3 shootDir = fireMuzzle != null ? fireMuzzle.forward : transform.forward;
        if (shootDir.sqrMagnitude < 0.001f) shootDir = transform.forward;

        EnemyProjectile.Spawn(muzzlePos, shootDir.normalized, 22f, 0f, new Color(0.2f, 1f, 0.85f, 1f), transform);
        if (_visual != null && archetype != EnemyArchetype.Rusher)
        {
            _visual.SetCombatStance(true, true);
        }
    }

    public void TriggerClumsyTrip()
    {
        if (_poseStudioFrozen || _state == EnemyState.Dead || _state == EnemyState.KnockedDown) return;
        _nextClumsyTripTime = Time.time + clumsyTripCooldown;
        _health?.TriggerExternalTripFall(transform.forward);
    }

    public void AlertToPosition(Vector3 worldPos)
    {
        if (_poseStudioFrozen || _state == EnemyState.Dead || _state == EnemyState.KnockedDown) return;
        _lastKnownPlayerPos = worldPos;
        _lastSeenTime = Time.time;
        if (_state == EnemyState.Idle)
        {
            TransitionTo(EnemyState.Chase);
        }
    }

    public void OnDamaged(DamageInfo info, bool triggerStagger)
    {
        if (_poseStudioFrozen || _state == EnemyState.Dead || _state == EnemyState.KnockedDown) return;

        if (_targetPlayer == null) ResolveTargetPlayer();
        if (_targetPlayer != null)
        {
            _lastKnownPlayerPos = _targetPlayer.position;
            _lastSeenTime = Time.time;
        }

        if (triggerStagger)
        {
            _staggerTimer = Mathf.Max(_staggerTimer, staggerDuration);
            _fireBlockedUntilTime = Mathf.Max(_fireBlockedUntilTime, Time.time + staggerDuration + postStaggerFireDelay);
            if (cancelBurstOnInterrupt)
            {
                CancelActiveAttack();
            }
            else
            {
                _visual?.SetTelegraph(false, telegraphColor);
            }
            TransitionTo(EnemyState.Stagger);
        }
        else if (_state == EnemyState.Idle)
        {
            TransitionTo(EnemyState.Chase);
        }
    }

    public void ApplyKickKnockback(Vector3 direction, float initialSpeed, float staggerDuration)
    {
        if (_poseStudioFrozen || _state == EnemyState.Dead || (_health != null && _health.IsDead)) return;

        if (_ragdoll == null) _ragdoll = GetComponent<EnemyRagdollController>();
        if (_ragdoll != null && _ragdoll.HasRagdollSetup)
        {
            _health?.CancelAnimatedFall();

            Vector3 launchDir = direction.sqrMagnitude > 0.001f ? direction.normalized : -transform.forward;
            launchDir.y = Mathf.Max(0.18f, launchDir.y + 0.16f);
            launchDir.Normalize();

            float groundSec = Mathf.Max(1.8f, staggerDuration);
            _ragdoll.EnterRagdollKnockdown(launchDir * Mathf.Max(4f, initialSpeed), transform.position + Vector3.up * 0.9f, groundSec, enableWallSlam: true);
            return;
        }

        Vector3 horiz = new Vector3(direction.x, 0f, direction.z);
        if (horiz.sqrMagnitude < 0.001f) horiz = -transform.forward;
        horiz.Normalize();

        _kickKnockbackVel = horiz * Mathf.Max(2f, initialSpeed);
        _kickKnockbackTimer = Mathf.Clamp(staggerDuration * 0.72f, 0.20f, 0.85f);
        _kickWallSlamAvailable = true;

        _staggerTimer = Mathf.Max(_staggerTimer, Mathf.Max(0.25f, staggerDuration));
        if (_state != EnemyState.Stagger)
        {
            TransitionTo(EnemyState.Stagger);
        }
    }

    public void OnDeath(DamageInfo info)
    {
        _state = EnemyState.Dead;
        _kickKnockbackVel = Vector3.zero;
        _kickKnockbackTimer = 0f;
        _kickWallSlamAvailable = false;
        _visual?.SetTelegraph(false, telegraphColor);
        EnemyCombatManager.Instance?.Unregister(this);
    }

    private void Update()
    {
        if (_state == EnemyState.Dead || _state == EnemyState.KnockedDown || Time.timeScale <= 0.0001f)
        {
            _prevWorldPos = transform.position;
            _currentWorldVelocity = Vector3.zero;
            return;
        }

        if (_poseStudioFrozen)
        {
            StopAgentPath();
            _prevWorldPos = transform.position;
            _currentWorldVelocity = Vector3.zero;
            return;
        }

        if ((_ragdoll != null && _ragdoll.IsRagdolledOrRecovering) || (_health != null && _health.IsInPendingSpecialFall))
        {
            CancelActiveAttack();
            StopAgentPath();
            _prevWorldPos = transform.position;
            _currentWorldVelocity = Vector3.zero;
            return;
        }

        if (_targetPlayer == null)
        {
            _resolvePlayerRetryTimer -= Time.deltaTime;
            if (_resolvePlayerRetryTimer <= 0f)
            {
                _resolvePlayerRetryTimer = 0.5f;
                ResolveTargetPlayer();
            }
        }

        if (_targetPlayer == null || (Player1.Instance != null && Player1.Instance.IsDead))
        {
            if (_state != EnemyState.Idle)
            {
                _visual?.SetTelegraph(false, telegraphColor);
                TransitionTo(EnemyState.Idle);
            }
            StopAgentPath();
            PushLocomotionToVisual(Vector3.zero, 0f, false);
            _prevWorldPos = transform.position;
            _currentWorldVelocity = Vector3.zero;
            return;
        }

        float dt = Time.deltaTime;
        UpdateFlankTimer(dt);

        bool hasLOS = CanSeePlayer(out float distToPlayer);
        if (hasLOS)
        {
            _lastKnownPlayerPos = _targetPlayer.position;
            _lastSeenTime = Time.time;
        }

        switch (_state)
        {
            case EnemyState.Idle:
                UpdateIdle(hasLOS);
                break;
            case EnemyState.Chase:
                UpdateChase(hasLOS, distToPlayer, dt);
                break;
            case EnemyState.CombatMove:
                UpdateCombatMove(hasLOS, distToPlayer, dt);
                break;
            case EnemyState.Telegraph:
                UpdateTelegraph(hasLOS, distToPlayer, dt);
                break;
            case EnemyState.Attack:
                UpdateAttack(hasLOS, distToPlayer, dt);
                break;
            case EnemyState.Stagger:
                UpdateStagger(dt);
                break;
        }

        Vector3 moveDelta = transform.position - _prevWorldPos;
        Vector3 instantVel = moveDelta / Mathf.Max(0.0001f, dt);
        instantVel = Vector3.ClampMagnitude(instantVel, 14f);
        _currentWorldVelocity = Vector3.Lerp(_currentWorldVelocity, instantVel, Mathf.Clamp01(dt * 18f));
        _prevWorldPos = transform.position;

        if (_state != EnemyState.Idle && _state != EnemyState.Stagger)
        {
            float flatStep = new Vector2(moveDelta.x, moveDelta.z).magnitude;
            if (flatStep > 0.001f && flatStep < 2.0f)
            {
                _bloodStepDistAccum += flatStep;
                if (_bloodStepDistAccum >= 0.85f)
                {
                    _bloodStepDistAccum = 0f;
                    if (EnemyBloodVFXSystem.Instance != null && EnemyBloodVFXSystem.Instance.enableEnemyBloodyFootprints)
                    {
                        EnemyBloodVFXSystem.Instance.NotifyEnemyFootstep(GetInstanceID(), transform.position, transform.forward);
                    }
                }
            }
        }
    }

    private void PushLocomotionToVisual(Vector3 worldMoveDir, float speedRatio, bool isAiming)
    {
        _currentNormalizedSpeed = Mathf.Clamp01(speedRatio);
        Vector3 flatDir = worldMoveDir;
        flatDir.y = 0f;
        if (flatDir.sqrMagnitude > 0.0001f)
        {
            flatDir.Normalize();
        }
        else
        {
            flatDir = Vector3.zero;
        }

        float moveX = Vector3.Dot(flatDir, transform.right) * _currentNormalizedSpeed;
        float moveY = Vector3.Dot(flatDir, transform.forward) * _currentNormalizedSpeed;
        _visual?.SetCombatStance(archetype != EnemyArchetype.Rusher, isAiming);
        _visual?.SetLocomotion(moveX, moveY, _currentNormalizedSpeed);
    }

    private void CheckClumsyTrip(float speedRatio, float dt)
    {
        if (obstacleTripChance <= 0f && clumsySprintTripChance <= 0f) return;
        if (speedRatio < 0.80f || Time.time < _nextClumsyTripTime) return;
        if (_health != null && (_health.IsDead || _health.IsInPendingSpecialFall)) return;

        if (obstacleTripChance > 0f)
        {
            _obstacleCheckTimer -= dt;
            if (_obstacleCheckTimer <= 0f)
            {
                _obstacleCheckTimer = 0.25f;
                Vector3 probePos = transform.position + transform.forward * 0.72f + Vector3.up * 0.35f;
                int hits = Physics.OverlapSphereNonAlloc(probePos, 0.75f, _tripOverlapBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hits; i++)
                {
                    Collider col = _tripOverlapBuffer[i];
                    if (col == null) continue;
                    if (col.transform == transform || col.transform.IsChildOf(transform)) continue;

                    bool hazardProp = col.GetComponentInParent<KickedPropHazard>() != null;
                    EnemyRagdollController otherRag = col.GetComponentInParent<EnemyRagdollController>();
                    bool downedEnemy = otherRag != null && (otherRag.IsDownedInRagdoll || otherRag.IsDeadRagdoll);

                    if (hazardProp || downedEnemy)
                    {
                        if (Random.value <= obstacleTripChance)
                        {
                            TriggerClumsyTrip();
                            return;
                        }
                        _nextClumsyTripTime = Time.time + 1.5f;
                        break;
                    }
                }
            }
        }

        if (clumsySprintTripChance > 0f)
        {
            _clumsyRollTimer -= dt;
            if (_clumsyRollTimer <= 0f)
            {
                _clumsyRollTimer = 1.0f;
                if (Random.value <= clumsySprintTripChance)
                {
                    TriggerClumsyTrip();
                }
            }
        }
    }

    private void TransitionTo(EnemyState next)
    {
        if (_state == EnemyState.Dead) return;
        _state = next;
        _stateTimer = 0f;

        if (next == EnemyState.Telegraph)
        {
            _visual?.SetTelegraph(true, telegraphColor);
        }
        else
        {
            _visual?.SetTelegraph(false, telegraphColor);
        }
    }

    private void UpdateFlankTimer(float dt)
    {
        _flankFlipTimer -= dt;
        if (_flankFlipTimer <= 0f)
        {
            _flankFlipTimer = Random.Range(1.4f, 3.0f);
            _flankSign = (Random.value > 0.5f) ? 1 : -1;
        }
    }

    private void UpdateIdle(bool hasLOS)
    {
        StopAgentPath();
        PushLocomotionToVisual(Vector3.zero, 0f, false);

        if (hasLOS)
        {
            TransitionTo(EnemyState.CombatMove);
        }
    }

    private void UpdateChase(bool hasLOS, float distToPlayer, float dt)
    {
        FacePosition(_lastKnownPlayerPos, dt);

        if (hasLOS && archetype != EnemyArchetype.Rusher &&
            distToPlayer <= attackRange && Time.time >= _nextAttackAllowedTime && CanAttackNow())
        {
            TransitionTo(EnemyState.Telegraph);
            return;
        }

        if (hasLOS && distToPlayer <= attackRange * 1.15f)
        {
            TransitionTo(EnemyState.CombatMove);
            return;
        }

        if (!hasLOS && Time.time - _lastSeenTime > lostSightMemoryTime)
        {
            TransitionTo(EnemyState.Idle);
            return;
        }

        Vector3 targetPoint = hasLOS ? _targetPlayer.position : _lastKnownPlayerPos;
        if (hasLOS && distToPlayer < 16f)
        {
            Vector3 toPlayer = (_targetPlayer.position - transform.position);
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.1f)
            {
                Vector3 right = Vector3.Cross(Vector3.up, toPlayer.normalized);
                targetPoint += right * (_flankSign * 2.2f);
            }
        }

        MoveTowardDestination(targetPoint, moveSpeed, dt);
        Vector3 chaseDir = targetPoint - transform.position;
        PushLocomotionToVisual(chaseDir, 1f, hasLOS);
        CheckClumsyTrip(1f, dt);
    }

    private void UpdateCombatMove(bool hasLOS, float distToPlayer, float dt)
    {
        if (!hasLOS)
        {
            TransitionTo(EnemyState.Chase);
            return;
        }

        FacePosition(_targetPlayer.position, dt);

        // Saldırı başlatma kontrolü
        if (distToPlayer <= attackRange && Time.time >= _nextAttackAllowedTime && CanAttackNow())
        {
            TransitionTo(EnemyState.Telegraph);
            return;
        }

        if (archetype == EnemyArchetype.Rusher)
        {
            if (IsLocomotionBlocked())
            {
                StopAgentPath();
                PushLocomotionToVisual(Vector3.zero, 0f, false);
                return;
            }

            Vector3 toPlayerFlat = _targetPlayer.position - transform.position;
            toPlayerFlat.y = 0f;
            Vector3 dirToPlayer = toPlayerFlat.sqrMagnitude > 0.001f ? toPlayerFlat.normalized : transform.forward;
            Vector3 sideDir = Vector3.Cross(Vector3.up, dirToPlayer) * _flankSign;
            Vector3 moveDir = (dirToPlayer + sideDir * 0.35f).normalized;

            StepDirectVector(moveDir, moveSpeed, dt);
            PushLocomotionToVisual(moveDir, 1f, true);
            CheckClumsyTrip(1f, dt);
            return;
        }

        UpdateRangedLocomotion(hasLOS, distToPlayer, dt);
    }

    private bool IsLocomotionBlocked()
    {
        return Time.time < _moveBlockedUntilTime ||
               (blockMoveWhileGettingUp && _visual != null && _visual.IsPlayingBlockingFullBodyAnim());
    }

    private void UpdateRangedLocomotion(bool hasLOS, float distToPlayer, float dt)
    {
        if (IsLocomotionBlocked())
        {
            StopAgentPath();
            PushLocomotionToVisual(Vector3.zero, 0f, false);
            return;
        }

        if (!hasLOS || _targetPlayer == null)
        {
            MoveTowardDestination(_lastKnownPlayerPos, moveSpeed, dt);
            PushLocomotionToVisual(_lastKnownPlayerPos - transform.position, 1f, true);
            CheckClumsyTrip(1f, dt);
            return;
        }

        // Skirmisher yan atılım (Dash) tetikleme
        if (archetype == EnemyArchetype.Skirmisher && _dashActiveTimer <= 0f && Time.time >= _nextDashAllowedTime)
        {
            _nextDashAllowedTime = Time.time + dashCooldown;
            _dashActiveTimer = 0.24f;
            Vector3 toP = (_targetPlayer.position - transform.position);
            toP.y = 0f;
            Vector3 right = toP.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, toP.normalized) : transform.right;
            _dashDirection = right * _flankSign;
            _flankSign = -_flankSign;
        }

        if (_dashActiveTimer > 0f)
        {
            _dashActiveTimer -= dt;
            StepDirectVector(_dashDirection, dashSpeed, dt);
            PushLocomotionToVisual(_dashDirection, 1f, true);
            return;
        }

        Vector3 toPlayerFlat = _targetPlayer.position - transform.position;
        toPlayerFlat.y = 0f;
        Vector3 dirToPlayer = toPlayerFlat.sqrMagnitude > 0.001f ? toPlayerFlat.normalized : transform.forward;
        Vector3 sideDir = Vector3.Cross(Vector3.up, dirToPlayer) * _flankSign;

        Vector3 moveDir;
        float desiredSpeed = moveSpeed;
        float speedRatio = 1f;

        if (retreatRange > 0.1f && distToPlayer < retreatRange)
        {
            moveDir = (-dirToPlayer + sideDir * 0.45f).normalized;
            desiredSpeed = moveSpeed * 0.85f;
            speedRatio = 0.72f;
        }
        else if (distToPlayer > preferredRange + 2.5f)
        {
            moveDir = (dirToPlayer + sideDir * 0.45f).normalized;
            speedRatio = 1f;
        }
        else
        {
            moveDir = sideDir;
            desiredSpeed = moveSpeed * 0.65f;
            speedRatio = 0.50f;
        }

        StepDirectVector(moveDir, desiredSpeed, dt);
        PushLocomotionToVisual(moveDir, speedRatio, true);
        CheckClumsyTrip(speedRatio, dt);
    }

    private void UpdateTelegraph(bool hasLOS, float distToPlayer, float dt)
    {
        if (!CanAttackNow())
        {
            CancelActiveAttack();
            TransitionTo(EnemyState.CombatMove);
            return;
        }

        _stateTimer += dt;
        FacePosition(_targetPlayer.position, dt * 1.35f);

        if (archetype == EnemyArchetype.Rusher || stopMovingToFire)
        {
            StopAgentPath();
            PushLocomotionToVisual(Vector3.zero, 0f, true);
        }
        else
        {
            UpdateRangedLocomotion(hasLOS, distToPlayer, dt);
        }

        if (_stateTimer >= telegraphDuration)
        {
            BeginAttack();
        }
    }

    private void BeginAttack()
    {
        if (!CanAttackNow())
        {
            CancelActiveAttack();
            TransitionTo(EnemyState.CombatMove);
            return;
        }

        TransitionTo(EnemyState.Attack);
        _visual?.TriggerAttack(archetype == EnemyArchetype.Rusher);

        if (archetype == EnemyArchetype.Rusher)
        {
            Vector3 toP = _targetPlayer.position - transform.position;
            toP.y = 0f;
            _lungeDirection = toP.sqrMagnitude > 0.001f ? toP.normalized : transform.forward;
            _lungeDealtDamage = false;
        }
        else
        {
            _burstShotsRemaining = Mathf.Max(1, burstCount);
            _burstTimer = 0f;
        }
    }

    private void UpdateAttack(bool hasLOS, float distToPlayer, float dt)
    {
        if (!CanAttackNow())
        {
            CancelActiveAttack();
            TransitionTo(EnemyState.CombatMove);
            return;
        }

        _stateTimer += dt;

        if (archetype == EnemyArchetype.Rusher)
        {
            StepDirectVector(_lungeDirection, lungeSpeed, dt);

            if (!_lungeDealtDamage)
            {
                Vector3 diff = _targetPlayer.position - transform.position;
                float horizDist = new Vector2(diff.x, diff.z).magnitude;
                float vertDist = Mathf.Abs(diff.y);

                if (horizDist <= meleeHitRadius && vertDist <= 2.3f)
                {
                    _lungeDealtDamage = true;
                    Player1.Instance?.TakeDamage(meleeDamage, _lungeDirection);
                }
            }

            if (_stateTimer >= lungeDuration)
            {
                _nextAttackAllowedTime = Time.time + attackCooldown * Mathf.Max(0.25f, attackCooldownScale);
                TransitionTo(EnemyState.CombatMove);
            }
            return;
        }

        FacePosition(_targetPlayer.position, dt);
        if (stopMovingToFire)
        {
            StopAgentPath();
            PushLocomotionToVisual(Vector3.zero, 0f, true);
        }
        else
        {
            UpdateRangedLocomotion(hasLOS, distToPlayer, dt);
        }

        _burstTimer -= dt;

        if (_burstShotsRemaining > 0 && _burstTimer <= 0f)
        {
            FireProjectileAtPlayer();
            _burstShotsRemaining--;
            _burstTimer = burstInterval;
        }

        if (_burstShotsRemaining <= 0 && _stateTimer >= 0.18f)
        {
            _nextAttackAllowedTime = Time.time + attackCooldown * Mathf.Max(0.25f, attackCooldownScale);
            TransitionTo(EnemyState.CombatMove);
        }
    }

    private void UpdateStagger(float dt)
    {
        StopAgentPath();
        _staggerTimer -= dt;
        _visual?.SetLocomotion(0f, 0f);

        if (_kickKnockbackTimer > 0f && _kickKnockbackVel.sqrMagnitude > 0.2f)
        {
            float knockSpeed = _kickKnockbackVel.magnitude;
            Vector3 knockDir = _kickKnockbackVel / knockSpeed;
            float stepDist = knockSpeed * dt;

            if (_kickWallSlamAvailable && knockSpeed >= 5.5f)
            {
                Vector3 probeOrigin = transform.position + Vector3.up * 0.9f;
                int hits = Physics.SphereCastNonAlloc(probeOrigin, 0.36f, knockDir, _losHitBuffer, stepDist + 0.32f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hits; i++)
                {
                    RaycastHit hit = _losHitBuffer[i];
                    if (hit.collider == null) continue;
                    if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform)) continue;
                    if (hit.collider.GetComponentInParent<Player1>() != null) continue;
                    if (hit.collider.GetComponentInParent<EnemyHealth>() != null) continue;
                    if (hit.collider.attachedRigidbody != null && !hit.collider.attachedRigidbody.isKinematic) continue;
                    if (Mathf.Abs(hit.normal.y) > 0.45f || Vector3.Dot(knockDir, hit.normal) > -0.30f) continue;

                    Vector3 impactPt = hit.distance > 0.0001f ? hit.point : (probeOrigin + knockDir * 0.36f);

                    _kickWallSlamAvailable = false;
                    _kickKnockbackVel = Vector3.zero;
                    _kickKnockbackTimer = 0f;

                    if (_health != null && !_health.IsDead)
                    {
                        DamageInfo slamInfo = new DamageInfo
                        {
                            amount = 32f,
                            hitPoint = impactPt,
                            hitNormal = hit.normal,
                            hitDirection = -hit.normal,
                            impulseForce = 6f,
                            weaponId = PlayerKickController.KickWeaponId,
                            isHeadshot = false,
                            instigator = Player1.Instance != null ? Player1.Instance.gameObject : null
                        };
                        DamageResult slamRes = _health.TakeDamage(slamInfo);
                        if (slamRes.didHit)
                        {
                            CombatFeedbackUI.Instance?.NotifyHit(false, slamRes.killed, slamRes.healedPlayer, PlayerKickController.KickWeaponId);
                        }
                        if (_state == EnemyState.Dead || _health.IsDead) return;
                    }
                    break;
                }
            }

            if (_kickKnockbackTimer > 0f && _kickKnockbackVel.sqrMagnitude > 0.2f)
            {
                StepDirectVector(knockDir, knockSpeed, dt);
                _kickKnockbackVel = Vector3.MoveTowards(_kickKnockbackVel, Vector3.zero, dt * 16f);
                _kickKnockbackTimer -= dt;
            }
        }

        if (_staggerTimer <= 0f)
        {
            _kickKnockbackVel = Vector3.zero;
            _kickKnockbackTimer = 0f;
            _kickWallSlamAvailable = false;
            TransitionTo(EnemyState.CombatMove);
        }
    }

    private void FireProjectileAtPlayer()
    {
        if (!CanAttackNow()) return;

        Vector3 chestOrigin = transform.position + Vector3.up * 1.25f;
        Vector3 muzzlePos = fireMuzzle != null
            ? fireMuzzle.position
            : (transform.position + Vector3.up * 1.35f + transform.forward * 0.6f);

        // Yakın mesafede veya duvar dibinde namlunun duvarın/oyuncunun arkasına taşmasını engelle
        Vector3 chestToMuzzle = muzzlePos - chestOrigin;
        float muzzleOffsetDist = chestToMuzzle.magnitude;
        if (muzzleOffsetDist > 0.05f && Physics.Raycast(chestOrigin, chestToMuzzle / muzzleOffsetDist, out RaycastHit muzzleWallHit, muzzleOffsetDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (muzzleWallHit.collider.transform != transform && !muzzleWallHit.collider.transform.IsChildOf(transform))
            {
                muzzlePos = chestOrigin + (chestToMuzzle / muzzleOffsetDist) * Mathf.Max(0.1f, muzzleWallHit.distance - 0.12f);
            }
        }

        if (_cachedMainCam == null || !_cachedMainCam.isActiveAndEnabled)
        {
            _cachedMainCam = Camera.main;
            if (_cachedMainCam == null && CameraShake.Instance != null)
            {
                _cachedMainCam = CameraShake.Instance.GetComponent<Camera>();
            }
        }
        Vector3 aimTarget = _targetPlayer.position + Vector3.up * 0.15f;
        if (_cachedMainCam != null && Player1.Instance != null && _targetPlayer.gameObject == Player1.Instance.gameObject)
        {
            aimTarget = _cachedMainCam.transform.position - Vector3.up * 0.25f;
        }

        // Oyuncu kayıyorsa düşman isabet tahmini zayıflar (hareket ödülü)
        bool evasiveMove = PlayerSlideController.IsSlidingActive;
        float dist = Vector3.Distance(muzzlePos, aimTarget);
        float travelTime = dist / Mathf.Max(5f, projectileSpeed);
        if (_targetPlayerRb == null) _targetPlayerRb = _targetPlayer.GetComponent<Rigidbody>();
        if (_targetPlayerRb != null)
        {
            float leadScale = evasiveMove ? 0.08f : 0.42f;
            aimTarget += _targetPlayerRb.linearVelocity * (travelTime * leadScale);
        }

        Vector3 toAim = aimTarget - muzzlePos;
        Vector3 shootDir = toAim.sqrMagnitude > 0.001f ? toAim.normalized : transform.forward;
        float spreadDeg = evasiveMove ? 7.0f : 3.2f;
        shootDir = Quaternion.Euler(
            Random.Range(-spreadDeg * 0.5f, spreadDeg * 0.5f),
            Random.Range(-spreadDeg, spreadDeg),
            0f) * shootDir;

        EnemyProjectile.Spawn(muzzlePos, shootDir, projectileSpeed, projectileDamage, telegraphColor, transform);
    }

    private void MoveTowardDestination(Vector3 worldDestination, float speed, float dt)
    {
        if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
        {
            _agent.isStopped = false;
            _agent.speed = speed;
            _navRepathTimer -= dt;
            if (_navRepathTimer <= 0f)
            {
                _navRepathTimer = 0.14f;
                _agent.SetDestination(worldDestination);
            }

            Vector3 sep = EnemyCombatManager.Instance != null
                ? EnemyCombatManager.Instance.GetSeparationVector(this)
                : Vector3.zero;
            if (sep.sqrMagnitude > 0.001f)
            {
                _agent.Move(sep * (separationWeight * dt));
            }
            return;
        }

        Vector3 dir = worldDestination - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.04f)
        {
            StepDirectVector(dir.normalized, speed, dt);
        }
    }

    private void StepDirectVector(Vector3 horizontalDir, float speed, float dt)
    {
        horizontalDir.y = 0f;
        if (horizontalDir.sqrMagnitude < 0.0001f) return;
        horizontalDir.Normalize();

        Vector3 sep = EnemyCombatManager.Instance != null
            ? EnemyCombatManager.Instance.GetSeparationVector(this)
            : Vector3.zero;

        Vector3 moveVec = (horizontalDir + sep * (separationWeight * 0.45f));
        moveVec.y = 0f;
        if (moveVec.sqrMagnitude > 1f) moveVec.Normalize();

        Vector3 displacement = moveVec * (speed * dt);

        if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
        {
            if (_agent.hasPath) _agent.ResetPath();
            _agent.Move(displacement);
            return;
        }

        transform.position += displacement;
        SnapToGroundFallback();
    }

    private void StopAgentPath()
    {
        if (_agent != null && _agent.enabled && _agent.isOnNavMesh && _agent.hasPath)
        {
            _agent.ResetPath();
        }
    }

    private void SnapToGroundFallback()
    {
        Vector3 rayOrigin = transform.position + Vector3.up * 1.4f;
        int hits = Physics.RaycastNonAlloc(rayOrigin, Vector3.down, _groundHitBuffer, 3.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float closest = float.MaxValue;
        bool found = false;
        float targetY = transform.position.y;

        for (int i = 0; i < hits; i++)
        {
            RaycastHit hit = _groundHitBuffer[i];
            if (hit.collider == null || hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.distance < closest)
            {
                closest = hit.distance;
                targetY = hit.point.y;
                found = true;
            }
        }

        if (found)
        {
            Vector3 p = transform.position;
            p.y = Mathf.Lerp(p.y, targetY, 0.45f);
            transform.position = p;
        }
    }

    private void FacePosition(Vector3 worldPos, float dt)
    {
        Vector3 lookDir = worldPos - transform.position;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude < 0.001f) return;

        Quaternion targetRot = Quaternion.LookRotation(lookDir);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnSpeed * dt));
    }

    private bool CanSeePlayer(out float distance)
    {
        distance = float.MaxValue;
        if (_targetPlayer == null) return false;

        Vector3 origin = eyePoint != null ? eyePoint.position : (transform.position + Vector3.up * 1.55f);
        Vector3 targetCenter = _targetPlayer.position + Vector3.up * 0.2f;
        Vector3 toTarget = targetCenter - origin;
        distance = toTarget.magnitude;

        if (distance < 0.001f) return true;
        if (distance > sightRange) return false;

        if (sightAngle < 359f && distance > 2.5f)
        {
            Vector3 flatForward = transform.forward;
            flatForward.y = 0f;
            Vector3 flatDir = toTarget;
            flatDir.y = 0f;
            if (flatDir.sqrMagnitude > 0.001f && Vector3.Angle(flatForward, flatDir) > sightAngle * 0.5f)
            {
                return false;
            }
        }

        int hitCount = Physics.RaycastNonAlloc(
            origin,
            toTarget.normalized,
            _losHitBuffer,
            distance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        Collider closestCol = null;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = _losHitBuffer[i];
            if (hit.collider == null || hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.collider.CompareTag("Enemy"))
            {
                EnemyHealth otherHealth = hit.collider.GetComponentInParent<EnemyHealth>();
                if (otherHealth != null && otherHealth.IsDead)
                    continue;
            }

            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                closestCol = hit.collider;
            }
        }

        if (closestCol == null) return true;
        return closestCol.transform == _targetPlayer || closestCol.transform.IsChildOf(_targetPlayer);
    }

    private void ResolveTargetPlayer()
    {
        if (Player1.Instance != null)
        {
            _targetPlayer = Player1.Instance.transform;
            _targetPlayerRb = Player1.Instance.GetComponent<Rigidbody>();
        }
        else
        {
            Player1 found = FindFirstObjectByType<Player1>();
            if (found != null)
            {
                _targetPlayer = found.transform;
                _targetPlayerRb = found.GetComponent<Rigidbody>();
            }
        }
    }
}
