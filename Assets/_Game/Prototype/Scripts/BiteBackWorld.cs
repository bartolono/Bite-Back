using System.Collections.Generic;
using UnityEngine;

namespace BiteBack.Prototype
{
    public sealed class BiteBackWorld : MonoBehaviour
    {
        public CityGrid Grid { get; private set; }
        public BiteBackNavigation Navigation { get; private set; }
        public void Generate(int seed, BiteBackSettings settings)
        {
            Grid = new CityGrid(seed);
            var obstacles = new List<BiteBackNavRect>();
            var rng = new System.Random(seed ^ 12345);
            var buildingScale = Resources.Load<BiteBackBuildingScaleSettings>("BiteBackBuildingScaleSettings");
            float size = CityGrid.Size * CityGrid.CellSize;
            BiteBackVisuals.Primitive("Pavement", PrimitiveType.Cube, transform,
                new Vector3(0, -.5f, 0), new Vector3(size, 1, size),
                settings.pavementMaterial != null ? settings.pavementMaterial : settings.groundMaterial, true);
            GenerateRoads(settings);
            foreach (var lot in Grid.Lots)
            {
                // Keep the existing model sequence for fixed seeds after removing random heights.
                rng.NextDouble();
                BuildingVisual visual = settings.buildings.Length == 0 ? null : settings.buildings[rng.Next(settings.buildings.Length)];
                float height = buildingScale == null ? BiteBackBuildingScaleSettings.DefaultBuildingHeight
                    : buildingScale.HeightFor(visual == null ? null : visual.model);
                Vector3 p = Position(lot.X, lot.Z) + new Vector3((lot.Width - 1) * CityGrid.CellSize / 2, 0,
                    (lot.Depth - 1) * CityGrid.CellSize / 2);
                var root = new GameObject("Building " + lot.X + " " + lot.Z);
                root.transform.SetParent(transform, false);
                root.transform.localPosition = p;
                float width = lot.Width * CityGrid.CellSize - .12f;
                float depth = lot.Depth * CityGrid.CellSize - .12f;
                // Use one factor for X/Y/Z; height drives scale until a plot limit is reached.
                var model = visual == null ? null : BiteBackVisuals.Model(visual.model, root.transform,
                    visual.material, height, width - .38f, depth - .38f, false);
                if (model == null)
                    BiteBackVisuals.Primitive("Building placeholder", PrimitiveType.Cube, root.transform,
                        Vector3.up * height / 2, new Vector3(8, height, 8), settings.wallMaterial);
                Bounds bounds;
                if (!BiteBackVisuals.GeometryBounds(root.transform, out bounds))
                    bounds = new Bounds(Vector3.up * height / 2, new Vector3(8, height, 8));
                var box = root.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
                obstacles.Add(new BiteBackNavRect(p.x + bounds.center.x, p.z + bounds.center.z, bounds.size.x, bounds.size.z));

            }
            Grid.SetBuildingObstacles(obstacles);
            Navigation = new BiteBackNavigation(Grid);
            UpdateTarget(Vector3.zero);
            float edge = (CityGrid.Size / 2) * CityGrid.CellSize;
            BiteBackVisuals.Primitive("Boundary north", PrimitiveType.Cube, transform,
                new Vector3(0, 1, edge), new Vector3(size, 2, CityGrid.CellSize), settings.wallMaterial, true);
            BiteBackVisuals.Primitive("Boundary south", PrimitiveType.Cube, transform,
                new Vector3(0, 1, -edge), new Vector3(size, 2, CityGrid.CellSize), settings.wallMaterial, true);
            BiteBackVisuals.Primitive("Boundary east", PrimitiveType.Cube, transform,
                new Vector3(edge, 1, 0), new Vector3(CityGrid.CellSize, 2, size), settings.wallMaterial, true);
            BiteBackVisuals.Primitive("Boundary west", PrimitiveType.Cube, transform,
                new Vector3(-edge, 1, 0), new Vector3(CityGrid.CellSize, 2, size), settings.wallMaterial, true);
        }
        void GenerateRoads(BiteBackSettings settings)
        {
            if (settings.roadStraight == null || settings.roadCrossroad == null)
            {
                Debug.LogWarning("Bite Back: brak modeli drog. Poza Play wybierz Bite Back > 4 Fix Models And Add Roads.");
                return;
            }
            var roads = new GameObject("Roads").transform;
            roads.SetParent(transform, false);
            float tileSize = CityGrid.CellSize * CityGrid.RoadTileCells;
            for (int z = 0; z < CityGrid.RoadTileCount; z++)
                for (int x = 0; x < CityGrid.RoadTileCount; x++)
                {
                    bool horizontal = CityGrid.IsRoadAxis(z), vertical = CityGrid.IsRoadAxis(x);
                    if (!horizontal && !vertical) continue;
                    bool crossroad = horizontal && vertical;
                    bool end = !crossroad && (horizontal ? x == 0 || x == CityGrid.RoadTileCount - 1 : z == 0 || z == CityGrid.RoadTileCount - 1);
                    var prefab = crossroad ? settings.roadCrossroad : end && settings.roadEnd != null ? settings.roadEnd : settings.roadStraight;
                    var tile = new GameObject(crossroad ? "Crossroad" : end ? "Road End" : "Road");
                    tile.transform.SetParent(roads, false);
                    tile.transform.localPosition = new Vector3((CityGrid.RoadCell(x) - CityGrid.Size / 2) * CityGrid.CellSize,
                        .012f, (CityGrid.RoadCell(z) - CityGrid.Size / 2) * CityGrid.CellSize);
                    var model = BiteBackVisuals.Model(prefab, tile.transform, settings.roadMaterial, .10f, tileSize, tileSize, true);
                    if (model == null) continue;
                    // Kenney road-straight runs along local X; road-end opens toward local -X.
                    float yaw = crossroad || horizontal ? 0 : 90;
                    if (end && settings.roadEnd != null)
                        yaw = horizontal ? (x == 0 ? 180 : 0) : (z == 0 ? 90 : 270);
                    model.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                }
        }

        public static Vector3 Position(int x, int z)
        { return new Vector3((x - CityGrid.Size / 2) * CityGrid.CellSize, 0, (z - CityGrid.Size / 2) * CityGrid.CellSize); }
        public static Vector2Int Cell(Vector3 p)
        { return new Vector2Int(Mathf.FloorToInt(p.x / CityGrid.CellSize + CityGrid.Size / 2 + .5f),
            Mathf.FloorToInt(p.z / CityGrid.CellSize + CityGrid.Size / 2 + .5f)); }
        public void UpdateTarget(Vector3 player)
        { Navigation.UpdateTarget(new BiteBackNavPoint(player.x, player.z)); }
        public Vector3 NextWaypoint(Vector3 from, Vector3 player, int routeBias = 0, bool recenter = false)
        {
            BiteBackNavPoint point;
            return Navigation.TryWaypoint(new BiteBackNavPoint(from.x, from.z), new BiteBackNavPoint(player.x, player.z),
                routeBias, recenter, out point) ? new Vector3(point.X, 0, point.Z) : new Vector3(from.x, 0, from.z);
        }
        public bool RandomFree(Vector3 origin, float minDistance, float maxDistance, Camera hiddenFrom, out Vector3 point)
        {
            for (int attempt = 0; attempt < 100; attempt++)
            {
                int x = UnityEngine.Random.Range(1, CityGrid.Size - 1), z = UnityEngine.Random.Range(1, CityGrid.Size - 1);
                if (!Grid.IsOpen(x, z) || Grid.Distance[CityGrid.Index(x, z)] < 0) continue;
                point = Position(x, z);
                float distance = Vector3.Distance(origin, point);
                if (distance < minDistance || distance > maxDistance) continue;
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
    }
}
