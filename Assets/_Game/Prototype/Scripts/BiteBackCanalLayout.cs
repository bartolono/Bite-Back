using System;
using System.Collections.Generic;

namespace BiteBack.Prototype
{
    public struct CityCanalOptions
    {
        public bool Enabled;
        public int Spacing, WreckPercent;
        public CityCanalOptions(bool enabled, int spacing, int wreckPercent)
        { Enabled = enabled; Spacing = Math.Max(4, Math.Min(10, spacing)); WreckPercent = Math.Max(0, Math.Min(100, wreckPercent)); }
        public static CityCanalOptions Default { get { return new CityCanalOptions(true, 5, 55); } }
    }

    public struct CityCanalBarrier
    {
        public BiteBackNavRect Footprint;
        public float Bottom, Height;
    }

    // U follows the canal, V crosses it. Both orientations share exactly the same
    // dimensions and collision data, including the continuous seams between chunks.
    public sealed class CityCanal
    {
        public const float Min = -1.25f, Max = 58.75f, Middle = 28.75f;
        public const float WaterMin = 21.25f, WaterMax = 36.25f, WaterWidth = 15;
        public const float DeckWidth = 10, DeckLength = 16, RailWidth = .5f;
        public CityChunkKey Key;
        public bool AlongX;
        public int CrossingTile;
        public float BridgeU { get { return CrossingTile * 5 + 1.25f; } }
        public readonly List<BiteBackNavRect> Water = new List<BiteBackNavRect>(2);
        public readonly List<CityCanalBarrier> Barriers = new List<CityCanalBarrier>(6);
        public BiteBackNavRect Deck { get { return Rect(BridgeU, Middle, DeckWidth, DeckLength); } }

        public BiteBackNavRect Rect(float u, float v, float width, float depth)
        {
            return new BiteBackNavRect(Key.X * BiteBackCityLayout.ChunkSize + (AlongX ? u : v),
                Key.Z * BiteBackCityLayout.ChunkSize + (AlongX ? v : u), AlongX ? width : depth, AlongX ? depth : width);
        }
        public BiteBackNavPoint Point(float u, float v)
        { var rect = Rect(u, v, 0, 0); return new BiteBackNavPoint(rect.X, rect.Z); }
        public BiteBackNavRect Bank(int side)
        {
            float low = side == 0 ? Min : WaterMax, high = side == 0 ? WaterMin : Max;
            return Rect(Middle, (low + high) / 2, BiteBackCityLayout.ChunkSize, high - low);
        }
        internal void BuildBanks()
        {
            float left = BridgeU - DeckWidth / 2, right = BridgeU + DeckWidth / 2;
            float[] lengths = { left - Min, Max - right }, centers = { (Min + left) / 2, (right + Max) / 2 };
            for (int side = 0; side < 2; side++)
            {
                Water.Add(Rect(centers[side], Middle, lengths[side], WaterWidth));
                for (int bank = 0; bank < 2; bank++)
                    Barriers.Add(new CityCanalBarrier { Footprint = Rect(centers[side], bank == 0 ? WaterMin : WaterMax,
                        lengths[side], .6f), Bottom = -1.6f, Height = 2.4f });
                Barriers.Add(new CityCanalBarrier { Footprint = Rect(side == 0 ? left + RailWidth / 2 : right - RailWidth / 2,
                    Middle, RailWidth, DeckLength), Bottom = -.5f, Height = 1.6f });
            }
        }
    }

    public sealed class BiteBackCanalLayout
    {
        readonly BiteBackCityLayout layout;
        readonly CityCanalOptions options;
        public bool AlongX { get; private set; }
        public int Offset { get; private set; }
        public BiteBackCanalLayout(BiteBackCityLayout layout, CityCanalOptions options)
        {
            this.layout = layout;
            this.options = new CityCanalOptions(options.Enabled, options.Spacing, options.WreckPercent);
            AlongX = (layout.Hash(0, 0, 503) & 1) == 0;
            Offset = (int)(layout.Hash(0, 0, 507) % (uint)this.options.Spacing);
        }
        public bool Contains(CityChunkKey key)
        {
            // One seed-dependent strip offset for the whole city, including negative districts.
            // Reloading a streamed district must not reroll its water or bridge position.
            return options.Enabled && BiteBackCityLayout.Mod(AlongX ? key.Z : key.X, options.Spacing) == Offset;
        }
        public int CrossingTile(CityChunkKey key)
        {
            return 4 + 2 * (int)(layout.Hash(key.X, key.Z, 509) % 3);
        }
        public bool IsRoad(CityChunkKey key, int x, int z)
        {
            int u = AlongX ? x : z, v = AlongX ? z : x;
            // The boundary avenue ends at the banks. Only the bridge crosses water.
            return u == CrossingTile(key) || v == 0 || v == 3 || v == 8 || u == 0 && (v < 4 || v > 7);
        }
        public CityChunk Generate(CityChunkKey key, CityVehicleSize[] cars)
        {
            var canal = new CityCanal { Key = key, AlongX = AlongX, CrossingTile = CrossingTile(key) };
            canal.BuildBanks();
            var chunk = new CityChunk { Key = key, Canal = canal };
            // Small green spaces on each bank, clear of the bridge approaches.
            for (int side = 0; side < 2; side++) for (int bank = 0; bank < 2; bank++)
            {
                int u = side == 0 ? 3 : 18, v = bank == 0 ? 2 : 19;
                var plot = new CityPlot { X = key.X * 24 + (AlongX ? u : v), Z = key.Z * 24 + (AlongX ? v : u),
                    Width = 4, Depth = 4, Kind = CityPlotKind.Park };
                plot.Obstacles.Add(new CityObstacle { X = plot.X + 1, Z = plot.Z + 1, Width = 1, Depth = 1, Kind = CityObstacleKind.Tree });
                chunk.Plots.Add(plot);
            }
            PopulateWrecks(chunk, cars);
            return chunk;
        }
        void PopulateWrecks(CityChunk chunk, CityVehicleSize[] cars)
        {
            if (cars == null || cars.Length == 0 || layout.Hash(chunk.Key.X, chunk.Key.Z, 521) % 100 >= options.WreckPercent) return;
            uint hash = layout.Hash(chunk.Key.X, chunk.Key.Z, 523);
            int start = (int)(hash % (uint)cars.Length), variant = -1;
            // Invalid or oversized custom models must never seal the only crossing.
            for (int i = 0; i < cars.Length; i++)
            {
                int candidate = (start + i) % cars.Length;
                var size = cars[candidate];
                if (size.Width > .5f && size.Width <= 1.86f && size.Depth > 1 && size.Depth <= 4.21f && size.Height > .5f && size.Height <= 2.1f)
                { variant = candidate; break; }
            }
            if (variant < 0) return;
            var canal = chunk.Canal;
            var dimensions = cars[variant];
            float side = (hash & 16) == 0 ? -1 : 1;
            int count = (hash & 32) == 0 ? 1 : 2;
            for (int i = 0; i < count; i++)
            {
                float angle = 20 + (hash >> 12) % 7;
                double radians = angle * Math.PI / 180;
                float projectedWidth = (float)(dimensions.Width * Math.Cos(radians) + dimensions.Depth * Math.Sin(radians));
                // Leave a 1.5 m shoulder at the rail as well. A smaller gap can
                // form an isolated navigation-cell pocket at a diagonal bumper.
                float offset = CityCanal.DeckWidth / 2 - CityCanal.RailWidth - 1.5f - projectedWidth / 2;
                var center = canal.Point(canal.BridgeU + side * offset, CityCanal.Middle + (count == 1 ? 0 : i == 0 ? -3.4f : 3.4f));
                chunk.Vehicles.Add(new CityVehicle { X = center.X, Z = center.Z,
                    Yaw = (canal.AlongX ? 0 : 90) + (i == 0 ? angle : -angle) + i * 180,
                    Variant = variant, Size = dimensions, Barricade = true, Burning = i == 0 });
            }
            // Both wrecks occupy the same side. The opposite lane stays continuous,
            // including two-way movement and the navigator's body-radius margin.
        }
    }
}
