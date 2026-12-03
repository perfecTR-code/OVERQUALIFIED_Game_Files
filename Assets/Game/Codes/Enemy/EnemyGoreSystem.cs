using System.Collections.Generic;
using UnityEngine;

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
        public float remainingDuration;
        public float nextPulseIn;
    }

    [Header("=== GORE & UZUV KOPMA AYARLARI ===")]
    public bool enableGore = true;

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

    [Header("=== RDR2 CAN ÇEKİŞME (AGONY BLEEDOUT) ===")]
    public bool enableRdr2Agony = true;

    [Tooltip("Uzuv kopmasa bile ölümcül gövde/bel vuruşlarında yerde can çekişme olasılığı")]
    [Range(0f, 1f)]
    public float nonSeverBodyAgonyChance = 0.35f;

    [Tooltip("Yerde can çekişme süresi aralığı (saniye)")]
    public Vector2 agonyDurationRange = new Vector2(3.8f, 5.8f);

    [Header("=== GORE & CAN ÇEKİŞME SESLERİ (ASSET SWAP SLOTLARI) ===")]
    public AudioClip[] agonyGroanClips;
    public AudioClip[] goreSquishClips;
    [Range(0f, 1f)]
    public float goreAudioVolume = 0.75f;

    public bool HasAnySeveredLimb => _severedLimbs.Count > 0;

    private Animator _animator;
    private EnemyVisualBridge _visual;
    private EnemyRagdollController _ragdoll;
    private AudioSource _audioSource;

    private readonly HashSet<GoreLimb> _severedLimbs = new HashSet<GoreLimb>();
    private readonly List<Transform> _shrunkenBones = new List<Transform>(8);
    private readonly List<StumpEmitter> _activeStumps = new List<StumpEmitter>(6);
    private readonly float[] _limbDamage = new float[6];
    private string _lastHitBoneName = "";

    private static Material _sharedMeatMat;
    private static Material _sharedBoneMat;
    private static Material _sharedSwatLimbMat;
    private static Material _sharedHelmetMat;
    private static AudioClip _procGoreSquishClip;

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
    }

    public bool IsLimbSevered(GoreLimb limb)
    {
        return _severedLimbs.Contains(limb);
    }

    public void ResetGoreState()
    {
        _severedLimbs.Clear();
        _shrunkenBones.Clear();
        _activeStumps.Clear();
        for (int i = 0; i < _limbDamage.Length; i++)
        {
            _limbDamage[i] = 0f;
        }
    }

    private void Update()
    {
        if (_activeStumps.Count == 0 || Time.timeScale <= 0.0001f)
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
            if (emitter.nextPulseIn <= 0f)
            {
                emitter.nextPulseIn = Random.Range(0.28f, 0.48f);
                Vector3 sprayDir = emitter.anchor.TransformDirection(emitter.localSprayDir);
                EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
                if (blood != null && blood.enableBloodVfx)
                {
                    blood.SpawnArterialPulse(emitter.anchor.position, sprayDir);
                }
            }
            _activeStumps[i] = emitter;
        }
    }

    private void LateUpdate()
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

    public void PulseActiveStumps()
    {
        if (_activeStumps.Count == 0) return;

        EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
        if (blood == null || !blood.enableBloodVfx) return;

        for (int i = 0; i < _activeStumps.Count; i++)
        {
            StumpEmitter emitter = _activeStumps[i];
            if (emitter.anchor == null) continue;
            Vector3 sprayDir = emitter.anchor.TransformDirection(emitter.localSprayDir);
            blood.SpawnArterialPulse(emitter.anchor.position, sprayDir);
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

        GoreLimb limb = ResolveLimbFromHit(hitBoneName, zone, isHeadshot);
        if (limb == GoreLimb.None || _severedLimbs.Contains(limb))
            return;

        _lastHitBoneName = hitBoneName ?? "";
        float dmgAdd = weaponId == 2 ? 40f : (weaponId == 3 ? 22f : 28f);
        _limbDamage[(int)limb] += dmgAdd;

        if (weaponId == 2 || _limbDamage[(int)limb] >= limbSeverDamageThreshold || (limb == GoreLimb.Head && Random.value <= 0.7f))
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

    private void ExecuteHeadExplosion(Vector3 hitPoint, Vector3 safeDir)
    {
        Transform headBone = GetHumanBone(HumanBodyBones.Head, "Head");
        Transform neckBone = GetHumanBone(HumanBodyBones.Neck, "Neck");
        if (neckBone == null) neckBone = GetHumanBone(HumanBodyBones.UpperChest, "Spine_02");
        if (neckBone == null) neckBone = GetHumanBone(HumanBodyBones.Chest, "Spine_01");

        // 1. Vurulan kask / şapka / gözlük / maske aksesuarlarını gizle ve kaskı fırlat
        bool hadVisibleHelmet = false;
        SkinnedMeshRenderer[] smrs = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for (int i = 0; i < smrs.Length; i++)
        {
            SkinnedMeshRenderer smr = smrs[i];
            if (smr == null) continue;
            string n = smr.gameObject.name;

            if (n.Contains("Helmet"))
            {
                if (smr.enabled && smr.gameObject.activeInHierarchy) hadVisibleHelmet = true;
                smr.enabled = false;
            }
            else if (n.Contains("Hair") || n.Contains("Mask") || n.Contains("Glasse") ||
                     n.Contains("EarPhone") || n.Contains("Hat") || n.Contains("Head") ||
                     n.Contains("TelegraphOrb"))
            {
                smr.enabled = false;
            }
        }

        if (headBone != null)
        {
            ShrinkBone(headBone);
            Vector3 helmPos = headBone.position + Vector3.up * 0.14f;
            if (hadVisibleHelmet)
            {
                SpawnPoppedHelmet(helmPos, safeDir);
            }
        }

        // 2. Boyun kesik kütüğü + fışkıran arter kanı
        if (neckBone != null)
        {
            Vector3 stumpOrigin = headBone != null ? Vector3.Lerp(neckBone.position, headBone.position, 0.55f) : neckBone.position + Vector3.up * 0.08f;
            Transform stumpTr = CreateStumpVisual(neckBone, stumpOrigin, Vector3.up, 0.068f, showBoneTip: true);
            _activeStumps.Add(new StumpEmitter
            {
                anchor = stumpTr,
                localSprayDir = Vector3.up,
                remainingDuration = 3.2f,
                nextPulseIn = 0.05f
            });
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
            ? Mathf.Clamp(Vector3.Distance(cutPos, childTipBone.position) + (isArm ? 0.14f : 0.16f), 0.28f, 0.55f)
            : (isArm ? 0.34f : 0.44f);
        float limbRadius = isArm ? 0.068f : 0.088f;
        SpawnSeveredLimbProp(cutPos, limbDir, limbLength, limbRadius, safeDir);

        // 2. Görsel kemiği gizle
        ShrinkBone(boneToHide);

        // 3. Ekleme kanlı kesik kütük + nabız gibi fışkıran damar ekle
        if (stumpParent != null)
        {
            Transform stumpTr = CreateStumpVisual(stumpParent, cutPos, limbDir, isArm ? 0.056f : 0.072f, showBoneTip: true);
            _activeStumps.Add(new StumpEmitter
            {
                anchor = stumpTr,
                localSprayDir = Vector3.forward,
                remainingDuration = 4.2f,
                nextPulseIn = 0.06f
            });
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
            child.SetParent(null, true);
            child.localScale = new Vector3(
                Mathf.Max(0.001f, Mathf.Abs(worldScale.x)),
                Mathf.Max(0.001f, Mathf.Abs(worldScale.y)),
                Mathf.Max(0.001f, Mathf.Abs(worldScale.z)));
            child.gameObject.layer = 2;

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
            Destroy(child.gameObject, 22f);
        }
    }

    private void ShrinkBone(Transform bone)
    {
        if (bone == null) return;
        bone.localScale = new Vector3(0.0001f, 0.0001f, 0.0001f);
        if (!_shrunkenBones.Contains(bone))
        {
            _shrunkenBones.Add(bone);
        }
    }

    private Transform CreateStumpVisual(Transform parentBone, Vector3 worldPos, Vector3 worldOutDir, float radius, bool showBoneTip)
    {
        Vector3 safeOut = worldOutDir.sqrMagnitude > 0.001f ? worldOutDir.normalized : Vector3.up;

        GameObject stumpRoot = new GameObject("_GoreStump");
        stumpRoot.layer = 2;
        stumpRoot.transform.SetParent(parentBone, true);
        stumpRoot.transform.position = worldPos;
        stumpRoot.transform.rotation = Quaternion.LookRotation(safeOut);

        // Et kütüğü
        GameObject meat = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        meat.name = "_MeatCap";
        meat.layer = 2;
        Collider mc = meat.GetComponent<Collider>();
        if (mc != null) Destroy(mc);
        meat.transform.SetParent(stumpRoot.transform, false);
        meat.transform.localScale = new Vector3(radius * 2.0f, radius * 2.0f, radius * 1.45f);
        Renderer meatRend = meat.GetComponent<Renderer>();
        if (meatRend != null)
        {
            meatRend.sharedMaterial = GetOrCreateMeatMaterial();
            meatRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Kesik kemik ucu
        if (showBoneTip)
        {
            GameObject boneTip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            boneTip.name = "_BoneTip";
            boneTip.layer = 2;
            Collider bc = boneTip.GetComponent<Collider>();
            if (bc != null) Destroy(bc);
            boneTip.transform.SetParent(stumpRoot.transform, false);
            boneTip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            boneTip.transform.localPosition = new Vector3(0f, 0f, radius * 0.55f);
            boneTip.transform.localScale = new Vector3(radius * 0.58f, radius * 0.65f, radius * 0.58f);
            Renderer boneRend = boneTip.GetComponent<Renderer>();
            if (boneRend != null)
            {
                boneRend.sharedMaterial = GetOrCreateBoneMaterial();
                boneRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        return stumpRoot.transform;
    }

    private void SpawnSeveredLimbProp(Vector3 pos, Vector3 limbDir, float length, float radius, Vector3 bulletDir)
    {
        GameObject root = new GameObject("_SeveredLimb");
        root.layer = 2;
        root.transform.position = pos + limbDir * (length * 0.45f);
        root.transform.rotation = Quaternion.FromToRotation(Vector3.up, limbDir);

        CapsuleCollider cc = root.AddComponent<CapsuleCollider>();
        cc.direction = 1;
        cc.radius = radius;
        cc.height = Mathf.Max(radius * 2.1f, length);

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 2.4f;
        rb.linearDamping = 0.15f;
        rb.angularDamping = 0.35f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        // Koyu SWAT üniforma uzuv gövdesi
        GameObject bodyMesh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        bodyMesh.name = "LimbMesh";
        bodyMesh.layer = 2;
        Collider bmc = bodyMesh.GetComponent<Collider>();
        if (bmc != null) Destroy(bmc);
        bodyMesh.transform.SetParent(root.transform, false);
        bodyMesh.transform.localScale = new Vector3(radius * 1.9f, length * 0.48f, radius * 1.9f);
        Renderer bodyRend = bodyMesh.GetComponent<Renderer>();
        if (bodyRend != null) bodyRend.sharedMaterial = GetOrCreateSwatLimbMaterial();

        // Kopan uçta kanlı et & kemik kapağı
        CreateStumpVisual(root.transform, root.transform.position - limbDir * (length * 0.40f), -limbDir, radius * 0.92f, showBoneTip: true);

        IgnorePlayerCollisions(root);

        Vector3 tossDir = (bulletDir * 0.85f + Vector3.up * 0.52f + Random.insideUnitSphere * 0.25f).normalized;
        rb.AddForce(tossDir * Random.Range(4.8f, 8.2f), ForceMode.VelocityChange);
        rb.AddTorque(Random.insideUnitSphere * Random.Range(7f, 15f), ForceMode.VelocityChange);

        Destroy(root, 20f);
    }

    private void SpawnPoppedHelmet(Vector3 pos, Vector3 bulletDir)
    {
        GameObject helm = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        helm.name = "_PoppedHelmet";
        helm.layer = 2;
        helm.transform.position = pos;
        helm.transform.rotation = Random.rotation;
        helm.transform.localScale = new Vector3(0.24f, 0.19f, 0.27f);

        Renderer rend = helm.GetComponent<Renderer>();
        if (rend != null) rend.sharedMaterial = GetOrCreateHelmetMaterial();

        Rigidbody rb = helm.AddComponent<Rigidbody>();
        rb.mass = 1.1f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        IgnorePlayerCollisions(helm);
        Vector3 toss = (bulletDir * 0.55f + Vector3.up * 0.85f + Random.insideUnitSphere * 0.35f).normalized;
        rb.AddForce(toss * Random.Range(5.5f, 9.0f), ForceMode.VelocityChange);
        rb.AddTorque(Random.insideUnitSphere * 16f, ForceMode.VelocityChange);

        Destroy(helm, 18f);
    }

    private void SpawnMeatGibs(Vector3 origin, Vector3 bulletDir, int count, bool isHeadExplosion)
    {
        Material meatMat = GetOrCreateMeatMaterial();
        Material boneMat = GetOrCreateBoneMaterial();

        for (int i = 0; i < count; i++)
        {
            bool isBone = i % 3 == 2;
            GameObject gib = GameObject.CreatePrimitive(isBone ? PrimitiveType.Cube : PrimitiveType.Sphere);
            gib.name = isBone ? "_GoreBoneChunk" : "_GoreMeatChunk";
            gib.layer = 2;
            gib.transform.position = origin + Random.insideUnitSphere * 0.08f;
            gib.transform.rotation = Random.rotation;

            float s = isHeadExplosion ? Random.Range(0.055f, 0.11f) : Random.Range(0.045f, 0.085f);
            gib.transform.localScale = isBone
                ? new Vector3(s * 0.65f, s * 0.65f, s * 1.45f)
                : new Vector3(s, s * Random.Range(0.75f, 1.3f), s * Random.Range(0.8f, 1.2f));

            Renderer rend = gib.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = isBone ? boneMat : meatMat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            Rigidbody rb = gib.AddComponent<Rigidbody>();
            rb.mass = 0.25f;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

            IgnorePlayerCollisions(gib);

            Vector3 dir = (bulletDir * 0.65f + Vector3.up * Random.Range(0.25f, 0.85f) + Random.insideUnitSphere * 0.65f).normalized;
            rb.AddForce(dir * Random.Range(3.2f, isHeadExplosion ? 9.5f : 6.5f), ForceMode.VelocityChange);
            rb.AddTorque(Random.insideUnitSphere * 14f, ForceMode.VelocityChange);

            Destroy(gib, 16f);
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

        GameObject playerGo = Player1.Instance != null ? Player1.Instance.gameObject : GameObject.Find("Character");
        if (playerGo == null) return;

        Collider[] pCols = playerGo.GetComponentsInChildren<Collider>(true);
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

    private static Material GetOrCreateMeatMaterial()
    {
        if (_sharedMeatMat != null) return _sharedMeatMat;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return null;

        _sharedMeatMat = new Material(shader)
        {
            name = "_GoreMeatMat",
            hideFlags = HideFlags.DontSave
        };
        Color meatCol = new Color(0.38f, 0.015f, 0.015f, 1f);
        if (_sharedMeatMat.HasProperty("_BaseColor")) _sharedMeatMat.SetColor("_BaseColor", meatCol);
        if (_sharedMeatMat.HasProperty("_Color")) _sharedMeatMat.SetColor("_Color", meatCol);
        if (_sharedMeatMat.HasProperty("_Smoothness")) _sharedMeatMat.SetFloat("_Smoothness", 0.88f);
        if (_sharedMeatMat.HasProperty("_Metallic")) _sharedMeatMat.SetFloat("_Metallic", 0.05f);
        return _sharedMeatMat;
    }

    private static Material GetOrCreateBoneMaterial()
    {
        if (_sharedBoneMat != null) return _sharedBoneMat;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return null;

        _sharedBoneMat = new Material(shader)
        {
            name = "_GoreBoneMat",
            hideFlags = HideFlags.DontSave
        };
        Color boneCol = new Color(0.86f, 0.80f, 0.70f, 1f);
        if (_sharedBoneMat.HasProperty("_BaseColor")) _sharedBoneMat.SetColor("_BaseColor", boneCol);
        if (_sharedBoneMat.HasProperty("_Color")) _sharedBoneMat.SetColor("_Color", boneCol);
        if (_sharedBoneMat.HasProperty("_Smoothness")) _sharedBoneMat.SetFloat("_Smoothness", 0.45f);
        return _sharedBoneMat;
    }

    private static Material GetOrCreateSwatLimbMaterial()
    {
        if (_sharedSwatLimbMat != null) return _sharedSwatLimbMat;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return null;

        _sharedSwatLimbMat = new Material(shader)
        {
            name = "_GoreSwatLimbMat",
            hideFlags = HideFlags.DontSave
        };
        Color swatCol = new Color(0.11f, 0.13f, 0.17f, 1f);
        if (_sharedSwatLimbMat.HasProperty("_BaseColor")) _sharedSwatLimbMat.SetColor("_BaseColor", swatCol);
        if (_sharedSwatLimbMat.HasProperty("_Color")) _sharedSwatLimbMat.SetColor("_Color", swatCol);
        if (_sharedSwatLimbMat.HasProperty("_Smoothness")) _sharedSwatLimbMat.SetFloat("_Smoothness", 0.25f);
        return _sharedSwatLimbMat;
    }

    private static Material GetOrCreateHelmetMaterial()
    {
        if (_sharedHelmetMat != null) return _sharedHelmetMat;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return null;

        _sharedHelmetMat = new Material(shader)
        {
            name = "_GoreHelmetMat",
            hideFlags = HideFlags.DontSave
        };
        Color helmCol = new Color(0.08f, 0.09f, 0.11f, 1f);
        if (_sharedHelmetMat.HasProperty("_BaseColor")) _sharedHelmetMat.SetColor("_BaseColor", helmCol);
        if (_sharedHelmetMat.HasProperty("_Color")) _sharedHelmetMat.SetColor("_Color", helmCol);
        if (_sharedHelmetMat.HasProperty("_Smoothness")) _sharedHelmetMat.SetFloat("_Smoothness", 0.38f);
        return _sharedHelmetMat;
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
