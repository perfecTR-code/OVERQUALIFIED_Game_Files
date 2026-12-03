using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Tek tıkla (Tools -> OVERQUALIFIED -> Setup SWAT Enemies) eklenen
/// "Low Poly Character Series 1_SWAT" polis assetlerini URP'ye dönüştürür,
/// Humanoid Animator Controller kurar, 3 arketip Enemy prefab'ı üretir
/// (Rusher, Shooter, Skirmisher) ve aktif sahneye test timi + NavMesh yerleştirir.
/// </summary>
public static class SetupSwatEnemies
{
    private const string SwatRootFolder = "Assets/Low Poly Character Series 1_SWAT";
    private const string SwatFbxPath = SwatRootFolder + "/Models/Characters/Character_SWAT_A.fbx";

    private const string SwatCharMatPath = "Assets/_AssetPacks/Low Poly Pistol Weapon Pack 3/Materials/Low Poly Character.mat";
    private const string SwatLensMatPath = "Assets/_AssetPacks/Low Poly Pistol Weapon Pack 3/Materials/Low Poly Character Lens.mat";
    private const string SwatIconMatPath = "Assets/_AssetPacks/Low Poly Pistol Weapon Pack 3/Materials/Low Poly Character Icon.mat";
    private const string SwatWeaponMatPath = "Assets/_AssetPacks/Low Poly Pistol Weapon Pack 3/Materials/Low Poly Weapon.mat";

    private const string SwatRusherVisualPath = SwatRootFolder + "/Prefabs/Characters/Character_SWAT_A_3.prefab";
    private const string SwatShooterVisualPath = SwatRootFolder + "/Prefabs/Characters/Character_SWAT_A_2.prefab";
    private const string SwatSkirmisherVisualPath = SwatRootFolder + "/Prefabs/Characters/Character_SWAT_A_4.prefab";

    private const string RifleWeaponPrefabPath = SwatRootFolder + "/Prefabs/Weapons/AR_W_Black.prefab";
    private const string SmgWeaponPrefabPath = SwatRootFolder + "/Prefabs/Weapons/SMG_Q.prefab";

    private const string SwatAnimDir = "Assets/Game/Animations/SWAT";
    private const string UpperBodyMaskPath = SwatAnimDir + "/SWAT_UpperBody.mask";

    private const string AnimNeutralIdle = SwatAnimDir + "/SWAT_Neutral_Idle.fbx";
    private const string AnimRifleAimIdle = SwatAnimDir + "/SWAT_Rifle_Aiming_Idle.fbx";
    private const string AnimRunForward = SwatAnimDir + "/SWAT_Run_Forward.fbx";
    private const string AnimRunBackward = SwatAnimDir + "/SWAT_Run_Backward.fbx";
    private const string AnimRunLeft = SwatAnimDir + "/SWAT_Run_Left.fbx";
    private const string AnimRunRight = SwatAnimDir + "/SWAT_Run_Right.fbx";
    private const string AnimWalkForward = SwatAnimDir + "/SWAT_Walk_Forward.fbx";
    private const string AnimWalkBackward = SwatAnimDir + "/SWAT_Walk_Backward.fbx";
    private const string AnimWalkLeft = SwatAnimDir + "/SWAT_Walk_Left.fbx";
    private const string AnimWalkRight = SwatAnimDir + "/SWAT_Walk_Right.fbx";
    private const string AnimWalkStart = SwatAnimDir + "/SWAT_Walk_Start.fbx";
    private const string AnimWalkStop = SwatAnimDir + "/SWAT_Walk_Stop.fbx";
    private const string AnimWalkStartBack = SwatAnimDir + "/SWAT_Walk_Start_Back.fbx";
    private const string AnimFiringRifle = SwatAnimDir + "/SWAT_Firing_Rifle.fbx";
    private const string AnimMeleePunch = SwatAnimDir + "/SWAT_Melee_Punch.fbx";
    private const string AnimHitStanding = SwatAnimDir + "/SWAT_Hit_Standing.fbx";
    private const string AnimHitWalking = SwatAnimDir + "/SWAT_Hit_Walking.fbx";
    private const string AnimHitRunning = SwatAnimDir + "/SWAT_Hit_Running.fbx";
    private const string AnimShoulderFall = SwatAnimDir + "/SWAT_Shoulder_Hit_Fall.fbx";
    private const string AnimLegTrip = SwatAnimDir + "/SWAT_Hit_Legs_Trip.fbx";
    private const string AnimGroinDie = SwatAnimDir + "/SWAT_Kick_Groin_Die.fbx";
    private const string AnimDeathFront = SwatAnimDir + "/SWAT_Death_Front_Headshot.fbx";
    private const string AnimDeathBack = SwatAnimDir + "/SWAT_Death_Back_Headshot.fbx";
    private const string AnimDeathWalk = SwatAnimDir + "/SWAT_Death_Walking.fbx";
    private const string AnimStandUpA = SwatAnimDir + "/SWAT_StandUp_A.fbx";
    private const string AnimStandUpB = SwatAnimDir + "/SWAT_StandUp_B.fbx";
    private const string AnimStandUpC = SwatAnimDir + "/SWAT_StandUp_C.fbx";

    private const string ControllerPath = "Assets/Game/Animations/SWAT_Enemy.controller";
    private const string TelegraphMatPath = "Assets/Game/Materials/SWAT_TelegraphGlow.mat";
    private const string EnemiesResourcesDir = "Assets/Resources/Enemies";
    private const float SwatRootScale = 1.6894f;

    private static readonly Vector3 ShooterWeaponPosOffset = new Vector3(0.0001f, 0.0006f, -0.0006f);
    private static readonly Vector3 ShooterWeaponRotOffset = new Vector3(270.7f, 0f, -90f);
    private static readonly Vector3 ShooterWeaponScaleOffset = new Vector3(0.007f, 0.007f, 0.007f);

    private static readonly Vector3 SkirmisherWeaponPosOffset = new Vector3(-0.0001f, 0.001f, -0.0007f);
    private static readonly Vector3 SkirmisherWeaponRotOffset = new Vector3(-90.1f, 0f, -90f);
    private static readonly Vector3 SkirmisherWeaponScaleOffset = new Vector3(0.009f, 0.009f, 0.0095f);

    private static readonly Vector3 CanonicalMuzzlePosOffset = new Vector3(0f, 0.08f, 0.55f);
    private const string SwatWeaponCalibPrefsPrefix = "OVERQUALIFIED_SwatWeaponCalib_v1_";

    private static void ApplyCanonicalWeaponSocketOffsets(EnemyWeaponSocket sock, EnemyArchetype archetype, Transform fireMuzzle)
    {
        if (sock == null) return;

        sock.targetBoneName = "Hand_R";
        sock.editWithSceneGizmo = false;

        if (archetype == EnemyArchetype.Skirmisher)
        {
            sock.positionOffset = SkirmisherWeaponPosOffset;
            sock.rotationOffset = SkirmisherWeaponRotOffset;
            sock.scaleOffset = SkirmisherWeaponScaleOffset;
        }
        else
        {
            sock.positionOffset = ShooterWeaponPosOffset;
            sock.rotationOffset = ShooterWeaponRotOffset;
            sock.scaleOffset = ShooterWeaponScaleOffset;
        }

        sock.fireMuzzle = fireMuzzle;
        sock.lockMuzzleToWeapon = (fireMuzzle != null && fireMuzzle.parent == sock.transform);
        sock.muzzlePositionOffset = CanonicalMuzzlePosOffset;
        sock.muzzleRotationOffset = Vector3.zero;
        sock.drawMuzzleGizmo = true;
        sock.ApplyOffsets();
    }

    private static void StripSmgStockIfPresent(Transform weaponTr)
    {
        if (weaponTr == null) return;
        Transform stockA = FindBoneRecursive(weaponTr, "SMG_Q_Stock");
        if (stockA != null) Object.DestroyImmediate(stockA.gameObject);
        Transform stockB = FindBoneRecursive(weaponTr, "SMG_Q_Stock_Part");
        if (stockB != null) Object.DestroyImmediate(stockB.gameObject);
    }

    private static void ClearSavedWeaponCalibrationPlayerPrefs()
    {
        PlayerPrefs.DeleteKey(SwatWeaponCalibPrefsPrefix + EnemyArchetype.Shooter);
        PlayerPrefs.DeleteKey(SwatWeaponCalibPrefsPrefix + EnemyArchetype.Skirmisher);
        PlayerPrefs.DeleteKey(SwatWeaponCalibPrefsPrefix + EnemyArchetype.Rusher);
        PlayerPrefs.Save();
    }

    private static int SyncSceneSwatWeaponSockets()
    {
        Scene activeScene = EditorSceneManager.GetActiveScene();
        if (!activeScene.IsValid()) return 0;

        int synced = 0;
        EnemyAI[] enemies = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyAI ai = enemies[i];
            if (ai == null) continue;
            if (ai.archetype != EnemyArchetype.Shooter && ai.archetype != EnemyArchetype.Skirmisher) continue;

            EnemyVisualBridge visual = ai.GetComponent<EnemyVisualBridge>();
            if (visual == null) continue;
            if (!visual.TryFindHandAndWeapon(out _, out Transform weaponTr) || weaponTr == null) continue;

            EnemyWeaponSocket sock = weaponTr.GetComponent<EnemyWeaponSocket>();
            if (sock == null) continue;

            if (PrefabUtility.IsPartOfPrefabInstance(sock))
            {
                PrefabUtility.RevertObjectOverride(sock, InteractionMode.AutomatedAction);
                if (PrefabUtility.IsPartOfPrefabInstance(weaponTr))
                {
                    PrefabUtility.RevertObjectOverride(weaponTr, InteractionMode.AutomatedAction);
                }
                if (ai.fireMuzzle != null && PrefabUtility.IsPartOfPrefabInstance(ai.fireMuzzle))
                {
                    PrefabUtility.RevertObjectOverride(ai.fireMuzzle, InteractionMode.AutomatedAction);
                }
                sock.ApplyOffsets();
            }
            else
            {
                ApplyCanonicalWeaponSocketOffsets(sock, ai.archetype, ai.fireMuzzle);
                EditorUtility.SetDirty(sock);
                EditorUtility.SetDirty(weaponTr);
            }

            synced++;
        }

        if (synced > 0)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
        }
        return synced;
    }

    [MenuItem("Tools/OVERQUALIFIED/Attach Weapon Sockets to SWAT Prefabs")]
    public static void AttachWeaponSocketsToExistingSwatPrefabs()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Play Mode Aktif", "Lütfen önce Play Mode'dan çık.", "Tamam");
            return;
        }

        var targets = new (string path, EnemyArchetype archetype)[]
        {
            (EnemiesResourcesDir + "/SWAT_Shooter.prefab", EnemyArchetype.Shooter),
            (EnemiesResourcesDir + "/SWAT_Skirmisher.prefab", EnemyArchetype.Skirmisher)
        };

        int updated = 0;
        for (int i = 0; i < targets.Length; i++)
        {
            string path = targets[i].path;
            EnemyArchetype archetype = targets[i].archetype;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) continue;

            try
            {
                root.transform.localScale = Vector3.one * SwatRootScale;

                EnemyAI ai = root.GetComponent<EnemyAI>();
                EnemyVisualBridge visual = root.GetComponent<EnemyVisualBridge>();
                Transform weaponTr = null;
                if (visual != null)
                {
                    visual.TryFindHandAndWeapon(out _, out weaponTr);
                }

                if (weaponTr != null)
                {
                    if (archetype == EnemyArchetype.Skirmisher)
                    {
                        StripSmgStockIfPresent(weaponTr);
                    }

                    Transform fireMuzzle = ai != null ? ai.fireMuzzle : null;
                    if (fireMuzzle != null && fireMuzzle.parent != weaponTr)
                    {
                        fireMuzzle.SetParent(weaponTr, false);
                    }

                    EnemyWeaponSocket sock = weaponTr.GetComponent<EnemyWeaponSocket>();
                    if (sock == null) sock = weaponTr.gameObject.AddComponent<EnemyWeaponSocket>();
                    ApplyCanonicalWeaponSocketOffsets(sock, archetype, fireMuzzle);

                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    updated++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        ClearSavedWeaponCalibrationPlayerPrefs();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        int sceneSynced = SyncSceneSwatWeaponSockets();
        Debug.Log($"[SetupSwatEnemies] {updated} silahlı SWAT prefab'ı ve sahnedeki {sceneSynced} SWAT botu güncel ekran görüntüsü Weapon Socket değerleriyle güncellendi.");
    }

    [MenuItem("Tools/OVERQUALIFIED/Re-Place SWAT Squad in Scene (Current Prefabs)")]
    public static void RePlaceSwatSquadInScene()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Play Mode Aktif", "Lütfen önce Play Mode'dan çık.", "Tamam");
            return;
        }

        AttachWeaponSocketsToExistingSwatPrefabs();

        GameObject rusherPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemiesResourcesDir + "/SWAT_Rusher.prefab");
        GameObject shooterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemiesResourcesDir + "/SWAT_Shooter.prefab");
        GameObject skirmisherPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemiesResourcesDir + "/SWAT_Skirmisher.prefab");

        int placed = PlaceTestSquadAndBakeNavMesh(rusherPrefab, shooterPrefab, skirmisherPrefab);
        Debug.Log($"[SetupSwatEnemies] Sahneye {placed} SWAT botu güncel Weapon Socket ve boyutlarla yeniden yerleştirildi. Ctrl+S ile sahneyi kaydedebilirsin.");
    }

    [MenuItem("Tools/OVERQUALIFIED/Setup SWAT Enemies (URP + Prefabs + Scene)")]
    public static void RunFullSetup()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Play Mode Aktif",
                "SWAT düşman kurulumunu çalıştırmak için lütfen önce Play Mode'dan çık.",
                "Tamam");
            return;
        }

        int upgradedMats = UpgradeSwatMaterialsToURP();
        EnsureSwatHumanoidRig();

        Avatar swatAvatar = LoadAvatarFromFbx(SwatFbxPath);
        if (swatAvatar == null)
        {
            Debug.LogError($"[SetupSwatEnemies] Humanoid Avatar bulunamadı: {SwatFbxPath}");
            return;
        }

        int configuredAnims = ConfigureAllSwatAnimationImports(swatAvatar);
        DetectStandUpClips(swatAvatar, out AnimationClip faceUpClip, out AnimationClip faceDownClip);
        AvatarMask upperBodyMask = BuildUpperBodyAvatarMask();
        AnimatorController controller = BuildSwatAnimatorController(faceUpClip, faceDownClip, upperBodyMask);
        Material telegraphMat = GetOrCreateTelegraphMaterial();

        EnsureFolder("Assets/Resources");
        EnsureFolder(EnemiesResourcesDir);

        BuildSwatAnimationLibrary(controller, faceUpClip, faceDownClip);
        BuildSwatBloodVfxConfig();

        GameObject rusherPrefab = BuildSwatEnemyPrefab(
            "SWAT_Rusher",
            SwatRusherVisualPath,
            weaponPrefabPath: null,
            EnemyArchetype.Rusher,
            swatAvatar,
            controller,
            telegraphMat);

        GameObject shooterPrefab = BuildSwatEnemyPrefab(
            "SWAT_Shooter",
            SwatShooterVisualPath,
            RifleWeaponPrefabPath,
            EnemyArchetype.Shooter,
            swatAvatar,
            controller,
            telegraphMat);

        GameObject skirmisherPrefab = BuildSwatEnemyPrefab(
            "SWAT_Skirmisher",
            SwatSkirmisherVisualPath,
            SmgWeaponPrefabPath,
            EnemyArchetype.Skirmisher,
            swatAvatar,
            controller,
            telegraphMat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ClearSavedWeaponCalibrationPlayerPrefs();

        int placedCount = PlaceTestSquadAndBakeNavMesh(rusherPrefab, shooterPrefab, skirmisherPrefab);

        Debug.Log(
            $"[SetupSwatEnemies] Tamamlandı! {upgradedMats} materyal URP Lit'e geçirildi, {configuredAnims} Mixamo animasyonu Humanoid yapılandırıldı, " +
            $"11 kemikli Ragdoll + 2 Katmanlı Animator + 3 SWAT prefabı ({EnemiesResourcesDir}) üretildi ve sahneye {placedCount} SWAT + NavMesh kuruldu. " +
            "Ctrl+S ile sahneyi kaydedip Play'e basabilirsin.");
    }

    private static int UpgradeSwatMaterialsToURP()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            Debug.LogWarning("[SetupSwatEnemies] 'Universal Render Pipeline/Lit' shader bulunamadı.");
            return 0;
        }

        int count = 0;
        if (ConvertMaterialToURPLit(SwatCharMatPath, urpLit, transparent: false)) count++;
        if (ConvertMaterialToURPLit(SwatLensMatPath, urpLit, transparent: true)) count++;
        if (ConvertMaterialToURPLit(SwatIconMatPath, urpLit, transparent: false)) count++;
        if (ConvertMaterialToURPLit(SwatWeaponMatPath, urpLit, transparent: false)) count++;
        return count;
    }

    private static bool ConvertMaterialToURPLit(string matPath, Shader urpLit, bool transparent)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null || mat.shader == urpLit) return false;

        Texture mainTex = mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null
            ? mat.GetTexture("_BaseMap")
            : (mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null);

        Color baseCol = mat.HasProperty("_BaseColor") && mat.shader == urpLit
            ? mat.GetColor("_BaseColor")
            : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white);

        float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
        float smoothness = mat.HasProperty("_Smoothness") && mat.shader == urpLit
            ? mat.GetFloat("_Smoothness")
            : (mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") * 0.45f : 0.25f);

        mat.shader = urpLit;

        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseCol);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

        if (transparent)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        else
        {
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetFloat("_ZWrite", 1f);
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = -1;
        }

        EditorUtility.SetDirty(mat);
        return true;
    }

    private static void EnsureSwatHumanoidRig()
    {
        ModelImporter importer = AssetImporter.GetAtPath(SwatFbxPath) as ModelImporter;
        if (importer != null && importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
        }
    }

    private static int ConfigureAllSwatAnimationImports(Avatar swatAvatar)
    {
        EnsureFolder("Assets/Game");
        EnsureFolder("Assets/Game/Animations");
        EnsureFolder(SwatAnimDir);

        var animSpecs = new (string path, bool loop)[]
        {
            (AnimNeutralIdle, true),
            (AnimRifleAimIdle, true),
            (AnimRunForward, true),
            (AnimRunBackward, true),
            (AnimRunLeft, true),
            (AnimRunRight, true),
            (AnimWalkForward, true),
            (AnimWalkBackward, true),
            (AnimWalkLeft, true),
            (AnimWalkRight, true),
            (AnimWalkStart, false),
            (AnimWalkStop, false),
            (AnimWalkStartBack, false),
            (AnimFiringRifle, true),
            (AnimMeleePunch, false),
            (AnimHitStanding, false),
            (AnimHitWalking, false),
            (AnimHitRunning, false),
            (AnimShoulderFall, false),
            (AnimLegTrip, false),
            (AnimGroinDie, false),
            (AnimDeathFront, false),
            (AnimDeathBack, false),
            (AnimDeathWalk, false),
            (AnimStandUpA, false),
            (AnimStandUpB, false),
            (AnimStandUpC, false)
        };

        int updated = 0;
        foreach (var spec in animSpecs)
        {
            if (ConfigureSingleAnimationImport(spec.path, swatAvatar, spec.loop))
            {
                updated++;
            }
        }
        return updated;
    }

    private static bool ConfigureSingleAnimationImport(string assetPath, Avatar swatAvatar, bool loopTime)
    {
        ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[SetupSwatEnemies] Animasyon FBX bulunamadı: {assetPath}");
            return false;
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

        string cleanName = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        if (clips != null && clips.Length > 0)
        {
            for (int i = 0; i < clips.Length; i++)
            {
                ModelImporterClipAnimation c = clips[i];
                string expectedName = clips.Length == 1 ? cleanName : $"{cleanName}_{i}";
                if (c.name != expectedName || c.loopTime != loopTime || !c.lockRootRotation || !c.lockRootHeightY || !c.lockRootPositionXZ || !c.keepOriginalOrientation || c.keepOriginalPositionY || !c.heightFromFeet || !c.keepOriginalPositionXZ)
                {
                    c.name = expectedName;
                    c.loopTime = loopTime;
                    c.loopPose = loopTime;
                    c.lockRootRotation = true;
                    c.lockRootHeightY = true;
                    c.lockRootPositionXZ = true;
                    c.keepOriginalOrientation = true;
                    c.keepOriginalPositionY = false;
                    c.heightFromFeet = true;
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

        return changed;
    }

    private static void DetectStandUpClips(Avatar swatAvatar, out AnimationClip faceUpClip, out AnimationClip faceDownClip)
    {
        AnimationClip clipA = LoadClipFromFbx(AnimStandUpA);
        AnimationClip clipB = LoadClipFromFbx(AnimStandUpB);
        AnimationClip clipC = LoadClipFromFbx(AnimStandUpC);

        faceUpClip = clipA != null ? clipA : (clipB != null ? clipB : clipC);
        faceDownClip = clipB != null ? clipB : (clipC != null ? clipC : clipA);

        GameObject visualSource = AssetDatabase.LoadAssetAtPath<GameObject>(SwatShooterVisualPath);
        if (visualSource == null) return;

        GameObject temp = Object.Instantiate(visualSource);
        try
        {
            temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            temp.transform.localScale = Vector3.one;

            Animator anim = temp.GetComponent<Animator>();
            if (anim == null) anim = temp.AddComponent<Animator>();
            anim.avatar = swatAvatar;
            Transform hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            if (hips == null) hips = FindBoneRecursive(temp.transform, "Hips");
            if (hips == null) return;

            Vector3 hipsLocalFront = hips.InverseTransformDirection(temp.transform.forward).normalized;

            var candidates = new (string name, AnimationClip clip)[]
            {
                ("StandUp_A (Standing Up)", clipA),
                ("StandUp_B (Stand Up)", clipB),
                ("StandUp_C (Stand Up alternate)", clipC)
            };

            float bestUp = float.MinValue;
            float bestDown = float.MaxValue;
            AnimationClip upPick = null;
            AnimationClip downPick = null;

            foreach (var item in candidates)
            {
                if (item.clip == null) continue;
                temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                item.clip.SampleAnimation(temp, Mathf.Min(0.03f, item.clip.length * 0.1f));
                float frontY = hips.TransformDirection(hipsLocalFront).y;
                Debug.Log($"[SetupSwatEnemies] StandUp tespiti: {item.name} -> hipsFrontY={frontY:F3}");

                if (frontY > bestUp)
                {
                    bestUp = frontY;
                    upPick = item.clip;
                }
                if (frontY < bestDown)
                {
                    bestDown = frontY;
                    downPick = item.clip;
                }
            }

            if (upPick != null) faceUpClip = upPick;
            if (downPick != null && downPick != faceUpClip)
            {
                faceDownClip = downPick;
            }
            else if (upPick != null)
            {
                foreach (var item in candidates)
                {
                    if (item.clip != null && item.clip != faceUpClip)
                    {
                        faceDownClip = item.clip;
                        break;
                    }
                }
            }

            Debug.Log($"[SetupSwatEnemies] Seçilen Kalkma Animasyonları -> Sırt Üstü (FaceUp): {faceUpClip?.name} | Yüz Üstü (FaceDown): {faceDownClip?.name}");

            AnimationClip idleClip = LoadClipFromFbx(AnimNeutralIdle);
            if (idleClip != null)
            {
                temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                idleClip.SampleAnimation(temp, Mathf.Min(0.1f, idleClip.length * 0.25f));
                Transform footL = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                Transform footR = anim.GetBoneTransform(HumanBodyBones.RightFoot);
                float footLY = footL != null ? footL.position.y : 0f;
                float footRY = footR != null ? footR.position.y : 0f;
                Debug.Log($"[SetupSwatEnemies] Idle yükseklik testi -> HipsY={hips.position.y:F3}m, FootLY={footLY:F3}m, FootRY={footRY:F3}m");
            }
        }
        finally
        {
            Object.DestroyImmediate(temp);
        }
    }

    private static AvatarMask BuildUpperBodyAvatarMask()
    {
        if (AssetDatabase.LoadAssetAtPath<AvatarMask>(UpperBodyMaskPath) != null)
        {
            AssetDatabase.DeleteAsset(UpperBodyMaskPath);
        }

        AvatarMask mask = new AvatarMask();
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Root, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFootIK, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFootIK, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftHandIK, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightHandIK, true);

        AssetDatabase.CreateAsset(mask, UpperBodyMaskPath);
        EditorUtility.SetDirty(mask);
        return mask;
    }

    private static AnimatorController BuildSwatAnimatorController(
        AnimationClip faceUpClip,
        AnimationClip faceDownClip,
        AvatarMask upperBodyMask)
    {
        EnsureFolder("Assets/Game");
        EnsureFolder("Assets/Game/Animations");

        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath) != null)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
        controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Strafe", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsArmed", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsAiming", AnimatorControllerParameterType.Bool);
        controller.AddParameter("InSpecialState", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("MeleeAttack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("HitStyle", AnimatorControllerParameterType.Int);
        controller.AddParameter("ShoulderFall", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("LegTrip", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("GroinHit", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("GetUpFaceUp", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("GetUpFaceDown", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("DeathType", AnimatorControllerParameterType.Int);
        controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
        AddFloatParam(controller, "LocomotionSpeed", 1.0f);
        AddFloatParam(controller, "AttackAnimSpeed", 1.0f);
        AddFloatParam(controller, "HitAnimSpeed", 1.0f);
        AddFloatParam(controller, "FallAnimSpeed", 1.0f);
        AddFloatParam(controller, "GetUpAnimSpeed", 1.0f);

        // === KATMAN 0: BASE LAYER (2D LOCOMOTION + FULL BODY DURUMLAR) ===
        AnimatorStateMachine baseSm = controller.layers[0].stateMachine;

        AnimatorState locoState = controller.CreateBlendTreeInController("Locomotion2D", out BlendTree locoTree, 0);
        locoState.speedParameterActive = true;
        locoState.speedParameter = "LocomotionSpeed";
        locoTree.blendType = BlendTreeType.FreeformDirectional2D;
        locoTree.blendParameter = "MoveX";
        locoTree.blendParameterY = "MoveY";

        locoTree.AddChild(LoadClipFromFbx(AnimNeutralIdle), new Vector2(0f, 0f));
        locoTree.AddChild(LoadClipFromFbx(AnimWalkForward), new Vector2(0f, 0.5f));
        locoTree.AddChild(LoadClipFromFbx(AnimWalkBackward), new Vector2(0f, -0.5f));
        locoTree.AddChild(LoadClipFromFbx(AnimWalkLeft), new Vector2(-0.5f, 0f));
        locoTree.AddChild(LoadClipFromFbx(AnimWalkRight), new Vector2(0.5f, 0f));
        locoTree.AddChild(LoadClipFromFbx(AnimRunForward), new Vector2(0f, 1.0f));
        locoTree.AddChild(LoadClipFromFbx(AnimRunBackward), new Vector2(0f, -1.0f));
        locoTree.AddChild(LoadClipFromFbx(AnimRunLeft), new Vector2(-1.0f, 0f));
        locoTree.AddChild(LoadClipFromFbx(AnimRunRight), new Vector2(1.0f, 0f));
        baseSm.defaultState = locoState;

        AnimatorState shoulderFallState = baseSm.AddState("ShoulderFall");
        shoulderFallState.motion = LoadClipFromFbx(AnimShoulderFall);
        shoulderFallState.speedParameterActive = true;
        shoulderFallState.speedParameter = "FallAnimSpeed";

        AnimatorState legTripState = baseSm.AddState("LegTrip");
        legTripState.motion = LoadClipFromFbx(AnimLegTrip);
        legTripState.speedParameterActive = true;
        legTripState.speedParameter = "FallAnimSpeed";

        AnimatorState groinHitState = baseSm.AddState("GroinHit");
        groinHitState.motion = LoadClipFromFbx(AnimGroinDie);
        groinHitState.speedParameterActive = true;
        groinHitState.speedParameter = "FallAnimSpeed";

        AnimatorState getUpFaceUpState = baseSm.AddState("GetUpFaceUp");
        getUpFaceUpState.motion = faceUpClip;
        getUpFaceUpState.speedParameterActive = true;
        getUpFaceUpState.speedParameter = "GetUpAnimSpeed";

        AnimatorState getUpFaceDownState = baseSm.AddState("GetUpFaceDown");
        getUpFaceDownState.motion = faceDownClip;
        getUpFaceDownState.speedParameterActive = true;
        getUpFaceDownState.speedParameter = "GetUpAnimSpeed";

        AnimatorState deathFrontState = baseSm.AddState("DeathFront");
        deathFrontState.motion = LoadClipFromFbx(AnimDeathFront);

        AnimatorState deathBackState = baseSm.AddState("DeathBack");
        deathBackState.motion = LoadClipFromFbx(AnimDeathBack);

        AnimatorState deathWalkState = baseSm.AddState("DeathWalk");
        deathWalkState.motion = LoadClipFromFbx(AnimDeathWalk);

        AnimatorState deathGroinState = baseSm.AddState("DeathGroin");
        deathGroinState.motion = LoadClipFromFbx(AnimGroinDie);

        AddAnyStateTrigger(baseSm, shoulderFallState, "ShoulderFall", 0.08f);
        AddAnyStateTrigger(baseSm, legTripState, "LegTrip", 0.08f);
        AddAnyStateTrigger(baseSm, groinHitState, "GroinHit", 0.08f);
        AddAnyStateTrigger(baseSm, getUpFaceUpState, "GetUpFaceUp", 0.05f);
        AddAnyStateTrigger(baseSm, getUpFaceDownState, "GetUpFaceDown", 0.05f);

        AddExitTransition(shoulderFallState, locoState, 0.90f, 0.20f);
        AddExitTransition(legTripState, locoState, 0.90f, 0.20f);
        AddExitTransition(groinHitState, locoState, 0.90f, 0.20f);
        AddExitTransition(getUpFaceUpState, locoState, 0.92f, 0.18f);
        AddExitTransition(getUpFaceDownState, locoState, 0.92f, 0.18f);

        AddDeathTransition(baseSm, deathFrontState, 0);
        AddDeathTransition(baseSm, deathBackState, 1);
        AddDeathTransition(baseSm, deathWalkState, 2);
        AddDeathTransition(baseSm, deathGroinState, 3);

        // === KATMAN 1: UPPER BODY LAYER (SİLAH NİŞAN / ATEŞ / YAKIN SALDIRI / HIT) ===
        controller.AddLayer("UpperBody");
        AnimatorControllerLayer[] layers = controller.layers;
        layers[1].avatarMask = upperBodyMask;
        layers[1].defaultWeight = 1f;
        layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
        controller.layers = layers;

        AnimatorStateMachine upperSm = controller.layers[1].stateMachine;

        AnimatorState emptyState = upperSm.AddState("Empty");
        emptyState.motion = null;
        upperSm.defaultState = emptyState;

        AnimatorState rifleAimState = upperSm.AddState("RifleAim");
        rifleAimState.motion = LoadClipFromFbx(AnimRifleAimIdle);

        AnimatorState meleePunchState = upperSm.AddState("MeleePunch");
        meleePunchState.motion = LoadClipFromFbx(AnimMeleePunch);
        meleePunchState.speedParameterActive = true;
        meleePunchState.speedParameter = "AttackAnimSpeed";

        AnimatorState hitStandingState = upperSm.AddState("HitStanding");
        hitStandingState.motion = LoadClipFromFbx(AnimHitStanding);
        hitStandingState.speedParameterActive = true;
        hitStandingState.speedParameter = "HitAnimSpeed";

        AnimatorState hitWalkingState = upperSm.AddState("HitWalking");
        hitWalkingState.motion = LoadClipFromFbx(AnimHitWalking);
        hitWalkingState.speedParameterActive = true;
        hitWalkingState.speedParameter = "HitAnimSpeed";

        AnimatorState hitRunningState = upperSm.AddState("HitRunning");
        hitRunningState.motion = LoadClipFromFbx(AnimHitRunning);
        hitRunningState.speedParameterActive = true;
        hitRunningState.speedParameter = "HitAnimSpeed";

        AnimatorStateTransition toArmed = emptyState.AddTransition(rifleAimState);
        toArmed.hasExitTime = false;
        toArmed.hasFixedDuration = true;
        toArmed.duration = 0.14f;
        toArmed.AddCondition(AnimatorConditionMode.If, 0f, "IsArmed");

        AnimatorStateTransition toUnarmed = rifleAimState.AddTransition(emptyState);
        toUnarmed.hasExitTime = false;
        toUnarmed.hasFixedDuration = true;
        toUnarmed.duration = 0.14f;
        toUnarmed.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsArmed");

        AnimatorStateTransition meleeTrans = upperSm.AddAnyStateTransition(meleePunchState);
        meleeTrans.hasExitTime = false;
        meleeTrans.hasFixedDuration = true;
        meleeTrans.duration = 0.05f;
        meleeTrans.canTransitionToSelf = true;
        meleeTrans.AddCondition(AnimatorConditionMode.If, 0f, "MeleeAttack");
        meleeTrans.AddCondition(AnimatorConditionMode.IfNot, 0f, "InSpecialState");

        AddExitTransitionWithBool(meleePunchState, rifleAimState, 0.85f, 0.12f, "IsArmed", true);
        AddExitTransitionWithBool(meleePunchState, emptyState, 0.85f, 0.12f, "IsArmed", false);

        AddHitTransition(upperSm, hitStandingState, 0, rifleAimState, emptyState);
        AddHitTransition(upperSm, hitWalkingState, 1, rifleAimState, emptyState);
        AddHitTransition(upperSm, hitRunningState, 2, rifleAimState, emptyState);

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AddFloatParam(AnimatorController controller, string name, float defaultValue)
    {
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = name,
            type = AnimatorControllerParameterType.Float,
            defaultFloat = defaultValue
        });
    }

    private static void BuildSwatAnimationLibrary(AnimatorController controller, AnimationClip faceUpClip, AnimationClip faceDownClip)
    {
        string libPath = EnemiesResourcesDir + "/SwatAnimationLibrary.asset";
        SwatAnimationLibrary lib = AssetDatabase.LoadAssetAtPath<SwatAnimationLibrary>(libPath);
        if (lib == null)
        {
            lib = ScriptableObject.CreateInstance<SwatAnimationLibrary>();
            AssetDatabase.CreateAsset(lib, libPath);
        }

        lib.baseController = controller;

        var entries = new List<SwatAnimationLibrary.ClipEntry>
        {
            MakeLibEntry("idle_neutral", "Neutral Idle (Silahsız)", "Idle", AnimNeutralIdle),
            MakeLibEntry("idle_rifle_aim", "Rifle Aiming Idle (Nişan)", "Idle", AnimRifleAimIdle),
            MakeLibEntry("combat_fire_rifle", "Firing Rifle (Ateş)", "Combat", AnimFiringRifle),
            MakeLibEntry("combat_melee_punch", "Standing Melee Punch (Yumruk)", "Combat", AnimMeleePunch),
            MakeLibEntry("hit_standing", "Hit Reaction (Dururken)", "Hit", AnimHitStanding),
            MakeLibEntry("hit_walking", "Hit Reaction (Yürürken)", "Hit", AnimHitWalking),
            MakeLibEntry("hit_running", "Hit Reaction (Koşarken)", "Hit", AnimHitRunning),
            MakeLibEntry("fall_shoulder", "Shoulder Hit & Fall (Omuz)", "Fall", AnimShoulderFall),
            MakeLibEntry("fall_legs_trip", "Hit On Legs / Sakarlık (Bacak)", "Fall", AnimLegTrip),
            MakeLibEntry("fall_groin", "Kick To The Groin (Kasık)", "Fall", AnimGroinDie),
            MakeLibEntry("getup_a", "Standing Up A (22 sn)", "GetUp", AnimStandUpA),
            MakeLibEntry("getup_b", "Stand Up B (16 sn)", "GetUp", AnimStandUpB),
            MakeLibEntry("getup_c", "Stand Up C — Hızlı (4.7 sn)", "GetUp", AnimStandUpC),
            MakeLibEntry("death_front", "Death Front Headshot", "Death", AnimDeathFront),
            MakeLibEntry("death_back", "Death Back Headshot", "Death", AnimDeathBack),
            MakeLibEntry("death_walk", "Walking To Dying", "Death", AnimDeathWalk),
            MakeLibEntry("loco_walk_fwd", "Walk Forward", "Locomotion", AnimWalkForward),
            MakeLibEntry("loco_walk_back", "Walk Backward", "Locomotion", AnimWalkBackward),
            MakeLibEntry("loco_walk_left", "Walk Left", "Locomotion", AnimWalkLeft),
            MakeLibEntry("loco_walk_right", "Walk Right", "Locomotion", AnimWalkRight),
            MakeLibEntry("loco_walk_start", "Start Walking", "Locomotion", AnimWalkStart),
            MakeLibEntry("loco_walk_stop", "Stop Walking", "Locomotion", AnimWalkStop),
            MakeLibEntry("loco_walk_start_back", "Start Walking Backwards", "Locomotion", AnimWalkStartBack),
            MakeLibEntry("loco_run_fwd", "Run Forward", "Locomotion", AnimRunForward),
            MakeLibEntry("loco_run_back", "Run Backward", "Locomotion", AnimRunBackward),
            MakeLibEntry("loco_run_left", "Run Left", "Locomotion", AnimRunLeft),
            MakeLibEntry("loco_run_right", "Run Right", "Locomotion", AnimRunRight)
        };

        entries.RemoveAll(e => e.clip == null);
        lib.allClips = entries.ToArray();

        lib.defaultIdle = LoadClipFromFbx(AnimNeutralIdle);
        lib.defaultRifleAim = LoadClipFromFbx(AnimRifleAimIdle);
        lib.defaultRifleFire = LoadClipFromFbx(AnimFiringRifle);
        lib.defaultMeleePunch = LoadClipFromFbx(AnimMeleePunch);
        lib.defaultHitStanding = LoadClipFromFbx(AnimHitStanding);
        lib.defaultHitWalking = LoadClipFromFbx(AnimHitWalking);
        lib.defaultHitRunning = LoadClipFromFbx(AnimHitRunning);
        lib.defaultShoulderFall = LoadClipFromFbx(AnimShoulderFall);
        lib.defaultLegTrip = LoadClipFromFbx(AnimLegTrip);
        lib.defaultGroinHit = LoadClipFromFbx(AnimGroinDie);
        lib.defaultGetUpFaceUp = faceUpClip;
        lib.defaultGetUpFaceDown = faceDownClip;
        lib.defaultDeathFront = LoadClipFromFbx(AnimDeathFront);
        lib.defaultDeathBack = LoadClipFromFbx(AnimDeathBack);
        lib.defaultDeathWalk = LoadClipFromFbx(AnimDeathWalk);

        EditorUtility.SetDirty(lib);
    }

    private static void BuildSwatBloodVfxConfig()
    {
        string cfgPath = EnemiesResourcesDir + "/SwatBloodVfxConfig.asset";
        SwatBloodVfxConfig cfg = AssetDatabase.LoadAssetAtPath<SwatBloodVfxConfig>(cfgPath);
        if (cfg == null)
        {
            cfg = ScriptableObject.CreateInstance<SwatBloodVfxConfig>();
            AssetDatabase.CreateAsset(cfg, cfgPath);
        }

        cfg.smokeNoiseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/JMO Assets/WarFX/Desktop/Textures/Smoke/WFX_T_SmokeNoise.tga");
        cfg.smokeSoftTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/JMO Assets/WarFX/Desktop/Textures/Smoke/WFX_T_SmokeLoopAlpha.tga");

        EditorUtility.SetDirty(cfg);
    }

    private static SwatAnimationLibrary.ClipEntry MakeLibEntry(string id, string displayName, string category, string fbxPath)
    {
        return new SwatAnimationLibrary.ClipEntry
        {
            id = id,
            displayName = displayName,
            category = category,
            clip = LoadClipFromFbx(fbxPath)
        };
    }

    private static void AddAnyStateTrigger(AnimatorStateMachine sm, AnimatorState target, string triggerParam, float duration)
    {
        AnimatorStateTransition t = sm.AddAnyStateTransition(target);
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = duration;
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0f, triggerParam);
    }

    private static void AddExitTransition(AnimatorState from, AnimatorState to, float exitTime, float duration)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = true;
        t.exitTime = exitTime;
        t.hasFixedDuration = true;
        t.duration = duration;
    }

    private static void AddExitTransitionWithBool(AnimatorState from, AnimatorState to, float exitTime, float duration, string boolParam, bool expected)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = true;
        t.exitTime = exitTime;
        t.hasFixedDuration = true;
        t.duration = duration;
        t.AddCondition(expected ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, boolParam);
    }

    private static void AddDeathTransition(AnimatorStateMachine sm, AnimatorState target, int deathTypeValue)
    {
        AnimatorStateTransition t = sm.AddAnyStateTransition(target);
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = 0.06f;
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0f, "Die");
        t.AddCondition(AnimatorConditionMode.Equals, deathTypeValue, "DeathType");
    }

    private static void AddHitTransition(AnimatorStateMachine upperSm, AnimatorState hitState, int hitStyle, AnimatorState armedTarget, AnimatorState unarmedTarget)
    {
        AnimatorStateTransition t = upperSm.AddAnyStateTransition(hitState);
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = 0.04f;
        t.canTransitionToSelf = true;
        t.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
        t.AddCondition(AnimatorConditionMode.Equals, hitStyle, "HitStyle");
        t.AddCondition(AnimatorConditionMode.IfNot, 0f, "InSpecialState");

        AddExitTransitionWithBool(hitState, armedTarget, 0.85f, 0.12f, "IsArmed", true);
        AddExitTransitionWithBool(hitState, unarmedTarget, 0.85f, 0.12f, "IsArmed", false);
    }

    private static Material GetOrCreateTelegraphMaterial()
    {
        EnsureFolder("Assets/Game");
        EnsureFolder("Assets/Game/Materials");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(TelegraphMatPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        if (mat == null)
        {
            mat = new Material(shader) { name = "SWAT_TelegraphGlow" };
            AssetDatabase.CreateAsset(mat, TelegraphMatPath);
        }
        else if (shader != null && mat.shader != shader)
        {
            mat.shader = shader;
        }

        Color glow = new Color(1f, 0.25f, 0.15f, 1f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", glow);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", glow);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject BuildSwatEnemyPrefab(
        string prefabName,
        string visualPrefabPath,
        string weaponPrefabPath,
        EnemyArchetype archetype,
        Avatar swatAvatar,
        RuntimeAnimatorController controller,
        Material telegraphMat)
    {
        GameObject visualSource = AssetDatabase.LoadAssetAtPath<GameObject>(visualPrefabPath);
        if (visualSource == null)
        {
            Debug.LogError($"[SetupSwatEnemies] SWAT visual prefab bulunamadı: {visualPrefabPath}");
            return null;
        }

        GameObject root = new GameObject(prefabName);
        try
        {
            root.tag = "Enemy";

            NavMeshModifier mod = root.AddComponent<NavMeshModifier>();
            mod.overrideArea = false;
            mod.ignoreFromBuild = true;

            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.45f;
            agent.height = 1.90f;
            agent.baseOffset = 0f;
            agent.acceleration = 30f;
            agent.angularSpeed = 420f;
            agent.stoppingDistance = 0.5f;
            agent.autoBraking = true;

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 75f;
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            EnemyHealth health = root.AddComponent<EnemyHealth>();
            EnemyVisualBridge visualBridge = root.AddComponent<EnemyVisualBridge>();
            EnemyRagdollController ragdoll = root.AddComponent<EnemyRagdollController>();
            EnemyAI ai = root.AddComponent<EnemyAI>();

            GameObject visualGo = (GameObject)PrefabUtility.InstantiatePrefab(visualSource);
            PrefabUtility.UnpackPrefabInstance(visualGo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            visualGo.name = "VisualRoot";
            visualGo.transform.SetParent(root.transform, false);
            visualGo.transform.localPosition = Vector3.zero;
            visualGo.transform.localRotation = Quaternion.identity;
            visualGo.transform.localScale = Vector3.one;

            StripAllColliders(visualGo);

            Animator animator = visualGo.GetComponent<Animator>();
            if (animator == null) animator = visualGo.AddComponent<Animator>();
            animator.avatar = swatAvatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            if (visualGo.GetComponent<EnemyAnimationEventReceiver>() == null)
            {
                visualGo.AddComponent<EnemyAnimationEventReceiver>();
            }

            // 11 Kemikli Fiziksel Ragdoll + Bölgesel Hitbox Kurulumu (Kafa, Göğüs, Omuz, Kasık, Kol, Bacak)
            BuildSwatRagdollAndRegionalHitboxes(root, visualGo, animator, health, ragdoll, out Transform headBone);

            // Saldırı öncesi parlayıp normale sönen Telegraph göz/hedef küresi
            Transform orbParent = headBone != null ? headBone : root.transform;
            float invOrbParentScale = headBone != null ? 1f / Mathf.Max(0.001f, headBone.lossyScale.x) : 1f;

            GameObject orbGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orbGo.name = "TelegraphOrb";
            orbGo.transform.SetParent(orbParent, false);
            orbGo.transform.localPosition = headBone != null
                ? new Vector3(0f, 0.11f * invOrbParentScale, 0.14f * invOrbParentScale)
                : new Vector3(0f, 1.75f, 0.20f);
            orbGo.transform.localScale = Vector3.one * (0.14f * invOrbParentScale);
            Collider orbCol = orbGo.GetComponent<Collider>();
            if (orbCol != null) Object.DestroyImmediate(orbCol);
            Renderer orbRenderer = orbGo.GetComponent<Renderer>();
            if (orbRenderer != null)
            {
                orbRenderer.sharedMaterial = telegraphMat;
                orbRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Menzilli SWAT tipleri için Hand_R üzerine silah montajı
            Transform mountedWeapon = null;
            if (!string.IsNullOrEmpty(weaponPrefabPath))
            {
                GameObject weaponSource = AssetDatabase.LoadAssetAtPath<GameObject>(weaponPrefabPath);
                Transform handR = FindBoneRecursive(visualGo.transform, "Hand_R");
                if (weaponSource != null && handR != null)
                {
                    GameObject weaponGo = (GameObject)PrefabUtility.InstantiatePrefab(weaponSource);
                    PrefabUtility.UnpackPrefabInstance(weaponGo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    StripAllColliders(weaponGo);

                    weaponGo.transform.SetParent(handR, false);

                    if (archetype == EnemyArchetype.Skirmisher)
                    {
                        StripSmgStockIfPresent(weaponGo.transform);
                    }
                    mountedWeapon = weaponGo.transform;
                }
            }

            GameObject fireMuzzleGo = new GameObject("FireMuzzle");
            if (mountedWeapon != null)
            {
                fireMuzzleGo.transform.SetParent(mountedWeapon, false);
                fireMuzzleGo.transform.localPosition = CanonicalMuzzlePosOffset;

                EnemyWeaponSocket sock = mountedWeapon.gameObject.GetComponent<EnemyWeaponSocket>();
                if (sock == null) sock = mountedWeapon.gameObject.AddComponent<EnemyWeaponSocket>();
                ApplyCanonicalWeaponSocketOffsets(sock, archetype, fireMuzzleGo.transform);
            }
            else
            {
                fireMuzzleGo.transform.SetParent(root.transform, false);
                fireMuzzleGo.transform.localPosition = new Vector3(0.32f, 1.38f, 0.72f);
            }

            ai.eyePoint = orbParent;
            ai.fireMuzzle = fireMuzzleGo.transform;
            ai.ApplyArchetypePreset(archetype);

            visualBridge.isArmedArchetype = (archetype != EnemyArchetype.Rusher);
            visualBridge.hideTelegraphWhenInactive = true;
            visualBridge.RefreshVisualSetup(animator, orbRenderer);

            root.transform.localScale = Vector3.one * SwatRootScale;

            string targetPath = $"{EnemiesResourcesDir}/{prefabName}.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, targetPath);
            return saved;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildSwatRagdollAndRegionalHitboxes(
        GameObject root,
        GameObject visualGo,
        Animator animator,
        EnemyHealth health,
        EnemyRagdollController ragdoll,
        out Transform outHeadBone)
    {
        Transform hips = GetBone(animator, visualGo.transform, HumanBodyBones.Hips, "Hips");
        Transform spine = GetBone(animator, visualGo.transform, HumanBodyBones.UpperChest, "Spine_02");
        if (spine == null) spine = GetBone(animator, visualGo.transform, HumanBodyBones.Chest, "Spine_01");
        Transform head = GetBone(animator, visualGo.transform, HumanBodyBones.Head, "Head");

        Transform upperArmL = GetBone(animator, visualGo.transform, HumanBodyBones.LeftUpperArm, "Shoulder_L");
        Transform foreArmL = GetBone(animator, visualGo.transform, HumanBodyBones.LeftLowerArm, "Elbow_L");
        Transform handL = GetBone(animator, visualGo.transform, HumanBodyBones.LeftHand, "Hand_L");
        Transform upperArmR = GetBone(animator, visualGo.transform, HumanBodyBones.RightUpperArm, "Shoulder_R");
        Transform foreArmR = GetBone(animator, visualGo.transform, HumanBodyBones.RightLowerArm, "Elbow_R");
        Transform handR = GetBone(animator, visualGo.transform, HumanBodyBones.RightHand, "Hand_R");

        Transform thighL = GetBone(animator, visualGo.transform, HumanBodyBones.LeftUpperLeg, "thigh_stretch.l");
        Transform shinL = GetBone(animator, visualGo.transform, HumanBodyBones.LeftLowerLeg, "leg_stretch.l");
        Transform footL = GetBone(animator, visualGo.transform, HumanBodyBones.LeftFoot, "foot.l");
        Transform thighR = GetBone(animator, visualGo.transform, HumanBodyBones.RightUpperLeg, "thigh_stretch.r");
        Transform shinR = GetBone(animator, visualGo.transform, HumanBodyBones.RightLowerLeg, "leg_stretch.r");
        Transform footR = GetBone(animator, visualGo.transform, HumanBodyBones.RightFoot, "foot.r");

        outHeadBone = head;

        GameObject ragdollRigGo = new GameObject("RagdollRig");
        ragdollRigGo.transform.SetParent(root.transform, false);
        ragdollRigGo.transform.localPosition = Vector3.zero;
        ragdollRigGo.transform.localRotation = Quaternion.identity;
        ragdollRigGo.transform.localScale = Vector3.one;

        var links = new List<EnemyRagdollController.BoneLink>(11);
        var bodies = new List<Rigidbody>(11);
        var cols = new List<Collider>(11);

        // 1. Kalça / Kasık & Alt Bel (Pelvis & Groin — syncPosition = true; geri kalan tüm kemikler yalnızca rotasyonla sürülür)
        Rigidbody hipsRb = CreateProxyTorsoBone(
            "Rag_Hips", ragdollRigGo.transform, hips, null, 18f,
            health, EnemyHitZone.Groin, 1.25f, false, syncPosition: true,
            links, bodies, cols,
            colliderType: 2, sphereRadius: 0f,
            boxSize: new Vector3(0.36f, 0.36f, 0.28f),
            boxCenterWorldOffset: new Vector3(0f, 0.08f, 0f),
            axisWorld: Vector3.right, swingAxisWorld: Vector3.forward, 0f, 0f, 0f);

        // 2. Göğüs & Üst Bel (Chest & Mid-Waist)
        Vector3 chestCenterWorld = (spine != null && head != null)
            ? (spine.position + head.position) * 0.5f - new Vector3(0f, 0.14f, 0f)
            : (spine != null ? spine.position - new Vector3(0f, 0.04f, 0f) : Vector3.up * 1.25f);
        Rigidbody spineRb = CreateProxyTorsoBone(
            "Rag_Chest", ragdollRigGo.transform, spine, hipsRb, 22f,
            health, EnemyHitZone.Chest, 1.0f, false, syncPosition: false,
            links, bodies, cols,
            colliderType: 1, sphereRadius: 0f,
            boxSize: new Vector3(0.38f, 0.54f, 0.28f),
            boxCenterWorldOffset: spine != null ? (chestCenterWorld - spine.position) : new Vector3(0f, -0.04f, 0f),
            axisWorld: Vector3.right, swingAxisWorld: Vector3.forward, -25f, 35f, 25f);

        Rigidbody torsoAnchorRb = spineRb != null ? spineRb : hipsRb;

        // 3. Kafa (Head — 2.0x Headshot)
        CreateProxyTorsoBone(
            "Rag_Head", ragdollRigGo.transform, head, torsoAnchorRb, 6f,
            health, EnemyHitZone.Head, 2.0f, true, syncPosition: false,
            links, bodies, cols,
            colliderType: 0, sphereRadius: 0.16f,
            boxSize: Vector3.zero,
            boxCenterWorldOffset: new Vector3(0f, 0.09f, 0f),
            axisWorld: Vector3.right, swingAxisWorld: Vector3.forward, -35f, 35f, 30f);

        // 4. Kollar (Omuz -> Üst Kol [Shoulder Fall], Ön Kol [Chest])
        Rigidbody uArmLRb = CreateProxyLimbBone("Rag_UpperArmL", ragdollRigGo.transform, upperArmL, foreArmL, torsoAnchorRb, 4.5f, health, EnemyHitZone.Shoulder, 1.0f, 0.09f, 0.28f, links, bodies, cols, Vector3.forward, Vector3.up, -45f, 75f, 55f);
        CreateProxyLimbBone("Rag_LowerArmL", ragdollRigGo.transform, foreArmL, handL, uArmLRb != null ? uArmLRb : torsoAnchorRb, 3.0f, health, EnemyHitZone.Chest, 0.90f, 0.075f, 0.28f, links, bodies, cols, Vector3.up, Vector3.forward, -100f, 10f, 20f);

        Rigidbody uArmRRb = CreateProxyLimbBone("Rag_UpperArmR", ragdollRigGo.transform, upperArmR, foreArmR, torsoAnchorRb, 4.5f, health, EnemyHitZone.Shoulder, 1.0f, 0.09f, 0.28f, links, bodies, cols, Vector3.forward, Vector3.up, -45f, 75f, 55f);
        CreateProxyLimbBone("Rag_LowerArmR", ragdollRigGo.transform, foreArmR, handR, uArmRRb != null ? uArmRRb : torsoAnchorRb, 3.0f, health, EnemyHitZone.Chest, 0.90f, 0.075f, 0.28f, links, bodies, cols, Vector3.up, Vector3.forward, -100f, 10f, 20f);

        // 5. Bacaklar (Uyluk -> Kaval [Leg Trip])
        Rigidbody thighLRb = CreateProxyLimbBone("Rag_ThighL", ragdollRigGo.transform, thighL, shinL, hipsRb, 8f, health, EnemyHitZone.Legs, 0.85f, 0.125f, 0.42f, links, bodies, cols, Vector3.right, Vector3.forward, -40f, 70f, 35f);
        CreateProxyLimbBone("Rag_ShinL", ragdollRigGo.transform, shinL, footL, thighLRb != null ? thighLRb : hipsRb, 5.5f, health, EnemyHitZone.Legs, 0.85f, 0.105f, 0.45f, links, bodies, cols, Vector3.right, Vector3.forward, -95f, 5f, 12f);

        Rigidbody thighRRb = CreateProxyLimbBone("Rag_ThighR", ragdollRigGo.transform, thighR, shinR, hipsRb, 8f, health, EnemyHitZone.Legs, 0.85f, 0.125f, 0.42f, links, bodies, cols, Vector3.right, Vector3.forward, -40f, 70f, 35f);
        CreateProxyLimbBone("Rag_ShinR", ragdollRigGo.transform, shinR, footR, thighRRb != null ? thighRRb : hipsRb, 5.5f, health, EnemyHitZone.Legs, 0.85f, 0.105f, 0.45f, links, bodies, cols, Vector3.right, Vector3.forward, -95f, 5f, 12f);

        ragdoll.targetAnimator = animator;
        ragdoll.visualRoot = visualGo.transform;
        ragdoll.hipsBone = hips;
        ragdoll.ragdollRoot = ragdollRigGo.transform;
        ragdoll.boneLinks = links.ToArray();
        ragdoll.ragdollBodies = bodies.ToArray();
        ragdoll.ragdollColliders = cols.ToArray();
    }

    private static Transform GetBone(Animator animator, Transform visualRoot, HumanBodyBones humanBone, string fallbackName)
    {
        Transform t = animator != null && animator.isHuman ? animator.GetBoneTransform(humanBone) : null;
        return t != null ? t : FindBoneRecursive(visualRoot, fallbackName);
    }

    private static Rigidbody CreateProxyTorsoBone(
        string proxyName,
        Transform ragdollRigRoot,
        Transform visualBone,
        Rigidbody connectedParent,
        float mass,
        EnemyHealth health,
        EnemyHitZone hitZone,
        float damageMult,
        bool isHeadshot,
        bool syncPosition,
        List<EnemyRagdollController.BoneLink> links,
        List<Rigidbody> bodies,
        List<Collider> cols,
        int colliderType, // 0=Sphere, 1=Box, 2=PelvisBox
        float sphereRadius,
        Vector3 boxSize,
        Vector3 boxCenterWorldOffset,
        Vector3 axisWorld,
        Vector3 swingAxisWorld,
        float lowTwist,
        float highTwist,
        float swingLimit)
    {
        if (visualBone == null) return null;

        GameObject go = new GameObject(proxyName);
        go.tag = "Enemy";
        go.transform.SetParent(ragdollRigRoot, true);
        go.transform.SetPositionAndRotation(visualBone.position, Quaternion.identity);
        go.transform.localScale = Vector3.one;

        Collider col;
        if (colliderType == 0)
        {
            SphereCollider sc = go.AddComponent<SphereCollider>();
            sc.radius = sphereRadius;
            sc.center = boxCenterWorldOffset;
            col = sc;
        }
        else
        {
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = boxSize;
            bc.center = boxCenterWorldOffset;
            col = bc;
        }

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = mass;
        rb.linearDamping = 0.15f;
        rb.angularDamping = 0.65f;
        rb.maxDepenetrationVelocity = 3.5f;
        rb.maxAngularVelocity = 12f;
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (connectedParent != null)
        {
            AttachJoint(go.transform, connectedParent, axisWorld, swingAxisWorld, lowTwist, highTwist, swingLimit);
        }

        EnemyHitbox hb = go.AddComponent<EnemyHitbox>();
        hb.owner = health;
        hb.damageMultiplier = damageMult;
        hb.isHeadshot = isHeadshot;
        hb.hitZone = hitZone;

        links.Add(new EnemyRagdollController.BoneLink
        {
            ragBone = go.transform,
            visualBone = visualBone,
            ragBody = rb,
            ragCollider = col,
            syncPosition = syncPosition,
            ragToVisualRotOffset = Quaternion.Inverse(go.transform.rotation) * visualBone.rotation
        });
        bodies.Add(rb);
        cols.Add(col);
        return rb;
    }

    private static Rigidbody CreateProxyLimbBone(
        string proxyName,
        Transform ragdollRigRoot,
        Transform visualBone,
        Transform childVisualBone,
        Rigidbody connectedParent,
        float mass,
        EnemyHealth health,
        EnemyHitZone hitZone,
        float damageMult,
        float radiusM,
        float defaultLengthM,
        List<EnemyRagdollController.BoneLink> links,
        List<Rigidbody> bodies,
        List<Collider> cols,
        Vector3 axisWorld,
        Vector3 swingAxisWorld,
        float lowTwist,
        float highTwist,
        float swingLimit)
    {
        if (visualBone == null) return null;

        float lengthM = defaultLengthM;
        Vector3 limbDirWorld = Vector3.down;

        if (childVisualBone != null)
        {
            Vector3 delta = childVisualBone.position - visualBone.position;
            if (delta.magnitude > 0.08f)
            {
                lengthM = Mathf.Clamp(delta.magnitude, 0.22f, 0.50f);
                limbDirWorld = delta.normalized;
            }
        }
        else if (visualBone.childCount > 0)
        {
            Vector3 delta = visualBone.GetChild(0).position - visualBone.position;
            if (delta.magnitude > 0.08f)
            {
                lengthM = Mathf.Clamp(delta.magnitude, 0.22f, 0.48f);
                limbDirWorld = delta.normalized;
            }
        }

        GameObject go = new GameObject(proxyName);
        go.tag = "Enemy";
        go.transform.SetParent(ragdollRigRoot, true);
        go.transform.SetPositionAndRotation(visualBone.position, Quaternion.FromToRotation(Vector3.up, limbDirWorld));
        go.transform.localScale = Vector3.one;

        CapsuleCollider cc = go.AddComponent<CapsuleCollider>();
        cc.direction = 1; // Yerel Y ekseni uzuv boyunca hizalı
        cc.radius = radiusM;
        cc.height = Mathf.Max(radiusM * 2.1f, lengthM);
        cc.center = new Vector3(0f, lengthM * 0.5f, 0f);

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = mass;
        rb.linearDamping = 0.15f;
        rb.angularDamping = 0.65f;
        rb.maxDepenetrationVelocity = 3.5f;
        rb.maxAngularVelocity = 12f;
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (connectedParent != null)
        {
            AttachJoint(go.transform, connectedParent, axisWorld, swingAxisWorld, lowTwist, highTwist, swingLimit);
        }

        EnemyHitbox hb = go.AddComponent<EnemyHitbox>();
        hb.owner = health;
        hb.damageMultiplier = damageMult;
        hb.isHeadshot = false;
        hb.hitZone = hitZone;

        links.Add(new EnemyRagdollController.BoneLink
        {
            ragBone = go.transform,
            visualBone = visualBone,
            ragBody = rb,
            ragCollider = cc,
            syncPosition = false,
            ragToVisualRotOffset = Quaternion.Inverse(go.transform.rotation) * visualBone.rotation
        });
        bodies.Add(rb);
        cols.Add(cc);
        return rb;
    }

    private static void AttachJoint(
        Transform bone,
        Rigidbody connectedParent,
        Vector3 axisWorld,
        Vector3 swingAxisWorld,
        float lowTwist,
        float highTwist,
        float swingLimit)
    {
        CharacterJoint joint = bone.gameObject.AddComponent<CharacterJoint>();
        joint.connectedBody = connectedParent;
        joint.autoConfigureConnectedAnchor = true;
        joint.axis = bone.InverseTransformDirection(axisWorld).normalized;
        joint.swingAxis = bone.InverseTransformDirection(swingAxisWorld).normalized;

        SoftJointLimit lowLim = joint.lowTwistLimit;
        lowLim.limit = lowTwist;
        joint.lowTwistLimit = lowLim;

        SoftJointLimit highLim = joint.highTwistLimit;
        highLim.limit = highTwist;
        joint.highTwistLimit = highLim;

        SoftJointLimit swing1 = joint.swing1Limit;
        swing1.limit = swingLimit;
        joint.swing1Limit = swing1;

        SoftJointLimit swing2 = joint.swing2Limit;
        swing2.limit = swingLimit * 0.65f;
        joint.swing2Limit = swing2;

        joint.enableProjection = true;
        joint.projectionDistance = 0.05f;
        joint.projectionAngle = 15f;
        joint.enableCollision = false;
    }

    private static int PlaceTestSquadAndBakeNavMesh(GameObject rusherPrefab, GameObject shooterPrefab, GameObject skirmisherPrefab)
    {
        Scene activeScene = EditorSceneManager.GetActiveScene();
        if (!activeScene.IsValid()) return 0;

        GameObject character = GameObject.Find("Character");
        if (character == null)
        {
            Player1 p1 = Object.FindFirstObjectByType<Player1>();
            if (p1 != null) character = p1.gameObject;
        }
        Vector3 charPos = character != null ? character.transform.position : Vector3.zero;
        Vector3 forward = character != null ? character.transform.forward : Vector3.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        if (character != null)
        {
            NavMeshModifier charMod = character.GetComponent<NavMeshModifier>();
            if (charMod == null) charMod = character.AddComponent<NavMeshModifier>();
            charMod.overrideArea = false;
            charMod.ignoreFromBuild = true;
            EditorUtility.SetDirty(character);
        }

        GameObject existingSquad = GameObject.Find("SWAT_TestSquad");
        var preservedTransforms = new Dictionary<string, (Vector3 pos, Quaternion rot, Vector3 scale)>();
        if (existingSquad != null)
        {
            for (int i = 0; i < existingSquad.transform.childCount; i++)
            {
                Transform child = existingSquad.transform.GetChild(i);
                if (child != null)
                {
                    preservedTransforms[child.name] = (child.position, child.rotation, child.localScale);
                }
            }
            Object.DestroyImmediate(existingSquad);
        }

        GameObject squadRoot = new GameObject("SWAT_TestSquad");
        Undo.RegisterCreatedObjectUndo(squadRoot, "Place SWAT Test Squad");

        // Sahnedeki dinamik fizik objelerini NavMesh bake'inden hariç tut
        foreach (Rigidbody rb in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (rb != null && !rb.isKinematic)
            {
                NavMeshModifier rbMod = rb.GetComponent<NavMeshModifier>();
                if (rbMod == null) rbMod = rb.gameObject.AddComponent<NavMeshModifier>();
                rbMod.overrideArea = false;
                rbMod.ignoreFromBuild = true;
            }
        }

        var spawns = new (GameObject prefab, string key, Vector3 pos, Quaternion rot)[]
        {
            (rusherPrefab, "SWAT_Rusher", new Vector3(-27.926f, 1.11f, -6.1865f), new Quaternion(0f, 0.9913667f, 0f, 0.13111873f)),
            (shooterPrefab, "SWAT_Shooter", new Vector3(-21.168f, 1.11f, -0.2735f), new Quaternion(0f, 0.9998853f, 0f, -0.015146303f)),
            (skirmisherPrefab, "SWAT_Skirmisher", new Vector3(-14.917f, 1.11f, -2.8076f), new Quaternion(0f, 0.99069774f, 0f, -0.13608086f))
        };

        int placed = 0;
        List<GameObject> spawnedInstances = new List<GameObject>();

        foreach (var entry in spawns)
        {
            if (entry.prefab == null) continue;

            Vector3 finalPos = entry.pos;
            Quaternion rot = entry.rot;
            Vector3 finalScale = Vector3.one * SwatRootScale;

            if (preservedTransforms.TryGetValue(entry.key, out var saved))
            {
                finalPos = saved.pos;
                rot = saved.rot;
                finalScale = saved.scale;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(entry.prefab, squadRoot.transform);
            instance.transform.SetPositionAndRotation(finalPos, rot);
            instance.transform.localScale = finalScale;
            spawnedInstances.Add(instance);
            placed++;
        }

        NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
        if (surface == null)
        {
            GameObject surfaceGo = new GameObject("SWAT_NavMeshSurface");
            surface = surfaceGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        }
        surface.BuildNavMesh();
        EditorUtility.SetDirty(surface);

        foreach (GameObject instance in spawnedInstances)
        {
            if (NavMesh.SamplePosition(instance.transform.position, out NavMeshHit navHit, 1.5f, NavMesh.AllAreas))
            {
                Vector3 p = instance.transform.position;
                instance.transform.position = new Vector3(p.x, navHit.position.y, p.z);
            }
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        return placed;
    }

    private static float RaycastGroundY(Vector3 probePos, float fallbackCenterY, GameObject playerObj, GameObject ignoreRoot = null)
    {
        Vector3 origin = new Vector3(probePos.x, fallbackCenterY + 1.6f, probePos.z);
        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 18f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        float closest = float.MaxValue;
        float bestY = fallbackCenterY - 1.0f;
        foreach (RaycastHit h in hits)
        {
            if (h.collider == null) continue;
            if (playerObj != null && (h.collider.transform == playerObj.transform || h.collider.transform.IsChildOf(playerObj.transform)))
                continue;
            if (ignoreRoot != null && (h.collider.transform == ignoreRoot.transform || h.collider.transform.IsChildOf(ignoreRoot.transform)))
                continue;
            if (h.normal.y > 0.5f && h.distance < closest)
            {
                closest = h.distance;
                bestY = h.point.y;
            }
        }
        return bestY;
    }

    private static AnimationClip LoadClipFromFbx(string assetPath)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                return clip;
            }
        }
        return null;
    }

    private static Avatar LoadAvatarFromFbx(string assetPath)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (asset is Avatar avatar)
            {
                return avatar;
            }
        }
        return null;
    }

    private static Transform FindBoneRecursive(Transform parent, string exactName)
    {
        if (parent == null) return null;
        if (parent.name == exactName) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindBoneRecursive(parent.GetChild(i), exactName);
            if (found != null) return found;
        }
        return null;
    }

    private static void StripAllColliders(GameObject root)
    {
        foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
        {
            Object.DestroyImmediate(c);
        }
    }

    private static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath)) return;
        int idx = assetPath.LastIndexOf('/');
        if (idx <= 0) return;
        string parent = assetPath.Substring(0, idx);
        string folderName = assetPath.Substring(idx + 1);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
    }
}
