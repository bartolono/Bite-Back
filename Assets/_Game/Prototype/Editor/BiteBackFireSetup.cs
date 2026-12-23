using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackFireSetup
    {
        const string Path = "Assets/_Game/Prototype/Resources/BiteBackFireSettings.asset";
        const string Menu = "Bite Back/22 Configure City Fire";
        [InitializeOnLoadMethod]
        static void Schedule() { EditorApplication.update += ApplyWhenReady; }
        static void ApplyWhenReady()
        {
            if (!CanConfigure() || EditorApplication.isUpdating || EditorApplication.isCompiling) return;
            EditorApplication.update -= ApplyWhenReady; Configure();
        }
        [MenuItem(Menu)]
        public static void Configure()
        {
            if (!CanConfigure()) return;
            var config = AssetDatabase.LoadAssetAtPath<BiteBackFireSettings>(Path);
            bool created = config == null;
            if (created) config = ScriptableObject.CreateInstance<BiteBackFireSettings>();
            bool changed = created;
            if (config.particleMaterial == null)
            {
                config.particleMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Prototype/Resources/BiteBackCombat/Materials/Particles.mat");
                changed |= config.particleMaterial != null;
            }
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackSettings>("Assets/_Game/Prototype/Data/PrototypeSettings.asset");
            var roofs = new List<BiteBackRoofAnchor>(config.roofs ?? new BiteBackRoofAnchor[0]);
            if (settings != null && settings.buildings != null) foreach (var building in settings.buildings)
            {
                if (building == null || building.model == null || roofs.Exists(r => r != null && r.model == building.model)) continue;
                Vector3 point;
                if (TryBake(building.model, out point))
                { roofs.Add(new BiteBackRoofAnchor { model = building.model, normalizedPosition = point }); changed = true; }
            }
            if (!changed) return;
            config.roofs = roofs.ToArray();
            if (created) AssetDatabase.CreateAsset(config, Path);
            EditorUtility.SetDirty(config); AssetDatabase.SaveAssets();
            Debug.Log("Bite Back: skonfigurowano ogień i dym; zmierzono dachy: " + roofs.Count + ". Rozpocznij nową rozgrywkę.");
        }
        static bool TryBake(GameObject model, out Vector3 normalized)
        {
            normalized = Vector3.zero;
            var triangles = new List<BiteBackRoofSurface.Triangle>();
            // Editor-only, outside Play Mode: mesh arrays can be read without
            // enabling Read/Write on the imported assets or changing their GUIDs.
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh; if (mesh == null) continue;
                var matrix = Matrix4x4.Scale(model.transform.localScale) * model.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var vertices = mesh.vertices; var indices = mesh.triangles;
                for (int i = 0; i + 2 < indices.Length; i += 3)
                {
                    var a = matrix.MultiplyPoint3x4(vertices[indices[i]]);
                    var b = matrix.MultiplyPoint3x4(vertices[indices[i + 1]]);
                    var c = matrix.MultiplyPoint3x4(vertices[indices[i + 2]]);
                    triangles.Add(new BiteBackRoofSurface.Triangle(ToPoint(a), ToPoint(b), ToPoint(c)));
                }
            }
            BiteBackRoofSurface.Point point;
            if (!BiteBackRoofSurface.FindAnchor(triangles, out point)) return false;
            normalized = new Vector3(point.X, point.Y, point.Z); return true;
        }
        static BiteBackRoofSurface.Point ToPoint(Vector3 p) { return new BiteBackRoofSurface.Point(p.x, p.y, p.z); }
        [MenuItem(Menu, true)]
        public static bool CanConfigure() { return !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer; }
    }
}
