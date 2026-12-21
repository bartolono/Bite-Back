using System;

namespace BiteBack.Prototype
{
    public sealed class BiteBackExploration
    {
        public const float RetireDistance = 55;
        public const double SupplySpacing = 60;
        double nextSupply = SupplySpacing;

        // A new distance record can yield one batch, never a backlog or a return-trip farm.
        public bool Advance(double furthestDistance)
        {
            if (double.IsNaN(furthestDistance) || double.IsInfinity(furthestDistance) || furthestDistance < nextSupply)
                return false;
            nextSupply = (Math.Floor(furthestDistance / SupplySpacing) + 1) * SupplySpacing;
            return true;
        }
        public static bool TooFar(float dx, float dz)
        { return dx * dx + dz * dz > RetireDistance * RetireDistance; }
    }
}
