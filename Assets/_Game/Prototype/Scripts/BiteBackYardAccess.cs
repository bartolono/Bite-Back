using System;
using System.Collections.Generic;

namespace BiteBack.Prototype
{
    // Openings are shared data: rendering cuts the fence, navigation sees the
    // actual obstacles, and the same entrance gets a visible garden path.
    public static class BiteBackYardAccess
    {
        static readonly int[] DX = { -1, 1, 0, 0 }, DZ = { 0, 0, -1, 1 };

        public static void Plan(BiteBackCityLayout layout, CityChunk chunk)
        {
            CityPlot fallback = null;
            List<CityYardEntrance> fallbackOptions = null;
            int open = 0;
            foreach (var plot in chunk.Plots)
            {
                // Small strips stay closed. Protect the immediate sides and cap
                // of a dead end; other gardens can provide useful alternative routes.
                if (plot.Width < 4 || plot.Depth < 4) continue;
                bool protectsEnd;
                var options = Candidates(layout, plot, out protectsEnd);
                if (protectsEnd || options.Count == 0) continue;
                if (fallback == null || plot.Width * plot.Depth > fallback.Width * fallback.Depth)
                { fallback = plot; fallbackOptions = options; }
                uint h = layout.Hash(plot.X, plot.Z, 307);
                if ((h >> 16) % 4 == 0) continue;
                Open(plot, options, h); open++;
            }
            if (open == 0 && fallback != null)
                Open(fallback, fallbackOptions, layout.Hash(fallback.X, fallback.Z, 307));
        }

        static List<CityYardEntrance> Candidates(BiteBackCityLayout layout, CityPlot plot, out bool protectsEnd)
        {
            var result = new List<CityYardEntrance>();
            protectsEnd = false;
            int left = plot.X / 2, bottom = plot.Z / 2;
            // Plot coordinates are even, including negative districts.
            int width = plot.Width / 2, depth = plot.Depth / 2;
            for (int side = 0; side < 4; side++)
            {
                var sideOptions = new List<CityYardEntrance>();
                int length = side < 2 ? depth : width;
                for (int n = 0; n < length; n++)
                {
                    int tx = side < 2 ? (side == 0 ? left : left + width - 1) : left + n;
                    int tz = side < 2 ? bottom + n : (side == 2 ? bottom : bottom + depth - 1);
                    int roadX = tx + DX[side], roadZ = tz + DZ[side];
                    if (!layout.IsRoad(roadX, roadZ)) continue;
                    int mask = layout.RoadMask(roadX, roadZ);
                    if (mask != 0 && (mask & (mask - 1)) == 0) { protectsEnd = true; continue; }
                    sideOptions.Add(new CityYardEntrance { X = tx * 5 + 1.25f + DX[side] * 2.5f,
                        Z = tz * 5 + 1.25f + DZ[side] * 2.5f, NormalX = DX[side], NormalZ = DZ[side] });
                }
                if (sideOptions.Count > 0)
                {
                    int index = (int)(layout.Hash(plot.X + side, plot.Z, 311) % (uint)sideOptions.Count);
                    result.Add(sideOptions[index]);
                }
            }
            return result;
        }

        static void Open(CityPlot plot, List<CityYardEntrance> options, uint hash)
        {
            plot.Enclosed = false;
            int desired = 1 + (int)((hash >> 3) % 3), start = (int)(hash % (uint)options.Count);
            for (int i = 0; i < Math.Min(desired, options.Count); i++)
                plot.Entrances.Add(options[(start + i) % options.Count]);
        }

        public static void BuildFences(CityChunk chunk)
        {
            var owners = new int[13, 13];
            for (int z = 0; z <= 12; z++) for (int x = 0; x <= 12; x++) owners[x, z] = -1;
            for (int i = 0; i < chunk.Plots.Count; i++)
            {
                var p = chunk.Plots[i];
                int x = (p.X - chunk.Key.X * 24) / 2, z = (p.Z - chunk.Key.Z * 24) / 2;
                for (int dz = 0; dz < p.Depth / 2; dz++) for (int dx = 0; dx < p.Width / 2; dx++)
                    owners[x + dx, z + dz] = i;
            }
            // Interior fences separate accessible yards from other properties.
            // Otherwise a visible entrance would lead to invisible blocked land.
            for (int edge = 2; edge < 12; edge++)
                for (int axis = 0; axis < 2; axis++)
                {
                    bool alongX = axis == 0;
                    int start = 1;
                    while (start < 12)
                    {
                        if (!InteriorBoundary(chunk, owners, edge, start, alongX)) { start++; continue; }
                        int end = start + 1;
                        while (end < 12 && end - start < 3 && InteriorBoundary(chunk, owners, edge, end, alongX)) end++;
                        float middle = (start + end) * 2.5f - 1.25f, boundary = edge * 5 - 1.25f;
                        chunk.Fences.Add(new CityFence { X = chunk.Key.X * 60 + (alongX ? middle : boundary),
                            Z = chunk.Key.Z * 60 + (alongX ? boundary : middle), AlongX = alongX,
                            Length = (end - start) * 5 + CityFence.Thickness });
                        start = end;
                    }
                }
            foreach (var plot in chunk.Plots) foreach (var entrance in plot.Entrances)
                CutOpening(chunk, entrance);
        }

        static bool InteriorBoundary(CityChunk chunk, int[,] owners, int edge, int n, bool alongX)
        {
            int a = alongX ? owners[n, edge - 1] : owners[edge - 1, n];
            int b = alongX ? owners[n, edge] : owners[edge, n];
            return a >= 0 && b >= 0 && a != b && (!chunk.Plots[a].Enclosed || !chunk.Plots[b].Enclosed);
        }

        static void CutOpening(CityChunk chunk, CityYardEntrance entrance)
        {
            float center = entrance.AlongX ? entrance.X : entrance.Z;
            float line = entrance.AlongX ? entrance.Z : entrance.X;
            float lo = center - CityYardEntrance.Width / 2, hi = center + CityYardEntrance.Width / 2;
            for (int i = chunk.Fences.Count - 1; i >= 0; i--)
            {
                var fence = chunk.Fences[i];
                if (fence.Gate || fence.AlongX != entrance.AlongX || Math.Abs((fence.AlongX ? fence.Z : fence.X) - line) > .001f) continue;
                float mid = fence.AlongX ? fence.X : fence.Z, min = mid - fence.Length / 2, max = mid + fence.Length / 2;
                if (max <= lo || min >= hi) continue;
                chunk.Fences.RemoveAt(i);
                if (min < lo) chunk.Fences.Add(Segment(fence, min, lo));
                if (max > hi) chunk.Fences.Add(Segment(fence, hi, max));
            }
        }

        static CityFence Segment(CityFence fence, float start, float end)
        {
            fence.Length = end - start;
            if (fence.AlongX) fence.X = (start + end) / 2; else fence.Z = (start + end) / 2;
            return fence;
        }
    }
}
