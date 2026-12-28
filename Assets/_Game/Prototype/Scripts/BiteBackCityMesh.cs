using System.Collections.Generic;
using UnityEngine;

namespace BiteBack.Prototype
{
    // One small surface mesh per district, shared materials, no per-road GameObjects.
    public sealed class BiteBackCityMesh
    {
        public const float MainLaneHalfWidth = 1.85f, ResidentialLaneHalfWidth = 1.6f;
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<int>[] triangles;
        public BiteBackCityMesh(int materialCount)
        {
            triangles = new List<int>[materialCount];
            for (int i = 0; i < materialCount; i++) triangles[i] = new List<int>();
        }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int material)
        {
            int first = vertices.Count;
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int i = 0; i < 4; i++) normals.Add(normal);
            var t = triangles[material];
            t.Add(first); t.Add(first + 1); t.Add(first + 2);
            t.Add(first); t.Add(first + 2); t.Add(first + 3);
        }
        public void Rect(float x, float z, float width, float depth, float y, int material)
        {
            float l = x - width / 2, r = x + width / 2, b = z - depth / 2, f = z + depth / 2;
            Quad(new Vector3(l, y, b), new Vector3(l, y, f), new Vector3(r, y, f), new Vector3(r, y, b), material);
        }
        // Widths at the negative and positive ends of Z (or X when alongX).
        public void Taper(float x, float z, float startWidth, float endWidth, float length,
            float y, int material, bool alongX = false)
        {
            float a = startWidth / 2, b = endWidth / 2, half = length / 2;
            if (alongX)
                Quad(new Vector3(x - half, y, z - a), new Vector3(x - half, y, z + a),
                    new Vector3(x + half, y, z + b), new Vector3(x + half, y, z - b), material);
            else
                Quad(new Vector3(x - a, y, z - half), new Vector3(x - b, y, z + half),
                    new Vector3(x + b, y, z + half), new Vector3(x + a, y, z - half), material);
        }
        void TriangleUp(Vector3 a, Vector3 b, Vector3 c, int material)
        {
            if (Vector3.Cross(b - a, c - a).y < 0) { var swap = b; b = c; c = swap; }
            int first = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            normals.Add(Vector3.up); normals.Add(Vector3.up); normals.Add(Vector3.up);
            var t = triangles[material];
            t.Add(first); t.Add(first + 1); t.Add(first + 2);
        }
        public void Box(float x, float z, float width, float depth, float bottom, float height, int material)
        {
            float l = x - width / 2, r = x + width / 2, b = z - depth / 2, f = z + depth / 2, top = bottom + height;
            Rect(x, z, width, depth, top, material);
            Quad(new Vector3(l, bottom, b), new Vector3(l, top, b), new Vector3(r, top, b), new Vector3(r, bottom, b), material);
            Quad(new Vector3(r, bottom, f), new Vector3(r, top, f), new Vector3(l, top, f), new Vector3(l, bottom, f), material);
            Quad(new Vector3(l, bottom, f), new Vector3(l, top, f), new Vector3(l, top, b), new Vector3(l, bottom, b), material);
            Quad(new Vector3(r, bottom, b), new Vector3(r, top, b), new Vector3(r, top, f), new Vector3(r, bottom, f), material);
        }
        public void Road(float x, float z, int mask, bool residential = false)
        {
            float lane = residential ? ResidentialLaneHalfWidth : MainLaneHalfWidth;
            Road(x, z, mask, residential, lane, lane, lane, lane, lane);
        }
        public void Road(float x, float z, BiteBackCityLayout layout, int tileX, int tileZ)
        {
            int mask = layout.RoadMask(tileX, tileZ);
            if (mask == 0) return;
            bool residential = ResidentialRoad(layout, tileX, tileZ);
            float lane = residential ? ResidentialLaneHalfWidth : MainLaneHalfWidth;
            // Both tiles compute the same shared edge, including district seams.
            Road(x, z, mask, residential, lane,
                (lane + LaneWidth(layout, tileX - 1, tileZ)) / 2,
                (lane + LaneWidth(layout, tileX + 1, tileZ)) / 2,
                (lane + LaneWidth(layout, tileX, tileZ - 1)) / 2,
                (lane + LaneWidth(layout, tileX, tileZ + 1)) / 2);
        }
        static bool ResidentialRoad(BiteBackCityLayout layout, int x, int z)
        {
            int tiles = BiteBackCityLayout.RoadTiles;
            return BiteBackCityLayout.Mod(x, tiles) != 0 && BiteBackCityLayout.Mod(z, tiles) != 0 &&
                layout.IsResidential(new CityChunkKey(BiteBackCityLayout.FloorDiv(x, tiles), BiteBackCityLayout.FloorDiv(z, tiles)));
        }
        static float LaneWidth(BiteBackCityLayout layout, int x, int z)
        { return ResidentialRoad(layout, x, z) ? ResidentialLaneHalfWidth : MainLaneHalfWidth; }
        void Road(float x, float z, int mask, bool residential, float lane,
            float west, float east, float south, float north)
        {
            const float edge = 2.5f;
            Rect(x, z, 5, 5, .012f, 1);
            Rect(x, z, lane * 2, lane * 2, .024f, 0);
            float offset = (edge + lane) / 2, length = edge - lane;
            bool w = (mask & BiteBackCityLayout.West) != 0, e = (mask & BiteBackCityLayout.East) != 0;
            bool s = (mask & BiteBackCityLayout.South) != 0, n = (mask & BiteBackCityLayout.North) != 0;
            if (w) Taper(x - offset, z, west * 2, lane * 2, length, .024f, 0, true);
            if (e) Taper(x + offset, z, lane * 2, east * 2, length, .024f, 0, true);
            if (s) Taper(x, z - offset, south * 2, lane * 2, length, .024f, 0);
            if (n) Taper(x, z + offset, lane * 2, north * 2, length, .024f, 0);
            // Chamfer the inner curb corners instead of leaving square white teeth.
            if (w && s) RoadCorner(x, z, -1, -1, lane, west, south);
            if (w && n) RoadCorner(x, z, -1, 1, lane, west, north);
            if (e && s) RoadCorner(x, z, 1, -1, lane, east, south);
            if (e && n) RoadCorner(x, z, 1, 1, lane, east, north);
            // Two equally spaced dashes per five-metre tile, including chunk seams.
            // Small residential streets, bends and intersections have no centre line.
            bool eastWest = mask == (BiteBackCityLayout.West | BiteBackCityLayout.East);
            bool northSouth = mask == (BiteBackCityLayout.South | BiteBackCityLayout.North);
            if (residential || (!eastWest && !northSouth)) return;
            for (int sign = -1; sign <= 1; sign += 2)
                Rect(x + (eastWest ? sign * 1.25f : 0), z + (northSouth ? sign * 1.25f : 0),
                    eastWest ? 1.2f : .07f, eastWest ? .07f : 1.2f, .032f, 2);
        }
        void RoadCorner(float x, float z, int sx, int sz, float lane, float widthX, float widthZ)
        {
            TriangleUp(new Vector3(x + sx * lane, .024f, z + sz * lane),
                new Vector3(x + sx * 2.5f, .024f, z + sz * widthX),
                new Vector3(x + sx * widthZ, .024f, z + sz * 2.5f), 0);
        }
        public Mesh Create()
        {
            var mesh = new Mesh { name = "Bite Back district surfaces" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateBounds();
            // These meshes are only rendered, never read back or used as mesh colliders.
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
