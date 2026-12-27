using UnityEngine;

/// <summary>
/// Tabanca Sürgüsü (Slide / BarrelGuard) Animasyonu
/// Bu script silahın üst sürgü objesine (Pistol_L_BarrelGuard) eklenir.
/// Ateş edildiğinde sürgü geriye doğru fırlar ve hızla başlangıç yerine geri döner.
/// </summary>
public class PistolSlide : MonoBehaviour
{
    [Header("Sürgü Geri Gitme Ayarları")]
    [Tooltip("Sürgünün lokal olarak kaç birim geri gideceği (Z ekseni)")]
    public float slideBackDistance = 0.035f;

    [Tooltip("Sürgünün toplam geri gidip gelme süresi (saniye)")]
    public float slideDuration = 0.07f;

    [Header("Ekstra Parça (Sight / Gez - İsteğe bağlı)")]
    [Tooltip("Sürgüyle birlikte geri kayması gereken parça (ör: Pistol_L_Sight)")]
    public Transform extraSlidePart;

    [Header("Mermi Kovanı Fırlatma (İsteğe bağlı)")]
    public GameObject shellCasePrefab;
    public Transform shellEjectPoint;
    public float shellEjectForce = 3f;
    public float shellEjectTorque = 5f;

    private const int ShellPoolSize = 16;

    private struct PooledShell
    {
        public GameObject go;
        public Rigidbody rb;
        public float disableTime;
    }

    private Vector3 _originLocalPos;
    private Vector3 _extraOriginLocalPos;
    private bool _isAnimating = false;
    public bool isAnimating => _isAnimating;
    private bool _initialized = false;
    private float _elapsed = 0f;
    private PooledShell[] _shellPool;
    private int _nextShellIndex = 0;
    private int _activeShellCount = 0;

    void Awake()
    {
        InitializePositions();
        enabled = false;
    }

    void OnEnable()
    {
        InitializePositions();
    }

    void OnDisable()
    {
        if (_isAnimating && _initialized)
        {
            transform.localPosition = _originLocalPos;
            if (extraSlidePart != null) extraSlidePart.localPosition = _extraOriginLocalPos;
            _isAnimating = false;
        }
        if (_shellPool != null)
        {
            for (int i = 0; i < _shellPool.Length; i++)
            {
                if (_shellPool[i].go != null && _shellPool[i].go.activeSelf)
                {
                    _shellPool[i].go.SetActive(false);
                }
            }
        }
        _activeShellCount = 0;
    }

    private void InitializePositions()
    {
        if (!_initialized)
        {
            _originLocalPos = transform.localPosition;
            if (extraSlidePart != null)
            {
                _extraOriginLocalPos = extraSlidePart.localPosition;
            }
            _initialized = true;
        }
    }

    /// <summary>
    /// Karakter.cs ateş ettiğinde çağrılır: slideScript.Fire();
    /// </summary>
    public void Fire()
    {
        InitializePositions();
        _isAnimating = true;
        _elapsed = 0f;
        EjectShell();
        enabled = true;
    }

    void Update()
    {
        if (_isAnimating)
        {
            float half = Mathf.Max(0.01f, slideDuration * 0.5f);
            float total = half * 2f;
            _elapsed += Time.deltaTime;

            if (_elapsed >= total)
            {
                transform.localPosition = _originLocalPos;
                if (extraSlidePart != null) extraSlidePart.localPosition = _extraOriginLocalPos;
                _isAnimating = false;
            }
            else if (_elapsed < half)
            {
                float factor = _elapsed / half;
                Vector3 delta = new Vector3(0f, 0f, -slideBackDistance * factor);
                transform.localPosition = _originLocalPos + delta;
                if (extraSlidePart != null) extraSlidePart.localPosition = _extraOriginLocalPos + delta;
            }
            else
            {
                float factor = (_elapsed - half) / half;
                Vector3 delta = new Vector3(0f, 0f, -slideBackDistance * (1f - factor));
                transform.localPosition = _originLocalPos + delta;
                if (extraSlidePart != null) extraSlidePart.localPosition = _extraOriginLocalPos + delta;
            }
        }

        if (_activeShellCount > 0 && _shellPool != null)
        {
            float now = Time.time;
            for (int i = 0; i < _shellPool.Length; i++)
            {
                if (_shellPool[i].go != null && _shellPool[i].go.activeSelf && now >= _shellPool[i].disableTime)
                {
                    _shellPool[i].go.SetActive(false);
                    _activeShellCount--;
                }
            }
        }

        if (!_isAnimating && _activeShellCount <= 0)
        {
            enabled = false;
        }
    }

    void EjectShell()
    {
        if (shellCasePrefab == null || shellEjectPoint == null) return;

        if (_shellPool == null)
        {
            _shellPool = new PooledShell[ShellPoolSize];
        }

        int slot = _nextShellIndex;
        _nextShellIndex = (_nextShellIndex + 1) % ShellPoolSize;

        if (_shellPool[slot].go == null)
        {
            GameObject created = Instantiate(shellCasePrefab, shellEjectPoint.position, shellEjectPoint.rotation);
            _shellPool[slot].go = created;
            _shellPool[slot].rb = created.GetComponent<Rigidbody>();
            _activeShellCount++;
        }
        else if (!_shellPool[slot].go.activeSelf)
        {
            _shellPool[slot].go.SetActive(true);
            _activeShellCount++;
        }

        GameObject shell = _shellPool[slot].go;
        shell.transform.SetPositionAndRotation(shellEjectPoint.position, shellEjectPoint.rotation);

        Rigidbody rb = _shellPool[slot].rb;
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            Vector3 ejectDir = shellEjectPoint.right + shellEjectPoint.up * 0.5f;
            ejectDir += Random.insideUnitSphere * 0.2f;
            rb.AddForce(ejectDir.normalized * shellEjectForce, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * shellEjectTorque, ForceMode.Impulse);
        }

        _shellPool[slot].disableTime = Time.time + 3f;
    }
}
