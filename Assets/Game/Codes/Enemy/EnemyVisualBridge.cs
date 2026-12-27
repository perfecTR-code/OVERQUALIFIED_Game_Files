using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Düşman Görsel ve Animatör Köprüsü.
/// AI ve Sağlık kodu bu sınıfla konuşur; ileride Mixamo veya Asset Store'dan gelecek
/// herhangi bir Humanoid karakter modeli/Animator'ı kod değiştirmeden bağlanabilir.
/// </summary>
[DefaultExecutionOrder(-10)]
[DisallowMultipleComponent]
public class EnemyVisualBridge : MonoBehaviour
{
    [Header("=== ANİMATOR (OPSİYONEL — SONRADAN MODEL TAKILINCA OTOMATİK ÇALIŞIR) ===")]
    [Tooltip("İleride eklenecek Humanoid karakter Animator bileşeni (boşsa otomatik aranır)")]
    public Animator targetAnimator;

    [Tooltip("Tüfekli nişancı/akıncı mı (true) yoksa silahsız yakın dövüşçü Rusher mı (false)?")]
    public bool isArmedArchetype = false;

    [Tooltip("Üst gövde (UpperBody) katmanının tam vücut aksiyonlarda kapanma hızı")]
    public float upperLayerFadeSpeed = 12f;

    [Header("=== NİŞAN / ATEŞ ÜST GÖVDE DÜZELTME ===")]
    [Tooltip("RifleAim animasyonunda gövde sağa-sola yamuk bakıyorsa FBX export etmeden açı düzelt")]
    [Range(-90f, 90f)] public float aimSpineYawOffset = 0f;
    [Range(-45f, 45f)] public float aimSpinePitchOffset = 0f;
    [Range(-45f, 45f)] public float aimSpineRollOffset = 0f;

    [Tooltip("RifleFire ateş etme animasyonunda gövde sağa-sola yamuk bakıyorsa FBX export etmeden açı düzelt")]
    [Range(-90f, 90f)] public float fireSpineYawOffset = 0f;
    [Range(-45f, 45f)] public float fireSpinePitchOffset = 0f;
    [Range(-45f, 45f)] public float fireSpineRollOffset = 0f;

    [Header("=== TELEGRAPH & VURUŞ PARLAMASI ===")]
    [Tooltip("Saldırı öncesi parlayacak vizör/namlu renderer'ı")]
    public Renderer telegraphRenderer;

    [Tooltip("Aktif telegraph yokken parlayan hedef renderer'ını gizle (SWAT vizör/göz ışığı için)")]
    public bool hideTelegraphWhenInactive = false;

    [Tooltip("Vurulma anında parlama rengi")]
    public Color hitFlashColor = new Color(1.0f, 0.12f, 0.10f, 1f);

    [Tooltip("Varsayılan vuruş parlama süresi (gerçek zaman)")]
    public float hitFlashDuration = 0.10f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private static readonly int HashSpeed = Animator.StringToHash("Speed");
    private static readonly int HashStrafe = Animator.StringToHash("Strafe");
    private static readonly int HashMoveX = Animator.StringToHash("MoveX");
    private static readonly int HashMoveY = Animator.StringToHash("MoveY");
    private static readonly int HashIsArmed = Animator.StringToHash("IsArmed");
    private static readonly int HashIsAiming = Animator.StringToHash("IsAiming");
    private static readonly int HashInSpecialState = Animator.StringToHash("InSpecialState");

    private static readonly int HashAttack = Animator.StringToHash("Attack");
    private static readonly int HashMeleeAttack = Animator.StringToHash("MeleeAttack");
    private static readonly int HashHit = Animator.StringToHash("Hit");
    private static readonly int HashHitStyle = Animator.StringToHash("HitStyle");
    private static readonly int HashShoulderFall = Animator.StringToHash("ShoulderFall");
    private static readonly int HashLegTrip = Animator.StringToHash("LegTrip");
    private static readonly int HashGroinHit = Animator.StringToHash("GroinHit");
    private static readonly int HashGetUpFaceUp = Animator.StringToHash("GetUpFaceUp");
    private static readonly int HashGetUpFaceDown = Animator.StringToHash("GetUpFaceDown");
    private static readonly int HashDie = Animator.StringToHash("Die");
    private static readonly int HashDeathType = Animator.StringToHash("DeathType");
    private static readonly int HashIsDead = Animator.StringToHash("IsDead");
    private static readonly int HashLocomotionSpeed = Animator.StringToHash("LocomotionSpeed");
    private static readonly int HashAttackAnimSpeed = Animator.StringToHash("AttackAnimSpeed");
    private static readonly int HashHitAnimSpeed = Animator.StringToHash("HitAnimSpeed");
    private static readonly int HashFallAnimSpeed = Animator.StringToHash("FallAnimSpeed");
    private static readonly int HashGetUpAnimSpeed = Animator.StringToHash("GetUpAnimSpeed");
    private static readonly int HashAgonyCrawlAnimSpeed = Animator.StringToHash("AgonyCrawlAnimSpeed");

    private static readonly int StateGetUpFaceUp = Animator.StringToHash("GetUpFaceUp");
    private static readonly int StateGetUpFaceDown = Animator.StringToHash("GetUpFaceDown");
    private static readonly int StateAgonyCrawlFaceUp = Animator.StringToHash("AgonyCrawlFaceUp");
    private static readonly int StateAgonyCrawlFaceDown = Animator.StringToHash("AgonyCrawlFaceDown");
    private static readonly int StateDeathFront = Animator.StringToHash("DeathFront");
    private static readonly int StateDeathBack = Animator.StringToHash("DeathBack");
    private static readonly int StateDeathWalk = Animator.StringToHash("DeathWalk");
    private static readonly int StateDeathGroin = Animator.StringToHash("DeathGroin");
    private static readonly int StateShoulderFall = Animator.StringToHash("ShoulderFall");
    private static readonly int StateLegTrip = Animator.StringToHash("LegTrip");
    private static readonly int StateGroinHit = Animator.StringToHash("GroinHit");
    private static readonly int StateRifleAim = Animator.StringToHash("RifleAim");
    private static readonly int StateMeleePunch = Animator.StringToHash("MeleePunch");
    private static readonly int StateHitStanding = Animator.StringToHash("HitStanding");
    private static readonly int StateHitWalking = Animator.StringToHash("HitWalking");
    private static readonly int StateHitRunning = Animator.StringToHash("HitRunning");
    private static readonly int StateLocomotion2D = Animator.StringToHash("Locomotion2D");

    private float _lastAppliedUpperLayerWeight = -1f;
    private bool _hasAppliedSpecialState;
    private bool _lastAppliedSpecialState;

    private static Material _sharedSparkMaterial;
    private static SwatAnimationLibrary _sharedAnimLibrary;

    private Renderer[] _renderers;
    private MaterialPropertyBlock _flashBlock;
    private MaterialPropertyBlock _telegraphBlock;
    private float _flashTimer = 0f;
    private bool _telegraphActive = false;
    private Color _telegraphColor = Color.red;
    private bool _fullBodyOverride = false;
    private float _upperLayerWeight = 1f;
    private bool _cachedIsAiming = false;
    private float _locoSpeed = 1f;
    private float _attackSpeed = 1f;
    private float _hitSpeed = 1f;
    private float _fallSpeed = 1f;
    private float _getUpSpeed = 1f;

    private bool _poseStudioOverride = false;
    private float _studioPlaybackSpeed = 1f;
    private bool _studioPaused = false;
    private Transform _spineLowerBone;
    private Transform _aimSpineBone;

    private float _hitFlinchTimer = 0f;
    private float _hitFlinchDuration = 0.16f;
    private Vector3 _hitFlinchEuler = Vector3.zero;

    private readonly HashSet<int> _animatorParamHashes = new HashSet<int>();
    private AnimatorOverrideController _agonyOverrideController;
    private bool _usingDeathSlotCrawlOverride = false;

    private void Awake()
    {
        _flashBlock = new MaterialPropertyBlock();
        _telegraphBlock = new MaterialPropertyBlock();
        RefreshVisualSetup(targetAnimator, telegraphRenderer);
    }

    private void OnDestroy()
    {
        if (_agonyOverrideController != null)
        {
            Destroy(_agonyOverrideController);
            _agonyOverrideController = null;
        }
    }

    public void RefreshVisualSetup(Animator anim = null, Renderer customTelegraphRenderer = null)
    {
        if (anim != null) targetAnimator = anim;
        else if (targetAnimator == null) targetAnimator = GetComponentInChildren<Animator>(true);

        if (targetAnimator != null && targetAnimator.GetComponent<EnemyAnimationEventReceiver>() == null)
        {
            targetAnimator.gameObject.AddComponent<EnemyAnimationEventReceiver>();
        }

        if (customTelegraphRenderer != null) telegraphRenderer = customTelegraphRenderer;

        if (hideTelegraphWhenInactive && telegraphRenderer != null && !_telegraphActive)
        {
            telegraphRenderer.enabled = false;
        }

        _renderers = GetComponentsInChildren<Renderer>(true);
        CacheSpineBones();
        CacheAnimatorParameters();
    }

    private void CacheSpineBones()
    {
        _spineLowerBone = null;
        _aimSpineBone = null;
        if (targetAnimator == null || !targetAnimator.isHuman) return;

        _spineLowerBone = targetAnimator.GetBoneTransform(HumanBodyBones.Spine);
        _aimSpineBone = targetAnimator.GetBoneTransform(HumanBodyBones.Chest);
        if (_aimSpineBone == null) _aimSpineBone = targetAnimator.GetBoneTransform(HumanBodyBones.UpperChest);
    }

    private void CacheAnimatorParameters()
    {
        _animatorParamHashes.Clear();
        if (targetAnimator == null || targetAnimator.runtimeAnimatorController == null)
            return;

        foreach (AnimatorControllerParameter p in targetAnimator.parameters)
        {
            _animatorParamHashes.Add(p.nameHash);
        }
    }

    private void Update()
    {
        if (_flashTimer > 0f)
        {
            _flashTimer -= Time.unscaledDeltaTime;
            if (_flashTimer <= 0f)
            {
                _flashTimer = 0f;
                ClearHitFlash();
            }
        }

        if (_hitFlinchTimer > 0f)
        {
            _hitFlinchTimer = Mathf.Max(0f, _hitFlinchTimer - Time.deltaTime);
        }

        UpdateUpperBodyLayerWeight();
    }

    private void UpdateUpperBodyLayerWeight()
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        if (targetAnimator.layerCount <= 1) return;

        bool suppressUpper = _fullBodyOverride;
        if (!suppressUpper)
        {
            AnimatorStateInfo baseSt = targetAnimator.GetCurrentAnimatorStateInfo(0);
            if (IsBlockingBaseState(baseSt))
            {
                suppressUpper = true;
            }
        }

        float targetWeight = suppressUpper ? 0f : 1f;
        _upperLayerWeight = Mathf.MoveTowards(_upperLayerWeight, targetWeight, Time.deltaTime * upperLayerFadeSpeed);
        if (Mathf.Abs(_upperLayerWeight - _lastAppliedUpperLayerWeight) > 0.0005f)
        {
            _lastAppliedUpperLayerWeight = _upperLayerWeight;
            targetAnimator.SetLayerWeight(1, _upperLayerWeight);
        }

        if (_animatorParamHashes.Contains(HashInSpecialState) && (!_hasAppliedSpecialState || _lastAppliedSpecialState != _fullBodyOverride))
        {
            _hasAppliedSpecialState = true;
            _lastAppliedSpecialState = _fullBodyOverride;
            targetAnimator.SetBool(HashInSpecialState, _fullBodyOverride);
        }
    }

    public void SetFullBodyOverride(bool active)
    {
        _fullBodyOverride = active;
        if (active)
        {
            _hitFlinchTimer = 0f;
        }
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        if (_animatorParamHashes.Contains(HashInSpecialState))
        {
            targetAnimator.SetBool(HashInSpecialState, active);
        }

        if (active && targetAnimator.layerCount > 1)
        {
            _upperLayerWeight = 0f;
            targetAnimator.SetLayerWeight(1, 0f);
        }
    }

    public void SetCombatStance(bool armed, bool aiming)
    {
        isArmedArchetype = armed;
        _cachedIsAiming = aiming;
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        if (_animatorParamHashes.Contains(HashIsArmed))
            targetAnimator.SetBool(HashIsArmed, armed);

        if (_animatorParamHashes.Contains(HashIsAiming))
            targetAnimator.SetBool(HashIsAiming, aiming);
    }

    private void LateUpdate()
    {
        bool hasAimOffset = Mathf.Abs(aimSpineYawOffset) >= 0.05f ||
                            Mathf.Abs(aimSpinePitchOffset) >= 0.05f ||
                            Mathf.Abs(aimSpineRollOffset) >= 0.05f;
        bool hasHitFlinch = _hitFlinchTimer > 0f;

        if (!hasAimOffset && !hasHitFlinch)
        {
            return;
        }

        if (targetAnimator == null || !targetAnimator.enabled || targetAnimator.runtimeAnimatorController == null)
            return;

        if (_aimSpineBone == null && _spineLowerBone == null && targetAnimator.isHuman)
        {
            CacheSpineBones();
        }
        if (_aimSpineBone == null && _spineLowerBone == null) return;
        if (IsPlayingBlockingFullBodyAnim()) return;

        if (hasAimOffset && targetAnimator.layerCount > 1)
        {
            float layerWeight = targetAnimator.GetLayerWeight(1);
            if (layerWeight > 0.05f)
            {
                float wAim = 0f;
                AnimatorStateInfo curSt = targetAnimator.GetCurrentAnimatorStateInfo(1);
                if (targetAnimator.IsInTransition(1))
                {
                    float t = Mathf.Clamp01(targetAnimator.GetAnimatorTransitionInfo(1).normalizedTime);
                    AnimatorStateInfo nextSt = targetAnimator.GetNextAnimatorStateInfo(1);
                    if (curSt.shortNameHash == StateRifleAim) wAim += 1f - t;
                    if (nextSt.shortNameHash == StateRifleAim) wAim += t;
                }
                else
                {
                    if (curSt.shortNameHash == StateRifleAim) wAim = 1f;
                }

                float yaw = aimSpineYawOffset * wAim * layerWeight;
                float pitch = aimSpinePitchOffset * wAim * layerWeight;
                float roll = aimSpineRollOffset * wAim * layerWeight;
                if (Mathf.Abs(yaw) >= 0.05f || Mathf.Abs(pitch) >= 0.05f || Mathf.Abs(roll) >= 0.05f)
                {
                    ApplySpineWorldDelta(pitch, yaw, roll);
                }
            }
        }

        if (hasHitFlinch)
        {
            float progress = 1f - Mathf.Clamp01(_hitFlinchTimer / Mathf.Max(0.01f, _hitFlinchDuration));
            float env = Mathf.Sin(progress * Mathf.PI) * (1f - progress * 0.30f);
            float pitch = _hitFlinchEuler.x * env;
            float yaw = _hitFlinchEuler.y * env;
            float roll = _hitFlinchEuler.z * env;

            if (Mathf.Abs(pitch) >= 0.05f || Mathf.Abs(yaw) >= 0.05f || Mathf.Abs(roll) >= 0.05f)
            {
                ApplySpineWorldDelta(pitch, yaw, roll);
            }
        }
    }

    private void ApplySpineWorldDelta(float pitch, float yaw, float roll)
    {
        if (_spineLowerBone != null && _aimSpineBone != null && _spineLowerBone != _aimSpineBone)
        {
            Quaternion halfCorr =
                Quaternion.AngleAxis(yaw * 0.5f, transform.up) *
                Quaternion.AngleAxis(pitch * 0.5f, transform.right) *
                Quaternion.AngleAxis(roll * 0.5f, transform.forward);
            _spineLowerBone.rotation = halfCorr * _spineLowerBone.rotation;
            _aimSpineBone.rotation = halfCorr * _aimSpineBone.rotation;
        }
        else
        {
            Transform bone = _aimSpineBone != null ? _aimSpineBone : _spineLowerBone;
            if (bone == null) return;
            Quaternion fullCorr =
                Quaternion.AngleAxis(yaw, transform.up) *
                Quaternion.AngleAxis(pitch, transform.right) *
                Quaternion.AngleAxis(roll, transform.forward);
            bone.rotation = fullCorr * bone.rotation;
        }
    }

    public void ApplyAimPostureOffsets(float yaw, float pitch, float roll)
    {
        aimSpineYawOffset = Mathf.Clamp(yaw, -90f, 90f);
        aimSpinePitchOffset = Mathf.Clamp(pitch, -45f, 45f);
        aimSpineRollOffset = Mathf.Clamp(roll, -45f, 45f);
    }

    public void ApplyFirePostureOffsets(float yaw, float pitch, float roll)
    {
        fireSpineYawOffset = Mathf.Clamp(yaw, -90f, 90f);
        fireSpinePitchOffset = Mathf.Clamp(pitch, -45f, 45f);
        fireSpineRollOffset = Mathf.Clamp(roll, -45f, 45f);
    }

    public void ApplyAnimationSpeeds(float loco, float attack, float hit, float fall)
    {
        _locoSpeed = Mathf.Clamp(loco, 0.2f, 8.0f);
        _attackSpeed = Mathf.Clamp(attack, 0.2f, 8.0f);
        _hitSpeed = Mathf.Clamp(hit, 0.2f, 8.0f);
        _fallSpeed = Mathf.Clamp(fall, 0.2f, 8.0f);
        PushSpeedParamsToAnimator();
    }

    private void PushSpeedParamsToAnimator()
    {
        if (targetAnimator == null || targetAnimator.runtimeAnimatorController == null)
            return;

        if (_animatorParamHashes.Contains(HashLocomotionSpeed))
            targetAnimator.SetFloat(HashLocomotionSpeed, _locoSpeed);
        if (_animatorParamHashes.Contains(HashAttackAnimSpeed))
            targetAnimator.SetFloat(HashAttackAnimSpeed, _attackSpeed);
        if (_animatorParamHashes.Contains(HashHitAnimSpeed))
            targetAnimator.SetFloat(HashHitAnimSpeed, _hitSpeed);
        if (_animatorParamHashes.Contains(HashFallAnimSpeed))
            targetAnimator.SetFloat(HashFallAnimSpeed, _fallSpeed);
        if (_animatorParamHashes.Contains(HashGetUpAnimSpeed))
            targetAnimator.SetFloat(HashGetUpAnimSpeed, _getUpSpeed);
    }

    public void ApplyAnimatorOverride(RuntimeAnimatorController overrideCtrl)
    {
        if (targetAnimator == null || overrideCtrl == null)
            return;
        if (targetAnimator.runtimeAnimatorController == overrideCtrl)
            return;

        bool wasEnabled = targetAnimator.enabled;
        targetAnimator.runtimeAnimatorController = overrideCtrl;
        _lastAppliedUpperLayerWeight = -1f;
        _hasAppliedSpecialState = false;
        CacheAnimatorParameters();

        if (wasEnabled && targetAnimator.isActiveAndEnabled)
        {
            if (_animatorParamHashes.Contains(HashIsArmed))
                targetAnimator.SetBool(HashIsArmed, isArmedArchetype);
            if (_animatorParamHashes.Contains(HashIsAiming))
                targetAnimator.SetBool(HashIsAiming, _cachedIsAiming);
            if (_animatorParamHashes.Contains(HashInSpecialState))
                targetAnimator.SetBool(HashInSpecialState, _fullBodyOverride);
            PushSpeedParamsToAnimator();
        }
    }

    public void SetLocomotion(float normalizedSpeed, float strafeNormalized)
    {
        SetLocomotion(strafeNormalized * normalizedSpeed, normalizedSpeed, normalizedSpeed);
    }

    public void SetLocomotion(float moveX, float moveY, float normalizedSpeed)
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        if (_animatorParamHashes.Contains(HashMoveX))
            targetAnimator.SetFloat(HashMoveX, moveX, 0.08f, Time.deltaTime);

        if (_animatorParamHashes.Contains(HashMoveY))
            targetAnimator.SetFloat(HashMoveY, moveY, 0.08f, Time.deltaTime);

        if (_animatorParamHashes.Contains(HashSpeed))
            targetAnimator.SetFloat(HashSpeed, normalizedSpeed, 0.08f, Time.deltaTime);

        if (_animatorParamHashes.Contains(HashStrafe))
            targetAnimator.SetFloat(HashStrafe, moveX, 0.08f, Time.deltaTime);

        if (_animatorParamHashes.Contains(HashIsArmed))
            targetAnimator.SetBool(HashIsArmed, isArmedArchetype);
    }

    public void TriggerAttack(bool isMelee = false)
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        // Menzilli atışta ayrı RifleFire animasyonu oynatma; bot yürüme/koşu sırasında doğrudan RifleAim'de kalır.
        if (isMelee && _animatorParamHashes.Contains(HashMeleeAttack))
        {
            targetAnimator.SetTrigger(HashMeleeAttack);
        }
    }

    public void TriggerHitReact(int hitStyle = 0)
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        if (_animatorParamHashes.Contains(HashHitStyle))
            targetAnimator.SetInteger(HashHitStyle, hitStyle);

        if (_animatorParamHashes.Contains(HashHit))
        {
            targetAnimator.ResetTrigger(HashHit);
            targetAnimator.SetTrigger(HashHit);
        }
    }

    public void TriggerProceduralHitFlinch(Vector3 hitDirWorld, EnemyHitZone zone)
    {
        if (IsPlayingBlockingFullBodyAnim()) return;

        Vector3 normDir = hitDirWorld.sqrMagnitude > 0.0001f ? hitDirWorld.normalized : -transform.forward;
        Vector3 localDir = transform.InverseTransformDirection(normDir);

        float pitchAmt;
        float yawAmt;
        float rollAmt;

        if (zone == EnemyHitZone.Legs || zone == EnemyHitZone.Groin)
        {
            // Bacak/kasik/bel altina gelince govde hafif one kapansin + yana bukulme
            pitchAmt = 12f;
            yawAmt = localDir.x * 10f;
            rollAmt = -localDir.x * 8f;
        }
        else if (zone == EnemyHitZone.Head)
        {
            pitchAmt = -localDir.z * 20f;
            yawAmt = localDir.x * 14f;
            rollAmt = -localDir.x * 9f;
        }
        else if (zone == EnemyHitZone.Shoulder)
        {
            pitchAmt = -localDir.z * 14f;
            yawAmt = localDir.x * 18f;
            rollAmt = -localDir.x * 11f;
        }
        else
        {
            // Govde (Chest/Waist)
            pitchAmt = -localDir.z * 16f;
            yawAmt = localDir.x * 14f;
            rollAmt = -localDir.x * 9f;
        }

        _hitFlinchEuler = new Vector3(
            Mathf.Clamp(pitchAmt, -24f, 24f),
            Mathf.Clamp(yawAmt, -22f, 22f),
            Mathf.Clamp(rollAmt, -14f, 14f));
        _hitFlinchDuration = 0.16f;
        _hitFlinchTimer = _hitFlinchDuration;
    }

    public void TriggerShoulderFall()
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        SetFullBodyOverride(true);
        if (_animatorParamHashes.Contains(HashShoulderFall))
            targetAnimator.SetTrigger(HashShoulderFall);
    }

    public void TriggerLegTrip()
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        SetFullBodyOverride(true);
        if (_animatorParamHashes.Contains(HashLegTrip))
            targetAnimator.SetTrigger(HashLegTrip);
    }

    public void TriggerGroinHit()
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        SetFullBodyOverride(true);
        if (_animatorParamHashes.Contains(HashGroinHit))
            targetAnimator.SetTrigger(HashGroinHit);
    }

    public void PlayGetUpImmediate(bool faceUp, float startNormalizedTime = 0f, float targetDurationSeconds = 2.2f)
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        SetFullBodyOverride(true);
        PushSpeedParamsToAnimator();

        float startNorm = Mathf.Clamp(startNormalizedTime, 0f, 0.55f);
        int stateHash = faceUp ? StateGetUpFaceUp : StateGetUpFaceDown;
        if (targetAnimator.HasState(0, stateHash))
        {
            targetAnimator.Play(stateHash, 0, startNorm);
            targetAnimator.Update(0f);

            AnimatorClipInfo[] clipInfos = targetAnimator.GetCurrentAnimatorClipInfo(0);
            if (clipInfos != null && clipInfos.Length > 0 && clipInfos[0].clip != null && targetDurationSeconds > 0.1f)
            {
                float clipLen = clipInfos[0].clip.length;
                float autoSpeed = Mathf.Clamp((clipLen * (1f - startNorm)) / Mathf.Max(0.4f, targetDurationSeconds), 0.25f, 8.0f);
                _getUpSpeed = autoSpeed;
                if (_animatorParamHashes.Contains(HashGetUpAnimSpeed))
                {
                    targetAnimator.SetFloat(HashGetUpAnimSpeed, autoSpeed);
                    targetAnimator.Update(0f);
                }
            }
        }
        else if (faceUp && _animatorParamHashes.Contains(HashGetUpFaceUp))
        {
            targetAnimator.SetTrigger(HashGetUpFaceUp);
        }
        else if (!faceUp && _animatorParamHashes.Contains(HashGetUpFaceDown))
        {
            targetAnimator.SetTrigger(HashGetUpFaceDown);
        }
    }

    public bool PlayAgonyCrawlImmediate(bool faceUp, float animSpeed = 1.0f)
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return false;

        SetFullBodyOverride(true);
        if (targetAnimator.layerCount > 1)
        {
            _upperLayerWeight = 0f;
            targetAnimator.SetLayerWeight(1, 0f);
        }

        float safeSpeed = Mathf.Clamp(animSpeed, 0f, 3.0f);

        // Yol 1: SWAT_Enemy.controller içinde AgonyCrawlFaceUp / AgonyCrawlFaceDown state'leri hazırsa direkt oynat
        int nativeStateHash = faceUp ? StateAgonyCrawlFaceUp : StateAgonyCrawlFaceDown;
        if (targetAnimator.HasState(0, nativeStateHash))
        {
            _usingDeathSlotCrawlOverride = false;
            targetAnimator.speed = 1f;
            if (_animatorParamHashes.Contains(HashAgonyCrawlAnimSpeed))
            {
                targetAnimator.SetFloat(HashAgonyCrawlAnimSpeed, safeSpeed);
            }
            targetAnimator.Play(nativeStateHash, 0, 0f);
            targetAnimator.Update(0f);
#if UNITY_EDITOR
            Debug.Log($"[AgonyCrawl] {gameObject.name} started (NativeState, faceUp={faceUp})");
#endif
            return true;
        }

        // Yol 2: Controller henüz güncellenmeden Play'e basıldıysa mevcut DeathFront state'ini canlı Override ile sürünmeye çevir
        AnimationClip crawlClip = ResolveAgonyCrawlClip(faceUp);
        if (crawlClip == null || !targetAnimator.HasState(0, StateDeathFront))
        {
            Debug.LogWarning($"[AgonyCrawl] {gameObject.name} clip or DeathFront state missing (faceUp={faceUp}, clip={(crawlClip != null ? crawlClip.name : "null")})");
            return false;
        }

        AnimatorOverrideController existingAoc = targetAnimator.runtimeAnimatorController as AnimatorOverrideController;
        RuntimeAnimatorController baseCtrl = existingAoc != null ? existingAoc.runtimeAnimatorController : targetAnimator.runtimeAnimatorController;
        if (baseCtrl == null) return false;

        if (_agonyOverrideController == null || _agonyOverrideController.runtimeAnimatorController != baseCtrl)
        {
            if (_agonyOverrideController != null) Destroy(_agonyOverrideController);
            _agonyOverrideController = new AnimatorOverrideController(baseCtrl);
        }

        List<KeyValuePair<AnimationClip, AnimationClip>> existingList = null;
        if (existingAoc != null && existingAoc != _agonyOverrideController)
        {
            existingList = new List<KeyValuePair<AnimationClip, AnimationClip>>(20);
            existingAoc.GetOverrides(existingList);
        }

        List<KeyValuePair<AnimationClip, AnimationClip>> overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(20);
        _agonyOverrideController.GetOverrides(overrides);

        SwatAnimationLibrary lib = GetSharedAnimLibrary();
        AnimationClip defaultDeathFrontClip = lib != null ? lib.defaultDeathFront : null;

        bool replacedAny = false;
        for (int i = 0; i < overrides.Count; i++)
        {
            AnimationClip srcKey = overrides[i].Key;
            if (srcKey == null) continue;

            bool isDeathFront = (defaultDeathFrontClip != null && srcKey == defaultDeathFrontClip)
                                || srcKey.name.IndexOf("Death_Front", System.StringComparison.OrdinalIgnoreCase) >= 0
                                || srcKey.name.IndexOf("DeathFront", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (isDeathFront)
            {
                overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(srcKey, crawlClip);
                replacedAny = true;
            }
            else if (existingList != null && i < existingList.Count && existingList[i].Key == srcKey && existingList[i].Value != null)
            {
                overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(srcKey, existingList[i].Value);
            }
        }

        if (!replacedAny)
        {
            Debug.LogWarning($"[AgonyCrawl] {gameObject.name} DeathFront slot not found in controller overrides.");
            return false;
        }

        _agonyOverrideController.ApplyOverrides(overrides);
        targetAnimator.runtimeAnimatorController = _agonyOverrideController;
        CacheAnimatorParameters();
        SetFullBodyOverride(true);
        if (targetAnimator.layerCount > 1)
        {
            _upperLayerWeight = 0f;
            targetAnimator.SetLayerWeight(1, 0f);
        }

        targetAnimator.speed = safeSpeed;
        _usingDeathSlotCrawlOverride = true;
        targetAnimator.Play(StateDeathFront, 0, 0f);
        targetAnimator.Update(0f);
#if UNITY_EDITOR
        Debug.Log($"[AgonyCrawl] {gameObject.name} started (DeathFrontOverride, faceUp={faceUp}, clip={crawlClip.name})");
#endif
        return true;
    }

    public void SetAgonyCrawlSpeed(float animSpeed)
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        float safeSpeed = Mathf.Clamp(animSpeed, 0f, 3.0f);
        if (_usingDeathSlotCrawlOverride)
        {
            targetAnimator.speed = safeSpeed;
        }
        else if (_animatorParamHashes.Contains(HashAgonyCrawlAnimSpeed))
        {
            targetAnimator.SetFloat(HashAgonyCrawlAnimSpeed, safeSpeed);
        }
    }

    public void StopAgonyCrawlVisual()
    {
        _usingDeathSlotCrawlOverride = false;
        if (targetAnimator != null)
        {
            targetAnimator.speed = 1f;
        }
    }

    private static SwatAnimationLibrary GetSharedAnimLibrary()
    {
        if (_sharedAnimLibrary == null)
        {
            _sharedAnimLibrary = Resources.Load<SwatAnimationLibrary>("Enemies/SwatAnimationLibrary");
        }
        return _sharedAnimLibrary;
    }

    private static AnimationClip ResolveAgonyCrawlClip(bool faceUp)
    {
        SwatAnimationLibrary lib = GetSharedAnimLibrary();
        if (lib != null)
        {
            AnimationClip clip = faceUp ? lib.agonyCrawlFaceUp : lib.agonyCrawlFaceDown;
            if (clip != null) return clip;
        }

#if UNITY_EDITOR
        string fbxPath = faceUp
            ? "Assets/Game/Animations/SWAT/SWAT_Agony_Crawl_FaceUp.fbx"
            : "Assets/Game/Animations/SWAT/SWAT_Agony_Crawl_FaceDown.fbx";
        Object[] subAssets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        if (subAssets != null)
        {
            for (int i = 0; i < subAssets.Length; i++)
            {
                AnimationClip ac = subAssets[i] as AnimationClip;
                if (ac != null && !ac.name.StartsWith("__preview__", System.StringComparison.Ordinal))
                {
                    return ac;
                }
            }
        }
#endif
        return null;
    }

    public bool IsPlayingBlockingFullBodyAnim()
    {
        if (_fullBodyOverride) return true;
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return false;

        AnimatorStateInfo baseSt = targetAnimator.GetCurrentAnimatorStateInfo(0);
        if (IsBlockingBaseState(baseSt)) return true;

        if (targetAnimator.IsInTransition(0))
        {
            AnimatorStateInfo nextSt = targetAnimator.GetNextAnimatorStateInfo(0);
            if (IsBlockingBaseState(nextSt)) return true;
        }
        return false;
    }

    public bool IsPlayingGetUpAnim(out float normalizedTime)
    {
        normalizedTime = 0f;
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return false;

        AnimatorStateInfo baseSt = targetAnimator.GetCurrentAnimatorStateInfo(0);
        if (baseSt.shortNameHash == StateGetUpFaceUp || baseSt.shortNameHash == StateGetUpFaceDown)
        {
            normalizedTime = baseSt.normalizedTime;
            return true;
        }

        if (targetAnimator.IsInTransition(0))
        {
            AnimatorStateInfo nextSt = targetAnimator.GetNextAnimatorStateInfo(0);
            if (nextSt.shortNameHash == StateGetUpFaceUp || nextSt.shortNameHash == StateGetUpFaceDown)
            {
                normalizedTime = nextSt.normalizedTime;
                return true;
            }
        }
        return false;
    }

    public bool IsPlayingAnimatedFallAnim(out float normalizedTime)
    {
        normalizedTime = 0f;
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return false;

        AnimatorStateInfo baseSt = targetAnimator.GetCurrentAnimatorStateInfo(0);
        int bh = baseSt.shortNameHash;
        if (bh == StateShoulderFall || bh == StateLegTrip || bh == StateGroinHit)
        {
            normalizedTime = baseSt.normalizedTime;
            return true;
        }

        if (targetAnimator.IsInTransition(0))
        {
            AnimatorStateInfo nextSt = targetAnimator.GetNextAnimatorStateInfo(0);
            int nh = nextSt.shortNameHash;
            if (nh == StateShoulderFall || nh == StateLegTrip || nh == StateGroinHit)
            {
                normalizedTime = nextSt.normalizedTime;
                return true;
            }
        }
        return false;
    }

    public bool IsPlayingHitReactAnim()
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return false;
        if (targetAnimator.layerCount <= 1) return false;

        int uh = targetAnimator.GetCurrentAnimatorStateInfo(1).shortNameHash;
        return uh == StateHitStanding || uh == StateHitWalking || uh == StateHitRunning;
    }

    public string GetActiveAnimDebugLabel()
    {
        if (targetAnimator == null) return "Animator Yok";
        if (!targetAnimator.enabled) return "Ragdoll (Animator Kapalı)";
        if (targetAnimator.runtimeAnimatorController == null) return "Controller Yok";

        int bh = targetAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash;
        string baseName = bh == StateLocomotion2D ? "Locomotion2D"
            : bh == StateGetUpFaceUp ? "GetUpFaceUp"
            : bh == StateGetUpFaceDown ? "GetUpFaceDown"
            : bh == StateAgonyCrawlFaceUp ? "AgonyCrawlFaceUp"
            : bh == StateAgonyCrawlFaceDown ? "AgonyCrawlFaceDown"
            : bh == StateShoulderFall ? "ShoulderFall"
            : bh == StateLegTrip ? "LegTrip"
            : bh == StateGroinHit ? "GroinHit"
            : bh == StateDeathFront ? "DeathFront"
            : bh == StateDeathBack ? "DeathBack"
            : bh == StateDeathWalk ? "DeathWalk"
            : bh == StateDeathGroin ? "DeathGroin"
            : "OtherBase";

        if (targetAnimator.layerCount > 1)
        {
            int uh = targetAnimator.GetCurrentAnimatorStateInfo(1).shortNameHash;
            string upName = uh == StateMeleePunch ? "MeleePunch"
                : uh == StateHitStanding ? "HitStand"
                : uh == StateHitWalking ? "HitWalk"
                : uh == StateHitRunning ? "HitRun"
                : uh == StateRifleAim ? "RifleAim"
                : "";
            if (!string.IsNullOrEmpty(upName) && targetAnimator.GetLayerWeight(1) > 0.1f)
                return $"{baseName} + {upName}";
        }
        return baseName;
    }

    private static bool IsBlockingBaseState(AnimatorStateInfo st)
    {
        int h = st.shortNameHash;
        return h == StateShoulderFall || h == StateLegTrip || h == StateGroinHit ||
               h == StateGetUpFaceUp || h == StateGetUpFaceDown ||
               h == StateAgonyCrawlFaceUp || h == StateAgonyCrawlFaceDown ||
               h == StateDeathFront || h == StateDeathBack || h == StateDeathWalk || h == StateDeathGroin;
    }

    public bool IsPoseStudioOverride => _poseStudioOverride;
    public bool IsStudioPaused => _studioPaused;
    public float StudioPlaybackSpeed => _studioPlaybackSpeed;

    public void SetPoseStudioOverride(bool active)
    {
        _poseStudioOverride = active;
        if (!active)
        {
            _studioPaused = false;
            _studioPlaybackSpeed = 1f;
            if (targetAnimator != null)
            {
                targetAnimator.speed = 1f;
            }
        }
    }

    public void SetStudioPlayback(bool paused, float speed)
    {
        _studioPaused = paused;
        _studioPlaybackSpeed = Mathf.Clamp(speed, 0.05f, 2.0f);
        if (targetAnimator != null)
        {
            targetAnimator.speed = _studioPaused ? 0f : _studioPlaybackSpeed;
        }
    }

    public void ScrubStudioNormalizedTime(float normalizedTime)
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        float t = Mathf.Clamp01(normalizedTime);
        AnimatorStateInfo baseInfo = targetAnimator.GetCurrentAnimatorStateInfo(0);
        targetAnimator.Play(baseInfo.fullPathHash, 0, t);

        if (targetAnimator.layerCount > 1 && targetAnimator.GetLayerWeight(1) > 0.1f)
        {
            AnimatorStateInfo upInfo = targetAnimator.GetCurrentAnimatorStateInfo(1);
            targetAnimator.Play(upInfo.fullPathHash, 1, t);
        }

        targetAnimator.Update(0f);
    }

    public void PlayStudioPose(string poseId)
    {
        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        _poseStudioOverride = true;
        SetFullBodyOverride(false);
        PushSpeedParamsToAnimator();
        targetAnimator.speed = _studioPaused ? 0f : _studioPlaybackSpeed;

        bool armed = false;
        bool aiming = false;
        float moveX = 0f;
        float moveY = 0f;
        float spd = 0f;
        string baseState = "Locomotion2D";
        string upperState = "Empty";
        bool fullBody = false;

        switch (poseId)
        {
            case "idle_neutral":
                break;
            case "rifle_aim":
            case "rifle_fire_once":
            case "rifle_fire_loop":
                armed = true; aiming = true;
                upperState = "RifleAim";
                break;
            case "walk_aim":
                armed = true; aiming = true; moveY = 0.5f; spd = 0.5f;
                upperState = "RifleAim";
                break;
            case "run_aim":
                armed = true; aiming = true; moveY = 1.0f; spd = 1.0f;
                upperState = "RifleAim";
                break;
            case "strafe_right_aim":
                armed = true; aiming = true; moveX = 0.8f; spd = 0.8f;
                upperState = "RifleAim";
                break;
            case "strafe_left_aim":
                armed = true; aiming = true; moveX = -0.8f; spd = 0.8f;
                upperState = "RifleAim";
                break;
            case "melee":
                upperState = "MeleePunch";
                break;
            case "hit_stand":
                armed = isArmedArchetype; aiming = isArmedArchetype;
                upperState = "HitStanding";
                break;
            case "shoulder_fall":
                fullBody = true;
                baseState = "ShoulderFall";
                break;
            case "leg_trip":
                fullBody = true;
                baseState = "LegTrip";
                break;
            case "groin":
                fullBody = true;
                baseState = "GroinHit";
                break;
            case "death_front":
                fullBody = true;
                baseState = "DeathFront";
                break;
            case "getup_up":
                fullBody = true;
                baseState = "GetUpFaceUp";
                break;
        }

        _cachedIsAiming = aiming;
        SetFullBodyOverride(fullBody);

        if (_animatorParamHashes.Contains(HashIsArmed)) targetAnimator.SetBool(HashIsArmed, armed);
        if (_animatorParamHashes.Contains(HashIsAiming)) targetAnimator.SetBool(HashIsAiming, aiming);
        if (_animatorParamHashes.Contains(HashMoveX)) targetAnimator.SetFloat(HashMoveX, moveX);
        if (_animatorParamHashes.Contains(HashMoveY)) targetAnimator.SetFloat(HashMoveY, moveY);
        if (_animatorParamHashes.Contains(HashSpeed)) targetAnimator.SetFloat(HashSpeed, spd);
        if (_animatorParamHashes.Contains(HashStrafe)) targetAnimator.SetFloat(HashStrafe, moveX);

        if (targetAnimator.HasState(0, Animator.StringToHash(baseState)))
        {
            targetAnimator.Play(baseState, 0, 0f);
        }

        if (targetAnimator.layerCount > 1)
        {
            float w = fullBody ? 0f : 1f;
            _upperLayerWeight = w;
            targetAnimator.SetLayerWeight(1, w);
            if (!fullBody && targetAnimator.HasState(1, Animator.StringToHash(upperState)))
            {
                targetAnimator.Play(upperState, 1, 0f);
            }
        }

        targetAnimator.Update(0f);
    }

    public bool TryFindHandAndWeapon(out Transform handR, out Transform weaponTransform)
    {
        handR = null;
        weaponTransform = null;

        if (targetAnimator != null && targetAnimator.isHuman)
        {
            handR = targetAnimator.GetBoneTransform(HumanBodyBones.RightHand);
        }
        if (handR == null)
        {
            handR = FindChildRecursiveByName(transform, "Hand_R");
        }
        if (handR == null) return false;

        for (int i = 0; i < handR.childCount; i++)
        {
            Transform child = handR.GetChild(i);
            if (child == null) continue;
            if (child.name.StartsWith("_Studio") || child.name == "FireMuzzle") continue;
            if (child.GetComponentInChildren<MeshRenderer>(true) != null)
            {
                weaponTransform = child;
                break;
            }
        }

        return true;
    }

    private static Transform FindChildRecursiveByName(Transform root, string targetName)
    {
        if (root == null) return null;
        if (root.name == targetName) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChildRecursiveByName(root.GetChild(i), targetName);
            if (found != null) return found;
        }
        return null;
    }

    public void TriggerDeath(int deathType = 0)
    {
        SetTelegraph(false, Color.black);
        ClearHitFlash();
        SetFullBodyOverride(true);

        if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null)
            return;

        if (_animatorParamHashes.Contains(HashDeathType))
            targetAnimator.SetInteger(HashDeathType, deathType);

        if (_animatorParamHashes.Contains(HashIsDead))
            targetAnimator.SetBool(HashIsDead, true);

        if (_animatorParamHashes.Contains(HashDie))
            targetAnimator.SetTrigger(HashDie);
    }

    public void SetTelegraph(bool active, Color glowColor)
    {
        _telegraphActive = active;
        _telegraphColor = glowColor;

        if (telegraphRenderer == null) return;

        if (hideTelegraphWhenInactive)
        {
            telegraphRenderer.enabled = active;
        }

        if (!active)
        {
            telegraphRenderer.SetPropertyBlock(null);
            return;
        }

        _telegraphBlock.Clear();
        _telegraphBlock.SetColor(BaseColorId, glowColor);
        _telegraphBlock.SetColor(ColorId, glowColor);
        _telegraphBlock.SetColor(EmissionColorId, glowColor * 2.5f);
        telegraphRenderer.SetPropertyBlock(_telegraphBlock);
    }

    public void FlashHit(Color? overrideColor = null, float duration = -1f)
    {
        _flashTimer = 0f;
    }

    private void ClearHitFlash()
    {
        if (_renderers == null) return;

        for (int i = 0; i < _renderers.Length; i++)
        {
            Renderer r = _renderers[i];
            if (r == null || r is ParticleSystemRenderer) continue;
            if (r == telegraphRenderer && _telegraphActive) continue;
            r.SetPropertyBlock(null);
        }

        if (_telegraphActive && telegraphRenderer != null)
        {
            SetTelegraph(true, _telegraphColor);
        }
    }

    public void SpawnHitSparks(Vector3 hitPoint, Vector3 hitNormal, bool isHeadshot)
    {
        Vector3 approxDir = hitNormal.sqrMagnitude > 0.001f ? -hitNormal.normalized : Vector3.forward;
        SpawnHitSparks(hitPoint, hitNormal, isHeadshot, approxDir, 0, false);
    }

    public void SpawnHitSparks(
        Vector3 hitPoint,
        Vector3 hitNormal,
        bool isHeadshot,
        Vector3 hitDirection,
        int weaponId,
        bool isKill = false)
    {
        EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
        if (blood != null && blood.enableBloodVfx)
        {
            blood.SpawnHitBlood(hitPoint, hitNormal, hitDirection, isHeadshot, weaponId, isKill);
            return;
        }

        GameObject sparkGo = new GameObject("_EnemyHitSparks");
        sparkGo.transform.position = hitPoint + hitNormal * 0.03f;
        sparkGo.transform.rotation = hitNormal.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(hitNormal)
            : Quaternion.identity;

        ParticleSystem ps = sparkGo.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystemRenderer psr = sparkGo.GetComponent<ParticleSystemRenderer>();
        Material sparkMat = GetOrCreateSparkMaterial();
        if (sparkMat != null)
        {
            psr.sharedMaterial = sparkMat;
        }

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.25f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(isHeadshot ? 5.5f : 3.5f, isHeadshot ? 11.5f : 7.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(isHeadshot ? 0.08f : 0.06f, isHeadshot ? 0.16f : 0.12f);
        main.startColor = isHeadshot
            ? new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.20f, 1f), new Color(1f, 0.25f, 0.10f, 1f))
            : new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.12f, 0.12f, 1f), new Color(1f, 0.45f, 0.15f, 1f));
        main.gravityModifier = 0.85f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(isHeadshot ? 16 : 10)) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = isHeadshot ? 48f : 36f;
        shape.radius = 0.05f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ps.Play();
        Destroy(sparkGo, 0.55f);
    }

    private static Material GetOrCreateSparkMaterial()
    {
        if (_sharedSparkMaterial != null) return _sharedSparkMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) return null;

        _sharedSparkMaterial = new Material(shader)
        {
            name = "_EnemyHitSparkMat",
            hideFlags = HideFlags.DontSave
        };
        if (_sharedSparkMaterial.HasProperty(BaseColorId))
            _sharedSparkMaterial.SetColor(BaseColorId, Color.white);
        if (_sharedSparkMaterial.HasProperty(ColorId))
            _sharedSparkMaterial.SetColor(ColorId, Color.white);
        return _sharedSparkMaterial;
    }
}
