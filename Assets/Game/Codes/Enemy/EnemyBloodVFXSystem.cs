using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Call of Duty tarzı ağır kan VFX yöneticisi (RVFX 1_URP entegreli, URP Forward uyumlu).
/// - Katman 1: WarFX koyu CoD kan buharı / sisi (kapatılabilir)
/// - Katman 2: Silah & duruma göre RVFX 1_URP kan fışkırmaları + et parçaları (WithGut / Gut)
/// - Katman 3: Kalıcı RVFX URP Decal Projector zemin/duvar lekeleri, düşen ceset gölcüğü,
///   yerde sürünme (Agony Crawl) kan izi ve tekme duvar çarpma (Wall-Splat) kanı
/// - Katman 4: Saf C# kanlı bot/ayak izleri (oyuncu ve düşmanlar, AI olmadan)
/// </summary>
public class EnemyBloodVFXSystem : MonoBehaviour
{
    private const string ConfigResourcesPath = "Enemies/SwatBloodVfxConfig";
    private const string WarFxSmokeNoisePath = "Assets/JMO Assets/WarFX/Desktop/Textures/Smoke/WFX_T_SmokeNoise.tga";
    private const string WarFxSmokeLoopPath = "Assets/JMO Assets/WarFX/Desktop/Textures/Smoke/WFX_T_SmokeLoopAlpha.tga";

    private static readonly string[] EditorSplashPaths =
    {
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_01_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_02_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_03_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_04_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_05_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_01_WithGut_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_01_Continuous_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_02_Continuous_URP.prefab"
    };

    private static readonly string[] EditorDecalProjPaths =
    {
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal_Projector/BloodDecal_01_Static_Projected_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal_Projector/BloodDecal_02_Static_Projected_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal_Projector/BloodDecal_03_Static_Projected_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal_Projector/BloodDecal_04_Static_Projected_URP.prefab"
    };

    private static readonly string[] EditorStaticDecalPaths =
    {
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal/BloodDecal_01_Static_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal/BloodDecal_02_Static_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal/BloodDecal_03_Static_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal/BloodDecal_04_Static_URP.prefab"
    };

    public static readonly string[] SplashStyleNames =
    {
        "Rastgele (Karışık)",
        "Splash 01 (Keskin)",
        "Splash 02 (Geniş)",
        "Splash 03 (Yoğun Jet)",
        "Splash 04 (Ağır Sıvı)",
        "Splash 05 (Büyük)",
        "Splash 01 + Et (WithGut)",
        "Sürekli 01 (Continuous)",
        "Sürekli 02 (Continuous)"
    };

    public static readonly string[] DecalStyleNames =
    {
        "Rastgele (01-04)",
        "Leke 01 (Sıçrama)",
        "Leke 02 (Dağınık)",
        "Leke 03 (Yuvarlak Göl)",
        "Leke 04 (Parçalı)"
    };

    private static EnemyBloodVFXSystem _instance;
    public static EnemyBloodVFXSystem Instance => _instance;

    [Header("Genel & CoD Kan Tonu")]
    public bool enableBloodVfx = true;
    [Range(0f, 1f)] public float bloodDarkness = 0.58f;
    [Range(0f, 1f)] public float bloodSmoothness = 0.90f;
    [Range(0.25f, 2.5f)] public float globalBloodIntensity = 1.45f;

    [Header("Katman 1: Kan Dumanı / Buharı (CoD Mist)")]
    public bool enableBloodMist = true;
    [Range(0.02f, 1.5f)] public float mistRadius = 0.28f;
    [Range(1, 30)] public int mistCount = 11;
    [Range(0.2f, 2.5f)] public float mistSize = 1.00f;
    [Range(0.15f, 2.0f)] public float mistLifetime = 0.70f;
    [Range(0.05f, 1.0f)] public float mistAlpha = 0.86f;
    [Range(0.1f, 5.0f)] public float mistSpreadSpeed = 1.6f;
    [Range(0f, 1f)] public float mistColorLightness = 0.45f;

    [Header("Katman 2: RVFX Silah & Durum Fışkırmaları")]
    public bool enableLiquidSpray = true;
    [Range(0.2f, 2.5f)] public float liquidSprayScale = 1.20f;
    public int pistolSplashStyle = 1;
    [Range(0.3f, 2.5f)] public float pistolSplashScale = 1.00f;
    public int rifleSplashStyle = 3;
    [Range(0.3f, 2.5f)] public float rifleSplashScale = 1.22f;
    public int shotgunSplashStyle = 6;
    [Range(0.3f, 3.0f)] public float shotgunSplashScale = 1.65f;
    public int headshotKillSplashStyle = 6;
    [Range(0.3f, 3.0f)] public float headshotKillSplashScale = 1.55f;
    public bool enableRvfxGutChunks = true;

    [Header("Katman 3: RVFX Zemin/Duvar Lekeleri, Gölcük, Sürünme & Wall-Splat")]
    public bool enableWallDecals = true;
    public int impactDecalStyle = 0;
    [Range(0.2f, 2.5f)] public float decalSize = 1.12f;
    [Range(1, 8)] public int impactWallSplatterCount = 4;
    [Range(0f, 1.5f)] public float wallSprayMistStrength = 1.05f;
    [Range(1, 8)] public int impactFloorSplatterCount = 4;
    [Range(20, 450)] public int maxDecals = 140;
    [Range(8f, 60f)] public float decalDrawDistance = 26f;
    public bool enableCorpseBloodPool = true;
    public int corpsePoolStyle = 3;
    [Range(0.4f, 3.0f)] public float corpsePoolSize = 1.70f;
    public bool enableCrawlBloodTrail = true;
    [Range(0.3f, 2.5f)] public float crawlBloodIntensity = 1.50f;
    public bool enableWallSplatBlood = true;
    [Range(0.5f, 3.0f)] public float wallSplatScale = 1.90f;
    public bool enableBodyWounds = true;
    [Range(0.4f, 2.2f)] public float bodyWoundSize = 1.0f;
    [Range(4, 32)] public int maxWoundsPerEnemy = 16;

    [Header("Katman 4: Kanlı Ayak İzleri")]
    public bool enablePlayerBloodyFootprints = true;
    public bool enableEnemyBloodyFootprints = true;
    [Range(2, 16)] public int bloodyFootprintSteps = 8;
    [Range(0.15f, 0.65f)] public float footprintSize = 0.32f;

    private class BurstRig
    {
        public GameObject root;
        public ParticleSystem mistNoise;
        public ParticleSystem mistSoft;
        public ParticleSystem liquidSpray;
        public float busyUntil;
    }

    private class DecalEntry
    {
        public GameObject go;
        public int puddleId;
        public GameObject poolKey;
        public bool isCsSprayQuad;
    }

    private struct WoundEntry
    {
        public GameObject go;
        public GameObject prefabKey;
    }

    private struct GrowingBloodPool
    {
        public Transform torso;
        public Rigidbody torsoRb;
        public Vector3 fallbackPos;
        public float elapsed;
        public GameObject poolObj;
        public DecalProjector poolProjector;
        public int puddleId;
        public float growTimer;
        public float targetSize;
        public float aspectZ;
    }

    private struct ActivePooledVfx
    {
        public GameObject prefab;
        public GameObject instance;
        public float returnTime;
    }

    private class BloodPuddleZone
    {
        public int id;
        public Vector3 position;
        public float radiusSq;
    }

    private class EnemyFootprintState
    {
        public int remainingSteps;
        public bool nextLeftFoot;
    }

    private static readonly RaycastHit[] s_StaticHitBuffer = new RaycastHit[24];
    private static readonly int[] s_PreferredBodyWoundIndices = { 0, 1, 3 };

    private static AnimationCurve s_MistBrakeCurve;
    private static AnimationCurve s_MistExpandCurve;
    private static AnimationCurve s_SpraySizeCurve;

    private readonly Gradient _mistGradient = new Gradient();
    private readonly GradientColorKey[] _mistColorKeys =
    {
        new GradientColorKey(Color.white, 0f),
        new GradientColorKey(new Color(0.84f, 0.80f, 0.80f, 1f), 0.55f),
        new GradientColorKey(new Color(0.68f, 0.62f, 0.62f, 1f), 1f)
    };
    private readonly GradientAlphaKey[] _mistAlphaKeys = new GradientAlphaKey[4];

    private readonly Gradient _sprayGradient = new Gradient();
    private readonly GradientColorKey[] _sprayColorKeys = new GradientColorKey[2];
    private readonly GradientAlphaKey[] _sprayAlphaKeys =
    {
        new GradientAlphaKey(0.95f, 0f),
        new GradientAlphaKey(0.92f, 0.65f),
        new GradientAlphaKey(0f, 1f)
    };
    private readonly ParticleSystem.Burst[] _singleBurstBuffer = new ParticleSystem.Burst[1];

    private readonly List<BurstRig> _rigPool = new List<BurstRig>(16);
    private readonly List<DecalEntry> _activeDecals = new List<DecalEntry>(128);
    private readonly List<BloodPuddleZone> _puddleZones = new List<BloodPuddleZone>(128);
    private readonly List<GrowingBloodPool> _growingPools = new List<GrowingBloodPool>(16);
    private readonly List<GameObject> _activeFootprints = new List<GameObject>(84);
    private readonly Queue<GameObject> _footprintPool = new Queue<GameObject>(32);
    private readonly List<GameObject> _activeRvfxSplashes = new List<GameObject>(32);
    private readonly Dictionary<GameObject, Queue<GameObject>> _vfxPool = new Dictionary<GameObject, Queue<GameObject>>(16);
    private readonly Dictionary<GameObject, ParticleSystem[]> _cachedVfxSystems = new Dictionary<GameObject, ParticleSystem[]>(64);
    private readonly List<ActivePooledVfx> _activePooledVfx = new List<ActivePooledVfx>(48);
    private readonly Dictionary<GameObject, Queue<GameObject>> _decalPool = new Dictionary<GameObject, Queue<GameObject>>(8);
    private readonly Dictionary<GameObject, DecalProjector> _cachedDecalProjectors = new Dictionary<GameObject, DecalProjector>(128);
    private readonly Dictionary<GameObject, Queue<GameObject>> _bodyWoundPool = new Dictionary<GameObject, Queue<GameObject>>(8);
    private readonly Queue<GameObject> _csSprayQuadPool = new Queue<GameObject>(32);
    private readonly Dictionary<GameObject, MeshRenderer> _cachedQuadRenderers = new Dictionary<GameObject, MeshRenderer>(128);
    private readonly Dictionary<Material, Material> _tintedMaterialCache = new Dictionary<Material, Material>(32);
    private readonly Dictionary<int, EnemyFootprintState> _enemyFootprintStates = new Dictionary<int, EnemyFootprintState>(32);
    private readonly Dictionary<int, List<WoundEntry>> _enemyWounds = new Dictionary<int, List<WoundEntry>>(32);
    private readonly List<Texture2D> _ownedTextures = new List<Texture2D>(10);
    private readonly List<Material> _ownedMaterials = new List<Material>(36);
    private GameObject _fallbackWoundPoolKey;

    private Transform _poolRoot;
    private Transform _decalRoot;
    private Transform _footprintRoot;
    private int _decalStaggerIndex;
    private int _nextPuddleId = 1;
    private bool _initialized;

    // Ayak izi durumu
    private int _playerBloodySteps;
    private bool _playerNextLeftFoot;

    // RVFX 1_URP prefab referansları
    private GameObject[] _rvfxSplashPrefabs;
    private GameObject[] _rvfxDecalProjectorPrefabs;
    private GameObject[] _rvfxStaticDecalPrefabs;
    private GameObject _rvfxGutDirectionalPrefab;
    private GameObject _rvfxGutSphericalPrefab;

    // Fallback & sis & bot izi materyalleri
    private Texture2D _mistNoiseTex;
    private Texture2D _mistSoftTex;
    private Texture2D _dropletTex;
    private Texture2D[] _splatterTextures;
    private Texture2D[] _csSprayTextures;
    private Texture2D _poolTexture;
    private Texture2D _bootLeftTex;
    private Texture2D _bootRightTex;

    private Material _mistNoiseMat;
    private Material _mistSoftMat;
    private Material _dropletMat;
    private Material[] _splatterMats;
    private Material[] _csSprayMats;
    private Material _poolMat;
    private Material _bootLeftMat;
    private Material _bootRightMat;
    private MaterialPropertyBlock _footprintPropBlock;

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

        ClearAllDecals();
        DestroyAllPooledObjects();

        for (int i = 0; i < _ownedMaterials.Count; i++)
        {
            if (_ownedMaterials[i] != null) Destroy(_ownedMaterials[i]);
        }
        _ownedMaterials.Clear();
        _tintedMaterialCache.Clear();

        for (int i = 0; i < _ownedTextures.Count; i++)
        {
            if (_ownedTextures[i] != null) Destroy(_ownedTextures[i]);
        }
        _ownedTextures.Clear();
    }

    private void Update()
    {
        if (_activePooledVfx.Count > 0)
        {
            float now = Time.time;
            for (int i = _activePooledVfx.Count - 1; i >= 0; i--)
            {
                ActivePooledVfx item = _activePooledVfx[i];
                if (item.instance == null)
                {
                    _activePooledVfx.RemoveAt(i);
                    continue;
                }
                if (now >= item.returnTime)
                {
                    _activePooledVfx.RemoveAt(i);
                    _activeRvfxSplashes.Remove(item.instance);
                    ReturnPooledVfx(item.prefab, item.instance);
                }
            }
        }

        if (_growingPools.Count > 0)
        {
            float dt = Time.deltaTime;
            for (int i = _growingPools.Count - 1; i >= 0; i--)
            {
                GrowingBloodPool pool = _growingPools[i];
                if (pool.poolObj == null)
                {
                    pool.elapsed += dt;
                    bool settled = pool.elapsed >= 0.30f &&
                        (pool.torsoRb == null || pool.torsoRb.linearVelocity.sqrMagnitude < 0.35f);

                    if (settled || pool.elapsed >= 1.15f)
                    {
                        Vector3 samplePos = pool.torso != null ? pool.torso.position : pool.fallbackPos;
                        if (TryFindStaticSurfaceHit(samplePos + Vector3.up * 0.40f, Vector3.down, 2.8f, out RaycastHit floorHit))
                        {
                            pool.poolObj = SpawnPersistentBloodDecal(floorHit.point, floorHit.normal, 0.25f, corpsePoolStyle, isPool: true);
                            pool.poolProjector = pool.poolObj != null ? GetCachedDecalProjector(pool.poolObj) : null;
                            pool.puddleId = GetPuddleIdForDecal(pool.poolObj);
                            pool.targetSize = Mathf.Clamp(corpsePoolSize * decalSize * globalBloodIntensity * 1.45f, 0.70f, 3.8f);
                            pool.aspectZ = Random.Range(0.92f, 1.08f);
                            pool.growTimer = 0f;
                            _growingPools[i] = pool;
                        }
                        else
                        {
                            _growingPools.RemoveAt(i);
                        }
                    }
                    else
                    {
                        _growingPools[i] = pool;
                    }
                }
                else
                {
                    pool.growTimer += dt;
                    float t = Mathf.Clamp01(pool.growTimer / 2.6f);
                    float eased = 1f - (1f - t) * (1f - t);
                    float cur = Mathf.Lerp(0.25f, pool.targetSize, eased);

                    if (pool.poolProjector != null)
                    {
                        pool.poolProjector.size = new Vector3(cur, cur * pool.aspectZ, 0.85f);
                    }
                    else
                    {
                        pool.poolObj.transform.localScale = new Vector3(cur, cur * pool.aspectZ, 1f);
                    }

                    if (pool.puddleId > 0)
                    {
                        UpdatePuddleZoneRadiusById(pool.puddleId, cur);
                    }

                    if (t >= 1f)
                    {
                        _growingPools.RemoveAt(i);
                    }
                    else
                    {
                        _growingPools[i] = pool;
                    }
                }
            }
        }
    }

    private DecalProjector GetCachedDecalProjector(GameObject go)
    {
        if (go == null) return null;
        if (_cachedDecalProjectors.TryGetValue(go, out DecalProjector cached) && cached != null)
        {
            return cached;
        }
        DecalProjector proj = go.GetComponentInChildren<DecalProjector>(true);
        _cachedDecalProjectors[go] = proj;
        return proj;
    }

    private MeshRenderer GetCachedQuadRenderer(GameObject go)
    {
        if (go == null) return null;
        if (_cachedQuadRenderers.TryGetValue(go, out MeshRenderer cached) && cached != null)
        {
            return cached;
        }
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        _cachedQuadRenderers[go] = mr;
        return mr;
    }

    private ParticleSystem[] GetCachedVfxSystems(GameObject go)
    {
        if (go == null) return null;
        if (_cachedVfxSystems.TryGetValue(go, out ParticleSystem[] cached) && cached != null)
        {
            return cached;
        }
        ParticleSystem[] pss = go.GetComponentsInChildren<ParticleSystem>(true);
        _cachedVfxSystems[go] = pss;
        return pss;
    }

    public void OnEnemyDestroyed(int enemyInstanceId)
    {
        _enemyFootprintStates.Remove(enemyInstanceId);
        if (_enemyWounds.TryGetValue(enemyInstanceId, out List<WoundEntry> wounds))
        {
            if (wounds != null)
            {
                // Do NOT reparent/pool inside parent's OnDestroy — just drop dictionary references
                // so Unity destroys child wounds cleanly with their parent enemy.
                for (int i = 0; i < wounds.Count; i++)
                {
                    GameObject wGo = wounds[i].go;
                    if (wGo != null)
                    {
                        _cachedDecalProjectors.Remove(wGo);
                        _cachedQuadRenderers.Remove(wGo);
                    }
                }
                wounds.Clear();
            }
            _enemyWounds.Remove(enemyInstanceId);
        }
    }

    private void ReturnBodyWoundToPool(WoundEntry entry)
    {
        if (entry.go == null) return;
        GameObject key = entry.prefabKey != null ? entry.prefabKey : _fallbackWoundPoolKey;
        if (key == null)
        {
            Destroy(entry.go);
            return;
        }

        if (!_bodyWoundPool.TryGetValue(key, out Queue<GameObject> q))
        {
            q = new Queue<GameObject>(16);
            _bodyWoundPool[key] = q;
        }
        if (q.Count >= 48)
        {
            _cachedDecalProjectors.Remove(entry.go);
            _cachedQuadRenderers.Remove(entry.go);
            Destroy(entry.go);
            return;
        }
        entry.go.SetActive(false);
        if (_decalRoot != null)
        {
            entry.go.transform.SetParent(_decalRoot, false);
        }
        q.Enqueue(entry.go);
    }

    private GameObject AcquirePooledVfx(GameObject prefab, Vector3 worldPos, Quaternion rot, out bool isNew)
    {
        if (prefab != null && _vfxPool.TryGetValue(prefab, out Queue<GameObject> q))
        {
            while (q.Count > 0)
            {
                GameObject cand = q.Dequeue();
                if (cand == null) continue;
                cand.transform.SetParent(_poolRoot, false);
                cand.transform.SetPositionAndRotation(worldPos, rot);
                cand.SetActive(true);
                isNew = false;
                return cand;
            }
        }

        GameObject inst = Instantiate(prefab, worldPos, rot, _poolRoot);
        SetLayerRecursive(inst.transform, 2);
        isNew = true;
        return inst;
    }

    private void ReturnPooledVfx(GameObject prefab, GameObject inst)
    {
        if (inst == null) return;
        if (prefab == null)
        {
            Destroy(inst);
            return;
        }

        if (!_vfxPool.TryGetValue(prefab, out Queue<GameObject> q))
        {
            q = new Queue<GameObject>(16);
            _vfxPool[prefab] = q;
        }

        if (q.Count >= 16)
        {
            Destroy(inst);
            return;
        }

        inst.SetActive(false);
        q.Enqueue(inst);
    }

    private void ReturnDecalToPool(DecalEntry entry)
    {
        if (entry == null || entry.go == null) return;

        if (entry.isCsSprayQuad)
        {
            if (_csSprayQuadPool.Count >= 32)
            {
                Destroy(entry.go);
                return;
            }
            entry.go.SetActive(false);
            _csSprayQuadPool.Enqueue(entry.go);
            return;
        }

        if (entry.poolKey != null)
        {
            if (!_decalPool.TryGetValue(entry.poolKey, out Queue<GameObject> q))
            {
                q = new Queue<GameObject>(16);
                _decalPool[entry.poolKey] = q;
            }
            if (q.Count >= 24)
            {
                Destroy(entry.go);
                return;
            }
            entry.go.SetActive(false);
            q.Enqueue(entry.go);
            return;
        }

        Destroy(entry.go);
    }

    private void DestroyAllPooledObjects()
    {
        foreach (KeyValuePair<GameObject, Queue<GameObject>> kvp in _vfxPool)
        {
            Queue<GameObject> q = kvp.Value;
            while (q != null && q.Count > 0)
            {
                GameObject go = q.Dequeue();
                if (go != null) Destroy(go);
            }
        }
        _vfxPool.Clear();

        foreach (KeyValuePair<GameObject, Queue<GameObject>> kvp in _decalPool)
        {
            Queue<GameObject> q = kvp.Value;
            while (q != null && q.Count > 0)
            {
                GameObject go = q.Dequeue();
                if (go != null) Destroy(go);
            }
        }
        _decalPool.Clear();

        while (_csSprayQuadPool.Count > 0)
        {
            GameObject go = _csSprayQuadPool.Dequeue();
            if (go != null) Destroy(go);
        }

        while (_footprintPool.Count > 0)
        {
            GameObject go = _footprintPool.Dequeue();
            if (go != null) Destroy(go);
        }

        foreach (KeyValuePair<GameObject, Queue<GameObject>> kvp in _bodyWoundPool)
        {
            Queue<GameObject> q = kvp.Value;
            while (q != null && q.Count > 0)
            {
                GameObject go = q.Dequeue();
                if (go != null) Destroy(go);
            }
        }
        _bodyWoundPool.Clear();
        _cachedVfxSystems.Clear();
        _cachedDecalProjectors.Clear();
        _cachedQuadRenderers.Clear();
        _growingPools.Clear();
        if (_fallbackWoundPoolKey != null)
        {
            Destroy(_fallbackWoundPoolKey);
            _fallbackWoundPoolKey = null;
        }
    }

    public void InitializeIfNeeded()
    {
        if (_initialized) return;
        _initialized = true;

        _footprintPropBlock = new MaterialPropertyBlock();
        _fallbackWoundPoolKey = new GameObject("_FallbackWoundPoolKey");
        _fallbackWoundPoolKey.hideFlags = HideFlags.HideAndDontSave;
        _fallbackWoundPoolKey.SetActive(false);

        GameObject poolGo = new GameObject("BloodBurstPool");
        poolGo.transform.SetParent(transform, false);
        _poolRoot = poolGo.transform;

        GameObject decalGo = new GameObject("BloodDecals");
        decalGo.transform.SetParent(transform, false);
        _decalRoot = decalGo.transform;

        GameObject fpGo = new GameObject("BloodFootprints");
        fpGo.transform.SetParent(transform, false);
        _footprintRoot = fpGo.transform;

        LoadRvfxAndSmokeAssets();
        BuildMaterials();

        for (int i = 0; i < 8; i++)
        {
            _rigPool.Add(CreateBurstRig(i));
        }
    }

    private void LoadRvfxAndSmokeAssets()
    {
        SwatBloodVfxConfig cfg = Resources.Load<SwatBloodVfxConfig>(ConfigResourcesPath);
        if (cfg != null)
        {
            _mistNoiseTex = cfg.smokeNoiseTexture;
            _mistSoftTex = cfg.smokeSoftTexture;
            _rvfxSplashPrefabs = CloneGameObjectArray(cfg.rvfxSplashPrefabs, EditorSplashPaths.Length);
            _rvfxDecalProjectorPrefabs = CloneGameObjectArray(cfg.rvfxDecalProjectorPrefabs, EditorDecalProjPaths.Length);
            _rvfxStaticDecalPrefabs = CloneGameObjectArray(cfg.rvfxStaticDecalPrefabs, EditorStaticDecalPaths.Length);
            _rvfxGutDirectionalPrefab = cfg.rvfxGutDirectionalPrefab;
            _rvfxGutSphericalPrefab = cfg.rvfxGutSphericalPrefab;
        }
        else
        {
            _rvfxSplashPrefabs = new GameObject[EditorSplashPaths.Length];
            _rvfxDecalProjectorPrefabs = new GameObject[EditorDecalProjPaths.Length];
            _rvfxStaticDecalPrefabs = new GameObject[EditorStaticDecalPaths.Length];
        }

#if UNITY_EDITOR
        if (_mistNoiseTex == null) _mistNoiseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(WarFxSmokeNoisePath);
        if (_mistSoftTex == null) _mistSoftTex = AssetDatabase.LoadAssetAtPath<Texture2D>(WarFxSmokeLoopPath);
        FillMissingFromEditorPaths(_rvfxSplashPrefabs, EditorSplashPaths);
        FillMissingFromEditorPaths(_rvfxDecalProjectorPrefabs, EditorDecalProjPaths);
        FillMissingFromEditorPaths(_rvfxStaticDecalPrefabs, EditorStaticDecalPaths);
        if (_rvfxGutDirectionalPrefab == null)
        {
            _rvfxGutDirectionalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RVFX/BloodEffectsPack/1_URP/Gut/Effect_Gut_Directional.prefab");
        }
        if (_rvfxGutSphericalPrefab == null)
        {
            _rvfxGutSphericalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RVFX/BloodEffectsPack/1_URP/Gut/Effect_Gut_SphericalSpread.prefab");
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

        _csSprayTextures = new Texture2D[3];
        for (int i = 0; i < _csSprayTextures.Length; i++)
        {
            _csSprayTextures[i] = GenerateCsSprayMistTexture(256, 301 + i * 71);
            _ownedTextures.Add(_csSprayTextures[i]);
        }

        _bootLeftTex = GenerateBootSoleTexture(128, isLeftFoot: true);
        _bootRightTex = GenerateBootSoleTexture(128, isLeftFoot: false);
        _ownedTextures.Add(_bootLeftTex);
        _ownedTextures.Add(_bootRightTex);

        // Fallback decal/droplet textures are generated lazily only when RVFX prefabs are missing
        bool needsFallbackDecals = _rvfxDecalProjectorPrefabs == null || _rvfxDecalProjectorPrefabs.Length == 0 || _rvfxDecalProjectorPrefabs[0] == null;
        if (needsFallbackDecals)
        {
            EnsureFallbackSplatterAssets();
        }
        bool needsFallbackSplash = _rvfxSplashPrefabs == null || _rvfxSplashPrefabs.Length == 0 || _rvfxSplashPrefabs[0] == null;
        if (needsFallbackSplash)
        {
            EnsureDropletAsset();
        }
    }

    private void EnsureDropletAsset()
    {
        if (_dropletTex == null)
        {
            _dropletTex = GenerateDropletTexture(128);
            _ownedTextures.Add(_dropletTex);
        }
        if (_dropletMat == null)
        {
            _dropletMat = CreateParticleTransparentMaterial(_dropletTex, "Mat_BloodDroplet");
        }
    }

    private void EnsureFallbackSplatterAssets()
    {
        if (_splatterTextures == null)
        {
            _splatterTextures = new Texture2D[4];
            for (int i = 0; i < _splatterTextures.Length; i++)
            {
                _splatterTextures[i] = GenerateSplatterDecalTexture(256, 1301 + i * 313, false);
                _ownedTextures.Add(_splatterTextures[i]);
            }
        }
        if (_poolTexture == null)
        {
            _poolTexture = GenerateSplatterDecalTexture(256, 7717, true);
            _ownedTextures.Add(_poolTexture);
        }
        if (_splatterMats == null)
        {
            _splatterMats = new Material[_splatterTextures.Length];
            for (int i = 0; i < _splatterTextures.Length; i++)
            {
                _splatterMats[i] = CreateWetDecalMaterial(_splatterTextures[i], "Mat_BloodDecal_" + i, 0.94f);
            }
        }
        if (_poolMat == null)
        {
            _poolMat = CreateWetDecalMaterial(_poolTexture, "Mat_BloodCorpsePool", 0.96f);
        }
    }

    private static GameObject[] CloneGameObjectArray(GameObject[] src, int targetLen)
    {
        GameObject[] result = new GameObject[targetLen];
        if (src == null) return result;
        int copyCount = Mathf.Min(src.Length, targetLen);
        for (int i = 0; i < copyCount; i++)
        {
            result[i] = src[i];
        }
        return result;
    }

#if UNITY_EDITOR
    private static void FillMissingFromEditorPaths(GameObject[] arr, string[] paths)
    {
        if (arr == null || paths == null) return;
        int len = Mathf.Min(arr.Length, paths.Length);
        for (int i = 0; i < len; i++)
        {
            if (arr[i] == null)
            {
                arr[i] = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
            }
        }
    }
#endif

    private void BuildMaterials()
    {
        _mistNoiseMat = CreateParticleTransparentMaterial(_mistNoiseTex, "Mat_BloodMistNoise");
        _mistSoftMat = CreateParticleTransparentMaterial(_mistSoftTex, "Mat_BloodMistSoft");

        _csSprayMats = new Material[_csSprayTextures.Length];
        for (int i = 0; i < _csSprayTextures.Length; i++)
        {
            _csSprayMats[i] = CreateWetDecalMaterial(_csSprayTextures[i], "Mat_CsBloodSpray_" + i, 0.88f);
            if (_csSprayMats[i] != null && _csSprayMats[i].HasProperty("_Smoothness"))
            {
                _csSprayMats[i].SetFloat("_Smoothness", Mathf.Clamp01(bloodSmoothness * 0.62f));
            }
        }

        _bootLeftMat = CreateWetDecalMaterial(_bootLeftTex, "Mat_BloodBootLeft", 0.90f);
        _bootRightMat = CreateWetDecalMaterial(_bootRightTex, "Mat_BloodBootRight", 0.90f);
    }

    // =========================================================================
    // CoD KAN TONU (CANLI RENK & ISLAKLIK GÜNCELLEMESİ)
    // =========================================================================

    public Color GetActiveBloodColor()
    {
        Color brightCrimson = new Color(0.92f, 0.12f, 0.11f, 1f);
        Color codHeavy = new Color(0.36f, 0.015f, 0.015f, 1f);
        Color deepArterial = new Color(0.14f, 0.005f, 0.007f, 1f);

        float d = Mathf.Clamp01(bloodDarkness);
        if (d <= 0.6f)
        {
            return Color.Lerp(brightCrimson, codHeavy, d / 0.6f);
        }
        return Color.Lerp(codHeavy, deepArterial, (d - 0.6f) / 0.4f);
    }

    public void RefreshBloodToneMaterials()
    {
        foreach (KeyValuePair<Material, Material> kvp in _tintedMaterialCache)
        {
            if (kvp.Value != null)
            {
                ApplyBloodToneToMaterial(kvp.Value, isCameraUi: false);
            }
        }

        Color wetCol = GetActiveBloodColor();
        UpdateFallbackWetMaterial(_poolMat, wetCol, 0.96f);
        UpdateFallbackWetMaterial(_bootLeftMat, wetCol, 0.90f);
        UpdateFallbackWetMaterial(_bootRightMat, wetCol, 0.90f);

        if (_splatterMats != null)
        {
            for (int i = 0; i < _splatterMats.Length; i++)
            {
                UpdateFallbackWetMaterial(_splatterMats[i], wetCol, 0.94f);
            }
        }

        if (_csSprayMats != null)
        {
            for (int i = 0; i < _csSprayMats.Length; i++)
            {
                UpdateFallbackWetMaterial(_csSprayMats[i], wetCol, 0.88f);
                if (_csSprayMats[i] != null && _csSprayMats[i].HasProperty("_Smoothness"))
                {
                    _csSprayMats[i].SetFloat("_Smoothness", Mathf.Clamp01(bloodSmoothness * 0.62f));
                }
            }
        }
    }

    private void UpdateFallbackWetMaterial(Material mat, Color col, float alpha)
    {
        if (mat == null) return;
        col.a = alpha;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", Mathf.Clamp01(bloodSmoothness));
    }

    private Material GetTintedSharedMaterial(Material sourceMat)
    {
        if (sourceMat == null) return null;
        if (_tintedMaterialCache.TryGetValue(sourceMat, out Material cached) && cached != null)
        {
            return cached;
        }

        Material clone = new Material(sourceMat);
        clone.name = sourceMat.name + "_CoDTint";
        clone.hideFlags = HideFlags.DontSave;
        ApplyBloodToneToMaterial(clone, isCameraUi: false);

        _tintedMaterialCache[sourceMat] = clone;
        _ownedMaterials.Add(clone);
        return clone;
    }

    private void ApplyBloodToneToMaterial(Material mat, bool isCameraUi)
    {
        if (mat == null) return;

        float d = Mathf.Clamp01(bloodDarkness);
        float smooth = Mathf.Clamp01(bloodSmoothness);

        // RVFX ShaderGraph materyalleri çarpım rengini _BaseColor + _ColorIntensity üzerinden alır
        Color rvfxTint = Color.Lerp(new Color(1.0f, 0.92f, 0.92f, 1f), new Color(0.28f, 0.08f, 0.08f, 1f), d);
        if (isCameraUi)
        {
            rvfxTint = Color.Lerp(Color.white, new Color(0.55f, 0.16f, 0.16f, 1f), d);
        }

        if (mat.HasProperty("_BaseColor"))
        {
            Color existing = mat.GetColor("_BaseColor");
            rvfxTint.a = existing.a > 0.01f ? existing.a : 1f;
            mat.SetColor("_BaseColor", rvfxTint);
        }
        if (mat.HasProperty("_Color"))
        {
            Color existingC = mat.GetColor("_Color");
            rvfxTint.a = existingC.a > 0.01f ? existingC.a : 1f;
            mat.SetColor("_Color", rvfxTint);
        }
        if (mat.HasProperty("_Smoothness"))
        {
            mat.SetFloat("_Smoothness", smooth);
        }
        if (mat.HasProperty("_ColorIntensity"))
        {
            float ci = isCameraUi ? Mathf.Lerp(1.35f, 0.85f, d) : Mathf.Lerp(1.15f, 0.34f, d);
            mat.SetFloat("_ColorIntensity", ci);
        }
        if (mat.HasProperty("_AlbedoPower"))
        {
            mat.SetFloat("_AlbedoPower", Mathf.Lerp(1.0f, 1.55f, d));
        }
        if (mat.HasProperty("_AmbientColorIntensity"))
        {
            mat.SetFloat("_AmbientColorIntensity", Mathf.Lerp(1.6f, 1.1f, d));
        }
    }

    // =========================================================================
    // ANA KAN TETİKLEYİCİLERİ
    // =========================================================================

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

        float impactScale = Mathf.Max(0.25f, globalBloodIntensity);
        if (isHeadshot) impactScale *= 1.28f;
        if (isKill) impactScale *= 1.15f;
        if (weaponId == 2) impactScale *= 1.25f;

        // Katman 1: Ağır CoD Kan Buharı / Sisi
        if (enableBloodMist)
        {
            BurstRig rig = AcquireBurstRig();
            rig.root.transform.position = hitPoint;
            rig.root.transform.rotation = Quaternion.identity;
            rig.busyUntil = Time.unscaledTime + Mathf.Max(mistLifetime * 1.25f, 0.9f);
            ConfigureAndPlayMist(rig.mistNoise, safeBulletDir, impactScale, false);
            ConfigureAndPlayMist(rig.mistSoft, safeBulletDir, impactScale, true);
        }

        // Katman 2: RVFX Sıvı Fışkırması (Silah & Durum Kategorisine Göre)
        if (enableLiquidSpray)
        {
            ResolveHitSplashConfig(weaponId, isHeadshot, isKill, out int splashStyle, out float weaponScale);
            Vector3 sprayDir = (isHeadshot || isKill || weaponId == 2)
                ? Vector3.Slerp(safeBulletDir, Vector3.up, 0.14f).normalized
                : Vector3.Slerp(safeNormal, -safeBulletDir, 0.35f).normalized;

            bool spawnedRvfx = SpawnRvfxSplash(hitPoint, sprayDir, splashStyle, weaponScale * globalBloodIntensity);
            if (!spawnedRvfx)
            {
                BurstRig fallbackRig = AcquireBurstRig();
                fallbackRig.root.transform.position = hitPoint;
                fallbackRig.root.transform.rotation = Quaternion.identity;
                fallbackRig.busyUntil = Time.unscaledTime + 0.85f;
                ConfigureAndPlayLiquidSpray(fallbackRig.liquidSpray, hitPoint, sprayDir, safeBulletDir, impactScale, isHeadshot || isKill);
            }

            if (enableRvfxGutChunks && isKill && (weaponId == 2 || isHeadshot))
            {
                SpawnRvfxGut(_rvfxGutDirectionalPrefab, hitPoint, safeBulletDir, 0.85f * globalBloodIntensity);
            }
        }

        // Katman 3: Kalıcı RVFX Duvar & Zemin Lekeleri (Yerler kan revan!)
        if (enableWallDecals)
        {
            SpawnImpactDecals(hitPoint, safeBulletDir, impactScale, weaponId == 2, isHeadshot || isKill);
        }
    }

    private void ResolveHitSplashConfig(int weaponId, bool isHeadshot, bool isKill, out int styleIdx, out float scale)
    {
        if (isHeadshot || isKill)
        {
            styleIdx = headshotKillSplashStyle;
            scale = headshotKillSplashScale * (weaponId == 2 ? 1.18f : 1.0f);
            return;
        }
        if (weaponId == 2)
        {
            styleIdx = shotgunSplashStyle;
            scale = shotgunSplashScale;
            return;
        }
        if (weaponId == 3)
        {
            styleIdx = rifleSplashStyle;
            scale = rifleSplashScale;
            return;
        }

        styleIdx = pistolSplashStyle;
        scale = pistolSplashScale;
    }

    public void SpawnGoreExplosion(Vector3 origin, Vector3 bulletDirection, bool isHeadExplosion)
    {
        if (!enableBloodVfx) return;
        InitializeIfNeeded();

        Vector3 safeDir = bulletDirection.sqrMagnitude > 0.001f ? bulletDirection.normalized : Vector3.forward;
        float impactScale = (isHeadExplosion ? 1.85f : 1.55f) * Mathf.Max(0.25f, globalBloodIntensity);

        if (enableBloodMist)
        {
            BurstRig rig = AcquireBurstRig();
            rig.root.transform.position = origin;
            rig.root.transform.rotation = Quaternion.identity;
            rig.busyUntil = Time.unscaledTime + Mathf.Max(mistLifetime * 1.4f, 1.0f);
            ConfigureAndPlayMist(rig.mistNoise, safeDir, impactScale, false);
            ConfigureAndPlayMist(rig.mistSoft, safeDir, impactScale, true);
        }

        if (enableLiquidSpray)
        {
            Vector3 upFanDir = Vector3.Slerp(safeDir, Vector3.up, isHeadExplosion ? 0.40f : 0.22f).normalized;
            bool spawnedRvfx = SpawnRvfxSplash(origin, upFanDir, 6, impactScale * 1.15f);
            if (!spawnedRvfx)
            {
                BurstRig fallbackRig = AcquireBurstRig();
                fallbackRig.root.transform.position = origin;
                fallbackRig.root.transform.rotation = Quaternion.identity;
                fallbackRig.busyUntil = Time.unscaledTime + 0.9f;
                ConfigureAndPlayLiquidSpray(fallbackRig.liquidSpray, origin, -safeDir, upFanDir, impactScale, true);
            }

            if (enableRvfxGutChunks)
            {
                SpawnRvfxGut(isHeadExplosion ? _rvfxGutSphericalPrefab : _rvfxGutDirectionalPrefab, origin, upFanDir, impactScale * 0.95f);
            }
        }

        if (enableWallDecals)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 castDir = i < 4
                    ? (safeDir + Random.insideUnitSphere * 0.55f + Vector3.down * 0.14f).normalized
                    : (Vector3.down * 0.88f + safeDir * 0.35f + Random.insideUnitSphere * 0.35f).normalized;

                float range = i < 4 ? 5.6f : 3.8f;
                if (TryFindStaticSurfaceHit(origin + castDir * 0.12f, castDir, range, out RaycastHit hit))
                {
                    float baseSize = isHeadExplosion ? Random.Range(1.05f, 1.65f) : Random.Range(0.85f, 1.40f);
                    SpawnPersistentBloodDecal(hit.point, hit.normal, baseSize * decalSize * globalBloodIntensity, impactDecalStyle, isPool: false);
                    if (wallSprayMistStrength > 0.04f && i < 4)
                    {
                        SpawnCsSprayDustDecal(hit.point, hit.normal, baseSize * 1.55f * decalSize * globalBloodIntensity, Mathf.Clamp01(0.75f * wallSprayMistStrength), safeDir, 1.25f);
                    }
                }
            }
        }
    }

    public void SpawnArterialPulse(Vector3 stumpPos, Vector3 sprayDir, float intensityScale = 1.0f)
    {
        if (!enableBloodVfx) return;
        InitializeIfNeeded();

        float clampedIntensity = Mathf.Clamp(intensityScale, 0.25f, 1.5f);
        Vector3 safeDir = sprayDir.sqrMagnitude > 0.001f ? sprayDir.normalized : Vector3.up;
        if (enableLiquidSpray)
        {
            bool spawnedRvfx = SpawnRvfxSplash(stumpPos, safeDir, 1, 0.82f * globalBloodIntensity * clampedIntensity);
            if (!spawnedRvfx)
            {
                BurstRig rig = AcquireBurstRig();
                rig.root.transform.position = stumpPos;
                rig.root.transform.rotation = Quaternion.identity;
                rig.busyUntil = Time.unscaledTime + 0.65f;
                ConfigureAndPlayLiquidSpray(rig.liquidSpray, stumpPos, safeDir, safeDir, 0.95f * clampedIntensity, false);
            }
        }

        if (enableWallDecals && Random.value < Mathf.Lerp(0.35f, 0.78f, Mathf.Clamp01(clampedIntensity)))
        {
            SpawnDripDecal(stumpPos, Mathf.Lerp(0.55f, 1.05f, Mathf.Clamp01(clampedIntensity)));
        }
    }

    public void SpawnDripDecal(Vector3 worldPos, float scaleMultiplier = 1f)
    {
        if (!enableBloodVfx || !enableWallDecals) return;
        InitializeIfNeeded();

        Vector2 jitter = Random.insideUnitCircle * 0.34f;
        Vector3 startPos = worldPos + new Vector3(jitter.x, 0.28f, jitter.y);
        if (TryFindStaticSurfaceHit(startPos, Vector3.down, 2.8f, out RaycastHit floorHit))
        {
            float scale = Random.Range(0.55f, 0.95f) * decalSize * globalBloodIntensity * Mathf.Max(0.35f, scaleMultiplier);
            SpawnPersistentBloodDecal(floorHit.point, floorHit.normal, scale, impactDecalStyle, isPool: false);
        }
    }

    /// <summary>
    /// Yerde sürünen düşmanın (Agony Crawl) arkasından sürekli ağır kan yolu ve ufak fışkırmalar bırakır.
    /// </summary>
    public void SpawnCrawlBloodTrail(Vector3 worldPos, Vector3 crawlDir, float scaleMultiplier = 1f)
    {
        if (!enableBloodVfx || !enableCrawlBloodTrail) return;
        InitializeIfNeeded();

        Vector3 safeDir = new Vector3(crawlDir.x, 0f, crawlDir.z);
        if (safeDir.sqrMagnitude > 0.001f) safeDir.Normalize();
        else safeDir = Vector3.forward;

        Vector2 jitter = Random.insideUnitCircle * 0.18f;
        Vector3 startPos = worldPos + new Vector3(jitter.x, 0.35f, jitter.y);
        if (TryFindStaticSurfaceHit(startPos, Vector3.down, 2.5f, out RaycastHit floorHit))
        {
            float scale = Random.Range(0.75f, 1.15f) * decalSize * crawlBloodIntensity * globalBloodIntensity * Mathf.Max(0.35f, scaleMultiplier);
            SpawnPersistentBloodDecal(floorHit.point, floorHit.normal, scale, 0, isPool: true, alignDirection: safeDir, aspectScale: 1.45f);
        }

        if (enableLiquidSpray && Random.value < 0.45f)
        {
            SpawnRvfxSplash(worldPos + Vector3.up * 0.08f, (-safeDir + Vector3.up * 0.25f).normalized, 4, 0.62f * crawlBloodIntensity);
        }
    }

    /// <summary>
    /// Tekme veya ağır düşüşle yere çarpan düşmanın altında zemin sıçraması oluşturur.
    /// </summary>
    public void SpawnFallImpactBlood(Vector3 worldPos, float scaleMultiplier = 1f)
    {
        if (!enableBloodVfx || !enableWallDecals) return;
        InitializeIfNeeded();

        if (TryFindStaticSurfaceHit(worldPos + Vector3.up * 0.40f, Vector3.down, 2.5f, out RaycastHit floorHit))
        {
            float scale = Random.Range(0.85f, 1.25f) * decalSize * globalBloodIntensity * Mathf.Max(0.35f, scaleMultiplier);
            SpawnPersistentBloodDecal(floorHit.point, floorHit.normal, scale, corpsePoolStyle, isPool: true);
        }
    }

    /// <summary>
    /// Tekmeyle duvara savrulan düşman çarpma noktasında büyük Wall-Splat duvar kanı + alt zemin sıçraması üretir.
    /// </summary>
    public void SpawnWallSplatBlood(Vector3 hitPoint, Vector3 wallNormal, Vector3 impactDir)
    {
        if (!enableBloodVfx || !enableWallSplatBlood) return;
        InitializeIfNeeded();

        Vector3 safeWallNormal = wallNormal.sqrMagnitude > 0.001f ? wallNormal.normalized : -impactDir.normalized;
        float splatMul = Mathf.Max(0.4f, wallSplatScale) * globalBloodIntensity;

        if (enableBloodMist)
        {
            BurstRig rig = AcquireBurstRig();
            rig.root.transform.position = hitPoint;
            rig.root.transform.rotation = Quaternion.identity;
            rig.busyUntil = Time.unscaledTime + Mathf.Max(mistLifetime * 1.3f, 1.0f);
            ConfigureAndPlayMist(rig.mistNoise, safeWallNormal, 1.45f * splatMul, false);
            ConfigureAndPlayMist(rig.mistSoft, safeWallNormal, 1.45f * splatMul, true);
        }

        if (enableLiquidSpray)
        {
            SpawnRvfxSplash(hitPoint, Vector3.Slerp(safeWallNormal, Vector3.up, 0.25f).normalized, 6, 1.25f * splatMul);
            if (enableRvfxGutChunks)
            {
                SpawnRvfxGut(_rvfxGutDirectionalPrefab, hitPoint, safeWallNormal, 0.95f * splatMul);
            }
        }

        if (enableWallDecals)
        {
            float wallDecalMeters = Random.Range(1.30f, 1.75f) * decalSize * splatMul;
            SpawnPersistentBloodDecal(hitPoint, safeWallNormal, wallDecalMeters, impactDecalStyle, isPool: false);

            // Duvar dibindeki zemine süzülen ekstra kan birikintisi
            if (TryFindStaticSurfaceHit(hitPoint + safeWallNormal * 0.25f + Vector3.up * 0.2f, Vector3.down, 3.5f, out RaycastHit floorHit))
            {
                SpawnPersistentBloodDecal(floorHit.point, floorHit.normal, wallDecalMeters * 0.85f, corpsePoolStyle, isPool: true);
            }
        }
    }

    public void SpawnCorpseBloodPool(Transform torsoTarget, Vector3 fallbackPos)
    {
        if (!enableBloodVfx || !enableCorpseBloodPool) return;
        InitializeIfNeeded();

        _growingPools.Add(new GrowingBloodPool
        {
            torso = torsoTarget,
            torsoRb = torsoTarget != null ? torsoTarget.GetComponent<Rigidbody>() : null,
            fallbackPos = fallbackPos
        });
    }

    // =========================================================================
    // KANLI AYAK İZLERİ (SAF C#, ZERO-AI, ZERO ALLOCATION KONTROL)
    // =========================================================================

    public void NotifyPlayerFootstep(Vector3 footWorldPos, Vector3 forwardDir, Collider groundCol = null)
    {
        if (!enableBloodVfx || !enablePlayerBloodyFootprints) return;
        InitializeIfNeeded();

        if (IsInsideBloodPuddle(footWorldPos))
        {
            _playerBloodySteps = Mathf.Max(_playerBloodySteps, Mathf.Max(2, bloodyFootprintSteps));
        }

        if (_playerBloodySteps <= 0) return;

        bool isLeft = _playerNextLeftFoot;
        _playerNextLeftFoot = !_playerNextLeftFoot;
        float alpha = Mathf.Lerp(0.18f, 0.94f, (float)_playerBloodySteps / Mathf.Max(1, bloodyFootprintSteps));
        _playerBloodySteps--;

        StampBloodyFootprint(footWorldPos, forwardDir, isLeft, alpha);
    }

    public void NotifyEnemyFootstep(int enemyInstanceId, Vector3 footWorldPos, Vector3 forwardDir)
    {
        if (!enableBloodVfx || !enableEnemyBloodyFootprints) return;
        InitializeIfNeeded();

        bool steppedInBlood = IsInsideBloodPuddle(footWorldPos);
        if (!_enemyFootprintStates.TryGetValue(enemyInstanceId, out EnemyFootprintState state))
        {
            if (!steppedInBlood) return;
            state = new EnemyFootprintState();
            _enemyFootprintStates[enemyInstanceId] = state;
        }

        if (steppedInBlood)
        {
            state.remainingSteps = Mathf.Max(state.remainingSteps, Mathf.Max(2, bloodyFootprintSteps));
        }

        if (state.remainingSteps <= 0)
        {
            _enemyFootprintStates.Remove(enemyInstanceId);
            return;
        }

        bool isLeft = state.nextLeftFoot;
        state.nextLeftFoot = !state.nextLeftFoot;
        float alpha = Mathf.Lerp(0.16f, 0.85f, (float)state.remainingSteps / Mathf.Max(1, bloodyFootprintSteps));
        state.remainingSteps--;

        StampBloodyFootprint(footWorldPos, forwardDir, isLeft, alpha);
    }

    private bool IsInsideBloodPuddle(Vector3 worldPos)
    {
        for (int i = _puddleZones.Count - 1; i >= 0; i--)
        {
            BloodPuddleZone z = _puddleZones[i];
            if (Mathf.Abs(worldPos.y - z.position.y) > 1.35f) continue;
            float dx = worldPos.x - z.position.x;
            float dz = worldPos.z - z.position.z;
            if ((dx * dx + dz * dz) <= z.radiusSq)
            {
                return true;
            }
        }
        return false;
    }

    private void StampBloodyFootprint(Vector3 basePos, Vector3 forwardDir, bool isLeftFoot, float alpha)
    {
        if (_footprintRoot == null) return;

        Vector3 flatFwd = new Vector3(forwardDir.x, 0f, forwardDir.z);
        if (flatFwd.sqrMagnitude > 0.001f) flatFwd.Normalize();
        else flatFwd = Vector3.forward;

        Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;
        Vector3 offsetPos = basePos + right * (isLeftFoot ? -0.14f : 0.14f);

        if (!TryFindStaticSurfaceHit(offsetPos + Vector3.up * 0.45f, Vector3.down, 2.2f, out RaycastHit floorHit))
            return;
        if (floorHit.normal.y < 0.55f)
            return;

        while (_activeFootprints.Count >= 80)
        {
            GameObject oldest = _activeFootprints[0];
            _activeFootprints.RemoveAt(0);
            if (oldest != null)
            {
                oldest.SetActive(false);
                _footprintPool.Enqueue(oldest);
            }
        }

        GameObject quad = null;
        while (_footprintPool.Count > 0)
        {
            GameObject cand = _footprintPool.Dequeue();
            if (cand != null)
            {
                quad = cand;
                quad.SetActive(true);
                break;
            }
        }
        if (quad == null)
        {
            quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.layer = 2;
            quad.transform.SetParent(_footprintRoot, false);

            Collider col = quad.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                Destroy(col);
            }
        }
        quad.name = isLeftFoot ? "BloodBoot_L" : "BloodBoot_R";

        _decalStaggerIndex++;
        float nOffset = 0.006f + (_decalStaggerIndex % 10) * 0.0004f;
        Vector3 n = floorHit.normal.normalized;
        Vector3 projFwd = Vector3.ProjectOnPlane(flatFwd, n);
        if (projFwd.sqrMagnitude < 0.001f) projFwd = flatFwd;
        else projFwd.Normalize();

        quad.transform.SetPositionAndRotation(floorHit.point + n * nOffset, Quaternion.LookRotation(-n, projFwd));

        float len = Mathf.Clamp(footprintSize, 0.15f, 0.65f);
        float wid = len * 0.52f;
        quad.transform.localScale = new Vector3(wid, len, 1f);

        MeshRenderer mr = GetCachedQuadRenderer(quad);
        if (mr != null)
        {
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.sharedMaterial = isLeftFoot ? _bootLeftMat : _bootRightMat;

            Color tint = GetActiveBloodColor();
            tint.a = Mathf.Clamp01(alpha);
            _footprintPropBlock.Clear();
            _footprintPropBlock.SetColor("_BaseColor", tint);
            _footprintPropBlock.SetColor("_Color", tint);
            mr.SetPropertyBlock(_footprintPropBlock);
        }

        _activeFootprints.Add(quad);
    }

    // =========================================================================
    // RVFX PREFAB SPAWN YARDIMCILARI
    // =========================================================================

    private bool SpawnRvfxSplash(Vector3 worldPos, Vector3 dir, int styleIndex, float scale)
    {
        if (_rvfxSplashPrefabs == null || _rvfxSplashPrefabs.Length == 0) return false;

        int prefabIdx = styleIndex <= 0
            ? Random.Range(0, Mathf.Min(5, _rvfxSplashPrefabs.Length))
            : Mathf.Clamp(styleIndex - 1, 0, _rvfxSplashPrefabs.Length - 1);

        GameObject prefab = _rvfxSplashPrefabs[prefabIdx];
        if (prefab == null) return false;

        while (_activeRvfxSplashes.Count >= 24)
        {
            GameObject oldest = _activeRvfxSplashes[0];
            _activeRvfxSplashes.RemoveAt(0);
            if (oldest != null)
            {
                bool returned = false;
                for (int i = _activePooledVfx.Count - 1; i >= 0; i--)
                {
                    if (_activePooledVfx[i].instance == oldest)
                    {
                        GameObject key = _activePooledVfx[i].prefab;
                        _activePooledVfx.RemoveAt(i);
                        ReturnPooledVfx(key, oldest);
                        returned = true;
                        break;
                    }
                }
                if (!returned) Destroy(oldest);
            }
        }

        Vector3 safeDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
        GameObject inst = AcquirePooledVfx(prefab, worldPos, Quaternion.LookRotation(safeDir), out bool isNew);
        float finalScale = Mathf.Clamp(scale * liquidSprayScale, 0.25f, 3.8f);
        inst.transform.localScale = Vector3.one * finalScale;

        if (isNew)
        {
            StripRvfxModifiersAndTint(inst, stripKillEffect: true);
        }

        ParticleSystem[] pss = GetCachedVfxSystems(inst);
        if (pss != null)
        {
            for (int i = 0; i < pss.Length; i++)
            {
                if (pss[i] == null) continue;
                if (!isNew)
                {
                    pss[i].Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                ParticleSystem.MainModule main = pss[i].main;
                main.loop = false;
                pss[i].Play(false);
            }
        }

        _activeRvfxSplashes.Add(inst);
        _activePooledVfx.Add(new ActivePooledVfx
        {
            prefab = prefab,
            instance = inst,
            returnTime = Time.time + 2.8f
        });
        return true;
    }

    private void SpawnRvfxGut(GameObject gutPrefab, Vector3 worldPos, Vector3 dir, float scale)
    {
        if (gutPrefab == null || _poolRoot == null) return;

        Vector3 safeDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.up;
        GameObject inst = AcquirePooledVfx(gutPrefab, worldPos, Quaternion.LookRotation(safeDir), out bool isNew);
        inst.transform.localScale = Vector3.one * Mathf.Clamp(scale, 0.35f, 3.0f);
        if (isNew)
        {
            StripRvfxModifiersAndTint(inst, stripKillEffect: true);
        }
        else
        {
            ParticleSystem[] pss = GetCachedVfxSystems(inst);
            if (pss != null)
            {
                for (int i = 0; i < pss.Length; i++)
                {
                    if (pss[i] == null) continue;
                    pss[i].Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    pss[i].Play(false);
                }
            }
        }
        _activePooledVfx.Add(new ActivePooledVfx
        {
            prefab = gutPrefab,
            instance = inst,
            returnTime = Time.time + 3.5f
        });
    }

    private void SpawnImpactDecals(Vector3 hitPoint, Vector3 bulletDir, float impactScale, bool isShotgun, bool heavyHit)
    {
        float scaleMix = Mathf.Lerp(1f, impactScale, 0.55f);

        // 1) CS2 tarzı duvar sprey kümesi (ana sıçrama + yayılan uydu lekeler + sprey tozu)
        int wallCount = Mathf.Clamp(impactWallSplatterCount, 1, 8) + (isShotgun ? 2 : (heavyHit ? 1 : 0));
        for (int i = 0; i < wallCount; i++)
        {
            float spread = i == 0 ? 0.10f : Mathf.Min(0.56f, 0.22f + i * 0.085f);
            Vector3 wallDir = (bulletDir + Random.insideUnitSphere * spread).normalized;
            if (TryFindStaticSurfaceHit(hitPoint + bulletDir * 0.14f, wallDir, 7.2f, out RaycastHit wallHit))
            {
                float sizeMeters = (i == 0 ? Random.Range(0.80f, 1.26f) : Random.Range(0.42f, 0.94f)) * decalSize * scaleMix;
                float fade = i == 0 ? 1.0f : Random.Range(0.56f, 0.90f);
                SpawnPersistentBloodDecal(wallHit.point, wallHit.normal, sizeMeters, impactDecalStyle, isPool: false, fadeFactor: fade);

                if (wallSprayMistStrength > 0.04f && (i <= 1 || Random.value < 0.60f))
                {
                    float dustSize = sizeMeters * (i == 0 ? Random.Range(1.40f, 1.95f) : Random.Range(1.05f, 1.50f));
                    float dustAlpha = Mathf.Clamp01((i == 0 ? 0.76f : 0.50f) * wallSprayMistStrength);
                    SpawnCsSprayDustDecal(wallHit.point, wallHit.normal, dustSize, dustAlpha, bulletDir, Random.Range(1.05f, 1.38f));
                }
            }
        }

        // 2a) Doğrudan düşman ayaklarının altına damlayan zemin lekesi
        Vector3 underDir = (Vector3.down * 0.96f + bulletDir * 0.18f + Random.insideUnitSphere * 0.20f).normalized;
        if (TryFindStaticSurfaceHit(hitPoint + Vector3.up * 0.10f, underDir, 4.4f, out RaycastHit underHit))
        {
            float underSize = Random.Range(0.65f, 1.12f) * decalSize * Mathf.Lerp(1f, impactScale, 0.45f);
            SpawnPersistentBloodDecal(underHit.point, underHit.normal, underSize, impactDecalStyle, isPool: false, fadeFactor: 0.95f);

            if (wallSprayMistStrength > 0.04f)
            {
                SpawnCsSprayDustDecal(underHit.point, underHit.normal, underSize * Random.Range(1.30f, 1.65f), Mathf.Clamp01(0.52f * wallSprayMistStrength));
            }
        }

        // 2b) İleri/çıkış yönünde yoğun zemin sıçrama yelpazesi
        int floorCount = Mathf.Clamp(impactFloorSplatterCount, 1, 8) + (isShotgun ? 2 : (heavyHit ? 1 : 0));
        for (int i = 0; i < floorCount; i++)
        {
            Vector3 floorDir = (bulletDir * (0.35f + i * 0.15f) + Vector3.down * Random.Range(0.76f, 1.04f) + Random.insideUnitSphere * 0.42f).normalized;
            if (TryFindStaticSurfaceHit(hitPoint + Vector3.up * 0.12f, floorDir, 5.0f, out RaycastHit floorHit))
            {
                float sizeMeters = Random.Range(0.58f, 1.20f) * decalSize * Mathf.Lerp(1f, impactScale, 0.45f);
                float fade = i == 0 ? 1.0f : Random.Range(0.72f, 1.0f);
                SpawnPersistentBloodDecal(floorHit.point, floorHit.normal, sizeMeters, impactDecalStyle, isPool: false, fadeFactor: fade);

                if (wallSprayMistStrength > 0.04f && (i < 2 || Random.value < 0.45f))
                {
                    SpawnCsSprayDustDecal(
                        floorHit.point,
                        floorHit.normal,
                        sizeMeters * Random.Range(1.25f, 1.68f),
                        Mathf.Clamp01(Random.Range(0.38f, 0.62f) * wallSprayMistStrength),
                        bulletDir,
                        Random.Range(1.05f, 1.32f));
                }
            }
        }
    }

    internal GameObject SpawnPersistentBloodDecal(
        Vector3 hitPoint,
        Vector3 hitNormal,
        float sizeMeters,
        int styleIndex,
        bool isPool,
        Vector3? alignDirection = null,
        float aspectScale = 1.0f,
        float fadeFactor = 1.0f)
    {
        if (_decalRoot == null) InitializeIfNeeded();

        int cap = Mathf.Max(10, maxDecals);
        while (_activeDecals.Count >= cap)
        {
            DecalEntry oldest = _activeDecals[0];
            _activeDecals.RemoveAt(0);
            if (oldest.puddleId > 0)
            {
                RemovePuddleZoneById(oldest.puddleId);
            }
            ReturnDecalToPool(oldest);
        }

        Vector3 safeNormal = hitNormal.sqrMagnitude > 0.001f ? hitNormal.normalized : Vector3.up;
        GameObject prefab = ResolveDecalProjectorPrefab(styleIndex, isPool);
        GameObject decalGo = null;
        GameObject usedPoolKey = null;

        if (prefab != null)
        {
            usedPoolKey = prefab;
            if (_decalPool.TryGetValue(prefab, out Queue<GameObject> dq))
            {
                while (dq.Count > 0)
                {
                    GameObject cand = dq.Dequeue();
                    if (cand == null) continue;
                    decalGo = cand;
                    decalGo.transform.SetParent(_decalRoot, false);
                    decalGo.SetActive(true);
                    break;
                }
            }
            if (decalGo == null)
            {
                decalGo = Instantiate(prefab, _decalRoot);
                StripRvfxModifiersAndTint(decalGo, stripKillEffect: true);
            }
            decalGo.name = isPool ? "RVFX_BloodPoolDecal" : "RVFX_BloodDecal";

            Vector3 upRef = alignDirection.HasValue && alignDirection.Value.sqrMagnitude > 0.001f
                ? Vector3.ProjectOnPlane(alignDirection.Value.normalized, safeNormal).normalized
                : (Mathf.Abs(Vector3.Dot(safeNormal, Vector3.up)) > 0.94f ? Vector3.forward : Vector3.up);
            if (upRef.sqrMagnitude < 0.001f) upRef = Vector3.forward;

            Quaternion alignRot = Quaternion.LookRotation(-safeNormal, upRef);
            if (!alignDirection.HasValue)
            {
                alignRot = Quaternion.AngleAxis(Random.Range(0f, 360f), safeNormal) * alignRot;
            }

            decalGo.transform.position = hitPoint + safeNormal * 0.14f;
            decalGo.transform.rotation = alignRot;
            decalGo.transform.localScale = Vector3.one;

            DecalProjector proj = GetCachedDecalProjector(decalGo);
            if (proj != null)
            {
                float w = Mathf.Max(0.15f, sizeMeters);
                float h = w * (isPool && !alignDirection.HasValue ? Random.Range(0.92f, 1.08f) : aspectScale);
                proj.size = new Vector3(w, h, 0.85f);
                proj.pivot = new Vector3(0f, 0f, 0.35f);
                proj.fadeFactor = Mathf.Clamp01(fadeFactor);
                proj.drawDistance = decalDrawDistance;
            }
        }
        else
        {
            decalGo = SpawnFallbackDecalQuad(hitPoint, safeNormal, sizeMeters, isPool, alignDirection, aspectScale, fadeFactor);
        }

        int puddleId = 0;
        if (safeNormal.y > 0.55f && sizeMeters >= 0.35f)
        {
            puddleId = _nextPuddleId++;
            float r = sizeMeters * 0.45f;
            _puddleZones.Add(new BloodPuddleZone
            {
                id = puddleId,
                position = hitPoint,
                radiusSq = r * r
            });
        }

        _activeDecals.Add(new DecalEntry
        {
            go = decalGo,
            puddleId = puddleId,
            poolKey = usedPoolKey,
            isCsSprayQuad = false
        });
        return decalGo;
    }

    private void SpawnCsSprayDustDecal(
        Vector3 hitPoint,
        Vector3 hitNormal,
        float sizeMeters,
        float opacity,
        Vector3? alignDirection = null,
        float aspectScale = 1.0f)
    {
        if (_decalRoot == null) InitializeIfNeeded();
        if (_csSprayMats == null || _csSprayMats.Length == 0 || opacity <= 0.02f) return;

        int cap = Mathf.Max(10, maxDecals);
        while (_activeDecals.Count >= cap)
        {
            DecalEntry oldest = _activeDecals[0];
            _activeDecals.RemoveAt(0);
            if (oldest.puddleId > 0)
            {
                RemovePuddleZoneById(oldest.puddleId);
            }
            ReturnDecalToPool(oldest);
        }

        Vector3 safeNormal = hitNormal.sqrMagnitude > 0.001f ? hitNormal.normalized : Vector3.up;
        GameObject quad = null;
        while (_csSprayQuadPool.Count > 0)
        {
            GameObject cand = _csSprayQuadPool.Dequeue();
            if (cand == null) continue;
            quad = cand;
            quad.transform.SetParent(_decalRoot, false);
            quad.SetActive(true);
            break;
        }
        if (quad == null)
        {
            quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "CS_BloodSprayDust";
            quad.layer = 2;
            quad.transform.SetParent(_decalRoot, false);

            Collider col = quad.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                Destroy(col);
            }
        }

        _decalStaggerIndex++;
        float normalOffset = 0.0072f + (_decalStaggerIndex % 16) * 0.00048f;
        Vector3 upRef = alignDirection.HasValue && alignDirection.Value.sqrMagnitude > 0.001f
            ? Vector3.ProjectOnPlane(alignDirection.Value.normalized, safeNormal).normalized
            : (Mathf.Abs(Vector3.Dot(safeNormal, Vector3.up)) > 0.94f ? Vector3.forward : Vector3.up);
        if (upRef.sqrMagnitude < 0.001f) upRef = Vector3.forward;

        Quaternion alignRot = Quaternion.LookRotation(-safeNormal, upRef);
        if (!alignDirection.HasValue)
        {
            alignRot = Quaternion.AngleAxis(Random.Range(0f, 360f), safeNormal) * alignRot;
        }

        quad.transform.position = hitPoint + safeNormal * normalOffset;
        quad.transform.rotation = alignRot;
        float safeW = Mathf.Max(0.20f, sizeMeters);
        quad.transform.localScale = new Vector3(safeW, safeW * Mathf.Max(0.5f, aspectScale), 1f);

        MeshRenderer mr = GetCachedQuadRenderer(quad);
        if (mr != null)
        {
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = _csSprayMats[Random.Range(0, _csSprayMats.Length)];

            Color c = GetActiveBloodColor();
            c.a = Mathf.Clamp01(opacity);
            _footprintPropBlock.Clear();
            _footprintPropBlock.SetColor("_BaseColor", c);
            _footprintPropBlock.SetColor("_Color", c);
            mr.SetPropertyBlock(_footprintPropBlock);
        }

        _activeDecals.Add(new DecalEntry
        {
            go = quad,
            puddleId = 0,
            poolKey = null,
            isCsSprayQuad = true
        });
    }

    public void SpawnBodyBulletWound(GameObject enemyRoot, Transform targetVisualBone, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (!enableBloodVfx || !enableBodyWounds || enemyRoot == null || targetVisualBone == null) return;
        InitializeIfNeeded();

        int enemyId = enemyRoot.GetInstanceID();
        if (!_enemyWounds.TryGetValue(enemyId, out List<WoundEntry> wounds))
        {
            wounds = new List<WoundEntry>(16);
            _enemyWounds[enemyId] = wounds;
        }

        for (int i = wounds.Count - 1; i >= 0; i--)
        {
            if (wounds[i].go == null) wounds.RemoveAt(i);
        }

        int cap = Mathf.Clamp(maxWoundsPerEnemy, 4, 32);
        while (wounds.Count >= cap)
        {
            WoundEntry oldest = wounds[0];
            wounds.RemoveAt(0);
            ReturnBodyWoundToPool(oldest);
        }

        Vector3 safeNormal = hitNormal.sqrMagnitude > 0.001f ? hitNormal.normalized : Vector3.forward;
        Vector3 upRef = Mathf.Abs(Vector3.Dot(safeNormal, Vector3.up)) > 0.94f ? Vector3.forward : Vector3.up;
        Quaternion rot = Quaternion.AngleAxis(Random.Range(0f, 360f), safeNormal) * Quaternion.LookRotation(-safeNormal, upRef);

        GameObject prefab = ResolveBodyWoundProjectorPrefab();
        GameObject poolKey = prefab != null ? prefab : _fallbackWoundPoolKey;
        GameObject woundGo = null;
        float w = Random.Range(0.24f, 0.36f) * Mathf.Clamp(bodyWoundSize, 0.4f, 2.2f);
        float h = w * Random.Range(0.88f, 1.18f);

        if (poolKey != null && _bodyWoundPool.TryGetValue(poolKey, out Queue<GameObject> wq))
        {
            while (wq.Count > 0)
            {
                GameObject cand = wq.Dequeue();
                if (cand != null)
                {
                    woundGo = cand;
                    woundGo.SetActive(true);
                    break;
                }
            }
        }

        if (prefab != null)
        {
            if (woundGo == null)
            {
                woundGo = Instantiate(prefab, hitPoint + safeNormal * 0.025f, rot);
                woundGo.name = "_BodyBulletWound";
                StripRvfxModifiersAndTint(woundGo, stripKillEffect: true);
                SetLayerRecursive(woundGo.transform, 2);
            }
            woundGo.transform.SetParent(targetVisualBone, true);
            woundGo.transform.SetPositionAndRotation(hitPoint + safeNormal * 0.025f, rot);

            DecalProjector proj = GetCachedDecalProjector(woundGo);
            if (proj != null)
            {
                proj.scaleMode = DecalScaleMode.ScaleInvariant;
                proj.size = new Vector3(w, h, 0.14f);
                proj.pivot = new Vector3(0f, 0f, 0.05f);
                proj.fadeFactor = 0.96f;
                proj.drawDistance = decalDrawDistance;
            }
        }
        else
        {
            EnsureFallbackSplatterAssets();
            if (woundGo == null)
            {
                woundGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                woundGo.name = "_BodyBulletWound";
                woundGo.layer = 2;
                Collider col = woundGo.GetComponent<Collider>();
                if (col != null)
                {
                    col.enabled = false;
                    Destroy(col);
                }
            }
            woundGo.transform.SetParent(targetVisualBone, true);
            woundGo.transform.SetPositionAndRotation(hitPoint + safeNormal * 0.012f, rot);
            woundGo.transform.localScale = Vector3.one * w;
            MeshRenderer mr = GetCachedQuadRenderer(woundGo);
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
                if (_splatterMats != null && _splatterMats.Length > 0)
                {
                    mr.sharedMaterial = _splatterMats[Random.Range(0, _splatterMats.Length)];
                }
            }
        }

        wounds.Add(new WoundEntry { go = woundGo, prefabKey = prefab });
    }

    private GameObject ResolveBodyWoundProjectorPrefab()
    {
        if (_rvfxDecalProjectorPrefabs == null || _rvfxDecalProjectorPrefabs.Length == 0) return null;

        int pick = s_PreferredBodyWoundIndices[Random.Range(0, s_PreferredBodyWoundIndices.Length)];
        if (pick < _rvfxDecalProjectorPrefabs.Length && _rvfxDecalProjectorPrefabs[pick] != null)
        {
            return _rvfxDecalProjectorPrefabs[pick];
        }

        for (int i = 0; i < _rvfxDecalProjectorPrefabs.Length; i++)
        {
            if (_rvfxDecalProjectorPrefabs[i] != null) return _rvfxDecalProjectorPrefabs[i];
        }
        return null;
    }

    private int GetPuddleIdForDecal(GameObject decalGo)
    {
        if (decalGo == null) return 0;
        for (int i = _activeDecals.Count - 1; i >= 0; i--)
        {
            if (_activeDecals[i].go == decalGo) return _activeDecals[i].puddleId;
        }
        return 0;
    }

    private void UpdatePuddleZoneRadiusById(int targetId, float diameterMeters)
    {
        for (int p = 0; p < _puddleZones.Count; p++)
        {
            if (_puddleZones[p].id == targetId)
            {
                float r = diameterMeters * 0.45f;
                _puddleZones[p].radiusSq = r * r;
                return;
            }
        }
    }

    private GameObject ResolveDecalProjectorPrefab(int styleIndex, bool isPool)
    {
        if (_rvfxDecalProjectorPrefabs == null || _rvfxDecalProjectorPrefabs.Length == 0) return null;

        int idx;
        if (styleIndex <= 0)
        {
            idx = isPool && _rvfxDecalProjectorPrefabs.Length > 2
                ? Random.Range(1, 3)
                : Random.Range(0, _rvfxDecalProjectorPrefabs.Length);
        }
        else
        {
            idx = Mathf.Clamp(styleIndex - 1, 0, _rvfxDecalProjectorPrefabs.Length - 1);
        }

        GameObject chosen = _rvfxDecalProjectorPrefabs[idx];
        if (chosen != null) return chosen;

        for (int i = 0; i < _rvfxDecalProjectorPrefabs.Length; i++)
        {
            if (_rvfxDecalProjectorPrefabs[i] != null) return _rvfxDecalProjectorPrefabs[i];
        }
        return null;
    }

    private void RemovePuddleZoneById(int puddleId)
    {
        for (int i = _puddleZones.Count - 1; i >= 0; i--)
        {
            if (_puddleZones[i].id == puddleId)
            {
                _puddleZones.RemoveAt(i);
                return;
            }
        }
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

    private void StripRvfxModifiersAndTint(GameObject root, bool stripKillEffect)
    {
        if (root == null) return;

        if (stripKillEffect)
        {
            MonoBehaviour[] behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour mb = behaviours[i];
                if (mb == null) continue;
                string typeName = mb.GetType().Name;
                if (typeName == "KillEffect"
                    || typeName == "KillEffect_Trail_Projector"
                    || typeName == "ProjectorPrioritySetter_URP"
                    || typeName.StartsWith("BloodModifier"))
                {
                    mb.enabled = false;
                    Destroy(mb);
                }
            }
        }

        ParticleSystem[] psAll = GetCachedVfxSystems(root);
        if (psAll != null)
        {
            for (int i = 0; i < psAll.Length; i++)
            {
                if (psAll[i] == null) continue;
                ParticleSystem.MainModule main = psAll[i].main;
                if (main.maxParticles > 128) main.maxParticles = 128;
            }
        }

        ParticleSystemRenderer[] psrs = root.GetComponentsInChildren<ParticleSystemRenderer>(true);
        for (int i = 0; i < psrs.Length; i++)
        {
            if (psrs[i] != null && psrs[i].sharedMaterial != null)
            {
                psrs[i].sharedMaterial = GetTintedSharedMaterial(psrs[i].sharedMaterial);
            }
        }

        MeshRenderer[] mrs = root.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < mrs.Length; i++)
        {
            if (mrs[i] != null && mrs[i].sharedMaterial != null)
            {
                mrs[i].sharedMaterial = GetTintedSharedMaterial(mrs[i].sharedMaterial);
            }
        }

        DecalProjector[] projs = root.GetComponentsInChildren<DecalProjector>(true);
        for (int i = 0; i < projs.Length; i++)
        {
            if (projs[i] != null && projs[i].material != null)
            {
                projs[i].material = GetTintedSharedMaterial(projs[i].material);
            }
        }
    }

    private GameObject SpawnFallbackDecalQuad(
        Vector3 point,
        Vector3 safeNormal,
        float worldScale,
        bool usePoolMaterial,
        Vector3? alignDirection,
        float aspectScale,
        float fadeFactor = 1.0f)
    {
        EnsureFallbackSplatterAssets();
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = usePoolMaterial ? "BloodPoolDecal" : "BloodSplatterDecal";
        quad.layer = 2;
        quad.transform.SetParent(_decalRoot, false);

        Collider col = quad.GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
            Destroy(col);
        }

        _decalStaggerIndex++;
        float normalOffset = 0.008f + (_decalStaggerIndex % 14) * 0.00065f;
        Vector3 upHint = alignDirection.HasValue && alignDirection.Value.sqrMagnitude > 0.001f
            ? alignDirection.Value.normalized
            : (Mathf.Abs(Vector3.Dot(safeNormal, Vector3.up)) > 0.94f ? Vector3.forward : Vector3.up);

        Quaternion alignRot = Quaternion.LookRotation(-safeNormal, upHint);
        if (!alignDirection.HasValue)
        {
            alignRot = Quaternion.AngleAxis(Random.Range(0f, 360f), safeNormal) * alignRot;
        }

        quad.transform.position = point + safeNormal * normalOffset;
        quad.transform.rotation = alignRot;

        float aspect = alignDirection.HasValue
            ? aspectScale
            : (usePoolMaterial ? Random.Range(0.90f, 1.12f) : Random.Range(0.78f, 1.25f));
        quad.transform.localScale = new Vector3(worldScale, worldScale * aspect, 1f);

        MeshRenderer mr = quad.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = true;
        mr.sharedMaterial = usePoolMaterial
            ? _poolMat
            : _splatterMats[Random.Range(0, _splatterMats.Length)];

        if (fadeFactor < 0.99f)
        {
            Color tintCol = GetActiveBloodColor();
            tintCol.a = Mathf.Clamp01((usePoolMaterial ? 0.96f : 0.94f) * fadeFactor);
            _footprintPropBlock.Clear();
            _footprintPropBlock.SetColor("_BaseColor", tintCol);
            _footprintPropBlock.SetColor("_Color", tintCol);
            mr.SetPropertyBlock(_footprintPropBlock);
        }

        return quad;
    }

    public void ClearAllDecals()
    {
        for (int i = 0; i < _activeDecals.Count; i++)
        {
            ReturnDecalToPool(_activeDecals[i]);
        }
        _activeDecals.Clear();
        _puddleZones.Clear();

        for (int i = 0; i < _activeFootprints.Count; i++)
        {
            if (_activeFootprints[i] != null)
            {
                _activeFootprints[i].SetActive(false);
                _footprintPool.Enqueue(_activeFootprints[i]);
            }
        }
        _activeFootprints.Clear();
        _growingPools.Clear();

        for (int i = 0; i < _activePooledVfx.Count; i++)
        {
            ReturnPooledVfx(_activePooledVfx[i].prefab, _activePooledVfx[i].instance);
        }
        _activePooledVfx.Clear();

        for (int i = 0; i < _activeRvfxSplashes.Count; i++)
        {
            GameObject go = _activeRvfxSplashes[i];
            if (go != null && go.activeSelf) Destroy(go);
        }
        _activeRvfxSplashes.Clear();

        _playerBloodySteps = 0;
        _enemyFootprintStates.Clear();

        foreach (KeyValuePair<int, List<WoundEntry>> kvp in _enemyWounds)
        {
            List<WoundEntry> list = kvp.Value;
            if (list == null) continue;
            for (int i = 0; i < list.Count; i++)
            {
                ReturnBodyWoundToPool(list[i]);
            }
        }
        _enemyWounds.Clear();
    }

    // =========================================================================
    // WARFX KAN SİSİ (CO-OP / FALLBACK HAVUZU)
    // =========================================================================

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
        EnsureDropletAsset();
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
        ps.transform.localPosition = softInnerLayer ? bulletDir * (mistRadius * 0.15f) : bulletDir * (mistRadius * 0.28f);

        float lifeScale = softInnerLayer ? 0.82f : 1.0f;
        float sizeMul = (softInnerLayer ? 0.82f : 1.0f) * mistSize * Mathf.Lerp(1f, impactScale, 0.55f);
        float speedMul = (softInnerLayer ? 0.72f : 1.0f) * mistSpreadSpeed * Mathf.Lerp(1f, impactScale, 0.35f);
        int count = softInnerLayer
            ? Mathf.Max(2, Mathf.RoundToInt(mistCount * 0.55f))
            : Mathf.Max(1, Mathf.RoundToInt(mistCount * (impactScale > 1.15f ? 1.25f : 1f)));

        Color baseCol = GetActiveBloodColor();
        Color freshMistRed = new Color(0.86f, 0.14f, 0.12f, 1f);
        Color mistCol = Color.Lerp(baseCol, freshMistRed, Mathf.Clamp01(mistColorLightness));
        Color mistInnerCol = Color.Lerp(mistCol, new Color(0.28f, 0.025f, 0.025f, 1f), 0.28f);
        Color mistHighlightCol = Color.Lerp(mistCol, new Color(0.92f, 0.18f, 0.15f, 1f), 0.25f);

        ParticleSystem.MainModule main = ps.main;
        main.duration = Mathf.Max(0.3f, mistLifetime * 1.2f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(mistLifetime * 0.70f * lifeScale, mistLifetime * 1.12f * lifeScale);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMul * 0.45f, speedMul * 1.15f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.28f * sizeMul, 0.58f * sizeMul);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.035f;
        main.startColor = softInnerLayer
            ? new ParticleSystem.MinMaxGradient(mistInnerCol, mistCol)
            : new ParticleSystem.MinMaxGradient(mistCol, mistHighlightCol);

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = Mathf.Max(0.01f, softInnerLayer ? mistRadius * 0.72f : mistRadius);
        shape.radiusThickness = 1.0f;

        ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
        vel.enabled = true;
        if (s_MistBrakeCurve == null)
        {
            s_MistBrakeCurve = new AnimationCurve(
                new Keyframe(0.0f, 1.0f),
                new Keyframe(0.25f, 0.24f),
                new Keyframe(0.65f, 0.07f),
                new Keyframe(1.0f, 0.02f)
            );
        }
        vel.speedModifier = new ParticleSystem.MinMaxCurve(1f, s_MistBrakeCurve);

        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        if (s_MistExpandCurve == null)
        {
            s_MistExpandCurve = new AnimationCurve(
                new Keyframe(0.0f, 0.52f),
                new Keyframe(0.35f, 1.08f),
                new Keyframe(1.0f, 1.48f)
            );
        }
        sol.size = new ParticleSystem.MinMaxCurve(1f, s_MistExpandCurve);

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        float peakAlpha = Mathf.Clamp01(mistAlpha * (softInnerLayer ? 0.65f : 1.0f));
        _mistAlphaKeys[0] = new GradientAlphaKey(0f, 0f);
        _mistAlphaKeys[1] = new GradientAlphaKey(peakAlpha, 0.09f);
        _mistAlphaKeys[2] = new GradientAlphaKey(peakAlpha * 0.62f, 0.50f);
        _mistAlphaKeys[3] = new GradientAlphaKey(0f, 1f);
        _mistGradient.SetKeys(_mistColorKeys, _mistAlphaKeys);
        col.color = new ParticleSystem.MinMaxGradient(_mistGradient);

        ParticleSystem.EmissionModule emission = ps.emission;
        _singleBurstBuffer[0] = new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 1, 48));
        emission.SetBursts(_singleBurstBuffer);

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
        Color baseCol = GetActiveBloodColor();

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.7f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.2f * scale, 8.2f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f * scale, 0.070f * scale);
        main.gravityModifier = 1.65f;
        main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(baseCol, Color.black, 0.25f), baseCol);

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = heavyExit ? 34f : 44f;
        shape.radius = Mathf.Min(0.08f, mistRadius * 0.35f);

        ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
        vel.enabled = false;

        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        if (s_SpraySizeCurve == null)
        {
            s_SpraySizeCurve = new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(1f, 0.25f)
            );
        }
        sol.size = new ParticleSystem.MinMaxCurve(1f, s_SpraySizeCurve);

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        _sprayColorKeys[0] = new GradientColorKey(baseCol, 0f);
        _sprayColorKeys[1] = new GradientColorKey(Color.Lerp(baseCol, Color.black, 0.4f), 1f);
        _sprayGradient.SetKeys(_sprayColorKeys, _sprayAlphaKeys);
        col.color = new ParticleSystem.MinMaxGradient(_sprayGradient);

        ParticleSystem.EmissionModule emission = ps.emission;
        _singleBurstBuffer[0] = new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 4, 42));
        emission.SetBursts(_singleBurstBuffer);

        ps.Play(false);
    }

    internal static bool TryFindStaticSurfaceHit(Vector3 origin, Vector3 dir, float maxDistance, out RaycastHit bestHit)
    {
        int hitCount = Physics.RaycastNonAlloc(origin, dir, s_StaticHitBuffer, maxDistance, ~0, QueryTriggerInteraction.Ignore);
        float minDist = float.MaxValue;
        bool found = false;
        bestHit = default;

        for (int i = 0; i < hitCount; i++)
        {
            Collider c = s_StaticHitBuffer[i].collider;
            if (c == null || c.gameObject.layer == 2) continue;
            if (c is CharacterController) continue;
            if (c.CompareTag("Enemy")) continue;
            if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) continue;
            string n = c.name;
            if (n.StartsWith("CS_Blood", System.StringComparison.Ordinal)
                || n.StartsWith("Blood", System.StringComparison.Ordinal)
                || n.StartsWith("_BodyBulletWound", System.StringComparison.Ordinal)
                || n.StartsWith("_Gore", System.StringComparison.Ordinal)
                || n.StartsWith("_Severed", System.StringComparison.Ordinal)
                || n.StartsWith("_PoppedHelmet", System.StringComparison.Ordinal))
            {
                continue;
            }
            if (c.GetComponentInParent<GorePhysicsPiece>() != null) continue;
            if (c.GetComponentInParent<EnemyHealth>() != null) continue;
            if (c.GetComponentInParent<EnemyHitbox>() != null) continue;
            if (c.GetComponentInParent<EnemyRagdollController>() != null) continue;
            if (c.GetComponentInParent<EnemyAI>() != null) continue;
            if (c.GetComponentInParent<EnemyGoreSystem>() != null) continue;
            if (c.GetComponentInParent<EnemyWeaponSocket>() != null) continue;
            if (c.GetComponentInParent<Player1>() != null) continue;

            if (s_StaticHitBuffer[i].distance < minDist)
            {
                minDist = s_StaticHitBuffer[i].distance;
                bestHit = s_StaticHitBuffer[i];
                found = true;
            }
        }
        return found;
    }

    // =========================================================================
    // MATERYAL VE DOKU YARDIMCILARI (BOT İZİ DAHİL)
    // =========================================================================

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

    private Material CreateWetDecalMaterial(Texture2D tex, string matName, float alpha)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        mat.name = matName;
        mat.hideFlags = HideFlags.DontSave;

        Color wetBloodBase = GetActiveBloodColor();
        wetBloodBase.a = alpha;
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 2f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", Mathf.Clamp01(bloodSmoothness));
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

    private static Texture2D GenerateBootSoleTexture(int size, bool isLeftFoot)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = isLeftFoot ? "Proc_BloodBootLeft" : "Proc_BloodBootRight";
        tex.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size * size];
        float mirror = isLeftFoot ? 1f : -1f;

        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f; // +1 burun, -1 topuk
            for (int x = 0; x < size; x++)
            {
                float nx = ((x / (float)(size - 1)) * 2f - 1f) * mirror;

                // Bot silueti: üst kısım daha geniş, iç kavis biraz dar
                float archIndent = (ny > -0.35f && ny < 0.15f && nx > 0.1f) ? 0.18f * (1f - Mathf.Abs(ny + 0.10f) / 0.25f) : 0f;
                float halfW = (ny > 0f ? Mathf.Lerp(0.56f, 0.36f, ny * ny) : Mathf.Lerp(0.52f, 0.42f, Mathf.Abs(ny))) - archIndent;
                float inX = Mathf.Clamp01(1f - Mathf.Abs(nx) / Mathf.Max(0.18f, halfW));
                float inY = Mathf.Clamp01((1f - Mathf.Abs(ny)) * 4.5f);
                float bodyMask = Mathf.Clamp01(inX * 5.0f) * inY;

                // Taban dişleri (topuk ayrı + ön tarafta taktik tırtıklar)
                bool isArchGap = ny > -0.30f && ny < -0.10f;
                float treadWave = Mathf.Sin((ny + 0.05f) * 28f);
                float treadMask = isArchGap ? 0.10f : (ny < -0.30f ? 0.92f : Mathf.Lerp(0.55f, 1.0f, Mathf.Clamp01(treadWave * 0.5f + 0.65f)));

                float edgeRim = Mathf.Clamp01(1f - (Mathf.Abs(nx) / Mathf.Max(0.18f, halfW)) * 0.85f);
                float alpha = Mathf.Clamp01(bodyMask * treadMask * (0.65f + 0.35f * edgeRim));
                byte a = (byte)Mathf.RoundToInt(alpha * 238f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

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
        tex.Apply(false, true);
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
        tex.Apply(false, true);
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

                float darkFactor = Mathf.Lerp(0.95f, 0.52f, Mathf.Clamp01(maxField * 1.4f));
                byte rCol = (byte)Mathf.RoundToInt(225f * darkFactor);
                byte gCol = (byte)Mathf.RoundToInt(225f * darkFactor);
                byte bCol = (byte)Mathf.RoundToInt(225f * darkFactor);

                pixels[y * size + x] = new Color32(rCol, gCol, bCol, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D GenerateCsSprayMistTexture(int size, int seed)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "Proc_CsBloodSpray_" + seed;
        tex.wrapMode = TextureWrapMode.Clamp;

        System.Random rng = new System.Random(seed);
        const int speckleCount = 65;
        Vector3[] speckles = new Vector3[speckleCount];
        for (int i = 0; i < speckleCount; i++)
        {
            float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            float distPow = (float)rng.NextDouble();
            float rad = 0.08f + distPow * distPow * 0.72f;
            float spRadius = 0.008f + (float)rng.NextDouble() * 0.028f;
            speckles[i] = new Vector3(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad, spRadius);
        }

        Color32[] pixels = new Color32[size * size];
        float offX = (seed * 0.211f) % 60f;
        float offY = (seed * 0.379f) % 60f;

        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float edgeDist = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                if (edgeDist > 0.96f)
                {
                    pixels[y * size + x] = new Color32(180, 180, 180, 0);
                    continue;
                }

                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float fbmLow = Fbm(nx * 2.8f + offX, ny * 2.8f + offY, 3);
                float fbmHigh = Fbm(nx * 7.5f + offY, ny * 7.5f + offX, 2);

                float warpedR = r + (fbmLow - 0.5f) * 0.34f;
                float radialCloud = Mathf.Clamp01(1f - warpedR / 0.86f);
                radialCloud = radialCloud * radialCloud * (0.45f + 0.85f * fbmHigh);

                float speckleField = 0f;
                for (int s = 0; s < speckleCount; s++)
                {
                    float dx = nx - speckles[s].x;
                    float dy = ny - speckles[s].y;
                    float sr = speckles[s].z;
                    float distSq = dx * dx + dy * dy;
                    if (distSq < sr * sr * 2.25f)
                    {
                        float d = Mathf.Sqrt(distSq) / Mathf.Max(0.004f, sr);
                        float sf = Mathf.Clamp01(1f - d);
                        if (sf > speckleField) speckleField = sf;
                    }
                }

                float edgeFade = Mathf.Clamp01((0.96f - edgeDist) * 12f);
                float combinedAlpha = Mathf.Clamp01(Mathf.Max(radialCloud * 0.78f, speckleField * 0.92f)) * edgeFade;
                byte a = (byte)Mathf.RoundToInt(combinedAlpha * 232f);

                float shade = Mathf.Lerp(0.96f, 0.65f, Mathf.Clamp01(radialCloud * 0.9f + speckleField * 0.35f));
                byte cVal = (byte)Mathf.RoundToInt(Mathf.Lerp(165f, 245f, shade));
                pixels[y * size + x] = new Color32(cVal, cVal, cVal, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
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
}
