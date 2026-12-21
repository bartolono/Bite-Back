namespace BiteBack.Prototype
{
    // Exact X/Z collider footprint, shared by geometry and the distance-field grid.
    public struct BiteBackNavRect
    {
        public const float Clearance = .34f;
        public float MinX, MaxX, MinZ, MaxZ;
        public BiteBackNavRect(float x, float z, float width, float depth)
        { MinX = x - width / 2; MaxX = x + width / 2; MinZ = z - depth / 2; MaxZ = z + depth / 2; }
        public bool ContainsCenter(float x, float z)
        { return x >= MinX - Clearance && x <= MaxX + Clearance && z >= MinZ - Clearance && z <= MaxZ + Clearance; }
    }
}
