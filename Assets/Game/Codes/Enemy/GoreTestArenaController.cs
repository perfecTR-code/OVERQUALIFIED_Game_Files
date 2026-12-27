using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// İzole 26x26m Gore Test Laboratuvarı: Anında ışınlanma, 1x1m ölçü ızgaralı zemin,
/// boy cetvelli arka duvar, hareketsiz/T-Pose SWAT çağırma, Slow-Mo, sınırsız mermi
/// ve sıfır kaybolma (cesetler ve gore parçaları hiç silinmez) desteği sağlar.
/// </summary>
public class GoreTestArenaController : MonoBehaviour
{
    public static GoreTestArenaController Instance { get; private set; }

    public static bool IsPlayerInArena => Instance != null && Instance._inArena;
    public static bool IsArenaPersistenceActive => IsPlayerInArena;
    public static bool IsArenaInfiniteAmmoActive => IsPlayerInArena && Instance._infiniteAmmo;
    public static bool IsArenaSlowMoActive => IsPlayerInArena && Instance._slowMoActive;
    public static bool IsInstantDismemberActive => IsPlayerInArena && Instance._instantDismember;
    public static bool IsKeepDummyStandingActive => IsPlayerInArena && Instance._keepDummyStanding;
    public static bool IsPadTPoseMode => Instance != null && Instance._padTPoseMode;

    private static readonly Vector3 ArenaOrigin = new Vector3(0f, 320f, 0f);
    private const float ArenaSize = 26f;
    private const float WallHeight = 7f;
    private static readonly Vector3 SpawnPadLocalPos = new Vector3(0f, 0.03f, 9.6f);

    private GameObject _arenaRoot;
    private bool _inArena = false;
    private bool _infiniteAmmo = true;
    private bool _slowMoActive = false;
    private bool _instantDismember = true;
    private bool _keepDummyStanding = true;
    private bool _padTPoseMode = false;
    private GameObject _currentPadNpc;

    private Transform _savedPlayerTr;
    private Vector3 _savedPlayerPos;
    private Quaternion _savedPlayerRot;
    private bool _hasSavedPlayerPos = false;

    private readonly List<GameObject> _arenaEnemies = new List<GameObject>(24);

    public static GoreTestArenaController EnsureInstance()
    {
        if (Instance != null) return Instance;
        GoreTestArenaController existing = FindFirstObjectByType<GoreTestArenaController>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("_GoreTestArenaController");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<GoreTestArenaController>();
        return Instance;
    }

    private OnGuiRelay _guiRelay;
    private GUIStyle _hudStyle;
    private string _cachedHudText = "";
    private bool _lastHudTPose;
    private bool _lastHudStand;
    private bool _hasHudCache;
    private GameObject _cachedSwatPrefab;
    private readonly List<Material> _ownedMaterials = new List<Material>(8);
    private readonly List<Texture2D> _ownedTextures = new List<Texture2D>(4);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        _guiRelay = OnGuiRelay.Create(gameObject, DrawGuiInternal, false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            if (_slowMoActive)
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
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
            Instance = null;
        }
    }

    public void ToggleArena()
    {
        if (_inArena) ExitArena();
        else EnterArena();
    }

    public void EnterArena()
    {
        if (_inArena) return;

        EnsureArenaGeometry();
        GameObject playerGo = ResolvePlayerObject();
        if (playerGo == null) return;

        _savedPlayerTr = playerGo.transform;
        _savedPlayerPos = _savedPlayerTr.position;
        _savedPlayerRot = _savedPlayerTr.rotation;
        _hasSavedPlayerPos = true;

        _inArena = true;
        _infiniteAmmo = true;
        if (_arenaRoot != null) _arenaRoot.SetActive(true);
        if (_guiRelay != null) _guiRelay.SetActive(true);

        TeleportPlayer(ArenaOrigin + new Vector3(0f, 1.15f, 4.8f), Quaternion.identity);
        RespawnDummyOnPad(clearFloorPieces: false);
    }

    public void ExitArena()
    {
        if (!_inArena) return;

        SetSlowMo(false);
        ClearArena();
        _inArena = false;
        if (_arenaRoot != null) _arenaRoot.SetActive(false);
        if (_guiRelay != null) _guiRelay.SetActive(false);

        if (_hasSavedPlayerPos && _savedPlayerTr != null)
        {
            TeleportPlayer(_savedPlayerPos, _savedPlayerRot);
        }
    }

    public void SetSlowMo(bool enabled)
    {
        _slowMoActive = enabled;
        Time.timeScale = enabled ? 0.20f : 1.0f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;
    }

    public void SetInfiniteAmmo(bool enabled)
    {
        _infiniteAmmo = enabled;
    }

    public void SetInstantDismember(bool enabled)
    {
        _instantDismember = enabled;
    }

    public void SetKeepDummyStanding(bool enabled)
    {
        _keepDummyStanding = enabled;
        if (_currentPadNpc != null)
        {
            EnemyHealth eh = _currentPadNpc.GetComponent<EnemyHealth>();
            if (eh != null) eh.SetImmortal(_keepDummyStanding);
        }
    }

    public void SetPadTPoseMode(bool enabled)
    {
        _padTPoseMode = enabled;
        if (_inArena)
        {
            RespawnDummyOnPad(clearFloorPieces: false);
        }
    }

    public GameObject RespawnDummyOnPad(bool clearFloorPieces = false)
    {
        if (!_inArena) EnterArena();

        if (clearFloorPieces)
        {
            ClearArena();
        }
        else if (_currentPadNpc != null)
        {
            _arenaEnemies.Remove(_currentPadNpc);
            Destroy(_currentPadNpc);
            _currentPadNpc = null;
        }

        GameObject npc = SpawnSwatAtWorldPos(
            ArenaOrigin + SpawnPadLocalPos + new Vector3(0f, 0.01f, 0f),
            isDummy: true,
            tPose: _padTPoseMode,
            immortal: _keepDummyStanding);
        _currentPadNpc = npc;
        return npc;
    }

    public EnemyGoreSystem GetCurrentPadGore()
    {
        if (_currentPadNpc == null) return null;
        return _currentPadNpc.GetComponent<EnemyGoreSystem>();
    }

    private void Update()
    {
        if (!_inArena || Cursor.lockState != CursorLockMode.Locked) return;
        if (PauseMenuUI.IsPaused || EnemyAnimationControlUI.IsMenuOpen) return;

        if (Input.GetKeyDown(KeyCode.G))
        {
            RespawnDummyOnPad(clearFloorPieces: false);
        }
        else if (Input.GetKeyDown(KeyCode.H))
        {
            SetPadTPoseMode(!_padTPoseMode);
        }
        else if (Input.GetKeyDown(KeyCode.C))
        {
            RespawnDummyOnPad(clearFloorPieces: true);
        }
    }

    private void DrawGuiInternal()
    {
        if (!_inArena || PauseMenuUI.IsPaused || EnemyAnimationControlUI.IsMenuOpen) return;
        if (Event.current.type != EventType.Repaint) return;

        float barW = 790f;
        float barH = 30f;
        Rect barRect = new Rect((Screen.width - barW) * 0.5f, 10f, barW, barH);

        Color prevBg = GUI.backgroundColor;
        Color prevCol = GUI.color;
        GUI.color = new Color(0.06f, 0.08f, 0.12f, 0.84f);
        GUI.DrawTexture(barRect, Texture2D.whiteTexture);
        GUI.color = new Color(0.95f, 0.78f, 0.25f, 0.96f);

        if (_hudStyle == null)
        {
            _hudStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 12
            };
            _hudStyle.normal.textColor = new Color(0.95f, 0.96f, 0.98f, 1f);
        }

        if (!_hasHudCache || _lastHudTPose != _padTPoseMode || _lastHudStand != _keepDummyStanding)
        {
            _hasHudCache = true;
            _lastHudTPose = _padTPoseMode;
            _lastHudStand = _keepDummyStanding;
            string tPoseText = _padTPoseMode ? "AÇIK" : "Kapalı";
            string standText = _keepDummyStanding ? "Ayakta" : "Ölümlü";
            _cachedHudText = $"🏟️ GORE ARENA  |  [G] NPC Yenile  |  [H] T-Pose: {tPoseText}  |  [C] Temizle+Yenile  |  Manken: {standText}  |  [F4] Gore Haritası";
        }
        GUI.Label(barRect, _cachedHudText, _hudStyle);

        GUI.color = prevCol;
        GUI.backgroundColor = prevBg;
    }

    public GameObject SpawnSwat(bool isDummy, bool tPose, Vector3? offsetFromWallCenter = null)
    {
        if (!_inArena) EnterArena();

        Vector3 spawnPos;
        if (offsetFromWallCenter.HasValue)
        {
            spawnPos = ArenaOrigin + new Vector3(0f, 0.04f, SpawnPadLocalPos.z) + offsetFromWallCenter.Value;
        }
        else
        {
            GameObject pGo = ResolvePlayerObject();
            Vector3 fwd = pGo != null ? pGo.transform.forward : Vector3.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 pPos = pGo != null ? pGo.transform.position : ArenaOrigin;
            Vector3 raw = pPos + fwd * 4.5f;
            float half = ArenaSize * 0.5f - 2.0f;
            raw.x = Mathf.Clamp(raw.x, ArenaOrigin.x - half, ArenaOrigin.x + half);
            raw.z = Mathf.Clamp(raw.z, ArenaOrigin.z - half, ArenaOrigin.z + half);
            raw.y = ArenaOrigin.y + 0.02f;
            spawnPos = raw;
        }

        bool immortal = isDummy && _keepDummyStanding;
        return SpawnSwatAtWorldPos(spawnPos, isDummy, tPose, immortal);
    }

    private GameObject SpawnSwatAtWorldPos(Vector3 spawnPos, bool isDummy, bool tPose, bool immortal)
    {
        if (_cachedSwatPrefab == null)
        {
            _cachedSwatPrefab = Resources.Load<GameObject>("Enemies/SWAT_Shooter");
            if (_cachedSwatPrefab == null) _cachedSwatPrefab = Resources.Load<GameObject>("Enemies/SWAT_Rusher");
        }
        GameObject prefab = _cachedSwatPrefab;
        if (prefab == null) return null;

        Vector3 lookDir = Vector3.back;
        GameObject playerGo = ResolvePlayerObject();
        if (playerGo != null)
        {
            Vector3 d = playerGo.transform.position - spawnPos;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) lookDir = d.normalized;
        }

        GameObject enemy = Instantiate(prefab, spawnPos, Quaternion.LookRotation(lookDir));
        enemy.name = isDummy ? (tPose ? "GoreDummy_TPose" : "GoreDummy_Idle") : "GoreCombat_SWAT";
        _arenaEnemies.Add(enemy);

        if (isDummy)
        {
            EnemyAI ai = enemy.GetComponent<EnemyAI>();
            if (ai != null) ai.enabled = false;

            NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;

            Rigidbody rootRb = enemy.GetComponent<Rigidbody>();
            if (rootRb != null)
            {
                rootRb.isKinematic = true;
                rootRb.useGravity = false;
            }
        }

        if (immortal)
        {
            EnemyHealth eh = enemy.GetComponent<EnemyHealth>();
            if (eh != null) eh.SetImmortal(true);
        }

        if (tPose)
        {
            StartCoroutine(ApplyTPoseNextFrame(enemy));
        }

        return enemy;
    }

    public void SpawnSwatSquad(int count)
    {
        int n = Mathf.Clamp(count, 1, 6);
        float spacing = 2.0f;
        float startX = -((n - 1) * spacing) * 0.5f;
        for (int i = 0; i < n; i++)
        {
            SpawnSwat(isDummy: true, tPose: i % 2 == 1, offsetFromWallCenter: new Vector3(startX + i * spacing, 0f, 0f));
        }
    }

    public void ClearArena()
    {
        for (int i = _arenaEnemies.Count - 1; i >= 0; i--)
        {
            if (_arenaEnemies[i] != null)
            {
                Destroy(_arenaEnemies[i]);
            }
        }
        _arenaEnemies.Clear();
        _currentPadNpc = null;

        GorePhysicsPiece.DestroyAllActivePieces();

        EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
        if (blood != null)
        {
            blood.ClearAllDecals();
        }
    }

    private static IEnumerator ApplyTPoseNextFrame(GameObject enemy)
    {
        yield return null;
        if (enemy == null) yield break;

        Animator anim = enemy.GetComponentInChildren<Animator>(true);
        if (anim == null || !anim.isHuman) yield break;

        Transform spine = anim.GetBoneTransform(HumanBodyBones.Spine);
        Transform chest = anim.GetBoneTransform(HumanBodyBones.Chest);
        Transform head = anim.GetBoneTransform(HumanBodyBones.Head);
        Transform upperArmL = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        Transform lowerArmL = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        Transform upperArmR = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
        Transform lowerArmR = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
        Transform thighL = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        Transform thighR = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        Transform shinL = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        Transform shinR = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);

        anim.enabled = false;

        Quaternion rootRot = enemy.transform.rotation;
        Vector3 fwd = rootRot * Vector3.forward;
        Vector3 left = rootRot * Vector3.left;
        Vector3 right = rootRot * Vector3.right;
        Vector3 up = Vector3.up;

        if (spine != null) spine.rotation = Quaternion.LookRotation(fwd, up);
        if (chest != null) chest.rotation = Quaternion.LookRotation(fwd, up);
        if (head != null) head.rotation = Quaternion.LookRotation(fwd, up);

        // Kollari T-Pose seklinde yanlara ac
        if (upperArmL != null) upperArmL.localRotation = Quaternion.Euler(0f, 0f, 75f);
        if (lowerArmL != null) lowerArmL.localRotation = Quaternion.identity;
        if (upperArmR != null) upperArmR.localRotation = Quaternion.Euler(0f, 0f, -75f);
        if (lowerArmR != null) lowerArmR.localRotation = Quaternion.identity;

        // Bacaklari omuz genisliginde ac
        if (thighL != null) thighL.localRotation = Quaternion.Euler(0f, 0f, -6f);
        if (thighR != null) thighR.localRotation = Quaternion.Euler(0f, 0f, 6f);
        if (shinL != null) shinL.localRotation = Quaternion.identity;
        if (shinR != null) shinR.localRotation = Quaternion.identity;

        // Tum alt kemik yonleri degisince raycast sync'i tazele
        if (left != Vector3.zero && right != Vector3.zero)
        {
            Physics.SyncTransforms();
        }
    }

    private void EnsureArenaGeometry()
    {
        if (_arenaRoot != null) return;

        _arenaRoot = new GameObject("_GoreTestArenaStudio");
        DontDestroyOnLoad(_arenaRoot);
        _arenaRoot.transform.position = ArenaOrigin;

        Texture2D floorTex = BuildGridTexture();
        Texture2D wallTex = BuildRulerWallTexture();
        _ownedTextures.Add(floorTex);
        _ownedTextures.Add(wallTex);
        Material floorMat = CreateTexturedArenaMat(floorTex, "_GoreArenaFloorMat", 0.35f);
        Material wallMat = CreateTexturedArenaMat(wallTex, "_GoreArenaWallMat", 0.25f);
        Material plainWallMat = CreateSolidArenaMat(new Color(0.58f, 0.60f, 0.64f, 1f), "_GoreArenaSideMat", 0.20f);
        Material ceilingMat = CreateSolidArenaMat(new Color(0.28f, 0.30f, 0.34f, 1f), "_GoreArenaCeilMat", 0.15f);
        _ownedMaterials.Add(floorMat);
        _ownedMaterials.Add(wallMat);
        _ownedMaterials.Add(plainWallMat);
        _ownedMaterials.Add(ceilingMat);

        // Zemin (ust yuzey y = 0 yerel, 1m kalin BoxCollider ile asla icinden gecilmez)
        CreateStaticSlab("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(ArenaSize, 1.0f, ArenaSize), floorMat);
        CreateStaticSlab("Ceiling", new Vector3(0f, WallHeight + 0.5f, 0f), new Vector3(ArenaSize, 1.0f, ArenaSize), ceilingMat);

        // 4 Duvar (Arka +Z duvari boy cetvelli olcum duvari)
        float half = ArenaSize * 0.5f;
        CreateStaticSlab("Wall_BackRuler", new Vector3(0f, WallHeight * 0.5f, half + 0.5f), new Vector3(ArenaSize, WallHeight, 1.0f), wallMat);
        CreateStaticSlab("Wall_Front", new Vector3(0f, WallHeight * 0.5f, -half - 0.5f), new Vector3(ArenaSize, WallHeight, 1.0f), plainWallMat);
        CreateStaticSlab("Wall_Left", new Vector3(-half - 0.5f, WallHeight * 0.5f, 0f), new Vector3(1.0f, WallHeight, ArenaSize), plainWallMat);
        CreateStaticSlab("Wall_Right", new Vector3(half + 0.5f, WallHeight * 0.5f, 0f), new Vector3(1.0f, WallHeight, ArenaSize), plainWallMat);

        // Isaretli NPC Dogurma Platformu (_NpcSpawnPad)
        Texture2D padTex = BuildSpawnPadTexture();
        _ownedTextures.Add(padTex);
        Material padMat = CreateTexturedArenaMat(padTex, "_GoreArenaPadMat", 0.40f);
        _ownedMaterials.Add(padMat);
        CreateStaticSlab("_NpcSpawnPad", new Vector3(0f, 0.015f, SpawnPadLocalPos.z), new Vector3(1.9f, 0.03f, 1.9f), padMat);

        // Studyo aydinlatmasi (4 net tepe isigi)
        Vector3[] lightOffsets =
        {
            new Vector3(-5.5f, WallHeight - 0.9f, -5.5f),
            new Vector3(5.5f, WallHeight - 0.9f, -5.5f),
            new Vector3(-5.5f, WallHeight - 0.9f, 5.5f),
            new Vector3(5.5f, WallHeight - 0.9f, 5.5f)
        };
        for (int i = 0; i < lightOffsets.Length; i++)
        {
            GameObject lgo = new GameObject("StudioLight_" + i);
            lgo.transform.SetParent(_arenaRoot.transform, false);
            lgo.transform.localPosition = lightOffsets[i];
            Light lt = lgo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.range = 24f;
            lt.intensity = 2.6f;
            lt.color = new Color(1.0f, 0.98f, 0.95f, 1f);
            lt.shadows = LightShadows.Soft;
        }
    }

    private void CreateStaticSlab(string objName, Vector3 localPos, Vector3 size, Material mat)
    {
        GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slab.name = objName;
        slab.isStatic = true;
        slab.transform.SetParent(_arenaRoot.transform, false);
        slab.transform.localPosition = localPos;
        slab.transform.localScale = size;
        Renderer r = slab.GetComponent<Renderer>();
        if (r != null && mat != null)
        {
            r.sharedMaterial = mat;
        }
    }

    private static Texture2D BuildGridTexture()
    {
        const int res = 512;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, true)
        {
            name = "_ArenaFloorGridTex",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear
        };

        Color32 baseCol = new Color32(138, 142, 148, 255);
        Color32 subLine = new Color32(122, 126, 132, 255);
        Color32 majorLine = new Color32(72, 76, 84, 255);

        Color32[] pixels = new Color32[res * res];
        int stepMajor = res; // 1x1m uv tiling below
        int stepSub = res / 2;

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                bool isMaj = (x < 8 || y < 8 || x >= stepMajor - 8 || y >= stepMajor - 8);
                bool isSub = (Mathf.Abs(x - stepSub) < 3 || Mathf.Abs(y - stepSub) < 3);
                pixels[y * res + x] = isMaj ? majorLine : (isSub ? subLine : baseCol);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D BuildRulerWallTexture()
    {
        const int res = 512;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, true)
        {
            name = "_ArenaRulerWallTex",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color32 bg = new Color32(198, 202, 208, 255);
        Color32 lineDark = new Color32(60, 64, 72, 255);
        Color32 lineRed = new Color32(180, 42, 42, 255);

        // WallHeight = 7m; 0.5m, 1.0m, 1.5m, 1.8m yatay olcu cizgileri
        float[] heights = { 0.5f, 1.0f, 1.5f, 1.8f, 2.5f };
        int[] lineY = new int[heights.Length];
        for (int i = 0; i < heights.Length; i++)
        {
            lineY[i] = Mathf.RoundToInt((heights[i] / WallHeight) * res);
        }

        Color32[] pixels = new Color32[res * res];
        for (int y = 0; y < res; y++)
        {
            bool drawRed = Mathf.Abs(y - lineY[3]) <= 2; // 1.8m insan boyu cizgisi
            bool drawDark = false;
            if (!drawRed)
            {
                for (int k = 0; k < lineY.Length; k++)
                {
                    if (Mathf.Abs(y - lineY[k]) <= 2) { drawDark = true; break; }
                }
            }
            Color32 rowCol = drawRed ? lineRed : (drawDark ? lineDark : bg);
            for (int x = 0; x < res; x++)
            {
                pixels[y * res + x] = rowCol;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D BuildSpawnPadTexture()
    {
        const int res = 256;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, true)
        {
            name = "_ArenaSpawnPadTex",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color32 inner = new Color32(44, 48, 56, 255);
        Color32 borderA = new Color32(235, 165, 25, 255);
        Color32 borderB = new Color32(28, 30, 34, 255);
        Color32 cross = new Color32(235, 165, 25, 255);

        Color32[] pixels = new Color32[res * res];
        int half = res / 2;
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                bool isBorder = (x < 18 || y < 18 || x >= res - 18 || y >= res - 18);
                bool isCross = (Mathf.Abs(x - half) < 3 && Mathf.Abs(y - half) < 40)
                            || (Mathf.Abs(y - half) < 3 && Mathf.Abs(x - half) < 40);
                if (isBorder)
                {
                    bool stripe = (((x + y) / 16) % 2) == 0;
                    pixels[y * res + x] = stripe ? borderA : borderB;
                }
                else
                {
                    pixels[y * res + x] = isCross ? cross : inner;
                }
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Material CreateTexturedArenaMat(Texture2D tex, string name, float smoothness)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        Material mat = new Material(sh) { name = name };
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (name == "_GoreArenaFloorMat")
        {
            mat.mainTextureScale = new Vector2(ArenaSize, ArenaSize);
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", new Vector2(ArenaSize, ArenaSize));
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }

    private static Material CreateSolidArenaMat(Color col, string name, float smoothness)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        Material mat = new Material(sh) { name = name };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }

    private static GameObject ResolvePlayerObject()
    {
        if (Player1.Instance != null) return Player1.Instance.gameObject;
        return GameObject.Find("Character");
    }

    private static void TeleportPlayer(Vector3 pos, Quaternion rot)
    {
        GameObject playerGo = ResolvePlayerObject();
        if (playerGo == null) return;

        CharacterController cc = playerGo.GetComponent<CharacterController>();
        bool hadCc = cc != null && cc.enabled;
        if (hadCc) cc.enabled = false;

        Rigidbody rb = playerGo.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = pos;
            rb.rotation = rot;
        }

        playerGo.transform.SetPositionAndRotation(pos, rot);
        if (hadCc) cc.enabled = true;
        Physics.SyncTransforms();
    }
}
