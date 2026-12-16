using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class SetupGorePackURP
{
    private const string SessionKey = "SetupGorePackURP_V8";
    private const string RootPath = "Assets/_AssetPacks/Gore_BodyAndBones";
    private const string TexturesPath = RootPath + "/Textures";
    private const string MaterialsPath = RootPath + "/Materials";
    private const string MeshesPath = RootPath + "/Meshes";
    private const string CustomHeadsPath = RootPath + "/CustomHeads";
    private const string ResourcesPath = "Assets/Resources";
    private const string LibraryAssetPath = "Assets/Resources/GoreMeshLibrary.asset";

    static SetupGorePackURP()
    {
        if (!SessionState.GetBool(SessionKey, false))
        {
            SessionState.SetBool(SessionKey, true);
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    RunSetup();
                }
                else
                {
                    SessionState.SetBool(SessionKey, false);
                }
            };
        }
    }

    [MenuItem("Tools/Setup Gore Body & Bones Pack (URP)")]
    public static void MenuRunSetup()
    {
        RunSetup();
    }

    public static void RunSetup()
    {
        if (!AssetDatabase.IsValidFolder(TexturesPath) || !AssetDatabase.IsValidFolder(MeshesPath))
        {
            return;
        }

        if (!AssetDatabase.IsValidFolder(MaterialsPath))
        {
            AssetDatabase.CreateFolder(RootPath, "Materials");
        }
        if (!AssetDatabase.IsValidFolder(CustomHeadsPath))
        {
            AssetDatabase.CreateFolder(RootPath, "CustomHeads");
        }

        ConfigureAllTextures();

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            Debug.LogWarning("[SetupGorePackURP] Universal Render Pipeline/Lit shader bulunamadi.");
            return;
        }

        Material matSkeletonFlesh    = EnsureUrpMaterial("Mat_Skeleton_Flesh",    "T_flesh_bones_skeleton_01", urpLit);
        Material matSkeletonClean    = EnsureUrpMaterial("Mat_Skeleton_Clean",    "T_clean_bones_skeleton_01", urpLit);
        Material matFleshHeap        = EnsureUrpMaterial("Mat_Flesh_Heap",        "T_flesh_heap_01",           urpLit);
        Material matMaleBody01       = EnsureUrpMaterial("Mat_MaleBody_01",       "T_body_parts",              urpLit);
        Material matMaleBody02       = EnsureUrpMaterial("Mat_MaleBody_02",       "T_body_parts_02",           urpLit);
        Material matFemaleBody01     = EnsureUrpMaterial("Mat_FemaleBody_01",     "T_female_body_parts_01",    urpLit);
        Material matFemaleBody02     = EnsureUrpMaterial("Mat_FemaleBody_02",     "T_female_body_parts_02",    urpLit);
        Material matAnimalBoneFlesh  = EnsureUrpMaterial("Mat_AnimalBones_Flesh", "T_flesh_animal_bones_01",   urpLit);
        Material matAnimalBoneClean  = EnsureUrpMaterial("Mat_AnimalBones_Clean", "T_clean_animal_bones_01",   urpLit);
        Material matAnimalSkullFlesh = EnsureUrpMaterial("Mat_AnimalSkull_Flesh", "T_flesh_skull_01",          urpLit);
        Material matAnimalSkullClean = EnsureUrpMaterial("Mat_AnimalSkull_Clean", "T_clean_skull_01",          urpLit);

        // Keep references to clean variants active even before scene placement
        if (matSkeletonClean == null || matMaleBody02 == null || matAnimalBoneClean == null || matAnimalSkullClean == null)
        {
            Debug.LogWarning("[SetupGorePackURP] Bazi opsiyonel gore materyalleri olusturulamadi.");
        }

        AssetDatabase.SaveAssets();

        int remappedFbxCount = 0;
        remappedFbxCount += RemapFolderFbx(MeshesPath + "/HumanSkeleton", "21 - Default", matSkeletonFlesh);
        remappedFbxCount += RemapFolderFbx(MeshesPath + "/FleshHeaps", "flesh_heap_01", matFleshHeap);
        remappedFbxCount += RemapFolderFbx(MeshesPath + "/BodyParts_Male", "Default", matMaleBody01);
        remappedFbxCount += RemapFemaleFolderFbx(MeshesPath + "/BodyParts_Female", matFemaleBody01, matFemaleBody02);
        remappedFbxCount += RemapAnimalFolderFbx(MeshesPath + "/AnimalSkullsAndBones", matAnimalSkullFlesh, matAnimalBoneFlesh);

        if (remappedFbxCount > 0)
        {
            AssetDatabase.SaveAssets();
        }

        bool libReady = EnsureGoreMeshLibraryAsset(
            matSkeletonFlesh,
            matSkeletonClean,
            matFleshHeap,
            matMaleBody01,
            matMaleBody02,
            matFemaleBody01,
            matFemaleBody02);

        Debug.Log($"[SetupGorePackURP] Tamamlandi! 11 URP/Lit materyal hazir, {remappedFbxCount} FBX guncellendi, GoreMeshLibrary={(libReady ? "Hazir" : "Olusturulamadi")}.");
    }

    private static void ConfigureAllTextures()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesPath });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;

            string fileName = Path.GetFileName(path);
            bool dirty = false;

            if (ti.maxTextureSize != 2048)
            {
                ti.maxTextureSize = 2048;
                dirty = true;
            }

            if (fileName.EndsWith("_Normal.png", StringComparison.OrdinalIgnoreCase))
            {
                if (ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    dirty = true;
                }
                if (ti.sRGBTexture)
                {
                    ti.sRGBTexture = false;
                    dirty = true;
                }
            }
            else if (fileName.EndsWith("_MetallicSmoothness.png", StringComparison.OrdinalIgnoreCase)
                  || fileName.EndsWith("_AO.png", StringComparison.OrdinalIgnoreCase))
            {
                if (ti.textureType != TextureImporterType.Default)
                {
                    ti.textureType = TextureImporterType.Default;
                    dirty = true;
                }
                if (ti.sRGBTexture)
                {
                    ti.sRGBTexture = false;
                    dirty = true;
                }
                if (ti.alphaIsTransparency)
                {
                    ti.alphaIsTransparency = false;
                    dirty = true;
                }
            }
            else if (fileName.EndsWith("_Albedo.png", StringComparison.OrdinalIgnoreCase))
            {
                if (ti.textureType != TextureImporterType.Default)
                {
                    ti.textureType = TextureImporterType.Default;
                    dirty = true;
                }
                if (!ti.sRGBTexture)
                {
                    ti.sRGBTexture = true;
                    dirty = true;
                }
            }

            if (dirty)
            {
                ti.SaveAndReimport();
            }
        }
    }

    private static Material EnsureUrpMaterial(string matName, string texPrefix, Shader urpLit)
    {
        string matPath = $"{MaterialsPath}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        bool isNew = false;
        if (mat == null)
        {
            mat = new Material(urpLit);
            mat.name = matName;
            isNew = true;
        }
        else if (mat.shader != urpLit)
        {
            mat.shader = urpLit;
        }

        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/{texPrefix}_Albedo.png");
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/{texPrefix}_Normal.png");
        Texture2D metSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/{texPrefix}_MetallicSmoothness.png");
        Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/{texPrefix}_AO.png");

        mat.SetColor("_BaseColor", Color.white);
        if (albedo != null) mat.SetTexture("_BaseMap", albedo);

        if (normal != null)
        {
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", 1.0f);
            mat.EnableKeyword("_NORMALMAP");
        }

        if (metSmooth != null)
        {
            mat.SetTexture("_MetallicGlossMap", metSmooth);
            mat.SetFloat("_Metallic", 1.0f);
            mat.SetFloat("_Smoothness", 1.0f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        }

        if (ao != null)
        {
            mat.SetTexture("_OcclusionMap", ao);
            mat.SetFloat("_OcclusionStrength", 1.0f);
        }

        if (isNew)
        {
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
        {
            EditorUtility.SetDirty(mat);
        }

        return mat;
    }

    private static int RemapFolderFbx(string folderPath, string slotName, Material targetMat)
    {
        if (targetMat == null || !AssetDatabase.IsValidFolder(folderPath)) return 0;
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folderPath });
        int count = 0;
        for (int i = 0; i < guids.Length; i++)
        {
            string fbxPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (RemapSingleSlot(fbxPath, slotName, targetMat)) count++;
        }
        return count;
    }

    private static int RemapFemaleFolderFbx(string folderPath, Material slot1Mat, Material slot2Mat)
    {
        if (!AssetDatabase.IsValidFolder(folderPath)) return 0;
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folderPath });
        int count = 0;
        for (int i = 0; i < guids.Length; i++)
        {
            string fbxPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            bool changed = false;
            if (RemapSingleSlot(fbxPath, "1", slot1Mat, deferReimport: true)) changed = true;
            if (RemapSingleSlot(fbxPath, "2", slot2Mat, deferReimport: true)) changed = true;
            if (changed)
            {
                AssetImporter imp = AssetImporter.GetAtPath(fbxPath);
                if (imp != null) imp.SaveAndReimport();
                count++;
            }
        }
        return count;
    }

    private static int RemapAnimalFolderFbx(string folderPath, Material skullMat, Material boneMat)
    {
        if (!AssetDatabase.IsValidFolder(folderPath)) return 0;
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folderPath });
        int count = 0;
        for (int i = 0; i < guids.Length; i++)
        {
            string fbxPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            string name = Path.GetFileNameWithoutExtension(fbxPath);
            Material mat = name.StartsWith("SM_skull_", StringComparison.OrdinalIgnoreCase) ? skullMat : boneMat;
            if (RemapSingleSlot(fbxPath, "21 - Default", mat)) count++;
        }
        return count;
    }

    private static bool RemapSingleSlot(string fbxPath, string slotName, Material targetMat, bool deferReimport = false)
    {
        if (targetMat == null) return false;
        ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (mi == null) return false;

        AssetImporter.SourceAssetIdentifier id = new AssetImporter.SourceAssetIdentifier(typeof(Material), slotName);
        Dictionary<AssetImporter.SourceAssetIdentifier, UnityEngine.Object> map = mi.GetExternalObjectMap();
        if (map != null && map.TryGetValue(id, out UnityEngine.Object existing) && existing == targetMat)
        {
            return false;
        }

        mi.AddRemap(id, targetMat);
        if (!deferReimport)
        {
            mi.SaveAndReimport();
        }
        return true;
    }

    private static bool EnsureGoreMeshLibraryAsset(
        Material matSkeletonFlesh,
        Material matSkeletonClean,
        Material matFleshHeap,
        Material matMaleBody01,
        Material matMaleBody02,
        Material matFemaleBody01,
        Material matFemaleBody02)
    {
        if (!AssetDatabase.IsValidFolder(ResourcesPath))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        GoreMeshLibrary lib = AssetDatabase.LoadAssetAtPath<GoreMeshLibrary>(LibraryAssetPath);
        bool isNew = false;
        if (lib == null)
        {
            lib = ScriptableObject.CreateInstance<GoreMeshLibrary>();
            isNew = true;
        }

        lib.fleshSkeletonMat = matSkeletonFlesh;
        lib.cleanSkeletonMat = matSkeletonClean;
        lib.fleshHeapMat = matFleshHeap;
        lib.maleBodyMat = matMaleBody01;
        lib.maleBodyMat02 = matMaleBody02;
        lib.femaleBodyMat01 = matFemaleBody01;
        lib.femaleBodyMat02 = matFemaleBody02;

        PopulateDefaultSlots(lib, forceOverwrite: false);
        PopulateCatalogModels(lib);

        if (isNew)
        {
            AssetDatabase.CreateAsset(lib, LibraryAssetPath);
        }
        else
        {
            EditorUtility.SetDirty(lib);
        }

        AssetDatabase.SaveAssets();
        GoreMeshLibrary.ClearCache();
        return lib != null;
    }

    public static void PopulateDefaultSlots(GoreMeshLibrary lib, bool forceOverwrite)
    {
        if (lib == null) return;

        Material matSkeletonFlesh = lib.fleshSkeletonMat;
        Material matFleshHeap = lib.fleshHeapMat;
        Material matMaleBody01 = lib.maleBodyMat;

        bool forceAll = forceOverwrite || !lib.hasVerifiedAllSlotsV8;
        lib.hasCorrectedMaleAnatV5 = true;
        lib.hasVerifiedAllSlotsV8 = true;

        // Ayrilmis Kopan Uzuv Slotlari (Ust Kol / Alt Kol-El / Ust Bacak / Alt Bacak-Ayak — Kullanici Dogrulamali)
        SeedSlot(lib.GetSlot(GoreSlotType.SeveredUpperArm), matMaleBody01, 1.0f, true, forceAll,
            MeshesPath + "/BodyParts_Male/07_Kopuk_Kol_Tam.fbx",
            MeshesPath + "/BodyParts_Male/14_Elsiz_Kol_A.fbx",
            MeshesPath + "/BodyParts_Male/15_Elsiz_Kol_B.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.SeveredLowerArmOrHand), matMaleBody01, 1.0f, true, forceAll,
            MeshesPath + "/BodyParts_Male/03_Kopuk_El_A.fbx",
            MeshesPath + "/BodyParts_Male/09_Kopuk_El_Parmakli_B.fbx",
            MeshesPath + "/BodyParts_Male/11_Kopuk_El_C.fbx",
            MeshesPath + "/BodyParts_Male/08_Kopuk_El_Parmaksiz.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.SeveredUpperLeg), matMaleBody01, 1.0f, true, forceAll,
            MeshesPath + "/BodyParts_Male/04_Kopuk_Bacak_A.fbx",
            MeshesPath + "/BodyParts_Male/06_Kopuk_Bacak_Yarali_B.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.SeveredLowerLegOrFoot), matMaleBody01, 1.0f, true, forceAll,
            MeshesPath + "/BodyParts_Male/02_Kopuk_Ayak_Parmakli_A.fbx",
            MeshesPath + "/BodyParts_Male/05_Kopuk_Ayak_Parmakli_B.fbx");

        // Kesik Et Kutukleri
        SeedSlot(lib.GetSlot(GoreSlotType.NeckStumpMeat), matFleshHeap, 1.0f, true, forceAll,
            MeshesPath + "/FleshHeaps/04_Et_Parcasi_Kucuk_A.fbx",
            MeshesPath + "/FleshHeaps/05_Et_Parcasi_Kucuk_B.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.ArmStumpMeat), matFleshHeap, 1.0f, true, forceAll,
            MeshesPath + "/FleshHeaps/04_Et_Parcasi_Kucuk_A.fbx",
            MeshesPath + "/FleshHeaps/05_Et_Parcasi_Kucuk_B.fbx",
            MeshesPath + "/FleshHeaps/06_Et_Parcasi_Kucuk_C.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.LegStumpMeat), matFleshHeap, 1.0f, true, forceAll,
            MeshesPath + "/FleshHeaps/04_Et_Parcasi_Kucuk_A.fbx",
            MeshesPath + "/FleshHeaps/05_Et_Parcasi_Kucuk_B.fbx",
            MeshesPath + "/FleshHeaps/06_Et_Parcasi_Kucuk_C.fbx");

        // Kirik Kemik Uclari
        SeedSlot(lib.GetSlot(GoreSlotType.ArmBoneTip), matSkeletonFlesh, 1.0f, true, forceAll,
            MeshesPath + "/HumanSkeleton/08_Uzun_Kemik_Kol_A.fbx",
            MeshesPath + "/HumanSkeleton/16_Klasik_Kol_Kemigi_B.fbx",
            MeshesPath + "/HumanSkeleton/06_Ikili_Onkol_Bilek_Kemigi_A.fbx",
            MeshesPath + "/HumanSkeleton/17_Ikili_Kisa_Onkol_Kemigi_B.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.LegBoneTip), matSkeletonFlesh, 1.0f, true, forceAll,
            MeshesPath + "/HumanSkeleton/09_Uzun_Femur_Bacak_A.fbx",
            MeshesPath + "/HumanSkeleton/12_Klasik_Femur_Bacak_B.fbx",
            MeshesPath + "/HumanSkeleton/10_Ikili_Uzun_Kemik_A.fbx",
            MeshesPath + "/HumanSkeleton/13_Ikili_Uzun_Kemik_B.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.NeckBoneTip), matSkeletonFlesh, 0.9f, true, forceAll,
            MeshesPath + "/HumanSkeleton/02_Kirik_Cene_Disli.fbx",
            MeshesPath + "/HumanSkeleton/06_Ikili_Onkol_Bilek_Kemigi_A.fbx");

        // Headshot & Patlama Parcalari
        SeedSlot(lib.GetSlot(GoreSlotType.HeadshotGibs), matMaleBody01, 1.0f, true, forceAll,
            MeshesPath + "/BodyParts_Male/12_Kopuk_Parmak_A.fbx",
            MeshesPath + "/BodyParts_Male/13_Kopuk_Parmak_B.fbx",
            MeshesPath + "/BodyParts_Male/16_Kopuk_Parmak_C.fbx",
            MeshesPath + "/BodyParts_Male/17_Kopuk_Kulak.fbx",
            MeshesPath + "/FleshHeaps/04_Et_Parcasi_Kucuk_A.fbx",
            MeshesPath + "/FleshHeaps/05_Et_Parcasi_Kucuk_B.fbx",
            MeshesPath + "/FleshHeaps/06_Et_Parcasi_Kucuk_C.fbx",
            MeshesPath + "/HumanSkeleton/02_Kirik_Cene_Disli.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.ExplosionSkull), matSkeletonFlesh, 1.0f, true, forceAll,
            MeshesPath + "/HumanSkeleton/01_Kafatasi_Ezilmis.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.ExplosionJaw), matSkeletonFlesh, 1.0f, true, forceAll,
            MeshesPath + "/HumanSkeleton/02_Kirik_Cene_Disli.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.ExplosionRibcage), matSkeletonFlesh, 1.0f, true, forceAll,
            MeshesPath + "/HumanSkeleton/04_Gogus_Kafesi_Omurgali.fbx",
            MeshesPath + "/HumanSkeleton/05_Gogus_Kafesi_Tam.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.ExplosionPelvis), matSkeletonFlesh, 1.0f, true, forceAll,
            MeshesPath + "/HumanSkeleton/03_Legen_Kemigi_Pelvis.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.ExplosionLongBones), matSkeletonFlesh, 1.0f, true, forceAll,
            MeshesPath + "/HumanSkeleton/08_Uzun_Kemik_Kol_A.fbx",
            MeshesPath + "/HumanSkeleton/09_Uzun_Femur_Bacak_A.fbx",
            MeshesPath + "/HumanSkeleton/10_Ikili_Uzun_Kemik_A.fbx",
            MeshesPath + "/HumanSkeleton/12_Klasik_Femur_Bacak_B.fbx",
            MeshesPath + "/HumanSkeleton/13_Ikili_Uzun_Kemik_B.fbx",
            MeshesPath + "/HumanSkeleton/16_Klasik_Kol_Kemigi_B.fbx",
            MeshesPath + "/HumanSkeleton/06_Ikili_Onkol_Bilek_Kemigi_A.fbx",
            MeshesPath + "/HumanSkeleton/07_El_Kemikleri_Tam.fbx",
            MeshesPath + "/HumanSkeleton/11_Ayak_Kemikleri_A.fbx",
            MeshesPath + "/HumanSkeleton/14_Ayak_Parmak_Kemikleri_B.fbx",
            MeshesPath + "/HumanSkeleton/15_El_Parmak_Kemikleri_B.fbx",
            MeshesPath + "/HumanSkeleton/17_Ikili_Kisa_Onkol_Kemigi_B.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.ExplosionMeatChunks), matMaleBody01, 1.0f, true, forceAll,
            MeshesPath + "/BodyParts_Male/02_Kopuk_Ayak_Parmakli_A.fbx",
            MeshesPath + "/BodyParts_Male/03_Kopuk_El_A.fbx",
            MeshesPath + "/BodyParts_Male/05_Kopuk_Ayak_Parmakli_B.fbx",
            MeshesPath + "/BodyParts_Male/08_Kopuk_El_Parmaksiz.fbx",
            MeshesPath + "/BodyParts_Male/09_Kopuk_El_Parmakli_B.fbx",
            MeshesPath + "/BodyParts_Male/11_Kopuk_El_C.fbx",
            MeshesPath + "/BodyParts_Male/12_Kopuk_Parmak_A.fbx",
            MeshesPath + "/BodyParts_Male/13_Kopuk_Parmak_B.fbx",
            MeshesPath + "/BodyParts_Male/14_Elsiz_Kol_A.fbx",
            MeshesPath + "/BodyParts_Male/15_Elsiz_Kol_B.fbx",
            MeshesPath + "/BodyParts_Male/16_Kopuk_Parmak_C.fbx",
            MeshesPath + "/BodyParts_Male/17_Kopuk_Kulak.fbx",
            MeshesPath + "/FleshHeaps/04_Et_Parcasi_Kucuk_A.fbx",
            MeshesPath + "/FleshHeaps/05_Et_Parcasi_Kucuk_B.fbx",
            MeshesPath + "/FleshHeaps/06_Et_Parcasi_Kucuk_C.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.ExplosionFloorHeaps), matFleshHeap, 1.0f, true, forceAll,
            MeshesPath + "/FleshHeaps/01_Et_Yigini_Buyuk_A.fbx",
            MeshesPath + "/FleshHeaps/02_Et_Yigini_Buyuk_B.fbx",
            MeshesPath + "/FleshHeaps/03_Et_Yigini_Buyuk_C.fbx",
            MeshesPath + "/FleshHeaps/07_Et_Yigini_Buyuk_D.fbx",
            MeshesPath + "/FleshHeaps/08_Et_Yigini_Buyuk_E.fbx");

        SeedSlot(lib.GetSlot(GoreSlotType.DamagedHeadReplacement), matSkeletonFlesh, 1.0f, true, forceAll,
            MeshesPath + "/HumanSkeleton/01_Kafatasi_Ezilmis.fbx");
    }

    public static void PopulateCatalogModels(GoreMeshLibrary lib)
    {
        if (lib == null) return;

        string[] cats = { "Özel Kafalar", "Erkek Uzuv", "İskelet", "Et Yığını", "Kadın Uzuv", "Hayvan" };
        string[] folders =
        {
            CustomHeadsPath,
            MeshesPath + "/BodyParts_Male",
            MeshesPath + "/HumanSkeleton",
            MeshesPath + "/FleshHeaps",
            MeshesPath + "/BodyParts_Female",
            MeshesPath + "/AnimalSkullsAndBones"
        };

        List<GoreCatalogEntry> entries = new List<GoreCatalogEntry>(96);
        for (int c = 0; c < folders.Length; c++)
        {
            if (!AssetDatabase.IsValidFolder(folders[c])) continue;

            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { folders[c] });
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { folders[c] });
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
                if (go == null) continue;
                entries.Add(new GoreCatalogEntry
                {
                    category = cats[c],
                    displayName = go.name.Replace("SM_", ""),
                    prefab = go
                });
            }
        }

        lib.catalogModels = entries.ToArray();
    }

    private static void SeedSlot(
        GoreSlotConfig slot,
        Material defaultMat,
        float defaultScale,
        bool defaultEnabled,
        bool forceOverwrite,
        params string[] fbxPaths)
    {
        if (slot == null) return;
        bool isEmpty = slot.prefabs == null || slot.prefabs.Length == 0;
        if (!forceOverwrite && !isEmpty) return;

        slot.prefabs = LoadNonNullPrefabs(fbxPaths);
        slot.overrideMaterial = defaultMat;
        slot.scaleMultiplier = defaultScale;
        if (forceOverwrite)
        {
            slot.rotationOffset = Vector3.zero;
            slot.positionOffset = Vector3.zero;
        }
        slot.enabled = defaultEnabled;
    }

    private static GameObject[] LoadNonNullPrefabs(params string[] paths)
    {
        List<GameObject> list = new List<GameObject>(paths.Length);
        for (int i = 0; i < paths.Length; i++)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
            if (go != null)
            {
                list.Add(go);
            }
        }
        return list.ToArray();
    }
}
