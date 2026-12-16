using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// RVFX Blood Effects Pack (1_URP + UIEffect) prefablarini SwatBloodVfxConfig.asset'e baglar
/// ve aktif URP Renderer uzerinde DecalRendererFeature ile DepthTexture'i etkinlestirir.
/// Sahne acmaz/kaydetmez, FPSWeaponSocket degerlerine asla dokunmaz.
/// </summary>
[InitializeOnLoad]
public static class SetupRVFXBloodPack
{
    private const string SessionKey = "SetupRVFXBloodPack_V1";
    private const string ConfigAssetPath = "Assets/Resources/Enemies/SwatBloodVfxConfig.asset";
    private const string WarFxSmokeNoisePath = "Assets/JMO Assets/WarFX/Desktop/Textures/Smoke/WFX_T_SmokeNoise.tga";
    private const string WarFxSmokeLoopPath = "Assets/JMO Assets/WarFX/Desktop/Textures/Smoke/WFX_T_SmokeLoopAlpha.tga";

    private static readonly string[] SplashPaths =
    {
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_01_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_02_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_03_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_04_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_05_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_01_WithGut_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_01_Continuous_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Splash/Blood_Splash_02_Continuous_URP.prefab"
    };

    private static readonly string[] DecalProjectorPaths =
    {
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal_Projector/BloodDecal_01_Static_Projected_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal_Projector/BloodDecal_02_Static_Projected_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal_Projector/BloodDecal_03_Static_Projected_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal_Projector/BloodDecal_04_Static_Projected_URP.prefab"
    };

    private static readonly string[] StaticDecalPaths =
    {
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal/BloodDecal_01_Static_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal/BloodDecal_02_Static_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal/BloodDecal_03_Static_URP.prefab",
        "Assets/RVFX/BloodEffectsPack/1_URP/Blood/Decal/BloodDecal_04_Static_URP.prefab"
    };

    private static readonly string[] BloodScreenPaths =
    {
        "Assets/RVFX/BloodEffectsPack/UIEffect/Prefab/BloodScreen_01.prefab",
        "Assets/RVFX/BloodEffectsPack/UIEffect/Prefab/BloodScreen_02.prefab",
        "Assets/RVFX/BloodEffectsPack/UIEffect/Prefab/BloodScreen_03.prefab",
        "Assets/RVFX/BloodEffectsPack/UIEffect/Prefab/BloodScreen_04.prefab"
    };

    private static readonly string[] RendererAssetPaths =
    {
        "Assets/Game/my urp_Renderer.asset",
        "Assets/Game/New Universal Render Pipeline Asset_Renderer.asset"
    };

    private static readonly string[] PipelineAssetPaths =
    {
        "Assets/Game/my urp.asset"
    };

    static SetupRVFXBloodPack()
    {
        if (SessionState.GetBool(SessionKey, false)) return;
        SessionState.SetBool(SessionKey, true);
        EditorApplication.delayCall += RunSetup;
    }

    [MenuItem("Tools/OVERQUALIFIED/Setup RVFX Blood Pack (URP + Decals)")]
    public static void RunSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        EnsureFolder("Assets/Resources");
        EnsureFolder("Assets/Resources/Enemies");

        SwatBloodVfxConfig cfg = AssetDatabase.LoadAssetAtPath<SwatBloodVfxConfig>(ConfigAssetPath);
        if (cfg == null)
        {
            cfg = ScriptableObject.CreateInstance<SwatBloodVfxConfig>();
            AssetDatabase.CreateAsset(cfg, ConfigAssetPath);
        }

        if (cfg.smokeNoiseTexture == null)
        {
            cfg.smokeNoiseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(WarFxSmokeNoisePath);
        }
        if (cfg.smokeSoftTexture == null)
        {
            cfg.smokeSoftTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(WarFxSmokeLoopPath);
        }

        cfg.rvfxSplashPrefabs = LoadPrefabArray(SplashPaths);
        cfg.rvfxDecalProjectorPrefabs = LoadPrefabArray(DecalProjectorPaths);
        cfg.rvfxStaticDecalPrefabs = LoadPrefabArray(StaticDecalPaths);
        cfg.rvfxGutDirectionalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RVFX/BloodEffectsPack/1_URP/Gut/Effect_Gut_Directional.prefab");
        cfg.rvfxGutSphericalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RVFX/BloodEffectsPack/1_URP/Gut/Effect_Gut_SphericalSpread.prefab");
        cfg.rvfxBloodScreenPrefabs = LoadPrefabArray(BloodScreenPaths);

        EditorUtility.SetDirty(cfg);

        int decalsAdded = 0;
        for (int i = 0; i < RendererAssetPaths.Length; i++)
        {
            if (EnsureDecalFeatureOnRenderer(RendererAssetPaths[i]))
            {
                decalsAdded++;
            }
        }

        for (int i = 0; i < PipelineAssetPaths.Length; i++)
        {
            EnsurePipelineDepthTexture(PipelineAssetPaths[i]);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[SetupRVFXBloodPack] Tamamlandi: Splash={CountNonNull(cfg.rvfxSplashPrefabs)}/8, ProjectorDecal={CountNonNull(cfg.rvfxDecalProjectorPrefabs)}/4, Screen={CountNonNull(cfg.rvfxBloodScreenPrefabs)}/4, RendererDecalEklendi={decalsAdded}");
    }

    private static GameObject[] LoadPrefabArray(string[] paths)
    {
        GameObject[] arr = new GameObject[paths.Length];
        for (int i = 0; i < paths.Length; i++)
        {
            arr[i] = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
        }
        return arr;
    }

    private static int CountNonNull(GameObject[] arr)
    {
        if (arr == null) return 0;
        int c = 0;
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] != null) c++;
        }
        return c;
    }

    private static bool EnsureDecalFeatureOnRenderer(string assetPath)
    {
        UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(assetPath);
        if (rendererData == null) return false;

        for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
        {
            if (rendererData.rendererFeatures[i] is DecalRendererFeature)
            {
                if (!rendererData.rendererFeatures[i].isActive)
                {
                    rendererData.rendererFeatures[i].SetActive(true);
                    EditorUtility.SetDirty(rendererData.rendererFeatures[i]);
                    EditorUtility.SetDirty(rendererData);
                }
                return false;
            }
        }

        DecalRendererFeature decalFeature = ScriptableObject.CreateInstance<DecalRendererFeature>();
        decalFeature.name = "DecalRendererFeature";
        AssetDatabase.AddObjectToAsset(decalFeature, rendererData);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(decalFeature, out _, out long localId);

        SerializedObject so = new SerializedObject(rendererData);
        SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");
        SerializedProperty mapProp = so.FindProperty("m_RendererFeatureMap");
        if (featuresProp != null && mapProp != null)
        {
            featuresProp.arraySize++;
            featuresProp.GetArrayElementAtIndex(featuresProp.arraySize - 1).objectReferenceValue = decalFeature;

            mapProp.arraySize++;
            mapProp.GetArrayElementAtIndex(mapProp.arraySize - 1).longValue = localId;

            so.ApplyModifiedPropertiesWithoutUndo();
            rendererData.SetDirty();
            EditorUtility.SetDirty(rendererData);
            return true;
        }

        return false;
    }

    private static void EnsurePipelineDepthTexture(string assetPath)
    {
        UniversalRenderPipelineAsset urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
        if (urpAsset == null) return;

        if (!urpAsset.supportsCameraDepthTexture)
        {
            urpAsset.supportsCameraDepthTexture = true;
            EditorUtility.SetDirty(urpAsset);
        }
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        int slash = folderPath.LastIndexOf('/');
        if (slash > 0)
        {
            string parent = folderPath.Substring(0, slash);
            string name = folderPath.Substring(slash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
