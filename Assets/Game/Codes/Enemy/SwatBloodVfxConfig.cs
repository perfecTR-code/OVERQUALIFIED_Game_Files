using UnityEngine;

/// <summary>
/// Holds serialized WarFX smoke texture references for EnemyBloodVFXSystem so runtime builds
/// and Play Mode don't depend solely on Editor AssetDatabase lookups.
/// Regenerated via Tools -> OVERQUALIFIED -> Setup SWAT Enemies.
/// </summary>
public class SwatBloodVfxConfig : ScriptableObject
{
    [Header("WarFX Smoke Textures (Assigned by SetupSwatEnemies / SetupRVFXBloodPack)")]
    public Texture2D smokeNoiseTexture;
    public Texture2D smokeSoftTexture;

    [Header("RVFX URP Splash Prefabs (0..7)")]
    // 0: Blood_Splash_01_URP
    // 1: Blood_Splash_02_URP
    // 2: Blood_Splash_03_URP
    // 3: Blood_Splash_04_URP
    // 4: Blood_Splash_05_URP
    // 5: Blood_Splash_01_WithGut_URP
    // 6: Blood_Splash_01_Continuous_URP
    // 7: Blood_Splash_02_Continuous_URP
    public GameObject[] rvfxSplashPrefabs;

    [Header("RVFX URP Decal Projector Prefabs (0..3: Static 01..04)")]
    public GameObject[] rvfxDecalProjectorPrefabs;

    [Header("RVFX URP Static Mesh Decal Fallbacks (0..3: Static 01..04)")]
    public GameObject[] rvfxStaticDecalPrefabs;

    [Header("RVFX URP Gut / Gore Prefabs")]
    public GameObject rvfxGutDirectionalPrefab;
    public GameObject rvfxGutSphericalPrefab;

    [Header("RVFX UI Camera Blood Screen Prefabs (0..3: BloodScreen_01..04)")]
    public GameObject[] rvfxBloodScreenPrefabs;
}
