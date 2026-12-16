using UnityEngine;

/// <summary>
/// Silah namlu ucunu (konum + namlu doğrultusu) temsil eden yardımcı bileşen.
/// Duvar yakınında silah yukarı kalktığında mermiler MuzzlePoint'ten MuzzlePoint.forward yönüne ateşlenir;
/// normal nişan sırasında ise mevcut kamera/crosshair ateş sistemi korunur.
/// </summary>
public class WeaponMuzzlePoint : MonoBehaviour
{
    [Header("Scene Görünüm Gizmosu")]
    public float gizmoArrowLength = 0.35f;
    public Color gizmoColor = new Color(0.15f, 0.95f, 1f, 0.95f);

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.55f);
        Gizmos.DrawWireSphere(transform.position, 0.012f);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * (gizmoArrowLength * 0.45f));
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawSphere(transform.position, 0.016f);

        Vector3 tip = transform.position + transform.forward * gizmoArrowLength;
        Gizmos.DrawLine(transform.position, tip);

        Vector3 backDir = -transform.forward * (gizmoArrowLength * 0.18f);
        Vector3 rightOffset = transform.right * (gizmoArrowLength * 0.08f);
        Vector3 upOffset = transform.up * (gizmoArrowLength * 0.08f);
        Gizmos.DrawLine(tip, tip + backDir + rightOffset);
        Gizmos.DrawLine(tip, tip + backDir - rightOffset);
        Gizmos.DrawLine(tip, tip + backDir + upOffset);
        Gizmos.DrawLine(tip, tip + backDir - upOffset);
    }

    /// <summary>
    /// Verilen silah kökünde mevcut MuzzlePoint varsa dokunmadan döndürür;
    /// yoksa namlu mesh'inden ucu ve doğrultuyu otomatik hesaplayıp MuzzlePoint child'ı oluşturur.
    /// </summary>
    public static Transform EnsureMuzzlePoint(GameObject weaponRoot, Transform cameraTransform)
    {
        return EnsureMuzzlePoint(weaponRoot, cameraTransform, out _);
    }

    public static Transform EnsureMuzzlePoint(GameObject weaponRoot, Transform cameraTransform, out bool createdNew)
    {
        createdNew = false;
        if (weaponRoot == null) return null;

        WeaponMuzzlePoint existingComp = weaponRoot.GetComponentInChildren<WeaponMuzzlePoint>(true);
        if (existingComp != null)
        {
            return existingComp.transform;
        }

        Transform[] all = weaponRoot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t != null && t != weaponRoot.transform && t.name.Equals("MuzzlePoint", System.StringComparison.OrdinalIgnoreCase))
            {
                t.gameObject.AddComponent<WeaponMuzzlePoint>();
                t.gameObject.layer = weaponRoot.layer;
                createdNew = true;
                return t;
            }
        }

        MeshFilter barrelMf = FindBarrelMeshFilter(weaponRoot);
        ComputeLocalMuzzlePose(weaponRoot.transform, barrelMf, cameraTransform, out Vector3 localPos, out Quaternion localRot);

        GameObject go = new GameObject("MuzzlePoint");
        go.layer = weaponRoot.layer;
        go.transform.SetParent(weaponRoot.transform, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = Vector3.one;
        go.AddComponent<WeaponMuzzlePoint>();

        createdNew = true;
        return go.transform;
    }

    private static MeshFilter FindBarrelMeshFilter(GameObject weaponRoot)
    {
        MeshFilter[] mfs = weaponRoot.GetComponentsInChildren<MeshFilter>(true);
        MeshFilter rootMf = weaponRoot.GetComponent<MeshFilter>();
        MeshFilter firstValid = null;

        for (int i = 0; i < mfs.Length; i++)
        {
            MeshFilter mf = mfs[i];
            if (mf == null || mf.sharedMesh == null) continue;
            if (firstValid == null) firstValid = mf;

            string lower = mf.name.ToLowerInvariant();
            if (lower.Contains("barrel") && !lower.Contains("barrelguard"))
            {
                return mf;
            }
        }

        if (rootMf != null && rootMf.sharedMesh != null)
        {
            return rootMf;
        }
        return firstValid;
    }

    private static void ComputeLocalMuzzlePose(
        Transform weaponRoot,
        MeshFilter barrelMf,
        Transform cameraTransform,
        out Vector3 tipLocalPos,
        out Quaternion localRot)
    {
        Vector3 camForward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        Vector3 camUp = cameraTransform != null ? cameraTransform.up : Vector3.up;

        Vector3 localForward = PickBestLocalForward(weaponRoot, barrelMf, camForward);
        Vector3 localUp = PickBestOrthogonalLocalUp(weaponRoot, localForward, camUp);
        localRot = Quaternion.LookRotation(localForward, localUp);

        tipLocalPos = localForward * 0.25f;
        if (barrelMf == null || barrelMf.sharedMesh == null)
        {
            return;
        }

        Mesh mesh = barrelMf.sharedMesh;
        Transform mfTr = barrelMf.transform;

        if (mesh.isReadable && mesh.vertexCount > 0)
        {
            Vector3[] verts = mesh.vertices;
            float maxProj = float.NegativeInfinity;
            float minProj = float.PositiveInfinity;

            Vector3[] rootSpaceVerts = new Vector3[verts.Length];
            float[] projs = new float[verts.Length];

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 vRoot = (mfTr == weaponRoot)
                    ? verts[i]
                    : weaponRoot.InverseTransformPoint(mfTr.TransformPoint(verts[i]));
                rootSpaceVerts[i] = vRoot;

                float p = Vector3.Dot(vRoot, localForward);
                projs[i] = p;
                if (p > maxProj) maxProj = p;
                if (p < minProj) minProj = p;
            }

            float span = Mathf.Max(0.00001f, maxProj - minProj);
            float threshold = maxProj - span * 0.02f;
            Vector3 sum = Vector3.zero;
            int count = 0;

            for (int i = 0; i < rootSpaceVerts.Length; i++)
            {
                if (projs[i] >= threshold)
                {
                    sum += rootSpaceVerts[i];
                    count++;
                }
            }

            if (count > 0)
            {
                tipLocalPos = sum / count;
                return;
            }
        }

        // Mesh okunamıyorsa bounding box köşelerinden en ileri noktayı al
        Bounds b = mesh.bounds;
        Vector3 bCenter = b.center;
        Vector3 bExt = b.extents;
        Vector3 bestCenter = Vector3.zero;
        float bestProj = float.NegativeInfinity;

        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sy = -1; sy <= 1; sy += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 cornerLocal = bCenter + new Vector3(bExt.x * sx, bExt.y * sy, bExt.z * sz);
                    Vector3 cornerRoot = (mfTr == weaponRoot)
                        ? cornerLocal
                        : weaponRoot.InverseTransformPoint(mfTr.TransformPoint(cornerLocal));
                    float p = Vector3.Dot(cornerRoot, localForward);
                    if (p > bestProj)
                    {
                        bestProj = p;
                        bestCenter = cornerRoot;
                    }
                }
            }
        }

        tipLocalPos = bestCenter;
    }

    private static Vector3 PickBestLocalForward(Transform weaponRoot, MeshFilter barrelMf, Vector3 camForward)
    {
        Vector3[] cardinals =
        {
            Vector3.right, Vector3.left,
            Vector3.up, Vector3.down,
            Vector3.forward, Vector3.back
        };

        // Namlu mesh'inin en uzun ekseni kesin namlu doğrultusudur; işaretini kamera yönüne göre seç
        if (barrelMf != null && barrelMf.sharedMesh != null)
        {
            Bounds b = barrelMf.sharedMesh.bounds;
            Vector3 size = b.size;
            Vector3 worldScaleAxis = Vector3.right;
            Transform mfTr = barrelMf.transform;

            int bestAxis = 2; // 0:X, 1:Y, 2:Z
            if (size.x >= size.y && size.x >= size.z) bestAxis = 0;
            else if (size.y >= size.x && size.y >= size.z) bestAxis = 1;

            Vector3 mfAxis = bestAxis == 0 ? Vector3.right : (bestAxis == 1 ? Vector3.up : Vector3.forward);
            worldScaleAxis = mfTr.TransformDirection(mfAxis).normalized;
            if (Vector3.Dot(worldScaleAxis, camForward) < 0f)
            {
                mfAxis = -mfAxis;
                worldScaleAxis = -worldScaleAxis;
            }

            Vector3 inRoot = weaponRoot.InverseTransformDirection(worldScaleAxis).normalized;
            float bestDot = float.NegativeInfinity;
            Vector3 chosen = Vector3.forward;
            for (int i = 0; i < cardinals.Length; i++)
            {
                float d = Vector3.Dot(inRoot, cardinals[i]);
                if (d > bestDot)
                {
                    bestDot = d;
                    chosen = cardinals[i];
                }
            }
            return chosen;
        }

        float bestCamDot = float.NegativeInfinity;
        Vector3 bestDir = Vector3.forward;
        for (int i = 0; i < cardinals.Length; i++)
        {
            float d = Vector3.Dot(weaponRoot.TransformDirection(cardinals[i]).normalized, camForward);
            if (d > bestCamDot)
            {
                bestCamDot = d;
                bestDir = cardinals[i];
            }
        }
        return bestDir;
    }

    private static Vector3 PickBestOrthogonalLocalUp(Transform weaponRoot, Vector3 localForward, Vector3 camUp)
    {
        Vector3[] cardinals =
        {
            Vector3.right, Vector3.left,
            Vector3.up, Vector3.down,
            Vector3.forward, Vector3.back
        };

        float bestDot = float.NegativeInfinity;
        Vector3 bestUp = Vector3.up;
        for (int i = 0; i < cardinals.Length; i++)
        {
            if (Mathf.Abs(Vector3.Dot(cardinals[i], localForward)) > 0.5f)
                continue;

            float d = Vector3.Dot(weaponRoot.TransformDirection(cardinals[i]).normalized, camUp);
            if (d > bestDot)
            {
                bestDot = d;
                bestUp = cardinals[i];
            }
        }
        return bestUp;
    }
}
