using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 2 Bölgeli Prototip Yöneticisi:
/// - Bölge 1 (CombatArena): Dalga dalga (Wave) SWAT botları gelir, öldükçe yenisi iner;
///   ölürsen [R] ile anında restart atar.
/// - Bölge 2 (ParkourAndTestHall): Çatışma yoktur; Parkur alanları (Wall-Run, Wall-Jump, Slide)
///   ve [F4] -> 🎯 Silah & Poz ile her animasyonu tetiklenebilen 1 adet sabit test botu bulunur.
/// </summary>
[DisallowMultipleComponent]
public class PrototypeArenaManager : MonoBehaviour
{
    public enum ArenaZone
    {
        CombatArena = 0,
        ParkourAndTestHall = 1
    }

    public static PrototypeArenaManager Instance { get; private set; }

    [Header("=== BÖLGE SPAWN NOKTALARI ===")]
    public Transform combatPlayerSpawn;
    public Transform parkourPlayerSpawn;
    public Transform[] combatEnemySpawnPoints;

    [Header("=== BÖLGE 2 SABİT ANİMASYON TEST BOTU ===")]
    public EnemyAI studioDummyBot;
    public Transform dummyStagePoint;

    [Header("=== SWAT PREFAB'LARI ===")]
    public GameObject rusherPrefab;
    public GameObject shooterPrefab;
    public GameObject skirmisherPrefab;

    [Header("=== DALGA DÖNGÜSÜ ===")]
    public float interWaveDelay = 2.6f;
    public float waveClearHealAmount = 30f;

    public ArenaZone CurrentZone => _currentZone;

    private ArenaZone _currentZone = ArenaZone.CombatArena;
    private int _currentWave = 0;
    private int _totalKills = 0;
    private float _combatTimer = 0f;
    private bool _waitingNextWave = false;
    private float _nextWaveCountdown = 0f;

    private readonly List<EnemyHealth> _waveEnemies = new List<EnemyHealth>(16);
    private Coroutine _waveSpawnCoroutine;
    private string _zoneBanner = "";
    private float _zoneBannerTimer = 0f;
    private GUIStyle _hudBoxStyle;
    private GUIStyle _bannerStyle;
    private OnGuiRelay _guiRelay;
    private int _lastHudWave = -1;
    private int _lastHudKills = -1;
    private int _lastHudRemaining = -1;
    private int _lastHudSecs = -1;
    private int _lastHudCountdownTenths = -1;
    private bool _lastHudWaiting;
    private string _cachedCombatHud = "";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        LoadDefaultPrefabsIfMissing();
        _guiRelay = OnGuiRelay.Create(gameObject, DrawGuiInternal, false);
        _guiRelay.SetActive(true);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        SetupStudioDummyBot();
        _currentZone = ArenaZone.CombatArena;
        _currentWave = 0;
        _totalKills = 0;
        _combatTimer = 0f;
        StartNextWave();
    }

    private void LoadDefaultPrefabsIfMissing()
    {
        if (rusherPrefab == null) rusherPrefab = Resources.Load<GameObject>("Enemies/SWAT_Rusher");
        if (shooterPrefab == null) shooterPrefab = Resources.Load<GameObject>("Enemies/SWAT_Shooter");
        if (skirmisherPrefab == null) skirmisherPrefab = Resources.Load<GameObject>("Enemies/SWAT_Skirmisher");
    }

    private void SetupStudioDummyBot()
    {
        if (studioDummyBot == null) return;

        if (dummyStagePoint != null)
        {
            studioDummyBot.transform.SetPositionAndRotation(dummyStagePoint.position, dummyStagePoint.rotation);
        }

        EnemyHealth h = studioDummyBot.GetComponent<EnemyHealth>();
        if (h != null)
        {
            h.SetImmortal(true);
        }

        studioDummyBot.SetPoseStudioFrozen(true);
        EnemyVisualBridge visual = studioDummyBot.GetComponent<EnemyVisualBridge>();
        if (visual != null)
        {
            visual.PlayStudioPose(studioDummyBot.archetype == EnemyArchetype.Rusher ? "idle_neutral" : "rifle_aim");
        }
    }

    public bool IsStudioDummy(GameObject enemyGo)
    {
        return studioDummyBot != null && enemyGo == studioDummyBot.gameObject;
    }

    private void Update()
    {
        if (_zoneBannerTimer > 0f)
        {
            _zoneBannerTimer = Mathf.Max(0f, _zoneBannerTimer - Time.unscaledDeltaTime);
        }

        if (_currentZone == ArenaZone.CombatArena)
        {
            if (Player1.Instance == null || !Player1.Instance.IsDead)
            {
                _combatTimer += Time.deltaTime;
            }

            PruneDeadWaveEnemies();

            if (_waitingNextWave)
            {
                _nextWaveCountdown -= Time.deltaTime;
                if (_nextWaveCountdown <= 0f)
                {
                    _waitingNextWave = false;
                    StartNextWave();
                }
            }
            else if (_waveEnemies.Count == 0 && _currentWave > 0)
            {
                _waitingNextWave = true;
                _nextWaveCountdown = interWaveDelay;
                Player1.Instance?.Heal(waveClearHealAmount);
                SlowMotionController.Instance?.AddEnergy(45f);
                ShowZoneBanner($"DALGA {_currentWave} TEMİZLENDİ!", 1.8f);
            }
        }
    }

    private void PruneDeadWaveEnemies()
    {
        for (int i = _waveEnemies.Count - 1; i >= 0; i--)
        {
            EnemyHealth eh = _waveEnemies[i];
            if (eh == null)
            {
                _waveEnemies.RemoveAt(i);
                continue;
            }
            if (eh.IsDead)
            {
                _totalKills++;
                _waveEnemies.RemoveAt(i);
            }
        }
    }

    private void StartNextWave()
    {
        _currentWave++;
        int count = Mathf.Clamp(2 + _currentWave, 3, 7);

        if (_waveSpawnCoroutine != null)
        {
            StopCoroutine(_waveSpawnCoroutine);
        }
        _waveSpawnCoroutine = StartCoroutine(SpawnWaveSpreadRoutine(count));
        ShowZoneBanner($"DALGA {_currentWave} BAŞLADI ({count} BOT)", 2.0f);
    }

    private System.Collections.IEnumerator SpawnWaveSpreadRoutine(int count)
    {
        EnemyArchetype[] pool =
        {
            EnemyArchetype.Rusher,
            EnemyArchetype.Shooter,
            EnemyArchetype.Skirmisher,
            EnemyArchetype.Shooter,
            EnemyArchetype.Rusher,
            EnemyArchetype.Skirmisher,
            EnemyArchetype.Shooter
        };

        for (int i = 0; i < count; i++)
        {
            if (_currentZone != ArenaZone.CombatArena)
            {
                _waveSpawnCoroutine = null;
                yield break;
            }

            EnemyArchetype arch = pool[i % pool.Length];
            Transform sp = GetSpawnPointForIndex(i);
            Vector3 pos = sp != null ? sp.position : (combatPlayerSpawn != null ? combatPlayerSpawn.position + Vector3.forward * 14f : Vector3.forward * 10f);

            // Birden fazla bot üst üste doğmasın diye ufak halka ofseti
            if (combatEnemySpawnPoints != null && combatEnemySpawnPoints.Length > 0 && i >= combatEnemySpawnPoints.Length)
            {
                float ang = i * 1.4f;
                pos += new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 2.2f;
            }

            SpawnWaveEnemy(arch, pos);
            if (i < count - 1) yield return null;
        }
        _waveSpawnCoroutine = null;
    }

    private Transform GetSpawnPointForIndex(int index)
    {
        if (combatEnemySpawnPoints == null || combatEnemySpawnPoints.Length == 0) return null;
        return combatEnemySpawnPoints[index % combatEnemySpawnPoints.Length];
    }

    private void SpawnWaveEnemy(EnemyArchetype arch, Vector3 rawPos)
    {
        GameObject prefab = arch switch
        {
            EnemyArchetype.Rusher => rusherPrefab,
            EnemyArchetype.Shooter => shooterPrefab,
            EnemyArchetype.Skirmisher => skirmisherPrefab,
            _ => shooterPrefab
        };
        if (prefab == null) return;

        Vector3 spawnPos = rawPos;
        if (NavMesh.SamplePosition(rawPos, out NavMeshHit hit, 4.0f, NavMesh.AllAreas))
        {
            spawnPos = hit.position;
        }

        Transform playerTr = Player1.Instance != null ? Player1.Instance.transform : null;
        Vector3 lookDir = playerTr != null ? (playerTr.position - spawnPos) : -Vector3.forward;
        lookDir.y = 0f;
        Quaternion rot = lookDir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(lookDir) : Quaternion.identity;

        GameObject go = Instantiate(prefab, spawnPos, rot);

        NavMeshModifier mod = go.GetComponent<NavMeshModifier>();
        if (mod == null) mod = go.AddComponent<NavMeshModifier>();
        mod.overrideArea = false;
        mod.ignoreFromBuild = true;

        NavMeshAgent agent = go.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.Warp(spawnPos);
        }

        EnemyAI ai = go.GetComponent<EnemyAI>();
        if (ai != null)
        {
            ai.ApplyArchetypePreset(arch);
            if (playerTr != null) ai.AlertToPosition(playerTr.position);
        }

        EnemyAnimationControlUI.Instance?.ApplySettingsToEnemy(go);

        EnemyHealth eh = go.GetComponent<EnemyHealth>();
        if (eh != null)
        {
            _waveEnemies.Add(eh);
        }
    }

    private void ClearWaveEnemiesOnly()
    {
        if (_waveSpawnCoroutine != null)
        {
            StopCoroutine(_waveSpawnCoroutine);
            _waveSpawnCoroutine = null;
        }
        for (int i = 0; i < _waveEnemies.Count; i++)
        {
            if (_waveEnemies[i] != null)
            {
                Destroy(_waveEnemies[i].gameObject);
            }
        }
        _waveEnemies.Clear();

        // F7 ile manuel indirilmiş aktif düşman varsa ve dummy değilse onları da temizle
        EnemyHealth[] all = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            EnemyHealth eh = all[i];
            if (eh == null || IsStudioDummy(eh.gameObject)) continue;
            Destroy(eh.gameObject);
        }
    }

    public void TeleportPlayerToZone(ArenaZone targetZone)
    {
        Transform spawn = targetZone == ArenaZone.CombatArena ? combatPlayerSpawn : parkourPlayerSpawn;
        Player1 player = Player1.Instance != null ? Player1.Instance : FindFirstObjectByType<Player1>();

        if (player != null && spawn != null)
        {
            Rigidbody rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.position = spawn.position;
                rb.rotation = spawn.rotation;
            }
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            Physics.SyncTransforms();
            FPSCamera fpsCam = player.GetComponentInChildren<FPSCamera>(true);
            if (fpsCam != null)
            {
                fpsCam.SyncYawFromBody();
            }
            player.Heal(999f);
        }

        SlowMotionController.Instance?.AddEnergy(999f);
        _currentZone = targetZone;
        _waitingNextWave = false;

        if (targetZone == ArenaZone.ParkourAndTestHall)
        {
            ClearWaveEnemiesOnly();
            SetupStudioDummyBot();
            ShowZoneBanner("PARKUR & ANİMASYON TEST SALONU ([F4] -> Silah & Poz)", 2.8f);
        }
        else
        {
            ClearWaveEnemiesOnly();
            _currentWave = 0;
            StartNextWave();
        }
    }

    private void ShowZoneBanner(string text, float duration)
    {
        _zoneBanner = text;
        _zoneBannerTimer = duration;
    }

    private void DrawGuiInternal()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (Player1.Instance != null && Player1.Instance.IsDead) return;

        if (PauseMenuUI.IsPaused
            || EnemyArenaSpawnerUI.IsMenuOpen
            || WeaponSwaySystem.IsMenuOpen
            || WeaponVFXManager.IsMenuOpen
            || RifleAnimationTweakUI.IsMenuOpen
            || AudioTweakUI.IsMenuOpen
            || TuningProfileManager.IsMenuOpen)
        {
            return;
        }

        if (_hudBoxStyle == null)
        {
            _hudBoxStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                richText = true
            };
        }
        if (_bannerStyle == null)
        {
            _bannerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                richText = true
            };
        }

        Color prev = GUI.color;
        float barW = _currentZone == ArenaZone.CombatArena ? Mathf.Min(560f, Screen.width - 40f) : Mathf.Min(650f, Screen.width - 40f);
        Rect topRect = new Rect((Screen.width - barW) * 0.5f, 10f, barW, 28f);

        GUI.color = new Color(0.05f, 0.07f, 0.11f, 0.78f);
        GUI.DrawTexture(topRect, Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (_currentZone == ArenaZone.CombatArena)
        {
            int totalSecs = Mathf.FloorToInt(_combatTimer);
            int remaining = _waveEnemies.Count;
            int countdownTenths = Mathf.Max(0, Mathf.RoundToInt(_nextWaveCountdown * 10f));
            if (totalSecs != _lastHudSecs
                || _currentWave != _lastHudWave
                || _totalKills != _lastHudKills
                || remaining != _lastHudRemaining
                || _waitingNextWave != _lastHudWaiting
                || (_waitingNextWave && countdownTenths != _lastHudCountdownTenths))
            {
                _lastHudSecs = totalSecs;
                _lastHudWave = _currentWave;
                _lastHudKills = _totalKills;
                _lastHudRemaining = remaining;
                _lastHudWaiting = _waitingNextWave;
                _lastHudCountdownTenths = countdownTenths;
                int mins = totalSecs / 60;
                int secs = totalSecs % 60;
                string waveState = _waitingNextWave
                    ? $"<color=#FFD966>SONRAKİ DALGA: {(countdownTenths * 0.1f):F1}s</color>"
                    : $"KALAN: <color=#FF7777>{remaining}</color>";
                _cachedCombatHud = $"⚔️ <b>ÇATIŞMA ARENASI</b>   |   DALGA: <color=#66E0FF>{_currentWave}</color>   |   {waveState}   |   LEŞ: <color=#77FF99>{_totalKills}</color>   |   {mins:00}:{secs:00}";
            }
            GUI.Label(topRect, _cachedCombatHud, _hudBoxStyle);
        }
        else
        {
            GUI.Label(topRect, "🏃 <b>PARKUR & TEST SALONU</b>   |   Sabit Test Botu: <b>[F4]</b> (Silah & Poz)   |   Dönmek için <b>Kırmızı Düğmeye Sık</b>", _hudBoxStyle);
        }

        if (_zoneBannerTimer > 0f && !string.IsNullOrEmpty(_zoneBanner))
        {
            float alpha = Mathf.Clamp01(_zoneBannerTimer / 0.5f);
            GUI.color = new Color(0.15f, 0.92f, 1.0f, alpha);
            GUI.Label(new Rect(0f, 48f, Screen.width, 34f), _zoneBanner, _bannerStyle);
        }

        GUI.color = prev;
    }
}
