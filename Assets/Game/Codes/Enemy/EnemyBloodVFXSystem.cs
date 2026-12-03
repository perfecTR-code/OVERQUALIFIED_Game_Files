using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 0-cost, modular CoD-style Blood VFX manager for SWAT bots (URP Forward compatible).
/// Combines:
/// 1) WarFX wispy crimson blood mist emitted in a configurable sphere radius,
/// 2) High-velocity directional liquid blood spray droplets,
/// 3) Glossy wet blood splatter decals on static walls/floors (URP/Lit Transparent Quads),
/// 4) Growing wet blood pool beneath fallen ragdoll corpses.
/// </summary>
public class EnemyBloodVFXSystem : MonoBehaviour
{
    private const string ConfigResourcesPath = "Enemies/SwatBloodVfxConfig";
    private const string WarFxSmokeNoisePath = "Assets/JMO Assets/WarFX/Desktop/Textures/Smoke/WFX_T_SmokeNoise.tga";
    private const string WarFxSmokeLoopPath = "Assets/JMO Assets/WarFX/Desktop/Textures/Smoke/WFX_T_SmokeLoopAlpha.tga";

    private static EnemyBloodVFXSystem _instance;
    public static EnemyBloodVFXSystem Instance => _instance;

    [Header("Master Toggle")]
    public bool enableBloodVfx = true;

    [Header("Layer 1 & 2: Blood Mist (Kan Dumanı)")]
    public bool enableBloodMist = true;
    [Range(0.02f, 1.5f)] public float mistRadius = 0.28f;
    [Range(1, 30)] public int mistCount = 8;
    [Range(0.2f, 2.5f)] public float mistSize = 0.85f;
    [Range(0.15f, 2.0f)] public float mistLifetime = 0.70f;
    [Range(0.05f, 1.0f)] public float mistAlpha = 0.78f;
    [Range(0.1f, 5.0f)] public float mistSpreadSpeed = 1.6f;

    [Header("Layer 3: Liquid Spray (Sıvı Sıçrama)")]
    public bool enableLiquidSpray = true;
    [Range(0.2f, 2.5f)] public float liquidSprayScale = 1.0f;

    [Header("Layer 4: Wet Decals & Corpse Pool (Duvar/Zemin İzi & Kan Gölü)")]
    public bool enableWallDecals = true;
    [Range(0.2f, 2.5f)] public float decalSize = 0.75f;
    [Range(10, 250)] public int maxDecals = 150;
    public bool enableCorpseBloodPool = true;

    private class BurstRig
    {
        public GameObject root;
        public ParticleSystem mistNoise;
        public ParticleSystem mistSoft;
        public ParticleSystem liquidSpray;
        public float busyUntil;
    }

    private readonly List<BurstRig> _rigPool = new List<BurstRig>(16);
    private readonly List<GameObject> _activeDecals = new List<GameObject>(96);
    private readonly List<Texture2D> _ownedTextures = new List<Texture2D>(8);
    private readonly List<Material> _ownedMaterials = new List<Material>(10);

    private Transform _poolRoot;
    private Transform _decalRoot;
    private int _decalStaggerIndex;
    private bool _initialized;

    private Texture2D _mistNoiseTex;
    private Texture2D _mistSoftTex;
    private Texture2D _dropletTex;
    private Texture2D[] _splatterTextures;
    private Texture2D _poolTexture;

    private Material _mistNoiseMat;
    private Material _mistSoftMat;
    private Material _dropletMat;
    private Material[] _splatterMats;
    private Material _poolMat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        EnsureInstance();
    }

    public static EnemyBloodVFXSystem EnsureInstance()
    {
        if (_instance != null) return _instance;

        EnemyBloodVFXSystem existing = FindFirstObjectByType<EnemyBloodVFXSystem>();
        if (existing != null)
        {
            _instance = existing;
            _instance.InitializeIfNeeded();
            return _instance;
        }

        GameObject go = new GameObject("EnemyBloodVFXSystem");
        if (Application.isPlaying)
        {
            DontDestroyOnLoad(go);
        }
        _instance = go.AddComponent<EnemyBloodVFXSystem>();
        _instance.InitializeIfNeeded();
        return _instance;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        InitializeIfNeeded();
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }

        for (int i = 0; i < _activeDecals.Count; i++)
        {
            if (_activeDecals[i] != null) Destroy(_activeDecals[i]);
        }
        _activeDecals.Clear();

        for (int i = 0; i < _ownedMaterials.Count; i++)
        {
            if (_ownedMaterials[i] != null) Destroy(_ownedMaterials[i]);
        }
        _ownedMaterials.Clear();

        for (int i = 0; i < _ownedTextures.Count; i++)
        {
            if (_ownedTextures[i] != null) Destroy(_ownedTextures[i]);
        }
        _ownedTextures.Clear();
    }

    public void InitializeIfNeeded()
    {
        if (_initialized) return;
        _initialized = true;

        GameObject poolGo = new GameObject("BloodBurstPool");
        poolGo.transform.SetParent(transform, false);
        _poolRoot = poolGo.transform;

        GameObject decalGo = new GameObject("BloodDecals");
        decalGo.transform.SetParent(transform, false);
        _decalRoot = decalGo.transform;

        LoadOrGenerateTextures();
        BuildMaterials();

        for (int i = 0; i < 8; i++)
        {
            _rigPool.Add(CreateBurstRig(i));
        }
    }

    private void LoadOrGenerateTextures()
    {
        SwatBloodVfxConfig cfg = Resources.Load<SwatBloodVfxConfig>(ConfigResourcesPath);
        if (cfg != null)
        {
            _mistNoiseTex = cfg.smokeNoiseTexture;
            _mistSoftTex = cfg.smokeSoftTexture;
        }

#if UNITY_EDITOR
        if (_mistNoiseTex == null)
        {
            _mistNoiseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(WarFxSmokeNoisePath);
        }
        if (_mistSoftTex == null)
        {
            _mistSoftTex = AssetDatabase.LoadAssetAtPath<Texture2D>(WarFxSmokeLoopPath);
        }
#endif

        if (_mistNoiseTex == null)
        {
            _mistNoiseTex = GenerateFbmSmokeTexture(256, 41, true);
            _ownedTextures.Add(_mistNoiseTex);
        }
        if (_mistSoftTex == null)
        {
            _mistSoftTex = GenerateFbmSmokeTexture(256, 97, false);
            _ownedTextures.Add(_mistSoftTex);
        }

        _dropletTex = GenerateDropletTexture(128);
        _ownedTextures.Add(_dropletTex);

        _splatterTextures = new Texture2D[4];
        for (int i = 0; i < _splatterTextures.Length; i++)
        {
            _splatterTextures[i] = GenerateSplatterDecalTexture(256, 1301 + i * 313, false);
            _ownedTextures.Add(_splatterTextures[i]);
        }

        _poolTexture = GenerateSplatterDecalTexture(256, 7717, true);
        _ownedTextures.Add(_poolTexture);
    }

    private void BuildMaterials()
    {
        _mistNoiseMat = CreateParticleTransparentMaterial(_mistNoiseTex, "Mat_BloodMistNoise");
        _mistSoftMat = CreateParticleTransparentMaterial(_mistSoftTex, "Mat_BloodMistSoft");
        _dropletMat = CreateParticleTransparentMaterial(_dropletTex, "Mat_BloodDroplet");

        _splatterMats = new Material[_splatterTextures.Length];
        for (int i = 0; i < _splatterTextures.Length; i++)
        {
            _splatterMats[i] = CreateWetDecalMaterial(_splatterTextures[i], "Mat_BloodDecal_" + i);
        }

        _poolMat = CreateWetDecalMaterial(_poolTexture, "Mat_BloodCorpsePool");
    }

    private Material CreateParticleTransparentMaterial(Texture2D tex, string matName)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        mat.name = matName;
        mat.hideFlags = HideFlags.DontSave;

        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", 0f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = 3000;

        _ownedMaterials.Add(mat);
        return mat;
    }

    private Material CreateWetDecalMaterial(Texture2D tex, string matName)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        mat.name = matName;
        mat.hideFlags = HideFlags.DontSave;

        Color wetBloodBase = new Color(0.75f, 0.04f, 0.04f, 0.94f);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 2f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.90f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.08f);
        if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 1f);
        if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 1f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", wetBloodBase);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", wetBloodBase);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = 3000;

        _ownedMaterials.Add(mat);
        return mat;
    }

    /// <summary>
    /// Spawns a multi-layered Call of Duty style blood impact at hitPoint.
    /// </summary>
    public void SpawnHitBlood(
        Vector3 hitPoint,
        Vector3 hitNormal,
        Vector3 hitDirection,
        bool isHeadshot,
        int weaponId,
        bool isKill)
    {
        if (!enableBloodVfx) return;
        InitializeIfNeeded();

        Vector3 safeNormal = hitNormal.sqrMagnitude > 0.001f ? hitNormal.normalized : Vector3.up;
        Vector3 safeBulletDir = hitDirection.sqrMagnitude > 0.001f ? hitDirection.normalized : -safeNormal;

        float impactScale = 1f;
        if (isHeadshot) impactScale *= 1.32f;
        if (isKill) impactScale *= 1.18f;
        if (weaponId == 2) impactScale *= 1.25f; // ShotGun_C heavier burst

        BurstRig rig = AcquireBurstRig();
        rig.root.transform.position = hitPoint;
        rig.root.transform.rotation = Quaternion.identity;
        rig.busyUntil = Time.unscaledTime + Mathf.Max(mistLifetime * 1.25f, 0.9f);

        // Layer 1 & Layer 2: WarFX wispy crimson mist inside sphere radius
        if (enableBloodMist)
        {
            ConfigureAndPlayMist(rig.mistNoise, safeBulletDir, impactScale, false);
            ConfigureAndPlayMist(rig.mistSoft, safeBulletDir, impactScale, true);
        }

        // Layer 3: Directional liquid blood droplets
        if (enableLiquidSpray)
        {
            Vector3 entrySprayDir = Vector3.Slerp(safeNormal, -safeBulletDir, 0.35f).normalized;
            ConfigureAndPlayLiquidSpray(rig.liquidSpray, hitPoint, entrySprayDir, safeBulletDir, impactScale, isHeadshot || isKill);
        }

        // Layer 4: Wall / Floor wet blood splatter decals behind target along bullet direction & downward
        if (enableWallDecals)
        {
            SpawnImpactDecals(hitPoint, safeBulletDir, impactScale, isHeadshot || isKill);
        }
    }

    /// <summary>
    /// Spawns a dramatic dismemberment / head-explosion gore blood burst + wide 6-ray wall & floor decals.
    /// </summary>
    public void SpawnGoreExplosion(Vector3 origin, Vector3 bulletDirection, bool isHeadExplosion)
    {
        if (!enableBloodVfx) return;
        InitializeIfNeeded();

        Vector3 safeDir = bulletDirection.sqrMagnitude > 0.001f ? bulletDirection.normalized : Vector3.forward;
        float impactScale = isHeadExplosion ? 2.1f : 1.75f;

        BurstRig rig = AcquireBurstRig();
        rig.root.transform.position = origin;
        rig.root.transform.rotation = Quaternion.identity;
        rig.busyUntil = Time.unscaledTime + Mathf.Max(mistLifetime * 1.4f, 1.0f);

        if (enableBloodMist)
        {
            ConfigureAndPlayMist(rig.mistNoise, safeDir, impactScale, false);
            ConfigureAndPlayMist(rig.mistSoft, safeDir, impactScale, true);
        }

        if (enableLiquidSpray)
        {
            Vector3 upFanDir = Vector3.Slerp(safeDir, Vector3.up, isHeadExplosion ? 0.45f : 0.25f).normalized;
            ConfigureAndPlayLiquidSpray(rig.liquidSpray, origin, -safeDir, upFanDir, impactScale, true);
        }

        if (enableWallDecals)
        {
            // 6 directional wall + floor splatters across a wide cone
            for (int i = 0; i < 6; i++)
            {
                Vector3 castDir;
                if (i < 4)
                {
                    castDir = (safeDir + Random.insideUnitSphere * 0.55f + Vector3.down * 0.12f).normalized;
                }
                else
                {
                    castDir = (Vector3.down * 0.88f + safeDir * 0.35f + Random.insideUnitSphere * 0.35f).normalized;
                }

                float range = i < 4 ? 5.6f : 3.8f;
                if (TryFindStaticSurfaceHit(origin + castDir * 0.12f, castDir, range, out RaycastHit hit))
                {
                    float baseSize = isHeadExplosion ? Random.Range(0.90f, 1.42f) : Random.Range(0.75f, 1.25f);
                    SpawnDecalQuad(hit.point, hit.normal, baseSize * decalSize, false);
                }
            }
        }
    }

    /// <summary>
    /// Spawns a rhythmic arterial blood jet from a severed stump and drops occasional floor smears.
    /// </summary>
    public void SpawnArterialPulse(Vector3 stumpPos, Vector3 sprayDir)
    {
        if (!enableBloodVfx) return;
        InitializeIfNeeded();

        Vector3 safeDir = sprayDir.sqrMagnitude > 0.001f ? sprayDir.normalized : Vector3.up;
        if (enableLiquidSpray)
        {
            BurstRig rig = AcquireBurstRig();
            rig.root.transform.position = stumpPos;
            rig.root.transform.rotation = Quaternion.identity;
            rig.busyUntil = Time.unscaledTime + 0.65f;
            ConfigureAndPlayLiquidSpray(rig.liquidSpray, stumpPos, safeDir, safeDir, 0.85f, false);
        }

        if (enableWallDecals && Random.value < 0.50f)
        {
            SpawnDripDecal(stumpPos, 0.85f);
        }
    }

    /// <summary>
    /// Places a wet glossy blood smear/drip decal onto the nearest floor/surface below worldPos.
    /// </summary>
    public void SpawnDripDecal(Vector3 worldPos, float scaleMultiplier = 1f)
    {
        if (!enableBloodVfx || !enableWallDecals) return;
        InitializeIfNeeded();

        Vector2 jitter = Random.insideUnitCircle * 0.32f;
        Vector3 startPos = worldPos + new Vector3(jitter.x, 0.25f, jitter.y);
        if (TryFindStaticSurfaceHit(startPos, Vector3.down, 2.6f, out RaycastHit floorHit))
        {
            float scale = Random.Range(0.38f, 0.72f) * decalSize * Mathf.Max(0.35f, scaleMultiplier);
            SpawnDecalQuad(floorHit.point, floorHit.normal, scale, false);
        }
    }

    /// <summary>
    /// Spawns a growing glossy wet blood pool on the floor under a dying/fallen enemy.
    /// </summary>
    public void SpawnCorpseBloodPool(Transform torsoTarget, Vector3 fallbackPos)
    {
        if (!enableBloodVfx || !enableCorpseBloodPool) return;
        InitializeIfNeeded();

        GameObject trackerGo = new GameObject("CorpseBloodPoolTracker");
        trackerGo.transform.SetParent(_decalRoot, false);
        trackerGo.transform.position = torsoTarget != null ? torsoTarget.position : fallbackPos;

        CorpseBloodPoolTracker tracker = trackerGo.AddComponent<CorpseBloodPoolTracker>();
        tracker.Begin(this, torsoTarget, fallbackPos);
    }

    public void ClearAllDecals()
    {
        for (int i = 0; i < _activeDecals.Count; i++)
        {
            if (_activeDecals[i] != null)
            {
                Destroy(_activeDecals[i]);
            }
        }
        _activeDecals.Clear();
    }

    private BurstRig AcquireBurstRig()
    {
        float now = Time.unscaledTime;
        for (int i = 0; i < _rigPool.Count; i++)
        {
            if (_rigPool[i].busyUntil <= now)
            {
                return _rigPool[i];
            }
        }

        if (_rigPool.Count < 28)
        {
            BurstRig added = CreateBurstRig(_rigPool.Count);
            _rigPool.Add(added);
            return added;
        }

        // Recycle oldest rig if cap reached
        BurstRig oldest = _rigPool[0];
        for (int i = 1; i < _rigPool.Count; i++)
        {
            if (_rigPool[i].busyUntil < oldest.busyUntil)
            {
                oldest = _rigPool[i];
            }
        }
        return oldest;
    }

    private BurstRig CreateBurstRig(int index)
    {
        GameObject root = new GameObject("BloodBurstRig_" + index);
        root.transform.SetParent(_poolRoot, false);

        BurstRig rig = new BurstRig
        {
            root = root,
            mistNoise = CreateChildParticleSystem(root.transform, "MistNoise", _mistNoiseMat, ParticleSystemRenderMode.Billboard),
            mistSoft = CreateChildParticleSystem(root.transform, "MistSoft", _mistSoftMat, ParticleSystemRenderMode.Billboard),
            liquidSpray = CreateChildParticleSystem(root.transform, "LiquidSpray", _dropletMat, ParticleSystemRenderMode.Stretch),
            busyUntil = 0f
        };

        return rig;
    }

    private ParticleSystem CreateChildParticleSystem(
        Transform parent,
        string psName,
        Material mat,
        ParticleSystemRenderMode renderMode)
    {
        GameObject child = new GameObject(psName);
        child.transform.SetParent(parent, false);
        ParticleSystem ps = child.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 64;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = mat;
        pr.renderMode = renderMode;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        pr.receiveShadows = false;
        if (renderMode == ParticleSystemRenderMode.Stretch)
        {
            pr.lengthScale = 2.4f;
            pr.velocityScale = 0.14f;
        }

        return ps;
    }

    private void ConfigureAndPlayMist(ParticleSystem ps, Vector3 bulletDir, float impactScale, bool softInnerLayer)
    {
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // Nudge sphere slightly along bullet exit so mist envelopes both sides of the wound
        ps.transform.localPosition = softInnerLayer ? bulletDir * (mistRadius * 0.15f) : bulletDir * (mistRadius * 0.28f);

        float lifeScale = softInnerLayer ? 0.82f : 1.0f;
        float sizeMul = (softInnerLayer ? 0.82f : 1.0f) * mistSize * Mathf.Lerp(1f, impactScale, 0.55f);
        float speedMul = (softInnerLayer ? 0.72f : 1.0f) * mistSpreadSpeed * Mathf.Lerp(1f, impactScale, 0.35f);
        int count = softInnerLayer
            ? Mathf.Max(2, Mathf.RoundToInt(mistCount * 0.55f))
            : Mathf.Max(1, Mathf.RoundToInt(mistCount * (impactScale > 1.15f ? 1.25f : 1f)));

        ParticleSystem.MainModule main = ps.main;
        main.duration = Mathf.Max(0.3f, mistLifetime * 1.2f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(mistLifetime * 0.70f * lifeScale, mistLifetime * 1.12f * lifeScale);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMul * 0.45f, speedMul * 1.15f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.28f * sizeMul, 0.58f * sizeMul);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.035f;
        main.startColor = softInnerLayer
            ? new ParticleSystem.MinMaxGradient(new Color(0.34f, 0.01f, 0.01f, 1f), new Color(0.52f, 0.02f, 0.02f, 1f))
            : new ParticleSystem.MinMaxGradient(new Color(0.46f, 0.015f, 0.015f, 1f), new Color(0.68f, 0.03f, 0.025f, 1f));

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = Mathf.Max(0.01f, softInnerLayer ? mistRadius * 0.72f : mistRadius);
        shape.radiusThickness = 1.0f;

        ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
        vel.enabled = true;
        AnimationCurve brakeCurve = new AnimationCurve(
            new Keyframe(0.0f, 1.0f),
            new Keyframe(0.25f, 0.24f),
            new Keyframe(0.65f, 0.07f),
            new Keyframe(1.0f, 0.02f)
        );
        vel.speedModifier = new ParticleSystem.MinMaxCurve(1f, brakeCurve);

        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        AnimationCurve expandCurve = new AnimationCurve(
            new Keyframe(0.0f, 0.52f),
            new Keyframe(0.35f, 1.08f),
            new Keyframe(1.0f, 1.48f)
        );
        sol.size = new ParticleSystem.MinMaxCurve(1f, expandCurve);

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        float peakAlpha = Mathf.Clamp01(mistAlpha * (softInnerLayer ? 0.65f : 1.0f));
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.75f, 0.04f, 0.035f), 0f),
                new GradientColorKey(new Color(0.44f, 0.016f, 0.016f), 0.45f),
                new GradientColorKey(new Color(0.22f, 0.008f, 0.008f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(peakAlpha, 0.09f),
                new GradientAlphaKey(peakAlpha * 0.62f, 0.50f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        col.color = new ParticleSystem.MinMaxGradient(grad);

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 1, 48)) });

        ps.Play(false);
    }

    private void ConfigureAndPlayLiquidSpray(
        ParticleSystem ps,
        Vector3 hitPoint,
        Vector3 entryDir,
        Vector3 bulletDir,
        float impactScale,
        bool heavyExit)
    {
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.transform.position = hitPoint;
        ps.transform.rotation = Quaternion.LookRotation(heavyExit ? bulletDir : entryDir);

        float scale = liquidSprayScale * Mathf.Lerp(1f, impactScale, 0.5f);
        int count = heavyExit ? Mathf.RoundToInt(22 * Mathf.Min(scale, 1.5f)) : Mathf.RoundToInt(14 * Mathf.Min(scale, 1.5f));

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.7f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.2f * scale, 8.2f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f * scale, 0.070f * scale);
        main.gravityModifier = 1.65f;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.50f, 0.015f, 0.015f, 0.96f),
            new Color(0.82f, 0.045f, 0.035f, 0.98f)
        );

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = heavyExit ? 34f : 44f;
        shape.radius = Mathf.Min(0.08f, mistRadius * 0.35f);

        ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
        vel.enabled = false;

        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1.0f),
            new Keyframe(1f, 0.25f)
        ));

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.85f, 0.05f, 0.04f), 0f),
                new GradientColorKey(new Color(0.35f, 0.01f, 0.01f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.92f, 0.65f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        col.color = new ParticleSystem.MinMaxGradient(grad);

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 4, 42)) });

        ps.Play(false);
    }

    private void SpawnImpactDecals(Vector3 hitPoint, Vector3 bulletDir, float impactScale, bool heavyHit)
    {
        // 1) Exit spray toward wall behind enemy
        Vector3 wallDir = (bulletDir + Random.insideUnitSphere * 0.22f).normalized;
        if (TryFindStaticSurfaceHit(hitPoint + bulletDir * 0.15f, wallDir, 4.5f, out RaycastHit wallHit))
        {
            float scale = Random.Range(0.55f, 0.95f) * decalSize * Mathf.Lerp(1f, impactScale, 0.45f);
            SpawnDecalQuad(wallHit.point, wallHit.normal, scale, false);
        }

        // 2) Secondary wall or floor droplet decal
        if (heavyHit || Random.value < 0.65f)
        {
            Vector3 floorDir = (bulletDir * 0.55f + Vector3.down * 0.85f + Random.insideUnitSphere * 0.25f).normalized;
            if (TryFindStaticSurfaceHit(hitPoint + Vector3.up * 0.08f, floorDir, 3.6f, out RaycastHit floorHit))
            {
                float scale = Random.Range(0.45f, 0.82f) * decalSize * Mathf.Lerp(1f, impactScale, 0.35f);
                SpawnDecalQuad(floorHit.point, floorHit.normal, scale, false);
            }
        }
    }

    internal GameObject SpawnDecalQuad(Vector3 point, Vector3 normal, float worldScale, bool usePoolMaterial)
    {
        if (_decalRoot == null) InitializeIfNeeded();

        int cap = Mathf.Max(5, maxDecals);
        while (_activeDecals.Count >= cap)
        {
            GameObject oldest = _activeDecals[0];
            _activeDecals.RemoveAt(0);
            if (oldest != null) Destroy(oldest);
        }

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = usePoolMaterial ? "BloodPoolDecal" : "BloodSplatterDecal";
        quad.transform.SetParent(_decalRoot, false);

        Collider col = quad.GetComponent<Collider>();
        if (col != null)
        {
            Destroy(col);
        }

        _decalStaggerIndex++;
        float normalOffset = 0.008f + (_decalStaggerIndex % 14) * 0.00065f;
        Vector3 safeNormal = normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up;
        Vector3 upHint = Mathf.Abs(Vector3.Dot(safeNormal, Vector3.up)) > 0.94f ? Vector3.forward : Vector3.up;

        // Unity Quad visible front face points along -Z; orient +Z toward -normal so front face faces outward
        Quaternion alignRot = Quaternion.LookRotation(-safeNormal, upHint);
        Quaternion spinRot = Quaternion.AngleAxis(Random.Range(0f, 360f), safeNormal);

        quad.transform.position = point + safeNormal * normalOffset;
        quad.transform.rotation = spinRot * alignRot;

        float aspect = usePoolMaterial ? Random.Range(0.90f, 1.12f) : Random.Range(0.78f, 1.25f);
        quad.transform.localScale = new Vector3(worldScale, worldScale * aspect, 1f);

        MeshRenderer mr = quad.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = true;
        mr.sharedMaterial = usePoolMaterial
            ? _poolMat
            : _splatterMats[Random.Range(0, _splatterMats.Length)];

        _activeDecals.Add(quad);
        return quad;
    }

    internal static bool TryFindStaticSurfaceHit(Vector3 origin, Vector3 dir, float maxDistance, out RaycastHit bestHit)
    {
        RaycastHit[] hits = Physics.RaycastAll(origin, dir, maxDistance, ~0, QueryTriggerInteraction.Ignore);
        float minDist = float.MaxValue;
        bool found = false;
        bestHit = default;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null || c.gameObject.layer == 2) continue;
            if (c is CharacterController) continue;
            if (c.GetComponentInParent<EnemyHealth>() != null) continue;
            if (c.GetComponentInParent<EnemyRagdollController>() != null) continue;
            if (c.GetComponentInParent<Player1>() != null) continue;

            if (hits[i].distance < minDist)
            {
                minDist = hits[i].distance;
                bestHit = hits[i];
                found = true;
            }
        }
        return found;
    }

    // -------------------------------------------------------------------------
    // Procedural Textures (Zero asset dependencies, crisp wet look)
    // -------------------------------------------------------------------------

    private static Texture2D GenerateFbmSmokeTexture(int size, int seed, bool wispy)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = wispy ? "Proc_BloodSmokeNoise" : "Proc_BloodSmokeSoft";
        tex.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size * size];
        float offX = (seed * 17.13f) % 100f;
        float offY = (seed * 31.71f) % 100f;

        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float radial = Mathf.Clamp01(1f - r);
                radial = radial * radial * (3f - 2f * radial);

                float n = Fbm(nx * 2.4f + offX, ny * 2.4f + offY, 4);
                float alpha = wispy
                    ? Mathf.Clamp01(radial * Mathf.Clamp01((n - 0.18f) * 1.65f))
                    : Mathf.Clamp01(radial * (0.55f + 0.55f * n));

                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        return tex;
    }

    private static Texture2D GenerateDropletTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "Proc_BloodDroplet";
        tex.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float dist = Mathf.Sqrt(nx * nx * 2.4f + ny * ny);
                float alpha = Mathf.Clamp01((1f - dist) * 2.2f);
                alpha = alpha * alpha;
                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        return tex;
    }

    private static Texture2D GenerateSplatterDecalTexture(int size, int seed, bool isPool)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = isPool ? "Proc_BloodPool" : "Proc_BloodSplatter_" + seed;
        tex.wrapMode = TextureWrapMode.Clamp;

        System.Random rng = new System.Random(seed);
        int blobCount = isPool ? 7 : 11;
        Vector3[] blobs = new Vector3[blobCount];
        for (int i = 0; i < blobCount; i++)
        {
            float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            float rad = isPool
                ? (i == 0 ? 0f : (float)rng.NextDouble() * 0.24f)
                : (i < 2 ? 0.05f : 0.14f + (float)rng.NextDouble() * 0.42f);
            float radius = isPool
                ? (i == 0 ? 0.62f : 0.26f + (float)rng.NextDouble() * 0.22f)
                : (i < 2 ? 0.34f : 0.04f + (float)rng.NextDouble() * 0.14f);
            blobs[i] = new Vector3(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad, radius);
        }

        Color32[] pixels = new Color32[size * size];
        float offX = (seed * 0.137f) % 50f;
        float offY = (seed * 0.293f) % 50f;

        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float edgeDist = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                if (edgeDist > 0.96f)
                {
                    pixels[y * size + x] = new Color32(120, 8, 8, 0);
                    continue;
                }

                float warp = (Fbm(nx * 4.2f + offX, ny * 4.2f + offY, 3) - 0.5f) * (isPool ? 0.14f : 0.22f);
                float maxField = 0f;

                for (int b = 0; b < blobCount; b++)
                {
                    float dx = nx - blobs[b].x;
                    float dy = ny - blobs[b].y;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) + warp * 0.45f;
                    float f = Mathf.Clamp01(1f - (d / Mathf.Max(0.03f, blobs[b].z)));
                    if (f > maxField) maxField = f;
                }

                float edgeFade = Mathf.Clamp01((0.96f - edgeDist) * 10f);
                float rawMask = Mathf.Clamp01((maxField - 0.12f) * 5.2f) * edgeFade;
                byte a = (byte)Mathf.RoundToInt(rawMask * 242f);

                // Slightly darker core than feathered rim for wet coagulated depth
                float darkFactor = Mathf.Lerp(0.95f, 0.52f, Mathf.Clamp01(maxField * 1.4f));
                byte rCol = (byte)Mathf.RoundToInt(175f * darkFactor);
                byte gCol = (byte)Mathf.RoundToInt(12f * darkFactor);
                byte bCol = (byte)Mathf.RoundToInt(12f * darkFactor);

                pixels[y * size + x] = new Color32(rCol, gCol, bCol, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        return tex;
    }

    private static float Fbm(float x, float y, int octaves)
    {
        float sum = 0f;
        float amp = 0.5f;
        float freq = 1f;
        float norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Mathf.PerlinNoise(x * freq, y * freq) * amp;
            norm += amp;
            amp *= 0.5f;
            freq *= 2.05f;
        }
        return norm > 0f ? sum / norm : 0f;
    }

    private class CorpseBloodPoolTracker : MonoBehaviour
    {
        private EnemyBloodVFXSystem _owner;
        private Transform _torso;
        private Rigidbody _torsoRb;
        private Vector3 _fallbackPos;
        private float _elapsed;
        private GameObject _poolQuad;
        private float _growTimer;
        private float _targetScale;
        private float _aspectZ;

        public void Begin(EnemyBloodVFXSystem owner, Transform torso, Vector3 fallbackPos)
        {
            _owner = owner;
            _torso = torso;
            _torsoRb = torso != null ? torso.GetComponent<Rigidbody>() : null;
            _fallbackPos = fallbackPos;
        }

        private void Update()
        {
            if (_owner == null)
            {
                Destroy(gameObject);
                return;
            }

            if (_poolQuad == null)
            {
                _elapsed += Time.deltaTime;
                bool settled = _elapsed >= 0.35f &&
                    (_torsoRb == null || _torsoRb.linearVelocity.sqrMagnitude < 0.30f);

                if (settled || _elapsed >= 1.25f)
                {
                    Vector3 samplePos = _torso != null ? _torso.position : _fallbackPos;
                    if (TryFindStaticSurfaceHit(samplePos + Vector3.up * 0.35f, Vector3.down, 2.8f, out RaycastHit floorHit))
                    {
                        _poolQuad = _owner.SpawnDecalQuad(floorHit.point, floorHit.normal, 0.16f, true);
                        _targetScale = Mathf.Clamp(_owner.decalSize * 1.45f, 0.55f, 2.6f);
                        _aspectZ = Random.Range(0.88f, 1.06f);
                        _growTimer = 0f;
                    }
                    else
                    {
                        Destroy(gameObject);
                    }
                }
            }
            else
            {
                _growTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_growTimer / 2.2f);
                // Ease out quadratic growth
                float eased = 1f - (1f - t) * (1f - t);
                float cur = Mathf.Lerp(0.16f, _targetScale, eased);
                _poolQuad.transform.localScale = new Vector3(cur, cur * _aspectZ, 1f);

                if (t >= 1f)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
