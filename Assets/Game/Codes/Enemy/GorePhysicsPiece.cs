using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kopan uzuv, kemik ve et parcalarina gorunume tam oturan BoxCollider + yuksek surtunmeli
/// fizik kazandirir. Yere saplanmayi/sonsuz yuvarlanmayi engeller ve mermi isabetinde kan/tepki uretir.
/// </summary>
[DisallowMultipleComponent]
public class GorePhysicsPiece : MonoBehaviour
{
    private static readonly List<GorePhysicsPiece> _activePieces = new List<GorePhysicsPiece>(64);
    private static PhysicsMaterial _sharedGorePhysMat;

    private Rigidbody _rb;
    private bool _isStaticFloorHeap;

    private void OnEnable()
    {
        if (!_activePieces.Contains(this))
        {
            _activePieces.Add(this);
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
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
        else if (rb != null)
        {
            rb.isKinematic = true;
        }

        GorePhysicsPiece piece = root.GetComponent<GorePhysicsPiece>();
        if (piece == null) piece = root.AddComponent<GorePhysicsPiece>();
        piece._rb = rb;
        piece._isStaticFloorHeap = isStaticFloorHeap;

        IgnorePlayerCollisionsForCollider(bc, playerCollidersToIgnore);
        return piece;
    }

    public void OnBulletHit(Vector3 hitPoint, Vector3 hitNormal, Vector3 rayDir, int weaponId)
    {
        Vector3 safeDir = rayDir.sqrMagnitude > 0.001f ? rayDir.normalized : Vector3.forward;

        if (!_isStaticFloorHeap && _rb != null && !_rb.isKinematic)
        {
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
