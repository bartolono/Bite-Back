using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BiteBack.Prototype
{
    public sealed class BiteBackWorld : MonoBehaviour
    {
        public CityGrid Grid { get; private set; }
        public BiteBackNavigation Navigation { get; private set; }
        public int LoadedChunkCount { get { return chunks.Count; } }
        public int PendingChunkCount { get { return pending.Count; } }
        readonly Dictionary<CityChunkKey, ChunkView> chunks = new Dictionary<CityChunkKey, ChunkView>();
        readonly Queue<CityChunkKey> pending = new Queue<CityChunkKey>();
        BiteBackSettings settings;
        BiteBackCitySettings citySettings;
        GameObject[] buildingTemplates;
        float[] buildingHeights;
        CityBuildingSize[] buildingSizes;
        GameObject treeTemplate;
        Material[] surfaceMaterials;

        sealed class ChunkView
        {
            public GameObject Root;
            public Mesh Surface;
            public CityChunk Data;
            public int PlotsBuilt;
            public bool Ready { get { return PlotsBuilt == Data.Plots.Count; } }
        }

        public void Generate(int seed, BiteBackSettings source)
        {
            settings = source;
            citySettings = Resources.Load<BiteBackCitySettings>("BiteBackCitySettings");
            CreateMaterials();
            CreateTemplates();
            Grid = new CityGrid(seed, buildingSizes);
            Navigation = new BiteBackNavigation(Grid);
            SyncChunks();
            // The first spawn and camera must see complete terrain immediately.
            while (pending.Count > 0) StreamPlots(4);
        }

        void CreateMaterials()
        {
            Color[] colors = { new Color(.23f, .27f, .31f), new Color(.78f, .83f, .83f),
                new Color(.92f, .90f, .72f), new Color(.28f, .50f, .31f), new Color(.40f, .58f, .34f),
                new Color(.70f, .65f, .52f), new Color(.14f, .36f, .20f), new Color(.38f, .25f, .16f) };
            surfaceMaterials = new Material[colors.Length];
            Material source = settings.pavementMaterial != null ? settings.pavementMaterial : settings.groundMaterial;
            for (int i = 0; i < colors.Length; i++)
            {
                var material = new Material(source) { name = "City surface " + i, enableInstancing = true };
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", null);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", null);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colors[i]);
                if (material.HasProperty("_Color")) material.SetColor("_Color", colors[i]);
                surfaceMaterials[i] = material;
            }
        }

        void CreateTemplates()
        {
            var templates = new GameObject("City visual templates");
            templates.transform.SetParent(transform, false);
            templates.SetActive(false);
            var scale = Resources.Load<BiteBackBuildingScaleSettings>("BiteBackBuildingScaleSettings");
            int count = settings.buildings == null ? 0 : settings.buildings.Length;
            buildingTemplates = new GameObject[Mathf.Max(1, count)];
            buildingHeights = new float[buildingTemplates.Length];
            buildingSizes = new CityBuildingSize[buildingTemplates.Length];
            for (int i = 0; i < buildingTemplates.Length; i++)
            {
                BuildingVisual visual = i < count ? settings.buildings[i] : null;
                buildingHeights[i] = scale == null ? BiteBackBuildingScaleSettings.DefaultBuildingHeight :
                    scale.HeightFor(visual == null ? null : visual.model);
                var template = visual == null ? null : BiteBackVisuals.Model(visual.model, templates.transform,
                    visual.material, buildingHeights[i], 19.5f, 19.5f, false);
                if (template == null)
                {
                    template = new GameObject("Building placeholder template");
                    template.transform.SetParent(templates.transform, false);
                    BiteBackVisuals.Primitive("Building", PrimitiveType.Cube, template.transform,
                        Vector3.up * buildingHeights[i] / 2, new Vector3(8, buildingHeights[i], 8), settings.wallMaterial);
                }
                Bounds bounds;
                if (!BiteBackVisuals.GeometryBounds(template.transform, out bounds))
                    bounds = new Bounds(Vector3.up * buildingHeights[i] / 2, new Vector3(8, buildingHeights[i], 8));
                buildingHeights[i] = bounds.size.y;
                buildingSizes[i] = new CityBuildingSize(bounds.size.x, bounds.size.z);
                buildingTemplates[i] = template;
            }
            if (citySettings != null)
                treeTemplate = BiteBackVisuals.Model(citySettings.treeModel, templates.transform,
                    citySettings.treeMaterial, 3.8f, 2.3f, 2.3f, true);
        }

        void SyncChunks()
        {
            var remove = new List<CityChunkKey>();
            foreach (var item in chunks)
                if (Grid.GetChunk(item.Key) == null) remove.Add(item.Key);
            foreach (var key in remove)
            {
                var view = chunks[key];
                view.Root.SetActive(false);
                Destroy(view.Root);
                Destroy(view.Surface);
                chunks.Remove(key);
            }
            pending.Clear();
            // Nearer districts first. The newly loaded ring is at least 60 m away.
            for (int ring = 0; ring <= 1; ring++)
                for (int dz = -ring; dz <= ring; dz++)
                    for (int dx = -ring; dx <= ring; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != ring) continue;
                        var key = new CityChunkKey(Grid.CenterChunk.X + dx, Grid.CenterChunk.Z + dz);
                        ChunkView view;
                        if (!chunks.TryGetValue(key, out view) || !view.Ready) pending.Enqueue(key);
                    }
        }

        void StreamPlots(int budget)
        {
            while (budget > 0 && pending.Count > 0)
            {
                var key = pending.Peek();
                ChunkView view;
                if (!chunks.TryGetValue(key, out view))
                {
                    view = CreateShell(Grid.GetChunk(key));
                    chunks.Add(key, view);
                }
                if (!view.Ready) { AddPlot(view, view.Data.Plots[view.PlotsBuilt++]); budget--; }
                if (view.Ready) pending.Dequeue();
            }
        }

        ChunkView CreateShell(CityChunk data)
        {
            var root = new GameObject("District " + data.Key);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(data.Key.X * BiteBackCityLayout.ChunkSize, 0,
                data.Key.Z * BiteBackCityLayout.ChunkSize);
            float size = BiteBackCityLayout.ChunkSize, middle = (size - CityGrid.CellSize) / 2;
            BiteBackVisuals.Primitive("Ground", PrimitiveType.Cube, root.transform,
                new Vector3(middle, -.5f, middle), new Vector3(size, 1, size),
                settings.pavementMaterial != null ? settings.pavementMaterial : settings.groundMaterial, true);
            var mesh = new BiteBackCityMesh(surfaceMaterials.Length);
            for (int z = 0; z < BiteBackCityLayout.RoadTiles; z++)
                for (int x = 0; x < BiteBackCityLayout.RoadTiles; x++)
                {
                    int mask = Grid.Layout.RoadMask(data.Key.X * BiteBackCityLayout.RoadTiles + x,
                        data.Key.Z * BiteBackCityLayout.RoadTiles + z);
                    if (mask != 0) mesh.Road(x * 5 + 1.25f, z * 5 + 1.25f, mask);
                }
            foreach (var plot in data.Plots)
            {
                float x = LocalX(data, plot.X) + (BiteBackCityLayout.PlotCells - 1) * CityGrid.CellSize / 2;
                float z = LocalZ(data, plot.Z) + (BiteBackCityLayout.PlotCells - 1) * CityGrid.CellSize / 2;
                float width = BiteBackCityLayout.PlotCells * CityGrid.CellSize - .3f;
                if (plot.Kind != CityPlotKind.Courtyard)
                    mesh.Rect(x, z, width, width, .014f, plot.Kind == CityPlotKind.Park ? 3 : 4);
                mesh.Rect(x, z, width, 2.4f, .020f, 5);
                if (plot.Kind != CityPlotKind.GardenHouse) mesh.Rect(x, z, 2.4f, width, .020f, 5);
                foreach (var b in plot.Obstacles)
                {
                    float bx = LocalX(data, b.X), bz = LocalZ(data, b.Z);
                    if (b.Kind == CityObstacleKind.Hedge) mesh.Box(bx, bz, 2.5f, 2.5f, 0, .9f, 6);
                    if (b.Kind == CityObstacleKind.Tree && treeTemplate == null)
                    {
                        mesh.Box(bx, bz, .38f, .38f, 0, 2, 7);
                        mesh.Box(bx, bz, 2.3f, 2.3f, 1.6f, 2.2f, 6);
                    }
                }
            }
            Mesh surface = mesh.Create();
            var surfaceObject = new GameObject("Roads, gardens and paths", typeof(MeshFilter), typeof(MeshRenderer));
            surfaceObject.transform.SetParent(root.transform, false);
            surfaceObject.GetComponent<MeshFilter>().sharedMesh = surface;
            var renderer = surfaceObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = surfaceMaterials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return new ChunkView { Root = root, Data = data, Surface = surface };
        }

        static float LocalX(CityChunk chunk, int x) { return (x - chunk.Key.X * BiteBackCityLayout.ChunkCells) * CityGrid.CellSize; }
        static float LocalZ(CityChunk chunk, int z) { return (z - chunk.Key.Z * BiteBackCityLayout.ChunkCells) * CityGrid.CellSize; }

        void AddPlot(ChunkView view, CityPlot plot)
        {
            foreach (var b in plot.Obstacles)
            {
                bool building = b.Kind == CityObstacleKind.Building;
                int variant = b.Variant % buildingTemplates.Length;
                float height = building ? buildingHeights[variant] : b.Kind == CityObstacleKind.Tree ? 3.8f : .9f;
                var footprint = b.Footprint;
                float width = footprint.MaxX - footprint.MinX;
                float depth = footprint.MaxZ - footprint.MinZ;
                var obstacle = new GameObject(b.Kind.ToString());
                obstacle.transform.SetParent(view.Root.transform, false);
                obstacle.transform.localPosition = new Vector3(LocalX(view.Data, b.X) + (b.Width - 1) * CityGrid.CellSize / 2,
                    0, LocalZ(view.Data, b.Z) + (b.Depth - 1) * CityGrid.CellSize / 2);
                var collider = obstacle.AddComponent<BoxCollider>();
                collider.center = Vector3.up * height / 2;
                collider.size = new Vector3(width, height, depth);
                GameObject template = building ? buildingTemplates[variant] : b.Kind == CityObstacleKind.Tree ? treeTemplate : null;
                if (template == null) continue;
                var model = Instantiate(template, obstacle.transform, false);
                model.transform.localRotation = Quaternion.Euler(0, b.QuarterTurns * 90, 0);
                // The template already has uniform model scale; rotation must not stretch it.
                model.transform.localScale = Vector3.one;
            }
        }

        public static Vector3 Position(int x, int z)
        { return new Vector3(BiteBackCityLayout.Center(x), 0, BiteBackCityLayout.Center(z)); }
        public static Vector2Int Cell(Vector3 p)
        { return new Vector2Int(BiteBackCityLayout.Cell(p.x), BiteBackCityLayout.Cell(p.z)); }

        public void UpdateTarget(Vector3 player)
        {
            var c = Cell(player);
            if (Grid.CenterAt(c.x, c.y)) SyncChunks();
            StreamPlots(citySettings == null ? 1 : Mathf.Clamp(citySettings.plotsPerFrame, 1, 4));
            Navigation.UpdateTarget(new BiteBackNavPoint(player.x, player.z));
        }
        public bool ReadyAt(Vector3 position)
        {
            var c = Cell(position);
            ChunkView view;
            return chunks.TryGetValue(BiteBackCityLayout.ChunkAtCell(c.x, c.y), out view) && view.Ready;
        }
        public Vector3 NextWaypoint(Vector3 from, Vector3 player, int routeBias = 0, bool recenter = false)
        {
            BiteBackNavPoint point;
            return Navigation.TryWaypoint(new BiteBackNavPoint(from.x, from.z), new BiteBackNavPoint(player.x, player.z),
                routeBias, recenter, out point) ? new Vector3(point.X, 0, point.Z) : new Vector3(from.x, 0, from.z);
        }
        public bool RandomFree(Vector3 origin, float minDistance, float maxDistance, Camera hiddenFrom, out Vector3 point)
        {
            var center = Cell(origin);
            int radius = Mathf.CeilToInt(maxDistance / CityGrid.CellSize);
            for (int attempt = 0; attempt < 160; attempt++)
            {
                int x = center.x + UnityEngine.Random.Range(-radius, radius + 1), z = center.y + UnityEngine.Random.Range(-radius, radius + 1);
                if (!Grid.IsOpen(x, z) || Grid.Distance[Grid.Index(x, z)] < 0) continue;
                point = Position(x, z);
                float squared = (point - origin).sqrMagnitude;
                if (squared < minDistance * minDistance || squared > maxDistance * maxDistance || !ReadyAt(point)) continue;
                if (hiddenFrom != null)
                {
                    Vector3 v = hiddenFrom.WorldToViewportPoint(point + Vector3.up);
                    if (v.z > 0 && v.x > -.05f && v.x < 1.05f && v.y > -.05f && v.y < 1.05f) continue;
                }
                return true;
            }
            point = Vector3.zero;
            return false;
        }
        void OnDestroy()
        {
            foreach (var view in chunks.Values) if (view.Surface != null) Destroy(view.Surface);
            if (surfaceMaterials != null)
                foreach (var material in surfaceMaterials) if (material != null) Destroy(material);
        }
    }
}
