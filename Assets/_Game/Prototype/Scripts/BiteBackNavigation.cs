using System;
using System.Collections.Generic;

namespace BiteBack.Prototype
{
    public struct BiteBackNavPoint
    {
        public float X, Z;
        public BiteBackNavPoint(float x, float z) { X = x; Z = z; }
        public float LengthSquared { get { return X * X + Z * Z; } }
        public static BiteBackNavPoint operator +(BiteBackNavPoint a, BiteBackNavPoint b)
        { return new BiteBackNavPoint(a.X + b.X, a.Z + b.Z); }
        public static BiteBackNavPoint operator -(BiteBackNavPoint a, BiteBackNavPoint b)
        { return new BiteBackNavPoint(a.X - b.X, a.Z - b.Z); }
        public static BiteBackNavPoint operator *(BiteBackNavPoint a, float b)
        { return new BiteBackNavPoint(a.X * b, a.Z * b); }
    }

    // Shares CityGrid's distance field. All clearance checks include the zombie's radius.
    // Refresh the obstacle cache only when the streaming window changes.
    public sealed class BiteBackNavigation
    {
        public const float Clearance = BiteBackNavRect.Clearance;
        public const float Spacing = .85f;
        readonly CityGrid grid;
        BiteBackNavRect[] obstacles;
        int revision = -1;
        static readonly int[] DX = { 1, 0, -1, 0 };
        static readonly int[] DZ = { 0, 1, 0, -1 };

        public BiteBackNavigation(CityGrid source)
        {
            grid = source ?? throw new ArgumentNullException(nameof(source));
            Refresh();
        }

        void Refresh()
        {
            if (revision == grid.Revision) return;
            revision = grid.Revision;
            obstacles = grid.CollisionRects.ToArray();
        }

        public static float Center(int cell) { return BiteBackCityLayout.Center(cell); }
        public static int Cell(float position) { return BiteBackCityLayout.Cell(position); }
        static bool Finite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
        static bool Finite(BiteBackNavPoint value) { return Finite(value.X) && Finite(value.Z); }

        public bool ClearPath(BiteBackNavPoint from, BiteBackNavPoint to)
        {
            if (!Finite(from) || !Finite(to) || !Inside(from) || !Inside(to)) return false;
            Refresh();
            for (int i = 0; i < obstacles.Length; i++)
                if (obstacles[i].Intersects(from.X, from.Z, to.X, to.Z)) return false;
            return true;
        }

        bool Inside(BiteBackNavPoint p)
        {
            float half = CityGrid.CellSize / 2 - Clearance;
            return p.X >= Center(grid.MinX) - half && p.X <= Center(grid.MaxX) + half &&
                p.Z >= Center(grid.MinZ) - half && p.Z <= Center(grid.MaxZ) + half;
        }

        public void UpdateTarget(BiteBackNavPoint target)
        {
            int x, z;
            if (TryOpenCell(target, false, out x, out z)) grid.RebuildDistances(x, z);
        }

        bool TryOpenCell(BiteBackNavPoint point, bool clearSegment, out int x, out int z)
        {
            x = Cell(point.X); z = Cell(point.Z);
            if (grid.IsOpen(x, z) && (!clearSegment || ClearPath(point, new BiteBackNavPoint(Center(x), Center(z))))) return true;
            float best = float.MaxValue;
            int cx = x, cz = z;
            for (int dz = -3; dz <= 3; dz++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    int nx = cx + dx, nz = cz + dz;
                    if (!grid.IsOpen(nx, nz)) continue;
                    var center = new BiteBackNavPoint(Center(nx), Center(nz));
                    float distance = (center - point).LengthSquared;
                    // Inside a partially obstructed cell, rejoin the remaining
                    // route instead of repeatedly returning to the nearest centre
                    // behind an angled obstacle. The distance field is set first.
                    if (clearSegment)
                    {
                        int remaining = grid.Distance[grid.Index(nx, nz)];
                        if (remaining < 0) continue;
                        distance = (float)Math.Sqrt(distance) + remaining * CityGrid.CellSize;
                    }
                    if (distance >= best || (clearSegment && !ClearPath(point, center))) continue;
                    best = distance; x = nx; z = nz;
                }
            return best < float.MaxValue;
        }

        bool ClearSightLine(BiteBackNavPoint from, BiteBackNavPoint target)
        {
            foreach (var b in grid.CollisionRects)
                if (b.Intersects(from.X, from.Z, target.X, target.Z, 0)) return false;
            return true;
        }

        BiteBackNavPoint SafeApproach(BiteBackNavPoint from, BiteBackNavPoint target)
        {
            float low = 0, high = 1;
            for (int i = 0; i < 14; i++)
            {
                float t = (low + high) / 2;
                if (ClearPath(from, from + (target - from) * t)) low = t; else high = t;
            }
            return from + (target - from) * low;
        }

        public bool TryWaypoint(BiteBackNavPoint from, BiteBackNavPoint target, int routeBias,
            bool recenter, out BiteBackNavPoint waypoint)
        {
            waypoint = from;
            if (!Finite(from) || !Finite(target) || !ClearPath(from, from)) return false;
            if (ClearPath(from, target)) { waypoint = target; return true; }
            // The final few centimetres may be inside the conservative body-radius margin.
            // Follow real line of sight into a partial cell instead of oscillating back to its centre.
            if (ClearSightLine(from, target))
            {
                var approach = SafeApproach(from, target);
                if ((approach - target).LengthSquared < .16f && (approach - from).LengthSquared > .000001f)
                { waypoint = approach; return true; }
            }
            int x = Cell(from.X), z = Cell(from.Z), gx, gz;
            if (!TryOpenCell(target, false, out gx, out gz)) return false;
            grid.RebuildDistances(gx, gz);
            if (!grid.IsOpen(x, z))
            {
                if (!TryOpenCell(from, true, out x, out z)) return false;
                waypoint = new BiteBackNavPoint(Center(x), Center(z));
                return true;
            }
            if (grid.Distance[grid.Index(x, z)] < 0) return false;
            var center = new BiteBackNavPoint(Center(x), Center(z));
            if (recenter && (center - from).LengthSquared > .04f && ClearPath(from, center))
            { waypoint = center; return true; }
            if (x == gx && z == gz)
            {
                // A player can stand in the free portion of a partially covered grid cell.
                // Approach the actual collider instead of stopping at an invisible cell edge.
                waypoint = SafeApproach(from, target);
                return (waypoint - from).LengthSquared > .000001f;

            }
            bool found = false;
            // Look ahead through up to four cells, but never cut a blocked corner.
            for (int look = 0; look < 4; look++)
            {
                int nx, nz;
                if (!NextVisibleCell(x, z, from, routeBias, out nx, out nz)) break;
                x = nx; z = nz;
                waypoint = new BiteBackNavPoint(Center(x), Center(z));
                found = true;
            }
            if (found) return true;
            if ((center - from).LengthSquared > .0001f && ClearPath(from, center))
            { waypoint = center; return true; }
            return false;
        }

        bool NextVisibleCell(int x, int z, BiteBackNavPoint from, int bias, out int nx, out int nz)
        {
            nx = x; nz = z;
            int current = grid.Distance[grid.Index(x, z)], best = current;
            if (current <= 0) return false;
            for (int i = 0; i < 4; i++)
            {
                int k = (i + (bias & 3)) & 3, cx = x + DX[k], cz = z + DZ[k];
                if (!grid.CanTraverse(x, z, cx, cz)) continue;
                int distance = grid.Distance[grid.Index(cx, cz)];
                if (distance < 0 || distance >= best || !ClearPath(from, new BiteBackNavPoint(Center(cx), Center(cz)))) continue;
                best = distance; nx = cx; nz = cz;
            }
            return best < current;
        }

        public BiteBackNavPoint ConstrainStep(BiteBackNavPoint from, BiteBackNavPoint step)
        {
            if (!Finite(step)) return new BiteBackNavPoint();
            if (ClearPath(from, from + step)) return step;
            var x = new BiteBackNavPoint(step.X, 0);
            var z = new BiteBackNavPoint(0, step.Z);
            bool clearX = ClearPath(from, from + x), clearZ = ClearPath(from, from + z);
            if (clearX && (!clearZ || x.LengthSquared >= z.LengthSquared)) return x;
            return clearZ ? z : new BiteBackNavPoint();
        }

        // Pair forces are reciprocal, including exact overlap, so pooled actors can separate.
        public static BiteBackNavPoint Separation(int id, BiteBackNavPoint position, int otherId, BiteBackNavPoint other)
        {
            if (id == otherId || !Finite(position) || !Finite(other)) return new BiteBackNavPoint();
            var away = position - other;
            float squared = away.LengthSquared;
            if (squared >= Spacing * Spacing) return new BiteBackNavPoint();
            if (squared < .000001f)
            {
                uint hash = unchecked((uint)Math.Min(id, otherId) * 73856093u ^ (uint)Math.Max(id, otherId) * 19349663u);
                double angle = (hash % 1024) * (Math.PI * 2 / 1024);
                float sign = id < otherId ? 1 : -1;
                return new BiteBackNavPoint((float)Math.Cos(angle) * sign * 2, (float)Math.Sin(angle) * sign * 2);
            }
            float distance = (float)Math.Sqrt(squared);
            float strength = (Spacing - distance) / Spacing + Math.Max(0, .6f - distance) / .3f;
            return away * (strength / distance);
        }

        public static BiteBackNavPoint Steer(BiteBackNavPoint toWaypoint, BiteBackNavPoint separation,
            float maxStep, int id, bool recovering)
        {
            if (!Finite(toWaypoint) || !Finite(separation) || !Finite(maxStep) || maxStep <= 0 || toWaypoint.LengthSquared < .000001f)
                return new BiteBackNavPoint();
            float distance = (float)Math.Sqrt(toWaypoint.LengthSquared);
            var forward = toWaypoint * (1 / distance);
            float repulsion = (float)Math.Sqrt(separation.LengthSquared);
            if (repulsion > 1.5f) separation = separation * (1.5f / repulsion);
            var velocity = forward + separation * (recovering ? .25f : 1.25f);
            if (!recovering && separation.X * forward.X + separation.Z * forward.Z < -.15f)
            {
                float side = (id & 1) == 0 ? .55f : -.55f;
                velocity += new BiteBackNavPoint(-forward.Z, forward.X) * side;
            }
            float length = (float)Math.Sqrt(velocity.LengthSquared);
            if (length > 1) velocity = velocity * (1 / length);
            return velocity * Math.Min(maxStep, distance);
        }
    }
}
