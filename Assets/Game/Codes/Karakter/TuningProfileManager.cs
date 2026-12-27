using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;

/// <summary>
/// [F11] Merkezi Ayar Paylaşım ve A/B Karşılaştırma Sistemi.
/// F4, F5, F6, F8, F9, F10 ve Crosshair ayarlarının tamamını tek bir .json dosyasına
/// (uygulamanın yanındaki "Ayarlar" klasörüne veya Masaüstüne) kaydeder ve canlı yükler.
/// </summary>
[DisallowMultipleComponent]
public class TuningProfileManager : MonoBehaviour
{
    public static TuningProfileManager Instance { get; private set; }
    public static bool IsMenuOpen => Instance != null && Instance._showMenu;

    [Header("=== MENÜ KONTROLÜ (F11) ===")]
    public KeyCode menuToggleKey = KeyCode.F11;
    public bool enableInGameMenu = true;
    public bool showCornerHotkeyHint = true;

    [Serializable]
    public class MasterTuningProfile
    {
        public int version = 1;
        public string profileName = "arkadas_ayari";
        public string authorNote = "";
        public string savedAt = "";

        public string enemyControlJson = "";
        public string swatCalibShooterJson = "";
        public string swatCalibSkirmisherJson = "";
        public string swatCalibRusherJson = "";
        public string armatureDepthJson = "";
        public string audioTweakJson = "";
        public string rifleAnimJson = "";
        public string weaponSwayJson = "";
        public string characterAndBobJson = "";
        public string crosshairJson = "";
        public string weaponVfxJson = "";
    }

    private struct ProfileFileEntry
    {
        public string fullPath;
        public string displayLabel;
        public MasterTuningProfile parsed;
    }

    private bool _showMenu = false;
    private Rect _windowRect = new Rect(30, 30, 560, 620);
    private Vector2 _scrollPos = Vector2.zero;

    private string _profileNameInput = "arkadas_v1";
    private string _noteInput = "Hareket / silah hissiyatı ayarı";
    private string _statusMessage = "";
    private float _statusTimer = 0f;
    private string _lastSavedPath = "";
    private readonly List<ProfileFileEntry> _discoveredFiles = new List<ProfileFileEntry>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        if (Instance != null) return;
        TuningProfileManager existing = FindFirstObjectByType<TuningProfileManager>();
        if (existing != null) return;

        GameObject go = new GameObject("_TuningProfileManager");
        DontDestroyOnLoad(go);
        go.AddComponent<TuningProfileManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        _guiRelay = OnGuiRelay.Create(gameObject, DrawGuiInternal, false);
        _guiRelay.SetActive(true);
    }

    private OnGuiRelay _guiRelay;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (_statusTimer > 0f)
        {
            _statusTimer = Mathf.Max(0f, _statusTimer - Time.unscaledDeltaTime);
        }

        if (Player1.Instance != null && Player1.Instance.IsDead)
        {
            if (_showMenu) SetMenuVisible(false);
            if (_guiRelay != null) _guiRelay.SetActive(false);
            return;
        }

        if (PauseMenuUI.IsPaused)
        {
            return;
        }

        if (enableInGameMenu && Input.GetKeyDown(menuToggleKey))
        {
            SetMenuVisible(!_showMenu);
        }

        if (_guiRelay != null)
        {
            bool dead = Player1.Instance != null && Player1.Instance.IsDead;
            _guiRelay.SetActive(!dead);
            _guiRelay.SetUseLayout(_showMenu);
        }
    }

    public void SetMenuVisible(bool visible)
    {
        _showMenu = visible;
        if (_showMenu)
        {
            RefreshFileList();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!PauseMenuUI.IsPaused
                 && !WeaponSwaySystem.IsMenuOpen
                 && !WeaponVFXManager.IsMenuOpen
                 && !RifleAnimationTweakUI.IsMenuOpen
                 && !AudioTweakUI.IsMenuOpen
                 && !EnemyArenaSpawnerUI.IsMenuOpen
                 && !EnemyAnimationControlUI.IsMenuOpen
                 && !ArmatureDepthTweakUI.IsMenuOpen
                 && (Player1.Instance == null || !Player1.Instance.IsDead))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public static string GetPrimaryProfilesDirectory()
    {
        DirectoryInfo parent = Directory.GetParent(Application.dataPath);
        string root = parent != null ? parent.FullName : Application.persistentDataPath;
        return Path.Combine(root, "Ayarlar");
    }

    public static string GetDesktopProfilesDirectory()
    {
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (string.IsNullOrEmpty(desktop)) return GetPrimaryProfilesDirectory();
        return Path.Combine(desktop, "OVERQUALIFIED_Ayarlar");
    }

    private static void EnsureDirectoryExists(string dir)
    {
        try
        {
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning($"[TuningProfileManager] Klasör oluşturulamadı ({dir}): {ex.Message}");
        }
    }

    public MasterTuningProfile CaptureCurrentProfile(string profileName, string note)
    {
        var p = new MasterTuningProfile
        {
            version = 1,
            profileName = SanitizeFileName(string.IsNullOrWhiteSpace(profileName) ? "ayar_profili" : profileName),
            authorNote = note ?? "",
            savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };

        if (EnemyAnimationControlUI.Instance != null)
        {
            p.enemyControlJson = EnemyAnimationControlUI.Instance.ExportToJson();
        }
        p.swatCalibShooterJson = EnemyWeaponPoseStudio.ExportCalibrationJson(EnemyArchetype.Shooter);
        p.swatCalibSkirmisherJson = EnemyWeaponPoseStudio.ExportCalibrationJson(EnemyArchetype.Skirmisher);
        p.swatCalibRusherJson = EnemyWeaponPoseStudio.ExportCalibrationJson(EnemyArchetype.Rusher);

        ArmatureDepthTweakUI arm = ArmatureDepthTweakUI.Instance != null ? ArmatureDepthTweakUI.Instance : FindFirstObjectByType<ArmatureDepthTweakUI>();
        if (arm != null) p.armatureDepthJson = arm.ExportToJson();

        AudioTweakUI audio = AudioTweakUI.Instance != null ? AudioTweakUI.Instance : FindFirstObjectByType<AudioTweakUI>();
        if (audio != null) p.audioTweakJson = audio.ExportToJson();

        RifleAnimationTweakUI rifle = RifleAnimationTweakUI.Instance != null ? RifleAnimationTweakUI.Instance : FindFirstObjectByType<RifleAnimationTweakUI>();
        if (rifle != null) p.rifleAnimJson = rifle.ExportToJson();

        WeaponSwaySystem sway = WeaponSwaySystem.Instance != null ? WeaponSwaySystem.Instance : FindFirstObjectByType<WeaponSwaySystem>();
        if (sway != null)
        {
            p.weaponSwayJson = sway.ExportToJson();
            p.characterAndBobJson = sway.ExportCharacterAndBobToJson();
        }

        DynamicCrosshairSystem cross = DynamicCrosshairSystem.Instance != null ? DynamicCrosshairSystem.Instance : FindFirstObjectByType<DynamicCrosshairSystem>();
        if (cross != null) p.crosshairJson = cross.ExportToJson();

        WeaponVFXManager vfx = WeaponVFXManager.Instance != null ? WeaponVFXManager.Instance : FindFirstObjectByType<WeaponVFXManager>();
        if (vfx != null) p.weaponVfxJson = vfx.ExportToJson();

        return p;
    }

    public void ApplyProfile(MasterTuningProfile p)
    {
        if (p == null) return;

        if (!string.IsNullOrEmpty(p.enemyControlJson) && EnemyAnimationControlUI.Instance != null)
        {
            EnemyAnimationControlUI.Instance.ImportFromJson(p.enemyControlJson);
        }
        if (!string.IsNullOrEmpty(p.swatCalibShooterJson))
        {
            EnemyWeaponPoseStudio.ImportCalibrationJson(EnemyArchetype.Shooter, p.swatCalibShooterJson);
        }
        if (!string.IsNullOrEmpty(p.swatCalibSkirmisherJson))
        {
            EnemyWeaponPoseStudio.ImportCalibrationJson(EnemyArchetype.Skirmisher, p.swatCalibSkirmisherJson);
        }
        if (!string.IsNullOrEmpty(p.swatCalibRusherJson))
        {
            EnemyWeaponPoseStudio.ImportCalibrationJson(EnemyArchetype.Rusher, p.swatCalibRusherJson);
        }

        ArmatureDepthTweakUI arm = ArmatureDepthTweakUI.Instance != null ? ArmatureDepthTweakUI.Instance : FindFirstObjectByType<ArmatureDepthTweakUI>();
        if (arm != null && !string.IsNullOrEmpty(p.armatureDepthJson))
        {
            arm.ImportFromJson(p.armatureDepthJson);
            PlayerPrefs.SetString("ArmatureDepthTweakUI_ConfigV1", p.armatureDepthJson);
        }

        AudioTweakUI audio = AudioTweakUI.Instance != null ? AudioTweakUI.Instance : FindFirstObjectByType<AudioTweakUI>();
        if (audio != null && !string.IsNullOrEmpty(p.audioTweakJson))
        {
            audio.ImportFromJson(p.audioTweakJson);
            PlayerPrefs.SetString("AudioTweakUI_ConfigV1", p.audioTweakJson);
        }

        RifleAnimationTweakUI rifle = RifleAnimationTweakUI.Instance != null ? RifleAnimationTweakUI.Instance : FindFirstObjectByType<RifleAnimationTweakUI>();
        if (rifle != null && !string.IsNullOrEmpty(p.rifleAnimJson))
        {
            rifle.ImportFromJson(p.rifleAnimJson);
            PlayerPrefs.SetString("RifleAnimSpeeds_ConfigV1", p.rifleAnimJson);
        }

        WeaponSwaySystem sway = WeaponSwaySystem.Instance != null ? WeaponSwaySystem.Instance : FindFirstObjectByType<WeaponSwaySystem>();
        if (sway != null)
        {
            if (!string.IsNullOrEmpty(p.weaponSwayJson))
            {
                sway.ImportFromJson(p.weaponSwayJson);
                PlayerPrefs.SetString("WeaponSwaySystem_ConfigV1", p.weaponSwayJson);
            }
            if (!string.IsNullOrEmpty(p.characterAndBobJson))
            {
                sway.ImportCharacterAndBobFromJson(p.characterAndBobJson);
                PlayerPrefs.SetString("CharacterControl_ConfigV1", p.characterAndBobJson);
            }
        }

        DynamicCrosshairSystem cross = DynamicCrosshairSystem.Instance != null ? DynamicCrosshairSystem.Instance : FindFirstObjectByType<DynamicCrosshairSystem>();
        if (cross != null && !string.IsNullOrEmpty(p.crosshairJson))
        {
            cross.ImportFromJson(p.crosshairJson);
            PlayerPrefs.SetString(DynamicCrosshairSystem.PrefsKey, p.crosshairJson);
        }

        WeaponVFXManager vfx = WeaponVFXManager.Instance != null ? WeaponVFXManager.Instance : FindFirstObjectByType<WeaponVFXManager>();
        if (vfx != null && !string.IsNullOrEmpty(p.weaponVfxJson))
        {
            vfx.ImportFromJson(p.weaponVfxJson);
            PlayerPrefs.SetString("WeaponVFXManager_ConfigV1", p.weaponVfxJson);
        }

        PlayerPrefs.Save();
    }

    private string SaveProfileToDirectory(string dir, bool includeTimestampSuffix)
    {
        EnsureDirectoryExists(dir);
        MasterTuningProfile p = CaptureCurrentProfile(_profileNameInput, _noteInput);
        string fileName = includeTimestampSuffix
            ? $"{p.profileName}_{DateTime.Now:MMdd_HHmm}.json"
            : $"{p.profileName}.json";
        string fullPath = Path.Combine(dir, fileName);
        File.WriteAllText(fullPath, JsonUtility.ToJson(p, true));
        _lastSavedPath = fullPath;
        RefreshFileList();
        return fullPath;
    }

    private void RefreshFileList()
    {
        _discoveredFiles.Clear();
        ScanFolder(GetPrimaryProfilesDirectory(), "Ayarlar");
        ScanFolder(GetDesktopProfilesDirectory(), "Masaüstü");
    }

    private void ScanFolder(string dir, string sourceTag)
    {
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
        try
        {
            string[] files = Directory.GetFiles(dir, "*.json");
            Array.Sort(files, (a, b) => File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a)));
            for (int i = 0; i < files.Length; i++)
            {
                string f = files[i];
                MasterTuningProfile parsed = null;
                try
                {
                    parsed = JsonUtility.FromJson<MasterTuningProfile>(File.ReadAllText(f));
                }
                catch
                {
                    parsed = null;
                }
                if (parsed == null) continue;

                _discoveredFiles.Add(new ProfileFileEntry
                {
                    fullPath = f,
                    displayLabel = $"[{sourceTag}] {Path.GetFileName(f)} ({parsed.savedAt})",
                    parsed = parsed
                });
            }
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning($"[TuningProfileManager] Tarama hatası ({dir}): {ex.Message}");
        }
    }

    private static void OpenFolderInExplorer(string pathOrFolder)
    {
        try
        {
            EnsureDirectoryExists(Directory.Exists(pathOrFolder) ? pathOrFolder : Path.GetDirectoryName(pathOrFolder));
            if (File.Exists(pathOrFolder))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{pathOrFolder}\"") { UseShellExecute = true });
            }
            else
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{pathOrFolder}\"") { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning($"[TuningProfileManager] Klasör açılamadı: {ex.Message}");
        }
    }

    private static string SanitizeFileName(string raw)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string result = raw.Trim();
        for (int i = 0; i < invalid.Length; i++)
        {
            result = result.Replace(invalid[i], '_');
        }
        return string.IsNullOrEmpty(result) ? "ayar_profili" : result;
    }

    private void DrawGuiInternal()
    {
        if (Player1.Instance != null && Player1.Instance.IsDead)
            return;

        if (!_showMenu)
        {
            DrawCornerHintBar();
            return;
        }

        float maxH = Mathf.Max(420f, Screen.height - 32f);
        float maxW = Mathf.Max(460f, Screen.width - 32f);
        _windowRect.width = Mathf.Min(560f, maxW);
        _windowRect.height = Mathf.Min(620f, maxH);
        _windowRect.x = Mathf.Clamp(_windowRect.x, 12f, Mathf.Max(12f, Screen.width - _windowRect.width - 12f));
        _windowRect.y = Mathf.Clamp(_windowRect.y, 12f, Mathf.Max(12f, Screen.height - _windowRect.height - 12f));

        GUI.backgroundColor = new Color(0.10f, 0.13f, 0.18f, 0.97f);
        _windowRect = GUI.Window(998, _windowRect, DrawWindow, "📦 AYAR PROFİLİ PAYLAŞ & YÜKLE [F11]");
    }

    private void DrawCornerHintBar()
    {
        if (Event.current.type != EventType.Repaint || !showCornerHotkeyHint)
            return;

        if (PauseMenuUI.IsPaused
            || EnemyArenaSpawnerUI.IsMenuOpen
            || WeaponSwaySystem.IsMenuOpen
            || WeaponVFXManager.IsMenuOpen
            || RifleAnimationTweakUI.IsMenuOpen
            || AudioTweakUI.IsMenuOpen)
        {
            return;
        }

        Color prev = GUI.color;
        GUI.color = new Color(0.05f, 0.07f, 0.10f, 0.72f);
        Rect barRect = new Rect(12f, Screen.height - 30f, Mathf.Min(780f, Screen.width - 24f), 22f);
        GUI.DrawTexture(barRect, Texture2D.whiteTexture);

        GUI.color = new Color(0.84f, 0.92f, 1.0f, 0.92f);
        GUI.Label(new Rect(barRect.x + 8f, barRect.y + 1f, barRect.width - 16f, 20f),
            "<b>[F4]</b> Bot&Kan  |  <b>[F5]</b> Kol  |  <b>[F6]</b> Ses  |  <b>[F7]</b> Arena  |  <b>[F8]</b> Tüfek  |  <b>[F9]</b> Hareket&Sway  |  <b>[F10]</b> VFX  |  <b>[F11]</b> Ayar Dosyası");
        GUI.color = prev;
    }

    private void DrawWindow(int id)
    {
        GUILayout.Space(4);
        GUILayout.Label("<color=#9ED8FF>F4–F10 arasındaki tüm ayarları tek bir <b>.json</b> dosyasına kaydedip arkadaşına atabilir veya gelen dosyayı canlı test edebilirsin.</color>");
        GUILayout.Label($"<color=#AAAAAA>Klasör:</color> <b>{GetPrimaryProfilesDirectory()}</b>");

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Profil Adı:", GUILayout.Width(85));
        _profileNameInput = GUILayout.TextField(_profileNameInput, 48);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("Kısa Not:", GUILayout.Width(85));
        _noteInput = GUILayout.TextField(_noteInput, 120);
        GUILayout.EndHorizontal();

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.24f, 0.76f, 0.44f);
        if (GUILayout.Button("📤 Ayarlar Klasörüne Kaydet", GUILayout.Height(30)))
        {
            string saved = SaveProfileToDirectory(GetPrimaryProfilesDirectory(), false);
            SetStatus($"Kaydedildi: {Path.GetFileName(saved)}", 2.8f);
        }

        GUI.backgroundColor = new Color(0.26f, 0.62f, 0.88f);
        if (GUILayout.Button("🖥️ Masaüstüne Kaydet", GUILayout.Height(30)))
        {
            string saved = SaveProfileToDirectory(GetDesktopProfilesDirectory(), true);
            SetStatus($"Masaüstü klasörüne kaydedildi: {Path.GetFileName(saved)}", 2.8f);
        }
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.75f, 0.56f, 0.24f);
        if (GUILayout.Button("📂 Klasörü Aç (Dosyayı Gör)", GUILayout.Height(26)))
        {
            OpenFolderInExplorer(string.IsNullOrEmpty(_lastSavedPath) ? GetPrimaryProfilesDirectory() : _lastSavedPath);
        }
        GUI.backgroundColor = new Color(0.42f, 0.46f, 0.55f);
        if (GUILayout.Button("🔄 Listeyi Yenile", GUILayout.Height(26), GUILayout.Width(140)))
        {
            RefreshFileList();
            SetStatus($"{_discoveredFiles.Count} profil bulundu.", 1.8f);
        }
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        showCornerHotkeyHint = GUILayout.Toggle(showCornerHotkeyHint, " Altta F4–F11 kısayol çubuğunu göster", GUILayout.Height(20));

        GUILayout.Space(8);
        GUILayout.Label($"<b>▸ KAYITLI / GELEN AYAR DOSYALARI ({_discoveredFiles.Count})</b>");

        _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));
        if (_discoveredFiles.Count == 0)
        {
            GUILayout.Label("<color=#999999>Henüz .json ayar dosyası yok. Yukarıdan kaydet veya arkadaşının attığı .json'u Ayarlar klasörüne koyup Yenile'ye bas.</color>");
        }
        else
        {
            for (int i = 0; i < _discoveredFiles.Count; i++)
            {
                ProfileFileEntry entry = _discoveredFiles[i];
                GUILayout.BeginVertical("box");
                GUILayout.Label($"<b>{entry.displayLabel}</b>");
                if (!string.IsNullOrEmpty(entry.parsed.authorNote))
                {
                    GUILayout.Label($"<color=#B8E2FF>Not: {entry.parsed.authorNote}</color>");
                }

                GUILayout.BeginHorizontal();
                GUI.backgroundColor = new Color(0.28f, 0.72f, 0.48f);
                if (GUILayout.Button("📥 Bu Ayarı Yükle (Canlı A/B)", GUILayout.Height(24)))
                {
                    ApplyProfile(entry.parsed);
                    _profileNameInput = entry.parsed.profileName;
                    _noteInput = entry.parsed.authorNote ?? "";
                    SetStatus($"Yüklendi: {Path.GetFileName(entry.fullPath)} — hemen test edebilirsin!", 2.8f);
                }
                GUI.backgroundColor = new Color(0.45f, 0.48f, 0.55f);
                if (GUILayout.Button("📂 Göster", GUILayout.Height(24), GUILayout.Width(85)))
                {
                    OpenFolderInExplorer(entry.fullPath);
                }
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }
        }
        GUILayout.EndScrollView();

        if (_statusTimer > 0f && !string.IsNullOrEmpty(_statusMessage))
        {
            GUI.color = new Color(0.55f, 0.96f, 0.65f);
            GUILayout.Label($"<b>{_statusMessage}</b>");
            GUI.color = Color.white;
        }

        GUILayout.Space(4);
        if (GUILayout.Button("KAPAT [F11]", GUILayout.Height(28)))
        {
            SetMenuVisible(false);
        }

        GUI.DragWindow(new Rect(0, 0, 10000, 24));
    }

    private void SetStatus(string msg, float dur)
    {
        _statusMessage = msg;
        _statusTimer = dur;
    }
}
