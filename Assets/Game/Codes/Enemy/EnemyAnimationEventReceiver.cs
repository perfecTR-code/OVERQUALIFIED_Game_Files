using UnityEngine;

/// <summary>
/// StarterAssets / Mixamo animasyon kliplerindeki OnFootstep ve OnLand AnimationEvent'lerini
/// karşılayarak konsol uyarılarını önleyen hafif olay alıcısı.
/// </summary>
[DisallowMultipleComponent]
public class EnemyAnimationEventReceiver : MonoBehaviour
{
    private void OnFootstep(AnimationEvent animationEvent)
    {
    }

    private void OnLand(AnimationEvent animationEvent)
    {
    }
}
