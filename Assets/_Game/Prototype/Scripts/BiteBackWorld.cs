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
        GameObject[] fenceTemplates;
        GameObject[] vehicleTemplates = new GameObject[0];
        CityVehicleSize[] vehicleSizes = new CityVehicleSize[0];
        Material burntCarMaterial;
        BiteBackFireSettings fireSettings;
        BiteBackAmbientFire fire;
        readonly List<Material> fenceMaterials = new List<Material>();
        Material[] surfaceMaterials;

        sealed class ChunkView
        {
            public GameObject Root;
            public Mesh Surface;
            public CityChunk Data;
            public int PlotsBuilt, FencesBuilt, VehiclesBuilt, RoofFires;
            public bool Ready { get { return PlotsBuilt == Data.Plots.Count && FencesBuilt == Data.Fences.Count && VehiclesBuilt == Data.Vehicles.Count; } }
        }

        public void Generate(int seed, BiteBackSettings source)
        {
            settings = source;
            citySettings = Resources.Load<BiteBackCitySettings>("BiteBackCitySettings");
            fireSettings = Resources.Load<BiteBackFireSettings>("BiteBackFireSettings");
            fire = gameObject.AddComponent<BiteBackAmbientFire>();
            fire.Initialize(fireSettings);
            CreateMaterials();
            CreateTemplates();
            var bridges = Resources.Load<BiteBackBridgeSettings>("BiteBackBridgeSettings");
            Grid = new CityGrid(seed, buildingSizes, vehicleSizes, bridges == null ? CityCanalOptions.Default : bridges.Options);
            var water = surfaceMaterials[BiteBackCanalMesh.WaterMaterial];
            if (water.HasProperty("_FlowDirection"))
                water.SetVector("_FlowDirection", Grid.Layout.Canals.AlongX ? new Vector4(1, 0, 0, 0) : new Vector4(0, 1, 0, 0));
            Navigation = new BiteBackNavigation(Grid);
            SyncChunks();
            // The first spawn and camera must see complete terrain immediately.
            while (pending.Count > 0) StreamPlots(4);
        }

        void CreateMaterials()
        {
            Color[] colors = { new Color(.23f, .27f, .31f), new Color(.78f, .83f, .83f),
                new Color(.92f, .90f, .72f), new Color(.28f, .50f, .31f), new Color(.40f, .58f, .34f),
                new Color(.70f, .65f, .52f), new Color(.14f, .36f, .20f), new Color(.38f, .25f, .16f),
                new Color(.13f, .34f, .40f), new Color(.48f, .51f, .50f),
                new Color(.67f, .70f, .68f) };
            surfaceMaterials = new Material[colors.Length];
            Material source = settings.pavementMaterial != null ? settings.pavementMaterial : settings.groundMaterial;
            Material water = Resources.Load<Material>("BiteBackWater/Water");
            for (int i = 0; i < colors.Length; i++)
            {
                if (i == BiteBackCanalMesh.WaterMaterial && water != null && water.shader != null && water.shader.isSupported)
                {
                    surfaceMaterials[i] = new Material(water) { name = "City animated water", enableInstancing = true };
                    continue;
                }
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
            fenceTemplates = new GameObject[2];
            for (int i = 0; i < fenceTemplates.Length; i++)
            {
                var holder = new GameObject(i == 0 ? "Wooden fence template" : "Metal gate template");
                holder.transform.SetParent(templates.transform, false);
                var source = citySettings == null ? null : i == 0 ? citySettings.woodenFenceModel : citySettings.metalFenceModel;
                var material = citySettings == null ? null : i == 0 ? citySettings.woodenFenceMaterial : citySettings.metalFenceMaterial;
                if (material != null)
                {
                    material = new Material(material) { enableInstancing = true };
                    fenceMaterials.Add(material);
                }
                // Kenney suburban fences run along X; road construction fences run along Z.
                var model = BiteBackVisuals.Model(source, holder.transform, material, CityFence.Height,
                    i == 0 ? CityFence.BayLength : CityFence.Thickness,
                    i == 0 ? CityFence.Thickness : CityFence.BayLength, true);
                if (model != null && i == 1) model.transform.localRotation = Quaternion.Euler(0, 90, 0);
                if (model == null)
                {
                    for (int end = -1; end <= 1; end += 2)
                        BiteBackVisuals.Primitive("Fence post", PrimitiveType.Cube, holder.transform,
                            new Vector3(end * (CityFence.BayLength - .18f) / 2, CityFence.Height / 2, 0),
                            new Vector3(.18f, CityFence.Height, CityFence.Thickness), surfaceMaterials[7]);
                    for (int rail = 0; rail < 3; rail++)
                        BiteBackVisuals.Primitive("Fence rail", PrimitiveType.Cube, holder.transform,
                            new Vector3(0, .35f + rail * .45f, 0), new Vector3(CityFence.BayLength, .18f, .22f), surfaceMaterials[7]);
                }
                fenceTemplates[i] = holder;
            }
            CreateVehicleTemplates(templates.transform);
        }

        void CreateVehicleTemplates(Transform parent)
        {
            var config = Resources.Load<BiteBackTrafficSettings>("BiteBackTrafficSettings");
            if (config == null || !config.enabledInGame || config.material == null || config.vehicles == null) return;
            burntCarMaterial = new Material(config.material) { name = "Burnt car", enableInstancing = true };
            if (burntCarMaterial.HasProperty("_BaseColor")) burntCarMaterial.SetColor("_BaseColor", new Color(.30f, .27f, .24f));
            var models = new List<GameObject>();
            var sizes = new List<CityVehicleSize>();
            foreach (var visual in config.vehicles)
            {
                if (visual == null || visual.model == null) continue;
                var model = BiteBackVisuals.Model(visual.model, parent, config.material,
                    Mathf.Clamp(visual.height, 1, 2), 1.85f, 4.2f, false);
                if (model == null) continue;
                Bounds bounds;
                if (!BiteBackVisuals.GeometryBounds(model.transform, out bounds)) { Destroy(model); continue; }
                models.Add(model);
                sizes.Add(new CityVehicleSize(bounds.size.x, bounds.size.z, bounds.size.y));
            }
            vehicleTemplates = models.ToArray(); vehicleSizes = sizes.ToArray();
        }

        void SyncChunks()
        {
            var remove = new List<CityChunkKey>();
            foreach (var item in chunks)
                if (Grid.GetChunk(item.Key) == null) remove.Add(item.Key);
            foreach (var key in remove)
            {
                var view = chunks[key];
                fire.Unregister(key);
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
                if (view.PlotsBuilt < view.Data.Plots.Count)
                { AddPlot(view, view.Data.Plots[view.PlotsBuilt++]); budget--; }
                else if (view.FencesBuilt < view.Data.Fences.Count)
                { AddFence(view, view.Data.Fences[view.FencesBuilt++]); budget--; }
                else if (view.VehiclesBuilt < view.Data.Vehicles.Count)
                { AddVehicle(view, view.Data.Vehicles[view.VehiclesBuilt++]); budget--; }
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
            if (data.Canal == null)
                BiteBackVisuals.Primitive("Ground", PrimitiveType.Cube, root.transform,
                    new Vector3(middle, -.5f, middle), new Vector3(size, 1, size),
                    settings.pavementMaterial != null ? settings.pavementMaterial : settings.groundMaterial, true);
            else AddCanalColliders(root.transform, data.Canal);
            var mesh = new BiteBackCityMesh(surfaceMaterials.Length);
            for (int z = 0; z < BiteBackCityLayout.RoadTiles; z++)
                for (int x = 0; x < BiteBackCityLayout.RoadTiles; x++)
                {
                    int across = data.Canal == null || data.Canal.AlongX ? z : x;
                    if (data.Canal != null && across >= 4 && across <= 7) continue;
                    mesh.Road(x * 5 + 1.25f, z * 5 + 1.25f, Grid.Layout,
                        data.Key.X * BiteBackCityLayout.RoadTiles + x, data.Key.Z * BiteBackCityLayout.RoadTiles + z);
                }
            foreach (var plot in data.Plots)
            {
                float x = LocalX(data, plot.X) + (plot.Width - 1) * CityGrid.CellSize / 2;
                float z = LocalZ(data, plot.Z) + (plot.Depth - 1) * CityGrid.CellSize / 2;
                float width = plot.Width * CityGrid.CellSize - .3f, depth = plot.Depth * CityGrid.CellSize - .3f;
                if (plot.Kind != CityPlotKind.Courtyard)
                    mesh.Rect(x, z, width, depth, .014f, plot.Kind == CityPlotKind.Park ? 3 : 4);
                if (!data.Residential && data.Canal == null)
                {
                    mesh.Rect(x, z, width, 2.4f, .020f, 5);
                    if (plot.Kind != CityPlotKind.GardenHouse) mesh.Rect(x, z, 2.4f, depth, .020f, 5);
                }
                foreach (var entrance in plot.Entrances)
                {
                    float ex = entrance.X - data.Key.X * BiteBackCityLayout.ChunkSize - entrance.NormalX;
                    float ez = entrance.Z - data.Key.Z * BiteBackCityLayout.ChunkSize - entrance.NormalZ;
                    mesh.Rect(ex, ez, entrance.AlongX ? 2.4f : 4, entrance.AlongX ? 4 : 2.4f, .026f, 5);
                }
                foreach (var b in plot.Obstacles)
                {
                    var footprint = b.Footprint;
                    float bx = (footprint.MinX + footprint.MaxX) / 2 - data.Key.X * BiteBackCityLayout.ChunkSize;
                    float bz = (footprint.MinZ + footprint.MaxZ) / 2 - data.Key.Z * BiteBackCityLayout.ChunkSize;
                    if (b.Kind == CityObstacleKind.Hedge) mesh.Box(bx, bz, 2.5f, 2.5f, 0, .9f, 6);
                    if (b.Kind == CityObstacleKind.Tree && treeTemplate == null)
                    {
                        mesh.Box(bx, bz, .38f, .38f, 0, 2, 7);
                        mesh.Box(bx, bz, 2.3f, 2.3f, 1.6f, 2.2f, 6);
                    }
                }
            }
            if (data.Canal != null) BiteBackCanalMesh.Draw(mesh, data.Canal);
            Mesh surface = mesh.Create();
            var surfaceObject = new GameObject("Roads, gardens, canals and paths", typeof(MeshFilter), typeof(MeshRenderer));
            surfaceObject.transform.SetParent(root.transform, false);
            surfaceObject.GetComponent<MeshFilter>().sharedMesh = surface;
            var renderer = surfaceObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = surfaceMaterials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return new ChunkView { Root = root, Data = data, Surface = surface };
        }

        void AddCanalColliders(Transform parent, CityCanal canal)
        {
            // Ground is split at the water, with a deck at street height. All
            // solid walls use the same rectangles as navigation and rendering.
            for (int bank = 0; bank < 2; bank++)
            {
                var rect = canal.Bank(bank);
                BiteBackVisuals.Primitive("Canal bank", PrimitiveType.Cube, parent,
                    new Vector3(rect.X - canal.Key.X * BiteBackCityLayout.ChunkSize, -.8f,
                        rect.Z - canal.Key.Z * BiteBackCityLayout.ChunkSize), new Vector3(rect.Width, 1.6f, rect.Depth),
                    settings.pavementMaterial != null ? settings.pavementMaterial : settings.groundMaterial, true);
            }
            AddCanalCollider(parent, canal, canal.Deck, -.55f, .55f, "Bridge deck");
            foreach (var barrier in canal.Barriers)
                AddCanalCollider(parent, canal, barrier.Footprint, barrier.Bottom, barrier.Height, "Canal parapet");
        }

        static void AddCanalCollider(Transform parent, CityCanal canal, BiteBackNavRect rect, float bottom, float height, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(rect.X - canal.Key.X * BiteBackCityLayout.ChunkSize, 0,
                rect.Z - canal.Key.Z * BiteBackCityLayout.ChunkSize);
            var box = root.AddComponent<BoxCollider>();
            box.center = Vector3.up * (bottom + height / 2);
            box.size = new Vector3(rect.Width, height, rect.Depth);
        }

        void AddFence(ChunkView view, CityFence fence)
        {
            var root = new GameObject(fence.Gate ? "Closed street gate" : "Property fence");
            root.transform.SetParent(view.Root.transform, false);
            root.transform.localPosition = new Vector3(fence.X - view.Data.Key.X * BiteBackCityLayout.ChunkSize,
                0, fence.Z - view.Data.Key.Z * BiteBackCityLayout.ChunkSize);
            // One continuous collider per wall, so seams between panels cannot be walked through.
            var box = root.AddComponent<BoxCollider>();
            box.center = Vector3.up * CityFence.Height / 2;
            box.size = new Vector3(fence.AlongX ? fence.Length : CityFence.Thickness, CityFence.Height,
                fence.AlongX ? CityFence.Thickness : fence.Length);
            int count = fence.Gate ? 2 : Mathf.CeilToInt(fence.Length / CityFence.BayLength);
            float bay = fence.Length / count;
            for (int i = 0; i < count; i++)
            {
                var panel = Instantiate(fenceTemplates[fence.Metal ? 1 : 0], root.transform, false);
                float offset = -fence.Length / 2 + (i + .5f) * bay;
                panel.transform.localPosition = new Vector3(fence.AlongX ? offset : 0, 0, fence.AlongX ? 0 : offset);
                panel.transform.localRotation = Quaternion.Euler(0, fence.AlongX ? 0 : 90, 0);
                panel.transform.localScale = new Vector3(bay / CityFence.BayLength, 1, 1);
            }
            if (fence.Gate)
                BiteBackVisuals.Primitive("Gate latch", PrimitiveType.Cube, root.transform,
                    Vector3.up * .8f, new Vector3(fence.AlongX ? .35f : .45f, .25f, fence.AlongX ? .45f : .35f), surfaceMaterials[2]);
        }

        static float LocalX(CityChunk chunk, int x) { return (x - chunk.Key.X * BiteBackCityLayout.ChunkCells) * CityGrid.CellSize; }
        static float LocalZ(CityChunk chunk, int z) { return (z - chunk.Key.Z * BiteBackCityLayout.ChunkCells) * CityGrid.CellSize; }

        void AddVehicle(ChunkView view, CityVehicle car)
        {
            var root = new GameObject(car.Barricade ? "Car barricade" : "Parked car");
            root.transform.SetParent(view.Root.transform, false);
            root.transform.localPosition = new Vector3(car.X - view.Data.Key.X * BiteBackCityLayout.ChunkSize,
                0, car.Z - view.Data.Key.Z * BiteBackCityLayout.ChunkSize);
            root.transform.localRotation = Quaternion.Euler(0, car.Yaw, 0);
            var collider = root.AddComponent<BoxCollider>();
            collider.center = Vector3.up * car.Size.Height / 2;
            collider.size = new Vector3(car.Size.Width, car.Size.Height, car.Size.Depth);
            var model = Instantiate(vehicleTemplates[car.Variant], root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0, 0, 0);
            model.transform.localScale = Vector3.one;
            if (car.Burning)
            {
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = new Material[Mathf.Max(1, renderer.sharedMaterials.Length)];
                    for (int i = 0; i < materials.Length; i++) materials[i] = burntCarMaterial;
                    renderer.sharedMaterials = materials;
                }
                var hood = root.transform.position + Quaternion.Euler(0, car.Yaw, 0) * new Vector3(0, car.Size.Height * .66f, car.Size.Depth * .28f);
                fire.Register(view.Data.Key, hood, 1, Grid.Layout.Hash(BiteBackCityLayout.Cell(car.X), BiteBackCityLayout.Cell(car.Z), 443));
            }
        }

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
                obstacle.transform.localPosition = new Vector3((footprint.MinX + footprint.MaxX) / 2 - view.Data.Key.X * BiteBackCityLayout.ChunkSize,
                    0, (footprint.MinZ + footprint.MaxZ) / 2 - view.Data.Key.Z * BiteBackCityLayout.ChunkSize);
                var collider = obstacle.AddComponent<BoxCollider>();
                collider.center = Vector3.up * height / 2;
                collider.size = new Vector3(width, height, depth);
                GameObject template = building ? buildingTemplates[variant] : b.Kind == CityObstacleKind.Tree ? treeTemplate : null;
                if (template == null) continue;
                var model = Instantiate(template, obstacle.transform, false);
                model.transform.localRotation = Quaternion.Euler(0, b.QuarterTurns * 90, 0);
                // The template already has uniform model scale; rotation must not stretch it.
                model.transform.localScale = Vector3.one;
                if (building && fireSettings != null && fireSettings.enabledInGame &&
                    view.RoofFires < Mathf.Clamp(fireSettings.roofFiresPerDistrict, 0, 3) && Grid.Layout.Hash(b.X, b.Z, 449) % 5 == 0)
                {
                    Vector3 roof;
                    if (settings.buildings != null && variant < settings.buildings.Length && settings.buildings[variant] != null &&
                        fireSettings.TryRoof(settings.buildings[variant].model, out roof))
                    {
                        var position = obstacle.transform.position + Quaternion.Euler(0, b.QuarterTurns * 90, 0) * (roof * height);
                        fire.Register(view.Data.Key, position, 2.6f, Grid.Layout.Hash(b.X, b.Z, 457));
                        view.RoofFires++;
                    }
                }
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
            fire.Tick(player, Time.deltaTime);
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
            if (burntCarMaterial != null) Destroy(burntCarMaterial);
            foreach (var material in fenceMaterials) if (material != null) Destroy(material);
            foreach (var view in chunks.Values) if (view.Surface != null) Destroy(view.Surface);
            if (surfaceMaterials != null)
                foreach (var material in surfaceMaterials) if (material != null) Destroy(material);
        }
    }
}
