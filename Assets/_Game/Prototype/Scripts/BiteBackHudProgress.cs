using System;

namespace BiteBack.Prototype
{
    // Display ratios use the simulation's timers; the HUD never advances its own clock.
    public static class BiteBackHudProgress
    {
        public static float Fraction(float value, float total)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || float.IsNaN(total) ||
                float.IsInfinity(total) || total <= 0) return 0;
            return Math.Max(0, Math.Min(1, value / total));
        }

        public static float Horde(BiteBackRunPacing pacing)
        {
            return pacing.Phase == BiteBackRunPhase.Horde
                ? Fraction(pacing.HordeRemaining, pacing.HordeDuration)
                : 1 - Fraction(pacing.NextHordeIn, pacing.HuntDuration);
        }
    }
}
