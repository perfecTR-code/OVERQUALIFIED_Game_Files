using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class SetupWeaponMotionBlur
{
    private const string SessionKey = "SetupWeaponMotionBlur_V1";

    private static readonly string[] RendererPaths =
    {
        "Assets/Game/my urp_Renderer.asset",
        "Assets/Game/New Universal Render Pipeline Asset_Renderer.asset"
    };

    static SetupWeaponMotionBlur()
    {
        if (!SessionState.GetBool(SessionKey, false))
        {
            SessionState.SetBool(SessionKey, true);
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    AttachToAllRenderers();
                }
                else
                {
                    SessionState.SetBool(SessionKey, false);
                }
            };
        }
    }

    [MenuItem("Tools/Setup Weapon Motion Blur (URP)")]
    public static void MenuAttachToAllRenderers()
    {
        AttachToAllRenderers();
    }

    public static void AttachToAllRenderers()
    {
        Shader blurShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Game/Shaders/WeaponMotionBlur.shader");
        if (blurShader == null)
        {
            blurShader = Shader.Find("Hidden/Overqualified/WeaponMotionBlur");
        }

        if (blurShader == null)
        {
            Debug.LogWarning("[SetupWeaponMotionBlur] Assets/Game/Shaders/WeaponMotionBlur.shader bulunamadi.");
            return;
        }

        int updatedCount = 0;
        foreach (string path in RendererPaths)
        {
            UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (rendererData == null) continue;

            WeaponMotionBlurRendererFeature existing = null;
            if (rendererData.rendererFeatures != null)
            {
                for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
                {
                    if (rendererData.rendererFeatures[i] is WeaponMotionBlurRendererFeature found)
                    {
                        existing = found;
                        break;
                    }
                }
            }

            if (existing != null)
            {
                if (existing.motionBlurShader == null)
                {
                    existing.motionBlurShader = blurShader;
                    EditorUtility.SetDirty(existing);
                    rendererData.SetDirty();
                    updatedCount++;
                }
                continue;
            }

            WeaponMotionBlurRendererFeature feature = ScriptableObject.CreateInstance<WeaponMotionBlurRendererFeature>();
            feature.name = "WeaponMotionBlurRendererFeature";
            feature.motionBlurShader = blurShader;
            feature.SetActive(true);

            AssetDatabase.AddObjectToAsset(feature, rendererData);
            AssetDatabase.SaveAssets();

            SerializedObject so = new SerializedObject(rendererData);
            SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");
            SerializedProperty mapProp = so.FindProperty("m_RendererFeatureMap");

            int insertIdx = featuresProp.arraySize;
            featuresProp.InsertArrayElementAtIndex(insertIdx);
            featuresProp.GetArrayElementAtIndex(insertIdx).objectReferenceValue = feature;

            if (mapProp != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId))
            {
                int mapIdx = mapProp.arraySize;
                mapProp.InsertArrayElementAtIndex(mapIdx);
                mapProp.GetArrayElementAtIndex(mapIdx).longValue = localId;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(rendererData);
            rendererData.SetDirty();
            updatedCount++;
        }

        if (updatedCount > 0)
        {
            AssetDatabase.SaveAssets();
            Debug.Log($"[SetupWeaponMotionBlur] WeaponMotionBlurRendererFeature {updatedCount} URP Renderer uzerine eklendi.");
        }
    }
}
