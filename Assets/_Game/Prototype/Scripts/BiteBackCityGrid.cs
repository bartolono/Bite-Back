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

        public CityGrid(int seed, CityBuildingSize[] sizes = null)
        {
            Layout = new BiteBackCityLayout(seed, sizes);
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
            for (int i = 0; i < Walkable.Length; i++) { Walkable[i] = true; Distance[i] = -1; }
            CollisionRects.Clear();
            foreach (var chunk in chunks.Values)
                foreach (var plot in chunk.Plots)
                    foreach (var b in plot.Obstacles)
                    {
                        var rect = b.Footprint;
                        CollisionRects.Add(rect);
                        for (int zz = b.Z; zz < b.Z + b.Depth; zz++)
                            for (int xx = b.X; xx < b.X + b.Width; xx++)
                                if (rect.ContainsCenter(xx * CellSize, zz * CellSize)) Walkable[Index(xx, zz)] = false;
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
                    if (!IsOpen(nx, nz)) continue;
                    int ni = Index(nx, nz);
                    if (Distance[ni] >= 0) continue;
                    Distance[ni] = Distance[cell] + 1;
                    queue[tail++] = ni;
                }
            }
        }
    }
}
