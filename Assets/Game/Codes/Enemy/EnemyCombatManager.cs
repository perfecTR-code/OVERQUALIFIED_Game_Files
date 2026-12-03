using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Tüm aktif düşmanların kaydını tutan, silah sesi uyarısı, takım içi dağılma (Separation)
/// ve sahne içi NavMesh Bake işlemlerini yöneten merkezi muharebe yöneticisi.
/// </summary>
[DisallowMultipleComponent]
public class EnemyCombatManager : MonoBehaviour
{
    public static EnemyCombatManager Instance { get; private set; }

    private readonly List<EnemyAI> _activeEnemies = new List<EnemyAI>(32);
    private bool _isNavMeshReadyCached = false;
    private bool _hasAttemptedBake = false;

    public int ActiveCount
    {
        get
        {
            PruneNulls();
            return _activeEnemies.Count;
        }
    }

    public bool IsNavMeshReady => _isNavMeshReadyCached;
    public bool HasAttemptedBake => _hasAttemptedBake;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(this);
        }
    }

    private void Start()
    {
        RefreshNavMeshReadyCache();
        foreach (EnemyAI prePlaced in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
        {
            if (prePlaced != null && prePlaced.CurrentState != EnemyState.Dead)
            {
                Register(prePlaced);
            }
        }
    }

    public void RefreshNavMeshReadyCache()
    {
        _isNavMeshReadyCached = NavMesh.CalculateTriangulation().vertices.Length > 0;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Register(EnemyAI enemy)
    {
        if (enemy != null && !_activeEnemies.Contains(enemy))
        {
            _activeEnemies.Add(enemy);
        }
    }

    public void Unregister(EnemyAI enemy)
    {
        if (enemy != null)
        {
            _activeEnemies.Remove(enemy);
        }
    }

    public void ClearAllEnemies()
    {
        for (int i = _activeEnemies.Count - 1; i >= 0; i--)
        {
            EnemyAI e = _activeEnemies[i];
            if (e != null)
            {
                Destroy(e.gameObject);
            }
        }
        _activeEnemies.Clear();

        foreach (EnemyHealth corpse in FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (corpse != null)
            {
                Destroy(corpse.gameObject);
            }
        }
    }

    public static void NotifyGunshot(Vector3 origin, float hearingRadius = 30f)
    {
        if (Instance == null) return;
        Instance.AlertEnemiesNear(origin, hearingRadius);
    }

    public void AlertEnemiesNear(Vector3 origin, float hearingRadius)
    {
        float sqrRadius = hearingRadius * hearingRadius;
        for (int i = _activeEnemies.Count - 1; i >= 0; i--)
        {
            EnemyAI e = _activeEnemies[i];
            if (e == null)
            {
                _activeEnemies.RemoveAt(i);
                continue;
            }

            if ((e.transform.position - origin).sqrMagnitude <= sqrRadius)
            {
                e.AlertToPosition(origin);
            }
        }
    }

    public Vector3 GetSeparationVector(EnemyAI self, float separationRadius = 2.4f)
    {
        if (self == null) return Vector3.zero;

        Vector3 push = Vector3.zero;
        Vector3 selfPos = self.transform.position;
        float sqrRad = separationRadius * separationRadius;

        for (int i = _activeEnemies.Count - 1; i >= 0; i--)
        {
            EnemyAI other = _activeEnemies[i];
            if (other == null)
            {
                _activeEnemies.RemoveAt(i);
                continue;
            }
            if (other == self || other.CurrentState == EnemyState.Dead) continue;

            Vector3 diff = selfPos - other.transform.position;
            diff.y = 0f;
            float sqrDist = diff.sqrMagnitude;
            if (sqrDist > 0.0001f && sqrDist < sqrRad)
            {
                float dist = Mathf.Sqrt(sqrDist);
                float strength = 1f - (dist / separationRadius);
                push += (diff / dist) * strength;
            }
        }

        return push;
    }

    public bool EnsureNavMeshBaked(bool forceRebake = false)
    {
        if (!forceRebake && _hasAttemptedBake)
        {
            return _isNavMeshReadyCached;
        }
        _hasAttemptedBake = true;

        // Oyuncu, düşmanlar ve dinamik fizik objelerinin NavMesh üzerine sabit engel olarak bake edilmesini engelle
        if (Player1.Instance != null)
        {
            MarkIgnoreFromNavMeshBake(Player1.Instance.gameObject);
        }
        foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
        {
            if (enemy != null) MarkIgnoreFromNavMeshBake(enemy.gameObject);
        }
        foreach (Rigidbody rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
        {
            if (rb != null && !rb.isKinematic) MarkIgnoreFromNavMeshBake(rb.gameObject);
        }

        NavMeshSurface surface = FindFirstObjectByType<NavMeshSurface>();
        if (surface == null)
        {
            GameObject surfaceGo = new GameObject("_RuntimeNavMeshSurface");
            surface = surfaceGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        }

        surface.BuildNavMesh();
        RefreshNavMeshReadyCache();
        return _isNavMeshReadyCached;
    }

    private static void MarkIgnoreFromNavMeshBake(GameObject target)
    {
        if (target == null) return;
        NavMeshModifier mod = target.GetComponent<NavMeshModifier>();
        if (mod == null) mod = target.AddComponent<NavMeshModifier>();
        mod.overrideArea = false;
        mod.ignoreFromBuild = true;
    }

    private void PruneNulls()
    {
        for (int i = _activeEnemies.Count - 1; i >= 0; i--)
        {
            if (_activeEnemies[i] == null) _activeEnemies.RemoveAt(i);
        }
    }
}
