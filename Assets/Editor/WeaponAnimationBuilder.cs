using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
public static class RebuildAllWeaponAnimations
{
    private const string SessionKey = "RebuildTriggered_V40";
    public static bool IsManualRebuildRunning { get; private set; }

    static RebuildAllWeaponAnimations()
    {
        if (!SessionState.GetBool(SessionKey, false))
        {
            SessionState.SetBool(SessionKey, true);
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    Run(true);
                    BindNewShotgunClipsOnActiveScene();
                }
                else
                {
                    SessionState.SetBool(SessionKey, false);
                }
            };
        }
    }

    public static void BindNewShotgunClipsOnActiveScene()
    {
        var animSystem = UnityEngine.Object.FindFirstObjectByType<WeaponAnimationSystem>();
        if (animSystem == null) return;

        AnimationClip pistolEquipClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Equip_Fixed.anim");
        if (pistolEquipClip != null) animSystem.pistolEquip = pistolEquipClip;
        AnimationClip pistolUnequipClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Unequip_Fixed.anim");
        if (pistolUnequipClip != null) animSystem.pistolUnequip = pistolUnequipClip;
        AnimationClip pistolReloadClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Reload_Fixed.anim");
        if (pistolReloadClip != null) animSystem.pistolReload = pistolReloadClip;
        animSystem.shotgunWalk     = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Sprint_Fixed.anim") ?? animSystem.shotgunWalk;
        animSystem.shotgunRunPrep  = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Run_Prep_Fixed.anim") ?? animSystem.shotgunRunPrep;
        animSystem.shotgunRun      = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Run_Fixed.anim") ?? animSystem.shotgunRun;
        animSystem.shotgunRunAfter = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Run_After_Fixed.anim") ?? animSystem.shotgunRunAfter;

        animSystem.leftDoubleHandPistolReload        = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Pistol_Reload_Fixed.anim") ?? animSystem.leftDoubleHandPistolReload;
        animSystem.leftDoubleHandRifleReload         = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Rifle_Reload_Fixed.anim") ?? animSystem.leftDoubleHandRifleReload;
        animSystem.leftDoubleHandShotgunPrepBefore   = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Shotgun_Preparation_Before_Fixed.anim") ?? animSystem.leftDoubleHandShotgunPrepBefore;
        animSystem.leftDoubleHandShotgunReloadInsert = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Shotgun_Reload_Insert_Fixed.anim") ?? animSystem.leftDoubleHandShotgunReloadInsert;
        animSystem.leftDoubleHandShotgunPrepAfter    = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Shotgun_Preparation_After_Fixed.anim") ?? animSystem.leftDoubleHandShotgunPrepAfter;

        EditorUtility.SetDirty(animSystem);
        if (animSystem.gameObject.scene.IsValid())
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(animSystem.gameObject.scene);
        }
        Debug.Log("[WeaponAnimationBuilder] Yeni Shotgun animasyonları sahnedeki WeaponAnimationSystem üzerine bağlandı.");
    }

    [MenuItem("Tools/Setup Code-Driven Animation System")]
    public static void SetupCodeDrivenAnimationSystem()
    {
        string scenePath = "Assets/Scenes/SampleScene.unity";
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath);

        Player1 player = UnityEngine.Object.FindFirstObjectByType<Player1>();
        if (player == null)
        {
            Debug.LogError("Player1 not found in SampleScene!");
            return;
        }

        var animSystem = player.GetComponent<WeaponAnimationSystem>();
        if (animSystem == null)
        {
            animSystem = player.gameObject.AddComponent<WeaponAnimationSystem>();
        }

        animSystem.AutoLoadClipsIfNull();
        AnimationClip pistolEquipLoaded = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Equip_Fixed.anim");
        if (pistolEquipLoaded != null) animSystem.pistolEquip = pistolEquipLoaded;
        AnimationClip pistolUnequipLoaded = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Unequip_Fixed.anim");
        if (pistolUnequipLoaded != null) animSystem.pistolUnequip = pistolUnequipLoaded;
        animSystem.shotgunIdle     = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Idle_Fixed.anim") ?? animSystem.shotgunIdle;
        AnimationClip pistolEquipClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Equip_Fixed.anim");
        if (pistolEquipClip != null) animSystem.pistolEquip = pistolEquipClip;
        AnimationClip pistolUnequipClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Unequip_Fixed.anim");
        if (pistolUnequipClip != null) animSystem.pistolUnequip = pistolUnequipClip;
        AnimationClip pistolReloadClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Pistol_Reload_Fixed.anim");
        if (pistolReloadClip != null) animSystem.pistolReload = pistolReloadClip;
        animSystem.shotgunWalk     = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Sprint_Fixed.anim") ?? animSystem.shotgunWalk;
        animSystem.shotgunRunPrep  = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Run_Prep_Fixed.anim") ?? animSystem.shotgunRunPrep;
        animSystem.shotgunRun      = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Run_Fixed.anim") ?? animSystem.shotgunRun;
        animSystem.shotgunRunAfter = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Run_After_Fixed.anim") ?? animSystem.shotgunRunAfter;
        animSystem.rifleIdle     = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Idle_Fixed.anim") ?? animSystem.rifleIdle;
        animSystem.rifleWalk     = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Sprint_Fixed.anim") ?? animSystem.rifleWalk;
        animSystem.rifleRunPrep  = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Run_Prep_Fixed.anim") ?? animSystem.rifleRunPrep;
        animSystem.rifleRun      = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Run_Fixed.anim") ?? animSystem.rifleRun;
        animSystem.rifleRunAfter = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Run_After_Fixed.anim") ?? animSystem.rifleRunAfter;
        animSystem.rifleFire     = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Fire_Fixed.anim") ?? animSystem.rifleFire;
        animSystem.leftDoubleHandPistolReload        = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Pistol_Reload_Fixed.anim") ?? animSystem.leftDoubleHandPistolReload;
        animSystem.leftDoubleHandRifleReload         = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Rifle_Reload_Fixed.anim") ?? animSystem.leftDoubleHandRifleReload;
        animSystem.leftDoubleHandShotgunPrepBefore   = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Shotgun_Preparation_Before_Fixed.anim") ?? animSystem.leftDoubleHandShotgunPrepBefore;
        animSystem.leftDoubleHandShotgunReloadInsert = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Shotgun_Reload_Insert_Fixed.anim") ?? animSystem.leftDoubleHandShotgunReloadInsert;
        animSystem.leftDoubleHandShotgunPrepAfter    = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Left_Double_Hand_Shotgun_Preparation_After_Fixed.anim") ?? animSystem.leftDoubleHandShotgunPrepAfter;
        animSystem.FindTargetAnimator();
        player.Weapon_Anim_System = animSystem;
        UnityEditor.EditorUtility.SetDirty(animSystem);

        // Mecanim controller'ı sıfırla ki çakışma olmasın
        if (animSystem.targetAnimator != null)
        {
            animSystem.targetAnimator.runtimeAnimatorController = null;
            UnityEditor.EditorUtility.SetDirty(animSystem.targetAnimator);
        }

        // Shotgun referansını ShotGun_C yap
        GameObject shotgunC = null;
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name == "ShotGun_C" || t.name == "Shotgun_C")
            {
                shotgunC = t.gameObject;
                break;
            }
        }
        if (shotgunC != null)
        {
            player.Shotgun = shotgunC;
        }

        // Sahnedeki fazlalık ShotGun_F objelerini kapat
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name == "ShotGun_F" || t.name == "Shotgun_F")
            {
                t.gameObject.SetActive(false);
            }
        }

        UnityEditor.EditorUtility.SetDirty(player);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        Debug.Log("[SetupCodeDrivenAnimationSystem] Kod tabanlı animasyon sistemi başarıyla kuruldu ve SampleScene kaydedildi!");
    }

    [MenuItem("Tools/Rebuild All Weapon Animations")]
    public static void MenuItemRun()
    {
        Run(true);
    }

    [MenuItem("Tools/Build Weapon State Machine")]
    public static void MenuItemBuildStateMachine()
    {
        BuildStateMachine();
    }

    private readonly struct AnimationBuildTask
    {
        public readonly string FbxPath;
        public readonly string AnimPath;
        public readonly string StateName;
        public readonly bool Loop;
        public readonly bool Reverse;
        public readonly float SeamlessBridge;

        public AnimationBuildTask(string fbxPath, string animPath, string stateName, bool loop, bool reverse, float seamlessBridge = 0f)
        {
            FbxPath = fbxPath;
            AnimPath = animPath;
            StateName = stateName;
            Loop = loop;
            Reverse = reverse;
            SeamlessBridge = seamlessBridge;
        }
    }

    private static readonly AnimationBuildTask[] AnimationTasks =
    {
        // Pistol
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Pistol_Idle.fbx", "Assets/Game/Animations/Pistol_Idle_Fixed.anim", "Pistol_Idle", true, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Pistol_Fire.fbx", "Assets/Game/Animations/Pistol_Fire_Fixed.anim", "Pistol_Fire", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Pistol_Reload.fbx", "Assets/Game/Animations/Pistol_Reload_Fixed.anim", "Pistol_Reload", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Pistol_Equip.fbx", "Assets/Game/Animations/Pistol_Equip_Fixed.anim", "Pistol_Equip", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Pistol_Unequip.fbx", "Assets/Game/Animations/Pistol_Unequip_Fixed.anim", "Pistol_Unequip", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Pistol_Run.fbx", "Assets/Game/Animations/Pistol_Run_Fixed.anim", "Pistol_Run", true, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Pistol_Sprint.fbx", "Assets/Game/Animations/Pistol_Sprint_Fixed.anim", "Pistol_Sprint", true, false),

        // Shotgun (Base states)
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Shotgun_Idle.fbx", "Assets/Game/Animations/Shotgun_Idle_Fixed.anim", "Shotgun_Idle", true, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Shotgun_Fire.fbx", "Assets/Game/Animations/Shotgun_Fire_Fixed.anim", "Shotgun_Fire", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Shotgun_Equip.fbx", "Assets/Game/Animations/Shotgun_Equip_Fixed.anim", "Shotgun_Equip", false, true),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Shotgun_Sprint.fbx", "Assets/Game/Animations/Shotgun_Sprint_Fixed.anim", "Shotgun_Sprint", true, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Shotgun_Running_Preparation.fbx", "Assets/Game/Animations/Shotgun_Run_Prep_Fixed.anim", "Shotgun_Run_Prep", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Shotgun_Run.fbx", "Assets/Game/Animations/Shotgun_Run_Fixed.anim", "Shotgun_Run", true, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Shotgun_Running_After.fbx", "Assets/Game/Animations/Shotgun_Run_After_Fixed.anim", "Shotgun_Run_After", false, false),

        // Shotgun (Multi-Stage Single-Shell Reload)
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Shotgun_Preparation_Before.fbx", "Assets/Game/Animations/Shotgun_Preparation_Before_Fixed.anim", "Shotgun_Reload_Start", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Shotgun_Reload_Insert.fbx", "Assets/Game/Animations/Shotgun_Reload_Insert_Fixed.anim", "Shotgun_Reload_Insert", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Shotgun_Preparation_After.fbx", "Assets/Game/Animations/Shotgun_Preparation_After_Fixed.anim", "Shotgun_Reload_End", false, false),

        // Rifle
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Rifle_Idle.fbx", "Assets/Game/Animations/Rifle_Idle_Fixed.anim", "Rifle_Idle", true, false, 0.68f),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Rifle_Fire.fbx", "Assets/Game/Animations/Rifle_Fire_Fixed.anim", "Rifle_Fire", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Rifle_Reload.fbx", "Assets/Game/Animations/Rifle_Reload_Fixed.anim", "Rifle_Reload", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Rifle_Equip.fbx", "Assets/Game/Animations/Rifle_Equip_Fixed.anim", "Rifle_Equip", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Rifle_Sprint.fbx", "Assets/Game/Animations/Rifle_Sprint_Fixed.anim", "Rifle_Sprint", true, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Rifle_Running_Preparation.fbx", "Assets/Game/Animations/Rifle_Run_Prep_Fixed.anim", "Rifle_Run_Prep", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Rifle_Run.fbx", "Assets/Game/Animations/Rifle_Run_Fixed.anim", "Rifle_Run", true, false),
        new AnimationBuildTask("Assets/Game/Animations/Double_Hand_Rifle_Running_After.fbx", "Assets/Game/Animations/Rifle_Run_After_Fixed.anim", "Rifle_Run_After", false, false),

        // Left-Hand Mirrored Two-Hand Reloads (Gemini)
        new AnimationBuildTask("Assets/Game/Animations/Left_Double_Hand_Pistol_Reload.fbx", "Assets/Game/Animations/Left_Double_Hand_Pistol_Reload_Fixed.anim", "Left_Double_Hand_Pistol_Reload", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Left_Double_Hand_Rifle_Reload.fbx", "Assets/Game/Animations/Left_Double_Hand_Rifle_Reload_Fixed.anim", "Left_Double_Hand_Rifle_Reload", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Left_Double_Hand_Shotgun_Preparation_Before.fbx", "Assets/Game/Animations/Left_Double_Hand_Shotgun_Preparation_Before_Fixed.anim", "Left_Double_Hand_Shotgun_Reload_Start", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Left_Double_Hand_Shotgun_Reload_Insert.fbx", "Assets/Game/Animations/Left_Double_Hand_Shotgun_Reload_Insert_Fixed.anim", "Left_Double_Hand_Shotgun_Reload_Insert", false, false),
        new AnimationBuildTask("Assets/Game/Animations/Left_Double_Hand_Shotgun_Preparation_After.fbx", "Assets/Game/Animations/Left_Double_Hand_Shotgun_Preparation_After_Fixed.anim", "Left_Double_Hand_Shotgun_Reload_End", false, false),
    };

    private static string NormalizeAssetPath(string path)
    {
        return string.IsNullOrEmpty(path) ? string.Empty : path.Replace('\\', '/');
    }

    public static bool IsTrackedFbx(string assetPath)
    {
        string normalized = NormalizeAssetPath(assetPath);
        foreach (var t in AnimationTasks)
        {
            if (string.Equals(NormalizeAssetPath(t.FbxPath), normalized, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static List<string> GetStaleFbxPaths()
    {
        var stale = new List<string>();
        foreach (var t in AnimationTasks)
        {
            if (string.IsNullOrEmpty(t.FbxPath) || string.IsNullOrEmpty(t.AnimPath)) continue;
            if (!File.Exists(t.FbxPath)) continue;
            if (!File.Exists(t.AnimPath)
                || File.GetLastWriteTimeUtc(t.FbxPath) > File.GetLastWriteTimeUtc(t.AnimPath).AddSeconds(1))
            {
                stale.Add(NormalizeAssetPath(t.FbxPath));
            }
        }
        return stale;
    }

    public static bool TryRebuildSingleFbx(string fbxPath, bool forceReimport, out string summary)
    {
        string normalized = NormalizeAssetPath(fbxPath);
        foreach (var t in AnimationTasks)
        {
            if (string.Equals(NormalizeAssetPath(t.FbxPath), normalized, StringComparison.OrdinalIgnoreCase))
            {
                return TryBuildTask(t, forceReimport, out summary);
            }
        }
        summary = $"[SKIP] Untracked FBX: {fbxPath}";
        return false;
    }

    private static bool TryBuildTask(AnimationBuildTask t, bool forceReimport, out string summary)
    {
        if (t.FbxPath.EndsWith("Double_Hand_Pistol_Fire.fbx", StringComparison.OrdinalIgnoreCase)
            || t.FbxPath.EndsWith("Double_Hand_Pistol_Reload.fbx", StringComparison.OrdinalIgnoreCase)
            || t.FbxPath.EndsWith("Left_Double_Hand_Pistol_Reload.fbx", StringComparison.OrdinalIgnoreCase)
            || t.FbxPath.EndsWith("Double_Hand_Pistol_Run.fbx", StringComparison.OrdinalIgnoreCase)
            || t.FbxPath.EndsWith("Double_Hand_Pistol_Sprint.fbx", StringComparison.OrdinalIgnoreCase)
            || t.FbxPath.EndsWith("Double_Hand_Pistol_Idle.fbx", StringComparison.OrdinalIgnoreCase)
            || t.FbxPath.EndsWith("Double_Hand_Pistol_Equip.fbx", StringComparison.OrdinalIgnoreCase)
            || t.FbxPath.EndsWith("Double_Hand_Pistol_Unequip.fbx", StringComparison.OrdinalIgnoreCase))
        {
            ModelImporter mi = AssetImporter.GetAtPath(t.FbxPath) as ModelImporter;
            if (mi != null && mi.animationCompression != ModelImporterAnimationCompression.Off)
            {
                mi.animationCompression = ModelImporterAnimationCompression.Off;
                mi.SaveAndReimport();
                forceReimport = false;
            }
        }

        if (forceReimport)
        {
            AssetDatabase.ImportAsset(t.FbxPath, ImportAssetOptions.ForceSynchronousImport);
        }

        var assets = AssetDatabase.LoadAllAssetsAtPath(t.FbxPath);
        AnimationClip srcClip = SelectBestArmatureClip(assets);

        if (srcClip == null)
        {
            summary = $"[WARN] Could not find AnimationClip in {t.FbxPath} (assets count: {assets.Length})";
            return false;
        }

        AnimationClip fixedClip = new AnimationClip();
        fixedClip.name = Path.GetFileNameWithoutExtension(t.AnimPath);
        fixedClip.frameRate = srcClip.frameRate;
        fixedClip.legacy = false;

        var bindings = AnimationUtility.GetCurveBindings(srcClip);
        int count = 0;
        float clipLen = srcClip.length;

        foreach (var cb in bindings)
        {
            if (cb.propertyName.Contains("Scale"))
                continue;

            if (!TryRemapTwoHandedPath(cb.path, out string newPath))
                continue;

            // Position curves: ignore root motion on pose_controller and translation drift on camera bone,
            // while preserving shoulder, body and weapon subpart positions
            if (cb.propertyName.Contains("Position"))
            {
                if (cb.path == "pose_controller" || cb.path.EndsWith("pose_controller")
                    || newPath == "Armature/camera")
                    continue;
            }

            var curve = AnimationUtility.GetEditorCurve(srcClip, cb);
            if (curve != null && curve.keys.Length > 0)
            {
                if (t.Reverse && clipLen > 0.001f)
                {
                    var keys = curve.keys;
                    var newKeys = new Keyframe[keys.Length];
                    for (int k = 0; k < keys.Length; k++)
                    {
                        var orig = keys[k];
                        newKeys[k] = new Keyframe(
                            clipLen - orig.time,
                            orig.value,
                            -orig.outTangent,
                            -orig.inTangent
                        );
                    }
                    Array.Sort(newKeys, (k1, k2) => k1.time.CompareTo(k2.time));
                    curve = new AnimationCurve(newKeys);
                }

                EditorCurveBinding newBinding = cb;
                newBinding.path = newPath;
                AnimationUtility.SetEditorCurve(fixedClip, newBinding, curve);
                count++;
            }
        }

        if (t.Loop && t.SeamlessBridge > 0.001f)
        {
            MakeSeamlessLoop(fixedClip, t.SeamlessBridge);
        }

        if (t.Loop)
        {
            var settings = AnimationUtility.GetAnimationClipSettings(fixedClip);
            settings.loopTime = true;
            settings.startTime = 0f;
            settings.stopTime = fixedClip.length;
            AnimationUtility.SetAnimationClipSettings(fixedClip, settings);
        }

        AnimationClip existingClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(t.AnimPath);
        if (existingClip != null)
        {
            EditorUtility.CopySerialized(fixedClip, existingClip);
            EditorUtility.SetDirty(existingClip);
        }
        else
        {
            AssetDatabase.CreateAsset(fixedClip, t.AnimPath);
        }

        SyncAnimCameraCurvesJsonIfPresent(fixedClip);

        string bridgeInfo = (t.Loop && t.SeamlessBridge > 0.001f) ? $", seamlessBridge: {t.SeamlessBridge:F2}s" : "";
        summary = $"Created {t.AnimPath} with {count} curves (len: {fixedClip.length:F2}s, loop: {t.Loop}, rev: {t.Reverse}{bridgeInfo})";
        return true;
    }

    private static float SignedAngleDeg(float deg)
    {
        float d = Mathf.Repeat(deg, 360f);
        return d > 180f ? d - 360f : d;
    }

    private static void SyncAnimCameraCurvesJsonIfPresent(AnimationClip clip)
    {
        if (clip == null || clip.length <= 0.0001f) return;

        AnimationCurve rx = AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("Armature/camera", typeof(Transform), "m_LocalRotation.x"));
        AnimationCurve ry = AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("Armature/camera", typeof(Transform), "m_LocalRotation.y"));
        AnimationCurve rz = AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("Armature/camera", typeof(Transform), "m_LocalRotation.z"));
        AnimationCurve rw = AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("Armature/camera", typeof(Transform), "m_LocalRotation.w"));
        if (rx == null || ry == null || rz == null || rw == null) return;

        float fps = clip.frameRate > 1f ? clip.frameRate : 120f;
        int sampleCount = Mathf.Clamp(Mathf.RoundToInt(clip.length * fps) + 1, 2, 1200);
        float dur = clip.length;

        Quaternion q0 = new Quaternion(rx.Evaluate(0f), ry.Evaluate(0f), rz.Evaluate(0f), rw.Evaluate(0f)).normalized;
        Quaternion q0Inv = Quaternion.Inverse(q0);
        Quaternion restInMainCam = Quaternion.Euler(-90f, 0f, 0f) * q0;
        Quaternion restInv = Quaternion.Inverse(restInMainCam);

        float[] times = new float[sampleCount];
        float[] pitch = new float[sampleCount];
        float[] yaw = new float[sampleCount];
        float[] roll = new float[sampleCount];
        float maxAngle = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (sampleCount > 1) ? (dur * i / (sampleCount - 1)) : 0f;
            Quaternion qt = new Quaternion(rx.Evaluate(t), ry.Evaluate(t), rz.Evaluate(t), rw.Evaluate(t)).normalized;
            Quaternion dMain = restInMainCam * (q0Inv * qt) * restInv;
            float ang = Quaternion.Angle(Quaternion.identity, dMain);
            if (ang > maxAngle) maxAngle = ang;

            Vector3 e = dMain.eulerAngles;
            times[i] = t;
            pitch[i] = SignedAngleDeg(e.x);
            yaw[i] = SignedAngleDeg(e.y);
            roll[i] = SignedAngleDeg(e.z);
        }

        if (maxAngle <= 0.05f) return;

        const string jsonPath = "Assets/Resources/AnimCameraCurves.json";
        AnimCameraDatabaseData db = null;
        if (File.Exists(jsonPath))
        {
            try
            {
                db = JsonUtility.FromJson<AnimCameraDatabaseData>(File.ReadAllText(jsonPath, Encoding.UTF8));
            }
            catch
            {
                db = null;
            }
        }
        if (db == null) db = new AnimCameraDatabaseData();
        if (db.clips == null) db.clips = new List<AnimCameraClipData>();

        AnimCameraClipData existing = db.clips.Find(c => c != null && string.Equals(c.clipName, clip.name, StringComparison.OrdinalIgnoreCase));
        float[] preservedPosX = null;
        float[] preservedPosY = null;
        float[] preservedPosZ = null;
        if (existing != null && existing.times != null && existing.times.Length > 1 && existing.posZ != null && existing.posZ.Length == existing.times.Length)
        {
            preservedPosX = ResampleCurveArray(existing.times, existing.posX, times);
            preservedPosY = ResampleCurveArray(existing.times, existing.posY, times);
            preservedPosZ = ResampleCurveArray(existing.times, existing.posZ, times);
        }

        db.clips.RemoveAll(c => c == null || string.Equals(c.clipName, clip.name, StringComparison.OrdinalIgnoreCase));
        db.clips.Add(new AnimCameraClipData
        {
            clipName = clip.name,
            duration = dur,
            times = times,
            pitchDeg = pitch,
            yawDeg = yaw,
            rollDeg = roll,
            posX = preservedPosX,
            posY = preservedPosY,
            posZ = preservedPosZ
        });

        string dir = Path.GetDirectoryName(jsonPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(jsonPath, JsonUtility.ToJson(db, true), Encoding.UTF8);
        AnimatedCameraCurveDatabase.Reload();
    }

    private static float[] ResampleCurveArray(float[] srcTimes, float[] srcValues, float[] dstTimes)
    {
        if (srcTimes == null || srcValues == null || dstTimes == null || srcTimes.Length == 0 || srcValues.Length != srcTimes.Length)
            return null;

        Keyframe[] keys = new Keyframe[srcTimes.Length];
        for (int i = 0; i < srcTimes.Length; i++)
        {
            keys[i] = new Keyframe(srcTimes[i], srcValues[i]);
        }
        AnimationCurve curve = new AnimationCurve(keys);
        for (int i = 0; i < keys.Length; i++)
        {
            curve.SmoothTangents(i, 0f);
        }

        float[] res = new float[dstTimes.Length];
        for (int i = 0; i < dstTimes.Length; i++)
        {
            res[i] = curve.Evaluate(dstTimes[i]);
        }
        return res;
    }

    private static bool TryRemapTwoHandedPath(string rawPath, out string remappedPath)
    {
        remappedPath = null;
        if (string.IsNullOrEmpty(rawPath) || rawPath == "Armature")
            return false;

        bool isAnimCameraBone = rawPath == "camera" || rawPath == "Armature/camera";
        if (!isAnimCameraBone && (rawPath.Contains("camera") || rawPath.Contains("IK")))
            return false;

        string sub = rawPath.StartsWith("Armature/", StringComparison.Ordinal)
            ? rawPath.Substring("Armature/".Length)
            : rawPath;

        int slash = sub.IndexOf('/');
        string rootSeg = slash >= 0 ? sub.Substring(0, slash) : sub;

        bool isWeaponRoot = rootSeg == "Pistol_L"
            || rootSeg == "ShotGun_C"
            || rootSeg == "AK74"
            || rootSeg == "Bullet_ShotGun_A";

        if (isWeaponRoot)
        {
            // İki elli animasyonlarda silah kökünü es geç (FPSWeaponSocket'i ezmesin),
            // yalnızca mekanik alt parçaları (sürgü, gez, tetik, pompa, sürgü kolu) gerçek el kemiği altına bağla.
            if (slash < 0)
                return false;

            bool isAnimatedSubpart = sub == "Pistol_L/Pistol_L_BarrelGuard"
                || sub == "Pistol_L/Pistol_L_Sight"
                || sub == "Pistol_L/Pistol_L_Trigger"
                || sub == "ShotGun_C/ShotGun_C_BarrelGuard"
                || sub == "ShotGun_C/ShotGun_C_Bolt"
                || sub == "ShotGun_C/ShotGun_C_Trigger"
                || sub == "AK74/Bolt"
                || sub == "AK74/Trigger";

            if (!isAnimatedSubpart)
                return false;

            remappedPath = "Armature/pose_controller/body/shoulder_L.R/upperarm_L.R/lowerarm_L.R/hand_L.R/" + sub;
            return true;
        }

        remappedPath = rawPath.StartsWith("Armature/", StringComparison.Ordinal) ? rawPath : "Armature/" + rawPath;
        return true;
    }

    public static void Run(bool refreshAssets = false)
    {
        try
        {
            IsManualRebuildRunning = true;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== RebuildAllWeaponAnimations Started ===");

            if (refreshAssets)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            foreach (var t in AnimationTasks)
            {
                TryBuildTask(t, forceReimport: true, out string summary);
                sb.AppendLine(summary);
            }

            AssetDatabase.SaveAssets();

            // Rebuild and wire state machine in Player_Animator.controller
            BuildStateMachine();
            sb.AppendLine("BuildStateMachine() completed.");

            File.WriteAllText("rebuild_all_result.txt", sb.ToString());
            Debug.Log(sb.ToString());
        }
        finally
        {
            IsManualRebuildRunning = false;
        }
    }

    private static AnimationClip SelectBestArmatureClip(UnityEngine.Object[] assets)
    {
        AnimationClip best = null;
        int bestScore = -1;

        foreach (var a in assets)
        {
            if (a is AnimationClip ac && !ac.name.StartsWith("__preview__") && ac.length > 0.001f)
            {
                int score = 0;
                foreach (var b in AnimationUtility.GetCurveBindings(ac))
                {
                    if (b.propertyName.Contains("Scale")) continue;
                    score++;
                    if (b.path.Contains("pose_controller") || b.path.Contains("hand_L")) score += 3;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = ac;
                }
            }
        }

        return best;
    }

    private static Quaternion NormalizeQuat(float x, float y, float z, float w)
    {
        float magSq = x * x + y * y + z * z + w * w;
        if (magSq < 1e-12f)
            return Quaternion.identity;

        float invMag = 1f / Mathf.Sqrt(magSq);
        return new Quaternion(x * invMag, y * invMag, z * invMag, w * invMag);
    }

    private static int PrepareBridgeAnchorKey(List<Keyframe> keys, float origLen, float fallbackEndVal)
    {
        int lastIdx = keys.Count - 1;
        if (lastIdx >= 0 && Mathf.Abs(keys[lastIdx].time - origLen) < 0.0015f)
        {
            Keyframe anchor = keys[lastIdx];
            anchor.time = origLen;
            anchor.outTangent = 0f;
            anchor.weightedMode = WeightedMode.None;
            keys[lastIdx] = anchor;
            return lastIdx;
        }

        keys.Add(new Keyframe(origLen, fallbackEndVal, 0f, 0f)
        {
            weightedMode = WeightedMode.None
        });
        return keys.Count - 1;
    }

    private static void MakeSeamlessLoop(AnimationClip clip, float bridgeDuration)
    {
        float origLen = clip.length;
        if (origLen <= 0.001f || bridgeDuration <= 0.001f)
            return;

        float newLen = origLen + bridgeDuration;
        var bindings = AnimationUtility.GetCurveBindings(clip);

        var rotGroups = new Dictionary<(string path, Type type), EditorCurveBinding[]>();
        var rotPresence = new Dictionary<(string path, Type type), bool[]>();

        foreach (var b in bindings)
        {
            int slot = -1;
            if (b.propertyName == "m_LocalRotation.x") slot = 0;
            else if (b.propertyName == "m_LocalRotation.y") slot = 1;
            else if (b.propertyName == "m_LocalRotation.z") slot = 2;
            else if (b.propertyName == "m_LocalRotation.w") slot = 3;

            if (slot < 0) continue;

            var key = (b.path, b.type);
            if (!rotGroups.TryGetValue(key, out var arr))
            {
                arr = new EditorCurveBinding[4];
                rotGroups[key] = arr;
                rotPresence[key] = new bool[4];
            }
            arr[slot] = b;
            rotPresence[key][slot] = true;
        }

        var handledBindings = new HashSet<EditorCurveBinding>();

        foreach (var kvp in rotGroups)
        {
            var presence = rotPresence[kvp.Key];
            if (!presence[0] || !presence[1] || !presence[2] || !presence[3])
                continue;

            var groupBindings = kvp.Value;
            var curves = new AnimationCurve[4];
            bool valid = true;
            for (int c = 0; c < 4; c++)
            {
                handledBindings.Add(groupBindings[c]);
                curves[c] = AnimationUtility.GetEditorCurve(clip, groupBindings[c]);
                if (curves[c] == null || curves[c].length == 0)
                {
                    valid = false;
                }
            }
            if (!valid) continue;

            float[] startVals =
            {
                curves[0].Evaluate(0f),
                curves[1].Evaluate(0f),
                curves[2].Evaluate(0f),
                curves[3].Evaluate(0f)
            };
            float[] endVals =
            {
                curves[0].Evaluate(origLen),
                curves[1].Evaluate(origLen),
                curves[2].Evaluate(origLen),
                curves[3].Evaluate(origLen)
            };

            Quaternion qStart = NormalizeQuat(startVals[0], startVals[1], startVals[2], startVals[3]);
            Quaternion qEnd = NormalizeQuat(endVals[0], endVals[1], endVals[2], endVals[3]);

            float sign = (Quaternion.Dot(qEnd, qStart) < 0f) ? -1f : 1f;
            Quaternion qTarget = new Quaternion(qStart.x * sign, qStart.y * sign, qStart.z * sign, qStart.w * sign);
            bool hasDiff = (1f - Mathf.Abs(Quaternion.Dot(qEnd, qStart))) > 1e-6f;

            for (int c = 0; c < 4; c++)
            {
                var keys = new List<Keyframe>(curves[c].keys);
                int anchorIdx = PrepareBridgeAnchorKey(keys, origLen, endVals[c]);

                if (!hasDiff)
                {
                    keys.Add(new Keyframe(newLen, startVals[c] * sign, 0f, 0f)
                    {
                        weightedMode = WeightedMode.None
                    });
                }
                else
                {
                    const int steps = 16;
                    for (int i = 1; i <= steps; i++)
                    {
                        float u = (float)i / steps;
                        float s = u * u * (3f - 2f * u);
                        float t = (i == steps) ? newLen : (origLen + u * bridgeDuration);
                        float val;
                        if (i == steps)
                        {
                            val = startVals[c] * sign;
                        }
                        else
                        {
                            Quaternion q = Quaternion.Slerp(qEnd, qTarget, s);
                            val = (c == 0) ? q.x : (c == 1) ? q.y : (c == 2) ? q.z : q.w;
                        }

                        keys.Add(new Keyframe(t, val, 0f, 0f)
                        {
                            weightedMode = WeightedMode.None
                        });
                    }
                }

                var newCurve = new AnimationCurve(keys.ToArray());
                AnimationUtility.SetKeyBroken(newCurve, anchorIdx, true);
                AnimationUtility.SetKeyRightTangentMode(newCurve, anchorIdx, AnimationUtility.TangentMode.Free);

                if (hasDiff)
                {
                    for (int idx = anchorIdx + 1; idx < newCurve.length - 1; idx++)
                    {
                        newCurve.SmoothTangents(idx, 0f);
                    }
                }

                int finalIdx = newCurve.length - 1;
                AnimationUtility.SetKeyLeftTangentMode(newCurve, finalIdx, AnimationUtility.TangentMode.Free);
                AnimationUtility.SetKeyRightTangentMode(newCurve, finalIdx, AnimationUtility.TangentMode.Free);
                AnimationUtility.SetEditorCurve(clip, groupBindings[c], newCurve);
            }
        }

        foreach (var cb in bindings)
        {
            if (handledBindings.Contains(cb))
                continue;

            var curve = AnimationUtility.GetEditorCurve(clip, cb);
            if (curve == null || curve.length == 0)
                continue;

            float vStart = curve.Evaluate(0f);
            float vEnd = curve.Evaluate(origLen);

            var keys = new List<Keyframe>(curve.keys);
            int anchorIdx = PrepareBridgeAnchorKey(keys, origLen, vEnd);
            keys.Add(new Keyframe(newLen, vStart, 0f, 0f)
            {
                weightedMode = WeightedMode.None
            });

            var newCurve = new AnimationCurve(keys.ToArray());
            AnimationUtility.SetKeyBroken(newCurve, anchorIdx, true);
            AnimationUtility.SetKeyRightTangentMode(newCurve, anchorIdx, AnimationUtility.TangentMode.Free);

            int finalIdx = newCurve.length - 1;
            AnimationUtility.SetKeyLeftTangentMode(newCurve, finalIdx, AnimationUtility.TangentMode.Free);
            AnimationUtility.SetKeyRightTangentMode(newCurve, finalIdx, AnimationUtility.TangentMode.Free);
            AnimationUtility.SetEditorCurve(clip, cb, newCurve);
        }

        clip.EnsureQuaternionContinuity();
    }

    private class WeaponStates
    {
        public string Name;
        public int WeaponType;
        public AnimatorState Idle;
        public AnimatorState Walk;
        public AnimatorState Run;
        public AnimatorState Fire;
        public AnimatorState Reload;
        public AnimatorState Equip;
        // Shotgun specific
        public AnimatorState ReloadStart;
        public AnimatorState ReloadInsert;
        public AnimatorState ReloadEnd;
    }

    public static void BuildStateMachine()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("=== Weapon State Machine Build Started ===");

        string controllerPath = "Assets/Game/Animations/Player_Animator.controller";
        string metaPath = controllerPath + ".meta";
        string originalMeta = File.Exists(metaPath) ? File.ReadAllText(metaPath) : null;

        // Recreate pristine controller to purge all 13,000 lines of orphaned sub-asset transitions
        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        if (controller == null)
        {
            Debug.LogError($"[RebuildAllWeaponAnimations] Could not create controller at {controllerPath}");
            return;
        }

        // 1. Ensure Animator Parameters
        EnsureParameter(controller, "Speed", AnimatorControllerParameterType.Float);
        EnsureParameter(controller, "WeaponType", AnimatorControllerParameterType.Int);
        EnsureParameter(controller, "Fire", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "Reload", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "Equip", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "Fire_Left", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "Reload_Insert", AnimatorControllerParameterType.Trigger);
        EnsureParameter(controller, "Reload_End", AnimatorControllerParameterType.Trigger);

        if (controller.layers.Length == 0)
        {
            controller.AddLayer("Base Layer");
        }

        var rootSM = controller.layers[0].stateMachine;

        // Clean out ALL old states and transitions completely to avoid duplicates
        var existingStates = rootSM.states;
        for (int i = existingStates.Length - 1; i >= 0; i--)
        {
            rootSM.RemoveState(existingStates[i].state);
        }

        var existingAnyTrans = rootSM.anyStateTransitions;
        for (int i = existingAnyTrans.Length - 1; i >= 0; i--)
        {
            rootSM.RemoveAnyStateTransition(existingAnyTrans[i]);
        }

        var existingEntryTrans = rootSM.entryTransitions;
        for (int i = existingEntryTrans.Length - 1; i >= 0; i--)
        {
            rootSM.RemoveEntryTransition(existingEntryTrans[i]);
        }

        var weaponConfigs = new (string name, int weaponType, Vector3 basePos)[]
        {
            ("Pistol", 1, new Vector3(300, 100, 0)),
            ("Shotgun", 2, new Vector3(300, 520, 0)),
            ("Rifle", 3, new Vector3(300, 960, 0))
        };

        var weaponMap = new Dictionary<string, WeaponStates>();

        foreach (var cfg in weaponConfigs)
        {
            var ws = new WeaponStates
            {
                Name = cfg.name,
                WeaponType = cfg.weaponType,
                Equip = rootSM.AddState($"{cfg.name}_Equip", cfg.basePos + new Vector3(-240, 0, 0)),
                Idle = rootSM.AddState($"{cfg.name}_Idle", cfg.basePos + new Vector3(0, 0, 0)),
                Walk = rootSM.AddState($"{cfg.name}_Walk", cfg.basePos + new Vector3(240, -80, 0)),
                Run = rootSM.AddState($"{cfg.name}_Run", cfg.basePos + new Vector3(240, 80, 0)),
                Fire = rootSM.AddState($"{cfg.name}_Fire", cfg.basePos + new Vector3(500, -80, 0))
            };

            string idlePath = $"Assets/Game/Animations/{cfg.name}_Idle_Fixed.anim";
            string runPath = $"Assets/Game/Animations/{cfg.name}_Run_Fixed.anim";
            string firePath = $"Assets/Game/Animations/{cfg.name}_Fire_Fixed.anim";
            string equipPath = $"Assets/Game/Animations/{cfg.name}_Equip_Fixed.anim";

            ws.Idle.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(idlePath);
            ws.Idle.speed = 1.0f;

            if (cfg.name == "Rifle")
            {
                var rifleWalkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Rifle_Sprint_Fixed.anim");
                ws.Walk.motion = rifleWalkClip != null ? rifleWalkClip : AssetDatabase.LoadAssetAtPath<AnimationClip>(runPath);
                ws.Walk.speed = rifleWalkClip != null ? 1.0f : 0.7f;
            }
            else
            {
                ws.Walk.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(runPath);
                ws.Walk.speed = 0.7f; // Walk tempo
            }

            ws.Run.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(runPath);
            ws.Run.speed = 1.15f; // Run tempo

            ws.Fire.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(firePath);
            ws.Fire.speed = (cfg.name == "Pistol") ? 0.55f : 1.0f;

            ws.Equip.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(equipPath);
            ws.Equip.speed = 1.0f;

            if (cfg.name == "Shotgun")
            {
                // Multi-stage Reload states for Shotgun
                ws.ReloadStart = rootSM.AddState("Shotgun_Reload_Start", cfg.basePos + new Vector3(500, 40, 0));
                ws.ReloadInsert = rootSM.AddState("Shotgun_Reload_Insert", cfg.basePos + new Vector3(740, 40, 0));
                ws.ReloadEnd = rootSM.AddState("Shotgun_Reload_End", cfg.basePos + new Vector3(980, 40, 0));

                ws.ReloadStart.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Preparation_Before_Fixed.anim");
                ws.ReloadStart.speed = 0.5f;

                ws.ReloadInsert.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Reload_Insert_Fixed.anim");
                ws.ReloadInsert.speed = 0.45f;

                ws.ReloadEnd.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/Shotgun_Preparation_After_Fixed.anim");
                ws.ReloadEnd.speed = 0.55f;

                sb.AppendLine("Created Shotgun states (Idle, Walk, Run, Fire, Equip, Reload_Start, Reload_Insert, Reload_End)");
            }
            else
            {
                // Box Magazine Reload for Pistol & Rifle
                string reloadPath = $"Assets/Game/Animations/{cfg.name}_Reload_Fixed.anim";
                ws.Reload = rootSM.AddState($"{cfg.name}_Reload", cfg.basePos + new Vector3(500, 80, 0));
                ws.Reload.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(reloadPath);
                ws.Reload.speed = (cfg.name == "Pistol") ? 0.50f : 0.55f;

                sb.AppendLine($"Created {cfg.name} states (Idle, Walk, Run, Fire, Reload, Equip)");
            }

            weaponMap[cfg.name] = ws;
        }

        // Default state: Pistol_Idle
        if (weaponMap.TryGetValue("Pistol", out var pistolGroup))
        {
            rootSM.defaultState = pistolGroup.Idle;
        }

        // 3. Setup Transitions
        foreach (var kvp in weaponMap)
        {
            var ws = kvp.Value;

            // --- A. MOVEMENT TRANSITIONS (Idle <-> Walk <-> Run) ---
            // Snappy 0.08s transitions with DestinationThenSource so WASD immediately interrupts Idle
            AddTransition(ws.Idle, ws.Walk, 0.08f, false,
                (AnimatorConditionMode.Greater, 0.1f, "Speed"),
                (AnimatorConditionMode.Less, 0.75f, "Speed"));

            AddTransition(ws.Walk, ws.Idle, 0.08f, false,
                (AnimatorConditionMode.Less, 0.1f, "Speed"));

            AddTransition(ws.Idle, ws.Run, 0.08f, false,
                (AnimatorConditionMode.Greater, 0.75f, "Speed"));

            AddTransition(ws.Run, ws.Idle, 0.08f, false,
                (AnimatorConditionMode.Less, 0.1f, "Speed"));

            AddTransition(ws.Walk, ws.Run, 0.08f, false,
                (AnimatorConditionMode.Greater, 0.75f, "Speed"));

            AddTransition(ws.Run, ws.Walk, 0.08f, false,
                (AnimatorConditionMode.Less, 0.75f, "Speed"),
                (AnimatorConditionMode.Greater, 0.1f, "Speed"));

            // --- B. FIRE TRANSITIONS ---
            AddTransition(ws.Idle, ws.Fire, 0.04f, false,
                (AnimatorConditionMode.If, 0, "Fire"));

            AddTransition(ws.Walk, ws.Fire, 0.04f, false,
                (AnimatorConditionMode.If, 0, "Fire"));

            AddTransition(ws.Run, ws.Fire, 0.04f, false,
                (AnimatorConditionMode.If, 0, "Fire"));

            // Rapid shooting support (self loop)
            var selfFire = AddTransition(ws.Fire, ws.Fire, 0.02f, false,
                (AnimatorConditionMode.If, 0, "Fire"));
            selfFire.canTransitionToSelf = true;

            // Fire Exit Transitions back to movement
            float fireExit = (ws.Name == "Shotgun") ? 0.35f : 0.25f;
            AddExitTransition(ws.Fire, ws.Idle, fireExit, 0.08f,
                (AnimatorConditionMode.Less, 0.1f, "Speed"));

            AddExitTransition(ws.Fire, ws.Walk, fireExit, 0.08f,
                (AnimatorConditionMode.Greater, 0.1f, "Speed"),
                (AnimatorConditionMode.Less, 0.75f, "Speed"));

            AddExitTransition(ws.Fire, ws.Run, fireExit, 0.08f,
                (AnimatorConditionMode.Greater, 0.75f, "Speed"));

            // --- C. RELOAD TRANSITIONS ---
            if (ws.Name == "Shotgun")
            {
                // 1. Enter Reload Start (Preparation Before)
                AddTransition(ws.Idle, ws.ReloadStart, 0.04f, false, (AnimatorConditionMode.If, 0, "Reload"));
                AddTransition(ws.Walk, ws.ReloadStart, 0.04f, false, (AnimatorConditionMode.If, 0, "Reload"));
                AddTransition(ws.Run, ws.ReloadStart, 0.04f, false, (AnimatorConditionMode.If, 0, "Reload"));

                // 2. Reload Start -> Reload Insert (automatically on finish)
                AddExitTransition(ws.ReloadStart, ws.ReloadInsert, 0.90f, 0.05f);

                // 3. Reload Insert -> Reload Insert (loop on each shell insertion)
                var insertLoop = AddTransition(ws.ReloadInsert, ws.ReloadInsert, 0.02f, false,
                    (AnimatorConditionMode.If, 0, "Reload_Insert"));
                insertLoop.canTransitionToSelf = true;

                // 4. Reload Insert -> Reload End (Preparation After / Pump)
                // When Reload_End is triggered (magazine full or cancelled)
                AddTransition(ws.ReloadInsert, ws.ReloadEnd, 0.04f, false,
                    (AnimatorConditionMode.If, 0, "Reload_End"));

                // When user clicks Fire during insert (interrupt immediately with pump)
                AddTransition(ws.ReloadInsert, ws.ReloadEnd, 0.04f, false,
                    (AnimatorConditionMode.If, 0, "Fire"));

                // Fallback exit time if no trigger arrives
                AddExitTransition(ws.ReloadInsert, ws.ReloadEnd, 0.98f, 0.05f);

                // 5. Reload End (Pump) -> Movement States on completion
                AddExitTransition(ws.ReloadEnd, ws.Idle, 0.85f, 0.08f,
                    (AnimatorConditionMode.Less, 0.1f, "Speed"));

                AddExitTransition(ws.ReloadEnd, ws.Walk, 0.85f, 0.08f,
                    (AnimatorConditionMode.Greater, 0.1f, "Speed"),
                    (AnimatorConditionMode.Less, 0.75f, "Speed"));

                AddExitTransition(ws.ReloadEnd, ws.Run, 0.85f, 0.08f,
                    (AnimatorConditionMode.Greater, 0.75f, "Speed"));

                // Ready to fire as pump action nears completion (~0.75 exit)
                AddExitTransition(ws.ReloadEnd, ws.Fire, 0.75f, 0.04f,
                    (AnimatorConditionMode.If, 0, "Fire"));
            }
            else
            {
                // Box Magazine Reload for Pistol / Rifle
                AddTransition(ws.Idle, ws.Reload, 0.04f, false,
                    (AnimatorConditionMode.If, 0, "Reload"));

                AddTransition(ws.Walk, ws.Reload, 0.04f, false,
                    (AnimatorConditionMode.If, 0, "Reload"));

                AddTransition(ws.Run, ws.Reload, 0.04f, false,
                    (AnimatorConditionMode.If, 0, "Reload"));

                AddExitTransition(ws.Reload, ws.Idle, 0.98f, 0.04f,
                    (AnimatorConditionMode.Less, 0.1f, "Speed"));

                AddExitTransition(ws.Reload, ws.Walk, 0.98f, 0.04f,
                    (AnimatorConditionMode.Greater, 0.1f, "Speed"),
                    (AnimatorConditionMode.Less, 0.75f, "Speed"));

                AddExitTransition(ws.Reload, ws.Run, 0.98f, 0.04f,
                    (AnimatorConditionMode.Greater, 0.75f, "Speed"));
            }

            // --- D. EQUIP TRANSITIONS ---
            var anyToEquip = rootSM.AddAnyStateTransition(ws.Equip);
            anyToEquip.hasExitTime = false;
            anyToEquip.duration = 0.04f;
            anyToEquip.hasFixedDuration = true;
            anyToEquip.canTransitionToSelf = false;
            anyToEquip.interruptionSource = TransitionInterruptionSource.DestinationThenSource;
            anyToEquip.AddCondition(AnimatorConditionMode.If, 0, "Equip");
            anyToEquip.AddCondition(AnimatorConditionMode.Equals, ws.WeaponType, "WeaponType");

            AddExitTransition(ws.Equip, ws.Idle, 0.85f, 0.08f,
                (AnimatorConditionMode.Less, 0.1f, "Speed"));

            AddExitTransition(ws.Equip, ws.Walk, 0.85f, 0.08f,
                (AnimatorConditionMode.Greater, 0.1f, "Speed"),
                (AnimatorConditionMode.Less, 0.75f, "Speed"));

            AddExitTransition(ws.Equip, ws.Run, 0.85f, 0.08f,
                (AnimatorConditionMode.Greater, 0.75f, "Speed"));
        }

        // --- E. CROSS-WEAPON SWITCHING ---
        foreach (var fromKvp in weaponMap)
        {
            var fromWs = fromKvp.Value;
            foreach (var toKvp in weaponMap)
            {
                if (fromKvp.Key == toKvp.Key) continue;
                var toWs = toKvp.Value;

                AddTransition(fromWs.Idle, toWs.Idle, 0.08f, false,
                    (AnimatorConditionMode.Equals, toWs.WeaponType, "WeaponType"));
                AddTransition(fromWs.Walk, toWs.Idle, 0.08f, false,
                    (AnimatorConditionMode.Equals, toWs.WeaponType, "WeaponType"));
                AddTransition(fromWs.Run, toWs.Idle, 0.08f, false,
                    (AnimatorConditionMode.Equals, toWs.WeaponType, "WeaponType"));
            }
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        if (!string.IsNullOrEmpty(originalMeta))
        {
            File.WriteAllText(metaPath, originalMeta);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        sb.AppendLine("=== Weapon State Machine Build Completed Successfully ===");
        Debug.Log(sb.ToString());
        File.WriteAllText("state_machine_build_result.txt", sb.ToString());
    }

    private static AnimatorStateTransition AddTransition(AnimatorState from, AnimatorState to, float duration, bool hasExitTime,
        params (AnimatorConditionMode mode, float threshold, string param)[] conditions)
    {
        var tr = from.AddTransition(to);
        tr.hasExitTime = hasExitTime;
        tr.duration = duration;
        tr.hasFixedDuration = true;
        tr.interruptionSource = TransitionInterruptionSource.DestinationThenSource;
        tr.orderedInterruption = false;
        tr.canTransitionToSelf = false;
        foreach (var c in conditions)
        {
            tr.AddCondition(c.mode, c.threshold, c.param);
        }
        return tr;
    }

    private static AnimatorStateTransition AddExitTransition(AnimatorState from, AnimatorState to, float exitTime, float duration,
        params (AnimatorConditionMode mode, float threshold, string param)[] conditions)
    {
        var tr = from.AddTransition(to);
        tr.hasExitTime = true;
        tr.exitTime = exitTime;
        tr.duration = duration;
        tr.hasFixedDuration = true;
        tr.interruptionSource = TransitionInterruptionSource.DestinationThenSource;
        tr.orderedInterruption = false;
        tr.canTransitionToSelf = false;
        foreach (var c in conditions)
        {
            tr.AddCondition(c.mode, c.threshold, c.param);
        }
        return tr;
    }

    private static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        foreach (var p in controller.parameters)
        {
            if (p.name == name) return;
        }
        controller.AddParameter(name, type);
    }
}
