using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BiteBack.Prototype
{
    // Three small shared meshes and one material for the existing pickup pool. No primitive colliders.
    public sealed class BiteBackPickupVisuals : IDisposable
    {
        readonly Mesh[] meshes;
        readonly Material material;

        public BiteBackPickupVisuals(Material fallback)
        {
            material = Resources.Load<Material>("BiteBackPickups/PickupVertexColor");
            if (material == null)
            {
                material = fallback;
                Debug.LogWarning("Bite Back: brakuje materiału power-upów. Wgraj folder Resources/BiteBackPickups razem z plikami .meta.");
            }
            meshes = new[] { Medkit(), DamageBoost(), Grenade() };
        }

        public Mesh MeshFor(int kind) { return meshes[Mathf.Clamp(kind, 0, 2)]; }

        public GameObject Create(string name, Transform parent, out MeshFilter filter)
        {
            var view = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            view.transform.SetParent(parent, false);
            filter = view.GetComponent<MeshFilter>();
            filter.sharedMesh = meshes[0];
            var renderer = view.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return view;
        }

        public void Dispose()
        {
            foreach (var mesh in meshes) if (mesh != null) UnityEngine.Object.Destroy(mesh);
            // The Resources material is shared, so the pool does not own it.
        }

        static Mesh Medkit()
        {
            var b = new Builder();
            Color white = new Color(.93f, .98f, .97f), green = new Color(.12f, .95f, .47f);
            Color dark = new Color(.16f, .25f, .29f), seam = new Color(.62f, .74f, .75f);
            b.Box(new Vector3(0, -.08f, 0), new Vector3(.86f, .56f, .42f), white);
            b.Box(new Vector3(0, -.08f, 0), new Vector3(.88f, .055f, .44f), seam);
            b.Box(new Vector3(-.2f, .29f, 0), new Vector3(.065f, .2f, .12f), dark);
            b.Box(new Vector3(.2f, .29f, 0), new Vector3(.065f, .2f, .12f), dark);
            b.Box(new Vector3(0, .39f, 0), new Vector3(.465f, .065f, .12f), dark);
            for (int side = -1; side <= 1; side += 2)
            {
                var center = new Vector3(0, -.07f, side * .224f);
                b.Box(center, new Vector3(.34f, .085f, .025f), green);
                b.Box(center, new Vector3(.085f, .34f, .025f), green);
            }
            b.Box(new Vector3(0, .207f, 0), new Vector3(.32f, .018f, .08f), green);
            b.Box(new Vector3(0, .207f, 0), new Vector3(.09f, .018f, .3f), green);
            return b.Build("Bite Back Medkit");
        }

        static Mesh DamageBoost()
        {
            var b = new Builder();
            var points = new[] { new Vector2(-.04f, .5f), new Vector2(-.30f, -.02f), new Vector2(-.06f, -.02f),
                new Vector2(-.18f, -.5f), new Vector2(.32f, .12f), new Vector2(.08f, .12f) };
            // Triangulation of the concave lightning silhouette, in counterclockwise order.
            int[] triangles = { 5, 0, 1, 5, 1, 2, 5, 2, 3, 3, 4, 5 };
            Color gold = new Color(1, .84f, .12f), edge = new Color(1, .57f, .055f);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector2 a = points[triangles[i]], c = points[triangles[i + 1]], d = points[triangles[i + 2]];
                b.Triangle(new Vector3(a.x, a.y, .11f), new Vector3(c.x, c.y, .11f), new Vector3(d.x, d.y, .11f), gold);
                b.Triangle(new Vector3(d.x, d.y, -.11f), new Vector3(c.x, c.y, -.11f), new Vector3(a.x, a.y, -.11f), gold);
            }
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = points[i], c = points[(i + 1) % points.Length];
                b.Quad(new Vector3(a.x, a.y, -.11f), new Vector3(c.x, c.y, -.11f),
                    new Vector3(c.x, c.y, .11f), new Vector3(a.x, a.y, .11f), edge);
            }
            return b.Build("Bite Back Damage Bolt");
        }

        static Mesh Grenade()
        {
            var b = new Builder();
            Color red = new Color(.94f, .25f, .16f), dark = new Color(.17f, .23f, .27f), metal = new Color(.8f, .87f, .89f);
            b.Lathe(new[] { new Vector2(-.37f, .14f), new Vector2(-.28f, .25f),
                new Vector2(.08f, .27f), new Vector2(.22f, .18f) }, 8, red);
            b.Lathe(new[] { new Vector2(-.085f, .278f), new Vector2(-.015f, .278f) }, 8, dark);
            b.Lathe(new[] { new Vector2(.22f, .1f), new Vector2(.33f, .1f) }, 8, dark);
            b.Box(new Vector3(.1f, .34f, 0), new Vector3(.34f, .065f, .12f), metal);
            b.Box(new Vector3(.235f, .18f, 0), new Vector3(.07f, .33f, .12f), metal);
            b.Ring(new Vector3(-.15f, .34f, 0), .115f, .025f, metal);
            return b.Build("Bite Back Grenade Pickup");
        }

        sealed class Builder
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<int> indices = new List<int>();
            readonly List<Color32> colors = new List<Color32>();
            static readonly Vector3 Light = new Vector3(-.4f, .8f, -.4f).normalized;

            Color32 Shade(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                float brightness = .7f + .3f * Mathf.Max(0, Vector3.Dot(Vector3.Cross(b - a, c - a).normalized, Light));
                return new Color(color.r * brightness, color.g * brightness, color.b * brightness, 1);
            }

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                int first = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                Color32 shade = Shade(a, b, c, color);
                colors.Add(shade); colors.Add(shade); colors.Add(shade);
                indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
            {
                int first = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                Color32 shade = Shade(a, b, c, color);
                for (int i = 0; i < 4; i++) colors.Add(shade);
                indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
                indices.Add(first); indices.Add(first + 2); indices.Add(first + 3);
            }

            public void Box(Vector3 center, Vector3 size, Color color)
            {
                Vector3 lo = center - size * .5f, hi = center + size * .5f;
                Quad(new Vector3(lo.x, lo.y, hi.z), new Vector3(hi.x, lo.y, hi.z), new Vector3(hi.x, hi.y, hi.z), new Vector3(lo.x, hi.y, hi.z), color);
                Quad(new Vector3(hi.x, lo.y, lo.z), new Vector3(lo.x, lo.y, lo.z), new Vector3(lo.x, hi.y, lo.z), new Vector3(hi.x, hi.y, lo.z), color);
                Quad(new Vector3(hi.x, lo.y, hi.z), new Vector3(hi.x, lo.y, lo.z), new Vector3(hi.x, hi.y, lo.z), new Vector3(hi.x, hi.y, hi.z), color);
                Quad(new Vector3(lo.x, lo.y, lo.z), new Vector3(lo.x, lo.y, hi.z), new Vector3(lo.x, hi.y, hi.z), new Vector3(lo.x, hi.y, lo.z), color);
                Quad(new Vector3(lo.x, hi.y, hi.z), new Vector3(hi.x, hi.y, hi.z), new Vector3(hi.x, hi.y, lo.z), new Vector3(lo.x, hi.y, lo.z), color);
                Quad(new Vector3(lo.x, lo.y, lo.z), new Vector3(hi.x, lo.y, lo.z), new Vector3(hi.x, lo.y, hi.z), new Vector3(lo.x, lo.y, hi.z), color);
            }

            static Vector3 Radial(Vector2 ring, int side, int sides)
            {
                float angle = side * Mathf.PI * 2 / sides;
                return new Vector3(Mathf.Cos(angle) * ring.y, ring.x, Mathf.Sin(angle) * ring.y);
            }

            public void Lathe(Vector2[] rings, int sides, Color color)
            {
                for (int side = 0; side < sides; side++)
                {
                    for (int r = 0; r < rings.Length - 1; r++)
                        Quad(Radial(rings[r], side, sides), Radial(rings[r + 1], side, sides),
                            Radial(rings[r + 1], side + 1, sides), Radial(rings[r], side + 1, sides), color);
                    Triangle(new Vector3(0, rings[0].x, 0), Radial(rings[0], side, sides), Radial(rings[0], side + 1, sides), color);
                    int last = rings.Length - 1;
                    Triangle(new Vector3(0, rings[last].x, 0), Radial(rings[last], side + 1, sides), Radial(rings[last], side, sides), color);
                }
            }

            static Vector3 RingPoint(Vector3 center, float radius, float thickness, int segment, int side)
            {
                float around = segment * Mathf.PI * 2 / 12, tube = side * Mathf.PI * 2 / 4;
                float r = radius + Mathf.Cos(tube) * thickness;
                return center + new Vector3(Mathf.Cos(around) * r, Mathf.Sin(around) * r, Mathf.Sin(tube) * thickness);
            }

            public void Ring(Vector3 center, float radius, float thickness, Color color)
            {
                for (int segment = 0; segment < 12; segment++)
                    for (int side = 0; side < 4; side++)
                        Quad(RingPoint(center, radius, thickness, segment, side), RingPoint(center, radius, thickness, segment + 1, side),
                            RingPoint(center, radius, thickness, segment + 1, side + 1), RingPoint(center, radius, thickness, segment, side + 1), color);
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
