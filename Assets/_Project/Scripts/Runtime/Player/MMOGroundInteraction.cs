using UnityEngine;

namespace RPGClone.Player
{
    public enum MMOGroundPose : byte { Standing, Looting, Seated, Using }

    // Each state samples its own motion-time parameter, including while fading.
    // Keeping progress here allows a short-lived window to reverse mid-kneel.
    internal sealed class MMOGroundInteraction
    {
        private static readonly int Locomotion = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int Loot = Animator.StringToHash("Base Layer.Loot");
        private static readonly int UseStart = Animator.StringToHash("Base Layer.UseStandingStart");
        private static readonly int UseLoop = Animator.StringToHash("Base Layer.UseStandingLoop");
        private static readonly int Down = Animator.StringToHash("Base Layer.SitGroundDown");
        private static readonly int Up = Animator.StringToHash("Base Layer.SitGroundUp");
        private static readonly int LootTime = Animator.StringToHash("LootPhase");
        private static readonly int DownTime = Animator.StringToHash("SitGroundDownPhase");
        private static readonly int UpTime = Animator.StringToHash("SitGroundUpPhase");
        private int state;
        private float phase;
        private bool interrupted;
        private MMOGroundPose requested;
        public bool UsingHands => state == UseStart || state == UseLoop;

        internal static MMOGroundPose Resolve(bool seated, bool working, bool looting)
        {
            if (seated) return MMOGroundPose.Seated;
            if (working) return MMOGroundPose.Using;
            return looting ? MMOGroundPose.Looting : MMOGroundPose.Standing;
        }

        public void Request(MMOGroundPose pose)
        {
            if (pose != requested) interrupted = false;
            requested = pose;
        }

        public void Reset()
        {
            requested = MMOGroundPose.Standing;
            state = 0;
            interrupted = false;
        }

        public void Tick(Animator animator, bool moving, bool unavailable, float dt)
        {
            if (state == 0 && requested == MMOGroundPose.Standing) return;
            if (!animator.isInitialized || animator.runtimeAnimatorController == null) return;
            int playing = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0).fullPathHash
                : animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
            if (state == UseStart && playing == UseLoop) state = UseLoop;
            if (state != 0 && playing != state)
            {
                // A cast, attack, hit or jump has taken over the base layer.
                state = 0;
                interrupted = true;
            }
            if (unavailable || moving)
            {
                // Remote movement interpolation can trail the first accepted use pose.
                // Wait for planted feet before starting, but still cancel an active use.
                if (state == 0 && requested == MMOGroundPose.Using) return;
                interrupted = true;
                if (state != 0)
                {
                    if (state == Down && phase >= .99f && !unavailable)
                    {
                        // Match the seated endpoint and blend out as movement begins.
                        animator.SetFloat(UpTime, 0f);
                        animator.Play(Up, 0, 0f);
                        state = Up;
                        phase = 0f;
                    }
                    if (state == Up && !unavailable)
                    {
                        phase = Mathf.Min(1f, phase + dt / .14f);
                        animator.SetFloat(UpTime, phase);
                        if (phase < .55f) return;
                    }
                    Exit(animator, .075f);
                }
                return;
            }

            MMOGroundPose target = interrupted ? MMOGroundPose.Standing : requested;
            if (UsingHands && target == MMOGroundPose.Using) return;
            // Crossfade directly on a loot-window open or successful automatic gather.
            // An interrupted cast, a repair, or a finished craft simply releases the hands.
            if (UsingHands && target == MMOGroundPose.Standing)
            {
                Exit(animator, .12f);
                return;
            }
            bool handoff = UsingHands || state == Loot && target == MMOGroundPose.Using;
            if (state == 0 || handoff)
            {
                if (target == MMOGroundPose.Standing || !handoff && playing != Locomotion) return;
                int next = target == MMOGroundPose.Using ? UseStart : target == MMOGroundPose.Looting ? Loot : Down;
                if (!animator.HasState(0, next)) return;
                state = next;
                phase = 0f;
                if (state != UseStart) animator.SetFloat(state == Loot ? LootTime : DownTime, phase);
                animator.CrossFadeInFixedTime(state, .1f, 0, 0f);
            }

            if (state == Loot)
            {
                phase = Mathf.MoveTowards(phase, target == MMOGroundPose.Looting ? 1f : 0f, dt / .52f);
                animator.SetFloat(LootTime, phase);
                if (phase <= 0f && target != MMOGroundPose.Looting) Exit(animator, .12f);
            }
            else if (state == Down)
            {
                if (target == MMOGroundPose.Seated)
                {
                    phase = Mathf.Min(1f, phase + dt / 2f);
                    animator.SetFloat(DownTime, phase);
                }
                else if (phase < .999f)
                {
                    phase = Mathf.Max(0f, phase - dt / .45f);
                    animator.SetFloat(DownTime, phase);
                    if (phase <= 0f) Exit(animator, .1f);
                }
                else
                {
                    state = Up;
                    phase = 0f;
                    animator.SetFloat(UpTime, phase);
                    animator.CrossFadeInFixedTime(Up, .06f, 0, 0f);
                }
            }
            else if (state == Up)
            {
                phase = Mathf.Min(1f, phase + dt / (interrupted ? .14f : 2f));
                animator.SetFloat(UpTime, phase);
                if (phase >= 1f) Exit(animator, .12f);
            }
        }

        private void Exit(Animator animator, float seconds)
        {
            state = 0;
            animator.CrossFadeInFixedTime(Locomotion, seconds, 0);
        }
    }
}
