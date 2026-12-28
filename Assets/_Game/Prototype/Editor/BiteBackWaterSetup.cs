using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackWaterSetup
    {
        const string Path = "Assets/_Game/Prototype/Resources/BiteBackWater/Water.mat";
        const string MenuPath = "Bite Back/31 Configure Water";

        [MenuItem(MenuPath)]
        public static void Configure()
        {
            if (!CanConfigure()) return;
            var material = AssetDatabase.LoadAssetAtPath<Material>(Path);
            if (material == null)
            {
                Debug.LogWarning("Bite Back: brak materiału wody. Zaimportuj cały folder Resources/BiteBackWater z paczki 0.7.9.");
                return;
            }
            Selection.activeObject = material;
            EditorGUIUtility.PingObject(material);
            Debug.Log("Bite Back: Flow Speed ustawia prędkość wody (0 = bez animacji), Ripple Strength siłę fal, a Ripple Density ich gęstość. Zmiany obowiązują od następnej rundy.", material);
        }

        [MenuItem(MenuPath, true)]
        public static bool CanConfigure()
        { return !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer; }
    }
}
