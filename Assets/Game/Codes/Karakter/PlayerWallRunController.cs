using UnityEngine;

/// <summary>
/// Legacy inert stub kept solely so existing scene components do not log Missing Script warnings.
/// Wall-run, wall-jump, and extra air-jump systems have been removed from the game.
/// </summary>
[AddComponentMenu("")]
public class PlayerWallRunController : MonoBehaviour
{
    private void Awake()
    {
        Destroy(this);
    }
}
