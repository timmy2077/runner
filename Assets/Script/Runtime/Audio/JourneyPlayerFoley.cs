using UnityEngine;

// Uses actual ground movement, so waiting, air time and paused menus never generate footsteps.
[RequireComponent(typeof(PlayerController)), DisallowMultipleComponent]
public sealed class JourneyPlayerFoley : MonoBehaviour
{
    PlayerController player;
    Rigidbody2D body;
    float previousX, distance, airSeconds;
    bool initialized, hasGrounded, wasGrounded, wasSprinting;
    int lastVariant = -1;

    void Awake() { player = GetComponent<PlayerController>(); body = GetComponent<Rigidbody2D>(); }
    void LateUpdate()
    {
        float x = transform.position.x;
        float moved = initialized ? Mathf.Abs(x - previousX) : 0;
        previousX = x; initialized = true;
        var session = LifeJourneySession.Instance;
        var audio = JourneyAudio.Instance;
        if (session == null || !session.IsPlaying || audio == null || audio.Settings == null || player.MountedStroller != null)
        { distance = 0; return; }
        bool grounded = player.IsGrounded && body.velocity.y <= .1f;
        if (!grounded) airSeconds += Time.deltaTime;
        else
        {
            if (!wasGrounded && hasGrounded && airSeconds > .12f)
                JourneyAudio.Play(airSeconds > .85f ? "Land_Heavy" : "Land_Soft");
            airSeconds = 0; hasGrounded = true;
        }
        wasGrounded = grounded;
        bool sprinting = player.CanSprint && player.CurrentSpeed > player.moveSpeed + .5f;
        if (sprinting && !wasSprinting) JourneyAudio.Play("Sprint_Start");
        wasSprinting = sprinting;
        var stage = audio.Settings.FindStage(session.Profile.stage);
        if (!grounded || player.CurrentSpeed <= 0 || player.IsSlideActionActive || moved > 3 || !audio.Settings.footstepsEnabled || stage == null)
        { distance = 0; return; }
        distance += moved;
        if (distance < stage.stepDistance) return;
        distance %= Mathf.Max(.15f, stage.stepDistance);
        int variants = Mathf.Clamp(stage.footstepVariants, 1, 4);
        int next = Random.Range(0, variants);
        if (variants > 1 && next == lastVariant) next = (next + 1) % variants;
        lastVariant = next;
        JourneyAudio.Play(stage.footstepPrefix + (next + 1).ToString("00"));
    }
}
