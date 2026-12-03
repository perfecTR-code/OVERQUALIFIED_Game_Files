using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyun İçi Canlı Ses ve Alternatif Klip Seçim Merkezi [F6].
/// Tüm silah, mekanizma, adım, zemin/düşman vuruşu, kayma, duvar koşusu, Slow-Mo
/// ve hitmarker/kill sesleri için açılır (dropdown) alternatif seçimi, canlı önizleme (▶),
/// hızlı ileri/geri (◀/▶) gezinti ve PlayerPrefs / Edit Mode kalıcı kayıt sağlar.
/// </summary>
[DefaultExecutionOrder(60)]
[DisallowMultipleComponent]
public class AudioTweakUI : MonoBehaviour
{
    private const string PrefsKey = "AudioTweakUI_ConfigV1";
    private const string EditorPendingSaveKey = "AudioTweakUI_PendingEditorSave";
    private const string ResourceRoot = "AudioAlternatives";
    private const string ProceduralToken = "__PROCEDURAL__";
    private const string NullToken = "__NULL__";
    private const string OriginalToken = "__ORIGINAL__";

    private static readonly string[] CategoryFolders =
    {
        "Firearms",
        "Handling",
        "Footsteps",
        "Impacts",
        "ParkourAndSlowMo",
        "CombatUI"
    };

    public static AudioTweakUI Instance { get; private set; }
    public static bool IsMenuOpen => Instance != null && Instance._showMenu;

    [Header("=== MENÜ KONTROLÜ (F6) ===")]
    [Tooltip("Oyun içi ses ve alternatif klip menüsünü açma/kapatma tuşu")]
    public KeyCode menuToggleKey = KeyCode.F6;
    public bool enableInGameMenu = true;
    public bool loadSavedSettingsOnStart = true;

    [Serializable]
    private class AudioSlotSave
    {
        public string slotId;
        public string resourcePath;
    }

    [Serializable]
    private class AudioSaveData
    {
        public int version = 2;
        public List<AudioSlotSave> slots = new List<AudioSlotSave>();

        public float pistolVolume = 0.90f;
        public float shotgunVolume = 1.0f;
        public float rifleVolume = 0.85f;
        public float turretVolume = 0.95f;
        public float handlingVolume = 0.80f;
        public float footstepVolume = 0.70f;
        public float impactVolume = 0.85f;
        public float slideVolume = 0.42f;
        public float parkourVolume = 0.45f;
        public float kickVolume = 0.85f;
        public float slowMoVolume = 0.42f;
        public float hitmarkerVolume = 0.55f;
    }

    private class SoundSlot
    {
        public string slotId;
        public string displayName;
        public int tabIndex;
        public string categoryFolder;
        public bool allowProcedural;
        public string defaultResourcePath;
        public Func<AudioClip> getter;
        public Action<AudioClip> setter;
        public Func<AudioClip> proceduralGetter;
        public Func<float> volumeGetter;
        public AudioClip originalClip;
    }

    private WeaponAudioSystem _audioSystem;
    private PlayerSlideController _slideCtrl;
    private PlayerWallRunController _wallRunCtrl;
    private PlayerKickController _kickCtrl;
    private SlowMotionController _slowMoCtrl;
    private CombatFeedbackUI _combatUI;

    private AudioSource _previewSource;

    private readonly Dictionary<string, List<AudioClip>> _categoryClips = new Dictionary<string, List<AudioClip>>();
    private readonly List<AudioClip> _allClips = new List<AudioClip>();
    private readonly Dictionary<AudioClip, string> _clipToResourcePath = new Dictionary<AudioClip, string>();
    private readonly Dictionary<AudioClip, string> _clipToCategory = new Dictionary<AudioClip, string>();
    private readonly List<SoundSlot> _slots = new List<SoundSlot>();
    private readonly Dictionary<string, SoundSlot> _slotMap = new Dictionary<string, SoundSlot>();
    private bool _libraryLoaded = false;
    private bool _slotsBuilt = false;

    private bool _showMenu = false;
    private int _selectedTab = 0; // 0: Silahlar, 1: Mekanizma, 2: Hareket & Parkur, 3: Vurus & HUD
    private string _expandedSlotId = null;
    private bool _showAllPool = false;
    private string _searchFilter = "";

    // IMGUI Layout/Repaint tutarlılığı için ertelenmiş UI durum değişiklikleri
    private int _pendingTab = -1;
    private bool _hasPendingExpanded = false;
    private string _pendingExpandedSlotId = null;
    private bool _hasPendingShowAll = false;
    private bool _pendingShowAll = false;
    private bool _hasPendingSearch = false;
    private string _pendingSearch = "";
    private bool _resetDropdownScrollOnLayout = false;
    private bool _resetMainScrollOnLayout = false;
    private bool _drawStopPreviewButton = false;

    private GUIStyle _leftButtonStyle;
    private Rect _windowRect = new Rect(60, 24, 560, 660);
    private Vector2 _mainScroll = Vector2.zero;
    private Vector2 _dropdownScroll = Vector2.zero;
    private float _saveFeedbackTimer = 0f;
    private string _saveFeedbackMessage = "";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        EnsurePreviewSource();
    }

    private void Start()
    {
        CacheReferences();
        EnsureLibraryAndSlotsInitialized();

        if (loadSavedSettingsOnStart && PlayerPrefs.HasKey(PrefsKey))
        {
            ImportFromJson(PlayerPrefs.GetString(PrefsKey));
        }
    }

    private void OnDisable()
    {
        StopPreview();
        if (_showMenu) _showMenu = false;
    }

    private void OnDestroy()
    {
        StopPreview();
        if (Instance == this) Instance = null;
    }

    private void EnsurePreviewSource()
    {
        if (!Application.isPlaying || _previewSource != null)
            return;

        _previewSource = gameObject.AddComponent<AudioSource>();
        _previewSource.spatialBlend = 0f;
        _previewSource.playOnAwake = false;
        _previewSource.ignoreListenerPause = true;
        _previewSource.priority = 4;
    }

    private void CacheReferences()
    {
        if (_audioSystem == null) _audioSystem = GetComponent<WeaponAudioSystem>() ?? WeaponAudioSystem.Instance ?? FindFirstObjectByType<WeaponAudioSystem>();
        if (_slideCtrl == null) _slideCtrl = GetComponent<PlayerSlideController>() ?? PlayerSlideController.Instance ?? FindFirstObjectByType<PlayerSlideController>();
        if (_wallRunCtrl == null) _wallRunCtrl = GetComponent<PlayerWallRunController>() ?? PlayerWallRunController.Instance ?? FindFirstObjectByType<PlayerWallRunController>();
        if (_kickCtrl == null) _kickCtrl = GetComponent<PlayerKickController>() ?? PlayerKickController.Instance ?? FindFirstObjectByType<PlayerKickController>();
        if (_slowMoCtrl == null) _slowMoCtrl = GetComponent<SlowMotionController>() ?? SlowMotionController.Instance ?? FindFirstObjectByType<SlowMotionController>();
        if (_combatUI == null) _combatUI = GetComponent<CombatFeedbackUI>() ?? CombatFeedbackUI.Instance ?? FindFirstObjectByType<CombatFeedbackUI>();
    }

    private void EnsureLibraryAndSlotsInitialized()
    {
        LoadAudioLibrary();
        BuildSlotsIfNeeded();
    }

    private void LoadAudioLibrary()
    {
        if (_libraryLoaded) return;
        _libraryLoaded = true;

        _categoryClips.Clear();
        _allClips.Clear();
        _clipToResourcePath.Clear();
        _clipToCategory.Clear();

        for (int i = 0; i < CategoryFolders.Length; i++)
        {
            string cat = CategoryFolders[i];
            AudioClip[] loaded = Resources.LoadAll<AudioClip>($"{ResourceRoot}/{cat}");
            List<AudioClip> list = new List<AudioClip>(loaded != null ? loaded.Length : 0);

            if (loaded != null)
            {
                Array.Sort(loaded, (a, b) => string.Compare(a != null ? a.name : "", b != null ? b.name : "", StringComparison.OrdinalIgnoreCase));
                for (int j = 0; j < loaded.Length; j++)
                {
                    AudioClip clip = loaded[j];
                    if (clip == null) continue;
                    list.Add(clip);
                    _allClips.Add(clip);

                    if (!_clipToCategory.ContainsKey(clip))
                    {
                        _clipToCategory[clip] = cat;
                    }

                    if (!_clipToResourcePath.ContainsKey(clip))
                    {
                        string resPath = ResolveResourcePath(clip, cat);
                        _clipToResourcePath[clip] = resPath;
                    }
                }
            }

            _categoryClips[cat] = list;
        }

        _allClips.Sort((a, b) => string.Compare(a != null ? a.name : "", b != null ? b.name : "", StringComparison.OrdinalIgnoreCase));
    }

    private static string ResolveResourcePath(AudioClip clip, string categoryFolder)
    {
#if UNITY_EDITOR
        string assetPath = UnityEditor.AssetDatabase.GetAssetPath(clip);
        const string prefix = "Assets/Resources/";
        if (!string.IsNullOrEmpty(assetPath) && assetPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            string rel = assetPath.Substring(prefix.Length);
            int dot = rel.LastIndexOf('.');
            if (dot > 0) rel = rel.Substring(0, dot);
            return rel.Replace('\\', '/');
        }
#endif
        return $"{ResourceRoot}/{categoryFolder}/{clip.name}";
    }

    private void BuildSlotsIfNeeded()
    {
        if (_slotsBuilt) return;
        _slotsBuilt = true;

        _slots.Clear();
        _slotMap.Clear();

        // Tab 0: Silahlar
        if (_audioSystem != null)
        {
            AddSlot("pistolFire", "Tabanca Ates", 0, "Firearms", false, "AudioAlternatives/Firearms/Pistol_Fire_Suppressed", () => _audioSystem.pistolFireClip, c => _audioSystem.pistolFireClip = c, null, () => _audioSystem.pistolVolume);
            AddSlot("pistolSlide", "Tabanca Surgu", 0, "Handling", false, "AudioAlternatives/Handling/Slide_Rack_Default", () => _audioSystem.pistolSlideClip, c => _audioSystem.pistolSlideClip = c, null, () => _audioSystem.handlingVolume);
            AddSlot("pistolDryFire", "Tabanca Bos Tetik", 0, "Handling", false, "AudioAlternatives/Handling/DryFire_Default", () => _audioSystem.pistolDryFireClip, c => _audioSystem.pistolDryFireClip = c, null, () => _audioSystem.handlingVolume);

            AddSlot("shotgunFire", "Pompali Ates", 0, "Firearms", false, "AudioAlternatives/Firearms/Shotgun_Fire_Blast", () => _audioSystem.shotgunFireClip, c => _audioSystem.shotgunFireClip = c, null, () => _audioSystem.shotgunVolume);
            AddSlot("shotgunPump", "Pompali Pompa", 0, "Handling", false, "AudioAlternatives/Handling/Shotgun_Pump_Default", () => _audioSystem.shotgunPumpClip, c => _audioSystem.shotgunPumpClip = c, null, () => _audioSystem.handlingVolume);
            AddSlot("shotgunInsert", "Pompali Fisek Itme", 0, "Handling", false, "AudioAlternatives/Handling/Mag_In_Default", () => _audioSystem.shotgunInsertClip, c => _audioSystem.shotgunInsertClip = c, null, () => _audioSystem.handlingVolume);
            AddSlot("shotgunDryFire", "Pompali Bos Tetik", 0, "Handling", false, "AudioAlternatives/Handling/DryFire_Default", () => _audioSystem.shotgunDryFireClip, c => _audioSystem.shotgunDryFireClip = c, null, () => _audioSystem.handlingVolume);

            AddSlot("rifleFire", "Tufek (AK-74) Ates", 0, "Firearms", false, "AudioAlternatives/Firearms/Rifle_Fire_Assault", () => _audioSystem.rifleFireClip, c => _audioSystem.rifleFireClip = c, null, () => _audioSystem.rifleVolume);
            AddSlot("rifleDryFire", "Tufek Bos Tetik", 0, "Handling", false, "AudioAlternatives/Handling/DryFire_Default", () => _audioSystem.rifleDryFireClip, c => _audioSystem.rifleDryFireClip = c, null, () => _audioSystem.handlingVolume);

            AddSlot("turretDeploy", "Taret Kurulum", 0, "Handling", false, "AudioAlternatives/Handling/Turret_Deploy_Default", () => _audioSystem.turretDeployClip, c => _audioSystem.turretDeployClip = c, null, () => _audioSystem.turretVolume);
            AddSlot("turretFire", "Taret Ates", 0, "Firearms", false, null, () => _audioSystem.turretFireClip, c => _audioSystem.turretFireClip = c, null, () => _audioSystem.turretVolume);
            AddSlot("turretMotor", "Taret Motor Donus", 0, "Handling", false, null, () => _audioSystem.turretMotorClip, c => _audioSystem.turretMotorClip = c, null, () => _audioSystem.turretVolume);

            // Tab 1: Mekanizma
            AddSlot("magOut", "Sarjor Cikarma", 1, "Handling", false, "AudioAlternatives/Handling/Mag_Out_Default", () => _audioSystem.magOutClip, c => _audioSystem.magOutClip = c, null, () => _audioSystem.handlingVolume);
            AddSlot("magIn", "Sarjor Takma", 1, "Handling", false, "AudioAlternatives/Handling/Mag_In_Default", () => _audioSystem.magInClip, c => _audioSystem.magInClip = c, null, () => _audioSystem.handlingVolume);
            AddSlot("boltCock", "Kurma Kolu / Surgu", 1, "Handling", false, "AudioAlternatives/Handling/Slide_Rack_Default", () => _audioSystem.boltCockClip, c => _audioSystem.boltCockClip = c, null, () => _audioSystem.handlingVolume);
            AddSlot("weaponEquip", "Silah Cekme (Equip)", 1, "Handling", false, "AudioAlternatives/Handling/Equip_Draw_Default", () => _audioSystem.weaponEquipClip, c => _audioSystem.weaponEquipClip = c, null, () => _audioSystem.handlingVolume);
            AddSlot("weaponRustle", "Kiyafet / Hisirti", 1, "Handling", false, "AudioAlternatives/Handling/Rustle_Cloth_Default", () => _audioSystem.weaponRustleClip, c => _audioSystem.weaponRustleClip = c, null, () => _audioSystem.handlingVolume);

            // Tab 2: Hareket & Ayak
            AddSlot("footstepConcrete", "Adim (Beton)", 2, "Footsteps", false, "AudioAlternatives/Footsteps/Step_Concrete_Default", () => _audioSystem.footstepConcreteClip, c => _audioSystem.footstepConcreteClip = c, null, () => _audioSystem.footstepVolume);
            AddSlot("footstepMetal", "Adim (Metal)", 2, "Footsteps", false, "AudioAlternatives/Footsteps/Step_Metal_Default", () => _audioSystem.footstepMetalClip, c => _audioSystem.footstepMetalClip = c, null, () => _audioSystem.footstepVolume);
            AddSlot("footstepWood", "Adim (Ahsap)", 2, "Footsteps", false, "AudioAlternatives/Footsteps/Step_Wood_Default", () => _audioSystem.footstepWoodClip, c => _audioSystem.footstepWoodClip = c, null, () => _audioSystem.footstepVolume);
            AddSlot("footstepDirt", "Adim (Toprak)", 2, "Footsteps", false, "AudioAlternatives/Footsteps/Step_Dirt_Default", () => _audioSystem.footstepDirtClip, c => _audioSystem.footstepDirtClip = c, null, () => _audioSystem.footstepVolume);
            AddSlot("land", "Yere Inis (Land)", 2, "Footsteps", false, null, () => _audioSystem.landClip, c => _audioSystem.landClip = c, null, () => _audioSystem.footstepVolume);
        }

        if (_slideCtrl != null)
        {
            AddSlot("slide", "Kayma (Slide)", 2, "ParkourAndSlowMo", true, null, () => _slideCtrl.customSlideClip, c => _slideCtrl.customSlideClip = c, () => _slideCtrl.ProceduralSlideClip, () => _slideCtrl.slideAudioVolume);
        }

        if (_wallRunCtrl != null)
        {
            AddSlot("wallAttach", "Duvara Tutunma", 2, "ParkourAndSlowMo", true, null, () => _wallRunCtrl.customWallAttachClip, c => _wallRunCtrl.customWallAttachClip = c, () => _wallRunCtrl.ProceduralWallAttachClip, () => _wallRunCtrl.parkourAudioVolume);
            AddSlot("wallJump", "Duvardan Ziplama", 2, "ParkourAndSlowMo", true, null, () => _wallRunCtrl.customWallJumpClip, c => _wallRunCtrl.customWallJumpClip = c, () => _wallRunCtrl.ProceduralWallJumpClip, () => _wallRunCtrl.parkourAudioVolume);
            AddSlot("airJump", "Ekstra Hava Ziplamasi", 2, "ParkourAndSlowMo", true, null, () => _wallRunCtrl.customAirJumpClip, c => _wallRunCtrl.customAirJumpClip = c, () => _wallRunCtrl.ProceduralAirJumpClip, () => _wallRunCtrl.parkourAudioVolume);
        }

        if (_kickCtrl != null)
        {
            AddSlot("kickWhoosh", "Tekme Savurma (Whoosh)", 2, "ParkourAndSlowMo", true, null, () => _kickCtrl.customWhooshClip, c => _kickCtrl.customWhooshClip = c, () => _kickCtrl.ProceduralWhooshClip, () => _kickCtrl.kickAudioVolume);
            AddSlot("kickImpact", "Tekme Darbe (Impact)", 2, "ParkourAndSlowMo", true, null, () => _kickCtrl.customImpactClip, c => _kickCtrl.customImpactClip = c, () => _kickCtrl.ProceduralImpactClip, () => _kickCtrl.kickAudioVolume);
        }

        if (_slowMoCtrl != null)
        {
            AddSlot("slowMoEnter", "Slow-Mo Giris", 2, "ParkourAndSlowMo", true, null, () => _slowMoCtrl.enterSlowMoClip, c => _slowMoCtrl.enterSlowMoClip = c, () => _slowMoCtrl.ProceduralEnterClip, () => _slowMoCtrl.transitionAudioVolume);
            AddSlot("slowMoExit", "Slow-Mo Cikis", 2, "ParkourAndSlowMo", true, null, () => _slowMoCtrl.exitSlowMoClip, c => _slowMoCtrl.exitSlowMoClip = c, () => _slowMoCtrl.ProceduralExitClip, () => _slowMoCtrl.transitionAudioVolume);
        }

        // Tab 3: Vurus & HUD
        if (_audioSystem != null)
        {
            AddSlot("impactConcrete", "Mermi Vurus (Beton)", 3, "Impacts", false, "AudioAlternatives/Impacts/Impact_Concrete_Default", () => _audioSystem.impactConcreteClip, c => _audioSystem.impactConcreteClip = c, null, () => _audioSystem.impactVolume);
            AddSlot("impactMetal", "Mermi Vurus (Metal)", 3, "Impacts", false, "AudioAlternatives/Impacts/Impact_Metal_Default", () => _audioSystem.impactMetalClip, c => _audioSystem.impactMetalClip = c, null, () => _audioSystem.impactVolume);
            AddSlot("impactFlesh", "Mermi Vurus (Dusman)", 3, "Impacts", false, "AudioAlternatives/Impacts/Impact_Flesh_Default", () => _audioSystem.impactFleshClip, c => _audioSystem.impactFleshClip = c, null, () => _audioSystem.impactVolume);
            AddSlot("impactWood", "Mermi Vurus (Ahsap)", 3, "Impacts", false, "AudioAlternatives/Impacts/Impact_Wood_Default", () => _audioSystem.impactWoodClip, c => _audioSystem.impactWoodClip = c, null, () => _audioSystem.impactVolume);
        }

        if (_combatUI != null)
        {
            AddSlot("hitmarker", "Hitmarker (Vurus)", 3, "CombatUI", true, null, () => _combatUI.customHitClip, c => _combatUI.customHitClip = c, () => _combatUI.ProceduralHitClip, () => _combatUI.hitmarkerVolume);
            AddSlot("headshot", "Headshot Sesi", 3, "CombatUI", true, null, () => _combatUI.customHeadshotClip, c => _combatUI.customHeadshotClip = c, () => _combatUI.ProceduralHeadshotClip, () => _combatUI.hitmarkerVolume);
            AddSlot("killConfirm", "Oldurme (Kill) Sesi", 3, "CombatUI", true, null, () => _combatUI.customKillClip, c => _combatUI.customKillClip = c, () => _combatUI.ProceduralKillClip, () => _combatUI.hitmarkerVolume);
        }
    }

    private void AddSlot(
        string slotId,
        string displayName,
        int tabIndex,
        string categoryFolder,
        bool allowProcedural,
        string defaultResourcePath,
        Func<AudioClip> getter,
        Action<AudioClip> setter,
        Func<AudioClip> proceduralGetter,
        Func<float> volumeGetter)
    {
        AudioClip current = getter != null ? getter() : null;
        AudioClip trueDefault = null;

        if (!allowProcedural)
        {
            if (!string.IsNullOrEmpty(defaultResourcePath))
            {
                trueDefault = Resources.Load<AudioClip>(defaultResourcePath);
            }
            if (trueDefault == null)
            {
                trueDefault = current;
            }
        }

        SoundSlot slot = new SoundSlot
        {
            slotId = slotId,
            displayName = displayName,
            tabIndex = tabIndex,
            categoryFolder = categoryFolder,
            allowProcedural = allowProcedural,
            defaultResourcePath = defaultResourcePath,
            getter = getter,
            setter = setter,
            proceduralGetter = proceduralGetter,
            volumeGetter = volumeGetter,
            originalClip = trueDefault
        };
        _slots.Add(slot);
        _slotMap[slotId] = slot;
    }

    private void Update()
    {
        if (_saveFeedbackTimer > 0f)
        {
            _saveFeedbackTimer = Mathf.Max(0f, _saveFeedbackTimer - Time.unscaledDeltaTime);
        }

        if (!enableInGameMenu || (Player1.Instance != null && Player1.Instance.IsDead))
        {
            if (_showMenu) SetMenuVisible(false);
            return;
        }

        if (Input.GetKeyDown(menuToggleKey))
        {
            SetMenuVisible(!_showMenu);
        }
    }

    private void SetMenuVisible(bool visible)
    {
        _showMenu = visible;
        if (_showMenu)
        {
            CacheReferences();
            EnsureLibraryAndSlotsInitialized();
            EnsurePreviewSource();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            StopPreview();
            _expandedSlotId = null;
            _hasPendingExpanded = false;

            if (!WeaponSwaySystem.IsMenuOpen
                && !WeaponVFXManager.IsMenuOpen
                && !RifleAnimationTweakUI.IsMenuOpen
                && !EnemyArenaSpawnerUI.IsMenuOpen
                && (Player1.Instance == null || !Player1.Instance.IsDead))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    // =========================================================================
    // KAYDETME VE YUKLEME (JSON + PLAY MODE -> EDITOR AKTARIMI)
    // =========================================================================

    public string ExportToJson()
    {
        CacheReferences();
        EnsureLibraryAndSlotsInitialized();

        AudioSaveData data = new AudioSaveData { version = 2 };

        for (int i = 0; i < _slots.Count; i++)
        {
            SoundSlot slot = _slots[i];
            AudioClip clip = slot.getter != null ? slot.getter() : null;
            string token = EncodeClipToken(slot, clip);
            data.slots.Add(new AudioSlotSave { slotId = slot.slotId, resourcePath = token });
        }

        if (_audioSystem != null)
        {
            data.pistolVolume = _audioSystem.pistolVolume;
            data.shotgunVolume = _audioSystem.shotgunVolume;
            data.rifleVolume = _audioSystem.rifleVolume;
            data.turretVolume = _audioSystem.turretVolume;
            data.handlingVolume = _audioSystem.handlingVolume;
            data.footstepVolume = _audioSystem.footstepVolume;
            data.impactVolume = _audioSystem.impactVolume;
        }
        if (_slideCtrl != null) data.slideVolume = _slideCtrl.slideAudioVolume;
        if (_wallRunCtrl != null) data.parkourVolume = _wallRunCtrl.parkourAudioVolume;
        if (_kickCtrl != null) data.kickVolume = _kickCtrl.kickAudioVolume;
        if (_slowMoCtrl != null) data.slowMoVolume = _slowMoCtrl.transitionAudioVolume;
        if (_combatUI != null) data.hitmarkerVolume = _combatUI.hitmarkerVolume;

        return JsonUtility.ToJson(data);
    }

    public void ImportFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;

        AudioSaveData data = null;
        try
        {
            data = JsonUtility.FromJson<AudioSaveData>(json);
        }
        catch
        {
            return;
        }

        if (data == null || data.version < 1) return;

        CacheReferences();
        EnsureLibraryAndSlotsInitialized();

        if (data.slots != null)
        {
            for (int i = 0; i < data.slots.Count; i++)
            {
                AudioSlotSave entry = data.slots[i];
                if (entry == null || string.IsNullOrEmpty(entry.slotId)) continue;
                if (!_slotMap.TryGetValue(entry.slotId, out SoundSlot slot) || slot.setter == null) continue;

                if (entry.resourcePath == ProceduralToken || entry.resourcePath == NullToken)
                {
                    slot.setter(null);
                }
                else if (entry.resourcePath == OriginalToken)
                {
                    slot.setter(slot.originalClip);
                }
                else if (!string.IsNullOrEmpty(entry.resourcePath))
                {
                    AudioClip loaded = Resources.Load<AudioClip>(entry.resourcePath);
                    if (loaded != null)
                    {
                        slot.setter(loaded);
                    }
                }
            }
        }

        if (_audioSystem != null)
        {
            _audioSystem.pistolVolume = Mathf.Clamp01(data.pistolVolume);
            _audioSystem.shotgunVolume = Mathf.Clamp01(data.shotgunVolume);
            _audioSystem.rifleVolume = Mathf.Clamp01(data.rifleVolume);
            _audioSystem.turretVolume = Mathf.Clamp01(data.turretVolume);
            _audioSystem.handlingVolume = Mathf.Clamp01(data.handlingVolume);
            _audioSystem.footstepVolume = Mathf.Clamp01(data.footstepVolume);
            _audioSystem.impactVolume = Mathf.Clamp01(data.impactVolume);
        }
        if (_slideCtrl != null) _slideCtrl.slideAudioVolume = Mathf.Clamp01(data.slideVolume);
        if (_wallRunCtrl != null) _wallRunCtrl.parkourAudioVolume = Mathf.Clamp01(data.parkourVolume);
        if (data.version >= 2 && _kickCtrl != null) _kickCtrl.kickAudioVolume = Mathf.Clamp01(data.kickVolume);
        if (_slowMoCtrl != null) _slowMoCtrl.transitionAudioVolume = Mathf.Clamp01(data.slowMoVolume);
        if (_combatUI != null) _combatUI.hitmarkerVolume = Mathf.Clamp01(data.hitmarkerVolume);
    }

    private string EncodeClipToken(SoundSlot slot, AudioClip clip)
    {
        if (clip == null)
        {
            return slot.allowProcedural ? ProceduralToken : NullToken;
        }
        if (_clipToResourcePath.TryGetValue(clip, out string resPath))
        {
            return resPath;
        }
        if (clip == slot.originalClip)
        {
            return OriginalToken;
        }
        return "";
    }

    public void SaveSettings()
    {
        string json = ExportToJson();
        PlayerPrefs.SetString(PrefsKey, json);
        PlayerPrefs.Save();

#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(EditorPendingSaveKey, json);
#endif
        _saveFeedbackMessage = "✓ Tum ses secimleri & seviyeleri kaydedildi!";
        _saveFeedbackTimer = 2.5f;
    }

    public void ResetAllToOriginal()
    {
        CacheReferences();
        EnsureLibraryAndSlotsInitialized();

        for (int i = 0; i < _slots.Count; i++)
        {
            SoundSlot slot = _slots[i];
            slot.setter?.Invoke(slot.allowProcedural ? null : slot.originalClip);
        }

        if (_audioSystem != null)
        {
            _audioSystem.pistolVolume = 0.90f;
            _audioSystem.shotgunVolume = 1.0f;
            _audioSystem.rifleVolume = 0.85f;
            _audioSystem.turretVolume = 0.95f;
            _audioSystem.handlingVolume = 0.80f;
            _audioSystem.footstepVolume = 0.70f;
            _audioSystem.impactVolume = 0.85f;
        }
        if (_slideCtrl != null) _slideCtrl.slideAudioVolume = 0.42f;
        if (_wallRunCtrl != null) _wallRunCtrl.parkourAudioVolume = 0.45f;
        if (_kickCtrl != null) _kickCtrl.kickAudioVolume = 0.85f;
        if (_slowMoCtrl != null) _slowMoCtrl.transitionAudioVolume = 0.42f;
        if (_combatUI != null) _combatUI.hitmarkerVolume = 0.55f;

        string json = ExportToJson();
        PlayerPrefs.SetString(PrefsKey, json);
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(EditorPendingSaveKey, json);
#endif
        _saveFeedbackMessage = "✓ Tum sesler proje varsayilanina donduruldu!";
        _saveFeedbackTimer = 2.5f;
    }

    // =========================================================================
    // CANLI ONIZLEME & DROPDOWN SECIM YARDIMCILARI
    // =========================================================================

    private void PreviewClip(AudioClip clip, float volume = 0.9f)
    {
        if (!Application.isPlaying) return;
        EnsurePreviewSource();
        if (_previewSource == null || clip == null) return;

        _previewSource.Stop();
        _previewSource.clip = clip;
        _previewSource.volume = Mathf.Clamp01(volume);
        _previewSource.pitch = 1f;
        _previewSource.Play();
    }

    private void PreviewSlot(SoundSlot slot)
    {
        if (slot == null || slot.getter == null) return;
        AudioClip clip = slot.getter();
        if (clip == null && slot.allowProcedural && slot.proceduralGetter != null)
        {
            clip = slot.proceduralGetter();
        }
        float vol = slot.volumeGetter != null ? Mathf.Clamp01(slot.volumeGetter()) : 0.9f;
        PreviewClip(clip, vol);
    }

    private void StopPreview()
    {
        if (_previewSource != null && _previewSource.isPlaying)
        {
            _previewSource.Stop();
        }
    }

    private string GetSlotDisplayLabel(SoundSlot slot)
    {
        AudioClip current = slot.getter != null ? slot.getter() : null;
        if (current == null)
        {
            return slot.allowProcedural ? "Prosedurel (Varsayilan)" : "(Bos / Atanmadi)";
        }
        return current.name;
    }

    private List<AudioClip> BuildCyclePool(SoundSlot slot)
    {
        List<AudioClip> pool = new List<AudioClip>();
        if (slot.allowProcedural)
        {
            pool.Add(null);
        }
        if (!slot.allowProcedural && slot.originalClip != null && !_clipToResourcePath.ContainsKey(slot.originalClip))
        {
            pool.Add(slot.originalClip);
        }

        List<AudioClip> source = (_showAllPool && _expandedSlotId == slot.slotId)
            ? _allClips
            : (_categoryClips.TryGetValue(slot.categoryFolder, out List<AudioClip> catList) ? catList : _allClips);

        for (int i = 0; i < source.Count; i++)
        {
            AudioClip c = source[i];
            if (c != null && !pool.Contains(c))
            {
                pool.Add(c);
            }
        }
        return pool;
    }

    private void CycleSlotClip(SoundSlot slot, int delta)
    {
        List<AudioClip> pool = BuildCyclePool(slot);
        if (pool.Count == 0) return;

        AudioClip current = slot.getter != null ? slot.getter() : null;
        int idx = pool.IndexOf(current);
        if (idx < 0)
        {
            idx = delta > 0 ? 0 : pool.Count - 1;
        }
        else
        {
            idx = (idx + delta + pool.Count) % pool.Count;
        }

        AudioClip next = pool[idx];
        slot.setter?.Invoke(next);
        PreviewSlot(slot);
    }

    private void ApplyPendingUiChangesBeforeLayout()
    {
        if (_pendingTab >= 0)
        {
            _selectedTab = _pendingTab;
            _pendingTab = -1;
        }
        if (_hasPendingExpanded)
        {
            _expandedSlotId = _pendingExpandedSlotId;
            _hasPendingExpanded = false;
        }
        if (_hasPendingShowAll)
        {
            _showAllPool = _pendingShowAll;
            _hasPendingShowAll = false;
        }
        if (_hasPendingSearch)
        {
            _searchFilter = _pendingSearch ?? "";
            _hasPendingSearch = false;
        }
        if (_resetDropdownScrollOnLayout)
        {
            _dropdownScroll = Vector2.zero;
            _resetDropdownScrollOnLayout = false;
        }
        if (_resetMainScrollOnLayout)
        {
            _mainScroll = Vector2.zero;
            _resetMainScrollOnLayout = false;
        }

        _drawStopPreviewButton = _previewSource != null && _previewSource.isPlaying;
    }

    // =========================================================================
    // CANLI OYUN ICI ARAYUZ (IMGUI - F6)
    // =========================================================================

    private void OnGUI()
    {
        if (!_showMenu || !enableInGameMenu) return;

        CacheReferences();
        EnsureLibraryAndSlotsInitialized();

        if (Event.current.type == EventType.Layout)
        {
            ApplyPendingUiChangesBeforeLayout();
        }

        if (_leftButtonStyle == null)
        {
            _leftButtonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleLeft
            };
        }

        float maxH = Mathf.Max(380f, Screen.height - 40f);
        float maxW = Mathf.Max(460f, Screen.width - 40f);
        _windowRect.width = Mathf.Min(560f, maxW);
        _windowRect.height = Mathf.Min(660f, maxH);
        _windowRect.x = Mathf.Clamp(_windowRect.x, 10f, Mathf.Max(10f, Screen.width - _windowRect.width - 10f));
        _windowRect.y = Mathf.Clamp(_windowRect.y, 10f, Mathf.Max(10f, Screen.height - _windowRect.height - 10f));

        GUI.backgroundColor = new Color(0.10f, 0.12f, 0.17f, 0.97f);
        _windowRect = GUI.Window(995, _windowRect, DrawAudioWindow, "🔊 SES & ALTERNATIF KLIPLER MERKEZI [F6]");
    }

    private void DrawAudioWindow(int windowID)
    {
        GUILayout.Space(4);

        // Ust sekme cubugu + durdur butonu
        GUILayout.BeginHorizontal();
        DrawTabButton(0, "🔫 Silahlar");
        DrawTabButton(1, "🔧 Mekanizma");
        DrawTabButton(2, "🏃 Hareket & Parkur");
        DrawTabButton(3, "💥 Vurus & HUD");
        if (_drawStopPreviewButton)
        {
            GUI.color = new Color(1f, 0.45f, 0.45f);
            if (GUILayout.Button("■ Durdur", GUILayout.Width(72), GUILayout.Height(26)))
            {
                StopPreview();
            }
            GUI.color = Color.white;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(4);
        GUI.color = new Color(0.75f, 0.85f, 0.95f);
        GUILayout.Label($"Toplam {_allClips.Count} alternatif ses hazir. Ses ismine tiklayip acilan listeden sec veya ◀ / ▶ ile gez.");
        GUI.color = Color.white;

        GUILayout.Space(4);

        _mainScroll = GUILayout.BeginScrollView(_mainScroll, GUILayout.ExpandHeight(true));
        DrawVolumeSlidersForTab(_selectedTab);
        GUILayout.Space(6);

        for (int i = 0; i < _slots.Count; i++)
        {
            SoundSlot slot = _slots[i];
            if (slot.tabIndex != _selectedTab) continue;
            DrawSoundSlotRow(slot);
        }

        GUILayout.EndScrollView();

        if (_saveFeedbackTimer > 0f && !string.IsNullOrEmpty(_saveFeedbackMessage))
        {
            GUI.color = new Color(0.45f, 1f, 0.55f);
            GUILayout.Label($"<b>{_saveFeedbackMessage}</b>");
            GUI.color = Color.white;
        }

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        GUI.color = new Color(0.35f, 0.85f, 0.45f);
        if (GUILayout.Button("💾 KAYDET", GUILayout.Height(28)))
        {
            SaveSettings();
        }

        GUI.color = new Color(0.95f, 0.75f, 0.30f);
        if (GUILayout.Button("🔄 VARSAYILANA DON", GUILayout.Height(28)))
        {
            ResetAllToOriginal();
        }

        GUI.color = Color.white;
        if (GUILayout.Button("KAPAT [F6]", GUILayout.Height(28)))
        {
            SetMenuVisible(false);
        }
        GUILayout.EndHorizontal();

        GUI.DragWindow(new Rect(0, 0, 10000, 24));
    }

    private void DrawTabButton(int tabIdx, string label)
    {
        bool selected = _selectedTab == tabIdx;
        GUI.color = selected ? new Color(0.35f, 0.85f, 1f) : new Color(0.85f, 0.88f, 0.94f);
        if (GUILayout.Button(selected ? $"<b>[{label}]</b>" : label, GUILayout.Height(26)))
        {
            if (_selectedTab != tabIdx)
            {
                _pendingTab = tabIdx;
                _hasPendingExpanded = true;
                _pendingExpandedSlotId = null;
                _resetMainScrollOnLayout = true;
            }
        }
        GUI.color = Color.white;
    }

    private void DrawVolumeSlidersForTab(int tabIdx)
    {
        GUILayout.BeginVertical("box");
        GUILayout.Label("<b>--- SES SEVIYELERI ---</b>");
        if (tabIdx == 0 && _audioSystem != null)
        {
            DrawVolumeSlider("Tabanca Ses Seviyesi", ref _audioSystem.pistolVolume);
            DrawVolumeSlider("Pompali Ses Seviyesi", ref _audioSystem.shotgunVolume);
            DrawVolumeSlider("Tufek Ses Seviyesi", ref _audioSystem.rifleVolume);
            DrawVolumeSlider("Taret Ses Seviyesi", ref _audioSystem.turretVolume);
        }
        else if (tabIdx == 1 && _audioSystem != null)
        {
            DrawVolumeSlider("Mekanizma / Reload Seviyesi", ref _audioSystem.handlingVolume);
        }
        else if (tabIdx == 2)
        {
            if (_audioSystem != null) DrawVolumeSlider("Ayak & Inis Seviyesi", ref _audioSystem.footstepVolume);
            if (_slideCtrl != null) DrawVolumeSlider("Kayma (Slide) Seviyesi", ref _slideCtrl.slideAudioVolume);
            if (_wallRunCtrl != null) DrawVolumeSlider("Parkur (Wall-Run/Jump) Seviyesi", ref _wallRunCtrl.parkourAudioVolume);
            if (_kickCtrl != null) DrawVolumeSlider("Tekme (Kick) Seviyesi", ref _kickCtrl.kickAudioVolume);
            if (_slowMoCtrl != null) DrawVolumeSlider("Slow-Mo Gecis Seviyesi", ref _slowMoCtrl.transitionAudioVolume);
        }
        else if (tabIdx == 3)
        {
            if (_audioSystem != null) DrawVolumeSlider("3D Mermi Vurus Seviyesi", ref _audioSystem.impactVolume);
            if (_combatUI != null) DrawVolumeSlider("Hitmarker / Kill Seviyesi", ref _combatUI.hitmarkerVolume);
        }
        GUILayout.EndVertical();
    }

    private static void DrawVolumeSlider(string label, ref float vol)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label($"{label}: {(vol * 100f):F0}%", GUILayout.Width(235));
        vol = GUILayout.HorizontalSlider(vol, 0f, 1f);
        GUILayout.EndHorizontal();
    }

    private void DrawSoundSlotRow(SoundSlot slot)
    {
        bool isExpanded = _expandedSlotId == slot.slotId;
        string activeLabel = GetSlotDisplayLabel(slot);

        GUILayout.BeginHorizontal();
        GUILayout.Label(slot.displayName, GUILayout.Width(160));

        if (GUILayout.Button("◀", GUILayout.Width(26), GUILayout.Height(24)))
        {
            CycleSlotClip(slot, -1);
        }

        GUI.color = isExpanded ? new Color(0.40f, 0.90f, 1f) : new Color(0.92f, 0.95f, 1f);
        string arrow = isExpanded ? "▲" : "▼";
        if (GUILayout.Button($"{activeLabel}  {arrow}", GUILayout.Height(24), GUILayout.ExpandWidth(true)))
        {
            _hasPendingExpanded = true;
            if (isExpanded)
            {
                _pendingExpandedSlotId = null;
            }
            else
            {
                _pendingExpandedSlotId = slot.slotId;
                _hasPendingShowAll = true;
                _pendingShowAll = false;
                _hasPendingSearch = true;
                _pendingSearch = "";
                _resetDropdownScrollOnLayout = true;
            }
        }
        GUI.color = Color.white;

        if (GUILayout.Button("▶", GUILayout.Width(26), GUILayout.Height(24)))
        {
            CycleSlotClip(slot, 1);
        }

        GUI.color = new Color(0.55f, 0.92f, 0.65f);
        if (GUILayout.Button("Dinle", GUILayout.Width(48), GUILayout.Height(24)))
        {
            PreviewSlot(slot);
        }
        GUI.color = Color.white;
        GUILayout.EndHorizontal();

        if (isExpanded)
        {
            DrawDropdownPanel(slot);
        }
    }

    private void DrawDropdownPanel(SoundSlot slot)
    {
        List<AudioClip> catList = _categoryClips.TryGetValue(slot.categoryFolder, out List<AudioClip> cList)
            ? cList
            : _allClips;

        GUILayout.BeginVertical("box");

        // Filtre ve havuz secim cubugu (layout degisiklikleri Layout fazina ertelenir)
        GUILayout.BeginHorizontal();
        GUI.color = !_showAllPool ? new Color(0.35f, 0.85f, 1f) : Color.white;
        if (GUILayout.Button($"Kategori ({catList.Count})", GUILayout.Width(118)))
        {
            _hasPendingShowAll = true;
            _pendingShowAll = false;
            _resetDropdownScrollOnLayout = true;
        }

        GUI.color = _showAllPool ? new Color(0.35f, 0.85f, 1f) : Color.white;
        if (GUILayout.Button($"Tum Havuz ({_allClips.Count})", GUILayout.Width(122)))
        {
            _hasPendingShowAll = true;
            _pendingShowAll = true;
            _resetDropdownScrollOnLayout = true;
        }
        GUI.color = Color.white;

        GUILayout.Label("Ara:", GUILayout.Width(30));
        string typed = GUILayout.TextField(_hasPendingSearch ? _pendingSearch : (_searchFilter ?? ""), GUILayout.ExpandWidth(true));
        if (typed != (_hasPendingSearch ? _pendingSearch : (_searchFilter ?? "")))
        {
            _hasPendingSearch = true;
            _pendingSearch = typed;
        }
        if (GUILayout.Button("X", GUILayout.Width(24)))
        {
            _hasPendingSearch = true;
            _pendingSearch = "";
            GUI.FocusControl(null);
        }
        GUILayout.EndHorizontal();

        AudioClip currentClip = slot.getter != null ? slot.getter() : null;
        string filter = (_searchFilter ?? "").Trim();
        bool hasFilter = filter.Length > 0;
        float previewVol = slot.volumeGetter != null ? Mathf.Clamp01(slot.volumeGetter()) : 0.9f;

        _dropdownScroll = GUILayout.BeginScrollView(_dropdownScroll, GUILayout.Height(185));

        if (slot.allowProcedural)
        {
            const string procLabel = "Prosedurel (Varsayilan)";
            if (!hasFilter || procLabel.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                bool isSel = currentClip == null;
                AudioClip procClip = slot.proceduralGetter != null ? slot.proceduralGetter() : null;
                DrawDropdownOptionRow(procLabel, isSel, () =>
                {
                    slot.setter?.Invoke(null);
                    PreviewClip(procClip, previewVol);
                }, () => PreviewClip(procClip, previewVol));
            }
        }

        if (!slot.allowProcedural && slot.originalClip != null && !_clipToResourcePath.ContainsKey(slot.originalClip))
        {
            string origLabel = $"[Orijinal] {slot.originalClip.name}";
            if (!hasFilter || origLabel.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                bool isSel = currentClip == slot.originalClip;
                AudioClip orig = slot.originalClip;
                DrawDropdownOptionRow(origLabel, isSel, () =>
                {
                    slot.setter?.Invoke(orig);
                    PreviewClip(orig, previewVol);
                }, () => PreviewClip(orig, previewVol));
            }
        }

        List<AudioClip> source = _showAllPool ? _allClips : catList;
        for (int i = 0; i < source.Count; i++)
        {
            AudioClip clip = source[i];
            if (clip == null) continue;
            if (hasFilter && clip.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            bool isSel = currentClip == clip;
            string catPrefix = _showAllPool && _clipToCategory.TryGetValue(clip, out string cFolder)
                ? $"[{cFolder}] "
                : "";
            string itemLabel = $"{catPrefix}{clip.name}  ({clip.length:F2}s)";
            DrawDropdownOptionRow(itemLabel, isSel, () =>
            {
                slot.setter?.Invoke(clip);
                PreviewClip(clip, previewVol);
            }, () => PreviewClip(clip, previewVol));
        }

        GUILayout.EndScrollView();
        GUILayout.EndVertical();
    }

    private void DrawDropdownOptionRow(string label, bool isSelected, Action onSelect, Action onPreview)
    {
        GUILayout.BeginHorizontal();
        GUI.color = isSelected ? new Color(0.45f, 1f, 0.55f) : new Color(0.90f, 0.92f, 0.96f);
        string prefix = isSelected ? "✓ " : "   ";
        if (GUILayout.Button(prefix + label, _leftButtonStyle ?? GUI.skin.button, GUILayout.ExpandWidth(true), GUILayout.Height(22)))
        {
            onSelect?.Invoke();
        }
        GUI.color = new Color(0.55f, 0.88f, 1f);
        if (GUILayout.Button("▶", GUILayout.Width(28), GUILayout.Height(22)))
        {
            onPreview?.Invoke();
        }
        GUI.color = Color.white;
        GUILayout.EndHorizontal();
    }
}
