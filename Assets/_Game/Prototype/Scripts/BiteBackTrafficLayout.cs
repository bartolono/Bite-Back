using System;
using System.Collections.Generic;

namespace BiteBack.Prototype
{
    public struct CityVehicleSize
    {
        public float Width, Depth, Height;
        public CityVehicleSize(float width, float depth, float height)
        { Width = width; Depth = depth; Height = height; }
    }
    public struct CityVehicle
    {
        public float X, Z, Yaw;
        public int Variant;
        public CityVehicleSize Size;
        public bool Barricade, ThroughBarricade, Burning;
        public BiteBackNavRect Footprint { get { return new BiteBackNavRect(X, Z, Size.Width, Size.Depth, Yaw); } }
    }

    public static class BiteBackTrafficLayout
    {
        public const int MaxParkedCars = 9;
        public static void Populate(BiteBackCityLayout layout, CityChunk chunk, CityVehicleSize[] sizes)
        {
            if (sizes == null || sizes.Length == 0) return;
            var entrances = new List<CityYardEntrance>();
            foreach (var plot in chunk.Plots) entrances.AddRange(plot.Entrances);
            // Only the west/south neighbours share the avenue tiles owned here.
            // Entrance placement is independent of model dimensions.
            for (int side = 0; side < 2; side++)
            {
                var key = new CityChunkKey(chunk.Key.X - (side == 0 ? 1 : 0), chunk.Key.Z - (side == 1 ? 1 : 0));
                if (!layout.IsResidential(key)) continue;
                var neighbour = BiteBackResidentialLayout.Generate(layout, key, null);
                foreach (var plot in neighbour.Plots) entrances.AddRange(plot.Entrances);
            }
            int bx = chunk.Key.X * 12, bz = chunk.Key.Z * 12;
            // Reserve a blockade before parking. Boundary avenues remain connected;
            // interior through streets can become two approaches to the same wrecks.
            PopulateBarricade(layout, chunk, sizes, entrances);
            var slots = new List<int>();
            for (int z = 0; z < 12; z++) for (int x = 0; x < 12; x++)
            {
                int mask = layout.RoadMask(bx + x, bz + z), n = mask == 3 ? x : z;
                if ((mask == 3 || mask == 12) && n >= 2 && n <= 10 && n % 2 == 0) slots.Add(z * 12 + x);
            }
            slots.Sort((a, b) => layout.Hash(bx + a % 12, bz + a / 12, 397).CompareTo(layout.Hash(bx + b % 12, bz + b / 12, 397)));
            int parked = 0;
            foreach (int slot in slots)
            {
                if (parked >= MaxParkedCars) break;
                int tx = bx + slot % 12, tz = bz + slot / 12;
                uint h = layout.Hash(tx, tz, 401);
                if (h % 7 == 0) continue;
                int axis = layout.RoadMask(tx, tz) == 3 ? 0 : 1;
                int variant = (int)((h >> 8) % (uint)sizes.Length);
                float side = (h & 16) == 0 ? -1.35f : 1.35f;
                var car = new CityVehicle { X = tx * 5 + 1.25f + (axis == 1 ? side : 0),
                    Z = tz * 5 + 1.25f + (axis == 0 ? side : 0), Yaw = (axis == 0 ? 90 : 0) + ((h & 32) == 0 ? 0 : 180),
                    Variant = variant, Size = sizes[variant], Burning = layout.Hash(tx, tz, 431) % 7 == 0 };
                if (SafeSize(car.Size) && ClearEntrances(entrances, car) && ClearTraffic(chunk, car))
                { chunk.Vehicles.Add(car); parked++; }
            }
        }

        static void PopulateBarricade(BiteBackCityLayout layout, CityChunk chunk, CityVehicleSize[] sizes, List<CityYardEntrance> entrances)
        {
            if (!chunk.Residential) return;
            int bx = chunk.Key.X * 12, bz = chunk.Key.Z * 12;
            uint hash = layout.Hash(chunk.Key.X, chunk.Key.Z, 419);
            if (layout.Hash(chunk.Key.X, chunk.Key.Z, 433) % 100 < 65)
            {
                var through = new List<int>();
                for (int z = 2; z <= 10; z++) for (int x = 2; x <= 10; x++)
                {
                    int mask = layout.RoadMask(bx + x, bz + z);
                    if (mask != 3 && mask != 12) continue;
                    int dx = mask == 3 ? 1 : 0, dz = mask == 12 ? 1 : 0;
                    if (layout.RoadMask(bx + x - dx, bz + z - dz) != mask || layout.RoadMask(bx + x + dx, bz + z + dz) != mask) continue;
                    if (ReachesAvenue(layout, chunk.Key, x - dx, z - dz, x, z) && ReachesAvenue(layout, chunk.Key, x + dx, z + dz, x, z))
                        through.Add(z * 12 + x);
                }
                for (int i = 0; i < through.Count; i++)
                {
                    int tile = through[(i + (int)(hash % (uint)through.Count)) % through.Count];
                    int x = bx + tile % 12, z = bz + tile / 12;
                    if (TryPair(layout, chunk, sizes, entrances, x, z, true, hash)) return;
                }
            }
            if (layout.Hash(chunk.Key.X, chunk.Key.Z, 409) % 3 != 0) return;
            var ends = new List<int>();
            for (int z = 1; z < 12; z++) for (int x = 1; x < 12; x++)
            {
                int mask = layout.RoadMask(bx + x, bz + z);
                if (mask != 0 && (mask & (mask - 1)) == 0) ends.Add(z * 12 + x);
            }
            if (ends.Count == 0) return;
            int end = ends[(int)(hash % (uint)ends.Count)], ex = bx + end % 12, ez = bz + end / 12;
            TryPair(layout, chunk, sizes, entrances, ex, ez, false, hash);
        }

        static bool TryPair(BiteBackCityLayout layout, CityChunk chunk, CityVehicleSize[] sizes,
            List<CityYardEntrance> entrances, int ex, int ez, bool through, uint hash)
        {
            int direction = layout.RoadMask(ex, ez);
            int dx = direction == 1 ? -1 : direction == 2 || direction == 3 ? 1 : 0;
            int dz = direction == 4 ? -1 : direction == 8 || direction == 12 ? 1 : 0;
            if (!through && layout.RoadMask(ex + dx, ez + dz) != (dx != 0 ? 3 : 12)) return false;
            int model = (int)((hash >> 12) % (uint)sizes.Length);
            var size = sizes[model];
            if (!SafeSize(size)) return false;
            // Two parallel cars, facing opposite ways. Their gap is too narrow
            // for a character, while their combined width stays inside the fences.
            float angle = 0;
            for (int candidate = 20; candidate <= 80; candidate++)
            {
                double radians = candidate * Math.PI / 180;
                double across = (size.Width * 2 + .08f) * Math.Cos(radians) + size.Depth * Math.Sin(radians);
                double along = (size.Width * 2 + .08f) * Math.Sin(radians) + size.Depth * Math.Cos(radians);
                if (across >= 4.38 && across <= 4.48 && along <= 5.6) { angle = candidate; break; }
            }
            if (angle == 0) return false;
            float yaw = (dx == 0 ? 0 : 90) + ((hash & 8) == 0 ? angle : -angle);
            float cosine = (float)Math.Cos(yaw * Math.PI / 180), sine = (float)Math.Sin(yaw * Math.PI / 180);
            float gap = (size.Width + .08f) / 2;
            float cx = ex * 5 + 1.25f + (through ? 0 : dx * .8f), cz = ez * 5 + 1.25f + (through ? 0 : dz * .8f);
            var first = new CityVehicle { X = cx - cosine * gap, Z = cz + sine * gap, Yaw = yaw,
                Variant = model, Size = size, Barricade = true, ThroughBarricade = through, Burning = true };
            var second = new CityVehicle { X = cx + cosine * gap, Z = cz - sine * gap, Yaw = yaw + 180,
                Variant = model, Size = size, Barricade = true, ThroughBarricade = through, Burning = true };
            if (ClearEntrances(entrances, first) && ClearEntrances(entrances, second))
            { chunk.Vehicles.Add(first); chunk.Vehicles.Add(second); return true; }
            return false;
        }

        static bool ReachesAvenue(BiteBackCityLayout layout, CityChunkKey key, int x, int z, int blockedX, int blockedZ)
        {
            var seen = new bool[169]; var queue = new int[169];
            int head = 0, tail = 0; queue[tail++] = z * 13 + x; seen[z * 13 + x] = true;
            int[] dx = { -1, 1, 0, 0 }, dz = { 0, 0, -1, 1 };
            while (head < tail)
            {
                int cell = queue[head++]; x = cell % 13; z = cell / 13;
                if (x == 0 || x == 12 || z == 0 || z == 12) return true;
                for (int i = 0; i < 4; i++)
                {
                    int nx = x + dx[i], nz = z + dz[i], next = nz * 13 + nx;
                    if (nx == blockedX && nz == blockedZ || seen[next] || !layout.IsRoad(key.X * 12 + nx, key.Z * 12 + nz)) continue;
                    seen[next] = true; queue[tail++] = next;
                }
            }
            return false;
        }

        static bool ClearTraffic(CityChunk chunk, CityVehicle car)
        {
            var a = car.Footprint;
            foreach (var other in chunk.Vehicles)
            {
                var b = other.Footprint;
                float margin = other.Barricade ? 3 : 1;
                if (a.MinX < b.MaxX + margin && a.MaxX > b.MinX - margin && a.MinZ < b.MaxZ + margin && a.MaxZ > b.MinZ - margin) return false;
            }
            return true;
        }

        static bool SafeSize(CityVehicleSize size)
        { return size.Width > .5f && size.Width <= 1.86f && size.Depth > 1 && size.Depth <= 4.21f && size.Height > .5f; }

        static bool ClearEntrances(List<CityYardEntrance> entrances, CityVehicle car)
        {
            var bounds = car.Footprint;
            foreach (var e in entrances)
                if (bounds.Intersects(e.X - e.NormalX * 2, e.Z - e.NormalZ * 2,
                    e.X + e.NormalX * 3, e.Z + e.NormalZ * 3, 1.8f)) return false;
            return true;
        }
    }
}
