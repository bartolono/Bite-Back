using System;

namespace BiteBack.Prototype
{
    // Streets and their properties are generated together. The boundary
    // avenues stay connected; an interior street can bend, branch or reconnect.
    public static class BiteBackResidentialLayout
    {
        public static bool IsRoad(int x, int z, int rotation, int variant)
        {
            if (x == 0 || z == 0 || x == 12 || z == 12) return true;
            if (x < 0 || z < 0 || x > 12 || z > 12) return false;
            for (int i = 0; i < rotation; i++) { int oldX = x; x = z; z = 12 - oldX; }
            switch (variant)
            {
                case 1:
                    return (z == 4 && x <= 4) || (x == 4 && z >= 4 && z <= 7) ||
                        (z == 7 && x >= 4 && x <= 9) || (x == 9 && z >= 5 && z <= 7);
                case 2:
                    return (z == 6 && x <= 8) || (x == 4 && z >= 2 && z <= 6);
                default:
                    return (z == 4 && x <= 6) || (x == 6 && z >= 4 && z <= 9) ||
                        (z == 9 && x >= 6 && x <= (variant == 3 ? 11 : 9));
            }
        }

        public static CityChunk Generate(BiteBackCityLayout layout, CityChunkKey key, CityBuildingSize[] sizes)
        {
            var chunk = new CityChunk { Key = key, Residential = true };
            int rotation = layout.NeighborhoodRotation(key), variant = layout.NeighborhoodVariant(key);
            var occupied = new bool[13, 13];
            for (int z = 0; z <= 12; z++) for (int x = 0; x <= 12; x++)
                occupied[x, z] = IsRoad(x, z, rotation, variant);
            // Pack the remaining land into lots, including narrow green strips.
            // Access is chosen before placing buildings, so each open yard has room to walk.
            for (int z = 1; z < 12; z++) for (int x = 1; x < 12; x++)
            {
                if (occupied[x, z]) continue;
                int bestW = 1, bestD = 1, score = 0;
                for (int d = 1; d <= 5 && z + d <= 12; d++)
                    for (int w = 1; w <= 5 && x + w <= 12; w++)
                    {
                        bool clear = true;
                        for (int dz = 0; dz < d && clear; dz++) for (int dx = 0; dx < w; dx++)
                            if (occupied[x + dx, z + dz]) { clear = false; break; }
                        int candidate = w * d * 10 - Math.Abs(w - d);
                        if (clear && candidate > score) { bestW = w; bestD = d; score = candidate; }
                    }
                for (int dz = 0; dz < bestD; dz++) for (int dx = 0; dx < bestW; dx++)
                    occupied[x + dx, z + dz] = true;
                var plot = new CityPlot { X = key.X * 24 + x * 2, Z = key.Z * 24 + z * 2,
                    Width = bestW * 2, Depth = bestD * 2, Enclosed = true, Kind = CityPlotKind.Park };
                chunk.Plots.Add(plot);
            }
            BiteBackYardAccess.Plan(layout, chunk);
            foreach (var plot in chunk.Plots)
                Populate(layout, plot, sizes, (plot.X - key.X * 24) / 2,
                    (plot.Z - key.Z * 24) / 2, plot.Width / 2, plot.Depth / 2, rotation, variant);
            // Only street/property boundaries get fences, not arbitrary tunnels
            // drawn on top of a park. Short batches keep streaming work bounded.
            for (int edge = 1; edge <= 12; edge++)
            {
                AddBoundary(chunk, edge, true, rotation, variant);
                AddBoundary(chunk, edge, false, rotation, variant);
            }
            BiteBackYardAccess.BuildFences(chunk);
            return chunk;
        }

        static void Populate(BiteBackCityLayout layout, CityPlot plot, CityBuildingSize[] sizes,
            int x, int z, int w, int d, int rotation, int variant)
        {
            uint hash = layout.Hash(plot.X, plot.Z, 173);
            float setback = plot.Enclosed ? 1 : 2.5f;
            int count = sizes == null || sizes.Length == 0 ? 1 : sizes.Length;
            int selected = -1, turn = 0, fits = 0;
            float width = 0, depth = 0;
            for (int i = 0; i < count; i++) for (int r = 0; r < 4; r++)
            {
                var size = sizes == null || sizes.Length == 0 ? new CityBuildingSize(8, 8) : sizes[i];
                float bw = (r & 1) == 0 ? size.Width : size.Depth, bd = (r & 1) == 0 ? size.Depth : size.Width;
                if (bw > w * 5 - setback * 2 || bd > d * 5 - setback * 2) continue;
                fits++;
                if (layout.Hash(plot.X + i, plot.Z + r, 179) % (uint)fits != 0) continue;
                selected = i; turn = r; width = bw; depth = bd;
            }
            var land = plot.Footprint;
            if (selected >= 0)
            {
                float cx = (land.MinX + land.MaxX) / 2, cz = (land.MinZ + land.MaxZ) / 2;
                // Bring the house towards a street, leaving a garden behind it.
                for (int side = 0; side < 4; side++)
                {
                    int s = (side + (int)(hash & 3)) % 4;
                    bool street = false;
                    if (s < 2) for (int n = 0; n < d; n++) street |= IsRoad(s == 0 ? x - 1 : x + w, z + n, rotation, variant);
                    else for (int n = 0; n < w; n++) street |= IsRoad(x + n, s == 2 ? z - 1 : z + d, rotation, variant);
                    if (!street) continue;
                    if (s == 0) cx = land.MinX + setback + width / 2;
                    if (s == 1) cx = land.MaxX - setback - width / 2;
                    if (s == 2) cz = land.MinZ + setback + depth / 2;
                    if (s == 3) cz = land.MaxZ - setback - depth / 2;
                    break;
                }
                plot.Kind = CityPlotKind.GardenHouse;
                plot.Obstacles.Add(At(plot, cx, cz, width, depth, CityObstacleKind.Building, selected, turn));
            }
            for (int corner = 0; corner < 4; corner++)
            {
                float margin = plot.Enclosed ? 1.5f : 3.9f;
                float cx = (corner & 1) == 0 ? land.MinX + margin : land.MaxX - margin;
                float cz = (corner & 2) == 0 ? land.MinZ + margin : land.MaxZ - margin;
                bool clear = true;
                foreach (var b in plot.Obstacles)
                {
                    var box = b.Footprint;
                    if (cx + 1.25f > box.MinX && cx - 1.25f < box.MaxX &&
                        cz + 1.25f > box.MinZ && cz - 1.25f < box.MaxZ) { clear = false; break; }
                }
                if (clear && ((hash >> corner) & 1) != 0)
                    plot.Obstacles.Add(At(plot, cx, cz, 2.5f, 2.5f,
                        (hash & 16) == 0 ? CityObstacleKind.Tree : CityObstacleKind.Hedge, 0, 0));
            }
        }

        static CityObstacle At(CityPlot plot, float x, float z, float w, float d, CityObstacleKind kind, int variant, int turn)
        {
            return new CityObstacle { X = plot.X, Z = plot.Z, Width = 1, Depth = 1,
                WidthMeters = w, DepthMeters = d, OffsetX = x - plot.X * 2.5f, OffsetZ = z - plot.Z * 2.5f,
                Kind = kind, Variant = variant, QuarterTurns = turn };
        }

        static int BoundaryKind(int ax, int az, int bx, int bz, int rotation, int variant)
        {
            bool a = IsRoad(ax, az, rotation, variant), b = IsRoad(bx, bz, rotation, variant);
            if (a == b) return 0;
            int rx = a ? ax : bx, rz = a ? az : bz, lx = a ? bx : ax, lz = a ? bz : az;
            if (rx == 0 || rz == 0 || rx == 12 || rz == 12) return 1;
            int degree = (IsRoad(rx - 1, rz, rotation, variant) ? 1 : 0) + (IsRoad(rx + 1, rz, rotation, variant) ? 1 : 0) +
                (IsRoad(rx, rz - 1, rotation, variant) ? 1 : 0) + (IsRoad(rx, rz + 1, rotation, variant) ? 1 : 0);
            return degree == 1 && IsRoad(rx * 2 - lx, rz * 2 - lz, rotation, variant) ? 2 : 1;
        }

        static void AddBoundary(CityChunk chunk, int edge, bool alongX, int rotation, int variant)
        {
            int start = 1;
            while (start < 12)
            {
                int kind = alongX ? BoundaryKind(start, edge - 1, start, edge, rotation, variant) :
                    BoundaryKind(edge - 1, start, edge, start, rotation, variant);
                if (kind == 0) { start++; continue; }
                int end = start + 1;
                while (end < 12 && end - start < 3)
                {
                    int next = alongX ? BoundaryKind(end, edge - 1, end, edge, rotation, variant) :
                        BoundaryKind(edge - 1, end, edge, end, rotation, variant);
                    if (next != kind) break;
                    end++;
                }
                float middle = (start + end) * 2.5f - 1.25f, boundary = edge * 5 - 1.25f;
                chunk.Fences.Add(new CityFence { X = chunk.Key.X * 60 + (alongX ? middle : boundary),
                    Z = chunk.Key.Z * 60 + (alongX ? boundary : middle), AlongX = alongX,
                    Length = (end - start) * 5 + CityFence.Thickness, Gate = kind == 2, Metal = kind == 2 });
                start = end;
            }
        }
    }
}
