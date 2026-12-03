using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Mixamo'dan eklenen "SWAT_Agony_Crawl_FaceDown.fbx" (Zombie Crawl - yüzüstü) ve
/// "SWAT_Agony_Crawl_FaceUp.fbx" (Crawl Backwards - sırtüstü) kliplerini SWAT Humanoid Avatar'ına
/// göre içe aktarır ve doğrudan FBX içindeki derlenmiş Humanoid klipleri SWAT_Enemy.controller
/// ile SwatAnimationLibrary.asset içine bağlar.
/// </summary>
[InitializeOnLoad]
public static class SetupAgonyCrawlAnimations
{
    private const string SessionKey = "SwatAgonyCrawlSetup_V3";
    private const string SwatFbxPath = "Assets/Low Poly Character Series 1_SWAT/Models/Characters/Character_SWAT_A.fbx";
    private const string FaceDownFbxPath = "Assets/Game/Animations/SWAT/SWAT_Agony_Crawl_FaceDown.fbx";
    private const string FaceUpFbxPath = "Assets/Game/Animations/SWAT/SWAT_Agony_Crawl_FaceUp.fbx";
    private const string ControllerPath = "Assets/Game/Animations/SWAT_Enemy.controller";
    private const string LibraryAssetPath = "Assets/Resources/Enemies/SwatAnimationLibrary.asset";
    private const string LegacyBrokenFolder = "Assets/Resources/Enemies/AgonyAnims";

    static SetupAgonyCrawlAnimations()
    {
        if (!SessionState.GetBool(SessionKey, false))
        {
            SessionState.SetBool(SessionKey, true);
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    RebuildAgonyCrawlAnimations();
                }
                else
                {
                    SessionState.SetBool(SessionKey, false);
                }
            };
        }
    }

    [MenuItem("Tools/OVERQUALIFIED/Rebuild Agony Crawl Animations")]
    public static void RebuildAgonyCrawlAnimations()
    {
        // Eski bozuk .anim kopyalarını temizle (MuscleClip verisi olmadan boş kaldığı için T-pose veriyordu)
        if (AssetDatabase.IsValidFolder(LegacyBrokenFolder))
        {
            AssetDatabase.DeleteAsset(LegacyBrokenFolder);
        }

        Avatar swatAvatar = LoadAvatarFromFbx(SwatFbxPath);
        if (swatAvatar == null)
        {
            Debug.LogWarning($"[SetupAgonyCrawlAnimations] SWAT Avatar bulunamadı: {SwatFbxPath}");
            return;
        }

        AnimationClip faceDownClip = ConfigureAndLoadClip(FaceDownFbxPath, swatAvatar);
        AnimationClip faceUpClip = ConfigureAndLoadClip(FaceUpFbxPath, swatAvatar);

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller != null && controller.layers != null && controller.layers.Length > 0)
        {
            EnsureFloatParam(controller, "AgonyCrawlAnimSpeed", 1.0f);
            AnimatorStateMachine baseSm = controller.layers[0].stateMachine;
            UpsertCrawlState(baseSm, "AgonyCrawlFaceUp", faceUpClip, new Vector3(540f, 320f, 0f));
            UpsertCrawlState(baseSm, "AgonyCrawlFaceDown", faceDownClip, new Vector3(540f, 390f, 0f));
            EditorUtility.SetDirty(controller);
        }
        else
        {
            Debug.LogWarning($"[SetupAgonyCrawlAnimations] AnimatorController bulunamadı: {ControllerPath}");
        }

        SwatAnimationLibrary library = AssetDatabase.LoadAssetAtPath<SwatAnimationLibrary>(LibraryAssetPath);
        if (library != null)
        {
            library.agonyCrawlFaceUp = faceUpClip;
            library.agonyCrawlFaceDown = faceDownClip;
            EditorUtility.SetDirty(library);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[SetupAgonyCrawlAnimations] Agony Crawl animasyonları SWAT_Enemy.controller içine bağlandı -> FaceDown={(faceDownClip != null)}, FaceUp={(faceUpClip != null)}");
    }

    private static void EnsureFloatParam(AnimatorController controller, string paramName, float defaultVal)
    {
        AnimatorControllerParameter[] pars = controller.parameters;
        for (int i = 0; i < pars.Length; i++)
        {
            if (pars[i].name == paramName) return;
        }
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = paramName,
            type = AnimatorControllerParameterType.Float,
            defaultFloat = defaultVal
        });
    }

    private static void UpsertCrawlState(AnimatorStateMachine sm, string stateName, AnimationClip motion, Vector3 pos)
    {
        if (sm == null || motion == null) return;

        AnimatorState existing = null;
        ChildAnimatorState[] states = sm.states;
        for (int i = 0; i < states.Length; i++)
        {
            if (states[i].state != null && states[i].state.name == stateName)
            {
                existing = states[i].state;
                break;
            }
        }

        if (existing == null)
        {
            existing = sm.AddState(stateName, pos);
        }

        existing.motion = motion;
        existing.speed = 1f;
        existing.speedParameterActive = true;
        existing.speedParameter = "AgonyCrawlAnimSpeed";
        existing.iKOnFeet = false;
        existing.writeDefaultValues = true;
    }

    private static AnimationClip ConfigureAndLoadClip(string fbxPath, Avatar swatAvatar)
    {
        if (!File.Exists(fbxPath))
        {
            Debug.LogWarning($"[SetupAgonyCrawlAnimations] FBX bulunamadı: {fbxPath}");
            return null;
        }

        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
        {
            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceSynchronousImport);
            importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        }

        if (importer == null)
        {
            Debug.LogWarning($"[SetupAgonyCrawlAnimations] ModelImporter alınamadı: {fbxPath}");
            return null;
        }

        bool changed = false;
        if (importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            changed = true;
        }
        if (importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther)
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            changed = true;
        }
        if (importer.sourceAvatar != swatAvatar)
        {
            importer.sourceAvatar = swatAvatar;
            changed = true;
        }
        if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            changed = true;
        }
        if (importer.useFileScale)
        {
            importer.useFileScale = false;
            changed = true;
        }
        if (!importer.importAnimation)
        {
            importer.importAnimation = true;
            changed = true;
        }

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
        {
            clips = importer.defaultClipAnimations;
        }

        string cleanName = Path.GetFileNameWithoutExtension(fbxPath);
        if (clips != null && clips.Length > 0)
        {
            for (int i = 0; i < clips.Length; i++)
            {
                ModelImporterClipAnimation c = clips[i];
                string expectedName = clips.Length == 1 ? cleanName : $"{cleanName}_{i}";
                if (c.name != expectedName || !c.loopTime || !c.loopPose || !c.lockRootRotation ||
                    !c.lockRootHeightY || c.lockRootPositionXZ || !c.keepOriginalOrientation ||
                    !c.keepOriginalPositionY || c.heightFromFeet || !c.keepOriginalPositionXZ)
                {
                    c.name = expectedName;
                    c.loopTime = true;
                    c.loopPose = true;
                    c.lockRootRotation = true;
                    c.lockRootHeightY = true;
                    c.lockRootPositionXZ = false;
                    c.keepOriginalOrientation = true;
                    c.keepOriginalPositionY = true;
                    c.heightFromFeet = false;
                    c.keepOriginalPositionXZ = true;
                    clips[i] = c;
                    changed = true;
                }
            }
            if (changed)
            {
                importer.clipAnimations = clips;
            }
        }

        if (changed)
        {
            importer.SaveAndReimport();
        }

        return LoadClipFromFbx(fbxPath);
    }

    private static Avatar LoadAvatarFromFbx(string path)
    {
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] is Avatar av) return av;
        }
        return null;
    }

    private static AnimationClip LoadClipFromFbx(string path)
    {
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
        for (int i = 0; i < all.Length; i++)
        {
            AnimationClip ac = all[i] as AnimationClip;
            if (ac != null && !ac.name.StartsWith("__preview__", System.StringComparison.Ordinal))
            {
                return ac;
            }
        }
        return null;
    }
}
