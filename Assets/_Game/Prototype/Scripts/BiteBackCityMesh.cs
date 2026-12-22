using System.Collections.Generic;
using UnityEngine;

namespace BiteBack.Prototype
{
    // One small surface mesh per district, shared materials, no per-road GameObjects.
    public sealed class BiteBackCityMesh
    {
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
            const float edge = 2.5f;
            float lane = residential ? 1.6f : 1.85f;
            Rect(x, z, 5, 5, .012f, 1);
            Rect(x, z, lane * 2, lane * 2, .024f, 0);
            int[] flags = { BiteBackCityLayout.West, BiteBackCityLayout.East, BiteBackCityLayout.South, BiteBackCityLayout.North };
            for (int i = 0; i < 4; i++)
            {
                if ((mask & flags[i]) == 0) continue;
                float sign = i % 2 == 0 ? -1 : 1;
                bool horizontal = i < 2;
                float offset = sign * (edge + lane) / 2;
                Rect(x + (horizontal ? offset : 0), z + (horizontal ? 0 : offset),
                    horizontal ? edge - lane : lane * 2, horizontal ? lane * 2 : edge - lane, .024f, 0);
            }
            // Two equally spaced dashes per five-metre tile, including chunk seams.
            // Small residential streets, bends and intersections have no centre line.
            bool eastWest = mask == (BiteBackCityLayout.West | BiteBackCityLayout.East);
            bool northSouth = mask == (BiteBackCityLayout.South | BiteBackCityLayout.North);
            if (residential || (!eastWest && !northSouth)) return;
            for (int sign = -1; sign <= 1; sign += 2)
                Rect(x + (eastWest ? sign * 1.25f : 0), z + (northSouth ? sign * 1.25f : 0),
                    eastWest ? 1.2f : .07f, eastWest ? .07f : 1.2f, .032f, 2);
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
