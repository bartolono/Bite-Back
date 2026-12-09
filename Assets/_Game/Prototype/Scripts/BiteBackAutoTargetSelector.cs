using System;

namespace BiteBack.Prototype
{
    // The Unity adapter supplies active, on-screen targets and physics visibility.
    public interface IBiteBackAutoTargets
    {
        int Count { get; }
        bool TryGetDistanceSquared(int index, out float distanceSquared);
        bool HasLineOfFire(int index);
    }

    public sealed class BiteBackAutoTargetSelector
    {
        readonly float rangeSquared;
        readonly double interval;
        int current = -1;
        double nextScan;

        public BiteBackAutoTargetSelector(float range, double scanInterval)
        {
            if (float.IsNaN(range) || float.IsInfinity(range) || range <= 0 || range > 32)
                throw new ArgumentOutOfRangeException(nameof(range));
            if (double.IsNaN(scanInterval) || double.IsInfinity(scanInterval) || scanInterval <= 0)
                throw new ArgumentOutOfRangeException(nameof(scanInterval));
            rangeSquared = range * range;
            interval = scanInterval;
        }

        public int Select(IBiteBackAutoTargets targets, double now, bool enabled)
        {
            if (!enabled || targets == null || double.IsNaN(now) || double.IsInfinity(now) || now < 0)
            { Reset(); return -1; }
            float distance;
            bool validCurrent = Eligible(targets, current, out distance) && targets.HasLineOfFire(current);
            if (now >= nextScan)
            {
                int best = -1;
                float nearest = rangeSquared;
                for (int i = 0; i < targets.Count; i++)
                {
                    float candidate;
                    if (!Eligible(targets, i, out candidate) || (best >= 0 && candidate >= nearest)) continue;
                    bool clear = i == current ? validCurrent : targets.HasLineOfFire(i);
                    if (!clear) continue;
                    best = i; nearest = candidate;
                }
                current = best;
                nextScan = now + interval;
            }
            else if (!validCurrent) current = -1;
            return current;
        }

        bool Eligible(IBiteBackAutoTargets targets, int index, out float distance)
        {
            distance = 0;
            return index >= 0 && index < targets.Count && targets.TryGetDistanceSquared(index, out distance) &&
                !float.IsNaN(distance) && !float.IsInfinity(distance) && distance > .0025f && distance <= rangeSquared;
        }

        public void Reset() { current = -1; nextScan = 0; }
    }
}
