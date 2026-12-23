using System;
using System.Collections.Generic;

namespace BiteBack.Prototype
{
    // Editor-baked anchors avoid floating fire over a roof's bounding box or chimney.
    // Runtime needs neither readable model meshes nor extra mesh colliders.
    public static class BiteBackRoofSurface
    {
        public struct Point
        {
            public float X, Y, Z;
            public Point(float x, float y, float z) { X = x; Y = y; Z = z; }
        }
        public struct Triangle
        {
            public Point A, B, C;
            public Triangle(Point a, Point b, Point c) { A = a; B = b; C = c; }
        }
        public static bool FindAnchor(IList<Triangle> triangles, out Point normalized)
        {
            normalized = new Point();
            if (triangles == null || triangles.Count == 0) return false;
            Point min = triangles[0].A, max = min;
            foreach (var t in triangles)
            { Expand(t.A, ref min, ref max); Expand(t.B, ref min, ref max); Expand(t.C, ref min, ref max); }
            float height = max.Y - min.Y;
            if (height < .001f || float.IsNaN(height) || float.IsInfinity(height)) return false;
            float cx = (min.X + max.X) / 2, cz = (min.Z + max.Z) / 2;
            float[] offsetsX = { 0, -.18f, .18f, 0, 0 }, offsetsZ = { 0, 0, 0, -.18f, .18f };
            for (int i = 0; i < offsetsX.Length; i++)
            {
                float x = cx + offsetsX[i] * (max.X - min.X), z = cz + offsetsZ[i] * (max.Z - min.Z);
                float top = float.NegativeInfinity;
                foreach (var t in triangles)
                {
                    float y;
                    if (HeightAt(t, x, z, out y)) top = Math.Max(top, y);
                }
                if (top < min.Y + height * .45f || float.IsInfinity(top) || float.IsNaN(top)) continue;
                normalized = new Point((x - cx) / height, (top - min.Y) / height, (z - cz) / height);
                return true;
            }
            return false;
        }
        static void Expand(Point p, ref Point min, ref Point max)
        {
            min.X = Math.Min(min.X, p.X); min.Y = Math.Min(min.Y, p.Y); min.Z = Math.Min(min.Z, p.Z);
            max.X = Math.Max(max.X, p.X); max.Y = Math.Max(max.Y, p.Y); max.Z = Math.Max(max.Z, p.Z);
        }
        static bool HeightAt(Triangle t, float x, float z, out float y)
        {
            y = 0;
            double bx = t.B.X - t.A.X, bz = t.B.Z - t.A.Z, cx = t.C.X - t.A.X, cz = t.C.Z - t.A.Z;
            double determinant = bx * cz - bz * cx;
            if (Math.Abs(determinant) < .00000001) return false;
            double u = ((x - t.A.X) * cz - (z - t.A.Z) * cx) / determinant;
            double v = (bx * (z - t.A.Z) - bz * (x - t.A.X)) / determinant;
            if (u < -.00001 || v < -.00001 || u + v > 1.00001) return false;
            y = (float)(t.A.Y + u * (t.B.Y - t.A.Y) + v * (t.C.Y - t.A.Y));
            return true;
        }
    }
}
