using System;

namespace BiteBack.Prototype
{
    // Exact X/Z collider footprint, shared by geometry and the distance-field grid.
    public struct BiteBackNavRect
    {
        public const float Clearance = .34f;
        public float MinX, MaxX, MinZ, MaxZ;
        public float X, Z, Width, Depth, Yaw;
        readonly float cosine, sine;
        public BiteBackNavRect(float x, float z, float width, float depth)
            : this(x, z, width, depth, 0) { }
        public BiteBackNavRect(float x, float z, float width, float depth, float yaw)
        {
            X = x; Z = z; Width = width; Depth = depth; Yaw = yaw;
            cosine = (float)Math.Cos(yaw * Math.PI / 180); sine = (float)Math.Sin(yaw * Math.PI / 180);
            float w = (Math.Abs(cosine) * width + Math.Abs(sine) * depth) / 2;
            float d = (Math.Abs(sine) * width + Math.Abs(cosine) * depth) / 2;
            MinX = x - w; MaxX = x + w; MinZ = z - d; MaxZ = z + d;
        }
        public bool ContainsCenter(float x, float z)
        {
            if (Yaw == 0) return x >= MinX - Clearance && x <= MaxX + Clearance && z >= MinZ - Clearance && z <= MaxZ + Clearance;
            float dx = x - X, dz = z - Z;
            return Math.Abs(dx * cosine - dz * sine) <= Width / 2 + Clearance &&
                Math.Abs(dx * sine + dz * cosine) <= Depth / 2 + Clearance;
        }
        public bool Intersects(float ax, float az, float bx, float bz, float clearance = Clearance)
        {
            float padding = clearance * (Math.Abs(cosine) + Math.Abs(sine));
            if (Math.Max(ax, bx) < MinX - padding || Math.Min(ax, bx) > MaxX + padding ||
                Math.Max(az, bz) < MinZ - padding || Math.Min(az, bz) > MaxZ + padding) return false;
            float enter = 0, leave = 1;
            if (Yaw == 0)
                return Slab(ax, bx - ax, MinX - clearance, MaxX + clearance, ref enter, ref leave) &&
                    Slab(az, bz - az, MinZ - clearance, MaxZ + clearance, ref enter, ref leave);
            float x = ax - X, z = az - Z, dx = bx - ax, dz = bz - az;
            // Inverse of Unity's rotation around Y. Bounds remain a broad phase only.
            return Slab(x * cosine - z * sine, dx * cosine - dz * sine, -Width / 2 - clearance, Width / 2 + clearance, ref enter, ref leave) &&
                Slab(x * sine + z * cosine, dx * sine + dz * cosine, -Depth / 2 - clearance, Depth / 2 + clearance, ref enter, ref leave);
        }
        static bool Slab(float origin, float delta, float min, float max, ref float enter, ref float leave)
        {
            if (Math.Abs(delta) < .000001f) return origin >= min && origin <= max;
            float a = (min - origin) / delta, b = (max - origin) / delta;
            if (a > b) { float swap = a; a = b; b = swap; }
            enter = Math.Max(enter, a); leave = Math.Min(leave, b);
            return enter <= leave;
        }
    }
}
