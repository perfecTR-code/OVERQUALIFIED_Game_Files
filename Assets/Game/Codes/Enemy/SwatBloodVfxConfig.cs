using UnityEngine;

/// <summary>
/// Holds serialized WarFX smoke texture references for EnemyBloodVFXSystem so runtime builds
/// and Play Mode don't depend solely on Editor AssetDatabase lookups.
/// Regenerated via Tools -> OVERQUALIFIED -> Setup SWAT Enemies.
/// </summary>
public class SwatBloodVfxConfig : ScriptableObject
{
    [Header("WarFX Smoke Textures (Assigned by SetupSwatEnemies)")]
    public Texture2D smokeNoiseTexture;
    public Texture2D smokeSoftTexture;
}
