using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Tek tıkla 2 bölgeli PrototypeArena.unity sahnesini kurar ve WarFX mor mermi izi sorununu düzeltir.
/// SampleScene.unity'ye dokunmaz; kopyasını alıp sadece sahne ortamını yeniden kurar,
/// Character (Player1), Canvas, ışık ve kamera ayarlarını birebir korur.
/// </summary>
public static class BuildPrototypeArena
{
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
    private const string PrototypeScenePath = "Assets/Scenes/PrototypeArena.unity";
    private const string ArenaMatDir = "Assets/Game/Materials/Arena";

    private static readonly string[] WarFxBulletHoleDirs =
    {
        "Assets/JMO Assets/WarFX/Desktop/Materials/Bullet Holes",
        "Assets/JMO Assets/WarFX/Mobile/Materials/Bullet Holes"
    };

    private static readonly string[] WarFxImpactPrefabs =
    {
        "Assets/JMO Assets/WarFX/_Effects/Bullet Impacts/+ Bullet Hole/Lit/WFX_BImpact Concrete + Hole Lit.prefab",
        "Assets/JMO Assets/WarFX/_Effects/Bullet Impacts/+ Bullet Hole/Lit/WFX_BImpact Metal + Hole Lit.prefab",
        "Assets/JMO Assets/WarFX/_Effects/Bullet Impacts/+ Bullet Hole/Lit/WFX_BImpact Wood + Hole Lit.prefab",
        "Assets/JMO Assets/WarFX/_Effects/Bullet Impacts/+ Bullet Hole/Lit/WFX_BImpact Dirt + Hole.prefab",
        "Assets/JMO Assets/WarFX/_Effects/Explosions/WFX_Explosion Small.prefab",
        "Assets/JMO Assets/WarFX/_Effects/MuzzleFlashes/FPS/WFX_MF FPS RIFLE1.prefab",
        "Assets/JMO Assets/WarFX/_Effects/MuzzleFlashes/FPS/WFX_MF FPS RIFLE2.prefab",
        "Assets/JMO Assets/WarFX/_Effects/MuzzleFlashes/4Planes/WFX_MF 4P RIFLE3.prefab"
    };

    [MenuItem("Tools/OVERQUALIFIED/Fix WarFX Purple Bullet Holes (URP)")]
    public static void RunFixWarFxMenu()
    {
        int count = FixWarFxBulletHoleMaterialsToUrp();
        EditorUtility.DisplayDialog(
            "WarFX URP Düzeltme",
            $"{count} adet WarFX mermi deliği / patlama materyali URP shader'a geçirildi (mor görünüm giderildi).",
            "Tamam");
    }

    public static int FixWarFxBulletHoleMaterialsToUrp()
    {
        Shader urpParticleUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (urpParticleUnlit == null) urpParticleUnlit = Shader.Find("Sprites/Default");

        var matPaths = new HashSet<string>();

        for (int d = 0; d < WarFxBulletHoleDirs.Length; d++)
        {
            if (!AssetDatabase.IsValidFolder(WarFxBulletHoleDirs[d])) continue;
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { WarFxBulletHoleDirs[d] });
            for (int g = 0; g < guids.Length; g++)
            {
                matPaths.Add(AssetDatabase.GUIDToAssetPath(guids[g]));
            }
        }

        for (int p = 0; p < WarFxImpactPrefabs.Length; p++)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WarFxImpactPrefabs[p]);
            if (prefab == null) continue;
            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                if (renderers[r] == null) continue;
                Material[] mats = renderers[r].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    string path = AssetDatabase.GetAssetPath(mats[m]);
                    if (!string.IsNullOrEmpty(path) && path.EndsWith(".mat"))
                    {
                        matPaths.Add(path);
                    }
                }
            }
        }

        int upgraded = 0;
        foreach (string path in matPaths)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;

            string curShader = mat.shader != null ? mat.shader.name : "";
            if (curShader.StartsWith("Universal Render Pipeline/")) continue;

            Texture mainTex = null;
            if (mat.HasProperty("_MainTex")) mainTex = mat.GetTexture("_MainTex");
            if (mainTex == null && mat.HasProperty("_BaseMap")) mainTex = mat.GetTexture("_BaseMap");

            Color tint = Color.white;
            if (mat.HasProperty("_TintColor")) tint = mat.GetColor("_TintColor");
            else if (mat.HasProperty("_BaseColor")) tint = mat.GetColor("_BaseColor");
            else if (mat.HasProperty("_Color")) tint = mat.GetColor("_Color");

            string lowerShader = curShader.ToLowerInvariant();
            string lowerName = mat.name.ToLowerInvariant();
            bool isAdditive = lowerShader.Contains("add")
                || lowerName.Contains("flame")
                || lowerName.Contains("fire")
                || lowerName.Contains("spark")
                || lowerName.Contains("muzzle")
                || lowerName.Contains("flash");

            mat.shader = urpParticleUnlit;
            if (mainTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", isAdditive ? 2f : 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", isAdditive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", 0f);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;

            EditorUtility.SetDirty(mat);
            upgraded++;
        }

        if (upgraded > 0)
        {
            AssetDatabase.SaveAssets();
        }
        return upgraded;
    }

    [MenuItem("Tools/OVERQUALIFIED/Build Prototype Arena Scene (PrototypeArena.unity)", false, 1)]
    public static void BuildPrototypeArenaScene()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Play Mode Aktif", "Lütfen önce Play Mode'dan çık.", "Tamam");
            return;
        }

        if (!File.Exists(SampleScenePath))
        {
            EditorUtility.DisplayDialog("Hata", $"Kaynak sahne bulunamadı: {SampleScenePath}", "Tamam");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        int fixedWarFx = FixWarFxBulletHoleMaterialsToUrp();

        // Açık sahne PrototypeArena ise önce SampleScene'e geç ki eski kopya temizce silinebilsin
        Scene current = EditorSceneManager.GetActiveScene();
        if (current.IsValid() && current.path == PrototypeScenePath)
        {
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PrototypeScenePath) != null || File.Exists(PrototypeScenePath))
        {
            AssetDatabase.DeleteAsset(PrototypeScenePath);
        }

        // SampleScene'e hiç dokunmadan temiz kopya aç
        bool copied = AssetDatabase.CopyAsset(SampleScenePath, PrototypeScenePath);
        if (!copied)
        {
            EditorUtility.DisplayDialog("Kopyalama Hatası", $"PrototypeArena.unity oluşturulamadı:\n{SampleScenePath} -> {PrototypeScenePath}", "Tamam");
            return;
        }
        AssetDatabase.Refresh();

        Scene scene = EditorSceneManager.OpenScene(PrototypeScenePath, OpenSceneMode.Single);

        CleanNonEssentialRoots(scene);
        EnsureFolder("Assets/Game/Materials");
        EnsureFolder(ArenaMatDir);

        Material matFloor = CreateArenaMat("Arena_ConcreteFloor", new Color(0.22f, 0.24f, 0.27f));
        Material matWall = CreateArenaMat("Arena_SlateWall", new Color(0.32f, 0.35f, 0.40f));
        Material matDark = CreateArenaMat("Arena_DarkTrim", new Color(0.14f, 0.16f, 0.19f));
        Material matOrange = CreateArenaMat("Arena_TacticalOrange", new Color(0.84f, 0.40f, 0.14f));
        Material matCyan = CreateArenaMat("Arena_ParkourCyan", new Color(0.12f, 0.78f, 0.92f));
        Material matBtnToParkour = CreateArenaGlowMat("Arena_BtnToParkour", new Color(0.10f, 0.90f, 1.0f));
        Material matBtnToCombat = CreateArenaGlowMat("Arena_BtnToCombat", new Color(1.0f, 0.28f, 0.16f));
        Material matCrate = CreateArenaMat("Arena_WoodCrate", new Color(0.56f, 0.40f, 0.22f));
        Material matGlass = CreateArenaGlassMat("Arena_TestGlass", new Color(0.45f, 0.78f, 0.95f, 0.24f));

        // =========================================================================
        // BÖLGE 1: ÇATIŞMA ARENASI (0, 0, 0) — 28m x 28m
        // =========================================================================
        GameObject combatRoot = new GameObject("CombatArena_Root");
        BuildBox(combatRoot.transform, "CombatFloor", new Vector3(0f, -0.25f, 0f), new Vector3(28f, 0.5f, 28f), matFloor);

        // Dış Duvarlar
        BuildBox(combatRoot.transform, "Wall_North", new Vector3(0f, 3.25f, 14.25f), new Vector3(29f, 6.5f, 0.5f), matWall);
        BuildBox(combatRoot.transform, "Wall_South", new Vector3(0f, 3.25f, -14.25f), new Vector3(29f, 6.5f, 0.5f), matWall);
        BuildBox(combatRoot.transform, "Wall_East", new Vector3(14.25f, 3.25f, 0f), new Vector3(0.5f, 6.5f, 28f), matWall);
        BuildBox(combatRoot.transform, "Wall_West", new Vector3(-14.25f, 3.25f, 0f), new Vector3(0.5f, 6.5f, 28f), matWall);

        // Orta Taktik Killhouse (2 kapılı siper yapısı)
        BuildBox(combatRoot.transform, "Killhouse_North", new Vector3(0f, 1.8f, 3.5f), new Vector3(7.2f, 3.6f, 0.55f), matDark);
        BuildBox(combatRoot.transform, "Killhouse_West", new Vector3(-3.6f, 1.8f, 0f), new Vector3(0.55f, 3.6f, 3.8f), matDark);
        BuildBox(combatRoot.transform, "Killhouse_East", new Vector3(3.6f, 1.8f, 0f), new Vector3(0.55f, 3.6f, 3.8f), matDark);

        // Siper Blokları & Sütunlar
        BuildBox(combatRoot.transform, "Cover_SW", new Vector3(-6.8f, 0.85f, -5.5f), new Vector3(3.2f, 1.7f, 0.9f), matOrange);
        BuildBox(combatRoot.transform, "Cover_SE", new Vector3(6.8f, 0.85f, -5.5f), new Vector3(3.2f, 1.7f, 0.9f), matOrange);
        BuildBox(combatRoot.transform, "Cover_NW", new Vector3(-8.2f, 1.0f, 6.5f), new Vector3(2.8f, 2.0f, 1.2f), matDark);
        BuildBox(combatRoot.transform, "Cover_NE", new Vector3(8.2f, 1.0f, 6.5f), new Vector3(2.8f, 2.0f, 1.2f), matDark);
        BuildBox(combatRoot.transform, "Pillar_W", new Vector3(-9.5f, 3.25f, 0f), new Vector3(1.4f, 6.5f, 1.4f), matWall);
        BuildBox(combatRoot.transform, "Pillar_E", new Vector3(9.5f, 3.25f, 0f), new Vector3(1.4f, 6.5f, 1.4f), matWall);

        // Yüksek Balkon + Rampa (Batı Tarafı)
        BuildBox(combatRoot.transform, "Combat_Balcony", new Vector3(-11.4f, 2.2f, 6.5f), new Vector3(4.4f, 0.4f, 9.0f), matDark);
        BuildRamp(combatRoot.transform, "Combat_Ramp", new Vector3(-11.4f, 1.0f, -1.5f), new Vector3(3.2f, 0.35f, 7.6f), 17f, matOrange);

        // Çatışma Arenası Işıkları
        CreateArenaLight(combatRoot.transform, "CombatLight_1", new Vector3(-6f, 5.4f, -6f), 18f, 22f, Color.white);
        CreateArenaLight(combatRoot.transform, "CombatLight_2", new Vector3(6f, 5.4f, -6f), 18f, 22f, Color.white);
        CreateArenaLight(combatRoot.transform, "CombatLight_3", new Vector3(-6f, 5.4f, 7f), 18f, 22f, new Color(0.95f, 0.97f, 1.0f));
        CreateArenaLight(combatRoot.transform, "CombatLight_4", new Vector3(6f, 5.4f, 7f), 18f, 22f, new Color(1.0f, 0.94f, 0.86f));

        // Player Spawn & Enemy Wave Spawnları
        GameObject combatPlayerSpawn = new GameObject("CombatPlayerSpawn");
        combatPlayerSpawn.transform.SetParent(combatRoot.transform, false);
        combatPlayerSpawn.transform.SetPositionAndRotation(new Vector3(0f, 1.05f, -11.2f), Quaternion.identity);

        Vector3[] enemyOffsets =
        {
            new Vector3(-7.5f, 0.05f, 10.5f),
            new Vector3(0f, 0.05f, 11.0f),
            new Vector3(7.5f, 0.05f, 10.5f),
            new Vector3(-10.5f, 0.05f, 1.5f),
            new Vector3(10.5f, 0.05f, 1.5f),
            new Vector3(0f, 0.05f, 6.2f)
        };
        Transform[] enemySpawnTransforms = new Transform[enemyOffsets.Length];
        for (int i = 0; i < enemyOffsets.Length; i++)
        {
            GameObject sp = new GameObject("EnemySpawn_" + (i + 1));
            sp.transform.SetParent(combatRoot.transform, false);
            sp.transform.position = enemyOffsets[i];
            enemySpawnTransforms[i] = sp.transform;
        }

        // Çatışma -> Parkur & Test Salonu Vurulabilir Düğmesi
        BuildTeleportConsole(
            combatRoot.transform,
            "TeleportToParkour_Console",
            new Vector3(4.6f, 0f, -11.8f),
            Quaternion.Euler(0f, 180f, 0f),
            PrototypeArenaManager.ArenaZone.ParkourAndTestHall,
            "PARKUR & TEST ODASI\n[ATEŞ ET / E]",
            new Color(0.10f, 0.90f, 1.0f),
            matDark,
            matBtnToParkour);

        // NavMesh Bake (Sadece CombatArena çocukları)
        NavMeshSurface surface = combatRoot.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        EditorUtility.SetDirty(surface);

        // =========================================================================
        // BÖLGE 2: PARKUR & ANİMASYON TEST SALONU (80, 0, 0) — 38m x 28m
        // =========================================================================
        const float px = 80f;
        GameObject parkourRoot = new GameObject("ParkourHall_Root");
        BuildBox(parkourRoot.transform, "ParkourFloor", new Vector3(px, -0.25f, 0f), new Vector3(38f, 0.5f, 28f), matFloor);

        // Dış Duvarlar (9.5m yüksek tavan)
        BuildBox(parkourRoot.transform, "Parkour_North", new Vector3(px, 4.75f, 14.25f), new Vector3(39f, 9.5f, 0.5f), matWall);
        BuildBox(parkourRoot.transform, "Parkour_South", new Vector3(px, 4.75f, -14.25f), new Vector3(39f, 9.5f, 0.5f), matWall);
        BuildBox(parkourRoot.transform, "Parkour_East", new Vector3(px + 19.25f, 4.75f, 0f), new Vector3(0.5f, 9.5f, 28f), matWall);
        BuildBox(parkourRoot.transform, "Parkour_West", new Vector3(px - 19.25f, 4.75f, 0f), new Vector3(0.5f, 9.5f, 28f), matWall);

        // 2A) Sol Taraf: Wall-Run Koridoru (Karşılıklı uzun dikey duvarlar + şerit)
        BuildBox(parkourRoot.transform, "WallRun_WallL", new Vector3(px - 15.2f, 2.75f, 2.5f), new Vector3(0.6f, 5.5f, 16.5f), matWall);
        BuildBox(parkourRoot.transform, "WallRun_StripeL", new Vector3(px - 14.88f, 2.5f, 2.5f), new Vector3(0.06f, 0.22f, 16.2f), matCyan, withCollider: false);
        BuildBox(parkourRoot.transform, "WallRun_WallR", new Vector3(px - 9.2f, 2.75f, 2.5f), new Vector3(0.6f, 5.5f, 16.5f), matWall);
        BuildBox(parkourRoot.transform, "WallRun_StripeR", new Vector3(px - 9.52f, 2.5f, 2.5f), new Vector3(0.06f, 0.22f, 16.2f), matCyan, withCollider: false);
        BuildBox(parkourRoot.transform, "WallRun_EndPlatform", new Vector3(px - 12.2f, 2.4f, 12.0f), new Vector3(6.6f, 0.5f, 3.2f), matDark);
        BuildRamp(parkourRoot.transform, "WallRun_ReturnRamp", new Vector3(px - 6.8f, 1.15f, 12.0f), new Vector3(2.8f, 0.3f, 4.8f), -22f, matOrange, yaw: 90f);

        // 2B) Orta Taraf: Wall-Jump Kulesi & Yüksek Platform
        BuildBox(parkourRoot.transform, "WallJump_ShaftL", new Vector3(px - 2.2f, 4.0f, 5.2f), new Vector3(0.6f, 8.0f, 7.5f), matDark);
        BuildBox(parkourRoot.transform, "WallJump_ShaftR", new Vector3(px + 2.0f, 4.0f, 5.2f), new Vector3(0.6f, 8.0f, 7.5f), matDark);
        BuildBox(parkourRoot.transform, "WallJump_StripeL", new Vector3(px - 1.88f, 4.2f, 5.2f), new Vector3(0.06f, 0.22f, 7.2f), matOrange, withCollider: false);
        BuildBox(parkourRoot.transform, "WallJump_StripeR", new Vector3(px + 1.68f, 4.2f, 5.2f), new Vector3(0.06f, 0.22f, 7.2f), matOrange, withCollider: false);
        BuildBox(parkourRoot.transform, "WallJump_TopDeck", new Vector3(px - 0.1f, 4.4f, 11.4f), new Vector3(5.6f, 0.45f, 4.0f), matOrange);
        BuildBox(parkourRoot.transform, "StepBlock_1", new Vector3(px - 4.4f, 0.6f, -3.5f), new Vector3(2.0f, 1.2f, 2.0f), matDark);
        BuildBox(parkourRoot.transform, "StepBlock_2", new Vector3(px - 4.4f, 1.2f, -1.0f), new Vector3(2.0f, 2.4f, 2.0f), matDark);

        // 2C) Sağ Taraf: Slide Alt Geçidi + Tekmelenecek Sandıklar
        BuildSlideArch(parkourRoot.transform, "SlideArch_1", new Vector3(px + 9.5f, 0f, -5.0f), 1.25f, matDark, matOrange);
        BuildSlideArch(parkourRoot.transform, "SlideArch_2", new Vector3(px + 9.5f, 0f, 0.0f), 1.25f, matDark, matOrange);

        for (int c = 0; c < 4; c++)
        {
            GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "KickCrate_" + (c + 1);
            crate.transform.SetParent(parkourRoot.transform, false);
            crate.transform.position = new Vector3(px + 7.2f + (c % 2) * 1.4f, 0.48f, -1.5f + (c / 2) * 1.6f);
            crate.transform.localScale = new Vector3(0.85f, 0.85f, 0.85f);
            crate.GetComponent<Renderer>().sharedMaterial = matCrate;
            Rigidbody crb = crate.AddComponent<Rigidbody>();
            crb.mass = 12f;
        }

        // 2D) Kuzey-Doğu Köşe: Sabit Animasyon & Silah Test Standı (1 Bot)
        Vector3 boothCenter = new Vector3(px + 12.2f, 0f, 9.0f);
        BuildBox(parkourRoot.transform, "TestBooth_Dais", boothCenter + new Vector3(0f, 0.10f, 0f), new Vector3(4.6f, 0.20f, 4.6f), matDark);
        BuildBox(parkourRoot.transform, "TestBooth_GlassBack", boothCenter + new Vector3(0f, 2.0f, 2.2f), new Vector3(4.5f, 3.6f, 0.10f), matGlass);
        BuildBox(parkourRoot.transform, "TestBooth_GlassL", boothCenter + new Vector3(-2.2f, 2.0f, 0f), new Vector3(0.10f, 3.6f, 4.4f), matGlass);
        BuildBox(parkourRoot.transform, "TestBooth_GlassR", boothCenter + new Vector3(2.2f, 2.0f, 0f), new Vector3(0.10f, 3.6f, 4.4f), matGlass);
        CreateSignText(parkourRoot.transform, "TestBooth_Sign", boothCenter + new Vector3(0f, 4.25f, 2.15f), Quaternion.Euler(0f, 180f, 0f),
            "SABİT TEST BOTU\n[F4] → Silah & Poz", new Color(0.55f, 0.92f, 1.0f));
        CreateArenaLight(parkourRoot.transform, "TestBooth_Light", boothCenter + new Vector3(0f, 4.6f, -0.8f), 14f, 20f, Color.white);

        GameObject dummyStage = new GameObject("DummyStagePoint");
        dummyStage.transform.SetParent(parkourRoot.transform, false);
        dummyStage.transform.SetPositionAndRotation(boothCenter + new Vector3(0f, 0.22f, 0f), Quaternion.Euler(0f, 180f, 0f));

        GameObject shooterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Enemies/SWAT_Shooter.prefab");
        EnemyAI studioDummyAi = null;
        if (shooterPrefab != null)
        {
            GameObject dummyGo = (GameObject)PrefabUtility.InstantiatePrefab(shooterPrefab, parkourRoot.transform);
            dummyGo.name = "StudioDummy_SWAT_Shooter";
            dummyGo.transform.SetPositionAndRotation(dummyStage.transform.position, dummyStage.transform.rotation);
            studioDummyAi = dummyGo.GetComponent<EnemyAI>();
            EnemyHealth dummyHealth = dummyGo.GetComponent<EnemyHealth>();
            if (dummyHealth != null) dummyHealth.isImmortal = true;
        }

        // Parkur Salonu Genel Işıkları
        CreateArenaLight(parkourRoot.transform, "ParkourLight_1", new Vector3(px - 10f, 7.2f, -3f), 26f, 30f, Color.white);
        CreateArenaLight(parkourRoot.transform, "ParkourLight_2", new Vector3(px + 2f, 7.2f, 0f), 26f, 30f, Color.white);
        CreateArenaLight(parkourRoot.transform, "ParkourLight_3", new Vector3(px + 11f, 7.2f, -4f), 24f, 28f, Color.white);

        // Parkur Spawn + Geri Dönüş Düğmesi
        GameObject parkourPlayerSpawn = new GameObject("ParkourPlayerSpawn");
        parkourPlayerSpawn.transform.SetParent(parkourRoot.transform, false);
        parkourPlayerSpawn.transform.SetPositionAndRotation(new Vector3(px, 1.05f, -11.2f), Quaternion.identity);

        BuildTeleportConsole(
            parkourRoot.transform,
            "TeleportToCombat_Console",
            new Vector3(px + 5.2f, 0f, -11.8f),
            Quaternion.Euler(0f, 180f, 0f),
            PrototypeArenaManager.ArenaZone.CombatArena,
            "ÇATIŞMA ARENASI\n[ATEŞ ET / E]",
            new Color(1.0f, 0.28f, 0.16f),
            matDark,
            matBtnToCombat);

        // =========================================================================
        // OYUNCU KONUMU & YÖNETİCİ BAĞLANTISI
        // =========================================================================
        Player1 player = Object.FindFirstObjectByType<Player1>();
        if (player != null)
        {
            player.transform.SetPositionAndRotation(combatPlayerSpawn.transform.position, Quaternion.identity);
            EditorUtility.SetDirty(player.transform);
        }

        GameObject mgrGo = new GameObject("_PrototypeArenaManager");
        PrototypeArenaManager mgr = mgrGo.AddComponent<PrototypeArenaManager>();
        mgr.combatPlayerSpawn = combatPlayerSpawn.transform;
        mgr.parkourPlayerSpawn = parkourPlayerSpawn.transform;
        mgr.combatEnemySpawnPoints = enemySpawnTransforms;
        mgr.studioDummyBot = studioDummyAi;
        mgr.dummyStagePoint = dummyStage.transform;
        mgr.rusherPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Enemies/SWAT_Rusher.prefab");
        mgr.shooterPrefab = shooterPrefab;
        mgr.skirmisherPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Enemies/SWAT_Skirmisher.prefab");

        // Build Settings: PrototypeArena'yı 0. sıraya koy (arkadaşa .exe alınca direkt bundan başlar)
        RegisterSceneFirstInBuildSettings(PrototypeScenePath);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        EditorUtility.DisplayDialog(
            "PrototypeArena.unity Hazır!",
            $"2 bölgeli prototip arenası kuruldu ve kaydedildi!\n\n" +
            $"• WarFX Düzeltilen Materyal: {fixedWarFx}\n" +
            $"• Bölge 1 (Başlangıç): Çatışma Arenası (Dalga döngüsü)\n" +
            $"• Bölge 2: Parkur & Sabit SWAT Test Botu ([F4])\n" +
            $"• Build Settings index 0: PrototypeArena.unity",
            "Süper");
    }

    [MenuItem("Tools/OVERQUALIFIED/Open PrototypeArena Scene", false, 2)]
    public static void OpenPrototypeArenaScene()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Play Mode Aktif", "Lütfen önce Play Mode'dan çık.", "Tamam");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        if (!File.Exists(PrototypeScenePath))
        {
            if (EditorUtility.DisplayDialog(
                "PrototypeArena Bulunamadı",
                "PrototypeArena.unity henüz oluşturulmamış.\nŞimdi kurup açayım mı?",
                "Evet, Kur ve Aç", "İptal"))
            {
                BuildPrototypeArenaScene();
            }
            return;
        }

        EditorSceneManager.OpenScene(PrototypeScenePath, OpenSceneMode.Single);
    }

    [MenuItem("Tools/OVERQUALIFIED/Open Original SampleScene", false, 3)]
    public static void OpenOriginalSampleScene()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Play Mode Aktif", "Lütfen önce Play Mode'dan çık.", "Tamam");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        if (!File.Exists(SampleScenePath))
        {
            EditorUtility.DisplayDialog("Hata", $"Kaynak sahne bulunamadı: {SampleScenePath}", "Tamam");
            return;
        }

        EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
    }

    private static void CleanNonEssentialRoots(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject go = roots[i];
            if (go == null) continue;
            if (ShouldPreserveRoot(go)) continue;
            Object.DestroyImmediate(go);
        }
    }

    private static bool ShouldPreserveRoot(GameObject go)
    {
        if (go.GetComponentInChildren<Player1>(true) != null) return true;
        if (go.GetComponentInChildren<Camera>(true) != null) return true;
        if (go.GetComponentInChildren<AudioListener>(true) != null) return true;
        if (go.GetComponentInChildren<Canvas>(true) != null) return true;
        if (go.GetComponentInChildren<EventSystem>(true) != null) return true;
        if (go.GetComponentInChildren<WeaponVFXManager>(true) != null) return true;
        if (go.GetComponentInChildren<WeaponSwaySystem>(true) != null) return true;
        if (go.GetComponentInChildren<RifleAnimationTweakUI>(true) != null) return true;
        if (go.GetComponentInChildren<AudioTweakUI>(true) != null) return true;
        if (go.GetComponentInChildren<ArmatureDepthTweakUI>(true) != null) return true;
        if (go.GetComponentInChildren<DynamicCrosshairSystem>(true) != null) return true;
        if (go.GetComponentInChildren<EnemyArenaSpawnerUI>(true) != null) return true;
        if (go.GetComponentInChildren<EnemyCombatManager>(true) != null) return true;
        if (go.GetComponentInChildren<CombatFeedbackUI>(true) != null) return true;
        if (go.GetComponentInChildren<SlowMotionController>(true) != null) return true;

        Light[] lights = go.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null && lights[i].type == LightType.Directional) return true;
        }

        Component[] comps = go.GetComponentsInChildren<Component>(true);
        for (int i = 0; i < comps.Length; i++)
        {
            if (comps[i] != null && comps[i].GetType().Name.Contains("Volume"))
            {
                return true;
            }
        }
        return false;
    }

    private static void RegisterSceneFirstInBuildSettings(string scenePath)
    {
        var list = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(scenePath, true)
        };

        EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
        for (int i = 0; i < existing.Length; i++)
        {
            if (existing[i].path != scenePath)
            {
                list.Add(existing[i]);
            }
        }
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static void BuildTeleportConsole(
        Transform parent,
        string name,
        Vector3 pos,
        Quaternion rot,
        PrototypeArenaManager.ArenaZone destination,
        string signLabel,
        Color glowColor,
        Material matBase,
        Material matButton)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.SetPositionAndRotation(pos, rot);

        BuildBox(root.transform, "Pedestal", new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 1.1f, 0.65f), matBase);

        GameObject btn = GameObject.CreatePrimitive(PrimitiveType.Cube);
        btn.name = "ShootButton";
        btn.transform.SetParent(root.transform, false);
        btn.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        btn.transform.localScale = new Vector3(0.95f, 0.65f, 0.40f);
        btn.GetComponent<Renderer>().sharedMaterial = matButton;

        ArenaTeleportButton tele = btn.AddComponent<ArenaTeleportButton>();
        tele.destinationZone = destination;
        tele.buttonRenderer = btn.GetComponent<Renderer>();
        tele.idleColor = glowColor;

        CreateSignText(root.transform, "ConsoleLabel", new Vector3(0f, 2.25f, -0.22f), Quaternion.identity, signLabel, glowColor);
        CreateArenaLight(root.transform, "ConsoleGlow", new Vector3(0f, 1.6f, -0.6f), 4f, 6f, glowColor);
    }

    private static void BuildSlideArch(Transform parent, string name, Vector3 basePos, float clearanceY, Material pillarMat, Material warnMat)
    {
        GameObject arch = new GameObject(name);
        arch.transform.SetParent(parent, false);
        arch.transform.position = basePos;

        BuildBox(arch.transform, "PillarL", new Vector3(-2.3f, 1.6f, 0f), new Vector3(0.5f, 3.2f, 0.6f), pillarMat);
        BuildBox(arch.transform, "PillarR", new Vector3(2.3f, 1.6f, 0f), new Vector3(0.5f, 3.2f, 0.6f), pillarMat);
        float beamHeight = 1.4f;
        BuildBox(arch.transform, "TopBeam", new Vector3(0f, clearanceY + beamHeight * 0.5f, 0f), new Vector3(5.1f, beamHeight, 0.6f), pillarMat);
        BuildBox(arch.transform, "WarnStripe", new Vector3(0f, clearanceY + 0.08f, -0.32f), new Vector3(4.2f, 0.14f, 0.05f), warnMat, withCollider: false);
    }

    private static GameObject BuildBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool withCollider = true)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (!withCollider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    private static GameObject BuildRamp(Transform parent, string name, Vector3 localPos, Vector3 scale, float pitchX, Material mat, float yaw = 0f)
    {
        GameObject go = BuildBox(parent, name, localPos, scale, mat);
        go.transform.localRotation = Quaternion.Euler(pitchX, yaw, 0f);
        return go;
    }

    private static void CreateArenaLight(Transform parent, string name, Vector3 localPos, float intensity, float range, Color col)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.intensity = intensity;
        l.range = range;
        l.color = col;
        l.shadows = LightShadows.None;
    }

    private static void CreateSignText(Transform parent, string name, Vector3 localPos, Quaternion localRot, string text, Color col)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.alignment = TextAlignment.Center;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.fontSize = 48;
        tm.characterSize = 0.06f;
        tm.fontStyle = FontStyle.Bold;
        tm.color = col;
    }

    private static Material CreateArenaMat(string name, Color col)
    {
        string path = $"{ArenaMatDir}/{name}.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) urpLit = Shader.Find("Standard");

        Material mat = existing != null ? existing : new Material(urpLit);
        mat.shader = urpLit;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);

        if (existing == null) AssetDatabase.CreateAsset(mat, path);
        else EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateArenaGlowMat(string name, Color col)
    {
        Material mat = CreateArenaMat(name, col);
        mat.EnableKeyword("_EMISSION");
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", col * 1.8f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateArenaGlassMat(string name, Color col)
    {
        Material mat = CreateArenaMat(name, col);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.90f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = 3000;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        string parent = Path.GetDirectoryName(folderPath).Replace("\\", "/");
        string name = Path.GetFileName(folderPath);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
