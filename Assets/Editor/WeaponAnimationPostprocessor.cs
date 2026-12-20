using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tracks weapon .fbx updates under Assets/Game/Animations/ and automatically
/// rebuilds only the matching *_Fixed.anim asset(s) while preserving GUIDs.
/// Eliminates manual SessionKey bumps for updated source animations.
/// </summary>
[InitializeOnLoad]
public class WeaponAnimationPostprocessor : AssetPostprocessor
{
    private static readonly HashSet<string> PendingFbxPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> PendingDualPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private static bool _scheduled = false;
    private static bool _isProcessing = false;

    static WeaponAnimationPostprocessor()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorApplication.delayCall += QueueStaleAnimations;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            QueueStaleAnimations();
            ScheduleIfPending();
        }
    }

    private static void ScheduleIfPending()
    {
        if ((PendingFbxPaths.Count > 0 || PendingDualPaths.Count > 0) && !_scheduled)
        {
            _scheduled = true;
            EditorApplication.delayCall += ProcessPendingFbxRebuilds;
        }
    }

    private static void QueueStaleAnimations()
    {
        if (_isProcessing || RebuildAllWeaponAnimations.IsManualRebuildRunning || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        bool queuedAny = false;
        foreach (string fbx in RebuildAllWeaponAnimations.GetStaleFbxPaths())
        {
            if (PendingFbxPaths.Add(fbx)) queuedAny = true;
        }
        foreach (string dual in DualWieldAnimationBuilder.GetStaleTrackedSources())
        {
            if (PendingDualPaths.Add(dual)) queuedAny = true;
        }
        if (queuedAny)
        {
            ScheduleIfPending();
        }
    }

    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        if (_isProcessing || RebuildAllWeaponAnimations.IsManualRebuildRunning)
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
                if (DualWieldAnimationBuilder.IsTrackedSource(path))
                {
                    if (PendingDualPaths.Add(path.Replace('\\', '/')))
                    {
                        queuedAny = true;
                    }
                }
            }
        }

        if (queuedAny)
        {
            ScheduleIfPending();
        }
    }

    private static void ProcessPendingFbxRebuilds()
    {
        _scheduled = false;

        if (_isProcessing || RebuildAllWeaponAnimations.IsManualRebuildRunning || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (PendingFbxPaths.Count == 0 && PendingDualPaths.Count == 0)
            return;

        string[] batch = new string[PendingFbxPaths.Count];
        PendingFbxPaths.CopyTo(batch);
        PendingFbxPaths.Clear();

        string[] dualBatch = new string[PendingDualPaths.Count];
        PendingDualPaths.CopyTo(dualBatch);
        PendingDualPaths.Clear();

        var summaries = new List<string>(batch.Length + dualBatch.Length);
        try
        {
            _isProcessing = true;
            foreach (string fbxPath in batch)
            {
                if (RebuildAllWeaponAnimations.TryRebuildSingleFbx(fbxPath, forceReimport: true, out string summary))
                {
                    summaries.Add(summary);
                }
            }
            foreach (string dualPath in dualBatch)
            {
                if (DualWieldAnimationBuilder.TryRebuildSingleSource(dualPath, forceReimport: true, out string summary))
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
