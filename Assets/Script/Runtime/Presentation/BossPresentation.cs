using System.Collections.Generic;
using UnityEngine;

// Only Visual is animated; Appearance handles size and the root belongs to gameplay.
[DisallowMultipleComponent]
public sealed class BossPresentation : MonoBehaviour
{
    [SerializeField] Transform appearance;
    [SerializeField] SpriteRenderer visual;
    [SerializeField] Animator animator;
    AnimatorOverrideController overrides;
    RuntimeAnimatorController template;
    BossFormDefinition form;
    Sprite fallback;
    float height = 2.2f, normalSpeed = 1;
    bool paused;
    Bounds contentBounds;
    readonly Dictionary<Sprite, Vector2[]> spriteVertices = new Dictionary<Sprite, Vector2[]>();
    public SpriteRenderer Renderer => visual;
    public float VisualHeight => height;
    public bool FlipX => form != null && form.flipX;
    // Renderer.bounds includes the transparent canvas. Measure the actual sprite mesh
    // after animation and mirroring so screen margins follow the character's body.
    public Bounds VisibleBounds
    {
        get
        {
            if (visual == null) return new Bounds(transform.position, Vector3.zero);
            var sprite = visual.sprite;
            if (sprite == null) return visual.bounds;
            if (!spriteVertices.TryGetValue(sprite, out var vertices))
            {
                vertices = sprite.vertices;
                spriteVertices.Add(sprite, vertices);
            }
            if (vertices.Length == 0) return visual.bounds;
            var bounds = new Bounds();
            for (int i = 0; i < vertices.Length; i++)
            {
                var vertex = vertices[i];
                var point = visual.transform.TransformPoint(new Vector3(
                    visual.flipX ? -vertex.x : vertex.x, visual.flipY ? -vertex.y : vertex.y, 0));
                if (i == 0) bounds = new Bounds(point, Vector3.zero);
                else bounds.Encapsulate(point);
            }
            return bounds;
        }
    }

    public void ConfigureReferences(Transform mount, SpriteRenderer renderer, Animator value)
    { appearance = mount; visual = renderer; animator = value; }

    public void Configure(BossFormDefinition value, Sprite fallbackSprite, float fallbackHeight)
    {
        form = value;
        fallback = value != null && value.sprite != null ? value.sprite : fallbackSprite;
        height = value != null ? value.visualHeight : fallbackHeight;
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;
        visual.sprite = fallback;
        contentBounds = fallback != null ? fallback.bounds : new Bounds(Vector3.zero,Vector3.one);
        // Tight sprite vertices exclude transparent padding in imported character sheets.
        // Keep the original frames and animation references; normalize only the appearance mount.
        if (fallback != null && fallback.vertices.Length > 0)
        {
            var vertices = fallback.vertices;
            contentBounds = new Bounds(vertices[0], Vector3.zero);
            foreach (var vertex in vertices) contentBounds.Encapsulate(vertex);
        }
        if (template == null && animator != null) template = animator.runtimeAnimatorController;
        if (template != null)
        {
            if (overrides == null) overrides = new AnimatorOverrideController(template);
            var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            overrides.GetOverrides(clips);
            for (int i = 0; i < clips.Count; i++)
            {
                var key = clips[i].Key;
                AnimationClip replacement = null;
                foreach (BossAnimationState state in System.Enum.GetValues(typeof(BossAnimationState)))
                    if (key.name == "BossSlot_" + state) replacement = Clip(state);
                clips[i] = new KeyValuePair<AnimationClip, AnimationClip>(key, replacement);
            }
            overrides.ApplyOverrides(clips);
            animator.runtimeAnimatorController = overrides;
            animator.Rebind();
        }
        visual.sprite = fallback;
        SetDisplay(1, Color.white);
        Play(BossAnimationState.Idle);
    }

    AnimationClip Clip(BossAnimationState state)
    {
        var animations = form != null ? form.animations : null;
        if (animations == null) return null;
        var clip = animations.Get(state);
        // Missing actions use idle; transform/death keep the sprite still.
        return clip != null ? clip : state == BossAnimationState.Transform || state == BossAnimationState.Death
            ? null : animations.idle;
    }

    public void Play(BossAnimationState state, float duration = 0)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        var clip = form != null && form.animations != null ? form.animations.Get(state) : null;
        if (clip == null && (state == BossAnimationState.Transform || state == BossAnimationState.Death))
        {
            normalSpeed = 0;
            animator.speed = 0;
            return;
        }
        normalSpeed = clip != null && !clip.isLooping && duration > 0 ? clip.length / duration : 1;
        animator.speed = paused ? 0 : normalSpeed;
        animator.Play(state.ToString(), 0, 0);
        animator.Update(0);
    }

    public void SetPaused(bool value)
    {
        paused = value;
        if (animator != null) animator.speed = value ? 0 : normalSpeed;
    }

    public void SetDisplay(float scale, Color color)
    {
        float size = fallback != null ? height / Mathf.Max(0.01f, contentBounds.size.y) : 1;
        var mountScale = new Vector3(FlipX ? -size : size, size, size) * scale;
        appearance.localScale = mountScale;
        // Mirror the complete animated mount, including authored pounce translation.
        appearance.localPosition = -Vector3.Scale(contentBounds.center, mountScale);
        visual.color = color;
    }

    void OnDestroy()
    {
        if (overrides == null) return;
        if (Application.isPlaying) Destroy(overrides); else DestroyImmediate(overrides);
    }
}
