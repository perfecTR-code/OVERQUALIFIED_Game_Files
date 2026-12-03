using UnityEngine;

/// <summary>
/// Düşman üzerindeki bölgesel vuruş bölgeleri (olasılıklı tepkiler için).
/// </summary>
public enum EnemyHitZone
{
    Chest = 0,
    Head = 1,
    Shoulder = 2,
    Groin = 3,
    Legs = 4
}

/// <summary>
/// Tek bir vuruş/mermi/patlama darbesinin tüm bağlamsal bilgisi.
/// </summary>
public struct DamageInfo
{
    public float amount;
    public Vector3 hitPoint;
    public Vector3 hitNormal;
    public Vector3 hitDirection;
    public float impulseForce;
    public int weaponId;
    public bool isHeadshot;
    public EnemyHitZone hitZone;
    public Rigidbody hitBoneBody;
    public string hitBoneName;
    public GameObject instigator;
}

/// <summary>
/// Hasar uygulandıktan sonra geri dönen özet sonuç (hitmarker ve stil puanı için).
/// </summary>
public struct DamageResult
{
    public bool didHit;
    public bool isHeadshot;
    public bool killed;
    public bool healedPlayer;
    public float appliedDamage;
    public Vector3 hitPoint;
}

/// <summary>
/// Düşmanlar, kafatası/gövde hitbox'ları ve kırılabilir objeler için ortak hasar arayüzü.
/// </summary>
public interface IDamageable
{
    bool IsDead { get; }
    DamageResult TakeDamage(DamageInfo info);
}
