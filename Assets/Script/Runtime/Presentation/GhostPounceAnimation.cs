using UnityEngine;

/// <summary>Visual attack trigger. Gameplay owns lane locking, movement and damage.</summary>
[DisallowMultipleComponent]
public sealed class GhostPounceAnimation : MonoBehaviour
{
    [SerializeField] Animator animator;
    public const float TelegraphSeconds = 0.68f;
    public const float ActiveEndSeconds = 0.92f;
    public const float Duration = 1.45f;

    public void Configure(Animator value) { animator = value; }

    [ContextMenu("播放黑影扑袭（运行时）")]
    public void PlayAttack()
    {
        if (!Application.isPlaying) return;
        if (animator == null) animator = GetComponent<Animator>();
        if (animator != null) animator.SetTrigger("Pounce");
    }
}
