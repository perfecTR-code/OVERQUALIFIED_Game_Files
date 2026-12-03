using System;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor utility that creates persistent left-hand dual-wield weapon instances
/// (Dual_Pistol, Dual_Shotgun, Dual_Rifle) under hand_L.L and wires them to Player1.
/// Existing left-hand FPSWeaponSocket offsets are preserved so Inspector tuning is never overwritten.
/// </summary>
public static class SetupLeftHandDualWeapons
{
    [MenuItem("Tools/OVERQUALIFIED/Setup Left Hand Dual Weapons")]
    public static void SetupInActiveScene()
    {
        Player1 player = UnityEngine.Object.FindFirstObjectByType<Player1>();
        if (player == null)
        {
            Debug.LogError("[SetupLeftHandDualWeapons] Active scene does not contain a Player1 component.");
            return;
        }

        Transform searchRoot = player.transform;
        Transform camChild = player.transform.Find("Camera");
        Transform mirrorSpace = camChild;
        if (mirrorSpace == null && Camera.main != null)
        {
            mirrorSpace = Camera.main.transform;
        }
        if (mirrorSpace == null)
        {
            mirrorSpace = player.transform;
        }

        Transform handR = FindChildCaseInsensitive(searchRoot, "hand_L.R");
        Transform handL = FindChildCaseInsensitive(searchRoot, "hand_L.L");
        if (handR == null && Camera.main != null)
        {
            handR = FindChildCaseInsensitive(Camera.main.transform, "hand_L.R");
        }
        if (handL == null && Camera.main != null)
        {
            handL = FindChildCaseInsensitive(Camera.main.transform, "hand_L.L");
        }

        if (handR == null || handL == null)
        {
            Debug.LogError($"[SetupLeftHandDualWeapons] Could not find hand_L.R ({handR != null}) or hand_L.L ({handL != null}) under Player1.");
            return;
        }

        GameObject dualPistol = EnsureLeftHandWeapon("Dual_Pistol", player.Pistol, handR, handL, mirrorSpace, activeInEditMode: true);
        GameObject dualShotgun = EnsureLeftHandWeapon("Dual_Shotgun", player.Shotgun, handR, handL, mirrorSpace, activeInEditMode: false);
        GameObject dualRifle = EnsureLeftHandWeapon("Dual_Rifle", player.Rifle, handR, handL, mirrorSpace, activeInEditMode: false);

        Undo.RecordObject(player, "Assign Left Hand Dual Weapons");
        if (dualPistol != null) player.Dual_Pistol = dualPistol;
        if (dualShotgun != null) player.Dual_Shotgun = dualShotgun;
        if (dualRifle != null) player.Dual_Rifle = dualRifle;

        EditorUtility.SetDirty(player);
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        EditorSceneManager.SaveScene(player.gameObject.scene);

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("[SetupLeftHandDualWeapons] Completed left-hand weapon setup:");
        AppendWeaponSummary(sb, dualPistol);
        AppendWeaponSummary(sb, dualShotgun);
        AppendWeaponSummary(sb, dualRifle);
        Debug.Log(sb.ToString());
    }

    private static GameObject EnsureLeftHandWeapon(
        string targetName,
        GameObject rightSource,
        Transform handR,
        Transform handL,
        Transform mirrorSpace,
        bool activeInEditMode)
    {
        if (rightSource == null)
        {
            Debug.LogWarning($"[SetupLeftHandDualWeapons] Right-hand source for {targetName} is null on Player1; skipping.");
            return null;
        }

        Transform existing = null;
        for (int i = 0; i < handL.childCount; i++)
        {
            if (handL.GetChild(i).name == targetName)
            {
                existing = handL.GetChild(i);
                break;
            }
        }

        if (existing != null)
        {
            FPSWeaponSocket existingSocket = existing.GetComponent<FPSWeaponSocket>();
            if (existingSocket != null)
            {
                Undo.RecordObject(existingSocket, "Update " + targetName + " Socket");
                existingSocket.targetBoneName = "hand_L.L";
                existingSocket.DisableColliders();
                existingSocket.ApplyOffsets();
                CopyLayerRecursively(existing.gameObject, rightSource.layer);
                EditorUtility.SetDirty(existingSocket);
                EditorUtility.SetDirty(existing.gameObject);
                return existing.gameObject;
            }
        }

        GameObject clone = existing != null
            ? existing.gameObject
            : UnityEngine.Object.Instantiate(rightSource, handL, false);

        if (existing == null)
        {
            Undo.RegisterCreatedObjectUndo(clone, "Create " + targetName);
        }

        clone.name = targetName;

        WeaponMagazineReload[] magReloads = clone.GetComponentsInChildren<WeaponMagazineReload>(true);
        for (int i = 0; i < magReloads.Length; i++)
        {
            if (magReloads[i] != null)
            {
                UnityEngine.Object.DestroyImmediate(magReloads[i]);
            }
        }

        PistolSlide[] pistolSlides = clone.GetComponentsInChildren<PistolSlide>(true);
        for (int i = 0; i < pistolSlides.Length; i++)
        {
            if (pistolSlides[i] != null)
            {
                UnityEngine.Object.DestroyImmediate(pistolSlides[i]);
            }
        }

        FPSWeaponSocket srcSocket = rightSource.GetComponent<FPSWeaponSocket>();
        FPSWeaponSocket dstSocket = clone.GetComponent<FPSWeaponSocket>();
        if (dstSocket == null)
        {
            dstSocket = clone.AddComponent<FPSWeaponSocket>();
        }

        Vector3 srcPos = srcSocket != null ? srcSocket.positionOffset : rightSource.transform.localPosition;
        Vector3 srcEuler = srcSocket != null ? srcSocket.rotationOffset : rightSource.transform.localEulerAngles;
        Vector3 srcScale = srcSocket != null ? srcSocket.scaleOffset : rightSource.transform.localScale;
        if (srcScale == Vector3.zero)
        {
            srcScale = rightSource.transform.localScale;
        }

        ComputeMirroredOffsets(handR, handL, mirrorSpace, srcPos, srcEuler, out Vector3 leftPos, out Vector3 leftEuler);

        dstSocket.targetBoneName = "hand_L.L";
        dstSocket.positionOffset = leftPos;
        dstSocket.rotationOffset = leftEuler;
        dstSocket.scaleOffset = srcScale;
        dstSocket.ApplyOffsets();
        dstSocket.DisableColliders();

        CopyLayerRecursively(clone, rightSource.layer);
        clone.SetActive(activeInEditMode);

        EditorUtility.SetDirty(dstSocket);
        EditorUtility.SetDirty(clone);
        return clone;
    }

    private static void ComputeMirroredOffsets(
        Transform handR,
        Transform handL,
        Transform mirrorSpace,
        Vector3 srcPos,
        Vector3 srcEuler,
        out Vector3 leftPos,
        out Vector3 leftEuler)
    {
        Quaternion srcRot = Quaternion.Euler(srcEuler);
        leftPos = new Vector3(-srcPos.x, srcPos.y, srcPos.z);
        leftEuler = srcEuler;

        if (handR == null || handL == null || mirrorSpace == null)
        {
            return;
        }

        Matrix4x4 handRLocalToWorld = handR.localToWorldMatrix;
        Matrix4x4 handLWorldToLocal = handL.worldToLocalMatrix;

        Vector3 worldPosR = handRLocalToWorld.MultiplyPoint3x4(srcPos);
        Vector3 worldFwdR = handRLocalToWorld.MultiplyVector(srcRot * Vector3.forward).normalized;
        Vector3 worldUpR = handRLocalToWorld.MultiplyVector(srcRot * Vector3.up).normalized;

        Vector3 mPos = mirrorSpace.InverseTransformPoint(worldPosR);
        Vector3 mFwd = mirrorSpace.InverseTransformDirection(worldFwdR);
        Vector3 mUp = mirrorSpace.InverseTransformDirection(worldUpR);

        mPos.x = -mPos.x;
        mFwd.x = -mFwd.x;
        mUp.x = -mUp.x;

        Vector3 worldPosL = mirrorSpace.TransformPoint(mPos);
        Vector3 worldFwdL = mirrorSpace.TransformDirection(mFwd).normalized;
        Vector3 worldUpL = mirrorSpace.TransformDirection(mUp).normalized;

        leftPos = handLWorldToLocal.MultiplyPoint3x4(worldPosL);
        Vector3 localFwdL = handLWorldToLocal.MultiplyVector(worldFwdL).normalized;
        Vector3 localUpL = handLWorldToLocal.MultiplyVector(worldUpL).normalized;

        if (localFwdL.sqrMagnitude > 0.0001f && localUpL.sqrMagnitude > 0.0001f)
        {
            leftEuler = Quaternion.LookRotation(localFwdL, localUpL).eulerAngles;
        }
    }

    private static Transform FindChildCaseInsensitive(Transform root, string targetName)
    {
        if (root == null) return null;
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t != null && t.name.Equals(targetName, StringComparison.OrdinalIgnoreCase))
            {
                return t;
            }
        }
        return null;
    }

    private static void CopyLayerRecursively(GameObject root, int layer)
    {
        if (root == null) return;
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null)
            {
                all[i].gameObject.layer = layer;
            }
        }
    }

    private static void AppendWeaponSummary(StringBuilder sb, GameObject go)
    {
        if (go == null)
        {
            sb.AppendLine(" - (null)");
            return;
        }
        FPSWeaponSocket sock = go.GetComponent<FPSWeaponSocket>();
        string posStr = sock != null ? sock.positionOffset.ToString("F4") : go.transform.localPosition.ToString("F4");
        string rotStr = sock != null ? sock.rotationOffset.ToString("F2") : go.transform.localEulerAngles.ToString("F2");
        string sclStr = sock != null ? sock.scaleOffset.ToString("F4") : go.transform.localScale.ToString("F4");
        sb.AppendLine($" - {go.name} (active={go.activeSelf}) pos={posStr} rot={rotStr} scale={sclStr}");
    }
}
