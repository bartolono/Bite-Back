using System;
using System.Collections.Generic;

namespace BiteBack.Prototype
{
    public struct CityChunkKey : IEquatable<CityChunkKey>
    {
        public readonly int X, Z;
        public CityChunkKey(int x, int z) { X = x; Z = z; }
        public bool Equals(CityChunkKey other) { return X == other.X && Z == other.Z; }
        public override bool Equals(object obj) { return obj is CityChunkKey && Equals((CityChunkKey)obj); }
        public override int GetHashCode() { return unchecked(X * 73856093 ^ Z * 19349663); }
        public override string ToString() { return X + "," + Z; }
    }

    public enum CityPlotKind { GardenHouse, Park, Courtyard }
    public enum CityObstacleKind { Building, Tree, Hedge }

    public struct CityBuildingSize
    {
        public float Width, Depth;
        public CityBuildingSize(float width, float depth) { Width = width; Depth = depth; }
    }

    public struct CityObstacle
    {
        // Global navigation cells. The renderer and navigator use the same footprint.
        public int X, Z, Width, Depth, Variant, QuarterTurns;
        public float WidthMeters, DepthMeters, OffsetX, OffsetZ;
        public CityObstacleKind Kind;
        public BiteBackNavRect Footprint
        {
            get { return new BiteBackNavRect((X + (Width - 1) * .5f) * BiteBackCityLayout.CellSize + OffsetX,
                (Z + (Depth - 1) * .5f) * BiteBackCityLayout.CellSize + OffsetZ,
                WidthMeters > 0 ? WidthMeters : Width * BiteBackCityLayout.CellSize,
                DepthMeters > 0 ? DepthMeters : Depth * BiteBackCityLayout.CellSize); }
        }
    }

    public sealed class CityPlot
    {
        public int X, Z;
        public int Width = BiteBackCityLayout.PlotCells, Depth = BiteBackCityLayout.PlotCells;
        public bool Enclosed;
        public CityPlotKind Kind;
        public readonly List<CityObstacle> Obstacles = new List<CityObstacle>();
        public readonly List<CityYardEntrance> Entrances = new List<CityYardEntrance>();
        public BiteBackNavRect Footprint
        { get { return new BiteBackNavRect((X + (Width - 1) * .5f) * BiteBackCityLayout.CellSize,
            (Z + (Depth - 1) * .5f) * BiteBackCityLayout.CellSize,
            Width * BiteBackCityLayout.CellSize, Depth * BiteBackCityLayout.CellSize); } }
    }

    public sealed class CityChunk
    {
        public CityChunkKey Key;
        public bool Residential;
        public CityCanal Canal;
        public readonly List<CityPlot> Plots = new List<CityPlot>(4);
        public readonly List<CityFence> Fences = new List<CityFence>(3);
        public readonly List<CityVehicle> Vehicles = new List<CityVehicle>(11);
    }

    public struct CityYardEntrance
    {
        public const float Width = 3.6f;
        public float X, Z;
        // Normal points from the yard towards the street.
        public int NormalX, NormalZ;
        public bool AlongX { get { return NormalZ != 0; } }
    }

    public struct CityFence
    {
        public const float Thickness = .4f, Height = 1.45f, BayLength = 2.5f;
        public float X, Z, Length;
        public bool AlongX, Gate, Metal;
        public BiteBackNavRect Footprint
        { get { return new BiteBackNavRect(X, Z, AlongX ? Length : Thickness, AlongX ? Thickness : Length); } }
    }

    // Stateless generation: unloading a district cannot change it on the next visit.
    // These are gameplay coordinates, independent of Unity objects or frame order.
    public sealed class BiteBackCityLayout
    {
        public const int ChunkCells = 24, RoadTiles = 12, PlotCells = 10;
        public const float CellSize = 2.5f, ChunkSize = ChunkCells * CellSize;
        public const int West = 1, East = 2, South = 4, North = 8;
        readonly int seed;
        readonly CityBuildingSize[] buildingSizes;
        readonly CityVehicleSize[] vehicleSizes;
        public BiteBackCanalLayout Canals { get; private set; }
        public BiteBackCityLayout(int seed, CityBuildingSize[] sizes = null, CityVehicleSize[] cars = null, CityCanalOptions? canals = null)
        {
            this.seed = seed; buildingSizes = sizes == null ? null : (CityBuildingSize[])sizes.Clone();
            vehicleSizes = cars == null ? null : (CityVehicleSize[])cars.Clone();
            Canals = new BiteBackCanalLayout(this, canals ?? CityCanalOptions.Default);
        }

        public static int FloorDiv(int value, int divisor)
        { int q = value / divisor; return value % divisor < 0 ? q - 1 : q; }
        public static int Mod(int value, int divisor)
        { int r = value % divisor; return r < 0 ? r + divisor : r; }
        public static CityChunkKey ChunkAtCell(int x, int z)
        { return new CityChunkKey(FloorDiv(x, ChunkCells), FloorDiv(z, ChunkCells)); }
        public static int Cell(float position) { return (int)Math.Floor(position / CellSize + .5f); }
        public static float Center(int cell) { return cell * CellSize; }

        internal uint Hash(int x, int z, uint salt)
        {
            unchecked
            {
                uint h = (uint)seed ^ (uint)x * 374761393u ^ (uint)z * 668265263u ^ salt;
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        public bool IsRoad(int tileX, int tileZ)
        {
            int x = Mod(tileX, RoadTiles), z = Mod(tileZ, RoadTiles);
            var key = new CityChunkKey(FloorDiv(tileX, RoadTiles), FloorDiv(tileZ, RoadTiles));
            if (Canals.Contains(key)) return Canals.IsRoad(key, x, z);
            // Continuous backbone on shared boundaries, even across negative coordinates.
            if (x == 0 || z == 0) return true;
            return IsResidential(key) ? BiteBackResidentialLayout.IsRoad(x, z, NeighborhoodRotation(key), NeighborhoodVariant(key)) : x == 6 || z == 6;
        }

        public bool IsResidential(CityChunkKey key) { return !Canals.Contains(key) && Hash(key.X, key.Z, 157) % 3 != 0; }
        public int NeighborhoodRotation(CityChunkKey key) { return (int)((Hash(key.X, key.Z, 163) >> 21) & 3); }
        public int NeighborhoodVariant(CityChunkKey key) { return (int)((Hash(key.X, key.Z, 167) >> 9) & 3); }

        public int RoadMask(int tileX, int tileZ)
        {
            if (!IsRoad(tileX, tileZ)) return 0;
            return (IsRoad(tileX - 1, tileZ) ? West : 0) |
                (IsRoad(tileX + 1, tileZ) ? East : 0) |
                (IsRoad(tileX, tileZ - 1) ? South : 0) |
                (IsRoad(tileX, tileZ + 1) ? North : 0);
        }

        public CityChunk Generate(CityChunkKey key)
        {
            if (Canals.Contains(key)) return Canals.Generate(key, vehicleSizes);
            if (IsResidential(key))
            {
                var residential = BiteBackResidentialLayout.Generate(this, key, buildingSizes);
                BiteBackTrafficLayout.Populate(this, residential, vehicleSizes);
                return residential;
            }
            var chunk = new CityChunk { Key = key };
            for (int qz = 0; qz < 2; qz++)
                for (int qx = 0; qx < 2; qx++)
                {
                    int x = key.X * ChunkCells + 2 + qx * 12;
                    int z = key.Z * ChunkCells + 2 + qz * 12;
                    uint h = Hash(x, z, 97);
                    var plot = new CityPlot { X = x, Z = z,
                        Kind = h % 8 < 2 ? CityPlotKind.Park : h % 8 == 2 ? CityPlotKind.Courtyard : CityPlotKind.GardenHouse };
                    if (plot.Kind == CityPlotKind.GardenHouse)
                    {
                        int w = 4 + (int)((h >> 5) % 3), d = 4 + (int)((h >> 8) % 3);
                        int variant = (int)(Hash(x, z, 211) & 0x7fffffffu), turn = (int)((h >> 19) & 3);
                        float width = w * CellSize - .12f, depth = d * CellSize - .12f;
                        if (buildingSizes != null && buildingSizes.Length > 0)
                        {
                            var size = buildingSizes[variant % buildingSizes.Length];
                            width = (turn & 1) == 0 ? size.Width : size.Depth;
                            depth = (turn & 1) == 0 ? size.Depth : size.Width;
                            w = Math.Max(1, Math.Min(8, (int)Math.Ceiling(width / CellSize)));
                            d = Math.Max(1, Math.Min(8, (int)Math.Ceiling(depth / CellSize)));
                        }
                        plot.Obstacles.Add(new CityObstacle { Kind = CityObstacleKind.Building,
                            X = x + 1 + (int)((h >> 11) % (uint)(9 - w)),
                            Z = z + 1 + (int)((h >> 14) % (uint)(9 - d)), Width = w, Depth = d,
                            Variant = variant, QuarterTurns = turn, WidthMeters = width, DepthMeters = depth });
                    }
                    // Free paths around every plot and through each park. Vegetation is solid.
                    for (int i = 0; i < 4; i++)
                    {
                        int tx = x + ((i & 1) == 0 ? 2 : 7), tz = z + ((i & 2) == 0 ? 2 : 7);
                        bool clear = true;
                        foreach (var b in plot.Obstacles)
                            if (tx >= b.X - 1 && tx <= b.X + b.Width && tz >= b.Z - 1 && tz <= b.Z + b.Depth)
                            { clear = false; break; }
                        if (!clear || (plot.Kind == CityPlotKind.Courtyard && i % 2 == 0)) continue;
                        plot.Obstacles.Add(new CityObstacle { X = tx, Z = tz, Width = 1, Depth = 1,
                            Kind = plot.Kind == CityPlotKind.GardenHouse ? CityObstacleKind.Hedge : CityObstacleKind.Tree,
                            QuarterTurns = (int)((h >> (i + 20)) & 3) });
                    }
                    chunk.Plots.Add(plot);
                }
            BiteBackTrafficLayout.Populate(this, chunk, vehicleSizes);
            return chunk;
        }

    }
}
