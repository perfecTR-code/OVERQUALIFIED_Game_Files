using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Oyun İçi Düşman Arena Test Menüsü [F7].
/// Model/animasyon gelmeden önce veya gerçek prefab'lar bağlandığında tek tuşla
/// Rusher, Shooter ve Skirmisher düşmanları sahneye indirip test etmeyi sağlar.
/// </summary>
[DisallowMultipleComponent]
public class EnemyArenaSpawnerUI : MonoBehaviour
{
    public static EnemyArenaSpawnerUI Instance { get; private set; }
    public static bool IsMenuOpen => (Instance != null && Instance._showMenu) || EnemyAnimationControlUI.IsMenuOpen;

    [Header("=== MENÜ KONTROLÜ (F7) ===")]
    [Tooltip("Düşman test spawner menüsünü açma/kapatma tuşu")]
    public KeyCode menuToggleKey = KeyCode.F7;
    public bool enableInGameMenu = true;

    [Header("=== ÖZEL DÜŞMAN PREFAB'LARI (OPSİYONEL) ===")]
    [Tooltip("Boş bırakılırsa hazır görsel placeholder Rusher üretilir; model hazır olunca prefab'ını buraya sürükle")]
    public GameObject customRusherPrefab;
    [Tooltip("Boş bırakılırsa hazır görsel placeholder Shooter üretilir")]
    public GameObject customShooterPrefab;
    [Tooltip("Boş bırakılırsa hazır görsel placeholder Skirmisher üretilir")]
    public GameObject customSkirmisherPrefab;

    [Header("=== DOĞMA MESAFELERİ ===")]
    public float spawnMinDistance = 10f;
    public float spawnMaxDistance = 20f;

    private bool _showMenu = false;
    private Rect _windowRect = new Rect(20, 20, 340, 425);
    private string _statusMessage = "";
    private float _statusTimer = 0f;

    private Material _rusherMat;
    private Material _shooterMat;
    private Material _skirmisherMat;
    private Material _armorDarkMat;
    private Material _visorGlowMat;

    private readonly RaycastHit[] _groundHitBuffer = new RaycastHit[12];
    private readonly Collider[] _overlapBuffer = new Collider[8];
    private OnGuiRelay _guiRelay;
    private bool _prefabsLoaded;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        _guiRelay = OnGuiRelay.Create(gameObject, DrawGuiInternal, true);
    }

    private void AutoLoadDefaultEnemyPrefabs()
    {
        if (_prefabsLoaded) return;
        _prefabsLoaded = true;
        if (customRusherPrefab == null) customRusherPrefab = Resources.Load<GameObject>("Enemies/SWAT_Rusher");
        if (customShooterPrefab == null) customShooterPrefab = Resources.Load<GameObject>("Enemies/SWAT_Shooter");
        if (customSkirmisherPrefab == null) customSkirmisherPrefab = Resources.Load<GameObject>("Enemies/SWAT_Skirmisher");
    }

    private void OnDestroy()
    {
        DestroyMat(ref _rusherMat);
        DestroyMat(ref _shooterMat);
        DestroyMat(ref _skirmisherMat);
        DestroyMat(ref _armorDarkMat);
        DestroyMat(ref _visorGlowMat);

        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (_statusTimer > 0f)
        {
            _statusTimer = Mathf.Max(0f, _statusTimer - Time.unscaledDeltaTime);
        }

        if (Player1.Instance != null && Player1.Instance.IsDead)
        {
            if (_showMenu) SetMenuVisible(false);
            return;
        }

        if (enableInGameMenu && Input.GetKeyDown(menuToggleKey))
        {
            SetMenuVisible(!_showMenu);
        }
    }

    private void SetMenuVisible(bool visible)
    {
        _showMenu = visible;
        if (_guiRelay != null) _guiRelay.SetActive(_showMenu && enableInGameMenu);
        if (_showMenu)
        {
            AutoLoadDefaultEnemyPrefabs();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!WeaponSwaySystem.IsMenuOpen
                 && !WeaponVFXManager.IsMenuOpen
                 && !RifleAnimationTweakUI.IsMenuOpen
                 && !AudioTweakUI.IsMenuOpen
                 && !EnemyAnimationControlUI.IsMenuOpen
                 && (Player1.Instance == null || !Player1.Instance.IsDead))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public bool SpawnEnemy(EnemyArchetype archetype, bool wideAngle = false)
    {
        AutoLoadDefaultEnemyPrefabs();
        EnemyCombatManager mgr = EnemyCombatManager.Instance;
        if (mgr != null && !mgr.HasAttemptedBake)
        {
            mgr.EnsureNavMeshBaked();
        }

        if (!FindClearSpawnPoint(wideAngle, out Vector3 spawnPos))
        {
            SetStatus("Uygun boş zemin bulunamadı!", 2.5f);
            return false;
        }

        Transform playerTr = Player1.Instance != null ? Player1.Instance.transform : transform;
        Vector3 toPlayer = playerTr.position - spawnPos;
        toPlayer.y = 0f;
        Quaternion spawnRot = toPlayer.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toPlayer) : Quaternion.identity;

        GameObject customPrefab = archetype switch
        {
            EnemyArchetype.Rusher => customRusherPrefab,
            EnemyArchetype.Shooter => customShooterPrefab,
            EnemyArchetype.Skirmisher => customSkirmisherPrefab,
            _ => null
        };

        GameObject enemyGo = customPrefab != null
            ? Instantiate(customPrefab, spawnPos, spawnRot)
            : CreatePlaceholderEnemy(archetype, spawnPos, spawnRot);

        NavMeshModifier mod = enemyGo.GetComponent<NavMeshModifier>();
        if (mod == null) mod = enemyGo.AddComponent<NavMeshModifier>();
        mod.overrideArea = false;
        mod.ignoreFromBuild = true;

        NavMeshAgent agent = enemyGo.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled && mgr != null && mgr.IsNavMeshReady)
        {
            agent.Warp(spawnPos);
        }

        EnemyAI ai = enemyGo.GetComponent<EnemyAI>();
        if (ai != null)
        {
            ai.ApplyArchetypePreset(archetype);
            ai.AlertToPosition(playerTr.position);
        }
        EnemyAnimationControlUI.Instance?.ApplySettingsToEnemy(enemyGo);

        SetStatus($"{archetype} sahneye indi!", 1.8f);
        return true;
    }

    public void SpawnMixedWave()
    {
        int spawned = 0;
        if (SpawnEnemy(EnemyArchetype.Rusher, wideAngle: false)) spawned++;
        if (SpawnEnemy(EnemyArchetype.Rusher, wideAngle: true)) spawned++;
        if (SpawnEnemy(EnemyArchetype.Shooter, wideAngle: false)) spawned++;
        if (SpawnEnemy(EnemyArchetype.Shooter, wideAngle: true)) spawned++;
        if (SpawnEnemy(EnemyArchetype.Skirmisher, wideAngle: true)) spawned++;

        SetStatus(spawned > 0 ? $"{spawned} düşmanlı dalga başlatıldı!" : "Dalga doğuracak boş alan bulunamadı!", 2.2f);
    }

    private GameObject CreatePlaceholderEnemy(EnemyArchetype archetype, Vector3 pos, Quaternion rot)
    {
        GameObject root = new GameObject($"Enemy_{archetype}");
        root.tag = "Enemy";
        root.transform.SetPositionAndRotation(pos, rot);

        NavMeshModifier mod = root.AddComponent<NavMeshModifier>();
        mod.overrideArea = false;
        mod.ignoreFromBuild = true;

        NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.48f;
        agent.height = 1.95f;
        agent.baseOffset = 0f;
        agent.acceleration = 30f;
        agent.angularSpeed = 420f;
        agent.stoppingDistance = 0.5f;
        agent.autoBraking = true;

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 70f;
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        EnemyHealth health = root.AddComponent<EnemyHealth>();
        EnemyVisualBridge visual = root.AddComponent<EnemyVisualBridge>();
        EnemyAI ai = root.AddComponent<EnemyAI>();

        EnsureMaterials();
        Material primaryMat = archetype switch
        {
            EnemyArchetype.Rusher => _rusherMat,
            EnemyArchetype.Shooter => _shooterMat,
            EnemyArchetype.Skirmisher => _skirmisherMat,
            _ => _rusherMat
        };

        GameObject visualRoot = new GameObject("VisualRoot");
        visualRoot.transform.SetParent(root.transform, false);

        // Gövde (1x Hasar Hitbox)
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.tag = "Enemy";
        body.transform.SetParent(visualRoot.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.90f, 0f);
        body.transform.localScale = new Vector3(0.76f, 0.68f, 0.76f);
        ApplyMaterial(body, primaryMat);
        EnemyHitbox bodyHitbox = body.AddComponent<EnemyHitbox>();
        bodyHitbox.owner = health;
        bodyHitbox.damageMultiplier = 1.0f;
        bodyHitbox.isHeadshot = false;

        // Zırh Göğüs Plakası (görsel silhouette)
        GameObject chest = GameObject.CreatePrimitive(PrimitiveType.Cube);
        chest.name = "ChestArmor";
        chest.transform.SetParent(visualRoot.transform, false);
        chest.transform.localPosition = new Vector3(0f, 1.18f, 0.06f);
        chest.transform.localScale = new Vector3(0.62f, 0.46f, 0.44f);
        Destroy(chest.GetComponent<Collider>());
        ApplyMaterial(chest, _armorDarkMat);

        // Kafa (2x Headshot Hitbox)
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.tag = "Enemy";
        head.transform.SetParent(visualRoot.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.72f, 0f);
        head.transform.localScale = new Vector3(0.46f, 0.46f, 0.46f);
        ApplyMaterial(head, _armorDarkMat);
        EnemyHitbox headHitbox = head.AddComponent<EnemyHitbox>();
        headHitbox.owner = health;
        headHitbox.damageMultiplier = 2.0f;
        headHitbox.isHeadshot = true;

        // Parlayan Vizör (Saldırı öncesi Telegraph parlaması burada yanar)
        GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visor.name = "Visor";
        visor.transform.SetParent(head.transform, false);
        visor.transform.localPosition = new Vector3(0f, 0.05f, 0.36f);
        visor.transform.localScale = new Vector3(0.76f, 0.28f, 0.40f);
        Destroy(visor.GetComponent<Collider>());
        ApplyMaterial(visor, _visorGlowMat);

        // Arketipe göre silüet ayrımı (Rusher: Çift Bıçak Kol, Shooter/Skirmisher: Namlu & Muzzle)
        if (archetype == EnemyArchetype.Rusher)
        {
            CreateDecorativeLimb("BladeR", visualRoot.transform, new Vector3(0.45f, 1.15f, 0.34f), new Vector3(0.12f, 0.14f, 0.72f), _armorDarkMat);
            CreateDecorativeLimb("BladeL", visualRoot.transform, new Vector3(-0.45f, 1.15f, 0.34f), new Vector3(0.12f, 0.14f, 0.72f), _armorDarkMat);
        }
        else
        {
            CreateDecorativeLimb("WeaponBarrel", visualRoot.transform, new Vector3(0.42f, 1.24f, 0.42f), new Vector3(0.14f, 0.14f, 0.78f), _armorDarkMat);
            GameObject muzzle = new GameObject("FireMuzzle");
            muzzle.transform.SetParent(visualRoot.transform, false);
            muzzle.transform.localPosition = new Vector3(0.42f, 1.24f, 0.86f);
            ai.fireMuzzle = muzzle.transform;
        }

        ai.eyePoint = head.transform;
        visual.RefreshVisualSetup(null, visor.GetComponent<Renderer>());
        return root;
    }

    private static void CreateDecorativeLimb(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        Destroy(go.GetComponent<Collider>());
        ApplyMaterial(go, mat);
    }

    private bool FindClearSpawnPoint(bool wideAngle, out Vector3 result)
    {
        Transform playerTr = Player1.Instance != null ? Player1.Instance.transform : transform;
        Vector3 forward = playerTr.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.Normalize();

        float maxAngle = wideAngle ? 165f : 65f;

        for (int attempt = 0; attempt < 16; attempt++)
        {
            float angle = Random.Range(-maxAngle, maxAngle);
            float dist = Random.Range(spawnMinDistance, spawnMaxDistance);
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * forward;
            Vector3 candidate = playerTr.position + dir * dist;

            if (TryProjectToGround(candidate, playerTr, out Vector3 groundPos))
            {
                if (NavMesh.SamplePosition(groundPos, out NavMeshHit navHit, 4.0f, NavMesh.AllAreas))
                {
                    groundPos = navHit.position;
                }

                if (IsSpaceClear(groundPos + Vector3.up * 1.0f, playerTr))
                {
                    result = groundPos;
                    return true;
                }
            }
        }

        result = playerTr.position + forward * Mathf.Max(6f, spawnMinDistance);
        return false;
    }

    private bool TryProjectToGround(Vector3 probeXZ, Transform playerTr, out Vector3 groundPos)
    {
        Vector3 origin = new Vector3(probeXZ.x, playerTr.position.y + 1.6f, probeXZ.z);
        int hits = Physics.RaycastNonAlloc(origin, Vector3.down, _groundHitBuffer, 18f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        Vector3 bestPoint = Vector3.zero;
        bool found = false;

        for (int i = 0; i < hits; i++)
        {
            RaycastHit hit = _groundHitBuffer[i];
            if (hit.collider == null || hit.collider.transform == playerTr || hit.collider.transform.IsChildOf(playerTr))
                continue;

            if (hit.normal.y > 0.5f && hit.distance < closestDist)
            {
                closestDist = hit.distance;
                bestPoint = hit.point;
                found = true;
            }
        }

        groundPos = bestPoint;
        return found;
    }

    private bool IsSpaceClear(Vector3 centerPos, Transform playerTr)
    {
        int hits = Physics.OverlapSphereNonAlloc(centerPos, 0.55f, _overlapBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits; i++)
        {
            Collider c = _overlapBuffer[i];
            if (c == null) continue;
            if (c.transform == playerTr || c.transform.IsChildOf(playerTr)) continue;
            return false;
        }
        return true;
    }

    private void DrawGuiInternal()
    {
        if (!_showMenu || !enableInGameMenu) return;

        float maxH = Mathf.Max(280f, Screen.height - 40f);
        float maxW = Mathf.Max(300f, Screen.width - 40f);
        _windowRect.width = Mathf.Min(340f, maxW);
        _windowRect.height = Mathf.Min(428f, maxH);
        _windowRect.x = Mathf.Clamp(_windowRect.x, 10f, Mathf.Max(10f, Screen.width - _windowRect.width - 10f));
        _windowRect.y = Mathf.Clamp(_windowRect.y, 10f, Mathf.Max(10f, Screen.height - _windowRect.height - 10f));

        GUI.backgroundColor = new Color(0.11f, 0.13f, 0.17f, 0.96f);
        _windowRect = GUI.Window(996, _windowRect, DrawWindow, "🎯 DÜŞMAN ARENA TEST MERKEZİ [F7]");
    }

    private void DrawWindow(int id)
    {
        GUILayout.Space(6);

        EnemyCombatManager mgr = EnemyCombatManager.Instance;
        int count = mgr != null ? mgr.ActiveCount : 0;
        string navStatus = (mgr != null && mgr.IsNavMeshReady) ? "<color=#55FF88>Hazır</color>" : "<color=#FFAA44>Yedek Sürüş (Bake Yok)</color>";

        GUILayout.Label($"<b>Aktif Düşman:</b> {count}   |   <b>NavMesh:</b> {navStatus}");
        GUILayout.Space(6);

        GUI.backgroundColor = new Color(0.88f, 0.25f, 0.25f);
        if (GUILayout.Button("🗡️ + Rusher (Üstüne Koşan / Yakın Dövüş)", GUILayout.Height(30)))
        {
            SpawnEnemy(EnemyArchetype.Rusher);
        }

        GUI.backgroundColor = new Color(0.92f, 0.56f, 0.18f);
        if (GUILayout.Button("🔫 + Shooter (Mesafeci / Strafe + Mermi)", GUILayout.Height(30)))
        {
            SpawnEnemy(EnemyArchetype.Shooter);
        }

        GUI.backgroundColor = new Color(0.68f, 0.34f, 0.95f);
        if (GUILayout.Button("⚡ + Skirmisher (Hızlı Dash + 3'lü Seri Atış)", GUILayout.Height(30)))
        {
            SpawnEnemy(EnemyArchetype.Skirmisher);
        }

        GUILayout.Space(6);
        GUI.backgroundColor = new Color(0.24f, 0.72f, 0.92f);
        if (GUILayout.Button("🌊 5'li Karma Dalga Başlat", GUILayout.Height(34)))
        {
            SpawnMixedWave();
        }

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.38f, 0.80f, 0.48f);
        if (GUILayout.Button("🧭 NavMesh Bake", GUILayout.Height(28)))
        {
            bool ok = mgr != null && mgr.EnsureNavMeshBaked(forceRebake: true);
            SetStatus(ok ? "NavMesh başarıyla bake edildi!" : "NavMesh alanı üretilemedi (zemini kontrol et).", 2.4f);
        }

        GUI.backgroundColor = new Color(0.65f, 0.32f, 0.32f);
        if (GUILayout.Button("🧹 Hepsini Temizle", GUILayout.Height(28)))
        {
            mgr?.ClearAllEnemies();
            SetStatus("Tüm düşmanlar temizlendi.", 1.8f);
        }
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.32f, 0.65f, 0.85f);
        if (GUILayout.Button("❤️ Can + Slow-Mo Doldur", GUILayout.Height(28)))
        {
            Player1.Instance?.Heal(999f);
            SlowMotionController.Instance?.AddEnergy(999f);
            SetStatus("Can ve Odak Enerjisi dolduruldu!", 1.8f);
        }

        bool godMode = Player1.Instance != null && Player1.Instance.infiniteHealth;
        GUI.backgroundColor = godMode ? new Color(0.24f, 0.78f, 0.42f) : new Color(0.45f, 0.48f, 0.54f);
        if (GUILayout.Button(godMode ? "🛡️ Sonsuz Can: AÇIK" : "🛡️ Sonsuz Can: KAPALI", GUILayout.Height(28)))
        {
            if (Player1.Instance != null)
            {
                bool next = !Player1.Instance.infiniteHealth;
                Player1.Instance.SetInfiniteHealth(next);
                SetStatus(next ? "Sonsuz Can (Ölümsüzlük) AÇILDI!" : "Sonsuz Can kapatıldı.", 1.8f);
            }
        }
        GUILayout.EndHorizontal();

        bool botsImmortal = EnemyAnimationControlUI.AreEnemiesImmortal;
        GUI.backgroundColor = botsImmortal ? new Color(0.24f, 0.78f, 0.42f) : new Color(0.45f, 0.48f, 0.54f);
        if (GUILayout.Button(botsImmortal ? "🤖 Botlar Ölümsüz: AÇIK" : "🤖 Botlar Ölümsüz: KAPALI", GUILayout.Height(28)))
        {
            bool next = !botsImmortal;
            EnemyAnimationControlUI.SetEnemiesImmortal(next);
            SetStatus(next ? "Tüm botlar ÖLÜMSÜZ yapıldı!" : "Bot ölümsüzlüğü kapatıldı.", 1.8f);
        }

        GUI.backgroundColor = new Color(0.90f, 0.62f, 0.24f);
        if (GUILayout.Button("🎛️ Animasyon & Sınır Kontrolü [F4]", GUILayout.Height(30)))
        {
            SetMenuVisible(false);
            EnemyAnimationControlUI.OpenMenu();
        }

        if (_statusTimer > 0f && !string.IsNullOrEmpty(_statusMessage))
        {
            GUILayout.Space(4);
            GUI.color = new Color(0.55f, 0.96f, 0.62f);
            GUILayout.Label($"<b>{_statusMessage}</b>");
            GUI.color = Color.white;
        }

        GUILayout.FlexibleSpace();
        GUI.backgroundColor = Color.white;
        if (GUILayout.Button("KAPAT [F7]", GUILayout.Height(28)))
        {
            SetMenuVisible(false);
        }

        GUI.DragWindow(new Rect(0, 0, 10000, 24));
    }

    private void SetStatus(string msg, float dur)
    {
        _statusMessage = msg;
        _statusTimer = dur;
    }

    private void EnsureMaterials()
    {
        if (_rusherMat != null) return;

        _rusherMat = CreateSolidMaterial("EnemyMat_Rusher", new Color(0.78f, 0.14f, 0.16f));
        _shooterMat = CreateSolidMaterial("EnemyMat_Shooter", new Color(0.86f, 0.48f, 0.10f));
        _skirmisherMat = CreateSolidMaterial("EnemyMat_Skirmisher", new Color(0.55f, 0.18f, 0.82f));
        _armorDarkMat = CreateSolidMaterial("EnemyMat_ArmorDark", new Color(0.16f, 0.18f, 0.22f));
        _visorGlowMat = CreateSolidMaterial("EnemyMat_Visor", new Color(0.95f, 0.26f, 0.22f), emission: true);
    }

    private static Material CreateSolidMaterial(string matName, Color col, bool emission = false)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                        ?? Shader.Find("Standard")
                        ?? Shader.Find("Sprites/Default");
        if (shader == null) return null;

        Material mat = new Material(shader)
        {
            name = matName,
            hideFlags = HideFlags.DontSave
        };
        mat.SetColor("_BaseColor", col);
        mat.SetColor("_Color", col);
        if (emission)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", col * 1.6f);
        }
        return mat;
    }

    private static void ApplyMaterial(GameObject go, Material mat)
    {
        if (mat == null) return;
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
    }

    private static void DestroyMat(ref Material mat)
    {
        if (mat != null)
        {
            Destroy(mat);
            mat = null;
        }
    }
}
