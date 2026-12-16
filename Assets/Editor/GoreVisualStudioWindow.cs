using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Satin alinan 80+ Gore / Iskelet / Et modelini 3D galeride goruntuleyip 360 derece inceleyebilecegin,
/// tek tikla 18 farkli anatomi slotuna atayabilecegin ve sahnede gercek SWAT dusmaniyla 1:1 yan yana
/// boyut/rotasyon karsilastirmasi yapabilecegin Editör Studyosu.
/// </summary>
public class GoreVisualStudioWindow : EditorWindow
{
    private const string LibraryAssetPath = "Assets/Resources/GoreMeshLibrary.asset";
    private const string MeshesRoot = "Assets/_AssetPacks/Gore_BodyAndBones/Meshes";
    private const string CustomHeadsRoot = "Assets/_AssetPacks/Gore_BodyAndBones/CustomHeads";
    private const string SwatVisualPrefabPath = "Assets/Low Poly Character Series 1_SWAT/Prefabs/Characters/Character_SWAT_A_1.prefab";
    private const string SwatFallbackPrefabPath = "Assets/Resources/Enemies/SWAT_Shooter.prefab";
    private const string CompareTempRootName = "_GORE_STUDIO_COMPARE_TEMP";

    private static readonly string[] CategoryLabels =
    {
        "Özel Kafalar",
        "Erkek Uzuv",
        "İskelet",
        "Et Yığını",
        "Kadın Uzuv",
        "Hayvan"
    };

    private static readonly string[] CategoryFolders =
    {
        CustomHeadsRoot,
        MeshesRoot + "/BodyParts_Male",
        MeshesRoot + "/HumanSkeleton",
        MeshesRoot + "/FleshHeaps",
        MeshesRoot + "/BodyParts_Female",
        MeshesRoot + "/AnimalSkullsAndBones"
    };

    private static readonly GoreSlotType[] LimbSlots =
    {
        GoreSlotType.SeveredUpperArm,
        GoreSlotType.SeveredLowerArmOrHand,
        GoreSlotType.SeveredUpperLeg,
        GoreSlotType.SeveredLowerLegOrFoot
    };

    private static readonly GoreSlotType[] StumpSlots =
    {
        GoreSlotType.DamagedHeadReplacement,
        GoreSlotType.NeckStumpMeat,
        GoreSlotType.ArmStumpMeat,
        GoreSlotType.LegStumpMeat,
        GoreSlotType.ArmBoneTip,
        GoreSlotType.LegBoneTip,
        GoreSlotType.NeckBoneTip
    };

    private static readonly GoreSlotType[] ExplosionSlots =
    {
        GoreSlotType.HeadshotGibs,
        GoreSlotType.ExplosionSkull,
        GoreSlotType.ExplosionJaw,
        GoreSlotType.ExplosionRibcage,
        GoreSlotType.ExplosionPelvis,
        GoreSlotType.ExplosionLongBones,
        GoreSlotType.ExplosionMeatChunks,
        GoreSlotType.ExplosionFloorHeaps
    };

    private GoreMeshLibrary _library;
    private int _selectedCategory = 1;
    private string _searchQuery = "";
    private float _thumbSize = 86f;

    private readonly List<GameObject> _catalogModels = new List<GameObject>();
    private GameObject _selectedModel;
    private Editor _previewEditor;
    private string _selectedModelStats = "";

    private GoreSlotType _activeSlot = GoreSlotType.SeveredUpperArm;
    private bool _compareActive = false;
    private Vector3 _compareOrigin = Vector3.zero;
    private bool _compareOriginInitialized = false;

    private Vector2 _galleryScroll;
    private Vector2 _slotScroll;

    [MenuItem("Tools/Gore Visual Studio")]
    public static void OpenWindow()
    {
        GoreVisualStudioWindow win = GetWindow<GoreVisualStudioWindow>("Gore Visual Studio");
        win.minSize = new Vector2(1060f, 620f);
        win.Show();
    }

    private void OnEnable()
    {
        LoadOrCreateLibrary();
        RefreshCatalog();
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        DestroyPreviewEditor();
        CleanupComparisonScene();
    }

    private void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.EnteredPlayMode)
        {
            _compareActive = false;
            CleanupComparisonScene();
        }
    }

    private void LoadOrCreateLibrary()
    {
        _library = AssetDatabase.LoadAssetAtPath<GoreMeshLibrary>(LibraryAssetPath);
        if (_library == null)
        {
            SetupGorePackURP.RunSetup();
            _library = AssetDatabase.LoadAssetAtPath<GoreMeshLibrary>(LibraryAssetPath);
        }
    }

    private void RefreshCatalog()
    {
        _catalogModels.Clear();
        if (_selectedCategory < 0 || _selectedCategory >= CategoryFolders.Length) _selectedCategory = 0;

        string folder = CategoryFolders[_selectedCategory];
        if (!AssetDatabase.IsValidFolder(folder)) return;

        string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { folder });
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });
        List<string> paths = new List<string>(modelGuids.Length + prefabGuids.Length);
        for (int i = 0; i < modelGuids.Length; i++)
        {
            string p = AssetDatabase.GUIDToAssetPath(modelGuids[i]);
            if (!string.IsNullOrEmpty(p) && !paths.Contains(p)) paths.Add(p);
        }
        for (int i = 0; i < prefabGuids.Length; i++)
        {
            string p = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
            if (!string.IsNullOrEmpty(p) && !paths.Contains(p)) paths.Add(p);
        }
        paths.Sort(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < paths.Count; i++)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
            if (go != null) _catalogModels.Add(go);
        }

        if (_selectedModel == null && _catalogModels.Count > 0)
        {
            SelectModel(_catalogModels[0]);
        }
    }

    private void SelectModel(GameObject model)
    {
        if (_selectedModel == model && _previewEditor != null) return;
        _selectedModel = model;
        DestroyPreviewEditor();
        _selectedModelStats = "";

        if (_selectedModel != null)
        {
            _previewEditor = Editor.CreateEditor(_selectedModel);
            ComputeModelStats(_selectedModel);
        }
    }

    private void ComputeModelStats(GameObject model)
    {
        if (model == null)
        {
            _selectedModelStats = "";
            return;
        }

        MeshFilter[] mfs = model.GetComponentsInChildren<MeshFilter>(true);
        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool hasBounds = false;
        int verts = 0;
        int meshes = 0;

        for (int i = 0; i < mfs.Length; i++)
        {
            MeshFilter mf = mfs[i];
            if (mf == null || mf.sharedMesh == null) continue;
            verts += mf.sharedMesh.vertexCount;
            meshes++;
            Bounds b = mf.sharedMesh.bounds;
            if (!hasBounds)
            {
                bounds = b;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(b);
            }
        }

        Vector3 s = hasBounds ? bounds.size : Vector3.zero;
        _selectedModelStats = $"Ölçü: {s.x:F2}m × {s.y:F2}m × {s.z:F2}m  |  Vertex: {verts}  |  Mesh: {meshes}";
    }

    private void DestroyPreviewEditor()
    {
        if (_previewEditor != null)
        {
            DestroyImmediate(_previewEditor);
            _previewEditor = null;
        }
    }

    private void OnGUI()
    {
        DrawTopToolbar();

        if (_library == null)
        {
            EditorGUILayout.HelpBox("GoreMeshLibrary.asset bulunamadı. Yukarıdan Yenile veya Tools → Setup Gore Body & Bones Pack (URP) çalıştır.", MessageType.Warning);
            return;
        }

        EditorGUILayout.BeginHorizontal();
        DrawLeftGalleryPanel();
        DrawCenterPreviewPanel();
        DrawRightSlotPanel();
        EditorGUILayout.EndHorizontal();

        if (AssetPreview.IsLoadingAssetPreviews())
        {
            Repaint();
        }
    }

    private void DrawTopToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        GUILayout.Label("Kütüphane:", GUILayout.Width(68));
        GoreMeshLibrary newLib = (GoreMeshLibrary)EditorGUILayout.ObjectField(_library, typeof(GoreMeshLibrary), false, GUILayout.Width(210));
        if (newLib != _library)
        {
            _library = newLib;
            RebuildCompareIfActive();
        }

        if (GUILayout.Button("🔄 Yenile", EditorStyles.toolbarButton, GUILayout.Width(72)))
        {
            LoadOrCreateLibrary();
            RefreshCatalog();
            AssetDatabase.SaveAssets();
        }

        GUI.backgroundColor = _compareActive ? new Color(0.35f, 0.9f, 0.45f) : new Color(0.95f, 0.78f, 0.35f);
        if (GUILayout.Button(_compareActive ? "🎭 SWAT 1:1 Aktif (Güncelle)" : "🎭 SWAT Yanında 1:1 Karşılaştır", EditorStyles.toolbarButton, GUILayout.Width(215)))
        {
            _compareActive = true;
            _compareOriginInitialized = false;
            RebuildSwatComparisonScene(focusCamera: true);
        }
        GUI.backgroundColor = Color.white;

        if (_compareActive && GUILayout.Button("🎯 Kamerayı Odakla", EditorStyles.toolbarButton, GUILayout.Width(120)))
        {
            FocusSceneCameraOnCompare();
        }

        if (GUILayout.Button("🧹 Testi Temizle", EditorStyles.toolbarButton, GUILayout.Width(105)))
        {
            _compareActive = false;
            CleanupComparisonScene();
        }

        GUILayout.FlexibleSpace();

        if (GUILayout.Button("↺ Varsayılan Slotları Doldur", EditorStyles.toolbarButton, GUILayout.Width(165)))
        {
            if (EditorUtility.DisplayDialog(
                "Varsayılanlara Sıfırla",
                "Tüm 18 gore slotunun model, boyut ve rotasyon ayarları varsayılana sıfırlansın mı?",
                "Evet, Sıfırla",
                "İptal"))
            {
                Undo.RecordObject(_library, "Reset Gore Slots to Defaults");
                SetupGorePackURP.PopulateDefaultSlots(_library, forceOverwrite: true);
                SaveLibraryEdits();
                RebuildCompareIfActive();
            }
        }

        EditorGUILayout.EndHorizontal();
    }

    private void DrawLeftGalleryPanel()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(355), GUILayout.ExpandHeight(true));
        GUILayout.Label("1. 3D MODEL GALERİSİ", EditorStyles.boldLabel);

        int newCat = GUILayout.SelectionGrid(_selectedCategory, CategoryLabels, 3);
        if (newCat != _selectedCategory)
        {
            _selectedCategory = newCat;
            RefreshCatalog();
        }

        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Ara:", GUILayout.Width(32));
        _searchQuery = EditorGUILayout.TextField(_searchQuery);
        if (!string.IsNullOrEmpty(_searchQuery) && GUILayout.Button("✕", GUILayout.Width(22)))
        {
            _searchQuery = "";
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Önizleme:", GUILayout.Width(62));
        _thumbSize = GUILayout.HorizontalSlider(_thumbSize, 64f, 120f);
        EditorGUILayout.EndHorizontal();

        GoreSlotConfig activeConfig = _library.GetSlot(_activeSlot);
        int cols = Mathf.Max(2, Mathf.FloorToInt(330f / (_thumbSize + 10f)));

        _galleryScroll = EditorGUILayout.BeginScrollView(_galleryScroll);
        List<GameObject> filtered = new List<GameObject>(_catalogModels.Count);
        for (int i = 0; i < _catalogModels.Count; i++)
        {
            GameObject m = _catalogModels[i];
            if (m == null) continue;
            if (!string.IsNullOrEmpty(_searchQuery) &&
                m.name.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }
            filtered.Add(m);
        }

        for (int i = 0; i < filtered.Count; i += cols)
        {
            EditorGUILayout.BeginHorizontal();
            for (int c = 0; c < cols; c++)
            {
                int idx = i + c;
                if (idx >= filtered.Count)
                {
                    GUILayout.FlexibleSpace();
                    continue;
                }

                GameObject model = filtered[idx];
                bool isSelected = model == _selectedModel;
                bool isInActiveSlot = ContainsPrefab(activeConfig, model);

                Texture2D preview = AssetPreview.GetAssetPreview(model);
                if (preview == null) preview = AssetPreview.GetMiniThumbnail(model);

                GUI.backgroundColor = isSelected
                    ? new Color(1.0f, 0.80f, 0.25f)
                    : (isInActiveSlot ? new Color(0.45f, 0.92f, 0.55f) : Color.white);

                string shortName = model.name.Replace("SM_", "");
                if (isInActiveSlot) shortName = "★ " + shortName;

                GUIContent content = new GUIContent(shortName, preview, model.name);
                GUIStyle tileStyle = new GUIStyle(GUI.skin.button)
                {
                    imagePosition = ImagePosition.ImageAbove,
                    fontSize = 10,
                    wordWrap = true,
                    alignment = TextAnchor.LowerCenter,
                    padding = new RectOffset(3, 3, 4, 4)
                };

                if (GUILayout.Button(content, tileStyle, GUILayout.Width(_thumbSize), GUILayout.Height(_thumbSize + 24f)))
                {
                    SelectModel(model);
                }
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.EndVertical();
    }

    private void DrawCenterPreviewPanel()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(355), GUILayout.ExpandHeight(true));
        GUILayout.Label("2. 360° MODEL İNCELEME", EditorStyles.boldLabel);

        if (_selectedModel == null)
        {
            EditorGUILayout.HelpBox("Soldan bir model seç.", MessageType.Info);
            EditorGUILayout.EndVertical();
            return;
        }

        GUILayout.Label(_selectedModel.name, EditorStyles.largeLabel);
        if (!string.IsNullOrEmpty(_selectedModelStats))
        {
            GUILayout.Label(_selectedModelStats, EditorStyles.miniLabel);
        }

        Rect previewRect = GUILayoutUtility.GetRect(330f, 360f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (_previewEditor != null)
        {
            _previewEditor.OnInteractivePreviewGUI(previewRect, EditorStyles.helpBox);
        }

        GUILayout.Space(6);
        EditorGUILayout.LabelField("Aktif Hedef Slot: " + GoreMeshLibrary.GetSlotDisplayName(_activeSlot), EditorStyles.boldLabel);

        GUI.backgroundColor = new Color(0.35f, 0.88f, 0.45f);
        if (GUILayout.Button("✓ Seçili Slotun TEK Modeli Yap", GUILayout.Height(34)))
        {
            AssignSelectedModelToActiveSlot(replaceExisting: true);
        }

        GUI.backgroundColor = new Color(0.35f, 0.72f, 0.95f);
        if (GUILayout.Button("+ Seçili Slota Varyasyon Olarak Ekle", GUILayout.Height(28)))
        {
            AssignSelectedModelToActiveSlot(replaceExisting: false);
        }
        GUI.backgroundColor = Color.white;

        if (GUILayout.Button("📄 Project Penceresinde Göster", GUILayout.Height(22)))
        {
            EditorGUIUtility.PingObject(_selectedModel);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawRightSlotPanel()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        GUILayout.Label("3. SLOTLAR & CANLI SWAT BOYUT AYARI", EditorStyles.boldLabel);

        _slotScroll = EditorGUILayout.BeginScrollView(_slotScroll);

        DrawSlotGroup("KOPAN UZUVLAR (EL / KOL / BACAK AYRIMI)", LimbSlots);
        GUILayout.Space(4);
        DrawSlotGroup("KESİK KÜTÜKLER & KIRIK KEMİK UÇLARI", StumpSlots);
        GUILayout.Space(4);
        DrawSlotGroup("HEADSHOT & PATLAMA PARÇALARI", ExplosionSlots);

        GUILayout.Space(10);
        DrawActiveSlotInspector();

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    private void DrawSlotGroup(string title, GoreSlotType[] slots)
    {
        GUILayout.Label(title, EditorStyles.miniBoldLabel);
        for (int i = 0; i < slots.Length; i += 2)
        {
            EditorGUILayout.BeginHorizontal();
            for (int c = 0; c < 2; c++)
            {
                int idx = i + c;
                if (idx >= slots.Length)
                {
                    GUILayout.FlexibleSpace();
                    continue;
                }

                GoreSlotType st = slots[idx];
                GoreSlotConfig cfg = _library.GetSlot(st);
                int count = cfg != null && cfg.prefabs != null ? cfg.prefabs.Length : 0;
                bool active = st == _activeSlot;
                bool enabled = cfg != null && cfg.enabled;

                GUI.backgroundColor = active
                    ? new Color(1.0f, 0.80f, 0.25f)
                    : (enabled ? Color.white : new Color(0.72f, 0.72f, 0.72f));

                string label = $"{GoreMeshLibrary.GetSlotDisplayName(st)} ({count})";
                if (GUILayout.Button(label, GUILayout.Height(24), GUILayout.ExpandWidth(true)))
                {
                    _activeSlot = st;
                    RebuildCompareIfActive();
                }
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();
        }
    }

    private void DrawActiveSlotInspector()
    {
        GoreSlotConfig slot = _library.GetSlot(_activeSlot);
        if (slot == null) return;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        GUILayout.Label("SEÇİLİ SLOT: " + GoreMeshLibrary.GetSlotDisplayName(_activeSlot), EditorStyles.boldLabel);

        bool changed = false;

        bool newEnabled = EditorGUILayout.Toggle("Slot Aktif", slot.enabled);
        if (newEnabled != slot.enabled)
        {
            Undo.RecordObject(_library, "Toggle Gore Slot");
            slot.enabled = newEnabled;
            changed = true;
        }

        // Atanan modeller listesi
        GUILayout.Label("Atanan Modeller (tıkla → önizle):", EditorStyles.miniBoldLabel);
        if (slot.prefabs == null || slot.prefabs.Length == 0)
        {
            EditorGUILayout.HelpBox("Bu slotta model yok (oyunda hiçbir şey çıkmaz). Soldan bir model seçip ata.", MessageType.Info);
        }
        else
        {
            for (int i = 0; i < slot.prefabs.Length; i++)
            {
                GameObject p = slot.prefabs[i];
                EditorGUILayout.BeginHorizontal();
                string pName = p != null ? p.name : "<Null>";
                if (GUILayout.Button(pName, EditorStyles.miniButtonLeft))
                {
                    if (p != null) SelectModel(p);
                }
                GUI.backgroundColor = new Color(0.92f, 0.35f, 0.35f);
                if (GUILayout.Button("✕", EditorStyles.miniButtonRight, GUILayout.Width(26)))
                {
                    Undo.RecordObject(_library, "Remove Gore Prefab");
                    RemovePrefabAtIndex(slot, i);
                    changed = true;
                    GUI.backgroundColor = Color.white;
                    EditorGUILayout.EndHorizontal();
                    break;
                }
                GUI.backgroundColor = Color.white;
                EditorGUILayout.EndHorizontal();
            }
        }

        GUILayout.Space(6);
        GUILayout.Label("Materyal Seçimi:", EditorStyles.miniBoldLabel);
        Material newMat = (Material)EditorGUILayout.ObjectField("Özel Materyal", slot.overrideMaterial, typeof(Material), false);
        if (newMat != slot.overrideMaterial)
        {
            Undo.RecordObject(_library, "Change Gore Material");
            slot.overrideMaterial = newMat;
            changed = true;
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Kendi", EditorStyles.miniButton)) { Undo.RecordObject(_library, "Mat"); slot.overrideMaterial = null; changed = true; }
        if (GUILayout.Button("Kanlı Kemik", EditorStyles.miniButton)) { Undo.RecordObject(_library, "Mat"); slot.overrideMaterial = _library.fleshSkeletonMat; changed = true; }
        if (GUILayout.Button("Temiz Kemik", EditorStyles.miniButton)) { Undo.RecordObject(_library, "Mat"); slot.overrideMaterial = _library.cleanSkeletonMat; changed = true; }
        if (GUILayout.Button("Et", EditorStyles.miniButton)) { Undo.RecordObject(_library, "Mat"); slot.overrideMaterial = _library.fleshHeapMat; changed = true; }
        if (GUILayout.Button("Erkek 1", EditorStyles.miniButton)) { Undo.RecordObject(_library, "Mat"); slot.overrideMaterial = _library.maleBodyMat; changed = true; }
        if (GUILayout.Button("Erkek 2", EditorStyles.miniButton)) { Undo.RecordObject(_library, "Mat"); slot.overrideMaterial = _library.maleBodyMat02; changed = true; }
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(6);
        float baseMeters = GoreMeshLibrary.GetSlotDefaultBaseSize(_activeSlot);
        EditorGUILayout.BeginHorizontal();
        float newScale = EditorGUILayout.Slider($"Boyut Çarpanı ({baseMeters * slot.scaleMultiplier:F2}m)", slot.scaleMultiplier, 0.20f, 3.50f);
        if (GUILayout.Button("1.0x", GUILayout.Width(42))) newScale = 1.0f;
        EditorGUILayout.EndHorizontal();
        if (!Mathf.Approximately(newScale, slot.scaleMultiplier))
        {
            Undo.RecordObject(_library, "Scale Gore Slot");
            slot.scaleMultiplier = newScale;
            changed = true;
        }

        EditorGUILayout.BeginHorizontal();
        Vector3 newRot = EditorGUILayout.Vector3Field("Döndürme Ofseti (°)", slot.rotationOffset);
        if (GUILayout.Button("0°", GUILayout.Width(32), GUILayout.Height(18))) newRot = Vector3.zero;
        EditorGUILayout.EndHorizontal();
        if (newRot != slot.rotationOffset)
        {
            Undo.RecordObject(_library, "Rotate Gore Slot");
            slot.rotationOffset = newRot;
            changed = true;
        }

        EditorGUILayout.BeginHorizontal();
        Vector3 newPos = EditorGUILayout.Vector3Field("Konum Ofseti (m)", slot.positionOffset);
        if (GUILayout.Button("0", GUILayout.Width(32), GUILayout.Height(18))) newPos = Vector3.zero;
        EditorGUILayout.EndHorizontal();
        if (newPos != slot.positionOffset)
        {
            Undo.RecordObject(_library, "Move Gore Slot");
            slot.positionOffset = newPos;
            changed = true;
        }

        if (changed)
        {
            SaveLibraryEdits();
            RebuildCompareIfActive();
        }

        EditorGUILayout.EndVertical();
    }

    private void AssignSelectedModelToActiveSlot(bool replaceExisting)
    {
        if (_library == null || _selectedModel == null) return;
        GoreSlotConfig slot = _library.GetSlot(_activeSlot);
        if (slot == null) return;

        Undo.RecordObject(_library, "Assign Gore Model");
        if (replaceExisting || slot.prefabs == null || slot.prefabs.Length == 0)
        {
            slot.prefabs = new[] { _selectedModel };
        }
        else if (!ContainsPrefab(slot, _selectedModel))
        {
            List<GameObject> list = new List<GameObject>(slot.prefabs);
            list.Add(_selectedModel);
            slot.prefabs = list.ToArray();
        }

        slot.enabled = true;
        SaveLibraryEdits();
        RebuildCompareIfActive();
    }

    private static bool ContainsPrefab(GoreSlotConfig slot, GameObject prefab)
    {
        if (slot == null || slot.prefabs == null || prefab == null) return false;
        for (int i = 0; i < slot.prefabs.Length; i++)
        {
            if (slot.prefabs[i] == prefab) return true;
        }
        return false;
    }

    private static void RemovePrefabAtIndex(GoreSlotConfig slot, int index)
    {
        if (slot == null || slot.prefabs == null || index < 0 || index >= slot.prefabs.Length) return;
        List<GameObject> list = new List<GameObject>(slot.prefabs);
        list.RemoveAt(index);
        slot.prefabs = list.ToArray();
    }

    private void SaveLibraryEdits()
    {
        if (_library == null) return;
        EditorUtility.SetDirty(_library);
        AssetDatabase.SaveAssets();
        GoreMeshLibrary.ClearCache();
    }

    private void RebuildCompareIfActive()
    {
        if (_compareActive)
        {
            RebuildSwatComparisonScene(focusCamera: false);
        }
    }

    private void RebuildSwatComparisonScene(bool focusCamera)
    {
        CleanupComparisonScene();

        if (_library == null) return;

        if (!_compareOriginInitialized)
        {
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                _compareOrigin = new Vector3(sv.pivot.x, Mathf.Max(0f, sv.pivot.y - 0.85f), sv.pivot.z);
            }
            else
            {
                _compareOrigin = Vector3.zero;
            }
            _compareOriginInitialized = true;
        }

        GameObject root = new GameObject(CompareTempRootName);
        root.hideFlags = HideFlags.DontSave;
        root.transform.position = _compareOrigin;

        // 1. Gercek 1:1 SWAT modeli olustur
        GameObject swatAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SwatVisualPrefabPath);
        if (swatAsset == null) swatAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SwatFallbackPrefabPath);

        Transform targetBone = null;
        if (swatAsset != null)
        {
            GameObject swatGo = (GameObject)PrefabUtility.InstantiatePrefab(swatAsset);
            if (swatGo != null)
            {
                swatGo.name = "SWAT_1to1_Reference";
                swatGo.hideFlags = HideFlags.DontSave;
                swatGo.transform.SetParent(root.transform, false);
                swatGo.transform.localPosition = Vector3.zero;
                swatGo.transform.localRotation = Quaternion.identity;

                StripRuntimeComponents(swatGo);
                targetBone = ResolveSwatBoneForSlot(swatGo, _activeSlot);
            }
        }

        Vector3 onBodyPos = targetBone != null ? targetBone.position : (_compareOrigin + Vector3.up * 1.15f);
        Quaternion onBodyRot = targetBone != null ? targetBone.rotation : Quaternion.identity;
        Vector3 sideBySidePos = new Vector3(_compareOrigin.x + 0.78f, onBodyPos.y, _compareOrigin.z);

        GoreSlotConfig slot = _library.GetSlot(_activeSlot);
        GameObject previewPrefab = _selectedModel != null && ContainsPrefab(slot, _selectedModel)
            ? _selectedModel
            : GoreMeshLibrary.PickRandom(slot);
        if (previewPrefab == null) previewPrefab = _selectedModel;

        if (previewPrefab != null)
        {
            float baseSize = GoreMeshLibrary.GetSlotDefaultBaseSize(_activeSlot);
            bool alignZ = GoreMeshLibrary.IsSlotAlignLongAxisToZ(_activeSlot);
            bool alignY = GoreMeshLibrary.IsSlotAlignLongAxisToY(_activeSlot);

            GameObject onBodyVis = EnemyGoreSystem.InstantiateSlotVisual(
                slot,
                previewPrefab,
                root.transform,
                onBodyPos,
                onBodyRot,
                baseSize,
                1.0f,
                alignZ,
                alignY,
                castShadows: true);
            if (onBodyVis != null)
            {
                onBodyVis.name = "Preview_OnSwatBone";
                SetHideFlagsRecursive(onBodyVis, HideFlags.DontSave);
            }

            GameObject sideVis = EnemyGoreSystem.InstantiateSlotVisual(
                slot,
                previewPrefab,
                root.transform,
                sideBySidePos,
                Quaternion.identity,
                baseSize,
                1.0f,
                alignZ,
                alignY,
                castShadows: true);
            if (sideVis != null)
            {
                sideVis.name = "Preview_SideBySide_1to1";
                SetHideFlagsRecursive(sideVis, HideFlags.DontSave);
            }
        }

        if (focusCamera)
        {
            FocusSceneCameraOnCompare();
        }
        SceneView.RepaintAll();
    }

    private void FocusSceneCameraOnCompare()
    {
        SceneView sv = SceneView.lastActiveSceneView;
        if (sv == null) return;
        Vector3 center = _compareOrigin + new Vector3(0.32f, 1.05f, 0f);
        sv.LookAt(center, Quaternion.Euler(14f, 165f, 0f), 2.3f, false, false);
        sv.Repaint();
    }

    private static void StripRuntimeComponents(GameObject go)
    {
        MonoBehaviour[] mbs = go.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = mbs.Length - 1; i >= 0; i--)
        {
            if (mbs[i] != null) DestroyImmediate(mbs[i]);
        }

        Collider[] cols = go.GetComponentsInChildren<Collider>(true);
        for (int i = cols.Length - 1; i >= 0; i--)
        {
            if (cols[i] != null) DestroyImmediate(cols[i]);
        }

        Rigidbody[] rbs = go.GetComponentsInChildren<Rigidbody>(true);
        for (int i = rbs.Length - 1; i >= 0; i--)
        {
            if (rbs[i] != null) DestroyImmediate(rbs[i]);
        }

        AudioSource[] auds = go.GetComponentsInChildren<AudioSource>(true);
        for (int i = auds.Length - 1; i >= 0; i--)
        {
            if (auds[i] != null) DestroyImmediate(auds[i]);
        }
    }

    private static Transform ResolveSwatBoneForSlot(GameObject swatGo, GoreSlotType slotType)
    {
        Animator anim = swatGo.GetComponentInChildren<Animator>(true);
        if (anim == null || !anim.isHuman) return swatGo.transform;

        HumanBodyBones bone;
        switch (slotType)
        {
            case GoreSlotType.SeveredUpperArm:
            case GoreSlotType.ArmStumpMeat:
            case GoreSlotType.ArmBoneTip:
                bone = HumanBodyBones.LeftUpperArm;
                break;
            case GoreSlotType.SeveredLowerArmOrHand:
                bone = HumanBodyBones.LeftLowerArm;
                break;
            case GoreSlotType.SeveredUpperLeg:
            case GoreSlotType.LegStumpMeat:
            case GoreSlotType.LegBoneTip:
                bone = HumanBodyBones.LeftUpperLeg;
                break;
            case GoreSlotType.SeveredLowerLegOrFoot:
                bone = HumanBodyBones.LeftLowerLeg;
                break;
            case GoreSlotType.NeckStumpMeat:
            case GoreSlotType.NeckBoneTip:
            case GoreSlotType.HeadshotGibs:
            case GoreSlotType.ExplosionSkull:
            case GoreSlotType.ExplosionJaw:
                bone = HumanBodyBones.Neck;
                break;
            case GoreSlotType.DamagedHeadReplacement:
                bone = HumanBodyBones.Head;
                break;
            case GoreSlotType.ExplosionPelvis:
                bone = HumanBodyBones.Hips;
                break;
            default:
                bone = HumanBodyBones.Chest;
                break;
        }

        Transform t = anim.GetBoneTransform(bone);
        if (t == null && bone == HumanBodyBones.Neck) t = anim.GetBoneTransform(HumanBodyBones.Head);
        return t != null ? t : swatGo.transform;
    }

    private static void SetHideFlagsRecursive(GameObject root, HideFlags flags)
    {
        if (root == null) return;
        root.hideFlags = flags;
        for (int i = 0; i < root.transform.childCount; i++)
        {
            SetHideFlagsRecursive(root.transform.GetChild(i).gameObject, flags);
        }
    }

    private static void CleanupComparisonScene()
    {
        GameObject[] allRoots = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = allRoots.Length - 1; i >= 0; i--)
        {
            GameObject go = allRoots[i];
            if (go != null && go.name == CompareTempRootName && !EditorUtility.IsPersistent(go))
            {
                DestroyImmediate(go);
            }
        }
    }
}
