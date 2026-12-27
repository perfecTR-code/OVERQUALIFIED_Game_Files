using UnityEngine;

/// <summary>
/// Düşmanın kafa (2x) veya gövde (1x) gibi alt collider'larına takılan hasar çarpanı bileşeni.
/// İleride Mixamo/Asset Store iskelet kemiklerine doğrudan bağlanabilir.
/// </summary>
[DisallowMultipleComponent]
public class EnemyHitbox : MonoBehaviour, IDamageable
{
    [Tooltip("Hasarın iletileceği ana düşman sağlık bileşeni (boşsa üst hiyerarşiden bulunur)")]
    public EnemyHealth owner;

    [Tooltip("Bu bölgeye isabet eden mermilerin hasar çarpanı (Kafa: 2.0, Gövde: 1.0)")]
    [Min(0.1f)]
    public float damageMultiplier = 1.0f;

    [Tooltip("Bu bölge kritik kafa vuruşu (Headshot) sayılıyor mu?")]
    public bool isHeadshot = false;

    [Tooltip("Bölgesel animasyon olasılıkları için vuruş bölgesi")]
    public EnemyHitZone hitZone = EnemyHitZone.Chest;

    [Tooltip("Opsiyonel: Bu proxy collider'ın bağlı olduğu gerçek ragdoll kemik Rigidbody'si (ayak gibi yardımcı collider'lar için)")]
    public Rigidbody overrideBoneBody;

    public bool IsDead => owner != null && owner.IsDead;
    public Rigidbody AttachedBoneBody => overrideBoneBody != null ? overrideBoneBody : _boneRb;

    private Rigidbody _boneRb;

    private void Awake()
    {
        if (owner == null)
        {
            owner = GetComponentInParent<EnemyHealth>();
        }
        _boneRb = GetComponent<Rigidbody>();
    }

    public DamageResult TakeDamage(DamageInfo info)
    {
        if (owner == null)
        {
            owner = GetComponentInParent<EnemyHealth>();
        }

        if (owner == null || owner.IsDead)
        {
            return default;
        }

        info.amount *= damageMultiplier;
        info.isHeadshot |= isHeadshot;
        info.hitZone = hitZone;
        info.hitBoneName = gameObject.name;
        if (overrideBoneBody == null && _boneRb == null) _boneRb = GetComponent<Rigidbody>();
        info.hitBoneBody = overrideBoneBody != null ? overrideBoneBody : _boneRb;
        return owner.TakeDamage(info);
    }
}
