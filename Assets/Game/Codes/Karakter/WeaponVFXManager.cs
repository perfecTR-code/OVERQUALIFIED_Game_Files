using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Silah VFX ve Mermi Vuruş Yönetim Sistemi (WeaponVFXManager).
/// DUSK ve Turbo Overkill tarzı tok, abartılı ve doyurucu retro-FPS combat hissiyatı sunar:
/// 1. Pompalı (Shotgun): Odayı aydınlatan devasa 4-Plane flaş, yoğun kıvılcım ve yüksek menzilli dinamik ışık patlaması.
/// 2. Tabanca (Pistol): Keskin, parlak ve seri namlu alevi ve anlık ışık.
/// 3. Mermi Vuruşları & Delikler: Duvara veya zemine çarptığında anlık alev patlaması, kıvılcım ve delik sticker'ı (decal).
/// 4. Canlı Arayüz (F10): Oyundan çıkmadan tüm parlaklık, boyut ve efekt ayarlarını test edebileceğin pratik menü.
/// </summary>
public class WeaponVFXManager : MonoBehaviour
{
    public static WeaponVFXManager Instance { get; private set; }

    [System.Serializable]
    public class MuzzleFlashConfig
    {
        public string weaponName = "Weapon";
        public GameObject muzzlePrefab;
        [Range(0.2f, 5.0f)] public float scaleMultiplier = 1.0f;
        [Range(0.5f, 25.0f)] public float lightIntensity = 5.0f;
        [Range(2.0f, 40.0f)] public float lightRange = 12.0f;
        public Color lightColor = new Color(1f, 0.7f, 0.2f);
        public float lightDuration = 0.05f;
    }

    [Header("=== SİLAH NAMLU ALEVİ (MUZZLE FLASH) KONFİGÜRASYONLARI ===")]
    [Tooltip("Tabanca (Pistol) Efekt Ayarları")]
    public MuzzleFlashConfig pistolConfig = new MuzzleFlashConfig
    {
        weaponName = "Pistol",
        scaleMultiplier = 1.3f,
        lightIntensity = 4.5f,
        lightRange = 9.0f,
        lightColor = new Color(1f, 0.75f, 0.25f),
        lightDuration = 0.045f
    };

    [Tooltip("Pompalı (Shotgun - DUSK Tarzı Devasa Patlama) Efekt Ayarları")]
    public MuzzleFlashConfig shotgunConfig = new MuzzleFlashConfig
    {
        weaponName = "Shotgun",
        scaleMultiplier = 2.4f,
        lightIntensity = 12.0f,
        lightRange = 20.0f,
        lightColor = new Color(1f, 0.65f, 0.15f),
        lightDuration = 0.08f
    };

    [Tooltip("Tüfek (AK-74) Efekt Ayarları")]
    public MuzzleFlashConfig rifleConfig = new MuzzleFlashConfig
    {
        weaponName = "Rifle",
        scaleMultiplier = 1.5f,
        lightIntensity = 5.5f,
        lightRange = 13.0f,
        lightColor = new Color(1f, 0.70f, 0.20f),
        lightDuration = 0.05f
    };

    [Header("=== MERMİ ÇARPMALARI & DELİK STICKERLARI (IMPACT & DECALS) ===")]
    [Tooltip("Beton/Taş zemin vuruş prefabı (Toz, kıvılcım ve mermi deliği içerir)")]
    public GameObject impactConcretePrefab;

    [Tooltip("Metal zemin vuruş prefabı (Ağır kıvılcım ve metal deliği içerir)")]
    public GameObject impactMetalPrefab;

    [Tooltip("Ahşap zemin vuruş prefabı (Kıymık ve ahşap deliği içerir)")]
    public GameObject impactWoodPrefab;

    [Tooltip("Toprak/Zemin vuruş prefabı")]
    public GameObject impactDirtPrefab;

    [Tooltip("Çarptığı zeminde anlık alev patlaması çıksın mı? (DUSK / Turbo Overkill tarzı)")]
    public bool enableImpactFlames = true;

    [Tooltip("Zemindeki anlık alev patlama prefabı (WFX_Explosion Small)")]
    public GameObject impactFlamePrefab;

    [Range(0.2f, 3.0f)]
    public float impactScale = 1.0f;

    [Tooltip("Mermi delikleri duvarda kaç saniye kalsın?")]
    [Range(5f, 60f)]
    public float decalLifetime = 20f;

    [Header("=== CANLI ARAYÜZ (IN-GAME TWEAK MENU) ===")]
    [Tooltip("Oyun içi ayar menüsünü açma/kapatma tuşu")]
    public KeyCode menuToggleKey = KeyCode.F10;
    public bool enableInGameMenu = true;
    private bool _showMenu = false;
    public static bool IsMenuOpen => Instance != null && Instance._showMenu;
    private Rect _windowRect = new Rect(20, 20, 430, 560);
    private Vector2 _scrollPos = Vector2.zero;

    // Dinamik Işık Havuzu (Garbage Collector ve FPS drop oluşturmaz)
    private Light _flashLight;
    private Coroutine _flashLightRoutine;
    private readonly Dictionary<Material, Material> _urpRepairedMats = new Dictionary<Material, Material>();
    private readonly List<Material> _ownedRepairedMaterials = new List<Material>();
    private const string PrefsKey = "WeaponVFXManager_ConfigV1";
    private string _startupBaselineJson = "";
    private float _saveFeedbackTimer = 0f;
    private string _saveFeedbackMessage = "";

    [Serializable]
    private class VfxSaveData
    {
        public int version = 1;
        public float impactScale = 1.0f;
        public float decalLifetime = 20f;
        public bool enableImpactFlames = true;
        public float pistolScale = 1.3f;
        public float pistolLightIntensity = 4.5f;
        public float pistolLightRange = 9.0f;
        public float shotgunScale = 2.4f;
        public float shotgunLightIntensity = 12.0f;
        public float shotgunLightRange = 20.0f;
        public float rifleScale = 1.5f;
        public float rifleLightIntensity = 5.5f;
        public float rifleLightRange = 13.0f;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        SetupFlashLight();
        AutoLoadAssets();
        if (PlayerPrefs.HasKey(PrefsKey))
        {
            ImportFromJson(PlayerPrefs.GetString(PrefsKey));
        }
        _startupBaselineJson = ExportToJson();
    }

    void OnDisable()
    {
        if (_flashLightRoutine != null)
        {
            StopCoroutine(_flashLightRoutine);
            _flashLightRoutine = null;
        }
        if (_flashLight != null)
        {
            _flashLight.enabled = false;
        }
    }

    void OnDestroy()
    {
        for (int i = 0; i < _ownedRepairedMaterials.Count; i++)
        {
            if (_ownedRepairedMaterials[i] != null) Destroy(_ownedRepairedMaterials[i]);
        }
        _ownedRepairedMaterials.Clear();
        _urpRepairedMats.Clear();
        if (Instance == this) Instance = null;
    }

    void SetupFlashLight()
    {
        if (_flashLight == null)
        {
            GameObject lightObj = new GameObject("MuzzleFlash_DynamicLight");
            lightObj.transform.SetParent(transform, false);
            _flashLight = lightObj.AddComponent<Light>();
            _flashLight.type = LightType.Point;
            _flashLight.shadows = LightShadows.None; // Performans için
            _flashLight.enabled = false;
        }
    }

    /// <summary>
    /// Silah ateşlendiğinde namlu alevini ve anlık dinamik ışığı patlatır.
    /// </summary>
    public void TriggerMuzzleFlash(int gunID, bool isLeftHand)
    {
        MuzzleFlashConfig cfg = GetConfig(gunID);
        if (cfg == null) return;

        Transform muzzleTr = GetMuzzleTransform(gunID, isLeftHand);
        Vector3 spawnPos = muzzleTr != null ? muzzleTr.position : (Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 0.5f : transform.position);
        Quaternion spawnRot = muzzleTr != null ? muzzleTr.rotation : (Camera.main != null ? Camera.main.transform.rotation : transform.rotation);

        // 1. Partikül Efektini Doğur
        if (cfg.muzzlePrefab != null)
        {
            GameObject flashObj = Instantiate(cfg.muzzlePrefab, spawnPos, spawnRot);
            EnsureUrpMaterials(flashObj);
            flashObj.transform.localScale = Vector3.one * cfg.scaleMultiplier;
            // Silahla birlikte hafif hareket etmesi için opsiyonel parenting
            if (muzzleTr != null)
            {
                flashObj.transform.SetParent(muzzleTr, true);
            }
            FPSWeaponOverlayCamera.AssignViewmodelLayer(flashObj);
            Destroy(flashObj, 0.4f);
        }

        // 2. Dinamik Işık Patlaması (Odayı anlık aydınlatma)
        if (_flashLight != null)
        {
            _flashLight.transform.position = spawnPos;
            if (_flashLightRoutine != null) StopCoroutine(_flashLightRoutine);
            _flashLightRoutine = StartCoroutine(FlashLightRoutine(cfg.lightIntensity, cfg.lightRange, cfg.lightColor, cfg.lightDuration));
        }
    }

    private IEnumerator FlashLightRoutine(float intensity, float range, Color col, float duration)
    {
        _flashLight.color = col;
        _flashLight.range = range;
        _flashLight.intensity = intensity;
        _flashLight.enabled = true;

        float half = duration * 0.5f;
        yield return new WaitForSeconds(half);

        float elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            _flashLight.intensity = Mathf.Lerp(intensity, 0f, elapsed / half);
            yield return null;
        }

        _flashLight.enabled = false;
        _flashLightRoutine = null;
    }

    private static bool IsBlockedImpactSurface(Collider hitCollider)
    {
        if (hitCollider == null) return false;
        if (hitCollider.gameObject.layer == 2) return true;
        if (hitCollider.CompareTag("Enemy")) return true;

        string colName = hitCollider.name;
        if (colName.StartsWith("CS_Blood", StringComparison.Ordinal)
            || colName.StartsWith("Blood", StringComparison.Ordinal)
            || colName.StartsWith("_BodyBulletWound", StringComparison.Ordinal)
            || colName.StartsWith("_Gore", StringComparison.Ordinal)
            || colName.StartsWith("_Severed", StringComparison.Ordinal)
            || colName.StartsWith("_PoppedHelmet", StringComparison.Ordinal))
        {
            return true;
        }

        return hitCollider.GetComponentInParent<EnemyHealth>() != null
            || hitCollider.GetComponentInParent<EnemyHitbox>() != null
            || hitCollider.GetComponentInParent<EnemyRagdollController>() != null
            || hitCollider.GetComponentInParent<EnemyAI>() != null
            || hitCollider.GetComponentInParent<EnemyGoreSystem>() != null
            || hitCollider.GetComponentInParent<EnemyWeaponSocket>() != null
            || hitCollider.GetComponentInParent<Player1>() != null;
    }

    /// <summary>
    /// Merminin çarptığı zemine göre kıvılcım, alev ve delik sticker'ı (decal) yerleştirir.
    /// </summary>
    public void TriggerImpact(Vector3 hitPoint, Vector3 hitNormal, Collider hitCollider, int gunType)
    {
        if (IsBlockedImpactSurface(hitCollider))
            return;

        GameObject prefab = impactConcretePrefab;

        // Yüzey tipini isim veya tag'den otomatik tespit et
        if (hitCollider != null)
        {
            string n = (hitCollider.name + " " + (hitCollider.sharedMaterial != null ? hitCollider.sharedMaterial.name : "")).ToLower();
            if (n.Contains("metal") || n.Contains("iron") || n.Contains("steel"))
            {
                prefab = impactMetalPrefab != null ? impactMetalPrefab : impactConcretePrefab;
            }
            else if (n.Contains("wood") || n.Contains("plank") || n.Contains("door"))
            {
                prefab = impactWoodPrefab != null ? impactWoodPrefab : impactConcretePrefab;
            }
            else if (n.Contains("dirt") || n.Contains("terrain") || n.Contains("ground") || n.Contains("sand"))
            {
                prefab = impactDirtPrefab != null ? impactDirtPrefab : impactConcretePrefab;
            }
        }

        Quaternion hitRot = Quaternion.LookRotation(hitNormal);
        Vector3 spawnPos = hitPoint + (hitNormal * 0.003f); // Z-fighting'i önlemek için minik pay

        // 1. Standart Vuruş ve Mermi Deliği (WarFX Decal)
        if (prefab != null)
        {
            GameObject impactObj = Instantiate(prefab, spawnPos, hitRot);
            EnsureUrpMaterials(impactObj);
            impactObj.transform.localScale = Vector3.one * (gunType == 2 ? impactScale * 1.3f : impactScale);

            // Hareketli nesnelere (ör: kapı, kutu) yapışması için parent yap
            if (hitCollider != null && hitCollider.transform != null)
            {
                impactObj.transform.SetParent(hitCollider.transform, true);
            }

            // Süre sonunda temizle
            Destroy(impactObj, decalLifetime);
        }

        // 2. Anlık Çarpma Alevi (Kullanıcının "çarptığı zeminde alev çıksın" talebi)
        if (enableImpactFlames && impactFlamePrefab != null)
        {
            GameObject flameObj = Instantiate(impactFlamePrefab, spawnPos, hitRot);
            EnsureUrpMaterials(flameObj);
            flameObj.transform.localScale = Vector3.one * (gunType == 2 ? 0.35f : 0.20f);
            Destroy(flameObj, 0.3f);
        }
    }

    private Transform GetMuzzleTransform(int gunID, bool isLeftHand)
    {
        Player1 player = Player1.Instance != null ? Player1.Instance : FindFirstObjectByType<Player1>();
        if (player == null) return null;

        GameObject weaponObj = null;
        if (isLeftHand)
        {
            if (gunID == 1) weaponObj = player.Dual_Pistol;
            else if (gunID == 2) weaponObj = player.Dual_Shotgun;
            else if (gunID == 3) weaponObj = player.Dual_Rifle;
        }
        else
        {
            if (gunID == 1) weaponObj = player.Pistol;
            else if (gunID == 2) weaponObj = player.Shotgun;
            else if (gunID == 3) weaponObj = player.Rifle;
        }

        if (weaponObj != null && weaponObj.activeInHierarchy)
        {
            WeaponMuzzlePoint muzzlePoint = weaponObj.GetComponentInChildren<WeaponMuzzlePoint>(true);
            if (muzzlePoint != null)
            {
                return muzzlePoint.transform;
            }

            foreach (Transform t in weaponObj.GetComponentsInChildren<Transform>(true))
            {
                string name = t.name.ToLower();
                if (name.Contains("barrel") || name.Contains("muzzle") || name.Contains("fire_point"))
                {
                    return t;
                }
            }
            return weaponObj.transform;
        }

        return player.Fire_Point != null ? player.Fire_Point : (Camera.main != null ? Camera.main.transform : transform);
    }

    public MuzzleFlashConfig GetConfig(int gunID)
    {
        if (gunID == 1) return pistolConfig;
        if (gunID == 2) return shotgunConfig;
        if (gunID == 3) return rifleConfig;
        return pistolConfig;
    }

    // =========================================================================
    // CANLI OYUN İÇİ AYAR MENÜSÜ (F10 ARAYÜZÜ)
    // =========================================================================
    void Update()
    {
        if (_saveFeedbackTimer > 0f)
        {
            _saveFeedbackTimer -= Time.unscaledDeltaTime;
        }

        if (Player1.Instance != null && Player1.Instance.IsDead)
        {
            if (_showMenu) _showMenu = false;
            return;
        }

        if (enableInGameMenu && Input.GetKeyDown(menuToggleKey))
        {
            _showMenu = !_showMenu;
            if (_showMenu)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                if (!WeaponSwaySystem.IsMenuOpen && !RifleAnimationTweakUI.IsMenuOpen && !EnemyArenaSpawnerUI.IsMenuOpen && !AudioTweakUI.IsMenuOpen
                    && (Player1.Instance == null || !Player1.Instance.IsDead))
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }
    }

    void OnGUI()
    {
        if (!_showMenu || !enableInGameMenu) return;

        float maxH = Mathf.Max(320f, Screen.height - 40f);
        float maxW = Mathf.Max(380f, Screen.width - 40f);
        _windowRect.width = Mathf.Min(430f, maxW);
        _windowRect.height = Mathf.Min(560f, maxH);
        _windowRect.x = Mathf.Clamp(_windowRect.x, 10f, Mathf.Max(10f, Screen.width - _windowRect.width - 10f));
        _windowRect.y = Mathf.Clamp(_windowRect.y, 10f, Mathf.Max(10f, Screen.height - _windowRect.height - 10f));

        GUI.backgroundColor = new Color(0.12f, 0.12f, 0.16f, 0.95f);
        _windowRect = GUI.Window(999, _windowRect, DrawTweakWindow, "🔥 VFX KONTROL MERKEZİ [F10]");
    }

    private void DrawMuzzleScaleRowWithTest(string label, ref float scaleVal, float min, float max, int gunId, Player1 player)
    {
        bool isDual = player != null && player.Dual_Weapon_Mode;
        GUILayout.BeginHorizontal();
        GUILayout.Label($"{label}: {scaleVal:F1}x", GUILayout.Width(140));
        scaleVal = GUILayout.HorizontalSlider(scaleVal, min, max);
        Color prev = GUI.color;
        GUI.color = new Color(1f, 0.55f, 0.25f);
        if (isDual)
        {
            if (GUILayout.Button("🔥 Sol", GUILayout.Width(52), GUILayout.Height(20)))
            {
                TriggerMuzzleFlash(gunId, true);
            }
            if (GUILayout.Button("🔥 Sağ", GUILayout.Width(52), GUILayout.Height(20)))
            {
                TriggerMuzzleFlash(gunId, false);
            }
        }
        else
        {
            if (GUILayout.Button("🔥 Test", GUILayout.Width(68), GUILayout.Height(20)))
            {
                TriggerMuzzleFlash(gunId, false);
            }
        }
        GUI.color = prev;
        GUILayout.EndHorizontal();
    }

    void DrawTweakWindow(int windowID)
    {
        Player1 player = Player1.Instance != null ? Player1.Instance : FindFirstObjectByType<Player1>();

        GUILayout.Space(4);
        _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

        GUILayout.Label("<b>--- AK-74 (TÜFEK) AYARLARI ---</b>");
        DrawMuzzleScaleRowWithTest("Flaş Boyutu", ref rifleConfig.scaleMultiplier, 0.5f, 4.0f, 3, player);

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Işık Parlaklığı: {rifleConfig.lightIntensity:F1}", GUILayout.Width(140));
        rifleConfig.lightIntensity = GUILayout.HorizontalSlider(rifleConfig.lightIntensity, 1.0f, 20.0f);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Işık Menzili: {rifleConfig.lightRange:F0}m", GUILayout.Width(140));
        rifleConfig.lightRange = GUILayout.HorizontalSlider(rifleConfig.lightRange, 5.0f, 30.0f);
        GUILayout.EndHorizontal();

        GUILayout.Space(10);
        GUILayout.Label("<b>--- POMPALI (SHOTGUN) AYARLARI ---</b>");
        DrawMuzzleScaleRowWithTest("Flaş Boyutu", ref shotgunConfig.scaleMultiplier, 0.5f, 4.0f, 2, player);

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Işık Parlaklığı: {shotgunConfig.lightIntensity:F1}", GUILayout.Width(140));
        shotgunConfig.lightIntensity = GUILayout.HorizontalSlider(shotgunConfig.lightIntensity, 1.0f, 25.0f);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Işık Menzili: {shotgunConfig.lightRange:F0}m", GUILayout.Width(140));
        shotgunConfig.lightRange = GUILayout.HorizontalSlider(shotgunConfig.lightRange, 5.0f, 35.0f);
        GUILayout.EndHorizontal();

        GUILayout.Space(10);
        GUILayout.Label("<b>--- TABANCA (PISTOL) AYARLARI ---</b>");
        DrawMuzzleScaleRowWithTest("Flaş Boyutu", ref pistolConfig.scaleMultiplier, 0.5f, 3.0f, 1, player);

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Işık Parlaklığı: {pistolConfig.lightIntensity:F1}", GUILayout.Width(140));
        pistolConfig.lightIntensity = GUILayout.HorizontalSlider(pistolConfig.lightIntensity, 1.0f, 15.0f);
        GUILayout.EndHorizontal();

        GUILayout.Space(10);
        GUILayout.Label("<b>--- MERMİ VURUŞU & ZEMİN DELİKLERİ ---</b>");
        enableImpactFlames = GUILayout.Toggle(enableImpactFlames, " Çarptığı Yerde Anlık Alev Patlaması Çıksın");
        
        GUILayout.BeginHorizontal();
        GUILayout.Label($"Vuruş Efekt Boyutu: {impactScale:F1}x", GUILayout.Width(140));
        impactScale = GUILayout.HorizontalSlider(impactScale, 0.5f, 2.5f);
        GUILayout.EndHorizontal();

        GUILayout.EndScrollView();

        if (_saveFeedbackTimer > 0f && !string.IsNullOrEmpty(_saveFeedbackMessage))
        {
            GUI.color = new Color(0.45f, 1f, 0.55f);
            GUILayout.Label($"<b>{_saveFeedbackMessage}</b>");
            GUI.color = Color.white;
        }

        GUILayout.Space(8);
        GUILayout.BeginHorizontal();
        GUI.color = new Color(0.35f, 0.85f, 0.45f);
        if (GUILayout.Button("💾 KAYDET"))
        {
            SaveSettings();
        }

        GUI.color = new Color(0.95f, 0.75f, 0.30f);
        if (GUILayout.Button("🔄 SIFIRLA"))
        {
            ResetToLastSaved();
        }

        GUI.color = Color.white;
        if (GUILayout.Button("KAPAT [F10]"))
        {
            _showMenu = false;
            if (!WeaponSwaySystem.IsMenuOpen
                && !RifleAnimationTweakUI.IsMenuOpen
                && !EnemyArenaSpawnerUI.IsMenuOpen
                && !AudioTweakUI.IsMenuOpen
                && !ArmatureDepthTweakUI.IsMenuOpen
                && !TuningProfileManager.IsMenuOpen
                && (Player1.Instance == null || !Player1.Instance.IsDead))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
        GUILayout.EndHorizontal();

        GUI.DragWindow(new Rect(0, 0, 10000, 25));
    }

    public void SaveSettings()
    {
        string json = ExportToJson();
        _startupBaselineJson = json;
        PlayerPrefs.SetString(PrefsKey, json);
        PlayerPrefs.Save();
        _saveFeedbackMessage = "✓ VFX ayarları kaydedildi!";
        _saveFeedbackTimer = 2.5f;
    }

    public void ResetToLastSaved()
    {
        string savedJson = PlayerPrefs.HasKey(PrefsKey) ? PlayerPrefs.GetString(PrefsKey, "") : "";
        if (string.IsNullOrEmpty(savedJson)) savedJson = _startupBaselineJson;
        if (!string.IsNullOrEmpty(savedJson))
        {
            ImportFromJson(savedJson);
        }
        _saveFeedbackMessage = "✓ Son kaydedilen VFX ayarlarına döndürüldü!";
        _saveFeedbackTimer = 2.5f;
    }

    public string ExportToJson()
    {
        VfxSaveData data = new VfxSaveData
        {
            impactScale = impactScale,
            decalLifetime = decalLifetime,
            enableImpactFlames = enableImpactFlames,
            pistolScale = pistolConfig.scaleMultiplier,
            pistolLightIntensity = pistolConfig.lightIntensity,
            pistolLightRange = pistolConfig.lightRange,
            shotgunScale = shotgunConfig.scaleMultiplier,
            shotgunLightIntensity = shotgunConfig.lightIntensity,
            shotgunLightRange = shotgunConfig.lightRange,
            rifleScale = rifleConfig.scaleMultiplier,
            rifleLightIntensity = rifleConfig.lightIntensity,
            rifleLightRange = rifleConfig.lightRange
        };
        return JsonUtility.ToJson(data);
    }

    public void ImportFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        VfxSaveData data = null;
        try
        {
            data = JsonUtility.FromJson<VfxSaveData>(json);
        }
        catch
        {
            return;
        }
        if (data == null || data.version < 1) return;

        impactScale = Mathf.Clamp(data.impactScale, 0.2f, 3.0f);
        decalLifetime = Mathf.Clamp(data.decalLifetime, 5f, 60f);
        enableImpactFlames = data.enableImpactFlames;
        pistolConfig.scaleMultiplier = Mathf.Clamp(data.pistolScale, 0.2f, 5.0f);
        pistolConfig.lightIntensity = Mathf.Clamp(data.pistolLightIntensity, 0.5f, 25.0f);
        pistolConfig.lightRange = Mathf.Clamp(data.pistolLightRange, 2.0f, 40.0f);
        shotgunConfig.scaleMultiplier = Mathf.Clamp(data.shotgunScale, 0.2f, 5.0f);
        shotgunConfig.lightIntensity = Mathf.Clamp(data.shotgunLightIntensity, 0.5f, 25.0f);
        shotgunConfig.lightRange = Mathf.Clamp(data.shotgunLightRange, 2.0f, 40.0f);
        rifleConfig.scaleMultiplier = Mathf.Clamp(data.rifleScale, 0.2f, 5.0f);
        rifleConfig.lightIntensity = Mathf.Clamp(data.rifleLightIntensity, 0.5f, 25.0f);
        rifleConfig.lightRange = Mathf.Clamp(data.rifleLightRange, 2.0f, 40.0f);
    }

    private void EnsureUrpMaterials(GameObject root)
    {
        if (root == null) return;
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;
            Material[] mats = r.sharedMaterials;
            bool dirty = false;
            for (int m = 0; m < mats.Length; m++)
            {
                Material orig = mats[m];
                if (orig == null) continue;
                string shName = orig.shader != null ? orig.shader.name : "";
                bool isValidUrp = shName.StartsWith("Universal Render Pipeline/")
                    || shName == "Sprites/Default"
                    || shName.StartsWith("UI/");
                if (!isValidUrp)
                {
                    mats[m] = GetOrCreateUrpMaterial(orig);
                    dirty = true;
                }
            }
            if (dirty)
            {
                r.sharedMaterials = mats;
            }
        }
    }

    private Material GetOrCreateUrpMaterial(Material orig)
    {
        if (_urpRepairedMats.TryGetValue(orig, out Material cached) && cached != null)
        {
            return cached;
        }

        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");

        Material clone = new Material(sh);
        clone.name = orig.name + "_URPRepaired";
        clone.hideFlags = HideFlags.DontSave;

        Texture mainTex = null;
        if (orig.HasProperty("_MainTex")) mainTex = orig.GetTexture("_MainTex");
        if (mainTex == null && orig.HasProperty("_BaseMap")) mainTex = orig.GetTexture("_BaseMap");

        if (mainTex != null)
        {
            if (clone.HasProperty("_BaseMap")) clone.SetTexture("_BaseMap", mainTex);
            if (clone.HasProperty("_MainTex")) clone.SetTexture("_MainTex", mainTex);
        }

        Color col = Color.white;
        if (orig.HasProperty("_TintColor")) col = orig.GetColor("_TintColor");
        else if (orig.HasProperty("_BaseColor")) col = orig.GetColor("_BaseColor");
        else if (orig.HasProperty("_Color")) col = orig.GetColor("_Color");

        if (clone.HasProperty("_BaseColor")) clone.SetColor("_BaseColor", col);
        if (clone.HasProperty("_Color")) clone.SetColor("_Color", col);

        string lowerShader = orig.shader != null ? orig.shader.name.ToLowerInvariant() : "";
        string lowerName = orig.name.ToLowerInvariant();
        bool isAdditive = lowerShader.Contains("add")
            || lowerName.Contains("flame")
            || lowerName.Contains("fire")
            || lowerName.Contains("spark")
            || lowerName.Contains("muzzle")
            || lowerName.Contains("flash");

        if (clone.HasProperty("_Surface")) clone.SetFloat("_Surface", 1f);
        if (clone.HasProperty("_ZWrite")) clone.SetFloat("_ZWrite", 0f);
        if (clone.HasProperty("_Blend")) clone.SetFloat("_Blend", isAdditive ? 2f : 0f);
        if (clone.HasProperty("_SrcBlend")) clone.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (clone.HasProperty("_DstBlend")) clone.SetFloat("_DstBlend", isAdditive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        if (clone.HasProperty("_ColorMode")) clone.SetFloat("_ColorMode", 0f);

        clone.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        clone.SetOverrideTag("RenderType", "Transparent");
        clone.renderQueue = 3000;

        _urpRepairedMats[orig] = clone;
        _ownedRepairedMaterials.Add(clone);
        return clone;
    }

    /// <summary>
    /// WarFX klasöründeki hazır prefablari otomatik olarak hafızaya çeker.
    /// </summary>
    public void AutoLoadAssets()
    {
#if UNITY_EDITOR
        string basePath = "Assets/JMO Assets/WarFX/_Effects/";
        if (pistolConfig.muzzlePrefab == null)
            pistolConfig.muzzlePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(basePath + "MuzzleFlashes/FPS/WFX_MF FPS RIFLE1.prefab");

        if (shotgunConfig.muzzlePrefab == null)
            shotgunConfig.muzzlePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(basePath + "MuzzleFlashes/4Planes/WFX_MF 4P RIFLE3.prefab");

        if (rifleConfig.muzzlePrefab == null)
            rifleConfig.muzzlePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(basePath + "MuzzleFlashes/FPS/WFX_MF FPS RIFLE2.prefab");

        if (impactConcretePrefab == null)
            impactConcretePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(basePath + "Bullet Impacts/+ Bullet Hole/Lit/WFX_BImpact Concrete + Hole Lit.prefab");

        if (impactMetalPrefab == null)
            impactMetalPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(basePath + "Bullet Impacts/+ Bullet Hole/Lit/WFX_BImpact Metal + Hole Lit.prefab");

        if (impactWoodPrefab == null)
            impactWoodPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(basePath + "Bullet Impacts/+ Bullet Hole/Lit/WFX_BImpact Wood + Hole Lit.prefab");

        if (impactDirtPrefab == null)
            impactDirtPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(basePath + "Bullet Impacts/+ Bullet Hole/WFX_BImpact Dirt + Hole.prefab");

        if (impactFlamePrefab == null)
            impactFlamePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(basePath + "Explosions/WFX_Explosion Small.prefab");
#endif
    }

    void Reset()
    {
        AutoLoadAssets();
    }
}
