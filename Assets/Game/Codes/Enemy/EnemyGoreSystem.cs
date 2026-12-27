using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Moduler Gore, Uzuv Kopmasi, Kafa Patlamasi, Kanama & RDR2 Can Cekisme Ses Altyapisi.
/// Prototip kafa/kol/bacak koparma ve et parcalarini uretir; ileride satin alinacak
/// VFX/ses asset'leri Inspector uzerinden tek tikla baglanabilir.
/// </summary>
[DisallowMultipleComponent]
public class EnemyGoreSystem : MonoBehaviour
{
    public enum GoreLimb
    {
        None = 0,
        Head = 1,
        LeftArm = 2,
        RightArm = 3,
        LeftLeg = 4,
        RightLeg = 5
    }

    private struct StumpEmitter
    {
        public Transform anchor;
        public Vector3 localSprayDir;
        public float totalDuration;
        public float remainingDuration;
        public float nextPulseIn;
    }

    [Header("=== GORE & UZUV KOPMA AYARLARI ===")]
    public bool enableGore = true;

    [Tooltip("Satin alinan 3D Gore Asset kutuphanesini (GoreMeshLibrary) kullan")]
    public bool use3dGoreAssetLibrary = true;

    [Tooltip("Pompalı ile kol/bacağa isabette anında uzuv kopma olasılığı")]
    [Range(0f, 1f)]
    public float shotgunLimbSeverChance = 0.85f;

    [Tooltip("Tüfekle ölümcül kafa vuruşunda kafa patlama olasılığı")]
    [Range(0f, 1f)]
    public float rifleHeadExplodeChance = 0.75f;

    [Tooltip("Tabancayla ölümcül kafa vuruşunda kafa patlama olasılığı")]
    [Range(0f, 1f)]
    public float pistolHeadExplodeChance = 0.55f;

    [Tooltip("Tabanca/tüfek ile aynı uzuvda bu kadar hasar birikirse uzuv kopar")]
    public float limbSeverDamageThreshold = 38f;

    [Tooltip("Kopuk uzuvdan dışarıya arter kanı fışkırma süresi (sn)")]
    [Range(2f, 30f)]
    public float severedLimbBleedDuration = 11.5f;

    [Tooltip("Performans için sadece kamera görüşündeyken/yakınındayken fışkırsın")]
    public bool bleedOnlyWhenCameraSees = true;

    [Tooltip("Kamera görünürlük mesafe sınırı (m)")]
    [Range(6f, 40f)]
    public float bleedVisibleMaxDistance = 20.0f;

    [Header("=== RDR2 CAN ÇEKİŞME (AGONY BLEEDOUT) ===")]
    public bool enableRdr2Agony = true;

    [Tooltip("Uzuv kopmasa bile ölümcül gövde/bel vuruşlarında yerde can çekişme olasılığı")]
    [Range(0f, 1f)]
    public float nonSeverBodyAgonyChance = 0.35f;

    [Tooltip("Yerde can çekişme süresi aralığı (saniye)")]
    public Vector2 agonyDurationRange = new Vector2(3.8f, 5.8f);

    [Header("=== CANLI BOYUT ÇARPANLARI (F4 SENKRON) ===")]
    [Range(0.4f, 2.5f)] public float damagedHeadScale = 1.0f;
    [Range(0.4f, 2.5f)] public float severedArmScale = 1.0f;
    [Range(0.4f, 2.5f)] public float severedLegScale = 1.0f;
    [Range(0.4f, 2.5f)] public float stumpMeatScale = 1.0f;
    [Range(0.4f, 2.5f)] public float stumpBoneScale = 1.0f;
    [Range(0.4f, 2.5f)] public float explosionGibScale = 1.0f;

    [Header("=== GORE & CAN ÇEKİŞME SESLERİ (ASSET SWAP SLOTLARI) ===")]
    public AudioClip[] agonyGroanClips;
    public AudioClip[] goreSquishClips;
    [Range(0f, 1f)]
    public float goreAudioVolume = 0.75f;

    public bool HasAnySeveredLimb => _severedLimbs.Count > 0;
    public bool IsFullBodyExploded => _isFullBodyExploded;

    private Animator _animator;
    private EnemyVisualBridge _visual;
    private EnemyRagdollController _ragdoll;
    private AudioSource _audioSource;
    private bool _isFullBodyExploded = false;

    private readonly HashSet<GoreLimb> _severedLimbs = new HashSet<GoreLimb>();
    private readonly List<Transform> _shrunkenBones = new List<Transform>(8);
    private readonly List<StumpEmitter> _activeStumps = new List<StumpEmitter>(6);
    private readonly float[] _limbDamage = new float[6];
    private string _lastHitBoneName = "";

    private static AudioClip _procGoreSquishClip;
    private Camera _cachedMainCam;

    private struct CachedGoreBounds
    {
        public Vector3 size;
        public Vector3 center;
        public float maxDim;
        public Quaternion prefabRot;
        public Vector3 prefabScale;
    }

    private static readonly Dictionary<GameObject, CachedGoreBounds> s_NormalizedBoundsCache = new Dictionary<GameObject, CachedGoreBounds>(64);
    private static GameObject s_CachedPlayerGo;
    private static Collider[] s_CachedPlayerColliders;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticGoreCache()
    {
        s_NormalizedBoundsCache.Clear();
        s_CachedPlayerGo = null;
        s_CachedPlayerColliders = null;
    }

    private static Collider[] GetCachedPlayerColliders()
    {
        GameObject playerGo = Player1.Instance != null ? Player1.Instance.gameObject : null;
        if (playerGo == null) return null;
        if (s_CachedPlayerGo != playerGo || s_CachedPlayerColliders == null)
        {
            s_CachedPlayerGo = playerGo;
            s_CachedPlayerColliders = playerGo.GetComponentsInChildren<Collider>(true);
        }
        return s_CachedPlayerColliders;
    }

    private void Awake()
    {
        _animator = GetComponentInChildren<Animator>(true);
        _visual = GetComponent<EnemyVisualBridge>();
        _ragdoll = GetComponent<EnemyRagdollController>();
        if (_animator == null && _visual != null)
        {
            _animator = _visual.targetAnimator;
        }

        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.spatialBlend = 1f;
        _audioSource.minDistance = 2.5f;
        _audioSource.maxDistance = 28f;
        _audioSource.playOnAwake = false;
        _audioSource.rolloffMode = AudioRolloffMode.Logarithmic;

        enabled = false;
    }

    public bool IsLimbSevered(GoreLimb limb)
    {
        return _severedLimbs.Contains(limb);
    }

    public void ResetGoreState()
    {
        _isFullBodyExploded = false;
        _severedLimbs.Clear();
        _shrunkenBones.Clear();
        _activeStumps.Clear();
        for (int i = 0; i < _limbDamage.Length; i++)
        {
            _limbDamage[i] = 0f;
        }
        enabled = false;
    }

    private void Update()
    {
        if (_activeStumps.Count == 0)
        {
            if (_shrunkenBones.Count == 0) enabled = false;
            return;
        }
        if (Time.timeScale <= 0.0001f)
            return;

        float dt = Time.deltaTime;
        for (int i = _activeStumps.Count - 1; i >= 0; i--)
        {
            StumpEmitter emitter = _activeStumps[i];
            if (emitter.anchor == null || emitter.remainingDuration <= 0f)
            {
                _activeStumps.RemoveAt(i);
                continue;
            }

            emitter.remainingDuration -= dt;
            emitter.nextPulseIn -= dt;
            float lifeRatio = emitter.totalDuration > 0.01f
                ? Mathf.Clamp01(emitter.remainingDuration / emitter.totalDuration)
                : 0f;

            if (emitter.nextPulseIn <= 0f)
            {
                if (lifeRatio > 0.55f)
                {
                    emitter.nextPulseIn = Random.Range(0.22f, 0.38f);
                }
                else if (lifeRatio > 0.20f)
                {
                    emitter.nextPulseIn = Random.Range(0.38f, 0.65f);
                }
                else
                {
                    emitter.nextPulseIn = Random.Range(0.65f, 1.05f);
                }

                if (!bleedOnlyWhenCameraSees || IsStumpVisibleToCamera(emitter.anchor.position))
                {
                    Vector3 sprayDir = emitter.anchor.TransformDirection(emitter.localSprayDir);
                    EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
                    if (blood != null && blood.enableBloodVfx)
                    {
                        float intensity = Mathf.Lerp(0.35f, 1.15f, lifeRatio);
                        blood.SpawnArterialPulse(emitter.anchor.position, sprayDir, intensity);
                    }
                }
            }
            _activeStumps[i] = emitter;
        }
    }

    private bool IsStumpVisibleToCamera(Vector3 worldPos)
    {
        if (_cachedMainCam == null || !_cachedMainCam.isActiveAndEnabled)
        {
            _cachedMainCam = Camera.main;
        }
        if (_cachedMainCam == null) return true;

        float maxDist = Mathf.Max(2f, bleedVisibleMaxDistance);
        if ((worldPos - _cachedMainCam.transform.position).sqrMagnitude > maxDist * maxDist)
            return false;

        Vector3 vp = _cachedMainCam.WorldToViewportPoint(worldPos);
        return vp.z >= -0.4f && vp.x >= -0.18f && vp.x <= 1.18f && vp.y >= -0.18f && vp.y <= 1.18f;
    }

    public void ApplyShrunkenBonesImmediate()
    {
        for (int i = 0; i < _shrunkenBones.Count; i++)
        {
            Transform b = _shrunkenBones[i];
            if (b != null)
            {
                b.localScale = new Vector3(0.0001f, 0.0001f, 0.0001f);
            }
        }
    }

    private void LateUpdate()
    {
        if (_ragdoll != null && _ragdoll.IsCorpseFrozen)
        {
            if (_activeStumps.Count == 0)
            {
                enabled = false;
            }
            return;
        }
        ApplyShrunkenBonesImmediate();
    }

    public void PulseActiveStumps()
    {
        if (_activeStumps.Count == 0) return;

        EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
        if (blood == null || !blood.enableBloodVfx) return;

        for (int i = 0; i < _activeStumps.Count; i++)
        {
            StumpEmitter emitter = _activeStumps[i];
            if (emitter.anchor == null) continue;
            if (bleedOnlyWhenCameraSees && !IsStumpVisibleToCamera(emitter.anchor.position)) continue;
            Vector3 sprayDir = emitter.anchor.TransformDirection(emitter.localSprayDir);
            blood.SpawnArterialPulse(emitter.anchor.position, sprayDir, 1.0f);
        }
    }

    public void PlayAgonyGroan()
    {
        if (_audioSource == null || goreAudioVolume <= 0.01f) return;
        if (agonyGroanClips != null && agonyGroanClips.Length > 0)
        {
            AudioClip clip = agonyGroanClips[Random.Range(0, agonyGroanClips.Length)];
            if (clip != null)
            {
                _audioSource.pitch = Random.Range(0.92f, 1.06f);
                _audioSource.PlayOneShot(clip, goreAudioVolume);
            }
        }
    }

    private void PlayGoreImpactAudio()
    {
        if (_audioSource == null || goreAudioVolume <= 0.01f) return;

        AudioClip clip = null;
        if (goreSquishClips != null && goreSquishClips.Length > 0)
        {
            clip = goreSquishClips[Random.Range(0, goreSquishClips.Length)];
        }
        if (clip == null)
        {
            clip = GetOrCreateProceduralSquishClip();
        }

        if (clip != null)
        {
            _audioSource.pitch = Random.Range(0.88f, 1.12f);
            _audioSource.PlayOneShot(clip, goreAudioVolume);
        }
    }

    public static GoreLimb ResolveLimbFromHit(string hitBoneName, EnemyHitZone zone, bool isHeadshot)
    {
        if (isHeadshot || zone == EnemyHitZone.Head || hitBoneName == "Rag_Head")
            return GoreLimb.Head;

        if (hitBoneName == "Rag_UpperArmL" || hitBoneName == "Rag_LowerArmL")
            return GoreLimb.LeftArm;

        if (hitBoneName == "Rag_UpperArmR" || hitBoneName == "Rag_LowerArmR")
            return GoreLimb.RightArm;

        if (hitBoneName == "Rag_ThighL" || hitBoneName == "Rag_ShinL" || hitBoneName == "Rag_FootL")
            return GoreLimb.LeftLeg;

        if (hitBoneName == "Rag_ThighR" || hitBoneName == "Rag_ShinR" || hitBoneName == "Rag_FootR")
            return GoreLimb.RightLeg;

        return GoreLimb.None;
    }

    public bool EvaluateHitGore(
        DamageInfo info,
        bool isLethal,
        out GoreLimb severedLimb,
        out bool forceFatalFromSever)
    {
        severedLimb = GoreLimb.None;
        forceFatalFromSever = false;
        if (!enableGore) return false;

        GoreLimb limb = ResolveLimbFromHit(info.hitBoneName, info.hitZone, info.isHeadshot);
        if (limb == GoreLimb.None || _severedLimbs.Contains(limb))
            return false;

        _lastHitBoneName = info.hitBoneName ?? "";
        _limbDamage[(int)limb] += info.amount;

        bool isShotgun = info.weaponId == 2;
        bool isRifle = info.weaponId == 3;
        bool isKick = info.weaponId == PlayerKickController.KickWeaponId || info.weaponId == PlayerKickController.KickHazardWeaponId;

        if (GoreTestArenaController.IsInstantDismemberActive && !isKick)
        {
            severedLimb = limb;
            forceFatalFromSever = !GoreTestArenaController.IsKeepDummyStandingActive;
            return true;
        }

        if (limb == GoreLimb.Head)
        {
            if (!isLethal || isKick) return false;
            float chance = isShotgun ? 1.0f : (isRifle ? rifleHeadExplodeChance : pistolHeadExplodeChance);
            if (Random.value <= chance)
            {
                severedLimb = GoreLimb.Head;
                return true;
            }
            return false;
        }

        // Kol veya Bacak kopması (Pompalıyla yüksek şans; tüfek/tabancayla ölümcülse veya eşik aşılınca)
        if (isKick) return false;

        bool shouldSever;
        if (isShotgun)
        {
            shouldSever = Random.value <= shotgunLimbSeverChance || isLethal;
        }
        else
        {
            shouldSever = isLethal || _limbDamage[(int)limb] >= limbSeverDamageThreshold;
        }

        if (shouldSever)
        {
            severedLimb = limb;
            forceFatalFromSever = true;
            return true;
        }

        return false;
    }

    public void TryCorpseDismember(
        string hitBoneName,
        EnemyHitZone zone,
        bool isHeadshot,
        Vector3 hitPoint,
        Vector3 hitDir,
        int weaponId)
    {
        if (!enableGore) return;
        if (!enabled) enabled = true;
        if (_ragdoll != null && _ragdoll.IsCorpseFrozen) _ragdoll.WakeFrozenCorpse();

        GoreLimb limb = ResolveLimbFromHit(hitBoneName, zone, isHeadshot);
        if (limb == GoreLimb.None || _severedLimbs.Contains(limb))
            return;

        _lastHitBoneName = hitBoneName ?? "";
        float dmgAdd = weaponId == 2 ? 40f : (weaponId == 3 ? 22f : 28f);
        _limbDamage[(int)limb] += dmgAdd;

        if (GoreTestArenaController.IsInstantDismemberActive
            || weaponId == 2
            || _limbDamage[(int)limb] >= limbSeverDamageThreshold
            || (limb == GoreLimb.Head && Random.value <= 0.7f))
        {
            SeverLimb(limb, hitPoint, hitDir, weaponId);
            if (_ragdoll != null)
            {
                if (limb == GoreLimb.Head)
                {
                    _ragdoll.StopAgonyImmediately();
                }
                else if (_ragdoll.DeadElapsed <= 0.40f && !IsLimbSevered(GoreLimb.Head))
                {
                    _ragdoll.BeginAgonyBleedout(Random.Range(4.5f, 6.8f));
                }
            }
        }
    }

    public void SeverLimb(GoreLimb limb, Vector3 hitPoint, Vector3 hitDir, int weaponId)
    {
        if (!enableGore || limb == GoreLimb.None || _severedLimbs.Contains(limb))
            return;
        if (!enabled) enabled = true;
        if (_ragdoll != null && _ragdoll.IsCorpseFrozen) _ragdoll.WakeFrozenCorpse();

        EnsureAnimatorReference();
        _severedLimbs.Add(limb);

        Vector3 safeDir = hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : -transform.forward;

        if (limb == GoreLimb.Head)
        {
            ExecuteHeadExplosion(hitPoint, safeDir);
        }
        else
        {
            ExecuteLimbSevering(limb, hitPoint, safeDir);
        }

        PlayGoreImpactAudio();
    }

    /// <summary>
    /// F4 Gore Haritasi test butonu icin belirli bir uzvu/kafayi tek tikla koparir.
    /// </summary>
    public void ForceSeverRegionForTest(GoreLimb limb, bool upperCut)
    {
        if (!enableGore || limb == GoreLimb.None) return;
        if (!enabled) enabled = true;
        if (_ragdoll != null && _ragdoll.IsCorpseFrozen) _ragdoll.WakeFrozenCorpse();

        switch (limb)
        {
            case GoreLimb.Head:
                _lastHitBoneName = "Rag_Head";
                break;
            case GoreLimb.LeftArm:
                _lastHitBoneName = upperCut ? "Rag_UpperArmL" : "Rag_LowerArmL";
                break;
            case GoreLimb.RightArm:
                _lastHitBoneName = upperCut ? "Rag_UpperArmR" : "Rag_LowerArmR";
                break;
            case GoreLimb.LeftLeg:
                _lastHitBoneName = upperCut ? "Rag_ThighL" : "Rag_ShinL";
                break;
            case GoreLimb.RightLeg:
                _lastHitBoneName = upperCut ? "Rag_ThighR" : "Rag_ShinR";
                break;
        }

        Vector3 origin = transform.position + Vector3.up * 1.15f;
        SeverLimb(limb, origin, -transform.forward, 2);
    }

    private void ExecuteHeadExplosion(Vector3 hitPoint, Vector3 safeDir)
    {
        Transform headBone = GetHumanBone(HumanBodyBones.Head, "Head");
        Transform neckBone = GetHumanBone(HumanBodyBones.Neck, "Neck");
        if (neckBone == null) neckBone = GetHumanBone(HumanBodyBones.UpperChest, "Spine_02");
        if (neckBone == null) neckBone = GetHumanBone(HumanBodyBones.Chest, "Spine_01");

        // 1. Vurulan kask / şapka / gözlük / maske aksesuarlarını gizle (prosedürel küre üretme)
        SkinnedMeshRenderer[] smrs = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for (int i = 0; i < smrs.Length; i++)
        {
            SkinnedMeshRenderer smr = smrs[i];
            if (smr == null) continue;
            string n = smr.gameObject.name;

            if (n.Contains("Helmet") || n.Contains("Hair") || n.Contains("Mask") ||
                n.Contains("Glasse") || n.Contains("EarPhone") || n.Contains("Hat") ||
                n.Contains("Head") || n.Contains("TelegraphOrb"))
            {
                smr.enabled = false;
            }
        }

        if (headBone != null)
        {
            ShrinkBone(headBone);
        }

        // 2. Hasarlı / yüzü göçmüş kafa değişimi (küre / kütük yok, doğrudan boyun üstüne takılır)
        GoreMeshLibrary lib = use3dGoreAssetLibrary ? GoreMeshLibrary.Load() : null;
        GoreSlotConfig headRep = lib != null ? lib.GetSlot(GoreSlotType.DamagedHeadReplacement) : null;
        Transform attachParent = neckBone != null ? neckBone : transform;

        if (headRep != null && headRep.enabled && GoreMeshLibrary.PickRandom(headRep) != null && attachParent != null)
        {
            Vector3 headUp = transform.up.sqrMagnitude > 0.001f ? transform.up.normalized : Vector3.up;
            Vector3 headFwd = Vector3.ProjectOnPlane(transform.forward, headUp);
            if (headFwd.sqrMagnitude < 0.001f) headFwd = transform.forward;
            Quaternion headWorldRot = Quaternion.LookRotation(headFwd.normalized, headUp);
            Vector3 headCenterPos = (headBone != null
                ? headBone.position
                : (neckBone != null ? neckBone.position + headUp * 0.08f : transform.position + headUp * 1.62f))
                + headUp * 0.10f;

            GameObject headHolder = InstantiateSlotVisual(
                headRep,
                null,
                attachParent,
                headCenterPos,
                headWorldRot,
                GoreMeshLibrary.GetSlotDefaultBaseSize(GoreSlotType.DamagedHeadReplacement),
                damagedHeadScale,
                alignLongAxisToZ: false,
                alignLongAxisToY: false,
                castShadows: true);

            if (headHolder != null)
            {
                headHolder.name = "_GoreDamagedHead";
                float neckDur = Mathf.Max(2f, severedLimbBleedDuration * 0.90f);
                _activeStumps.Add(new StumpEmitter
                {
                    anchor = headHolder.transform,
                    localSprayDir = Vector3.up,
                    totalDuration = neckDur,
                    remainingDuration = neckDur,
                    nextPulseIn = 0.05f
                });
                enabled = true;
            }
        }

        // 3. Havaya savrulan 7 et / kemik parçası (gibs)
        Vector3 explodeOrigin = hitPoint.sqrMagnitude > 0.01f
            ? hitPoint
            : (headBone != null ? headBone.position + Vector3.up * 0.08f : transform.position + Vector3.up * 1.65f);
        SpawnMeatGibs(explodeOrigin, safeDir, 7, isHeadExplosion: true);

        // 4. Dev kan dumanı + sıçrama + 6 yönlü duvar/zemin kan izi
        EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
        if (blood != null && blood.enableBloodVfx)
        {
            blood.SpawnGoreExplosion(explodeOrigin, safeDir, isHeadExplosion: true);
        }

        // 5. Kafa ragdoll collider'ını kapat ki mermiler boşluktan geçsin
        DisableProxyHitboxes("Rag_Head");
    }

    private void ExecuteLimbSevering(GoreLimb limb, Vector3 hitPoint, Vector3 safeDir)
    {
        bool upperCut =
            _lastHitBoneName == "Rag_UpperArmL" ||
            _lastHitBoneName == "Rag_UpperArmR" ||
            _lastHitBoneName == "Rag_ThighL" ||
            _lastHitBoneName == "Rag_ThighR";

        Transform boneToHide = null;
        Transform stumpParent = null;
        Transform childTipBone = null;
        bool isArm = (limb == GoreLimb.LeftArm || limb == GoreLimb.RightArm);

        switch (limb)
        {
            case GoreLimb.LeftArm:
                if (upperCut)
                {
                    boneToHide = GetHumanBone(HumanBodyBones.LeftUpperArm, "Shoulder_L");
                    stumpParent = GetHumanBone(HumanBodyBones.UpperChest, "Spine_02");
                    if (stumpParent == null) stumpParent = GetHumanBone(HumanBodyBones.Chest, "Spine_01");
                    childTipBone = GetHumanBone(HumanBodyBones.LeftLowerArm, "Elbow_L");
                }
                else
                {
                    boneToHide = GetHumanBone(HumanBodyBones.LeftLowerArm, "Elbow_L");
                    stumpParent = GetHumanBone(HumanBodyBones.LeftUpperArm, "Shoulder_L");
                    childTipBone = GetHumanBone(HumanBodyBones.LeftHand, "Hand_L");
                }
                break;

            case GoreLimb.RightArm:
                // Sağ kol kopuyorsa önce silahı dünya uzayına düşür (küçülmeden!)
                DropSwatWeaponToGround(safeDir);
                if (upperCut)
                {
                    boneToHide = GetHumanBone(HumanBodyBones.RightUpperArm, "Shoulder_R");
                    stumpParent = GetHumanBone(HumanBodyBones.UpperChest, "Spine_02");
                    if (stumpParent == null) stumpParent = GetHumanBone(HumanBodyBones.Chest, "Spine_01");
                    childTipBone = GetHumanBone(HumanBodyBones.RightLowerArm, "Elbow_R");
                }
                else
                {
                    boneToHide = GetHumanBone(HumanBodyBones.RightLowerArm, "Elbow_R");
                    stumpParent = GetHumanBone(HumanBodyBones.RightUpperArm, "Shoulder_R");
                    childTipBone = GetHumanBone(HumanBodyBones.RightHand, "Hand_R");
                }
                break;

            case GoreLimb.LeftLeg:
                if (upperCut)
                {
                    boneToHide = GetHumanBone(HumanBodyBones.LeftUpperLeg, "thigh_stretch.l");
                    stumpParent = GetHumanBone(HumanBodyBones.Hips, "Hips");
                    childTipBone = GetHumanBone(HumanBodyBones.LeftLowerLeg, "leg_stretch.l");
                }
                else
                {
                    boneToHide = GetHumanBone(HumanBodyBones.LeftLowerLeg, "leg_stretch.l");
                    stumpParent = GetHumanBone(HumanBodyBones.LeftUpperLeg, "thigh_stretch.l");
                    childTipBone = GetHumanBone(HumanBodyBones.LeftFoot, "foot.l");
                }
                break;

            case GoreLimb.RightLeg:
                if (upperCut)
                {
                    boneToHide = GetHumanBone(HumanBodyBones.RightUpperLeg, "thigh_stretch.r");
                    stumpParent = GetHumanBone(HumanBodyBones.Hips, "Hips");
                    childTipBone = GetHumanBone(HumanBodyBones.RightLowerLeg, "leg_stretch.r");
                }
                else
                {
                    boneToHide = GetHumanBone(HumanBodyBones.RightLowerLeg, "leg_stretch.r");
                    stumpParent = GetHumanBone(HumanBodyBones.RightUpperLeg, "thigh_stretch.r");
                    childTipBone = GetHumanBone(HumanBodyBones.RightFoot, "foot.r");
                }
                break;
        }

        if (boneToHide == null) return;

        Vector3 cutPos = boneToHide.position;
        Vector3 limbDir = childTipBone != null && (childTipBone.position - cutPos).sqrMagnitude > 0.002f
            ? (childTipBone.position - cutPos).normalized
            : (isArm ? safeDir : Vector3.down);

        // 1. Fiziksel kopmuş uzvu fırlat (kemik küçülmeden önce)
        float limbLength = childTipBone != null
            ? Mathf.Clamp(Vector3.Distance(cutPos, childTipBone.position) + (isArm ? 0.16f : 0.18f), 0.30f, 0.60f)
            : (isArm ? 0.36f : 0.46f);
        float limbRadius = isArm ? 0.068f : 0.088f;
        SpawnSeveredLimbProp(cutPos, limbDir, limbLength, limbRadius, safeDir, isArm, upperCut);

        // 2. Görsel kemiği gizle
        ShrinkBone(boneToHide);

        // 3. Ekleme kanlı kesik kütük + nabız gibi fışkıran damar ekle
        if (stumpParent != null)
        {
            Transform stumpTr = CreateStumpVisual(stumpParent, cutPos, limbDir, isArm ? 0.056f : 0.072f, showBoneTip: true, limb: limb);
            float limbDur = Mathf.Max(2f, severedLimbBleedDuration);
            _activeStumps.Add(new StumpEmitter
            {
                anchor = stumpTr,
                localSprayDir = Vector3.forward,
                totalDuration = limbDur,
                remainingDuration = limbDur,
                nextPulseIn = 0.06f
            });
            enabled = true;
        }

        // 4. Et parçaları + kan patlaması + duvar/zemin sıçraması
        SpawnMeatGibs(cutPos, safeDir, 4, isHeadExplosion: false);
        EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
        if (blood != null && blood.enableBloodVfx)
        {
            blood.SpawnGoreExplosion(cutPos, safeDir, isHeadExplosion: false);
        }

        // 5. İlgili ragdoll hitbox'larını devre dışı bırak
        DisableProxyHitboxesForLimb(limb, upperCut);
    }

    private void DropSwatWeaponToGround(Vector3 hitDir)
    {
        Transform handR = GetHumanBone(HumanBodyBones.RightHand, "Hand_R");
        if (handR == null) return;

        for (int i = handR.childCount - 1; i >= 0; i--)
        {
            Transform child = handR.GetChild(i);
            if (child == null) continue;
            if (child.name.StartsWith("_Studio") || child.name == "FireMuzzle") continue;
            if (child.GetComponentInChildren<MeshRenderer>(true) == null) continue;

            Vector3 worldScale = child.lossyScale;
            EnemyWeaponSocket sock = child.GetComponent<EnemyWeaponSocket>();
            if (sock != null) sock.enabled = false;
            child.SetParent(null, true);
            child.localScale = new Vector3(
                Mathf.Max(0.001f, Mathf.Abs(worldScale.x)),
                Mathf.Max(0.001f, Mathf.Abs(worldScale.y)),
                Mathf.Max(0.001f, Mathf.Abs(worldScale.z)));
            SetLayerRecursive(child, 2);

            Collider existingCol = child.GetComponent<Collider>();
            if (existingCol == null)
            {
                BoxCollider bc = child.gameObject.AddComponent<BoxCollider>();
                bc.size = new Vector3(6f, 18f, 65f); // Scaled weapon child size (~0.007 world scale)
            }

            Rigidbody rb = child.GetComponent<Rigidbody>();
            if (rb == null) rb = child.gameObject.AddComponent<Rigidbody>();
            rb.mass = 2.8f;
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.AddForce((hitDir + Vector3.up * 0.65f).normalized * Random.Range(2.5f, 4.5f), ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 8f, ForceMode.Impulse);

            IgnorePlayerCollisions(child.gameObject);
            if (!GoreTestArenaController.IsArenaPersistenceActive)
            {
                Destroy(child.gameObject, 22f);
            }
        }
    }

    private void ShrinkBone(Transform bone)
    {
        if (bone == null) return;

        DecalProjector[] projectors = bone.GetComponentsInChildren<DecalProjector>(true);
        for (int i = 0; i < projectors.Length; i++)
        {
            DecalProjector proj = projectors[i];
            if (proj == null) continue;
            if (proj.gameObject.name == "_BodyBulletWound")
            {
                Destroy(proj.gameObject);
            }
            else if (proj.transform.parent != null && proj.transform.parent.name == "_BodyBulletWound")
            {
                Destroy(proj.transform.parent.gameObject);
            }
            else
            {
                proj.enabled = false;
            }
        }

        bone.localScale = new Vector3(0.0001f, 0.0001f, 0.0001f);
        if (!_shrunkenBones.Contains(bone))
        {
            _shrunkenBones.Add(bone);
        }
        enabled = true;
    }

    private static void SetLayerRecursive(Transform root, int layer)
    {
        if (root == null) return;
        root.gameObject.layer = layer;
        for (int i = 0; i < root.childCount; i++)
        {
            SetLayerRecursive(root.GetChild(i), layer);
        }
    }

    /// <summary>
    /// Dusmani patlayici ile tamamen parcalara ayirir (Kafatasi, Cene, Kaburga, Pelvis, Kemikler, Et Yiginlari + Kan Patlamasi).
    /// </summary>
    public void TriggerFullBodyExplosion(Vector3 explosionOrigin, float explosionForce = 10.5f)
    {
        if (!enableGore || _isFullBodyExploded) return;
        _isFullBodyExploded = true;

        EnsureAnimatorReference();
        Transform hips = GetHumanBone(HumanBodyBones.Hips, "Hips");
        Transform chest = GetHumanBone(HumanBodyBones.Chest, "Spine_01");

        Vector3 centerPos = hips != null
            ? hips.position + Vector3.up * 0.18f
            : (chest != null ? chest.position : transform.position + Vector3.up * 0.95f);

        Vector3 rawDir = centerPos - explosionOrigin;
        Vector3 blastDir = rawDir.sqrMagnitude > 0.01f ? rawDir.normalized : Vector3.up;

        DropSwatWeaponToGround(blastDir);

        EnemyHealth eh = GetComponent<EnemyHealth>();
        if (eh != null && !eh.IsDead && !eh.isImmortal)
        {
            eh.TakeDamage(new DamageInfo
            {
                amount = eh.CurrentHealth + 999f,
                hitPoint = centerPos,
                hitNormal = -blastDir,
                hitDirection = blastDir,
                impulseForce = explosionForce,
                weaponId = 2,
                isHeadshot = false,
                hitZone = EnemyHitZone.Chest,
                instigator = null
            });
        }

        if (_ragdoll != null)
        {
            _ragdoll.StopAgonyImmediately();
        }
        _activeStumps.Clear();

        EnemyAI ai = GetComponent<EnemyAI>();
        if (ai != null) ai.enabled = false;

        UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null) agent.enabled = false;

        if (_animator != null) _animator.enabled = false;

        Renderer[] rends = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] != null) rends[i].enabled = false;
        }

        Collider[] cols = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] != null) cols[i].enabled = false;
        }

        Rigidbody[] rbs = GetComponentsInChildren<Rigidbody>(true);
        for (int i = 0; i < rbs.Length; i++)
        {
            if (rbs[i] != null) rbs[i].isKinematic = true;
        }

        SpawnExplosionGibBurst(centerPos, blastDir, explosionForce, use3dGoreAssetLibrary, explosionGibScale);
        PlayGoreImpactAudio();
    }

    /// <summary>
    /// Sahnede dusman olmadiginda veya test butonunda bagimsiz patlama gib onizlemesi uretir.
    /// </summary>
    public static void SpawnStandaloneExplosionGibPreview(Vector3 centerPos, Vector3 blastDir, float explosionForce = 10.5f)
    {
        Vector3 safeDir = blastDir.sqrMagnitude > 0.001f ? blastDir.normalized : Vector3.up;
        SpawnExplosionGibBurst(centerPos, safeDir, explosionForce, true, 1.0f);
    }

    private static void SpawnExplosionGibBurst(Vector3 centerPos, Vector3 blastDir, float explosionForce, bool useLibrary, float runtimeScaleMul)
    {
        GoreMeshLibrary lib = useLibrary ? GoreMeshLibrary.Load() : null;

        EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
        bool hasFloor = EnemyBloodVFXSystem.TryFindStaticSurfaceHit(
            centerPos + Vector3.up * 0.45f,
            Vector3.down,
            4.5f,
            out RaycastHit floorHit);

        if (blood != null && blood.enableBloodVfx)
        {
            blood.SpawnGoreExplosion(centerPos, blastDir, isHeadExplosion: true);
            blood.SpawnCorpseBloodPool(null, hasFloor ? floorHit.point : centerPos);
        }

        if (lib == null) return;

        float forceScale = Mathf.Clamp(explosionForce * 0.85f, 5.5f, 16f);

        // 1. Kafatasi + Cene
        GoreSlotConfig skullSlot = lib.GetSlot(GoreSlotType.ExplosionSkull);
        SpawnExplosionSlotGibProp(skullSlot, centerPos + Vector3.up * 0.45f, GoreMeshLibrary.GetSlotDefaultBaseSize(GoreSlotType.ExplosionSkull), runtimeScaleMul, 1.1f, blastDir, forceScale * 1.1f);

        GoreSlotConfig jawSlot = lib.GetSlot(GoreSlotType.ExplosionJaw);
        SpawnExplosionSlotGibProp(jawSlot, centerPos + Vector3.up * 0.35f, GoreMeshLibrary.GetSlotDefaultBaseSize(GoreSlotType.ExplosionJaw), runtimeScaleMul, 0.4f, blastDir, forceScale);

        // 2. Kaburga Kafesi + Pelvis
        GoreSlotConfig ribSlot = lib.GetSlot(GoreSlotType.ExplosionRibcage);
        SpawnExplosionSlotGibProp(ribSlot, centerPos + Vector3.up * 0.22f, GoreMeshLibrary.GetSlotDefaultBaseSize(GoreSlotType.ExplosionRibcage), runtimeScaleMul, 1.8f, blastDir, forceScale * 0.82f);

        GoreSlotConfig pelvisSlot = lib.GetSlot(GoreSlotType.ExplosionPelvis);
        SpawnExplosionSlotGibProp(pelvisSlot, centerPos + Vector3.down * 0.08f, GoreMeshLibrary.GetSlotDefaultBaseSize(GoreSlotType.ExplosionPelvis), runtimeScaleMul, 1.4f, blastDir, forceScale * 0.85f);

        // 3. 5 Uzun/Cesitli Kemik
        GoreSlotConfig boneSlot = lib.GetSlot(GoreSlotType.ExplosionLongBones);
        float boneBase = GoreMeshLibrary.GetSlotDefaultBaseSize(GoreSlotType.ExplosionLongBones);
        for (int i = 0; i < 5; i++)
        {
            SpawnExplosionSlotGibProp(boneSlot, centerPos + Random.insideUnitSphere * 0.18f, boneBase * Random.Range(0.85f, 1.25f), runtimeScaleMul, 0.65f, blastDir, forceScale);
        }

        // 4. 6 Ucan Kanli Et & Uzuv Parcasi
        GoreSlotConfig meatSlot = lib.GetSlot(GoreSlotType.ExplosionMeatChunks);
        float meatBase = GoreMeshLibrary.GetSlotDefaultBaseSize(GoreSlotType.ExplosionMeatChunks);
        for (int i = 0; i < 6; i++)
        {
            SpawnExplosionSlotGibProp(meatSlot, centerPos + Random.insideUnitSphere * 0.20f, meatBase * Random.Range(0.75f, 1.30f), runtimeScaleMul, 0.5f, blastDir, forceScale * Random.Range(0.85f, 1.25f));
        }

        // 5. Zemine Yayilan 1-2 Buyuk Et Yigini
        GoreSlotConfig heapSlot = lib.GetSlot(GoreSlotType.ExplosionFloorHeaps);
        if (heapSlot != null && heapSlot.enabled)
        {
            float heapBase = GoreMeshLibrary.GetSlotDefaultBaseSize(GoreSlotType.ExplosionFloorHeaps);
            int heapCount = Random.Range(1, 3);
            for (int h = 0; h < heapCount; h++)
            {
                GameObject heapPrefab = GoreMeshLibrary.PickRandom(heapSlot);
                if (heapPrefab == null) continue;

                Vector3 offsetXZ = new Vector3(Random.Range(-0.75f, 0.75f), 0f, Random.Range(-0.75f, 0.75f));
                if (EnemyBloodVFXSystem.TryFindStaticSurfaceHit(centerPos + offsetXZ + Vector3.up * 0.5f, Vector3.down, 4.5f, out RaycastHit heapHit))
                {
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, heapHit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                    GameObject heapGo = InstantiateSlotVisual(
                        heapSlot,
                        heapPrefab,
                        null,
                        heapHit.point + heapHit.normal * 0.02f,
                        rot,
                        heapBase * Random.Range(0.85f, 1.18f),
                        runtimeScaleMul,
                        alignLongAxisToZ: false,
                        alignLongAxisToY: false,
                        castShadows: true);
                    if (heapGo != null)
                    {
                        heapGo.name = "_ExplosionFleshHeap";
                        GorePhysicsPiece.SetupSolidFittedPhysics(heapGo, heapGo, 0f, isStaticFloorHeap: true, GetCachedPlayerColliders());
                        if (!GoreTestArenaController.IsArenaPersistenceActive)
                        {
                            Destroy(heapGo, 36f);
                        }
                    }
                }
            }
        }
    }

    private static void SpawnExplosionSlotGibProp(
        GoreSlotConfig slot,
        Vector3 spawnPos,
        float baseTargetMaxDim,
        float runtimeScaleMul,
        float mass,
        Vector3 blastDir,
        float blastSpeed)
    {
        if (slot == null || !slot.enabled) return;
        GameObject prefab = GoreMeshLibrary.PickRandom(slot);
        if (prefab == null) return;

        GameObject gibRoot = new GameObject("_ExplosionGib3D");
        gibRoot.transform.position = spawnPos;
        gibRoot.transform.rotation = Random.rotation;

        GameObject visualHolder = InstantiateSlotVisual(
            slot,
            prefab,
            gibRoot.transform,
            spawnPos,
            gibRoot.transform.rotation,
            baseTargetMaxDim,
            runtimeScaleMul,
            alignLongAxisToZ: false,
            alignLongAxisToY: false,
            castShadows: true);

        GorePhysicsPiece.SetupSolidFittedPhysics(gibRoot, visualHolder, mass, isStaticFloorHeap: false, GetCachedPlayerColliders());
        Rigidbody rb = gibRoot.GetComponent<Rigidbody>();

        Vector3 tossDir = (blastDir * 0.45f + Vector3.up * Random.Range(0.40f, 0.95f) + Random.insideUnitSphere * 0.78f).normalized;
        if (rb != null)
        {
            rb.AddForce(tossDir * (blastSpeed * Random.Range(0.75f, 1.25f)), ForceMode.VelocityChange);
            rb.AddTorque(Random.insideUnitSphere * Random.Range(9f, 20f), ForceMode.VelocityChange);
        }

        if (!GoreTestArenaController.IsArenaPersistenceActive)
        {
            Destroy(gibRoot, 26f);
        }
    }

    public static GameObject InstantiateSlotVisual(
        GoreSlotConfig slot,
        GameObject explicitPrefab,
        Transform parent,
        Vector3 worldPos,
        Quaternion worldRot,
        float baseTargetMaxDim,
        float runtimeScaleMul,
        bool alignLongAxisToZ,
        bool alignLongAxisToY,
        bool castShadows)
    {
        GameObject prefab = explicitPrefab != null ? explicitPrefab : GoreMeshLibrary.PickRandom(slot);
        if (prefab == null) return null;

        float slotScale = slot != null ? Mathf.Clamp(slot.scaleMultiplier, 0.15f, 4.0f) : 1.0f;
        float finalTargetDim = Mathf.Max(0.01f, baseTargetMaxDim * slotScale * Mathf.Clamp(runtimeScaleMul, 0.25f, 3.0f));
        Vector3 posOff = slot != null ? slot.positionOffset : Vector3.zero;
        Vector3 rotOff = slot != null ? slot.rotationOffset : Vector3.zero;
        Material overrideMat = slot != null ? slot.overrideMaterial : null;

        Quaternion finalWorldRot = worldRot * Quaternion.Euler(rotOff);
        Vector3 finalWorldPos = worldPos + worldRot * posOff;

        return InstantiateNormalizedGoreVisual(
            prefab,
            overrideMat,
            parent,
            finalWorldPos,
            finalWorldRot,
            finalTargetDim,
            alignLongAxisToZ,
            alignLongAxisToY,
            castShadows);
    }

    public static GameObject InstantiateNormalizedGoreVisual(
        GameObject prefab,
        Material overrideMat,
        Transform parent,
        Vector3 worldPos,
        Quaternion worldRot,
        float targetMaxDim,
        bool alignLongAxisToZ,
        bool alignLongAxisToY,
        bool castShadows)
    {
        if (prefab == null) return null;

        Quaternion prefabRot = prefab.transform.localRotation;
        Vector3 prefabScale = prefab.transform.localScale;

        GameObject visual = Instantiate(prefab);
        visual.name = prefab.name + "_Visual";
        visual.transform.SetParent(null, false);
        visual.transform.position = Vector3.zero;
        visual.transform.rotation = prefabRot;
        visual.transform.localScale = prefabScale;
        SetLayerRecursive(visual.transform, 2);

        Collider[] cols = visual.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] != null)
            {
                cols[i].enabled = false;
#if UNITY_EDITOR
                if (!Application.isPlaying) DestroyImmediate(cols[i]);
                else
#endif
                Destroy(cols[i]);
            }
        }

        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
        UnityEngine.Rendering.ShadowCastingMode shadowMode = castShadows
            ? UnityEngine.Rendering.ShadowCastingMode.On
            : UnityEngine.Rendering.ShadowCastingMode.Off;

        bool hasCachedBounds = s_NormalizedBoundsCache.TryGetValue(prefab, out CachedGoreBounds cb);
        Bounds combinedBounds = new Bounds(Vector3.zero, Vector3.zero);
        bool hasBounds = false;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;
            if (overrideMat != null) r.sharedMaterial = overrideMat;
            r.shadowCastingMode = shadowMode;

            if (!hasCachedBounds)
            {
                if (!hasBounds)
                {
                    combinedBounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    combinedBounds.Encapsulate(r.bounds);
                }
            }
        }

        if (!hasCachedBounds)
        {
            Vector3 bSize = hasBounds ? combinedBounds.size : Vector3.one * 0.1f;
            cb = new CachedGoreBounds
            {
                size = bSize,
                center = hasBounds ? combinedBounds.center : Vector3.zero,
                maxDim = Mathf.Max(bSize.x, Mathf.Max(bSize.y, bSize.z)),
                prefabRot = prefabRot,
                prefabScale = prefabScale
            };
            s_NormalizedBoundsCache[prefab] = cb;
        }

        Vector3 size = cb.size;
        Vector3 center = cb.center;
        float maxDim = cb.maxDim;
        float scaleFactor = maxDim > 0.0001f ? (targetMaxDim / maxDim) : 1f;

        Quaternion alignRot = Quaternion.identity;
        if (alignLongAxisToZ)
        {
            if (size.x >= size.y && size.x >= size.z) alignRot = Quaternion.Euler(0f, 90f, 0f);
            else if (size.y >= size.x && size.y >= size.z) alignRot = Quaternion.Euler(90f, 0f, 0f);
        }
        else if (alignLongAxisToY)
        {
            if (size.x >= size.y && size.x >= size.z) alignRot = Quaternion.Euler(0f, 0f, 90f);
            else if (size.z >= size.x && size.z >= size.y) alignRot = Quaternion.Euler(90f, 0f, 0f);
        }

        GameObject holder = new GameObject("_GoreVisualHolder");
        holder.layer = 2;
        visual.transform.SetParent(holder.transform, false);
        visual.transform.localRotation = alignRot * prefabRot;
        visual.transform.localScale = prefabScale * scaleFactor;
        visual.transform.localPosition = -(alignRot * (center * scaleFactor));

        holder.transform.position = worldPos;
        holder.transform.rotation = worldRot;
        if (parent != null)
        {
            holder.transform.SetParent(parent, true);
        }

        return holder;
    }

    private Transform CreateStumpVisual(Transform parentBone, Vector3 worldPos, Vector3 worldOutDir, float radius, bool showBoneTip, GoreLimb limb = GoreLimb.None)
    {
        Vector3 safeOut = worldOutDir.sqrMagnitude > 0.001f ? worldOutDir.normalized : Vector3.up;

        GameObject stumpRoot = new GameObject("_GoreStump");
        stumpRoot.layer = 2;
        stumpRoot.transform.position = worldPos;
        stumpRoot.transform.rotation = Quaternion.LookRotation(safeOut);
        stumpRoot.transform.SetParent(parentBone, true);

        GoreMeshLibrary lib = use3dGoreAssetLibrary ? GoreMeshLibrary.Load() : null;
        if (lib == null) return stumpRoot.transform;

        GoreSlotType meatSlotType;
        GoreSlotType boneSlotType;
        switch (limb)
        {
            case GoreLimb.Head:
                meatSlotType = GoreSlotType.NeckStumpMeat;
                boneSlotType = GoreSlotType.NeckBoneTip;
                break;
            case GoreLimb.LeftLeg:
            case GoreLimb.RightLeg:
                meatSlotType = GoreSlotType.LegStumpMeat;
                boneSlotType = GoreSlotType.LegBoneTip;
                break;
            default:
                meatSlotType = GoreSlotType.ArmStumpMeat;
                boneSlotType = GoreSlotType.ArmBoneTip;
                break;
        }

        GoreSlotConfig meatSlot = lib.GetSlot(meatSlotType);
        if (meatSlot != null && meatSlot.enabled)
        {
            InstantiateSlotVisual(
                meatSlot,
                null,
                stumpRoot.transform,
                worldPos,
                stumpRoot.transform.rotation,
                radius * 2.55f,
                stumpMeatScale,
                alignLongAxisToZ: false,
                alignLongAxisToY: false,
                castShadows: false);
        }

        if (showBoneTip)
        {
            GoreSlotConfig boneSlot = lib.GetSlot(boneSlotType);
            if (boneSlot != null && boneSlot.enabled)
            {
                InstantiateSlotVisual(
                    boneSlot,
                    null,
                    stumpRoot.transform,
                    worldPos + safeOut * (radius * 0.60f),
                    stumpRoot.transform.rotation,
                    radius * 2.25f,
                    stumpBoneScale,
                    alignLongAxisToZ: true,
                    alignLongAxisToY: false,
                    castShadows: false);
            }
        }

        return stumpRoot.transform;
    }

    private void SpawnSeveredLimbProp(Vector3 pos, Vector3 limbDir, float length, float radius, Vector3 bulletDir, bool isArm, bool upperCut)
    {
        GoreMeshLibrary lib = use3dGoreAssetLibrary ? GoreMeshLibrary.Load() : null;
        if (lib == null) return;

        GoreSlotType limbSlotType;
        if (isArm)
        {
            limbSlotType = upperCut ? GoreSlotType.SeveredUpperArm : GoreSlotType.SeveredLowerArmOrHand;
        }
        else
        {
            limbSlotType = upperCut ? GoreSlotType.SeveredUpperLeg : GoreSlotType.SeveredLowerLegOrFoot;
        }

        GoreSlotConfig limbSlot = lib.GetSlot(limbSlotType);
        if (limbSlot == null || !limbSlot.enabled) return;

        GameObject limbPrefab = GoreMeshLibrary.PickRandom(limbSlot);
        if (limbPrefab == null) return;

        float baseTargetDim = isArm
            ? (upperCut ? Mathf.Max(0.56f, length * 1.45f) : Mathf.Max(0.32f, length * 1.15f))
            : (upperCut ? Mathf.Max(0.70f, length * 1.45f) : Mathf.Max(0.42f, length * 1.15f));
        float runtimeMul = isArm ? severedArmScale : severedLegScale;

        GameObject root = new GameObject("_SeveredLimb");
        root.transform.position = pos + limbDir * (length * 0.45f);
        root.transform.rotation = Quaternion.FromToRotation(Vector3.up, limbDir);

        GameObject limbHolder = InstantiateSlotVisual(
            limbSlot,
            limbPrefab,
            root.transform,
            root.transform.position,
            root.transform.rotation,
            baseTargetDim,
            runtimeMul,
            alignLongAxisToZ: false,
            alignLongAxisToY: true,
            castShadows: true);

        GorePhysicsPiece.SetupSolidFittedPhysics(root, limbHolder, 2.4f, isStaticFloorHeap: false, GetCachedPlayerColliders());
        Rigidbody rb = root.GetComponent<Rigidbody>();

        // Kopan uçta kanlı et & kemik kapağı
        CreateStumpVisual(
            root.transform,
            root.transform.position - limbDir * (length * 0.40f),
            -limbDir,
            radius * 0.92f,
            showBoneTip: true,
            limb: isArm ? GoreLimb.LeftArm : GoreLimb.LeftLeg);

        Vector3 tossDir = (bulletDir * 0.85f + Vector3.up * 0.52f + Random.insideUnitSphere * 0.25f).normalized;
        if (rb != null)
        {
            rb.AddForce(tossDir * Random.Range(4.8f, 8.2f), ForceMode.VelocityChange);
            rb.AddTorque(Random.insideUnitSphere * Random.Range(7f, 15f), ForceMode.VelocityChange);
        }

        if (!GoreTestArenaController.IsArenaPersistenceActive)
        {
            Destroy(root, 20f);
        }
    }

    private void SpawnMeatGibs(Vector3 origin, Vector3 bulletDir, int count, bool isHeadExplosion)
    {
        GoreMeshLibrary lib = use3dGoreAssetLibrary ? GoreMeshLibrary.Load() : null;
        if (lib == null) return;

        GoreSlotConfig slot = lib.GetSlot(GoreSlotType.HeadshotGibs);
        if (slot == null || !slot.enabled) return;

        float baseSize = GoreMeshLibrary.GetSlotDefaultBaseSize(GoreSlotType.HeadshotGibs);
        float gibScaleMul = isHeadExplosion ? explosionGibScale : 1.0f;

        for (int i = 0; i < count; i++)
        {
            GameObject gibPrefab = GoreMeshLibrary.PickRandom(slot);
            if (gibPrefab == null) continue;

            float itemBase = baseSize * Random.Range(0.72f, 1.32f);
            Vector3 spawnPos = origin + Random.insideUnitSphere * 0.08f;

            GameObject gibRoot = new GameObject("_GoreGib3D");
            gibRoot.transform.position = spawnPos;
            gibRoot.transform.rotation = Random.rotation;

            GameObject gibHolder = InstantiateSlotVisual(
                slot,
                gibPrefab,
                gibRoot.transform,
                spawnPos,
                gibRoot.transform.rotation,
                itemBase,
                gibScaleMul,
                alignLongAxisToZ: false,
                alignLongAxisToY: false,
                castShadows: false);

            GorePhysicsPiece.SetupSolidFittedPhysics(gibRoot, gibHolder, 0.35f, isStaticFloorHeap: false, GetCachedPlayerColliders());
            Rigidbody rb = gibRoot.GetComponent<Rigidbody>();

            Vector3 dir = (bulletDir * 0.65f + Vector3.up * Random.Range(0.25f, 0.85f) + Random.insideUnitSphere * 0.65f).normalized;
            if (rb != null)
            {
                rb.AddForce(dir * Random.Range(3.2f, isHeadExplosion ? 9.5f : 6.5f), ForceMode.VelocityChange);
                rb.AddTorque(Random.insideUnitSphere * 14f, ForceMode.VelocityChange);
            }

            if (!GoreTestArenaController.IsArenaPersistenceActive)
            {
                Destroy(gibRoot, 18f);
            }
        }
    }

    private void DisableProxyHitboxesForLimb(GoreLimb limb, bool upperCut)
    {
        switch (limb)
        {
            case GoreLimb.LeftArm:
                if (upperCut) DisableProxyHitboxes("Rag_UpperArmL");
                DisableProxyHitboxes("Rag_LowerArmL");
                break;
            case GoreLimb.RightArm:
                if (upperCut) DisableProxyHitboxes("Rag_UpperArmR");
                DisableProxyHitboxes("Rag_LowerArmR");
                break;
            case GoreLimb.LeftLeg:
                if (upperCut) DisableProxyHitboxes("Rag_ThighL");
                DisableProxyHitboxes("Rag_ShinL");
                DisableProxyHitboxes("Rag_FootL");
                break;
            case GoreLimb.RightLeg:
                if (upperCut) DisableProxyHitboxes("Rag_ThighR");
                DisableProxyHitboxes("Rag_ShinR");
                DisableProxyHitboxes("Rag_FootR");
                break;
        }
    }

    private void DisableProxyHitboxes(string proxyName)
    {
        if (string.IsNullOrEmpty(proxyName)) return;
        Transform rootSearch = _ragdoll != null && _ragdoll.ragdollRoot != null ? _ragdoll.ragdollRoot : transform;
        Transform found = FindChildRecursive(rootSearch, proxyName);
        if (found == null) return;

        Collider col = found.GetComponent<Collider>();
        if (col != null) col.enabled = false;
        EnemyHitbox hb = found.GetComponent<EnemyHitbox>();
        if (hb != null) hb.enabled = false;
    }

    private static void IgnorePlayerCollisions(GameObject prop)
    {
        if (prop == null) return;
        Collider propCol = prop.GetComponent<Collider>();
        if (propCol == null) return;

        Collider[] pCols = GetCachedPlayerColliders();
        if (pCols == null) return;
        for (int i = 0; i < pCols.Length; i++)
        {
            if (pCols[i] != null) Physics.IgnoreCollision(propCol, pCols[i], true);
        }
    }

    private void EnsureAnimatorReference()
    {
        if (_animator == null)
        {
            if (_visual != null && _visual.targetAnimator != null) _animator = _visual.targetAnimator;
            else _animator = GetComponentInChildren<Animator>(true);
        }
    }

    private Transform GetHumanBone(HumanBodyBones bone, string fallbackName)
    {
        if (_animator != null && _animator.isHuman)
        {
            Transform t = _animator.GetBoneTransform(bone);
            if (t != null) return t;
        }
        return FindChildRecursive(transform, fallbackName);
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

    private static AudioClip GetOrCreateProceduralSquishClip()
    {
        if (_procGoreSquishClip != null) return _procGoreSquishClip;

        const int sampleRate = 22050;
        const float duration = 0.14f;
        int count = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[count];
        float phase = 0f;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)(count - 1);
            float env = (1f - t) * (1f - t);
            float freq = Mathf.Lerp(210f, 65f, t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            float noise = Mathf.PerlinNoise(i * 0.18f, 1.3f) * 2f - 1f;
            float thud = Mathf.Sin(phase) * 0.65f;
            samples[i] = (thud + noise * 0.55f) * env * 0.50f;
        }

        _procGoreSquishClip = AudioClip.Create("_ProcGoreSquish", count, 1, sampleRate, false);
        _procGoreSquishClip.SetData(samples, 0);
        return _procGoreSquishClip;
    }
}
