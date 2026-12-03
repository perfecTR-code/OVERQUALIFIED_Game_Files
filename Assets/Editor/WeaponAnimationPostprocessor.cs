using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tracks weapon .fbx updates under Assets/Game/Animations/ and automatically
/// rebuilds only the matching *_Fixed.anim asset(s) while preserving GUIDs.
/// Eliminates manual SessionKey bumps for updated source animations.
/// </summary>
public class WeaponAnimationPostprocessor : AssetPostprocessor
{
    private static readonly HashSet<string> PendingFbxPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private static bool _scheduled = false;
    private static bool _isProcessing = false;

    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        if (_isProcessing || RebuildAllWeaponAnimations.IsManualRebuildRunning || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        bool queuedAny = false;
        if (importedAssets != null)
        {
            foreach (string path in importedAssets)
            {
                if (RebuildAllWeaponAnimations.IsTrackedFbx(path))
                {
                    if (PendingFbxPaths.Add(path.Replace('\\', '/')))
                    {
                        queuedAny = true;
                    }
                }
            }
        }

        if (queuedAny && !_scheduled)
        {
            _scheduled = true;
            EditorApplication.delayCall += ProcessPendingFbxRebuilds;
        }
    }

    private static void ProcessPendingFbxRebuilds()
    {
        _scheduled = false;

        if (_isProcessing || RebuildAllWeaponAnimations.IsManualRebuildRunning || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            if (PendingFbxPaths.Count > 0 && !_scheduled)
            {
                _scheduled = true;
                EditorApplication.delayCall += ProcessPendingFbxRebuilds;
            }
            return;
        }

        if (PendingFbxPaths.Count == 0)
            return;

        string[] batch = new string[PendingFbxPaths.Count];
        PendingFbxPaths.CopyTo(batch);
        PendingFbxPaths.Clear();

        var summaries = new List<string>(batch.Length);
        try
        {
            _isProcessing = true;
            foreach (string fbxPath in batch)
            {
                if (RebuildAllWeaponAnimations.TryRebuildSingleFbx(fbxPath, forceReimport: false, out string summary))
                {
                    summaries.Add(summary);
                }
            }

            if (summaries.Count > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log($"[WeaponAnimationPostprocessor] Auto-rebuilt {summaries.Count} clip(s):\n" + string.Join("\n", summaries));
            }
        }
        finally
        {
            _isProcessing = false;
        }
    }
}
