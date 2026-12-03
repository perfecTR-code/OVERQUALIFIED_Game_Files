using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tekmeyle fırlatılan dinamik fizik objelerine çalışma zamanında eklenir;
/// yüksek hızla bir düşmana çarptığında darbe hasarı ve sersemletme uygular.
/// </summary>
[DisallowMultipleComponent]
public class KickedPropHazard : MonoBehaviour
{
    [Header("Darbe Ayarları")]
    [SerializeField] private float minImpactSpeed = 5.0f;
    [SerializeField] private float armedDuration = 2.25f;
    [SerializeField] private float knockbackSpeed = 10.5f;
    [SerializeField] private int maxEnemyHits = 3;

    private Rigidbody _rb;
    private GameObject _instigator;
    private float _baseDamage = 45f;
    private float _staggerDuration = 0.85f;
    private float _armedTimer;
    private float _graceTimer;
    private bool _isArmed;
    private Vector3 _lastVelocity;
    private readonly HashSet<EnemyHealth> _hitEnemies = new HashSet<EnemyHealth>();

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    public void Arm(float damage, float staggerDuration, GameObject instigator)
    {
        if (_rb == null) _rb = GetComponent<Rigidbody>();
        _baseDamage = Mathf.Max(5f, damage);
        _staggerDuration = Mathf.Max(0.15f, staggerDuration);
        _instigator = instigator;
        _armedTimer = armedDuration;
        _graceTimer = 0.14f;
        _isArmed = true;
        _lastVelocity = _rb != null ? _rb.linearVelocity : Vector3.zero;
        _hitEnemies.Clear();
    }

    private void FixedUpdate()
    {
        if (!_isArmed) return;

        _armedTimer -= Time.fixedDeltaTime;
        if (_graceTimer > 0f) _graceTimer -= Time.fixedDeltaTime;

        if (_armedTimer <= 0f || _rb == null)
        {
            Disarm();
            return;
        }

        _lastVelocity = _rb.linearVelocity;

        if (_graceTimer <= 0f && _rb.linearVelocity.sqrMagnitude < 4.0f)
        {
            Disarm();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!_isArmed || collision == null || collision.collider == null) return;
        if (_instigator != null && collision.collider.transform.IsChildOf(_instigator.transform)) return;
        if (collision.collider.GetComponentInParent<Player1>() != null) return;

        float impactSpeed = Mathf.Max(
            collision.relativeVelocity.magnitude,
            Mathf.Max(_lastVelocity.magnitude, _rb != null ? _rb.linearVelocity.magnitude : 0f));

        if (impactSpeed < minImpactSpeed) return;

        EnemyHealth enemy = collision.collider.GetComponentInParent<EnemyHealth>();
        if (enemy == null || enemy.IsDead || _hitEnemies.Contains(enemy)) return;

        _hitEnemies.Add(enemy);

        ContactPoint contact = collision.contactCount > 0 ? collision.GetContact(0) : default;
        Vector3 hitPoint = collision.contactCount > 0 ? contact.point : enemy.transform.position + Vector3.up;
        Vector3 hitNormal = collision.contactCount > 0 ? contact.normal : -transform.forward;

        Vector3 hitDir = _lastVelocity.sqrMagnitude > 0.25f
            ? _lastVelocity.normalized
            : (enemy.transform.position - transform.position).normalized;
        if (hitDir.sqrMagnitude < 0.001f) hitDir = Vector3.forward;

        float speedScale = Mathf.Clamp(impactSpeed / 9.0f, 0.75f, 1.65f);
        DamageInfo info = new DamageInfo
        {
            amount = _baseDamage * speedScale,
            hitPoint = hitPoint,
            hitNormal = hitNormal,
            hitDirection = hitDir,
            impulseForce = 12f * speedScale,
            weaponId = PlayerKickController.KickHazardWeaponId,
            isHeadshot = false,
            instigator = _instigator
        };

        DamageResult result = enemy.TakeDamage(info);
        if (result.didHit)
        {
            if (!result.killed)
            {
                EnemyAI ai = enemy.GetComponent<EnemyAI>();
                if (ai != null)
                {
                    ai.ApplyKickKnockback(hitDir, knockbackSpeed * speedScale, _staggerDuration);
                }
            }

            CombatFeedbackUI.Instance?.NotifyHit(
                result.isHeadshot,
                result.killed,
                result.healedPlayer,
                PlayerKickController.KickHazardWeaponId);
        }

        if (_hitEnemies.Count >= maxEnemyHits)
        {
            Disarm();
        }
    }

    private void OnDisable()
    {
        Disarm();
    }

    private void Disarm()
    {
        _isArmed = false;
        _hitEnemies.Clear();
    }
}
