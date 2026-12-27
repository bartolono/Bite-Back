using System;

namespace BiteBack.Prototype
{
    // Keep the first safe candidate as a fallback while looking for a preferred direction.
    // Navigation, view bounds and actor separation are checked by the caller before Consider.
    public struct BiteBackSpawnChoice
    {
        readonly bool preferAhead;
        public bool Found { get; private set; }
        public float X { get; private set; }
        public float Z { get; private set; }
        public BiteBackSpawnChoice(bool ahead) { this = default(BiteBackSpawnChoice); preferAhead = ahead; }
        public bool Consider(float x, float z, bool ahead)
        {
            if (float.IsNaN(x) || float.IsNaN(z) || float.IsInfinity(x) || float.IsInfinity(z)) return false;
            bool preferred = !preferAhead || ahead;
            if (!Found || preferred) { X = x; Z = z; Found = true; }
            return preferred;
        }
    }

    // Actual travel, independent of automatic aiming and of the direction the weapon faces.
    // No managed allocations in Observe or candidate checks.
    public sealed class BiteBackSpawnPressure
    {
        public const int CandidateAttempts = 8;
        public const float TrailingRetireDistance = 40;
        public bool HasDirection { get; private set; }
        bool sampled;
        double lastTime;
        float originX, originZ, directionX, directionZ;

        public void Observe(double seconds, float x, float z)
        {
            if (!Finite(seconds) || !Finite(x) || !Finite(z) || seconds < 0)
            { Reset(); return; }
            double dt = seconds - lastTime;
            double dx = (double)x - originX, dz = (double)z - originZ, squared = dx * dx + dz * dz;
            HasDirection = sampled && dt > 0 && dt <= 1 && squared >= .04 * dt * dt &&
                squared <= (12 * dt + .1) * (12 * dt + .1);
            if (HasDirection)
            {
                double length = Math.Sqrt(squared);
                directionX = (float)(dx / length); directionZ = (float)(dz / length);
            }
            originX = x; originZ = z; lastTime = seconds; sampled = true;
        }

        public bool IsAhead(float x, float z)
        {
            if (!HasDirection || !Finite(x) || !Finite(z)) return false;
            double dx = (double)x - originX, dz = (double)z - originZ;
            double squared = dx * dx + dz * dz;
            return squared > .0001 && dx * directionX + dz * directionZ >= .25 * Math.Sqrt(squared);
        }

        // The caller must additionally confirm the enemy is outside the camera view before recycling.
        public bool IsAbandonedBehind(float x, float z)
        {
            if (!HasDirection || !Finite(x) || !Finite(z)) return false;
            double dx = (double)x - originX, dz = (double)z - originZ;
            double squared = dx * dx + dz * dz;
            return squared > TrailingRetireDistance * TrailingRetireDistance &&
                dx * directionX + dz * directionZ < -.25 * Math.Sqrt(squared);
        }

        public void Reset()
        { sampled = HasDirection = false; lastTime = 0; originX = originZ = directionX = directionZ = 0; }

        static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
    }
}
