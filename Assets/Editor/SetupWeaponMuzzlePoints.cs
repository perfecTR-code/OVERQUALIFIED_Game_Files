using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Sahnedeki 6 silah modelinin (Sağ ve Sol Pistol/Shotgun/Rifle) namlu ucuna otomatik olarak
/// MuzzlePoint objesi ekler. Var olan MuzzlePoint'lere ve kullanıcı ayarlarına dokunmaz.
/// </summary>
[InitializeOnLoad]
public static class SetupWeaponMuzzlePoints
{
    private const string SessionKey = "SetupWeaponMuzzlePoints_V1";

    static SetupWeaponMuzzlePoints()
    {
        if (!SessionState.GetBool(SessionKey, false))
        {
            SessionState.SetBool(SessionKey, true);
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    SetupInActiveSceneInternal(markDirtyOnlyIfChanged: true);
                }
                else
                {
                    SessionState.SetBool(SessionKey, false);
                }
            };
        }
    }

    [MenuItem("Tools/OVERQUALIFIED/Setup Weapon Muzzle Points")]
    public static void SetupInActiveScene()
    {
        SetupInActiveSceneInternal(markDirtyOnlyIfChanged: false);
    }

    private static void SetupInActiveSceneInternal(bool markDirtyOnlyIfChanged)
    {
        Player1 player = UnityEngine.Object.FindFirstObjectByType<Player1>();
        if (player == null)
        {
            if (!markDirtyOnlyIfChanged)
            {
                Debug.LogWarning("[SetupWeaponMuzzlePoints] Aktif sahnede Player1 bulunamadı.");
            }
            return;
        }

        Transform camTr = player.transform.Find("Camera");
        if (camTr == null && Camera.main != null)
        {
            camTr = Camera.main.transform;
        }
        if (camTr == null)
        {
            camTr = player.transform;
        }

        GameObject[] weapons =
        {
            player.Pistol,
            player.Shotgun,
            player.Rifle,
            player.Dual_Pistol,
            player.Dual_Shotgun,
            player.Dual_Rifle
        };

        int createdCount = 0;
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("[SetupWeaponMuzzlePoints] Namlu ucu (MuzzlePoint) taraması:");

        for (int i = 0; i < weapons.Length; i++)
        {
            GameObject wGo = weapons[i];
            if (wGo == null) continue;

            Transform mp = WeaponMuzzlePoint.EnsureMuzzlePoint(wGo, camTr, out bool createdNew);
            if (createdNew && mp != null)
            {
                Undo.RegisterCreatedObjectUndo(mp.gameObject, "Create MuzzlePoint on " + wGo.name);
                createdCount++;
            }

            if (mp != null)
            {
                sb.AppendLine($" - {wGo.name}/MuzzlePoint (yeni={createdNew}) localPos={mp.localPosition:F4} localRot={mp.localEulerAngles:F1}");
            }
        }

        if (createdCount > 0)
        {
            if (player.gameObject.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            }
            Debug.Log(sb.ToString());
        }
        else if (!markDirtyOnlyIfChanged)
        {
            Debug.Log(sb.ToString());
        }
    }
}
