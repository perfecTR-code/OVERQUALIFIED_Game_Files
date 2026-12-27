using System;
using UnityEngine;

/// <summary>
/// SWAT NPC silahını sağ el kemiğine (Hand_R) kilitler ve namlu çıkış noktasını (FireMuzzle) silaha bağlar.
/// Player'ın FPSWeaponSocket'inden bağımsız olarak sadece kendi NPC kök hiyerarşisinde arama yapar.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class EnemyWeaponSocket : MonoBehaviour
{
    [Header("=== HEDEF KEMİK ===")]
    [Tooltip("Varsayılan sağ el kemiği: Hand_R")]
    public string targetBoneName = "Hand_R";

    [Header("=== SİLÂH KONUM & AÇI AYARI ===")]
    [Tooltip("Edit Mode / Prefab Mode'da sahne gizmosuyla (W/E/R) elle sürüklerken aç; pozisyonu offset'e yazar")]
    public bool editWithSceneGizmo = false;

    public Vector3 positionOffset = new Vector3(0.0001f, 0.0006f, 0.0003f);
    public Vector3 rotationOffset = new Vector3(85f, 0f, -90f);
    public Vector3 scaleOffset = new Vector3(0.01f, 0.01f, 0.01f);

    [Header("=== NAMLU ÇIKIŞ NOKTASI (FİREMUZZLE) ===")]
    [Tooltip("Merminin çıkacağı nokta (silahın child'ı olarak kilitlenir)")]
    public Transform fireMuzzle;

    public bool lockMuzzleToWeapon = true;
    public Vector3 muzzlePositionOffset = new Vector3(0f, 0.08f, 0.55f);
    public Vector3 muzzleRotationOffset = Vector3.zero;
    public bool drawMuzzleGizmo = true;
    private Transform _cachedTargetBone;

    private void Start()
    {
        EnsureParentedToHand();
        DisableColliders();
        if (!editWithSceneGizmo || Application.isPlaying)
        {
            ApplyOffsets();
        }
        if (Application.isPlaying)
        {
            enabled = false;
        }
    }

    public void EnsureParentedToHand()
    {
        if (transform.parent != null &&
            ((_cachedTargetBone != null && transform.parent == _cachedTargetBone) ||
             (!string.IsNullOrEmpty(targetBoneName) &&
              transform.parent.name.Equals(targetBoneName, StringComparison.OrdinalIgnoreCase))))
        {
            _cachedTargetBone = transform.parent;
            return;
        }

        Transform enemyRoot = ResolveOwningRoot();
        if (enemyRoot == null) return;

        Transform targetBone = FindBoneCaseInsensitive(enemyRoot, targetBoneName);
        if (targetBone == null)
        {
            Animator anim = enemyRoot.GetComponentInChildren<Animator>(true);
            if (anim != null && anim.isHuman)
            {
                targetBone = anim.GetBoneTransform(HumanBodyBones.RightHand);
            }
        }
        if (targetBone == null)
        {
            targetBone = FindBoneCaseInsensitive(enemyRoot, "Hand_R");
        }

        if (targetBone != null)
        {
            _cachedTargetBone = targetBone;
            transform.SetParent(targetBone, false);
            ApplyOffsets();
        }
    }

    private Transform ResolveOwningRoot()
    {
        EnemyAI ai = GetComponentInParent<EnemyAI>();
        if (ai != null) return ai.transform;

        Animator anim = GetComponentInParent<Animator>();
        if (anim != null) return anim.transform;

        return transform.root;
    }

    private static Transform FindBoneCaseInsensitive(Transform root, string boneName)
    {
        if (root == null || string.IsNullOrEmpty(boneName)) return null;

        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t != null && t.name.Equals(boneName, StringComparison.OrdinalIgnoreCase))
            {
                return t;
            }
        }
        return null;
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying && editWithSceneGizmo)
        {
            SyncOffsetsFromCurrentTransform();
            return;
        }

        if (Application.isPlaying)
        {
            if (transform.parent == null ||
                (_cachedTargetBone != null && transform.parent != _cachedTargetBone) ||
                (_cachedTargetBone == null && !string.IsNullOrEmpty(targetBoneName) &&
                 !transform.parent.name.Equals(targetBoneName, StringComparison.OrdinalIgnoreCase)))
            {
                EnsureParentedToHand();
            }
        }

        ApplyOffsets();
    }

    private void OnValidate()
    {
        if (!editWithSceneGizmo || Application.isPlaying)
        {
            ApplyOffsets();
        }
    }

    [ContextMenu("Mevcut Transform'u Offset Olarak Kaydet")]
    public void SyncOffsetsFromCurrentTransform()
    {
        positionOffset = transform.localPosition;
        rotationOffset = NormalizeEuler(transform.localEulerAngles);
        if (transform.localScale != Vector3.zero)
        {
            scaleOffset = transform.localScale;
        }

        if (fireMuzzle != null && fireMuzzle.parent == transform)
        {
            muzzlePositionOffset = fireMuzzle.localPosition;
            muzzleRotationOffset = NormalizeEuler(fireMuzzle.localEulerAngles);
        }
    }

    public void ApplyOffsets()
    {
        transform.localPosition = positionOffset;
        transform.localRotation = Quaternion.Euler(rotationOffset);
        if (scaleOffset != Vector3.zero)
        {
            transform.localScale = scaleOffset;
        }

        if (lockMuzzleToWeapon && fireMuzzle != null)
        {
            if (Application.isPlaying && fireMuzzle.parent != transform)
            {
                fireMuzzle.SetParent(transform, false);
            }

            if (fireMuzzle.parent == transform)
            {
                fireMuzzle.localPosition = muzzlePositionOffset;
                fireMuzzle.localRotation = Quaternion.Euler(muzzleRotationOffset);
            }
        }
    }

    public void DisableColliders()
    {
        Collider[] cols = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] != null) cols[i].enabled = false;
        }

        Rigidbody[] rbs = GetComponentsInChildren<Rigidbody>(true);
        for (int i = 0; i < rbs.Length; i++)
        {
            if (rbs[i] != null) rbs[i].isKinematic = true;
        }
    }

    private static Vector3 NormalizeEuler(Vector3 e)
    {
        return new Vector3(
            Mathf.Repeat(e.x + 180f, 360f) - 180f,
            Mathf.Repeat(e.y + 180f, 360f) - 180f,
            Mathf.Repeat(e.z + 180f, 360f) - 180f);
    }

    private void OnDrawGizmos()
    {
        if (!drawMuzzleGizmo || fireMuzzle == null) return;

        Gizmos.color = new Color(0.15f, 1f, 0.85f, 0.90f);
        Gizmos.DrawSphere(fireMuzzle.position, 0.025f);

        Gizmos.color = new Color(1f, 0.92f, 0.25f, 0.95f);
        Gizmos.DrawRay(fireMuzzle.position, fireMuzzle.forward * 0.45f);
    }
}
