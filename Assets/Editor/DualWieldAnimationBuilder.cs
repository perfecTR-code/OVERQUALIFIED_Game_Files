using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Extracts single-handed Left_Hand and Right_Hand .blend animations into clean .anim clips
/// under Assets/Resources/DualWieldAnims/ so WeaponAnimationSystem can drive independent
/// dual-wield animations in both Editor and standalone builds via Playables AvatarMasks.
/// </summary>
[InitializeOnLoad]
public static class DualWieldAnimationBuilder
{
    private const string SessionKey = "DualWieldAnimsBuilt_V10";
    private const string OutputFolder = "Assets/Resources/DualWieldAnims";

    private enum FilterSide
    {
        Left = 0,
        Right = 1
    }

    private readonly struct DualClipTask
    {
        public readonly string PrimarySourcePath;
        public readonly string FallbackSourcePath;
        public readonly string DestAnimName;
        public readonly FilterSide Side;
        public readonly int WeaponType; // 1: Pistol, 2: Shotgun, 3: Rifle
        public readonly bool Loop;
        public readonly bool StaticFrameZeroIdle;
        public readonly bool ReversePlayback;

        public DualClipTask(
            string primarySourcePath,
            string destAnimName,
            FilterSide side,
            int weaponType,
            bool loop,
            bool staticFrameZeroIdle = false,
            string fallbackSourcePath = null,
            bool reversePlayback = false)
        {
            PrimarySourcePath = primarySourcePath;
            FallbackSourcePath = fallbackSourcePath;
            DestAnimName = destAnimName;
            Side = side;
            WeaponType = weaponType;
            Loop = loop;
            StaticFrameZeroIdle = staticFrameZeroIdle;
            ReversePlayback = reversePlayback;
        }
    }

    private static readonly DualClipTask[] Tasks =
    {
        // ==================== LEFT HAND (PISTOL) ====================
        new DualClipTask("Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Fire.fbx", "Left_Pistol_Fire", FilterSide.Left, 1, false, false, "Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Fire.blend"),
        new DualClipTask("Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Idle.blend", "Left_Pistol_Idle", FilterSide.Left, 1, true, staticFrameZeroIdle: false, "Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Fire.blend"),
        new DualClipTask("Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Sprint.blend", "Left_Pistol_Walk", FilterSide.Left, 1, true, staticFrameZeroIdle: false, "Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Sprint (Gemini Tarafindan Yapildi).blend"),
        new DualClipTask("Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Running_Preparation (Gemini Tarafindan Yapildi).blend", "Left_Pistol_RunPrep", FilterSide.Left, 1, false),
        new DualClipTask("Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Running (Gemini Tarafindan Yapildi).blend", "Left_Pistol_Run", FilterSide.Left, 1, true),
        new DualClipTask("Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Running_Preparation(After) (Gemini Tarafindan Yapildi).blend", "Left_Pistol_RunAfter", FilterSide.Left, 1, false),
        new DualClipTask("Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Reload.blend", "Left_Pistol_Reload", FilterSide.Left, 1, false),
        new DualClipTask("Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Equip.fbx", "Left_Pistol_Equip", FilterSide.Left, 1, false, false, "Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Equip_Unequip.blend", reversePlayback: true),
        new DualClipTask("Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Equip.fbx", "Left_Pistol_Unequip", FilterSide.Left, 1, false, false, "Assets/Game/Animations/Pistol/Left_Hand/Left_Pistol_Equip_Unequip.blend", reversePlayback: false),

        // ==================== LEFT HAND (RIFLE) ====================
        new DualClipTask("Assets/Game/Animations/Rifle/Left_Hand/Left_Rifle_Idle.blend", "Left_Rifle_Idle", FilterSide.Left, 3, true),
        new DualClipTask("Assets/Game/Animations/Rifle/Left_Hand/Left_Rifle_Sprint.blend", "Left_Rifle_Walk", FilterSide.Left, 3, true),
        new DualClipTask("Assets/Game/Animations/Rifle/Left_Hand/Left_Rifle_Running_Preparation.blend", "Left_Rifle_RunPrep", FilterSide.Left, 3, false),
        new DualClipTask("Assets/Game/Animations/Rifle/Left_Hand/Left_Rifle_Running(Must be Revised).blend", "Left_Rifle_Run", FilterSide.Left, 3, true),
        new DualClipTask("Assets/Game/Animations/Rifle/Left_Hand/Left_Rifle_Running(After).blend", "Left_Rifle_RunAfter", FilterSide.Left, 3, false),
        new DualClipTask("Assets/Game/Animations/Rifle/Left_Hand/Left_Rifle_Fire.blend", "Left_Rifle_Fire", FilterSide.Left, 3, false),
        new DualClipTask("Assets/Game/Animations/Rifle/Left_Hand/Left_Rifle_Reload.blend", "Left_Rifle_Reload", FilterSide.Left, 3, false),
        new DualClipTask("Assets/Game/Animations/Rifle/Left_Hand/Left_Rifle_Equip_Unequip.blend", "Left_Rifle_Equip", FilterSide.Left, 3, false, reversePlayback: true),
        new DualClipTask("Assets/Game/Animations/Rifle/Left_Hand/Left_Rifle_Equip_Unequip.blend", "Left_Rifle_Unequip", FilterSide.Left, 3, false, reversePlayback: false),

        // ==================== LEFT HAND (SHOTGUN) ====================
        new DualClipTask("Assets/Game/Animations/Shotgun/Left_Hand/Left_Shotgun_Hold.blend", "Left_Shotgun_Idle", FilterSide.Left, 2, true),
        new DualClipTask("Assets/Game/Animations/Shotgun/Left_Hand/Left_Shotgun_Running_Preparation (Gemini Tarafindan Yapildi).blend", "Left_Shotgun_RunPrep", FilterSide.Left, 2, false),
        new DualClipTask("Assets/Game/Animations/Shotgun/Left_Hand/Left_Shotgun_Running_Prototype (Gemini Tarafindan Yapildi).blend", "Left_Shotgun_Run", FilterSide.Left, 2, true),
        new DualClipTask("Assets/Game/Animations/Shotgun/Left_Hand/Left_Shotgun_Running_After (Gemini Tarafindan Yapildi).blend", "Left_Shotgun_RunAfter", FilterSide.Left, 2, false),
        new DualClipTask("Assets/Game/Animations/Shotgun/Left_Hand/Left_Shotgun_Fire.fbx", "Left_Shotgun_Fire", FilterSide.Left, 2, false, false, "Assets/Game/Animations/Shotgun/Left_Hand/Left_Shotgun_Fire.blend"),
        new DualClipTask("Assets/Game/Animations/Shotgun/Left_Hand/Left_Shotgun_Reload.blend", "Left_Shotgun_Reload", FilterSide.Left, 2, false),
        new DualClipTask("Assets/Game/Animations/Shotgun/Left_Hand/Left_Shotgun_Reload_Preparation(After And Before).blend", "Left_Shotgun_ReloadPrep", FilterSide.Left, 2, false),
        new DualClipTask("Assets/Game/Animations/Shotgun/Left_Hand/Left_Shotgun_Reload_Preparation(After) (Gemini Tarafindan Yapildi).blend", "Left_Shotgun_ReloadPrepAfter", FilterSide.Left, 2, false),
        new DualClipTask("Assets/Game/Animations/Shotgun/Left_Hand/Left_Shotgun_Equip_Unequip.blend", "Left_Shotgun_Equip", FilterSide.Left, 2, false, reversePlayback: true),
        new DualClipTask("Assets/Game/Animations/Shotgun/Left_Hand/Left_Shotgun_Equip_Unequip.blend", "Left_Shotgun_Unequip", FilterSide.Left, 2, false, reversePlayback: false),

        // ==================== RIGHT HAND (PISTOL) ====================
        new DualClipTask("Assets/Game/Animations/Pistol/Right_Hand/Right_Hand_Pistol_Fire_Revised.fbx", "Right_Pistol_Fire", FilterSide.Right, 1, false, false, "Assets/Game/Animations/Pistol/Right_Hand/Right_Hand_Pistol_Fire_Revised.blend"),
        new DualClipTask("Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Idle.blend", "Right_Pistol_Idle", FilterSide.Right, 1, true, staticFrameZeroIdle: false, "Assets/Game/Animations/Pistol/Right_Hand/Right_Hand_Pistol_Fire_Revised.blend"),
        new DualClipTask("Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Sprint.blend", "Right_Pistol_Walk", FilterSide.Right, 1, true),
        new DualClipTask("Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Running_Preparation.fbx", "Right_Pistol_RunPrep", FilterSide.Right, 1, false, false, "Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Running_Preparation.blend"),
        new DualClipTask("Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Running.blend", "Right_Pistol_Run", FilterSide.Right, 1, true),
        new DualClipTask("Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Running_Preparation_After.fbx", "Right_Pistol_RunAfter", FilterSide.Right, 1, false, false, "Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Running_Preparation(After).blend"),
        new DualClipTask("Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Reload.fbx", "Right_Pistol_Reload", FilterSide.Right, 1, false, false, "Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Reload.blend"),
        new DualClipTask("Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Equip.fbx", "Right_Pistol_Equip", FilterSide.Right, 1, false, false, "Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Equip.blend", reversePlayback: true),
        new DualClipTask("Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Equip.fbx", "Right_Pistol_Unequip", FilterSide.Right, 1, false, false, "Assets/Game/Animations/Pistol/Right_Hand/Right_Pistol_Equip.blend", reversePlayback: false),

        // ==================== RIGHT HAND (RIFLE) ====================
        new DualClipTask("Assets/Game/Animations/Rifle/Right_Hand/Right_Rifle_Fire_Idle.blend", "Right_Rifle_Idle", FilterSide.Right, 3, true),
        new DualClipTask("Assets/Game/Animations/Rifle/Right_Hand/Right_Rifle_Sprint.blend", "Right_Rifle_Walk", FilterSide.Right, 3, true),
        new DualClipTask("Assets/Game/Animations/Rifle/Right_Hand/Right_Rifle_Fire_Running_Preparation.blend", "Right_Rifle_RunPrep", FilterSide.Right, 3, false),
        new DualClipTask("Assets/Game/Animations/Rifle/Right_Hand/Right_Rifle_Fire_Running.blend", "Right_Rifle_Run", FilterSide.Right, 3, true),
        new DualClipTask("Assets/Game/Animations/Rifle/Right_Hand/Right_Rifle_Fire_Running_Preparation(After).blend", "Right_Rifle_RunAfter", FilterSide.Right, 3, false),
        new DualClipTask("Assets/Game/Animations/Rifle/Right_Hand/Right_Rifle_Fire_Revised.blend", "Right_Rifle_Fire", FilterSide.Right, 3, false, false, "Assets/Game/Animations/Rifle/Right_Hand/Right_Rifle_Fire.blend"),
        new DualClipTask("Assets/Game/Animations/Rifle/Right_Hand/Right_Rifle_Reload.blend", "Right_Rifle_Reload", FilterSide.Right, 3, false),
        new DualClipTask("Assets/Game/Animations/Rifle/Right_Hand/Right_Rifle_Equip_Unequip.blend", "Right_Rifle_Equip", FilterSide.Right, 3, false, reversePlayback: true),
        new DualClipTask("Assets/Game/Animations/Rifle/Right_Hand/Right_Rifle_Equip_Unequip.blend", "Right_Rifle_Unequip", FilterSide.Right, 3, false, reversePlayback: false),

        // ==================== RIGHT HAND (SHOTGUN) ====================
        new DualClipTask("Assets/Game/Animations/Shotgun/Right_Hand/Right_Shotgun_Fire.blend", "Right_Shotgun_Fire", FilterSide.Right, 2, false),
        new DualClipTask("Assets/Game/Animations/Shotgun/Right_Hand/Right_Shotgun_Hold (Gemini Tarafindan Yapildi).blend", "Right_Shotgun_Idle", FilterSide.Right, 2, true, staticFrameZeroIdle: false, "Assets/Game/Animations/Shotgun/Right_Hand/Right_Shotgun_Fire.blend"),
        new DualClipTask("Assets/Game/Animations/Shotgun/Right_Hand/Right_Shotgun_Running_Preparation.blend", "Right_Shotgun_RunPrep", FilterSide.Right, 2, false),
        new DualClipTask("Assets/Game/Animations/Shotgun/Right_Hand/Right_Shotgun_Running_Prototype.blend", "Right_Shotgun_Run", FilterSide.Right, 2, true),
        new DualClipTask("Assets/Game/Animations/Shotgun/Right_Hand/Right_Shotgun_Running_After (Gemini Tarafindan Yapildi).blend", "Right_Shotgun_RunAfter", FilterSide.Right, 2, false),
        new DualClipTask("Assets/Game/Animations/Shotgun/Right_Hand/Right_Shotgun_Preparation(Before).blend", "Right_Shotgun_ReloadPrepBefore", FilterSide.Right, 2, false),
        new DualClipTask("Assets/Game/Animations/Shotgun/Right_Hand/Right_Shotgun_Reload.blend", "Right_Shotgun_Reload", FilterSide.Right, 2, false),
        new DualClipTask("Assets/Game/Animations/Shotgun/Right_Hand/Right_Shotgun_Reload_Preparation(After).blend", "Right_Shotgun_ReloadPrepAfter", FilterSide.Right, 2, false),
        new DualClipTask("Assets/Game/Animations/Shotgun/Right_Hand/Right_Shotgun_Equip_Unequip.blend", "Right_Shotgun_Equip", FilterSide.Right, 2, false, reversePlayback: false),
        new DualClipTask("Assets/Game/Animations/Shotgun/Right_Hand/Right_Shotgun_Equip_Unequip.blend", "Right_Shotgun_Unequip", FilterSide.Right, 2, false, reversePlayback: true),
    };

    static DualWieldAnimationBuilder()
    {
        if (!SessionState.GetBool(SessionKey, false))
        {
            SessionState.SetBool(SessionKey, true);
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    RebuildAll(forceReimportSources: false);
                }
                else
                {
                    SessionState.SetBool(SessionKey, false);
                }
            };
        }
    }

    [MenuItem("Tools/Rebuild Dual-Wield Animations")]
    public static void MenuRebuildAll()
    {
        RebuildAll(forceReimportSources: true);
    }

    public static bool IsTrackedSource(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath)) return false;
        string normalized = assetPath.Replace('\\', '/');
        for (int i = 0; i < Tasks.Length; i++)
        {
            if (string.Equals(Tasks[i].PrimarySourcePath?.Replace('\\', '/'), normalized, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    public static List<string> GetStaleTrackedSources()
    {
        var stale = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < Tasks.Length; i++)
        {
            string src = Tasks[i].PrimarySourcePath;
            if (string.IsNullOrEmpty(src) || !src.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
            if (!File.Exists(src)) continue;
            string destAnim = OutputFolder + "/" + Tasks[i].DestAnimName + ".anim";
            string destWpn = OutputFolder + "/" + Tasks[i].DestAnimName + "_Weapon.anim";
            DateTime srcUtc = File.GetLastWriteTimeUtc(src);
            bool animStale = !File.Exists(destAnim) || srcUtc > File.GetLastWriteTimeUtc(destAnim).AddSeconds(1);
            bool wpnStale = File.Exists(destWpn) && srcUtc > File.GetLastWriteTimeUtc(destWpn).AddSeconds(1);
            if (animStale || wpnStale)
            {
                string norm = src.Replace('\\', '/');
                if (seen.Add(norm)) stale.Add(norm);
            }
        }
        return stale;
    }

    public static bool TryRebuildSingleSource(string assetPath, bool forceReimport, out string summary)
    {
        EnsureFolderHierarchy();
        string normalized = string.IsNullOrEmpty(assetPath) ? string.Empty : assetPath.Replace('\\', '/');
        var parts = new List<string>();
        bool anyBuilt = false;
        bool needForce = forceReimport;
        for (int i = 0; i < Tasks.Length; i++)
        {
            if (string.Equals(Tasks[i].PrimarySourcePath?.Replace('\\', '/'), normalized, StringComparison.OrdinalIgnoreCase))
            {
                if (TryBuildTask(Tasks[i], needForce, out string part))
                {
                    anyBuilt = true;
                }
                needForce = false;
                parts.Add(part);
            }
        }
        if (parts.Count == 0)
        {
            summary = $"[SKIP] Untracked dual source: {assetPath}";
            return false;
        }
        summary = string.Join("\n", parts);
        return anyBuilt;
    }

    public static void RebuildAll(bool forceReimportSources)
    {
        EnsureFolderHierarchy();

        int builtCount = 0;
        int skippedCount = 0;
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("=== DualWieldAnimationBuilder Started ===");

        for (int i = 0; i < Tasks.Length; i++)
        {
            if (TryBuildTask(Tasks[i], forceReimportSources, out string summary))
            {
                builtCount++;
            }
            else
            {
                skippedCount++;
            }
            sb.AppendLine(summary);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        WeaponAnimationSystem animSys = UnityEngine.Object.FindFirstObjectByType<WeaponAnimationSystem>();
        if (animSys != null)
        {
            animSys.AutoLoadDualWieldClipsIfNull();
            EditorUtility.SetDirty(animSys);
        }

        sb.AppendLine($"=== DualWieldAnimationBuilder Finished: {builtCount} built, {skippedCount} skipped ===");
        Debug.Log(sb.ToString());
    }

    private static void EnsureFolderHierarchy()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }
        if (!AssetDatabase.IsValidFolder(OutputFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "DualWieldAnims");
        }
    }

    private static bool TryBuildTask(DualClipTask task, bool forceReimport, out string summary)
    {
        string sourcePath = ResolveSourcePath(task);
        if (string.IsNullOrEmpty(sourcePath))
        {
            summary = $"[WARN] Missing source clip for {task.DestAnimName}: {task.PrimarySourcePath}";
            return false;
        }

        if (sourcePath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
        {
            ModelImporter mi = AssetImporter.GetAtPath(sourcePath) as ModelImporter;
            if (mi != null && mi.animationCompression != ModelImporterAnimationCompression.Off)
            {
                mi.animationCompression = ModelImporterAnimationCompression.Off;
                mi.SaveAndReimport();
                forceReimport = false;
            }
        }
        else if (sourcePath.EndsWith(".blend", StringComparison.OrdinalIgnoreCase))
        {
            ModelImporter mi = AssetImporter.GetAtPath(sourcePath) as ModelImporter;
            if (mi != null
                && mi.animationCompression != ModelImporterAnimationCompression.Off
                && (mi.animationCompression == ModelImporterAnimationCompression.Optimal
                    || mi.animationRotationError > 0.06f
                    || mi.animationPositionError > 0.06f
                    || mi.animationScaleError > 0.06f))
            {
                mi.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
                mi.animationRotationError = 0.05f;
                mi.animationPositionError = 0.05f;
                mi.animationScaleError = 0.05f;
                mi.SaveAndReimport();
                forceReimport = false;
            }
        }

        if (forceReimport)
        {
            AssetDatabase.ImportAsset(sourcePath, ImportAssetOptions.ForceSynchronousImport);
        }

        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(sourcePath);
        AnimationClip srcClip = SelectBestArmatureClip(assets);
        if (srcClip == null)
        {
            summary = $"[WARN] No valid AnimationClip sub-asset in {sourcePath}";
            return false;
        }

        AnimationClip outClip = new AnimationClip
        {
            name = task.DestAnimName,
            frameRate = srcClip.frameRate > 1f ? srcClip.frameRate : 30f,
            legacy = false
        };

        EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(srcClip);

        // .blend exporter metre (1.0x) vs HandWithGloves.fbx santimetre (0.01x) otomatik ölçek tespiti
        float maxArmPosAbs = 0f;
        for (int i = 0; i < bindings.Length; i++)
        {
            EditorCurveBinding cb = bindings[i];
            if (!cb.propertyName.Contains("Position")) continue;
            if (!cb.path.Contains("shoulder_L.") && !cb.path.Contains("upperarm_L.") &&
                !cb.path.Contains("lowerarm_L.") && !cb.path.Contains("hand_L."))
            {
                continue;
            }
            AnimationCurve posCurve = AnimationUtility.GetEditorCurve(srcClip, cb);
            if (posCurve == null) continue;
            Keyframe[] pKeys = posCurve.keys;
            for (int k = 0; k < pKeys.Length; k++)
            {
                float absVal = Mathf.Abs(pKeys[k].value);
                if (absVal > maxArmPosAbs) maxArmPosAbs = absVal;
            }
        }
        float posScale = maxArmPosAbs > 0.05f ? 0.01f : 1.0f;

        int copiedCurves = 0;

        for (int i = 0; i < bindings.Length; i++)
        {
            EditorCurveBinding cb = bindings[i];
            if (cb.propertyName.Contains("Scale")) continue;
            if (string.IsNullOrEmpty(cb.path) || cb.path == "Armature") continue;
            if (cb.path.IndexOf("camera", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            if (cb.path.IndexOf("IK", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            if (cb.propertyName.Contains("Position") &&
                (cb.path == "pose_controller" || cb.path.EndsWith("pose_controller", StringComparison.Ordinal)))
            {
                continue;
            }

            string normalizedPath = cb.path.StartsWith("Armature/", StringComparison.Ordinal)
                ? cb.path
                : "Armature/" + cb.path;

            if (!MatchesSideFilter(normalizedPath, task.Side))
            {
                continue;
            }

            AnimationCurve curve = AnimationUtility.GetEditorCurve(srcClip, cb);
            if (curve == null || curve.keys.Length == 0)
            {
                continue;
            }

            bool isPosCurve = cb.propertyName.Contains("Position");
            float curveScale = isPosCurve ? posScale : 1.0f;

            AnimationCurve finalCurve;
            if (task.StaticFrameZeroIdle)
            {
                float val = curve.Evaluate(0f) * curveScale;
                Keyframe k0 = new Keyframe(0f, val, 0f, 0f);
                Keyframe k1 = new Keyframe(0.5f, val, 0f, 0f);
                finalCurve = new AnimationCurve(k0, k1);
            }
            else if (Mathf.Abs(curveScale - 1.0f) > 0.0001f)
            {
                Keyframe[] srcKeys = curve.keys;
                Keyframe[] scaledKeys = new Keyframe[srcKeys.Length];
                for (int k = 0; k < srcKeys.Length; k++)
                {
                    Keyframe orig = srcKeys[k];
                    scaledKeys[k] = new Keyframe(
                        orig.time,
                        orig.value * curveScale,
                        orig.inTangent * curveScale,
                        orig.outTangent * curveScale,
                        orig.inWeight,
                        orig.outWeight);
                    scaledKeys[k].weightedMode = orig.weightedMode;
                }
                finalCurve = new AnimationCurve(scaledKeys);
            }
            else
            {
                finalCurve = new AnimationCurve(curve.keys);
            }

            if (task.ReversePlayback && !task.StaticFrameZeroIdle)
            {
                finalCurve = ReverseAnimationCurve(finalCurve, srcClip.length);
            }

            EditorCurveBinding newBinding = cb;
            newBinding.path = normalizedPath;
            AnimationUtility.SetEditorCurve(outClip, newBinding, finalCurve);
            copiedCurves++;
        }

        if (copiedCurves == 0)
        {
            summary = $"[WARN] 0 curves matched side {task.Side} in {sourcePath}";
            return false;
        }

        float armClipLen = outClip.length > 0.01f ? outClip.length : 0.5f;
        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(outClip);
            settings.loopTime = task.Loop;
            settings.startTime = 0f;
            settings.stopTime = armClipLen;
            AnimationUtility.SetAnimationClipSettings(outClip, settings);
        }

        string destPath = OutputFolder + "/" + task.DestAnimName + ".anim";
        SaveOrUpdateAnimClip(outClip, destPath);

        bool builtWeapon = TryBuildWeaponClip(task, assets, srcClip, armClipLen, out int weaponCurves, out string weaponRootFound);
        summary = $"Built {destPath} ({copiedCurves} arm curves, posScale: {posScale:F2}, loop: {task.Loop}, staticIdle: {task.StaticFrameZeroIdle}) | Weapon={(builtWeapon ? weaponCurves.ToString() + " curves (" + weaponRootFound + ")" : "none")}";
        return true;
    }

    private static void SaveOrUpdateAnimClip(AnimationClip newClip, string destPath)
    {
        AnimationClip existingClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(destPath);
        if (existingClip != null)
        {
            EditorUtility.CopySerialized(newClip, existingClip);
            EditorUtility.SetDirty(existingClip);
            UnityEngine.Object.DestroyImmediate(newClip);
        }
        else
        {
            AssetDatabase.CreateAsset(newClip, destPath);
        }
    }

    private static bool TryBuildWeaponClip(
        DualClipTask task,
        UnityEngine.Object[] assets,
        AnimationClip armSrcClip,
        float armClipLength,
        out int weaponCurves,
        out string foundRootName)
    {
        weaponCurves = 0;
        foundRootName = null;

        if (!FindWeaponSourceClipAndRoot(assets, armSrcClip, task.WeaponType, out AnimationClip wSrcClip, out foundRootName))
        {
            return false;
        }

        string canonicalTargetName = GetCanonicalWeaponRootName(task.Side, task.WeaponType);
        float targetDuration = task.StaticFrameZeroIdle ? 0.5f : Mathf.Max(0.02f, armClipLength);
        float srcLength = wSrcClip != null ? wSrcClip.length : 0f;
        float fps = (wSrcClip != null && wSrcClip.frameRate > 1f)
            ? wSrcClip.frameRate
            : (armSrcClip != null && armSrcClip.frameRate > 1f ? armSrcClip.frameRate : 30f);

        AnimationClip weaponOut = new AnimationClip
        {
            name = task.DestAnimName + "_Weapon",
            frameRate = fps,
            legacy = false
        };

        EditorCurveBinding[] bindings = wSrcClip != null ? AnimationUtility.GetCurveBindings(wSrcClip) : Array.Empty<EditorCurveBinding>();

        float maxRootPosAbs = 0f;
        float maxChildPosAbs = 0f;
        bool hasRootPosCurve = false;
        bool hasRootRotCurve = false;
        HashSet<string> animatedChildPaths = new HashSet<string>(StringComparer.Ordinal);

        bool isPistolNonFire = task.WeaponType == 1 && task.DestAnimName.IndexOf("Fire", StringComparison.OrdinalIgnoreCase) < 0;

        // First pass: detect genuinely moving child paths so static distant parts (e.g. Sight_Forward @ 0.73m)
        // never bake redundant curves or poison childPosScale.
        for (int i = 0; i < bindings.Length; i++)
        {
            EditorCurveBinding cb = bindings[i];
            if (string.IsNullOrEmpty(cb.path)) continue;
            if (cb.propertyName.Contains("Scale")) continue;
            bool isExactRoot = cb.path == foundRootName;
            bool isChild = cb.path.StartsWith(foundRootName + "/", StringComparison.Ordinal);
            if (!isExactRoot && !isChild) continue;
            if (isChild && IsIgnoredWeaponChildPath(cb.path)) continue;
            if (isChild && isPistolNonFire && cb.path.IndexOf("Trigger", StringComparison.OrdinalIgnoreCase) >= 0) continue;

            if (isExactRoot)
            {
                if (cb.propertyName.Contains("Position")) hasRootPosCurve = true;
                else if (cb.propertyName.Contains("Rotation")) hasRootRotCurve = true;
                continue;
            }

            if (cb.propertyName.Contains("Position") || cb.propertyName.Contains("Rotation"))
            {
                AnimationCurve c = AnimationUtility.GetEditorCurve(wSrcClip, cb);
                if (!IsConstantCurve(c))
                {
                    animatedChildPaths.Add(cb.path);
                }
            }
        }

        // Second pass: compute max position magnitudes only across root and moving child paths.
        for (int i = 0; i < bindings.Length; i++)
        {
            EditorCurveBinding cb = bindings[i];
            if (string.IsNullOrEmpty(cb.path)) continue;
            if (!cb.propertyName.Contains("Position")) continue;
            bool isExactRoot = cb.path == foundRootName;
            bool isChild = cb.path.StartsWith(foundRootName + "/", StringComparison.Ordinal);
            if (!isExactRoot && !isChild) continue;
            if (isChild && (IsIgnoredWeaponChildPath(cb.path) || !animatedChildPaths.Contains(cb.path))) continue;

            AnimationCurve curve = AnimationUtility.GetEditorCurve(wSrcClip, cb);
            if (curve == null) continue;

            Keyframe[] keys = curve.keys;
            for (int k = 0; k < keys.Length; k++)
            {
                float a = Mathf.Abs(keys[k].value);
                if (isExactRoot)
                {
                    if (a > maxRootPosAbs) maxRootPosAbs = a;
                }
                else
                {
                    if (a > maxChildPosAbs) maxChildPosAbs = a;
                }
            }
        }

        Transform restWeaponTr = FindBlendWeaponTransform(assets, foundRootName);
        if (maxRootPosAbs <= 0.0001f && restWeaponTr != null)
        {
            Vector3 rp = restWeaponTr.localPosition;
            maxRootPosAbs = Mathf.Max(Mathf.Abs(rp.x), Mathf.Abs(rp.y), Mathf.Abs(rp.z));
        }

        float rootPosScale = (maxRootPosAbs > 0.0001f && maxRootPosAbs < 1.5f) ? 100.0f : 1.0f;
        // Tabancada metre cinsinden parça konumları < 0.25m olur; cm uzayındaki değerler (örn. 1.5-3.1 cm) > 0.50 olur.
        float childCmThreshold = task.WeaponType == 1 ? 0.50f : 1.50f;
        float childPosScale = maxChildPosAbs > childCmThreshold ? 0.01f : 1.0f;

        for (int i = 0; i < bindings.Length; i++)
        {
            EditorCurveBinding cb = bindings[i];
            if (string.IsNullOrEmpty(cb.path)) continue;
            if (cb.propertyName.Contains("Scale")) continue;

            bool isExactRoot = cb.path == foundRootName;
            bool isChild = cb.path.StartsWith(foundRootName + "/", StringComparison.Ordinal);
            if (!isExactRoot && !isChild) continue;
            if (isChild && (IsIgnoredWeaponChildPath(cb.path) || !animatedChildPaths.Contains(cb.path))) continue;

            AnimationCurve srcCurve = AnimationUtility.GetEditorCurve(wSrcClip, cb);
            if (srcCurve == null || srcCurve.keys.Length == 0) continue;

            float curveScale = cb.propertyName.Contains("Position")
                ? (isExactRoot ? rootPosScale : childPosScale)
                : 1.0f;

            AnimationCurve finalCurve = BuildScaledWeaponCurve(srcCurve, curveScale, task.StaticFrameZeroIdle, srcLength, targetDuration);
            if (task.ReversePlayback && !task.StaticFrameZeroIdle)
            {
                finalCurve = ReverseAnimationCurve(finalCurve, targetDuration);
            }
            EditorCurveBinding newBinding = cb;
            newBinding.path = isExactRoot
                ? canonicalTargetName
                : canonicalTargetName + cb.path.Substring(foundRootName.Length);

            AnimationUtility.SetEditorCurve(weaponOut, newBinding, finalCurve);
            weaponCurves++;
        }

        // Kök pozisyon veya rotasyon eğrisi yoksa .blend sahne transformundan sabit 2-key eğri yaz
        if (restWeaponTr != null)
        {
            if (!hasRootPosCurve)
            {
                Vector3 rp = restWeaponTr.localPosition * rootPosScale;
                SetConstantPropertyCurve(weaponOut, canonicalTargetName, "m_LocalPosition.x", rp.x, targetDuration);
                SetConstantPropertyCurve(weaponOut, canonicalTargetName, "m_LocalPosition.y", rp.y, targetDuration);
                SetConstantPropertyCurve(weaponOut, canonicalTargetName, "m_LocalPosition.z", rp.z, targetDuration);
                weaponCurves += 3;
            }
            if (!hasRootRotCurve)
            {
                Quaternion rq = restWeaponTr.localRotation;
                SetConstantPropertyCurve(weaponOut, canonicalTargetName, "m_LocalRotation.x", rq.x, targetDuration);
                SetConstantPropertyCurve(weaponOut, canonicalTargetName, "m_LocalRotation.y", rq.y, targetDuration);
                SetConstantPropertyCurve(weaponOut, canonicalTargetName, "m_LocalRotation.z", rq.z, targetDuration);
                SetConstantPropertyCurve(weaponOut, canonicalTargetName, "m_LocalRotation.w", rq.w, targetDuration);
                weaponCurves += 4;
            }
        }

        if (weaponCurves == 0)
        {
            UnityEngine.Object.DestroyImmediate(weaponOut);
            return false;
        }

        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(weaponOut);
            settings.loopTime = task.Loop;
            settings.startTime = 0f;
            settings.stopTime = targetDuration;
            AnimationUtility.SetAnimationClipSettings(weaponOut, settings);
        }

        string weaponDestPath = OutputFolder + "/" + task.DestAnimName + "_Weapon.anim";
        SaveOrUpdateAnimClip(weaponOut, weaponDestPath);
        return true;
    }

    private static bool IsConstantCurve(AnimationCurve curve, float epsilon = 0.0001f)
    {
        if (curve == null) return true;
        Keyframe[] keys = curve.keys;
        if (keys == null || keys.Length == 0) return true;
        float first = keys[0].value;
        for (int i = 1; i < keys.Length; i++)
        {
            if (Mathf.Abs(keys[i].value - first) > epsilon)
            {
                return false;
            }
        }
        return true;
    }

    private static AnimationCurve ReverseAnimationCurve(AnimationCurve curve, float clipLength)
    {
        if (curve == null || curve.keys.Length == 0) return curve;
        Keyframe[] srcKeys = curve.keys;
        int count = srcKeys.Length;
        float len = Mathf.Max(clipLength, srcKeys[count - 1].time);
        Keyframe[] revKeys = new Keyframe[count];
        for (int i = 0; i < count; i++)
        {
            Keyframe orig = srcKeys[count - 1 - i];
            Keyframe rk = new Keyframe(
                Mathf.Max(0f, len - orig.time),
                orig.value,
                -orig.outTangent,
                -orig.inTangent,
                orig.outWeight,
                orig.inWeight);
            rk.weightedMode = orig.weightedMode;
            revKeys[i] = rk;
        }
        return new AnimationCurve(revKeys);
    }

    private static AnimationCurve BuildScaledWeaponCurve(
        AnimationCurve srcCurve,
        float curveScale,
        bool staticFrameZeroIdle,
        float srcLength,
        float targetDuration)
    {
        if (staticFrameZeroIdle)
        {
            float val = srcCurve.Evaluate(0f) * curveScale;
            return new AnimationCurve(
                new Keyframe(0f, val, 0f, 0f),
                new Keyframe(targetDuration, val, 0f, 0f));
        }

        Keyframe[] srcKeys = srcCurve.keys;
        int count = srcKeys.Length;
        float lastTime = srcKeys[count - 1].time;
        bool shrinkToTarget = lastTime > targetDuration + 0.002f && targetDuration > 0.01f;
        float timeScale = shrinkToTarget ? (targetDuration / lastTime) : 1.0f;
        bool padEnd = !shrinkToTarget && targetDuration > lastTime + 0.002f && targetDuration > srcLength - 0.05f;

        Keyframe[] outKeys = new Keyframe[padEnd ? count + 1 : count];
        for (int k = 0; k < count; k++)
        {
            Keyframe orig = srcKeys[k];
            outKeys[k] = new Keyframe(
                orig.time * timeScale,
                orig.value * curveScale,
                (orig.inTangent * curveScale) / timeScale,
                (orig.outTangent * curveScale) / timeScale,
                orig.inWeight,
                orig.outWeight);
            outKeys[k].weightedMode = orig.weightedMode;
        }

        if (padEnd)
        {
            float endVal = srcKeys[count - 1].value * curveScale;
            outKeys[count] = new Keyframe(targetDuration, endVal, 0f, 0f);
        }

        return new AnimationCurve(outKeys);
    }

    private static void SetConstantPropertyCurve(
        AnimationClip clip,
        string path,
        string propertyName,
        float value,
        float duration)
    {
        EditorCurveBinding binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), propertyName);
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, value, 0f, 0f),
            new Keyframe(duration, value, 0f, 0f));
        AnimationUtility.SetEditorCurve(clip, binding, curve);
    }

    private static bool FindWeaponSourceClipAndRoot(
        UnityEngine.Object[] assets,
        AnimationClip armSrcClip,
        int weaponType,
        out AnimationClip wSrcClip,
        out string foundRootName)
    {
        wSrcClip = null;
        foundRootName = null;

        if (armSrcClip != null && TryDetectWeaponRootInClip(armSrcClip, weaponType, out string rootInArm))
        {
            wSrcClip = armSrcClip;
            foundRootName = rootInArm;
            return true;
        }

        int bestCount = 0;
        for (int i = 0; i < assets.Length; i++)
        {
            AnimationClip ac = assets[i] as AnimationClip;
            if (ac == null || ac.name.StartsWith("__preview__", StringComparison.Ordinal)) continue;
            if (TryDetectWeaponRootInClip(ac, weaponType, out string candidateRoot))
            {
                int count = CountMatchingWeaponBindings(ac, candidateRoot);
                if (count > bestCount)
                {
                    bestCount = count;
                    wSrcClip = ac;
                    foundRootName = candidateRoot;
                }
            }
        }

        if (wSrcClip != null && !string.IsNullOrEmpty(foundRootName))
        {
            return true;
        }

        // Klipte silah eğrisi yoksa doğrudan .blend kök hiyerarşisindeki silah objesini al
        for (int i = 0; i < assets.Length; i++)
        {
            GameObject go = assets[i] as GameObject;
            if (go == null || go.transform.parent != null) continue;
            for (int c = 0; c < go.transform.childCount; c++)
            {
                string childName = go.transform.GetChild(c).name;
                if (IsMatchingWeaponRootName(childName, weaponType))
                {
                    foundRootName = childName;
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryDetectWeaponRootInClip(AnimationClip clip, int weaponType, out string rootName)
    {
        rootName = null;
        if (clip == null) return false;

        EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
        int bestScore = -1;
        for (int i = 0; i < bindings.Length; i++)
        {
            string p = bindings[i].path;
            if (string.IsNullOrEmpty(p)) continue;
            int slash = p.IndexOf('/');
            string rootSeg = slash >= 0 ? p.Substring(0, slash) : p;
            if (!IsMatchingWeaponRootName(rootSeg, weaponType)) continue;

            int score = GetWeaponRootPreferenceScore(rootSeg, weaponType);
            if (score > bestScore)
            {
                bestScore = score;
                rootName = rootSeg;
            }
        }
        return !string.IsNullOrEmpty(rootName);
    }

    private static int CountMatchingWeaponBindings(AnimationClip clip, string rootName)
    {
        if (clip == null || string.IsNullOrEmpty(rootName)) return 0;
        EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
        int count = 0;
        for (int i = 0; i < bindings.Length; i++)
        {
            string p = bindings[i].path;
            if (p == rootName || p.StartsWith(rootName + "/", StringComparison.Ordinal))
            {
                count++;
            }
        }
        return count;
    }

    private static bool IsMatchingWeaponRootName(string rootSeg, int weaponType)
    {
        if (string.IsNullOrEmpty(rootSeg)) return false;
        if (rootSeg == "Armature" || rootSeg == "Camera" || rootSeg == "Camera.001" ||
            rootSeg == "crosshair" || rootSeg == "Sun" || rootSeg == "sleeve" ||
            rootSeg == "hardknuckle" || rootSeg.StartsWith("shape_", StringComparison.Ordinal) ||
            rootSeg.StartsWith("smd_", StringComparison.Ordinal) || rootSeg.StartsWith("Bullet", StringComparison.OrdinalIgnoreCase) ||
            rootSeg == "Sphere")
        {
            return false;
        }

        if (weaponType == 1)
        {
            return rootSeg.IndexOf("Pistol", StringComparison.OrdinalIgnoreCase) >= 0;
        }
        if (weaponType == 2)
        {
            return rootSeg.IndexOf("ShotGun", StringComparison.OrdinalIgnoreCase) >= 0
                || rootSeg.IndexOf("Shotgun", StringComparison.OrdinalIgnoreCase) >= 0;
        }
        return rootSeg.IndexOf("AK74", StringComparison.OrdinalIgnoreCase) >= 0
            || rootSeg.Equals("AK", StringComparison.OrdinalIgnoreCase)
            || rootSeg.IndexOf("Rifle", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static int GetWeaponRootPreferenceScore(string rootSeg, int weaponType)
    {
        if (weaponType == 1 && rootSeg.Equals("Pistol_L", StringComparison.Ordinal)) return 100;
        if (weaponType == 2 && rootSeg.Equals("ShotGun_C", StringComparison.Ordinal)) return 100;
        if (weaponType == 3 && rootSeg.Equals("AK74", StringComparison.Ordinal)) return 100;
        return 10;
    }

    private static bool IsIgnoredWeaponChildPath(string path)
    {
        return path.IndexOf("/Sphere", StringComparison.OrdinalIgnoreCase) >= 0
            || path.IndexOf("/Camera", StringComparison.OrdinalIgnoreCase) >= 0
            || path.IndexOf("/Bullet", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static Transform FindBlendWeaponTransform(UnityEngine.Object[] assets, string rootName)
    {
        if (assets == null || string.IsNullOrEmpty(rootName)) return null;
        for (int i = 0; i < assets.Length; i++)
        {
            GameObject go = assets[i] as GameObject;
            if (go == null || go.transform.parent != null) continue;
            Transform match = go.transform.Find(rootName);
            if (match != null) return match;
        }
        return null;
    }

    private static string GetCanonicalWeaponRootName(FilterSide side, int weaponType)
    {
        if (side == FilterSide.Left)
        {
            if (weaponType == 1) return "Dual_Pistol";
            if (weaponType == 2) return "Dual_Shotgun";
            return "Dual_Rifle";
        }
        if (weaponType == 1) return "Pistol_L";
        if (weaponType == 2) return "ShotGun_C";
        return "AK74";
    }

    private static string ResolveSourcePath(DualClipTask task)
    {
        if (!string.IsNullOrEmpty(task.PrimarySourcePath) && File.Exists(task.PrimarySourcePath))
        {
            return task.PrimarySourcePath;
        }
        if (!string.IsNullOrEmpty(task.FallbackSourcePath) && File.Exists(task.FallbackSourcePath))
        {
            return task.FallbackSourcePath;
        }
        return null;
    }

    private static bool MatchesSideFilter(string normalizedPath, FilterSide side)
    {
        bool isLeftArm = normalizedPath.Contains("shoulder_L.L");
        bool isRightArm = normalizedPath.Contains("shoulder_L.R");

        if (side == FilterSide.Left)
        {
            return isLeftArm && !isRightArm;
        }

        return isRightArm && !isLeftArm;
    }

    private static AnimationClip SelectBestArmatureClip(UnityEngine.Object[] assets)
    {
        if (assets == null) return null;

        AnimationClip best = null;
        int bestScore = -1;

        for (int i = 0; i < assets.Length; i++)
        {
            AnimationClip ac = assets[i] as AnimationClip;
            if (ac == null || ac.name.StartsWith("__preview__", StringComparison.Ordinal) || ac.length <= 0.001f)
            {
                continue;
            }

            int score = 0;
            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(ac);
            for (int j = 0; j < bindings.Length; j++)
            {
                EditorCurveBinding b = bindings[j];
                if (b.propertyName.Contains("Scale")) continue;
                score++;
                if (b.path.Contains("pose_controller") || b.path.Contains("hand_L") || b.path.Contains("shoulder_L"))
                {
                    score += 3;
                }
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = ac;
            }
        }

        return best;
    }
}
