using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// SWAT düşmanları için 1:1 ölçekli Proxy Ragdoll Rig (spagetti uzama imkansız),
/// yerdeyken vurulabilirlik (Grounded Execution), duvara çarpma (Wall-Splat)
/// ve kemik harmanlamalı (Bone-Blended) yerden kalkma sistemi.
/// </summary>
[DisallowMultipleComponent]
public class EnemyRagdollController : MonoBehaviour
{
    public enum RagdollState
    {
        Animated = 0,
        RagdollKnockdown = 1,
        BlendingToGetUp = 2,
        GettingUp = 3,
        RagdollDead = 4,
        BlendingToAgonyCrawl = 5,
        AgonyCrawling = 6
    }

    [Serializable]
    public struct BoneLink
    {
        public Transform ragBone;
        public Transform visualBone;
        public Rigidbody ragBody;
        public Collider ragCollider;
        public bool syncPosition;
        public Quaternion ragToVisualRotOffset;
    }

    [Header("=== BİLEŞEN BAĞLANTILARI ===")]
    public Animator targetAnimator;
    public Transform visualRoot;
    public Transform hipsBone;
    public Transform ragdollRoot;
    public BoneLink[] boneLinks;
    public Rigidbody[] ragdollBodies;
    public Collider[] ragdollColliders;

    [Header("=== RAGDOLL VE KALKMA AYARLARI ===")]
    [Tooltip("Varsayılan baygın/ragdoll yerde kalma süresi (sn)")]
    [Min(0.5f)]
    public float defaultKnockdownDuration = 4.0f;

    [Tooltip("Ragdoll pozundan kalkma animasyonunun ilk karesine yumuşak geçiş süresi (sn)")]
    [Range(0.10f, 1.50f)]
    public float boneBlendDuration = 0.55f;

    [Tooltip("Yerden kalkma animasyonunun toplam sürmesini istediğin gerçek süre (sn) — klip hızı otomatik ölçeklenir")]
    [Range(0.6f, 6.0f)]
    public float targetGetUpDuration = 2.2f;

    [Tooltip("Kalkma animasyonunun başlangıç yüzdesi (yavaş girişi atlamak için)")]
    [Range(0f, 0.50f)]
    public float getUpStartNormalized = 0.0f;

    [Tooltip("Kalkma animasyonunun bitmiş sayılacağı yüzde")]
    [Range(0.70f, 0.99f)]
    public float getUpExitNormalized = 0.92f;

    [Tooltip("Yerden kalktıktan sonra düşmanın ateş edebilmesi için bekleme süresi (sn)")]
    [Range(0f, 4.0f)]
    public float postGetUpFireDelay = 1.2f;

    [Tooltip("Yerden kalktıktan sonra hareket etmesi için kısa denge süresi (sn)")]
    [Range(0f, 2.5f)]
    public float postGetUpMoveDelay = 0.35f;

    [Tooltip("Yerden kalkma animasyonu güvenlik üst limiti (sn)")]
    [Range(1.0f, 10.0f)]
    public float getUpTimeout = 4.5f;

    [Tooltip("Yere yerleşme kabul edilen maksimum kalça hızı (m/s)")]
    public float settleSpeedThreshold = 0.70f;

    [Header("=== DUVARA ÇARPMA (WALL-SPLAT) ===")]
    [Tooltip("Duvara çarpma bonusu tetiklenmesi için minimum yatay ragdoll hızı")]
    public float wallSlamMinSpeed = 5.5f;

    [Tooltip("Tekmeyle duvara savrulan düşmanın alacağı ekstra çarpma hasarı")]
    public float wallSlamBonusDamage = 35f;

    [Header("=== KALKMA YÖN KALİBRASYONU ===")]
    [Tooltip("Sırt üstü kalkmada ekstra Yaw açısı")]
    public float faceUpYawOffsetDeg = 0f;

    [Tooltip("Yüz üstü kalkmada ekstra Yaw açısı")]
    public float faceDownYawOffsetDeg = 0f;

    [Header("=== CAN ÇEKİŞME / SÜRÜNME (AGONY CRAWL) ===")]
    [Tooltip("Açıkken kol/bacak kopunca yere düşer, bekleme süresi sonrası pozisyona göre sürünür ve bitince ragdoll'a salar")]
    public bool useAnimatedAgonyCrawl = true;

    [Tooltip("Yere devrildikten sonra sürünme animasyonuna geçmeden önce bekleme süresi (sn)")]
    [Range(0f, 5.0f)]
    public float agonyCrawlDelay = 2.0f;

    [Tooltip("Ragdoll pozundan sürünme animasyonuna yumuşak kemik geçiş süresi (sn)")]
    [Range(0.15f, 2.0f)]
    public float agonyCrawlBlendDuration = 0.75f;

    [Tooltip("Sürünme / can çekişme süresini minimum eşik üzerinde rastgele belirle")]
    public bool randomizeAgonyCrawlDuration = true;

    [Tooltip("Can çekişmenin başlamadan hemen bitmemesi için minimum eşik süresi (sn)")]
    [Range(0.8f, 10.0f)]
    public float agonyCrawlMinDuration = 2.6f;

    [Tooltip("Yerde sürünme animasyonu maksimum süresi; dolunca tamamen ragdoll'a salar (sn)")]
    [Range(1.5f, 18.0f)]
    public float agonyCrawlDuration = 8.0f;

    [Tooltip("Minimum eşik geçildikten sonra bir anda ölüverme olasılığı")]
    [Range(0f, 1f)]
    public float agonySuddenDeathChance = 0.45f;

    [Tooltip("Sürünme animasyonu boyunca yerde yavaşça sürüklenme hızı (m/s)")]
    [Range(0f, 1.5f)]
    public float agonyCrawlMoveSpeed = 0.35f;

    [Tooltip("Sürünme animasyonu oynatma hızı çarpanı")]
    [Range(0.4f, 2.0f)]
    public float agonyCrawlAnimSpeed = 1.0f;

    [Header("=== ÖLÜ CESET OPTİMİZASYONU (FREEZE & BAKE) ===")]
    [Tooltip("Yere yerleşen ölü ragdoll'ları dondurup fizik/animasyon maliyetini sıfırlar")]
    public bool enableCorpseFreeze = true;

    [Tooltip("Kemikler durduktan sonra dondurma gecikmesi (sn)")]
    [Range(0.5f, 8.0f)]
    public float corpseFreezeSettleDelay = 2.6f;

    [Tooltip("Dondurma için maksimum kemik hızı (m/s)")]
    public float corpseFreezeSpeedThreshold = 0.10f;

    [Tooltip("Donan cesette gölge dökümünü kapatarak GPU gölge yükünü azalt (model değişmez)")]
    public bool disableShadowsOnFrozenCorpse = true;

    public RagdollState State => _state;
    public bool HasRagdollSetup => boneLinks != null && boneLinks.Length > 0 && ragdollBodies != null && ragdollBodies.Length > 0 && hipsBone != null;
    public bool IsRagdolledOrRecovering => _state != RagdollState.Animated;
    public bool IsDownedInRagdoll => _state == RagdollState.RagdollKnockdown;
    public bool IsDeadRagdoll => _state == RagdollState.RagdollDead || _state == RagdollState.BlendingToAgonyCrawl || _state == RagdollState.AgonyCrawling;
    public bool IsInAgonyCrawl => _state == RagdollState.BlendingToAgonyCrawl || _state == RagdollState.AgonyCrawling;
    public bool IsCorpseFrozen => _corpseFrozen;

    private struct FrozenSmrState
    {
        public SkinnedMeshRenderer smr;
        public bool prevUpdateWhenOffscreen;
        public bool prevSkinnedMotionVectors;
        public UnityEngine.Rendering.ShadowCastingMode prevShadowMode;
    }

    private bool _corpseFrozen = false;
    private float _deadFreezeSettleTimer = 0f;
    private float _deadFreezeCheckTimer = 0f;
    private float _deadFreezeSafetyTimer = 0f;
    private readonly List<FrozenSmrState> _frozenSmrStates = new List<FrozenSmrState>(8);

    private RagdollState _state = RagdollState.Animated;

    private EnemyAI _ai;
    private EnemyHealth _health;
    private EnemyVisualBridge _visual;
    private NavMeshAgent _agent;
    private Rigidbody _rootRb;
    private Rigidbody _hipsRb;
    private Transform _ragHipsTransform;

    private Vector3 _hipsLocalFrontAxis = Vector3.forward;
    private Vector3 _hipsLocalUpAxis = Vector3.up;

    private readonly List<Transform> _otherVisualBones = new List<Transform>(64);
    private readonly List<float> _otherBoneBlendLag = new List<float>(64);
    private Quaternion[] _savedOtherLocalRot;
    private Vector3 _savedHipsLocalPos;
    private Quaternion _savedHipsLocalRot;

    private float _requiredGroundDuration = 4.0f;
    private float _groundSettleTimer = 0f;
    private float _totalRagdollTimer = 0f;
    private float _blendElapsed = 0f;
    private float _getUpElapsed = 0f;

    private bool _wallSlamArmed = false;
    private float _wallSlamWindow = 0f;
    private readonly RaycastHit[] _hitBuffer = new RaycastHit[24];
    private readonly int[] _colliderOriginalLayers = new int[32];

    // RDR2 tarzı yerde can çekişme (Agony Bleedout + Crawl) durumu ve kemik önbelleği
    private EnemyGoreSystem _gore;
    private bool _agonyActive = false;
    private float _agonyElapsed = 0f;
    private float _agonyDuration = 4.5f;
    private float _agonyNextBloodPulseTime = 0.45f;
    private float _agonySeed = 0f;
    private float _deadElapsed = 0f;
    private bool _agonyDampingRelaxed = false;

    private bool _agonyCrawlPending = false;
    private float _agonyWaitElapsed = 0f;
    private float _agonyCrawlElapsed = 0f;
    private float _activeAgonyCrawlTargetDuration = 4.5f;
    private float _agonyCrawlMoveElapsed = 0f;
    private bool _agonyCrawlIsFaceUp = false;
    private float _agonyCrawlNextBloodTime = 0.50f;
    private Vector3 _lastCrawlBloodPos;
    private bool _fallBloodSpawned = false;
    private Vector3 _savedHipsWorldPos;
    private float _agonyCrawlGroundY = 0f;
    private float _agonyCrawlTargetHipsHeight = 0.18f;
    private bool _agonyAnimBaseCaptured = false;
    private float _agonyAnimBaseWorldOffsetY = 0f;

    public float DeadElapsed => _deadElapsed;

    private Rigidbody _chestRb;
    private Rigidbody _headRb;
    private Rigidbody _uArmLRb;
    private Rigidbody _lArmLRb;
    private Rigidbody _uArmRRb;
    private Rigidbody _lArmRRb;
    private Rigidbody _thighLRb;
    private Rigidbody _thighRRb;

    private struct FootHitboxLink
    {
        public Transform proxyTransform;
        public Transform footBone;
        public Transform toeBone;
        public Collider collider;
        public Vector3 localCenterOffset;
    }

    private readonly List<FootHitboxLink> _footHitboxLinks = new List<FootHitboxLink>(2);

    private void Awake()
    {
        _ai = GetComponent<EnemyAI>();
        _health = GetComponent<EnemyHealth>();
        _visual = GetComponent<EnemyVisualBridge>();
        _gore = GetComponent<EnemyGoreSystem>();
        _agent = GetComponent<NavMeshAgent>();
        _rootRb = GetComponent<Rigidbody>();

        AutoDiscoverReferences();
        CacheAgonyLimbBodies();
        CalibrateBoneLinksAndHipsAxes();
        EnsureCompleteHitboxCoverage();
        CacheVisualBoneHierarchy();
        ConfigureRigidbodiesAndCollisions();
        SetRagdollPhysicsActive(false, disableRaycasts: false);
    }

    private void Start()
    {
        IgnorePlayerColliderCollisions();
    }

    private void AutoDiscoverReferences()
    {
        if (targetAnimator == null)
        {
            targetAnimator = GetComponentInChildren<Animator>(true);
        }

        if (visualRoot == null)
        {
            visualRoot = targetAnimator != null ? targetAnimator.transform : transform;
        }

        if (hipsBone == null && targetAnimator != null && targetAnimator.isHuman)
        {
            hipsBone = targetAnimator.GetBoneTransform(HumanBodyBones.Hips);
        }

        if (hipsBone == null && visualRoot != null)
        {
            Transform[] children = visualRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == "Hips")
                {
                    hipsBone = children[i];
                    break;
                }
            }
        }

        if (ragdollRoot == null)
        {
            Transform foundRig = transform.Find("RagdollRig");
            if (foundRig != null) ragdollRoot = foundRig;
        }

        if ((ragdollBodies == null || ragdollBodies.Length == 0) && boneLinks != null && boneLinks.Length > 0)
        {
            List<Rigidbody> list = new List<Rigidbody>(boneLinks.Length);
            for (int i = 0; i < boneLinks.Length; i++)
            {
                if (boneLinks[i].ragBody != null) list.Add(boneLinks[i].ragBody);
            }
            ragdollBodies = list.ToArray();
        }

        if ((ragdollColliders == null || ragdollColliders.Length == 0) && boneLinks != null && boneLinks.Length > 0)
        {
            List<Collider> cols = new List<Collider>(boneLinks.Length);
            for (int i = 0; i < boneLinks.Length; i++)
            {
                if (boneLinks[i].ragCollider != null) cols.Add(boneLinks[i].ragCollider);
            }
            ragdollColliders = cols.ToArray();
        }

        if (boneLinks != null && boneLinks.Length > 0)
        {
            _ragHipsTransform = boneLinks[0].ragBone;
            _hipsRb = boneLinks[0].ragBody;
        }
        else if (ragdollBodies != null && ragdollBodies.Length > 0)
        {
            _hipsRb = ragdollBodies[0];
            _ragHipsTransform = _hipsRb != null ? _hipsRb.transform : hipsBone;
        }

        if (ragdollColliders != null)
        {
            for (int i = 0; i < ragdollColliders.Length && i < _colliderOriginalLayers.Length; i++)
            {
                _colliderOriginalLayers[i] = ragdollColliders[i] != null ? ragdollColliders[i].gameObject.layer : 0;
            }
        }
    }

    private void CalibrateBoneLinksAndHipsAxes()
    {
        if (boneLinks != null)
        {
            for (int i = 0; i < boneLinks.Length; i++)
            {
                BoneLink link = boneLinks[i];
                if (link.ragBone != null && link.visualBone != null)
                {
                    link.ragToVisualRotOffset = Quaternion.Inverse(link.ragBone.rotation) * link.visualBone.rotation;
                    boneLinks[i] = link;
                }
            }
        }

        Transform axisRef = _ragHipsTransform != null ? _ragHipsTransform : hipsBone;
        if (axisRef == null) return;

        Vector3 localFront = axisRef.InverseTransformDirection(transform.forward);
        if (localFront.sqrMagnitude > 0.0001f)
        {
            _hipsLocalFrontAxis = localFront.normalized;
        }

        Vector3 localUp = axisRef.InverseTransformDirection(transform.up);
        if (localUp.sqrMagnitude > 0.0001f)
        {
            _hipsLocalUpAxis = localUp.normalized;
        }
    }

    private void EnsureCompleteHitboxCoverage()
    {
        Rigidbody shinLRb = null;
        Rigidbody shinRRb = null;

        if (boneLinks != null)
        {
            for (int i = 0; i < boneLinks.Length; i++)
            {
                BoneLink link = boneLinks[i];
                if (link.ragBone == null) continue;
                string bName = link.ragBone.name;

                if (bName == "Rag_Hips" && link.ragCollider is BoxCollider hipsBox)
                {
                    hipsBox.size = new Vector3(
                        Mathf.Max(hipsBox.size.x, 0.36f),
                        Mathf.Max(hipsBox.size.y, 0.36f),
                        Mathf.Max(hipsBox.size.z, 0.28f));
                    hipsBox.center = new Vector3(hipsBox.center.x, 0.08f, hipsBox.center.z);
                }
                else if (bName == "Rag_Chest" && link.ragCollider is BoxCollider chestBox)
                {
                    chestBox.size = new Vector3(
                        Mathf.Max(chestBox.size.x, 0.38f),
                        Mathf.Max(chestBox.size.y, 0.54f),
                        Mathf.Max(chestBox.size.z, 0.28f));
                    chestBox.center = new Vector3(chestBox.center.x, -0.04f, chestBox.center.z);
                }
                else if ((bName == "Rag_ThighL" || bName == "Rag_ThighR") && link.ragCollider is CapsuleCollider thighCap)
                {
                    thighCap.radius = Mathf.Max(thighCap.radius, 0.125f);
                }
                else if (bName == "Rag_ShinL")
                {
                    shinLRb = link.ragBody;
                    if (link.ragCollider is CapsuleCollider shinLCap)
                    {
                        shinLCap.radius = Mathf.Max(shinLCap.radius, 0.105f);
                        shinLCap.height = Mathf.Max(shinLCap.height, 0.45f);
                        shinLCap.center = new Vector3(shinLCap.center.x, Mathf.Max(shinLCap.center.y, 0.22f), shinLCap.center.z);
                    }
                }
                else if (bName == "Rag_ShinR")
                {
                    shinRRb = link.ragBody;
                    if (link.ragCollider is CapsuleCollider shinRCap)
                    {
                        shinRCap.radius = Mathf.Max(shinRCap.radius, 0.105f);
                        shinRCap.height = Mathf.Max(shinRCap.height, 0.45f);
                        shinRCap.center = new Vector3(shinRCap.center.x, Mathf.Max(shinRCap.center.y, 0.22f), shinRCap.center.z);
                    }
                }
            }
        }

        _footHitboxLinks.Clear();
        if (ragdollRoot != null)
        {
            Transform footL = (targetAnimator != null && targetAnimator.isHuman)
                ? targetAnimator.GetBoneTransform(HumanBodyBones.LeftFoot)
                : null;
            if (footL == null) footL = FindChildRecursive(visualRoot, "foot.l");

            Transform toeL = (targetAnimator != null && targetAnimator.isHuman)
                ? targetAnimator.GetBoneTransform(HumanBodyBones.LeftToes)
                : null;
            if (toeL == null && footL != null && footL.childCount > 0) toeL = footL.GetChild(0);

            Transform footR = (targetAnimator != null && targetAnimator.isHuman)
                ? targetAnimator.GetBoneTransform(HumanBodyBones.RightFoot)
                : null;
            if (footR == null) footR = FindChildRecursive(visualRoot, "foot.r");

            Transform toeR = (targetAnimator != null && targetAnimator.isHuman)
                ? targetAnimator.GetBoneTransform(HumanBodyBones.RightToes)
                : null;
            if (toeR == null && footR != null && footR.childCount > 0) toeR = footR.GetChild(0);

            var colList = new List<Collider>((ragdollColliders != null ? ragdollColliders.Length : 0) + 2);
            if (ragdollColliders != null)
            {
                for (int i = 0; i < ragdollColliders.Length; i++)
                {
                    if (ragdollColliders[i] != null) colList.Add(ragdollColliders[i]);
                }
            }

            CreateFootProxyHitbox("Rag_FootL", footL, toeL, shinLRb, colList);
            CreateFootProxyHitbox("Rag_FootR", footR, toeR, shinRRb, colList);

            ragdollColliders = colList.ToArray();
            for (int i = 0; i < ragdollColliders.Length && i < _colliderOriginalLayers.Length; i++)
            {
                _colliderOriginalLayers[i] = ragdollColliders[i] != null ? ragdollColliders[i].gameObject.layer : 0;
            }
        }

        SyncFootHitboxesToVisual();
    }

    private void CreateFootProxyHitbox(string proxyName, Transform footBone, Transform toeBone, Rigidbody shinRb, List<Collider> colList)
    {
        if (footBone == null || ragdollRoot == null) return;
        if (ragdollRoot.Find(proxyName) != null) return;

        GameObject go = new GameObject(proxyName);
        go.tag = "Enemy";
        go.transform.SetParent(ragdollRoot, false);
        go.transform.localScale = Vector3.one;

        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.14f, 0.15f, 0.28f);
        bc.center = Vector3.zero;

        EnemyHitbox hb = go.AddComponent<EnemyHitbox>();
        hb.owner = _health;
        hb.damageMultiplier = 0.85f;
        hb.isHeadshot = false;
        hb.hitZone = EnemyHitZone.Legs;
        hb.overrideBoneBody = shinRb;

        _footHitboxLinks.Add(new FootHitboxLink
        {
            proxyTransform = go.transform,
            footBone = footBone,
            toeBone = toeBone,
            collider = bc,
            localCenterOffset = new Vector3(0f, -0.05f, 0.06f)
        });

        colList.Add(bc);
    }

    private void SyncFootHitboxesToVisual()
    {
        if (_footHitboxLinks.Count == 0) return;

        for (int i = 0; i < _footHitboxLinks.Count; i++)
        {
            FootHitboxLink link = _footHitboxLinks[i];
            if (link.proxyTransform == null || link.footBone == null) continue;

            Quaternion bootRot;
            Vector3 footToToe = link.toeBone != null ? (link.toeBone.position - link.footBone.position) : Vector3.zero;
            if (_state == RagdollState.Animated || _state == RagdollState.GettingUp)
            {
                Vector3 flatDir = new Vector3(footToToe.x, 0f, footToToe.z);
                Vector3 fwd = flatDir.sqrMagnitude > 0.0004f ? flatDir.normalized : transform.forward;
                bootRot = Quaternion.LookRotation(fwd, Vector3.up);
            }
            else
            {
                bootRot = footToToe.sqrMagnitude > 0.0004f
                    ? Quaternion.LookRotation(footToToe.normalized, link.footBone.up)
                    : link.footBone.rotation;
            }

            Vector3 worldCenter = link.footBone.position + (bootRot * link.localCenterOffset);
            link.proxyTransform.SetPositionAndRotation(worldCenter, bootRot);
        }
    }

    private static Transform FindChildRecursive(Transform root, string targetName)
    {
        if (root == null) return null;
        if (root.name == targetName) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChildRecursive(root.GetChild(i), targetName);
            if (found != null) return found;
        }
        return null;
    }

    private void CacheVisualBoneHierarchy()
    {
        _otherVisualBones.Clear();
        _otherBoneBlendLag.Clear();
        if (visualRoot == null) return;

        Transform searchRoot = hipsBone != null ? hipsBone : visualRoot;
        Transform[] all = searchRoot.GetComponentsInChildren<Transform>(false);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || t == visualRoot || t == hipsBone) continue;
            if (t.GetComponent<Renderer>() != null) continue;
            if (t.GetComponent<EnemyWeaponSocket>() != null) continue;
            if (t.GetComponentInParent<EnemyWeaponSocket>() != null) continue;
            _otherVisualBones.Add(t);

            int depth = 0;
            Transform cur = t;
            while (cur != null && cur != hipsBone && cur != visualRoot && depth < 8)
            {
                depth++;
                cur = cur.parent;
            }
            float lag = Mathf.Clamp((depth - 1) * 0.032f, 0f, 0.14f);
            _otherBoneBlendLag.Add(lag);
        }

        _savedOtherLocalRot = new Quaternion[_otherVisualBones.Count];
    }

    private void ConfigureRigidbodiesAndCollisions()
    {
        if (ragdollBodies != null)
        {
            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                Rigidbody rb = ragdollBodies[i];
                if (rb == null) continue;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.linearDamping = 0.08f;
                rb.angularDamping = 0.45f;
                rb.solverIterations = 8;
                rb.solverVelocityIterations = 2;
                rb.maxDepenetrationVelocity = 3.5f;
                rb.maxAngularVelocity = 16f;
            }
        }

        if (ragdollColliders == null || ragdollColliders.Length < 2) return;

        for (int i = 0; i < ragdollColliders.Length; i++)
        {
            Collider a = ragdollColliders[i];
            if (a == null) continue;

            for (int j = i + 1; j < ragdollColliders.Length; j++)
            {
                Collider b = ragdollColliders[j];
                if (b == null) continue;
                Physics.IgnoreCollision(a, b, true);
            }
        }
    }

    private void IgnorePlayerColliderCollisions()
    {
        if (ragdollColliders == null || ragdollColliders.Length == 0) return;

        GameObject playerGo = Player1.Instance != null ? Player1.Instance.gameObject : GameObject.Find("Character");
        if (playerGo == null) return;

        Collider[] playerCols = playerGo.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < playerCols.Length; i++)
        {
            Collider pCol = playerCols[i];
            if (pCol == null) continue;
            for (int j = 0; j < ragdollColliders.Length; j++)
            {
                Collider rCol = ragdollColliders[j];
                if (rCol != null)
                {
                    Physics.IgnoreCollision(pCol, rCol, true);
                }
            }
        }
    }

    public Vector3 GetRagdollWorldPosition()
    {
        if (_state != RagdollState.Animated)
        {
            if (_ragHipsTransform != null) return _ragHipsTransform.position;
            if (hipsBone != null) return hipsBone.position;
        }
        return transform.position;
    }

    private void SyncRagdollToVisualImmediate(bool syncPhysics)
    {
        if (boneLinks == null) return;

        for (int i = 0; i < boneLinks.Length; i++)
        {
            BoneLink link = boneLinks[i];
            if (link.ragBone == null || link.visualBone == null) continue;
            Quaternion targetRagRot = link.visualBone.rotation * Quaternion.Inverse(link.ragToVisualRotOffset);
            link.ragBone.SetPositionAndRotation(link.visualBone.position, targetRagRot);
        }

        SyncFootHitboxesToVisual();

        if (syncPhysics)
        {
            Physics.SyncTransforms();
        }
    }

    private void ApplyRagdollToVisual()
    {
        if (boneLinks == null) return;

        for (int i = 0; i < boneLinks.Length; i++)
        {
            BoneLink link = boneLinks[i];
            if (link.ragBone == null || link.visualBone == null) continue;

            Quaternion targetVisualRot = link.ragBone.rotation * link.ragToVisualRotOffset;
            if (link.syncPosition)
            {
                link.visualBone.SetPositionAndRotation(link.ragBone.position, targetVisualRot);
            }
            else
            {
                // Çocuk kemiklere SADECE rotasyon verilir; pozisyon asla ezilmez (spagetti imkansız)
                link.visualBone.rotation = targetVisualRot;
            }
        }

        SyncFootHitboxesToVisual();
    }

    public void EnterRagdollKnockdown(Vector3 impulseVelocity, Vector3 hitPoint, float groundDuration = -1f, bool enableWallSlam = false)
    {
        if (_state == RagdollState.RagdollDead || !HasRagdollSetup)
            return;

        bool wasAlreadyRagdoll = _state == RagdollState.RagdollKnockdown;
        _state = RagdollState.RagdollKnockdown;
        _requiredGroundDuration = groundDuration > 0.1f ? groundDuration : defaultKnockdownDuration;
        _groundSettleTimer = 0f;
        _totalRagdollTimer = 0f;
        _fallBloodSpawned = false;
        _wallSlamArmed = enableWallSlam;
        _wallSlamWindow = 0.85f;

        if (!wasAlreadyRagdoll)
        {
            SyncRagdollToVisualImmediate(syncPhysics: true);
        }

        DisableNavigationAndAnimator();
        _ai?.SetExternalLock(true);
        _visual?.SetFullBodyOverride(true);
        _visual?.SetTelegraph(false, Color.black);

        SetRagdollPhysicsActive(true, disableRaycasts: false, preserveExistingVelocities: wasAlreadyRagdoll);
        ApplyImpulseVelocity(impulseVelocity, hitPoint, maxSpeed: 12f);
    }

    public void EnterRagdollDead(
        Vector3 impulseVelocity,
        Vector3 hitPoint,
        Rigidbody hitBoneRb = null,
        Vector3 inheritedVelocity = default,
        EnemyHitZone hitZone = EnemyHitZone.Chest,
        bool isFullBodyBlast = false)
    {
        if (!HasRagdollSetup) return;

        bool wasAlreadyRagdoll = _state == RagdollState.RagdollKnockdown || _state == RagdollState.RagdollDead;
        _state = RagdollState.RagdollDead;
        _wallSlamArmed = false;
        _wallSlamWindow = 0f;
        if (!wasAlreadyRagdoll)
        {
            _deadElapsed = 0f;
        }

        if (!wasAlreadyRagdoll)
        {
            SyncRagdollToVisualImmediate(syncPhysics: true);
        }

        DisableNavigationAndAnimator();
        _visual?.SetFullBodyOverride(true);
        _visual?.SetTelegraph(false, Color.black);

        SetRagdollPhysicsActive(true, disableRaycasts: false, preserveExistingVelocities: wasAlreadyRagdoll);

        if (!wasAlreadyRagdoll && inheritedVelocity.sqrMagnitude > 0.01f && ragdollBodies != null)
        {
            Vector3 carryVel = Vector3.ClampMagnitude(inheritedVelocity, 12f) * 0.80f;
            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                Rigidbody rb = ragdollBodies[i];
                if (rb != null && !rb.isKinematic)
                {
                    rb.linearVelocity = carryVel;
                }
            }
        }

        ApplyLocalizedDeathImpulse(impulseVelocity, hitPoint, hitBoneRb, hitZone, isFullBodyBlast);
    }

    public void ApplyBulletCorpseHit(Rigidbody hitBoneRb, Vector3 hitDirection, Vector3 hitPoint, int weaponId, bool isHeadshot)
    {
        if (!HasRagdollSetup) return;

        // Sürünme (Agony Crawl) animasyonu sırasındayken ateş edilirse animasyonu ANINDA kes ve tam ölü ragdoll'a sal
        if (_state == RagdollState.BlendingToAgonyCrawl || _state == RagdollState.AgonyCrawling)
        {
            CollapseAgonyCrawlToRagdoll();
        }
        else if (_agonyActive && (isHeadshot || _agonyWaitElapsed >= 0.50f || _agonyElapsed >= 0.65f))
        {
            // Aynı karede/patlamada gelen pompalı saçmaları bekleme/can çekişmeyi anında iptal etmesin;
            // kafadan vuruşta veya bilinçli takip atışında acıyı kes (mercy shot)
            StopAgonyImmediately();
        }

        if (_state != RagdollState.RagdollDead && _state != RagdollState.RagdollKnockdown)
        {
            EnterRagdollDead(hitDirection.normalized * 6.0f, hitPoint);
            return;
        }

        Vector3 dir = hitDirection.sqrMagnitude > 0.001f ? hitDirection.normalized : -transform.forward;
        dir.y = Mathf.Max(0.14f, dir.y + 0.18f);
        dir.Normalize();

        float baseSpeed = weaponId == 2 ? 6.5f : (weaponId == 3 ? 5.0f : 4.2f);
        if (isHeadshot) baseSpeed *= 1.25f;

        Vector3 impulse = dir * baseSpeed;
        if (hitBoneRb != null && !hitBoneRb.isKinematic)
        {
            hitBoneRb.AddForceAtPosition(impulse * 1.15f, hitPoint, ForceMode.VelocityChange);
        }
        if (_hipsRb != null && !_hipsRb.isKinematic && _hipsRb != hitBoneRb)
        {
            _hipsRb.AddForce(impulse * 0.45f, ForceMode.VelocityChange);
        }

        if (_visual != null)
        {
            _visual.SpawnHitSparks(hitPoint, -dir, isHeadshot, dir, weaponId, false);
        }

        Transform targetBone = ResolveVisualBoneForHit(hitBoneRb, hitBoneRb != null ? hitBoneRb.name : "", hitPoint);
        Vector3 outwardNormal = hitDirection.sqrMagnitude > 0.001f ? -hitDirection.normalized : Vector3.up;
        EnemyBloodVFXSystem.EnsureInstance().SpawnBodyBulletWound(gameObject, targetBone, hitPoint, outwardNormal);
    }

    public Transform ResolveVisualBoneForHit(Rigidbody hitBoneRb, string hitBoneName, Vector3 fallbackHitPoint)
    {
        if (boneLinks != null)
        {
            if (hitBoneRb != null)
            {
                for (int i = 0; i < boneLinks.Length; i++)
                {
                    if (boneLinks[i].ragBody == hitBoneRb && boneLinks[i].visualBone != null)
                    {
                        return boneLinks[i].visualBone;
                    }
                }
            }

            if (!string.IsNullOrEmpty(hitBoneName))
            {
                string resolvedName = hitBoneName;
                if (resolvedName == "Rag_FootL") resolvedName = "Rag_ShinL";
                else if (resolvedName == "Rag_FootR") resolvedName = "Rag_ShinR";

                for (int i = 0; i < boneLinks.Length; i++)
                {
                    if (boneLinks[i].ragBone != null
                        && boneLinks[i].ragBone.name == resolvedName
                        && boneLinks[i].visualBone != null)
                    {
                        return boneLinks[i].visualBone;
                    }
                }
            }

            Transform closest = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < boneLinks.Length; i++)
            {
                Transform vb = boneLinks[i].visualBone;
                if (vb == null) continue;
                float dSq = (vb.position - fallbackHitPoint).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    closest = vb;
                }
            }
            if (closest != null) return closest;
        }

        return hipsBone != null ? hipsBone : transform;
    }

    public void ApplyExternalImpulse(Vector3 impulseVelocity, Vector3 hitPoint)
    {
        if (!HasRagdollSetup) return;

        if (_state == RagdollState.RagdollDead && _corpseFrozen)
        {
            WakeFrozenCorpse();
        }

        if (_state == RagdollState.BlendingToAgonyCrawl || _state == RagdollState.AgonyCrawling)
        {
            CollapseAgonyCrawlToRagdoll();
        }
        else if (_state == RagdollState.RagdollDead && _agonyActive)
        {
            StopAgonyImmediately();
        }

        if (_state != RagdollState.RagdollKnockdown && _state != RagdollState.RagdollDead)
            return;

        ApplyImpulseVelocity(impulseVelocity, hitPoint, maxSpeed: 12f);
        if (_state == RagdollState.RagdollKnockdown)
        {
            _groundSettleTimer = Mathf.Min(_groundSettleTimer, _requiredGroundDuration * 0.5f);
        }
    }

    private void DisableNavigationAndAnimator()
    {
        if (_agent != null && _agent.enabled)
        {
            if (_agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
            }
            _agent.enabled = false;
        }

        if (_rootRb != null)
        {
            if (!_rootRb.isKinematic)
            {
                _rootRb.linearVelocity = Vector3.zero;
                _rootRb.angularVelocity = Vector3.zero;
            }
            _rootRb.isKinematic = true;
            _rootRb.useGravity = false;
        }

        if (targetAnimator != null && targetAnimator.enabled)
        {
            targetAnimator.speed = 1f;
            targetAnimator.enabled = false;
        }
    }

    private void SetRagdollPhysicsActive(bool active, bool disableRaycasts, bool preserveExistingVelocities = false)
    {
        if (ragdollBodies != null)
        {
            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                Rigidbody rb = ragdollBodies[i];
                if (rb == null) continue;

                if ((!preserveExistingVelocities || !active) && !rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }

                rb.collisionDetectionMode = active ? CollisionDetectionMode.ContinuousSpeculative : CollisionDetectionMode.Discrete;
                rb.interpolation = active ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
                rb.isKinematic = !active;
                rb.useGravity = active;

                if (active)
                {
                    if (!preserveExistingVelocities)
                    {
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
                    rb.WakeUp();
                }
            }
        }

        if (ragdollColliders != null)
        {
            for (int i = 0; i < ragdollColliders.Length; i++)
            {
                Collider col = ragdollColliders[i];
                if (col == null) continue;
                col.enabled = true;
                int origLayer = i < _colliderOriginalLayers.Length ? _colliderOriginalLayers[i] : 0;
                col.gameObject.layer = disableRaycasts ? 2 : origLayer;
            }
        }
    }

    private void ApplyImpulseVelocity(Vector3 impulseVelocity, Vector3 hitPoint, float maxSpeed)
    {
        if (impulseVelocity.sqrMagnitude < 0.0001f || ragdollBodies == null || ragdollBodies.Length == 0)
            return;

        Vector3 clampedVel = Vector3.ClampMagnitude(impulseVelocity, maxSpeed);

        if (_hipsRb != null && !_hipsRb.isKinematic)
        {
            _hipsRb.AddForce(clampedVel * 0.65f, ForceMode.VelocityChange);
        }

        Rigidbody nearest = null;
        float bestDistSq = float.MaxValue;
        for (int i = 0; i < ragdollBodies.Length; i++)
        {
            Rigidbody rb = ragdollBodies[i];
            if (rb == null || rb.isKinematic) continue;
            float dSq = (rb.worldCenterOfMass - hitPoint).sqrMagnitude;
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                nearest = rb;
            }
        }

        if (nearest != null)
        {
            nearest.AddForce(clampedVel * 0.85f, ForceMode.VelocityChange);
            Vector3 torqueAxis = Vector3.Cross(Vector3.up, clampedVel.normalized);
            if (torqueAxis.sqrMagnitude > 0.01f)
            {
                nearest.AddTorque(torqueAxis.normalized * Mathf.Min(4.5f, clampedVel.magnitude * 0.40f), ForceMode.VelocityChange);
            }
        }
    }

    private void ApplyLocalizedDeathImpulse(
        Vector3 impulseVelocity,
        Vector3 hitPoint,
        Rigidbody hitBoneRb,
        EnemyHitZone hitZone,
        bool isFullBodyBlast)
    {
        if (impulseVelocity.sqrMagnitude < 0.0001f || ragdollBodies == null || ragdollBodies.Length == 0)
            return;

        float maxSpeed = isFullBodyBlast ? 15f : 11f;
        Vector3 clampedVel = Vector3.ClampMagnitude(impulseVelocity, maxSpeed);

        Rigidbody targetRb = (hitBoneRb != null && !hitBoneRb.isKinematic) ? hitBoneRb : null;
        if (targetRb == null)
        {
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                Rigidbody rb = ragdollBodies[i];
                if (rb == null || rb.isKinematic) continue;
                float dSq = (rb.worldCenterOfMass - hitPoint).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    targetRb = rb;
                }
            }
        }

        if (isFullBodyBlast)
        {
            if (targetRb != null)
            {
                targetRb.AddForceAtPosition(clampedVel * 1.05f, hitPoint, ForceMode.VelocityChange);
            }
            if (_hipsRb != null && !_hipsRb.isKinematic && _hipsRb != targetRb)
            {
                _hipsRb.AddForce(clampedVel * 0.65f, ForceMode.VelocityChange);
            }

            const float blastRadius = 0.65f;
            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                Rigidbody rb = ragdollBodies[i];
                if (rb == null || rb.isKinematic || rb == targetRb || rb == _hipsRb) continue;
                float dist = Vector3.Distance(rb.worldCenterOfMass, hitPoint);
                if (dist < blastRadius)
                {
                    float weight = 0.35f * (1f - dist / blastRadius);
                    rb.AddForce(clampedVel * weight, ForceMode.VelocityChange);
                }
            }
            return;
        }

        if (targetRb != null)
        {
            targetRb.AddForceAtPosition(clampedVel * 1.35f, hitPoint, ForceMode.VelocityChange);
        }

        const float neighborRadius = 0.55f;
        for (int i = 0; i < ragdollBodies.Length; i++)
        {
            Rigidbody rb = ragdollBodies[i];
            if (rb == null || rb.isKinematic || rb == targetRb) continue;
            float dist = Vector3.Distance(rb.worldCenterOfMass, hitPoint);
            if (dist < neighborRadius)
            {
                float weight = Mathf.Lerp(0.38f, 0.22f, dist / neighborRadius);
                rb.AddForce(clampedVel * weight, ForceMode.VelocityChange);
            }
        }

        if ((hitZone == EnemyHitZone.Chest || hitZone == EnemyHitZone.Groin) &&
            _hipsRb != null && !_hipsRb.isKinematic && _hipsRb != targetRb)
        {
            _hipsRb.AddForce(clampedVel * 0.28f, ForceMode.VelocityChange);
        }
    }

    private void CacheAgonyLimbBodies()
    {
        if (boneLinks == null) return;
        for (int i = 0; i < boneLinks.Length; i++)
        {
            BoneLink link = boneLinks[i];
            if (link.ragBone == null || link.ragBody == null) continue;
            switch (link.ragBone.name)
            {
                case "Rag_Chest": _chestRb = link.ragBody; break;
                case "Rag_Head": _headRb = link.ragBody; break;
                case "Rag_UpperArmL": _uArmLRb = link.ragBody; break;
                case "Rag_LowerArmL": _lArmLRb = link.ragBody; break;
                case "Rag_UpperArmR": _uArmRRb = link.ragBody; break;
                case "Rag_LowerArmR": _lArmRRb = link.ragBody; break;
                case "Rag_ThighL": _thighLRb = link.ragBody; break;
                case "Rag_ThighR": _thighRRb = link.ragBody; break;
            }
        }
    }

    private void SetAgonyDamping(bool relaxed)
    {
        if (_agonyDampingRelaxed == relaxed) return;
        _agonyDampingRelaxed = relaxed;
        float angDamp = relaxed ? 0.14f : 0.45f;

        if (_chestRb != null) _chestRb.angularDamping = angDamp;
        if (_headRb != null) _headRb.angularDamping = angDamp;
        if (_uArmLRb != null) _uArmLRb.angularDamping = angDamp;
        if (_lArmLRb != null) _lArmLRb.angularDamping = angDamp;
        if (_uArmRRb != null) _uArmRRb.angularDamping = angDamp;
        if (_lArmRRb != null) _lArmRRb.angularDamping = angDamp;
        if (_thighLRb != null) _thighLRb.angularDamping = angDamp;
        if (_thighRRb != null) _thighRRb.angularDamping = angDamp;
    }

    public void BeginAgonyBleedout(float duration)
    {
        if (_state != RagdollState.RagdollDead || !HasRagdollSetup)
            return;

        if (_gore == null) _gore = GetComponent<EnemyGoreSystem>();
        if (_gore != null && _gore.IsLimbSevered(EnemyGoreSystem.GoreLimb.Head))
            return;

        _agonyActive = true;
        _agonyElapsed = 0f;
        _agonyWaitElapsed = 0f;
        _agonyCrawlElapsed = 0f;
        float minDur = Mathf.Max(0.8f, agonyCrawlMinDuration);
        float maxDur = Mathf.Max(minDur, agonyCrawlDuration);
        _agonyDuration = randomizeAgonyCrawlDuration
            ? RollAgonyCrawlTargetDuration()
            : Mathf.Clamp(duration, minDur, maxDur);
        _agonySeed = UnityEngine.Random.Range(0f, 100f);
        _agonyNextBloodPulseTime = 0.45f;
        _agonyCrawlNextBloodTime = 0.50f;

        bool canAnimatedCrawl = useAnimatedAgonyCrawl
                                && targetAnimator != null
                                && targetAnimator.runtimeAnimatorController != null;

        if (canAnimatedCrawl)
        {
            _agonyCrawlPending = true;
            SetAgonyDamping(false);
        }
        else
        {
            _agonyCrawlPending = false;
            SetAgonyDamping(true);
        }

        if (_gore != null)
        {
            _gore.PlayAgonyGroan();
        }
    }

    public void StopAgonyImmediately()
    {
        _agonyActive = false;
        _agonyCrawlPending = false;
        SetAgonyDamping(false);

        if (_state == RagdollState.BlendingToAgonyCrawl || _state == RagdollState.AgonyCrawling)
        {
            CollapseAgonyCrawlToRagdoll();
        }
    }

    private void BeginBlendToAgonyCrawl()
    {
        if (hipsBone == null || targetAnimator == null || targetAnimator.runtimeAnimatorController == null)
        {
            _agonyCrawlPending = false;
            _agonyActive = false;
            return;
        }

        ApplyRagdollToVisual();

        Transform axisRef = _ragHipsTransform != null ? _ragHipsTransform : hipsBone;
        Vector3 worldFront = axisRef.TransformDirection(_hipsLocalFrontAxis);
        bool isFaceUp = worldFront.y > 0f;
        _agonyCrawlIsFaceUp = isFaceUp;

        Vector3 savedHipsWorldPos = hipsBone.position;
        Quaternion savedHipsWorldRot = hipsBone.rotation;

        for (int i = 0; i < _otherVisualBones.Count; i++)
        {
            Transform b = _otherVisualBones[i];
            if (b == null) continue;
            _savedOtherLocalRot[i] = b.localRotation;
        }

        float groundY = SampleGroundY(savedHipsWorldPos, staticFloorOnly: true);
        Vector3 spineUpWorld = axisRef.TransformDirection(_hipsLocalUpAxis);
        Vector3 spineFlat = new Vector3(spineUpWorld.x, 0f, spineUpWorld.z);
        Vector3 desiredForward = spineFlat.sqrMagnitude > 0.002f
            ? (isFaceUp ? -spineFlat.normalized : spineFlat.normalized)
            : transform.forward;

        Quaternion targetRootRot = Quaternion.LookRotation(desiredForward, Vector3.up);
        float extraYaw = isFaceUp ? faceUpYawOffsetDeg : faceDownYawOffsetDeg;
        if (Mathf.Abs(extraYaw) > 0.01f)
        {
            targetRootRot *= Quaternion.Euler(0f, extraYaw, 0f);
        }

        SetRagdollPhysicsActive(false, disableRaycasts: false);
        transform.SetPositionAndRotation(new Vector3(savedHipsWorldPos.x, groundY, savedHipsWorldPos.z), targetRootRot);
        if (visualRoot != null && visualRoot != transform)
        {
            visualRoot.localPosition = Vector3.zero;
            visualRoot.localRotation = Quaternion.identity;
        }

        hipsBone.SetPositionAndRotation(savedHipsWorldPos, savedHipsWorldRot);
        _savedHipsLocalPos = hipsBone.localPosition;
        _savedHipsLocalRot = hipsBone.localRotation;
        _savedHipsWorldPos = savedHipsWorldPos;
        _agonyCrawlGroundY = groundY;
        _agonyCrawlTargetHipsHeight = Mathf.Clamp(savedHipsWorldPos.y - groundY, 0.13f, 0.24f);
        _agonyAnimBaseCaptured = false;
        _agonyAnimBaseWorldOffsetY = 0f;

        _state = RagdollState.BlendingToAgonyCrawl;
        _blendElapsed = 0f;
        _agonyCrawlElapsed = 0f;
        _activeAgonyCrawlTargetDuration = RollAgonyCrawlTargetDuration();
        _agonyCrawlMoveElapsed = 0f;
        _agonyCrawlNextBloodTime = 0.35f;
        _lastCrawlBloodPos = hipsBone != null ? hipsBone.position : transform.position;
        _agonyCrawlPending = false;

        targetAnimator.applyRootMotion = false;
        targetAnimator.enabled = true;

        bool started = _visual != null && _visual.PlayAgonyCrawlImmediate(isFaceUp, 0.05f);
        if (!started)
        {
            Debug.LogWarning($"[AgonyCrawl] {name} failed to start crawl animation; falling back to ragdoll.");
            CollapseAgonyCrawlToRagdoll();
        }
    }

    private void CollapseAgonyCrawlToRagdoll()
    {
        if (_visual != null)
        {
            _visual.StopAgonyCrawlVisual();
        }

        if (targetAnimator != null && targetAnimator.enabled)
        {
            targetAnimator.speed = 1f;
            targetAnimator.enabled = false;
        }

        _agonyActive = false;
        _agonyCrawlPending = false;
        SetAgonyDamping(false);

        if (_state == RagdollState.RagdollDead)
            return;

        _state = RagdollState.RagdollDead;
        SyncRagdollToVisualImmediate(syncPhysics: true);
        SetRagdollPhysicsActive(true, disableRaycasts: false, preserveExistingVelocities: false);
    }

    private void UpdateAgonyFixed(float fdt)
    {
        if (!_agonyActive || _state != RagdollState.RagdollDead)
            return;

        if (_gore == null) _gore = GetComponent<EnemyGoreSystem>();
        if (_gore != null && _gore.IsLimbSevered(EnemyGoreSystem.GoreLimb.Head))
        {
            StopAgonyImmediately();
            return;
        }

        _agonyElapsed += fdt;
        if (_agonyElapsed >= _agonyDuration)
        {
            StopAgonyImmediately();
            return;
        }

        // İlk 0.20 sn çarpma ivmesi aksın, hemen ardından belirgin RDR2 tarzı can çekişme başlasın
        if (_agonyElapsed < 0.20f)
            return;

        float fadeIn = Mathf.Clamp01((_agonyElapsed - 0.20f) / 0.25f);
        float fadeOut = Mathf.Clamp01((_agonyDuration - _agonyElapsed) / 1.25f);
        float baseStrength = fadeIn * fadeOut;
        if (baseStrength <= 0.01f) return;

        float t = _agonyElapsed + _agonySeed;
        // Tekdüze titreşim yerine gerçekçi spazm ve acıyla gerilme dalgaları
        float spasm = 0.35f + 0.65f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.7f)), 2f);
        float strength = baseStrength * (0.75f + 0.55f * spasm);

        bool leftArmSevered = _gore != null && _gore.IsLimbSevered(EnemyGoreSystem.GoreLimb.LeftArm);
        bool rightArmSevered = _gore != null && _gore.IsLimbSevered(EnemyGoreSystem.GoreLimb.RightArm);
        bool leftLegSevered = _gore != null && _gore.IsLimbSevered(EnemyGoreSystem.GoreLimb.LeftLeg);
        bool rightLegSevered = _gore != null && _gore.IsLimbSevered(EnemyGoreSystem.GoreLimb.RightLeg);

        // 1. Uzuv/göğüs yarasını tutma hedefi: bacak koptuysa eller kalça/uyluğa doğru uzansın; değilse göğüse
        Vector3 baseTargetPos = (leftLegSevered || rightLegSevered) && _hipsRb != null
            ? _hipsRb.worldCenterOfMass
            : (_chestRb != null ? _chestRb.worldCenterOfMass : (_hipsRb != null ? _hipsRb.worldCenterOfMass : transform.position));
        Vector3 reachTarget = baseTargetPos + Vector3.up * 0.42f;

        if (!leftArmSevered)
        {
            float reachL = Mathf.Max(0f, Mathf.Sin(t * 3.8f));
            ApplyAgonyTorque(_uArmLRb, new Vector3(Mathf.Sin(t * 4.4f), Mathf.Cos(t * 3.5f), -0.65f) * (58f * strength));
            ApplyAgonyTorque(_lArmLRb, new Vector3(Mathf.Cos(t * 5.9f), Mathf.Sin(t * 4.8f), 0.75f) * (78f * strength));
            if (_lArmLRb != null && !_lArmLRb.isKinematic && reachL > 0.08f)
            {
                Vector3 pullDir = (reachTarget - _lArmLRb.worldCenterOfMass).normalized;
                _lArmLRb.AddForce(pullDir * (30f * reachL * strength), ForceMode.Acceleration);
            }
        }

        if (!rightArmSevered)
        {
            float reachR = Mathf.Max(0f, Mathf.Sin(t * 3.5f + 1.9f));
            ApplyAgonyTorque(_uArmRRb, new Vector3(Mathf.Cos(t * 4.2f), Mathf.Sin(t * 3.3f), 0.65f) * (58f * strength));
            ApplyAgonyTorque(_lArmRRb, new Vector3(Mathf.Sin(t * 5.6f), Mathf.Cos(t * 4.6f), -0.75f) * (78f * strength));
            if (_lArmRRb != null && !_lArmRRb.isKinematic && reachR > 0.08f)
            {
                Vector3 pullDir = (reachTarget - _lArmRRb.worldCenterOfMass).normalized;
                _lArmRRb.AddForce(pullDir * (32f * reachR * strength), ForceMode.Acceleration);
            }
        }

        // 2. Gövde/göğüs kıvranması & acıyla kafayı yerden kaldırma/çevirme
        ApplyAgonyTorque(_chestRb, new Vector3(Mathf.Sin(t * 2.8f) * 32f, Mathf.Cos(t * 3.4f) * 48f, Mathf.Sin(t * 2.1f) * 28f) * strength);
        ApplyAgonyTorque(_headRb, new Vector3(Mathf.Sin(t * 3.6f) * 38f, Mathf.Cos(t * 4.2f) * 56f, Mathf.Sin(t * 2.5f) * 26f) * strength);
        if (_headRb != null && !_headRb.isKinematic)
        {
            float headLift = Mathf.Max(0f, Mathf.Sin(t * 2.5f + 0.6f));
            _headRb.AddForce(Vector3.up * (14f * headLift * strength), ForceMode.Acceleration);
        }

        // 3. Sağlam bacaklarda acıyla tekmeleme / çekme seğirmesi
        if (!leftLegSevered)
        {
            ApplyAgonyTorque(_thighLRb, new Vector3(Mathf.Sin(t * 5.2f) * 44f, 0f, Mathf.Cos(t * 3.7f) * 24f) * strength);
        }
        if (!rightLegSevered)
        {
            ApplyAgonyTorque(_thighRRb, new Vector3(Mathf.Cos(t * 4.9f + 1.1f) * 44f, 0f, Mathf.Sin(t * 3.5f) * 24f) * strength);
        }

        // 4. Çırpınırken yere yeni kan lekesi + kopan damardan nabız
        if (_agonyElapsed >= _agonyNextBloodPulseTime)
        {
            _agonyNextBloodPulseTime = _agonyElapsed + 0.45f;
            if (_hipsRb != null && EnemyBloodVFXSystem.Instance != null)
            {
                EnemyBloodVFXSystem.Instance.SpawnDripDecal(_hipsRb.position, 0.90f);
            }
            if (_gore != null)
            {
                _gore.PulseActiveStumps();
            }
        }
    }

    private static void ApplyAgonyTorque(Rigidbody rb, Vector3 torqueAccel)
    {
        if (rb == null || rb.isKinematic) return;
        rb.WakeUp();
        rb.AddTorque(torqueAccel, ForceMode.Acceleration);
    }

    private void FixedUpdate()
    {
        if (_state == RagdollState.RagdollDead)
        {
            _deadElapsed += Time.fixedDeltaTime;
            if (_agonyActive && !_agonyCrawlPending)
            {
                UpdateAgonyFixed(Time.fixedDeltaTime);
            }
            return;
        }

        if (_state != RagdollState.RagdollKnockdown || !_wallSlamArmed || _hipsRb == null)
            return;

        _wallSlamWindow -= Time.fixedDeltaTime;
        if (_wallSlamWindow <= 0f)
        {
            _wallSlamArmed = false;
            return;
        }

        Vector3 vel = _hipsRb.linearVelocity;
        Vector3 horizVel = new Vector3(vel.x, 0f, vel.z);
        float horizSpeed = horizVel.magnitude;
        if (horizSpeed < wallSlamMinSpeed) return;

        Vector3 dir = horizVel / horizSpeed;
        float castDist = horizSpeed * Time.fixedDeltaTime + 0.36f;
        int hits = Physics.SphereCastNonAlloc(
            _hipsRb.worldCenterOfMass,
            0.28f,
            dir,
            _hitBuffer,
            castDist,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits; i++)
        {
            RaycastHit hit = _hitBuffer[i];
            if (hit.collider == null) continue;
            if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.collider.GetComponentInParent<Player1>() != null) continue;
            if (hit.collider.GetComponentInParent<EnemyHealth>() != null) continue;
            if (hit.collider.attachedRigidbody != null && !hit.collider.attachedRigidbody.isKinematic) continue;
            if (Mathf.Abs(hit.normal.y) > 0.45f || Vector3.Dot(dir, hit.normal) > -0.35f) continue;

            _wallSlamArmed = false;
            _wallSlamWindow = 0f;

            Vector3 splatPt = hit.distance > 0.001f ? hit.point : _hipsRb.worldCenterOfMass;
            if (EnemyBloodVFXSystem.Instance != null)
            {
                EnemyBloodVFXSystem.Instance.SpawnWallSplatBlood(splatPt, hit.normal, dir);
            }

            if (_health != null && !_health.IsDead && wallSlamBonusDamage > 0.5f)
            {
                DamageInfo slamInfo = new DamageInfo
                {
                    amount = wallSlamBonusDamage,
                    hitPoint = splatPt,
                    hitNormal = hit.normal,
                    hitDirection = -hit.normal,
                    impulseForce = 5f,
                    weaponId = PlayerKickController.KickWeaponId,
                    isHeadshot = false,
                    hitZone = EnemyHitZone.Chest,
                    instigator = Player1.Instance != null ? Player1.Instance.gameObject : null
                };
                DamageResult res = _health.TakeDamage(slamInfo);
                if (res.didHit)
                {
                    CombatFeedbackUI.Instance?.NotifyHit(false, res.killed, res.healedPlayer, PlayerKickController.KickWeaponId);
                }
            }
            break;
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0.0001f) return;

        if (_state == RagdollState.RagdollDead)
        {
            if (_agonyActive && _agonyCrawlPending)
            {
                if (_gore == null) _gore = GetComponent<EnemyGoreSystem>();
                if (_gore != null && _gore.IsLimbSevered(EnemyGoreSystem.GoreLimb.Head))
                {
                    StopAgonyImmediately();
                    return;
                }

                _agonyWaitElapsed += Time.deltaTime;
                if (_agonyWaitElapsed >= Mathf.Max(0.15f, agonyCrawlDelay))
                {
                    BeginBlendToAgonyCrawl();
                }
                return;
            }

            if (enableCorpseFreeze && !_corpseFrozen && !_agonyActive)
            {
                _deadFreezeSafetyTimer += Time.deltaTime;
                _deadFreezeCheckTimer += Time.deltaTime;
                if (_deadFreezeCheckTimer >= 0.20f || _deadFreezeSafetyTimer >= 7.5f)
                {
                    float dtCheck = _deadFreezeCheckTimer;
                    _deadFreezeCheckTimer = 0f;

                    bool forceFreeze = _deadFreezeSafetyTimer >= 7.5f;
                    float maxSpeedSq = 0f;
                    if (!forceFreeze && ragdollBodies != null)
                    {
                        for (int i = 0; i < ragdollBodies.Length; i++)
                        {
                            Rigidbody rb = ragdollBodies[i];
                            if (rb == null || rb.isKinematic) continue;
                            float spSq = rb.linearVelocity.sqrMagnitude;
                            if (spSq > maxSpeedSq) maxSpeedSq = spSq;
                        }
                    }

                    float threshSq = corpseFreezeSpeedThreshold * corpseFreezeSpeedThreshold;
                    if (forceFreeze || maxSpeedSq <= threshSq)
                    {
                        _deadFreezeSettleTimer += dtCheck;
                        if (forceFreeze || _deadFreezeSettleTimer >= corpseFreezeSettleDelay)
                        {
                            FreezeDeadCorpse();
                        }
                    }
                    else
                    {
                        _deadFreezeSettleTimer = 0f;
                    }
                }
            }
            return;
        }

        if (_state == RagdollState.RagdollKnockdown)
        {
            if (_health != null && _health.IsDead)
            {
                return;
            }

            _totalRagdollTimer += Time.deltaTime;
            float hipsSpeed = _hipsRb != null ? _hipsRb.linearVelocity.magnitude : 0f;
            if (!_fallBloodSpawned && _totalRagdollTimer >= 0.22f && hipsSpeed <= 2.4f)
            {
                _fallBloodSpawned = true;
                if (_hipsRb != null && EnemyBloodVFXSystem.Instance != null)
                {
                    EnemyBloodVFXSystem.Instance.SpawnFallImpactBlood(_hipsRb.position, 0.90f);
                }
            }
            if (hipsSpeed <= settleSpeedThreshold || _totalRagdollTimer >= _requiredGroundDuration + 1.5f)
            {
                _groundSettleTimer += Time.deltaTime;
                if (_groundSettleTimer >= _requiredGroundDuration)
                {
                    BeginBlendToGetUp();
                }
            }
        }
        else if (_state == RagdollState.GettingUp)
        {
            _getUpElapsed += Time.deltaTime;
            bool animFinished = false;
            if (_getUpElapsed >= 0.35f && _visual != null)
            {
                bool stillInGetUp = _visual.IsPlayingGetUpAnim(out float normTime);
                if (!stillInGetUp || normTime >= getUpExitNormalized)
                {
                    animFinished = true;
                }
            }

            float safetyTimeout = Mathf.Max(targetGetUpDuration + 1.25f, getUpTimeout);
            if (animFinished || _getUpElapsed >= safetyTimeout)
            {
                FinishGetUp();
            }
        }
        else if (_state == RagdollState.BlendingToAgonyCrawl || _state == RagdollState.AgonyCrawling)
        {
            if (_gore == null) _gore = GetComponent<EnemyGoreSystem>();
            if (_gore != null && _gore.IsLimbSevered(EnemyGoreSystem.GoreLimb.Head))
            {
                CollapseAgonyCrawlToRagdoll();
                return;
            }

            if (_state == RagdollState.AgonyCrawling)
            {
                if (_visual != null)
                {
                    _visual.SetAgonyCrawlSpeed(Mathf.Max(0.2f, agonyCrawlAnimSpeed));
                }

                _agonyCrawlElapsed += Time.deltaTime;
                _agonyCrawlMoveElapsed += Time.deltaTime;
                UpdateAgonyCrawlMovement(Time.deltaTime);

                Vector3 curHipsPos = hipsBone != null ? hipsBone.position : transform.position;
                Vector3 crawlDelta = new Vector3(curHipsPos.x - _lastCrawlBloodPos.x, 0f, curHipsPos.z - _lastCrawlBloodPos.z);
                bool movedEnoughForBlood = crawlDelta.sqrMagnitude >= (0.22f * 0.22f);

                if (movedEnoughForBlood || _agonyCrawlElapsed >= _agonyCrawlNextBloodTime)
                {
                    _lastCrawlBloodPos = curHipsPos;
                    _agonyCrawlNextBloodTime = _agonyCrawlElapsed + 0.38f;
                    if (EnemyBloodVFXSystem.Instance != null)
                    {
                        Vector3 trailDir = _agonyCrawlIsFaceUp ? -transform.forward : transform.forward;
                        EnemyBloodVFXSystem.Instance.SpawnCrawlBloodTrail(curHipsPos, trailDir, 1.0f);
                    }
                    if (_gore != null)
                    {
                        _gore.PulseActiveStumps();
                    }
                }

                if (_agonyCrawlElapsed >= Mathf.Max(0.8f, _activeAgonyCrawlTargetDuration))
                {
                    CollapseAgonyCrawlToRagdoll();
                }
            }
        }
    }

    private float RollAgonyCrawlTargetDuration()
    {
        float minDur = Mathf.Max(0.8f, agonyCrawlMinDuration);
        float maxDur = Mathf.Max(minDur, agonyCrawlDuration);
        if (!randomizeAgonyCrawlDuration || maxDur <= minDur + 0.05f)
            return maxDur;

        float r = UnityEngine.Random.value;
        if (r < agonySuddenDeathChance)
        {
            return Mathf.Lerp(minDur, Mathf.Lerp(minDur, maxDur, 0.42f), UnityEngine.Random.value);
        }
        if (r < agonySuddenDeathChance + (1f - agonySuddenDeathChance) * 0.30f)
        {
            return UnityEngine.Random.Range(Mathf.Lerp(minDur, maxDur, 0.88f), maxDur);
        }
        return UnityEngine.Random.Range(minDur, maxDur);
    }

    private void UpdateAgonyCrawlMovement(float dt)
    {
        if (agonyCrawlMoveSpeed <= 0.01f || dt <= 0.0001f)
            return;

        Vector3 crawlDir = _agonyCrawlIsFaceUp ? -transform.forward : transform.forward;
        crawlDir.y = 0f;
        if (crawlDir.sqrMagnitude < 0.0001f) return;
        crawlDir.Normalize();

        float moveRamp = SmootherStep01(Mathf.Clamp01(_agonyCrawlMoveElapsed / 0.45f));
        float step = agonyCrawlMoveSpeed * moveRamp * dt;
        if (step <= 0.00001f) return;
        Vector3 castOrigin = hipsBone != null ? hipsBone.position : (transform.position + Vector3.up * 0.25f);
        castOrigin.y = transform.position.y + 0.30f;

        bool blocked = false;
        int hits = Physics.SphereCastNonAlloc(castOrigin, 0.24f, crawlDir, _hitBuffer, step + 0.32f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits; i++)
        {
            Collider col = _hitBuffer[i].collider;
            if (col == null) continue;
            if (col.gameObject.layer == 2) continue;
            if (col.transform == transform || col.transform.IsChildOf(transform)) continue;
            if (col.attachedRigidbody != null && !col.attachedRigidbody.isKinematic) continue;
            if (col.GetComponentInParent<EnemyHealth>() != null || col.GetComponentInParent<EnemyRagdollController>() != null) continue;
            if (col.GetComponentInParent<Player1>() != null) continue;
            if (Mathf.Abs(_hitBuffer[i].normal.y) <= 0.45f)
            {
                blocked = true;
                break;
            }
        }

        if (!blocked)
        {
            Vector3 nextPos = transform.position + crawlDir * step;
            float sampledFloorY = SampleGroundY(nextPos, staticFloorOnly: true);
            // Düz zeminde asla rastgele yukarı tırmanma; ani +18 cm üstü basamakları görmezden gel
            if (sampledFloorY > _agonyCrawlGroundY + 0.18f)
            {
                sampledFloorY = _agonyCrawlGroundY;
            }
            float smoothY = Mathf.MoveTowards(transform.position.y, sampledFloorY, dt * 1.5f);
            nextPos.y = smoothY;
            _agonyCrawlGroundY = smoothY;
            transform.position = nextPos;
        }
    }

    private void BeginBlendToGetUp()
    {
        if (hipsBone == null || targetAnimator == null)
        {
            FinishGetUp();
            return;
        }

        ApplyRagdollToVisual();

        Transform axisRef = _ragHipsTransform != null ? _ragHipsTransform : hipsBone;
        Vector3 worldFront = axisRef.TransformDirection(_hipsLocalFrontAxis);
        bool isFaceUp = worldFront.y > 0f;

        Vector3 savedHipsWorldPos = hipsBone.position;
        Quaternion savedHipsWorldRot = hipsBone.rotation;

        for (int i = 0; i < _otherVisualBones.Count; i++)
        {
            Transform b = _otherVisualBones[i];
            if (b == null) continue;
            _savedOtherLocalRot[i] = b.localRotation;
        }

        float groundY = SampleGroundY(savedHipsWorldPos);
        Vector3 spineUpWorld = axisRef.TransformDirection(_hipsLocalUpAxis);
        Vector3 spineFlat = new Vector3(spineUpWorld.x, 0f, spineUpWorld.z);
        Vector3 desiredForward = spineFlat.sqrMagnitude > 0.002f
            ? (isFaceUp ? -spineFlat.normalized : spineFlat.normalized)
            : transform.forward;

        Quaternion targetRootRot = Quaternion.LookRotation(desiredForward, Vector3.up);
        float extraYaw = isFaceUp ? faceUpYawOffsetDeg : faceDownYawOffsetDeg;
        if (Mathf.Abs(extraYaw) > 0.01f)
        {
            targetRootRot *= Quaternion.Euler(0f, extraYaw, 0f);
        }

        SetRagdollPhysicsActive(false, disableRaycasts: false);

        transform.SetPositionAndRotation(new Vector3(savedHipsWorldPos.x, groundY, savedHipsWorldPos.z), targetRootRot);

        hipsBone.SetPositionAndRotation(savedHipsWorldPos, savedHipsWorldRot);
        _savedHipsLocalPos = hipsBone.localPosition;
        _savedHipsLocalRot = hipsBone.localRotation;

        _state = RagdollState.BlendingToGetUp;
        _blendElapsed = 0f;

        targetAnimator.enabled = true;
        if (_visual != null)
        {
            _visual.SetFullBodyOverride(true);
            _visual.PlayGetUpImmediate(isFaceUp, getUpStartNormalized, targetGetUpDuration);
        }
        targetAnimator.speed = 0.08f;
    }

    public void ForceStandUpNow()
    {
        if (_health != null && _health.IsDead) return;

        if (_state == RagdollState.RagdollKnockdown)
        {
            BeginBlendToGetUp();
        }
        else if (_health != null && _health.IsInAnimatedFall)
        {
            _health.CancelAnimatedFall();
            BeginAnimatedStandUpFromCurrentPose();
        }
    }

    public void BeginAnimatedStandUpFromCurrentPose()
    {
        if (_state == RagdollState.RagdollDead || (_health != null && _health.IsDead))
            return;

        if (hipsBone == null || targetAnimator == null)
        {
            FinishGetUp();
            return;
        }

        // Fizik açmadan görsel kemiklerden mevcut yatış yönünü (sırt üstü / yüz üstü) hesapla
        SyncRagdollToVisualImmediate(syncPhysics: false);

        Transform axisRef = _ragHipsTransform != null ? _ragHipsTransform : hipsBone;
        Vector3 worldFront = axisRef.TransformDirection(_hipsLocalFrontAxis);
        bool isFaceUp = worldFront.y > 0f;

        Vector3 savedHipsWorldPos = hipsBone.position;
        Quaternion savedHipsWorldRot = hipsBone.rotation;

        for (int i = 0; i < _otherVisualBones.Count; i++)
        {
            Transform b = _otherVisualBones[i];
            if (b == null) continue;
            _savedOtherLocalRot[i] = b.localRotation;
        }

        if (_agent != null && _agent.enabled)
        {
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            _agent.enabled = false;
        }

        float groundY = SampleGroundY(savedHipsWorldPos, staticFloorOnly: true);
        Vector3 spineUpWorld = axisRef.TransformDirection(_hipsLocalUpAxis);
        Vector3 spineFlat = new Vector3(spineUpWorld.x, 0f, spineUpWorld.z);
        Vector3 desiredForward = spineFlat.sqrMagnitude > 0.002f
            ? (isFaceUp ? -spineFlat.normalized : spineFlat.normalized)
            : transform.forward;

        Quaternion targetRootRot = Quaternion.LookRotation(desiredForward, Vector3.up);
        float extraYaw = isFaceUp ? faceUpYawOffsetDeg : faceDownYawOffsetDeg;
        if (Mathf.Abs(extraYaw) > 0.01f)
        {
            targetRootRot *= Quaternion.Euler(0f, extraYaw, 0f);
        }

        SetRagdollPhysicsActive(false, disableRaycasts: false);
        transform.SetPositionAndRotation(new Vector3(savedHipsWorldPos.x, groundY, savedHipsWorldPos.z), targetRootRot);
        if (visualRoot != null && visualRoot != transform)
        {
            visualRoot.localPosition = Vector3.zero;
            visualRoot.localRotation = Quaternion.identity;
        }

        hipsBone.SetPositionAndRotation(savedHipsWorldPos, savedHipsWorldRot);
        _savedHipsLocalPos = hipsBone.localPosition;
        _savedHipsLocalRot = hipsBone.localRotation;

        _state = RagdollState.BlendingToGetUp;
        _blendElapsed = 0f;

        targetAnimator.enabled = true;
        if (_visual != null)
        {
            _visual.SetFullBodyOverride(true);
            _visual.PlayGetUpImmediate(isFaceUp, getUpStartNormalized, targetGetUpDuration);
        }
        targetAnimator.speed = 0.08f;
    }

    private void LateUpdate()
    {
        if (_state == RagdollState.AgonyCrawling)
        {
            if (hipsBone != null)
            {
                hipsBone.position = ComputeGroundedAgonyHipsWorldPos(hipsBone.position);
            }
            SyncRagdollToVisualImmediate(syncPhysics: false);
            return;
        }

        if (_state == RagdollState.Animated || _state == RagdollState.GettingUp)
        {
            SyncRagdollToVisualImmediate(syncPhysics: false);
            return;
        }

        if (_state == RagdollState.RagdollKnockdown || _state == RagdollState.RagdollDead)
        {
            ApplyRagdollToVisual();
            return;
        }

        if ((_state == RagdollState.BlendingToGetUp || _state == RagdollState.BlendingToAgonyCrawl) && hipsBone != null)
        {
            bool isAgonyBlend = _state == RagdollState.BlendingToAgonyCrawl;
            float blendDur = isAgonyBlend
                ? Mathf.Max(0.15f, agonyCrawlBlendDuration)
                : Mathf.Max(0.10f, boneBlendDuration);

            _blendElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_blendElapsed / blendDur);
            float sCore = SmootherStep01(t);

            if (isAgonyBlend)
            {
                if (_visual != null)
                {
                    float targetCrawlSpeed = Mathf.Max(0.2f, agonyCrawlAnimSpeed);
                    float rampedSpeed = Mathf.Lerp(0.05f, targetCrawlSpeed, sCore * sCore);
                    _visual.SetAgonyCrawlSpeed(rampedSpeed);
                }

                Vector3 groundedTargetWorld = ComputeGroundedAgonyHipsWorldPos(hipsBone.position);
                hipsBone.position = Vector3.Lerp(_savedHipsWorldPos, groundedTargetWorld, sCore);
            }
            else
            {
                if (targetAnimator != null)
                {
                    targetAnimator.speed = Mathf.Lerp(0.08f, 1.0f, sCore * sCore);
                }
                hipsBone.localPosition = Vector3.Lerp(_savedHipsLocalPos, hipsBone.localPosition, sCore);
            }
            hipsBone.localRotation = Quaternion.Slerp(_savedHipsLocalRot, hipsBone.localRotation, sCore);

            for (int i = 0; i < _otherVisualBones.Count; i++)
            {
                Transform b = _otherVisualBones[i];
                if (b == null) continue;
                float lag = i < _otherBoneBlendLag.Count ? _otherBoneBlendLag[i] : 0f;
                float localT = lag > 0.0001f ? Mathf.Clamp01((t - lag) / (1f - lag)) : t;
                float sBone = SmootherStep01(localT);
                b.localRotation = Quaternion.Slerp(_savedOtherLocalRot[i], b.localRotation, sBone);
            }

            SyncRagdollToVisualImmediate(syncPhysics: false);

            if (t >= 1f)
            {
                if (isAgonyBlend)
                {
                    _state = RagdollState.AgonyCrawling;
                    _agonyCrawlMoveElapsed = 0f;
                    if (_visual != null)
                    {
                        _visual.SetAgonyCrawlSpeed(Mathf.Max(0.2f, agonyCrawlAnimSpeed));
                    }
                }
                else
                {
                    _state = RagdollState.GettingUp;
                    _getUpElapsed = 0f;
                    if (targetAnimator != null)
                    {
                        targetAnimator.speed = 1f;
                    }
                }
            }
        }
    }

    private static float SmootherStep01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * t * (t * (6f * t - 15f) + 10f);
    }

    private void FinishGetUp()
    {
        _state = RagdollState.Animated;

        if (targetAnimator != null)
        {
            targetAnimator.speed = 1f;
        }

        if (_visual != null)
        {
            _visual.SetFullBodyOverride(false);
        }

        if (_agent != null)
        {
            Vector3 pos = transform.position;
            if (NavMesh.SamplePosition(pos, out NavMeshHit navHit, 3.5f, NavMesh.AllAreas))
            {
                transform.position = navHit.position;
            }
            _agent.enabled = true;
            if (_agent.isOnNavMesh)
            {
                _agent.Warp(transform.position);
                _agent.isStopped = false;
            }
        }

        SyncRagdollToVisualImmediate(syncPhysics: true);
        if (_ai != null)
        {
            _ai.NotifyFinishedGetUp(postGetUpFireDelay, postGetUpMoveDelay);
        }
    }

    private Vector3 ComputeGroundedAgonyHipsWorldPos(Vector3 animHipsWorld)
    {
        if (!_agonyAnimBaseCaptured)
        {
            _agonyAnimBaseCaptured = true;
            _agonyAnimBaseWorldOffsetY = animHipsWorld.y - _agonyCrawlGroundY;
        }

        // Mixamo sürünme klibinin kendi dikey yükselişini / heightFromFeet kaymasını tamamen kilitle;
        // sadece doğal küçük kalça salınımına (-2.5 cm .. +5 cm) izin ver.
        float rawDeltaY = (animHipsWorld.y - _agonyCrawlGroundY) - _agonyAnimBaseWorldOffsetY;
        float naturalBobY = Mathf.Clamp(rawDeltaY, -0.025f, 0.050f);
        float lockedWorldY = _agonyCrawlGroundY + _agonyCrawlTargetHipsHeight + naturalBobY;

        // Klibin ileri/geri Z kaymasını (loop'ta geri ışınlanmayı) temizle, sadece doğal sağ-sol kalça salınımını (±14 cm) koru.
        Vector3 horizOffset = animHipsWorld - transform.position;
        horizOffset.y = 0f;
        float sideSway = Mathf.Clamp(Vector3.Dot(horizOffset, transform.right), -0.14f, 0.14f);

        return new Vector3(
            transform.position.x + transform.right.x * sideSway,
            lockedWorldY,
            transform.position.z + transform.right.z * sideSway);
    }

    private float SampleGroundY(Vector3 worldPos, bool staticFloorOnly = false)
    {
        Vector3 rayOrigin = worldPos + Vector3.up * 0.75f;
        int hits = Physics.RaycastNonAlloc(rayOrigin, Vector3.down, _hitBuffer, 4.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        float closest = float.MaxValue;
        float bestY = transform.position.y;
        bool found = false;
        float minNormalY = staticFloorOnly ? 0.65f : 0.45f;
        for (int i = 0; i < hits; i++)
        {
            RaycastHit h = _hitBuffer[i];
            if (h.collider == null) continue;
            if (h.collider.gameObject.layer == 2) continue;
            if (h.collider.transform == transform || h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.attachedRigidbody != null) continue;
            if (h.collider.GetComponentInParent<EnemyHealth>() != null || h.collider.GetComponentInParent<EnemyRagdollController>() != null) continue;
            if (h.collider.GetComponentInParent<Player1>() != null) continue;
            if (h.normal.y > minNormalY && h.distance < closest)
            {
                closest = h.distance;
                bestY = h.point.y;
                found = true;
            }
        }

        if (!found)
        {
            if (staticFloorOnly && (_state == RagdollState.AgonyCrawling || _state == RagdollState.BlendingToAgonyCrawl))
            {
                return _agonyCrawlGroundY;
            }
            return transform.position.y;
        }
        return Mathf.Clamp(bestY, worldPos.y - 1.2f, worldPos.y + 0.35f);
    }

    private void FreezeDeadCorpse()
    {
        if (_corpseFrozen || _state != RagdollState.RagdollDead) return;

        if (_gore == null) _gore = GetComponent<EnemyGoreSystem>();
        if (_gore != null) _gore.ApplyShrunkenBonesImmediate();
        ApplyRagdollToVisual();

        if (ragdollBodies != null)
        {
            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                Rigidbody rb = ragdollBodies[i];
                if (rb == null) continue;
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
                rb.interpolation = RigidbodyInterpolation.None;
                rb.Sleep();
            }
        }

        OptimizeFrozenCorpseRenderers();

        if (targetAnimator != null) targetAnimator.enabled = false;
        if (_ai != null) _ai.enabled = false;
        if (_visual != null) _visual.enabled = false;
        if (_health != null) _health.enabled = false;

        _corpseFrozen = true;
        enabled = false;
    }

    public void WakeFrozenCorpse()
    {
        if (!_corpseFrozen) return;

        RestoreFrozenCorpseRenderers();

        _corpseFrozen = false;
        _deadFreezeSettleTimer = 0f;
        _deadFreezeCheckTimer = 0f;
        _deadFreezeSafetyTimer = 0f;

        enabled = true;
        SetRagdollPhysicsActive(true, disableRaycasts: false, preserveExistingVelocities: false);
    }

    private void OptimizeFrozenCorpseRenderers()
    {
        RestoreFrozenCorpseRenderers();
        Transform searchRoot = visualRoot != null ? visualRoot : transform;
        SkinnedMeshRenderer[] smrs = searchRoot.GetComponentsInChildren<SkinnedMeshRenderer>(false);
        for (int i = 0; i < smrs.Length; i++)
        {
            SkinnedMeshRenderer smr = smrs[i];
            if (smr == null || !smr.enabled) continue;

            _frozenSmrStates.Add(new FrozenSmrState
            {
                smr = smr,
                prevUpdateWhenOffscreen = smr.updateWhenOffscreen,
                prevSkinnedMotionVectors = smr.skinnedMotionVectors,
                prevShadowMode = smr.shadowCastingMode
            });

            smr.updateWhenOffscreen = false;
            smr.skinnedMotionVectors = false;
            if (disableShadowsOnFrozenCorpse)
            {
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }

    private void RestoreFrozenCorpseRenderers()
    {
        for (int i = 0; i < _frozenSmrStates.Count; i++)
        {
            FrozenSmrState st = _frozenSmrStates[i];
            if (st.smr == null) continue;
            st.smr.updateWhenOffscreen = st.prevUpdateWhenOffscreen;
            st.smr.skinnedMotionVectors = st.prevSkinnedMotionVectors;
            st.smr.shadowCastingMode = st.prevShadowMode;
        }
        _frozenSmrStates.Clear();
    }
}
