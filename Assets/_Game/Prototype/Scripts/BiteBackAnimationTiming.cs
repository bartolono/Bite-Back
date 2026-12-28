using System;

namespace BiteBack.Prototype
{
    public struct BiteBackClipSample
    {
        public float Time, Weight;
    }

    // Visual sampling only. Ammo, hit detection and cooldowns keep their own clocks.
    public static class BiteBackAnimationTiming
    {
        public static BiteBackClipSample Reload(float remaining, float duration)
        {
            if (!Finite(remaining) || !Finite(duration) || duration <= 0 || remaining <= 0)
                return default(BiteBackClipSample);
            float t = Clamp(1 - remaining / duration);
            return new BiteBackClipSample { Time = t, Weight = Envelope(t) };
        }

        public static float Envelope(double t)
        {
            if (!Finite(t)) return 0;
            return BiteBackMeleeAttack.Smooth(t / .12) * BiteBackMeleeAttack.Smooth((1 - t) / .16);
        }

        public static float ZombieWalkRate(float metresPerSecond, float referenceSpeed, float animatorSpeed)
        {
            if (!Finite(metresPerSecond) || metresPerSecond <= 0) return 1;
            if (!Finite(referenceSpeed) || referenceSpeed <= 0) referenceSpeed = 1;
            if (!Finite(animatorSpeed) || animatorSpeed <= 0) animatorSpeed = 1;
            // Only the moving state's playback changes. Compensate for the existing
            // runner/brute Animator.speed so it does not multiply the cadence twice.
            double rate = Math.Max(.5, Math.Min(3, metresPerSecond / Math.Max(.1, referenceSpeed)));
            return (float)(rate / Math.Max(.1, animatorSpeed));
        }

        public static float Clamp(double value) { return (float)Math.Max(0, Math.Min(1, value)); }
        public static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
    }
}
