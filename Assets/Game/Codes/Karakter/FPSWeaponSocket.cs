using UnityEngine;

/// <summary>
/// Bu script silahı el kemiğine (bone'a) sabitler.
/// Silah objesinin üstüne koy, Pistol'u el kemiğinin child'ı yapar.
/// </summary>
[ExecuteAlways]
public class FPSWeaponSocket : MonoBehaviour
{
    [Header("Hedef Kemik İsmi")]
    [Tooltip("Sağ el için: hand_L.R | Sol el (Dual) için: hand_L.L")]
    public string targetBoneName = "hand_L.R";

    [Header("Silah Konum & Açı Ayarı (Inspector'dan canlı ayarla)")]
    public Vector3 positionOffset = new Vector3(0.015f, -0.05f, 0.08f);
    public Vector3 rotationOffset = new Vector3(-85f, -90f, 0f);
    public Vector3 scaleOffset    = new Vector3(0.05f, 0.05f, 0.05f);

    [Header("Çift Silah (Bağımsız Animasyon) İnce Ayarı")]
    [Tooltip("Çift silah modunda bağımsız .blend animasyonu açıkken silahı elin içine oturtmak için (metre cinsinden: 0.01 = 1 cm)")]
    public Vector3 dualPositionOffset = Vector3.zero;
    public Vector3 dualRotationOffset = Vector3.zero;
    public Vector3 dualScaleMultiplier = Vector3.one;

    [Header("Canlı İnce Ayar Ofseti (F8)")]
    [Tooltip("F8 menüsünden canlı ayarlanan ek konum ofseti (baz socket değerini bozmaz)")]
    public Vector3 liveFinePositionOffset = Vector3.zero;
    [Tooltip("F8 menüsünden canlı ayarlanan ek açı ofseti (baz socket değerini bozmaz)")]
    public Vector3 liveFineRotationOffset = Vector3.zero;

    [System.NonSerialized]
    public bool suspendedByDualAnimation = false;

    [System.NonSerialized] private bool _hasTemporaryTwoHandOverride = false;
    [System.NonSerialized] private Vector3 _tempTwoHandPos = Vector3.zero;
    [System.NonSerialized] private Quaternion _tempTwoHandRot = Quaternion.identity;

    public void SetTemporaryTwoHandOverride(Vector3 localPos, Quaternion localRot)
    {
        if (!IsFiniteVector(localPos) || !IsFiniteQuaternion(localRot)) return;
        _tempTwoHandPos = localPos;
        _tempTwoHandRot = localRot;
        _hasTemporaryTwoHandOverride = true;
        ApplyOffsets();
    }

    public void ClearTemporaryTwoHandOverride()
    {
        if (!_hasTemporaryTwoHandOverride) return;
        _hasTemporaryTwoHandOverride = false;
        ApplyOffsets();
    }

    public void SetDualAnimationSuspended(bool suspended)
    {
        suspendedByDualAnimation = suspended;
        if (!suspended)
        {
            EnsureParentedToHand();
            ApplyOffsets();
        }
    }

    void Awake()
    {
        if (scaleOffset == Vector3.one && transform.localScale != Vector3.one && transform.localScale != Vector3.zero)
        {
            scaleOffset = transform.localScale;
        }
    }

    void Start()
    {
        EnsureParentedToHand();
        DisableColliders();
    }

    public void EnsureParentedToHand()
    {
        if (suspendedByDualAnimation) return;

        string desiredBone = string.IsNullOrWhiteSpace(targetBoneName) ? "hand_L.R" : targetBoneName.Trim();

        // Hedef kemiğe zaten bağlıysa tekrar arama yapma
        if (transform.parent != null && transform.parent.name.Equals(desiredBone, System.StringComparison.OrdinalIgnoreCase))
            return;

        GameObject charGo = GameObject.Find("Character");
        if (charGo != null)
        {
            Transform[] all = charGo.GetComponentsInChildren<Transform>(true);
            Transform targetBone = null;

            // Sadece tam hedef kemik ismini ara (ör: "hand_L.R" veya "hand_L.L"); yanlışlıkla diğer ele sıçrama yapma!
            foreach (var t in all)
            {
                if (t.name.Equals(desiredBone, System.StringComparison.OrdinalIgnoreCase))
                {
                    targetBone = t;
                    break;
                }
            }

            if (targetBone != null)
            {
                transform.SetParent(targetBone, false);
                ApplyOffsets();
            }
        }
    }

    // Animator kemik override'larını yalnızca Play Mode'da LateUpdate'te uygula (Edit Mode'da Scene Gizmo'larıyla savaşma)
    void LateUpdate()
    {
        if (!Application.isPlaying || suspendedByDualAnimation) return;

        // Çalışma anında hedef kemikten koptuysa yeniden bağla
        string desiredBone = string.IsNullOrWhiteSpace(targetBoneName) ? "hand_L.R" : targetBoneName.Trim();
        if (transform.parent == null || !transform.parent.name.Equals(desiredBone, System.StringComparison.OrdinalIgnoreCase))
        {
            EnsureParentedToHand();
        }

        ApplyOffsets();
    }

    void OnValidate()
    {
        if (suspendedByDualAnimation) return;
        ApplyOffsets();
    }

    private static bool IsFiniteVector(Vector3 v)
    {
        return !float.IsNaN(v.x) && !float.IsInfinity(v.x)
            && !float.IsNaN(v.y) && !float.IsInfinity(v.y)
            && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
    }

    private static bool IsFiniteQuaternion(Quaternion q)
    {
        return !float.IsNaN(q.x) && !float.IsInfinity(q.x)
            && !float.IsNaN(q.y) && !float.IsInfinity(q.y)
            && !float.IsNaN(q.z) && !float.IsInfinity(q.z)
            && !float.IsNaN(q.w) && !float.IsInfinity(q.w);
    }

    public void ApplyOffsets()
    {
        if (suspendedByDualAnimation) return;

        Vector3 basePos = _hasTemporaryTwoHandOverride ? _tempTwoHandPos : positionOffset;
        Quaternion baseRot = _hasTemporaryTwoHandOverride ? _tempTwoHandRot : Quaternion.Euler(rotationOffset);
        if (IsFiniteVector(basePos))
        {
            Vector3 finePos = IsFiniteVector(liveFinePositionOffset) ? liveFinePositionOffset : Vector3.zero;
            transform.localPosition = basePos + finePos;
        }
        if (_hasTemporaryTwoHandOverride || IsFiniteVector(rotationOffset))
        {
            Vector3 fineRot = IsFiniteVector(liveFineRotationOffset) ? liveFineRotationOffset : Vector3.zero;
            transform.localRotation = baseRot * Quaternion.Euler(fineRot);
        }
        if (IsFiniteVector(scaleOffset)
            && Mathf.Abs(scaleOffset.x) > 0.0001f
            && Mathf.Abs(scaleOffset.y) > 0.0001f
            && Mathf.Abs(scaleOffset.z) > 0.0001f)
        {
            transform.localScale = scaleOffset;
        }
    }

    [ContextMenu("Scene Transform -> Socket Offset'e Kaydet")]
    public void CaptureOffsetsFromCurrentTransform()
    {
        if (suspendedByDualAnimation)
        {
            Debug.LogWarning("[FPSWeaponSocket] Bağımsız Çift El animasyonu aktifken Scene transform sokete kopyalanamaz; Dual İnce Ayar alanlarını kullanın.");
            return;
        }

        positionOffset = transform.localPosition;
        rotationOffset = transform.localEulerAngles;
        if (Mathf.Abs(transform.localScale.x) > 0.0001f
            && Mathf.Abs(transform.localScale.y) > 0.0001f
            && Mathf.Abs(transform.localScale.z) > 0.0001f)
        {
            scaleOffset = transform.localScale;
        }
    }

    [ContextMenu("Dual Ince Ayari Sifirla")]
    public void ResetDualOffsets()
    {
        dualPositionOffset = Vector3.zero;
        dualRotationOffset = Vector3.zero;
        dualScaleMultiplier = Vector3.one;
    }

    public void DisableColliders()
    {
        // Fizik motorunun silahı fırlatmasını önle
        foreach (var col in GetComponentsInChildren<Collider>(true))
            col.enabled = false;

        foreach (var rb in GetComponentsInChildren<Rigidbody>(true))
            rb.isKinematic = true;
    }
}
