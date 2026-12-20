using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Kopan uzuv, kemik ve et parcalarina gorunume tam oturan BoxCollider + yuksek surtunmeli
/// fizik kazandirir. Yere saplanmayi/sonsuz yuvarlanmayi engeller ve mermi isabetinde kan/tepki uretir.
/// </summary>
[DisallowMultipleComponent]
public class GorePhysicsPiece : MonoBehaviour
{
    public const int MaxActivePieces = 40;

    private static readonly List<GorePhysicsPiece> _activePieces = new List<GorePhysicsPiece>(64);
    private static PhysicsMaterial _sharedGorePhysMat;

    private Rigidbody _rb;
    private bool _isStaticFloorHeap;
    private bool _downgradedToDiscrete;
    private bool _isFrozen;
    private float _aliveElapsed;
    private float _settleElapsed;
    private float _checkTimer;

    private void OnEnable()
    {
        if (!_activePieces.Contains(this))
        {
            _activePieces.Add(this);
        }

        while (_activePieces.Count > MaxActivePieces)
        {
            GorePhysicsPiece oldest = _activePieces[0];
            _activePieces.RemoveAt(0);
            if (oldest != null && oldest != this && oldest.gameObject != null)
            {
                Destroy(oldest.gameObject);
            }
        }
    }

    private void OnDisable()
    {
        _activePieces.Remove(this);
    }

    public static void DestroyAllActivePieces()
    {
        for (int i = _activePieces.Count - 1; i >= 0; i--)
        {
            GorePhysicsPiece piece = _activePieces[i];
            if (piece != null && piece.gameObject != null)
            {
                Destroy(piece.gameObject);
            }
        }
        _activePieces.Clear();
    }

    public static GorePhysicsPiece SetupSolidFittedPhysics(
        GameObject root,
        GameObject visualHolder,
        float mass,
        bool isStaticFloorHeap,
        Collider[] playerCollidersToIgnore = null)
    {
        if (root == null) return null;

        root.layer = 0;

        // Root uzerindeki eski kaba collider varsa temizle
        Collider[] existingRootCols = root.GetComponents<Collider>();
        for (int i = 0; i < existingRootCols.Length; i++)
        {
            Collider c = existingRootCols[i];
            if (c != null)
            {
                c.enabled = false;
                Destroy(c);
            }
        }

        Bounds localBounds = ComputeLocalBoundsOfRenderers(root.transform, visualHolder != null ? visualHolder.transform : root.transform);
        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = localBounds.center;
        bc.size = new Vector3(
            Mathf.Max(0.055f, localBounds.size.x),
            Mathf.Max(0.055f, localBounds.size.y),
            Mathf.Max(0.055f, localBounds.size.z));
        bc.sharedMaterial = GetOrCreateGorePhysicsMaterial();

        Rigidbody rb = root.GetComponent<Rigidbody>();
        if (!isStaticFloorHeap)
        {
            if (rb == null) rb = root.AddComponent<Rigidbody>();
            rb.mass = Mathf.Max(0.35f, mass);
            rb.linearDamping = 0.50f;
            rb.angularDamping = 2.15f;
            rb.sleepThreshold = 0.12f;
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }
        else if (rb != null)
        {
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None;
        }

        // Kucuk et/kemik parcalarinda dinamik golge dokmeyi kapatarak GPU yukunu azalt
        if (mass < 1.5f || localBounds.size.magnitude < 0.45f)
        {
            Renderer[] pieceRenderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < pieceRenderers.Length; i++)
            {
                if (pieceRenderers[i] != null)
                {
                    pieceRenderers[i].shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        GorePhysicsPiece piece = root.GetComponent<GorePhysicsPiece>();
        if (piece == null) piece = root.AddComponent<GorePhysicsPiece>();
        piece._rb = rb;
        piece._isStaticFloorHeap = isStaticFloorHeap;
        piece._downgradedToDiscrete = isStaticFloorHeap;
        piece._isFrozen = isStaticFloorHeap;
        piece._aliveElapsed = 0f;
        piece._settleElapsed = 0f;
        piece._checkTimer = 0f;
        if (isStaticFloorHeap)
        {
            piece.enabled = false;
        }

        IgnorePlayerCollisionsForCollider(bc, playerCollidersToIgnore);
        return piece;
    }

    private void Update()
    {
        if (_isStaticFloorHeap || _isFrozen || _rb == null || Time.timeScale <= 0.0001f)
            return;

        float dt = Time.deltaTime;
        _aliveElapsed += dt;
        _checkTimer += dt;
        if (_checkTimer < 0.15f)
            return;

        float stepDt = _checkTimer;
        _checkTimer = 0f;

        if (!_downgradedToDiscrete && !_rb.isKinematic && (_aliveElapsed >= 0.55f || _rb.linearVelocity.sqrMagnitude < 1.44f))
        {
            _rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            _rb.interpolation = RigidbodyInterpolation.None;
            _downgradedToDiscrete = true;
        }

        bool settled = _rb.IsSleeping()
            || (_rb.linearVelocity.sqrMagnitude <= 0.015f && _rb.angularVelocity.sqrMagnitude <= 0.06f);
        if (settled)
        {
            _settleElapsed += stepDt;
        }
        else
        {
            _settleElapsed = 0f;
        }

        if (_settleElapsed >= 1.1f || _aliveElapsed >= 4.5f)
        {
            if (!_rb.isKinematic)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.None;
            _rb.Sleep();
            _isFrozen = true;
            enabled = false;
        }
    }

    public void OnBulletHit(Vector3 hitPoint, Vector3 hitNormal, Vector3 rayDir, int weaponId)
    {
        Vector3 safeDir = rayDir.sqrMagnitude > 0.001f ? rayDir.normalized : Vector3.forward;

        if (!_isStaticFloorHeap && _rb != null)
        {
            if (_isFrozen || _rb.isKinematic)
            {
                _rb.isKinematic = false;
                _rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                _isFrozen = false;
                _downgradedToDiscrete = true;
                _aliveElapsed = 0.6f;
                _settleElapsed = 0f;
                _checkTimer = 0f;
                enabled = true;
            }
            _rb.WakeUp();
            float kick = weaponId == 2 ? 7.5f : (weaponId == 3 ? 4.8f : 3.4f);
            Vector3 impulse = (safeDir + Vector3.up * 0.25f).normalized * kick;
            _rb.AddForceAtPosition(impulse, hitPoint, ForceMode.Impulse);
        }

        EnemyBloodVFXSystem blood = EnemyBloodVFXSystem.EnsureInstance();
        if (blood != null && blood.enableBloodVfx)
        {
            blood.SpawnHitBlood(hitPoint, hitNormal, safeDir, isHeadshot: false, weaponId: weaponId, isKill: false);
        }
    }

    private static Bounds ComputeLocalBoundsOfRenderers(Transform rootTransform, Transform searchTransform)
    {
        Renderer[] renderers = searchTransform.GetComponentsInChildren<Renderer>(true);
        Bounds result = new Bounds(Vector3.zero, Vector3.one * 0.08f);
        bool hasAny = false;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;
            Bounds wb = r.bounds;
            Vector3 min = wb.min;
            Vector3 max = wb.max;

            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 worldCorner = new Vector3(
                    (corner & 1) == 0 ? min.x : max.x,
                    (corner & 2) == 0 ? min.y : max.y,
                    (corner & 4) == 0 ? min.z : max.z);
                Vector3 localCorner = rootTransform.InverseTransformPoint(worldCorner);
                if (!hasAny)
                {
                    result = new Bounds(localCorner, Vector3.zero);
                    hasAny = true;
                }
                else
                {
                    result.Encapsulate(localCorner);
                }
            }
        }

        return result;
    }

    private static void IgnorePlayerCollisionsForCollider(Collider col, Collider[] cachedPlayerCols)
    {
        if (col == null) return;

        Collider[] pCols = cachedPlayerCols;
        if (pCols == null)
        {
            GameObject playerGo = Player1.Instance != null ? Player1.Instance.gameObject : GameObject.Find("Character");
            if (playerGo != null)
            {
                pCols = playerGo.GetComponentsInChildren<Collider>(true);
            }
        }
        if (pCols == null) return;

        for (int i = 0; i < pCols.Length; i++)
        {
            if (pCols[i] != null) Physics.IgnoreCollision(col, pCols[i], true);
        }
    }

    private static PhysicsMaterial GetOrCreateGorePhysicsMaterial()
    {
        if (_sharedGorePhysMat != null) return _sharedGorePhysMat;

        _sharedGorePhysMat = new PhysicsMaterial("_GoreSolidPhysMat")
        {
            dynamicFriction = 0.85f,
            staticFriction = 0.92f,
            bounciness = 0.05f,
            frictionCombine = PhysicsMaterialCombine.Maximum,
            bounceCombine = PhysicsMaterialCombine.Minimum
        };
        return _sharedGorePhysMat;
    }
}
