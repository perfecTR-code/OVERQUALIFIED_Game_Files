using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SetupSceneWeapons
{
    static SetupSceneWeapons()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string pendingJson = SessionState.GetString("WeaponSway_PendingEditorSave", "");
                if (!string.IsNullOrEmpty(pendingJson))
                {
                    SessionState.EraseString("WeaponSway_PendingEditorSave");
                    var sway = Object.FindFirstObjectByType<WeaponSwaySystem>();
                    if (sway != null)
                    {
                        sway.ImportFromJson(pendingJson);
                        EditorUtility.SetDirty(sway);
                        EditorSceneManager.MarkSceneDirty(sway.gameObject.scene);
                        Debug.Log("[SetupSceneWeapons] Play Mode'da kaydedilen WeaponSwaySystem ayarları sahneye kalıcı olarak aktarıldı.");
                    }
                }

                string pendingCharJson = SessionState.GetString("CharacterControl_PendingEditorSave", "");
                if (!string.IsNullOrEmpty(pendingCharJson))
                {
                    SessionState.EraseString("CharacterControl_PendingEditorSave");
                    var sway = Object.FindFirstObjectByType<WeaponSwaySystem>();
                    if (sway != null)
                    {
                        var wallRunCtrl = sway.GetComponent<PlayerWallRunController>() ?? Object.FindFirstObjectByType<PlayerWallRunController>();
                        if (wallRunCtrl == null)
                        {
                            wallRunCtrl = sway.gameObject.AddComponent<PlayerWallRunController>();
                        }

                        var kickCtrl = sway.GetComponent<PlayerKickController>() ?? Object.FindFirstObjectByType<PlayerKickController>();
                        if (kickCtrl == null)
                        {
                            kickCtrl = sway.gameObject.AddComponent<PlayerKickController>();
                        }

                        sway.ImportCharacterAndBobFromJson(pendingCharJson);

                        var camShake = Object.FindFirstObjectByType<CameraShake>();
                        var fpsCam = Object.FindFirstObjectByType<FPSCamera>();
                        var moveCtrl = Object.FindFirstObjectByType<KarakterKontroluDuzeltilmis>();
                        var slideCtrl = Object.FindFirstObjectByType<PlayerSlideController>();
                        var slowMoCtrl = Object.FindFirstObjectByType<SlowMotionController>();
                        var playerComp = Object.FindFirstObjectByType<Player1>();

                        if (camShake != null) EditorUtility.SetDirty(camShake);
                        if (fpsCam != null)
                        {
                            EditorUtility.SetDirty(fpsCam);
                            var camComp = fpsCam.GetComponent<Camera>();
                            if (camComp != null) EditorUtility.SetDirty(camComp);
                        }
                        if (moveCtrl != null) EditorUtility.SetDirty(moveCtrl);
                        if (slideCtrl != null) EditorUtility.SetDirty(slideCtrl);
                        if (wallRunCtrl != null) EditorUtility.SetDirty(wallRunCtrl);
                        if (kickCtrl != null) EditorUtility.SetDirty(kickCtrl);
                        if (slowMoCtrl != null) EditorUtility.SetDirty(slowMoCtrl);
                        if (playerComp != null)
                        {
                            playerComp.WallRunController = wallRunCtrl;
                            playerComp.KickController = kickCtrl;
                            EditorUtility.SetDirty(playerComp);
                        }
                        EditorUtility.SetDirty(sway);

                        EditorSceneManager.MarkSceneDirty(sway.gameObject.scene);
                        Debug.Log("[SetupSceneWeapons] Play Mode'da kaydedilen Kamera Bob ve Karakter ayarları sahneye kalıcı olarak aktarıldı.");
                    }
                }

                string pendingRifleJson = SessionState.GetString("RifleAnimSpeeds_PendingEditorSave", "");
                if (!string.IsNullOrEmpty(pendingRifleJson))
                {
                    SessionState.EraseString("RifleAnimSpeeds_PendingEditorSave");
                    var rifleUi = Object.FindFirstObjectByType<RifleAnimationTweakUI>();
                    if (rifleUi != null)
                    {
                        rifleUi.ImportFromJson(pendingRifleJson);
                        var animSys = Object.FindFirstObjectByType<WeaponAnimationSystem>();
                        var playerComp = Object.FindFirstObjectByType<Player1>();
                        if (animSys != null) EditorUtility.SetDirty(animSys);
                        if (playerComp != null)
                        {
                            EditorUtility.SetDirty(playerComp);
                            if (playerComp.Rifle != null)
                            {
                                var rifleMag = playerComp.Rifle.GetComponentInChildren<WeaponMagazineReload>(true);
                                if (rifleMag != null) EditorUtility.SetDirty(rifleMag);
                            }
                            if (playerComp.Dual_Rifle != null)
                            {
                                var dualMag = playerComp.Dual_Rifle.GetComponentInChildren<WeaponMagazineReload>(true);
                                if (dualMag != null) EditorUtility.SetDirty(dualMag);
                            }
                        }
                        EditorUtility.SetDirty(rifleUi);
                        EditorSceneManager.MarkSceneDirty(rifleUi.gameObject.scene);
                        Debug.Log("[SetupSceneWeapons] Play Mode'da kaydedilen silah animasyon hız ayarları sahneye kalıcı olarak aktarıldı.");
                    }
                }

                string pendingAudioJson = SessionState.GetString("AudioTweakUI_PendingEditorSave", "");
                if (!string.IsNullOrEmpty(pendingAudioJson))
                {
                    SessionState.EraseString("AudioTweakUI_PendingEditorSave");
                    var audioSys = Object.FindFirstObjectByType<WeaponAudioSystem>();
                    var playerComp = Object.FindFirstObjectByType<Player1>();
                    var audioUi = Object.FindFirstObjectByType<AudioTweakUI>();

                    GameObject host = playerComp != null
                        ? playerComp.gameObject
                        : (audioUi != null ? audioUi.gameObject : (audioSys != null ? audioSys.gameObject : null));

                    if (host != null)
                    {
                        if (audioSys == null) audioSys = host.GetComponent<WeaponAudioSystem>() ?? host.AddComponent<WeaponAudioSystem>();
                        var slideCtrl = host.GetComponent<PlayerSlideController>() ?? Object.FindFirstObjectByType<PlayerSlideController>() ?? host.AddComponent<PlayerSlideController>();
                        var wallRunCtrl = host.GetComponent<PlayerWallRunController>() ?? Object.FindFirstObjectByType<PlayerWallRunController>() ?? host.AddComponent<PlayerWallRunController>();
                        var kickCtrl = host.GetComponent<PlayerKickController>() ?? Object.FindFirstObjectByType<PlayerKickController>() ?? host.AddComponent<PlayerKickController>();
                        var slowMoCtrl = host.GetComponent<SlowMotionController>() ?? Object.FindFirstObjectByType<SlowMotionController>() ?? host.AddComponent<SlowMotionController>();
                        var combatUi = host.GetComponent<CombatFeedbackUI>() ?? Object.FindFirstObjectByType<CombatFeedbackUI>() ?? host.AddComponent<CombatFeedbackUI>();
                        if (audioUi == null) audioUi = host.GetComponent<AudioTweakUI>() ?? host.AddComponent<AudioTweakUI>();

                        audioUi.ImportFromJson(pendingAudioJson);

                        if (audioSys != null) EditorUtility.SetDirty(audioSys);
                        if (slideCtrl != null) EditorUtility.SetDirty(slideCtrl);
                        if (wallRunCtrl != null) EditorUtility.SetDirty(wallRunCtrl);
                        if (kickCtrl != null) EditorUtility.SetDirty(kickCtrl);
                        if (slowMoCtrl != null) EditorUtility.SetDirty(slowMoCtrl);
                        if (combatUi != null) EditorUtility.SetDirty(combatUi);
                        if (playerComp != null)
                        {
                            playerComp.AudioSystem = audioSys;
                            playerComp.SlideController = slideCtrl;
                            playerComp.WallRunController = wallRunCtrl;
                            playerComp.KickController = kickCtrl;
                            playerComp.SlowMoController = slowMoCtrl;
                            playerComp.AudioUI = audioUi;
                            EditorUtility.SetDirty(playerComp);
                        }
                        EditorUtility.SetDirty(audioUi);
                        EditorSceneManager.MarkSceneDirty(audioUi.gameObject.scene);
                        Debug.Log("[SetupSceneWeapons] Play Mode'da kaydedilen Ses & Alternatif Klip ayarları sahneye kalıcı olarak aktarıldı.");
                    }
                }

                string pendingArmatureJson = SessionState.GetString("ArmatureDepth_PendingEditorSave", "");
                if (!string.IsNullOrEmpty(pendingArmatureJson))
                {
                    SessionState.EraseString("ArmatureDepth_PendingEditorSave");
                    var playerComp = Object.FindFirstObjectByType<Player1>();
                    var armatureUi = Object.FindFirstObjectByType<ArmatureDepthTweakUI>();

                    GameObject host = playerComp != null
                        ? playerComp.gameObject
                        : (armatureUi != null ? armatureUi.gameObject : null);

                    if (host != null)
                    {
                        var wallAvoid = host.GetComponent<WeaponWallAvoidance>() ?? Object.FindFirstObjectByType<WeaponWallAvoidance>() ?? host.AddComponent<WeaponWallAvoidance>();
                        if (armatureUi == null) armatureUi = host.GetComponent<ArmatureDepthTweakUI>() ?? host.AddComponent<ArmatureDepthTweakUI>();
                        armatureUi.ImportFromJson(pendingArmatureJson);

                        if (wallAvoid != null) EditorUtility.SetDirty(wallAvoid);
                        if (playerComp != null)
                        {
                            playerComp.WallAvoidance = wallAvoid;
                            playerComp.ArmatureDepthUI = armatureUi;
                            EditorUtility.SetDirty(playerComp);
                        }
                        EditorUtility.SetDirty(armatureUi);
                        EditorSceneManager.MarkSceneDirty(armatureUi.gameObject.scene);
                        Debug.Log("[SetupSceneWeapons] Play Mode'da kaydedilen Silah Duvar & Armatur Z ayarlari sahneye kalici olarak aktarildi.");
                    }
                }

                string pendingCrosshairJson = SessionState.GetString("DynamicCrosshair_PendingEditorSave", "");
                if (!string.IsNullOrEmpty(pendingCrosshairJson))
                {
                    SessionState.EraseString("DynamicCrosshair_PendingEditorSave");
                    var playerComp = Object.FindFirstObjectByType<Player1>();
                    var crosshairSys = Object.FindFirstObjectByType<DynamicCrosshairSystem>();

                    GameObject host = playerComp != null
                        ? playerComp.gameObject
                        : (crosshairSys != null ? crosshairSys.gameObject : null);

                    if (host != null)
                    {
                        if (crosshairSys == null) crosshairSys = host.GetComponent<DynamicCrosshairSystem>() ?? host.AddComponent<DynamicCrosshairSystem>();
                        crosshairSys.ImportFromJson(pendingCrosshairJson);

                        if (playerComp != null)
                        {
                            playerComp.CrosshairSystem = crosshairSys;
                            EditorUtility.SetDirty(playerComp);
                        }
                        EditorUtility.SetDirty(crosshairSys);
                        EditorSceneManager.MarkSceneDirty(crosshairSys.gameObject.scene);
                        Debug.Log("[SetupSceneWeapons] Play Mode'da kaydedilen Dinamik Crosshair ayarlari sahneye kalici olarak aktarildi.");
                    }
                }
            }
        };
    }

    [MenuItem("Tools/Setup Scene Weapons")]
    public static void RunSetup()
    {
        string scenePath = "Assets/Scenes/SampleScene.unity";
        Scene scene = EditorSceneManager.GetActiveScene();
        if (scene.path != scenePath)
        {
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        GameObject character = GameObject.Find("Character");
        if (character == null)
        {
            Debug.LogError("[SetupSceneWeapons] Character GameObject not found in scene!");
            return;
        }

        Player1 playerComp = character.GetComponent<Player1>();
        if (playerComp == null)
        {
            Debug.LogError("[SetupSceneWeapons] Player1 component not found on Character!");
            return;
        }

        // 1. Sol El Kemik (hand_L.L) ve Sağ El Kemik (hand_L.R) referanslarını bul
        Transform handR = null;
        Transform handL = null;
        foreach (var t in character.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.Equals("hand_L.R", System.StringComparison.OrdinalIgnoreCase)) handR = t;
            if (t.name.Equals("hand_L.L", System.StringComparison.OrdinalIgnoreCase)) handL = t;
        }

        // 2. Kamera altındaki eski placeholder küpleri devre dışı bırak
        Camera mainCam = Camera.main;
        Transform camTr = (mainCam != null) ? mainCam.transform : character.transform.Find("Camera");
        if (camTr != null)
        {
            for (int i = 0; i < camTr.childCount; i++)
            {
                Transform child = camTr.GetChild(i);
                if (child.GetComponent<MeshFilter>() != null)
                {
                    if (child.name == "Pistol" || child.name == "Shotgun" || child.name == "Rifle")
                    {
                        child.gameObject.SetActive(false);
                        Debug.Log($"[SetupSceneWeapons] Disabled placeholder cube: {child.name}");
                    }
                }
            }
        }

        // 3. TABANCA (Pistol_L) AYARLARI
        GameObject pistolObj = GameObject.Find("Pistol_L");
        if (pistolObj == null)
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name == "Pistol_L" && go.scene == scene)
                {
                    pistolObj = go;
                    break;
                }
            }
        }

        if (pistolObj != null)
        {
            // Eski çakışan Gun_Controller Animator'ını kaldır
            var oldAnim = pistolObj.GetComponent<Animator>();
            if (oldAnim != null)
            {
                Object.DestroyImmediate(oldAnim);
                Debug.Log("[SetupSceneWeapons] Removed conflicting Animator from Pistol_L");
            }

            var socket = pistolObj.GetComponent<FPSWeaponSocket>();
            if (socket == null)
            {
                socket = pistolObj.AddComponent<FPSWeaponSocket>();
                socket.targetBoneName = "hand_L.R";
                socket.positionOffset = new Vector3(0.002f, 0.0053f, 0.0007f);
                socket.rotationOffset = new Vector3(-798.2f, -218.6f, 8.8f);
                socket.scaleOffset = new Vector3(0.04f, 0.04f, 0.04f);
            }

            var magReload = pistolObj.GetComponent<WeaponMagazineReload>();
            if (magReload == null) magReload = pistolObj.AddComponent<WeaponMagazineReload>();
            magReload.isPistol = true;
            magReload.reloadDuration = 2.08f;
            magReload.dropDepthMultiplier = 1.0f;
            magReload.dropSpreadMultiplier = 1.0f;
            magReload.magazineScaleMultiplier = new Vector3(0.88f, 0.96f, 0.90f);
            magReload.enableHalfwayIllusion = true;

            playerComp.Pistol = pistolObj;
            pistolObj.SetActive(true); // Tabanca başlangıçta aktif (ID = 1)
            Debug.Log("[SetupSceneWeapons] Pistol_L setup complete and assigned.");
        }

        // 4. POMPALI (ShotGun_C) AYARLARI - Kullanıcının sahnede ayarladığı asıl pompalı
        GameObject shotgunObj = null;
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if ((go.name == "ShotGun_C" || go.name == "Shotgun_C") && go.scene == scene)
            {
                shotgunObj = go;
                break;
            }
        }

        if (shotgunObj != null)
        {
            var socket = shotgunObj.GetComponent<FPSWeaponSocket>();
            if (socket == null)
            {
                socket = shotgunObj.AddComponent<FPSWeaponSocket>();
                socket.targetBoneName = "hand_L.R";
            }

            shotgunObj.SetActive(false); // Başlangıçta gizli (ID = 2)
            playerComp.Shotgun = shotgunObj;
            Debug.Log("[SetupSceneWeapons] ShotGun_C başarıyla bağlandı ve pompalı olarak ayarlandı.");
        }

        // 5. TÜFEK / AK-47 (AK74) AYARLARI
        GameObject rifleObj = GameObject.Find("AK74");
        if (rifleObj == null)
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name == "AK74" && go.scene == scene)
                {
                    rifleObj = go;
                    break;
                }
            }
        }

        if (rifleObj == null)
        {
            string akPrefabPath = "Assets/_AssetPacks/Low Poly Weapons VOL.1/Prefabs/AK74.prefab";
            var akPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(akPrefabPath);
            if (akPrefab != null)
            {
                rifleObj = (GameObject)PrefabUtility.InstantiatePrefab(akPrefab);
                rifleObj.name = "AK74";
                Debug.Log("[SetupSceneWeapons] Instantiated AK74 prefab into scene.");
            }
        }

        if (rifleObj != null)
        {
            var socket = rifleObj.GetComponent<FPSWeaponSocket>();
            if (socket == null)
            {
                socket = rifleObj.AddComponent<FPSWeaponSocket>();
                socket.targetBoneName = "hand_L.R";
                socket.positionOffset = new Vector3(0.0026f, 0.0066f, 0.004f);
                socket.rotationOffset = new Vector3(462.5f, 35.6f, 25f);
                socket.scaleOffset = new Vector3(0.055f, 0.055f, 0.055f);
            }

            var magReload = rifleObj.GetComponent<WeaponMagazineReload>();
            if (magReload == null) magReload = rifleObj.AddComponent<WeaponMagazineReload>();
            magReload.isPistol = false;
            magReload.reloadDuration = 1.4f;
            magReload.useIndependentAnimationSpeed = true;
            magReload.independentBaseDuration = 1.4f;
            if (magReload.animationSpeed <= 0.01f) magReload.animationSpeed = 1.0f;

            if (handR != null)
            {
                rifleObj.transform.SetParent(handR, false);
            }
            else if (camTr != null)
            {
                rifleObj.transform.SetParent(camTr, false);
            }

            rifleObj.SetActive(false); // Başlangıçta gizli
            playerComp.Rifle = rifleObj;
            Debug.Log("[SetupSceneWeapons] AK74 ele oturtuldu, şarjör zamanlamaları senkronize edildi.");
        }

        // 6. WEAPON VFX & IMPACT SISTEMI
        var vfxManager = character.GetComponent<WeaponVFXManager>();
        if (vfxManager == null) vfxManager = character.AddComponent<WeaponVFXManager>();
        vfxManager.AutoLoadAssets();
        playerComp.VFXManager = vfxManager;
        EditorUtility.SetDirty(vfxManager);
        Debug.Log("[SetupSceneWeapons] WeaponVFXManager Character üzerine eklendi ve prefabları bağlandı.");

        // 7. WEAPON SWAY SISTEMI
        var swaySystem = character.GetComponent<WeaponSwaySystem>();
        if (swaySystem == null) swaySystem = character.AddComponent<WeaponSwaySystem>();
        playerComp.SwaySystem = swaySystem;
        EditorUtility.SetDirty(swaySystem);
        Debug.Log("[SetupSceneWeapons] WeaponSwaySystem Character üzerine eklendi ve bağlandı.");

        // 8. AK-74 CANLI ANIMASYON HIZ ARAYUZU (F8) VE YUKSEK MERMI
        playerComp.Total_Rifle_Ammo = 900;
        playerComp.Right_Current_Bullet_Rifle = playerComp.Max_Bullet_Rifle_Magazine;
        playerComp.Left_Current_Bullet_Rifle = playerComp.Max_Bullet_Rifle_Magazine;
        playerComp.Fire_Cooldown_Rifle = 0.065f;

        var rifleAnimUi = character.GetComponent<RifleAnimationTweakUI>();
        if (rifleAnimUi == null) rifleAnimUi = character.AddComponent<RifleAnimationTweakUI>();
        playerComp.RifleAnimUI = rifleAnimUi;
        EditorUtility.SetDirty(rifleAnimUi);
        Debug.Log("[SetupSceneWeapons] RifleAnimationTweakUI [F8] eklendi ve Rifle mermisi 30/900 olarak ayarlandı.");

        EditorUtility.SetDirty(character);
        EditorUtility.SetDirty(playerComp);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SetupSceneWeapons] Scene successfully saved with all weapon references and exclusivity!");
    }
}
