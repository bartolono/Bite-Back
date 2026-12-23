using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackTrafficSetup
    {
        const string SettingsPath = "Assets/_Game/Prototype/Resources/BiteBackTrafficSettings.asset";
        const string MaterialPath = "Assets/_Game/Prototype/Resources/BiteBackCars.mat";
        const string ModelPath = "Assets/Models/Cars/";
        const string MenuPath = "Bite Back/20 Configure Cars";

        [InitializeOnLoadMethod]
        static void Schedule() { EditorApplication.update += ApplyWhenReady; }
        static void ApplyWhenReady()
        {
            if (!CanConfigure() || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= ApplyWhenReady;
            Configure();
        }

        [MenuItem(MenuPath)]
        public static void Configure()
        {
            if (!CanConfigure()) return;
            var config = AssetDatabase.LoadAssetAtPath<BiteBackTrafficSettings>(SettingsPath);
            if (config != null && config.material != null && config.vehicles != null && config.vehicles.Length > 0) return;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelPath + "Textures/colormap.png");
            string[] names = { "sedan", "sedan-sports", "hatchback-sports", "suv", "van", "police" };
            float[] heights = { 1.5f, 1.45f, 1.45f, 1.6f, 1.65f, 1.5f };
            var vehicles = new List<CityVehicleVisual>();
            for (int i = 0; i < names.Length; i++)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath + names[i] + ".fbx");
                if (model != null) vehicles.Add(new CityVehicleVisual { model = model, height = heights[i] });
            }
            if (texture == null || vehicles.Count == 0)
            {
                Debug.LogWarning("Bite Back: dodaj FBX z Kenney Car Kit do Assets/Models/Cars oraz Textures/colormap.png, potem uruchom Bite Back > 20 Configure Cars.");
                return;
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) { Debug.LogWarning("Bite Back: shader URP/Lit nie jest jeszcze dostępny. Uruchom Configure Cars po imporcie URP."); return; }
                material = new Material(shader) { name = "BiteBackCars", enableInstancing = true };
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", Color.white);
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<BiteBackTrafficSettings>();
                AssetDatabase.CreateAsset(config, SettingsPath);
            }
            if (config.material == null) config.material = material;
            if (config.vehicles == null || config.vehicles.Length == 0) config.vehicles = vehicles.ToArray();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log("Bite Back: skonfigurowano samochody Kenney Car Kit. Rozpocznij nową rozgrywkę.");
        }

        [MenuItem(MenuPath, true)]
        public static bool CanConfigure()
        { return !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer; }
    }
}
