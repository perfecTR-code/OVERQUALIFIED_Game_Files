using System.Collections;
using UnityEngine;

/// <summary>
/// Mermi sıkınca (veya yakından [E] basınca) oyuncuyu Çatışma Arenası <-> Parkur & Test Odası
/// arasında ışınlayan etkileşimli düğme.
/// </summary>
public class ArenaTeleportButton : MonoBehaviour, IDamageable
{
    public bool IsDead => false;
    public PrototypeArenaManager.ArenaZone destinationZone = PrototypeArenaManager.ArenaZone.ParkourAndTestHall;
    public Renderer buttonRenderer;
    public Color idleColor = new Color(0.10f, 0.90f, 1.0f, 1f);
    public Color flashColor = new Color(1.0f, 0.95f, 0.45f, 1f);
    public float cooldown = 0.85f;
    public float interactKeyRange = 3.2f;

    private float _nextAllowedTime = 0f;
    private MaterialPropertyBlock _propBlock;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        if (buttonRenderer == null) buttonRenderer = GetComponent<Renderer>();
        _propBlock = new MaterialPropertyBlock();
        ApplyVisualColor(idleColor);
    }

    private void Update()
    {
        if (Time.time < _nextAllowedTime || Player1.Instance == null || Player1.Instance.IsDead)
            return;

        if (EnemyArenaSpawnerUI.IsMenuOpen || TuningProfileManager.IsMenuOpen || WeaponSwaySystem.IsMenuOpen)
            return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            Camera cam = Camera.main;
            Vector3 eye = cam != null ? cam.transform.position : Player1.Instance.transform.position + Vector3.up * 1.5f;
            if (Vector3.Distance(eye, transform.position) <= interactKeyRange)
            {
                ActivateTeleport();
            }
        }
    }

    public DamageResult TakeDamage(DamageInfo info)
    {
        ActivateTeleport();
        return new DamageResult
        {
            didHit = true,
            isHeadshot = false,
            killed = false,
            appliedDamage = info.amount,
            hitPoint = info.hitPoint
        };
    }

    private void ActivateTeleport()
    {
        if (Time.time < _nextAllowedTime) return;
        _nextAllowedTime = Time.time + cooldown;

        StartCoroutine(FlashRoutine());
        PrototypeArenaManager.Instance?.TeleportPlayerToZone(destinationZone);
    }

    private IEnumerator FlashRoutine()
    {
        ApplyVisualColor(flashColor);
        yield return new WaitForSecondsRealtime(0.22f);
        ApplyVisualColor(idleColor);
    }

    private void ApplyVisualColor(Color col)
    {
        if (buttonRenderer == null) return;
        if (_propBlock == null) _propBlock = new MaterialPropertyBlock();

        buttonRenderer.GetPropertyBlock(_propBlock);
        _propBlock.SetColor(BaseColorId, col);
        _propBlock.SetColor(ColorId, col);
        _propBlock.SetColor(EmissionColorId, col * 2.2f);
        buttonRenderer.SetPropertyBlock(_propBlock);
    }
}
