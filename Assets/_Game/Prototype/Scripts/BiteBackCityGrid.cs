using System;
using System.Collections.Generic;

namespace BiteBack.Prototype
{
    // A bounded 180 x 180 m window moving through the unbounded procedural layout.
    // All public cell coordinates are global; only arrays use local indices.
    public sealed class CityGrid
    {
        public const int Size = BiteBackCityLayout.ChunkCells * 3;
        public const float CellSize = BiteBackCityLayout.CellSize;
        public readonly bool[] Walkable = new bool[Size * Size];
        public readonly int[] Distance = new int[Size * Size];
        readonly int[] queue = new int[Size * Size];
        readonly byte[] blockedEdges = new byte[Size * Size];
        static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };
        readonly Dictionary<CityChunkKey, CityChunk> chunks = new Dictionary<CityChunkKey, CityChunk>();
        public readonly List<BiteBackNavRect> CollisionRects = new List<BiteBackNavRect>();
        public BiteBackCityLayout Layout { get; private set; }
        public CityChunkKey CenterChunk { get; private set; }
        public int MinX { get; private set; }
        public int MinZ { get; private set; }
        public int MaxX { get { return MinX + Size - 1; } }
        public int MaxZ { get { return MinZ + Size - 1; } }
        public int Revision { get; private set; }
        public int ChunkCount { get { return chunks.Count; } }
        public IEnumerable<CityChunk> Chunks { get { return chunks.Values; } }
        int goalX = int.MinValue, goalZ = int.MinValue;

        public CityGrid(int seed, CityBuildingSize[] sizes = null, CityVehicleSize[] cars = null, CityCanalOptions? canals = null)
        {
            Layout = new BiteBackCityLayout(seed, sizes, cars, canals);
            CenterAt(0, 0);
            RebuildDistances(0, 0);
        }

        public bool CenterAt(int x, int z)
        {
            var center = BiteBackCityLayout.ChunkAtCell(x, z);
            if (Revision != 0 && center.Equals(CenterChunk)) return false;
            CenterChunk = center;
            MinX = (center.X - 1) * BiteBackCityLayout.ChunkCells;
            MinZ = (center.Z - 1) * BiteBackCityLayout.ChunkCells;
            var remove = new List<CityChunkKey>();
            foreach (var key in chunks.Keys)
                if (Math.Abs(key.X - center.X) > 1 || Math.Abs(key.Z - center.Z) > 1) remove.Add(key);
            foreach (var key in remove) chunks.Remove(key);
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var key = new CityChunkKey(center.X + dx, center.Z + dz);
                    if (!chunks.ContainsKey(key)) chunks.Add(key, Layout.Generate(key));
                }
            for (int i = 0; i < Walkable.Length; i++) { Walkable[i] = true; Distance[i] = -1; blockedEdges[i] = 0; }
            CollisionRects.Clear();
            foreach (var chunk in chunks.Values)
            {
                if (chunk.Canal != null)
                {
                    foreach (var water in chunk.Canal.Water) AddObstacle(water);
                    foreach (var barrier in chunk.Canal.Barriers) AddObstacle(barrier.Footprint);
                }
                foreach (var plot in chunk.Plots)
                {
                    // Closed yards must not contain unreachable spawns or shortcuts.
                    if (plot.Enclosed) AddObstacle(plot.Footprint);
                    else foreach (var b in plot.Obstacles) AddObstacle(b.Footprint);
                }
                foreach (var fence in chunk.Fences) AddObstacle(fence.Footprint);
                foreach (var car in chunk.Vehicles) AddObstacle(car.Footprint);
            }
            goalX = goalZ = int.MinValue;
            Revision++;
            return true;
        }

        public int Index(int x, int z) { return (z - MinZ) * Size + x - MinX; }
        public bool IsOpen(int x, int z)
        { return x >= MinX && z >= MinZ && x <= MaxX && z <= MaxZ && Walkable[Index(x, z)]; }
        public CityChunk GetChunk(CityChunkKey key)
        { CityChunk value; return chunks.TryGetValue(key, out value) ? value : null; }

        void AddObstacle(BiteBackNavRect rect)
        {
            CollisionRects.Add(rect);
            // Rotated radius margins can project up to sqrt(2) times farther.
            float padding = rect.Yaw == 0 ? BiteBackNavRect.Clearance : BiteBackNavRect.Clearance * 1.415f;
            float minX = rect.MinX - padding, maxX = rect.MaxX + padding;
            float minZ = rect.MinZ - padding, maxZ = rect.MaxZ + padding;
            int left = Math.Max(MinX, (int)Math.Floor(minX / CellSize) - 1);
            int right = Math.Min(MaxX, (int)Math.Ceiling(maxX / CellSize) + 1);
            int bottom = Math.Max(MinZ, (int)Math.Floor(minZ / CellSize) - 1);
            int top = Math.Min(MaxZ, (int)Math.Ceiling(maxZ / CellSize) + 1);
            for (int z = bottom; z <= top; z++)
                for (int x = left; x <= right; x++)
                {
                    float px = x * CellSize, pz = z * CellSize;
                    if (rect.ContainsCenter(px, pz)) Walkable[Index(x, z)] = false;
                    // Thin fences can fall between two free cell centres. Block their
                    // connecting edge as well, once per window change (not per BFS).
                    if (x < MaxX && (rect.Yaw == 0 ? pz >= minZ && pz <= maxZ && px <= maxX && px + CellSize >= minX : rect.Intersects(px, pz, px + CellSize, pz)))
                    { blockedEdges[Index(x, z)] |= 1; blockedEdges[Index(x + 1, z)] |= 2; }
                    if (z < MaxZ && (rect.Yaw == 0 ? px >= minX && px <= maxX && pz <= maxZ && pz + CellSize >= minZ : rect.Intersects(px, pz, px, pz + CellSize)))
                    { blockedEdges[Index(x, z)] |= 4; blockedEdges[Index(x, z + 1)] |= 8; }
                }
        }

        public bool CanTraverse(int x, int z, int nx, int nz)
        {
            if (!IsOpen(x, z) || !IsOpen(nx, nz)) return false;
            int dx = nx - x, dz = nz - z;
            int bit = dz == 0 ? (dx == 1 ? 1 : dx == -1 ? 2 : 0) :
                dx == 0 ? (dz == 1 ? 4 : dz == -1 ? 8 : 0) : 0;
            return bit != 0 && (blockedEdges[Index(x, z)] & bit) == 0;
        }

        public void RebuildDistances(int x, int z)
        {
            if (goalX == x && goalZ == z) return;
            goalX = x; goalZ = z;
            for (int i = 0; i < Distance.Length; i++) Distance[i] = -1;
            if (!IsOpen(x, z)) return;
            int head = 0, tail = 0;
            queue[tail++] = Index(x, z);
            Distance[Index(x, z)] = 0;
            while (head < tail)
            {
                int cell = queue[head++], cx = cell % Size + MinX, cz = cell / Size + MinZ;
                for (int k = 0; k < 4; k++)
                {
                    int nx = cx + DX[k], nz = cz + DZ[k];
                    if (!CanTraverse(cx, cz, nx, nz)) continue;
                    int ni = Index(nx, nz);
                    if (Distance[ni] >= 0) continue;
                    Distance[ni] = Distance[cell] + 1;
                    queue[tail++] = ni;
                }
            }
        }
    }
}
