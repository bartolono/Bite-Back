using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackBridgeSetup
    {
        const string Folder = "Assets/_Game/Prototype/Resources";
        const string Path = Folder + "/BiteBackBridgeSettings.asset";
        const string MenuPath = "Bite Back/27 Configure Bridges";

        [InitializeOnLoadMethod]
        static void Schedule() { EditorApplication.update += ApplyWhenReady; }
        static void ApplyWhenReady()
        {
            if (!CanConfigure() || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= ApplyWhenReady;
            Apply(false);
        }
        [MenuItem(MenuPath)]
        public static void Configure() { if (CanConfigure()) Apply(true); }
        static void Apply(bool select)
        {
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackBridgeSettings>(Path);
            if (settings == null)
            {
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Prototype", "Resources");
                settings = ScriptableObject.CreateInstance<BiteBackBridgeSettings>();
                AssetDatabase.CreateAsset(settings, Path);
                AssetDatabase.SaveAssets();
            }
            if (select)
            {
                Selection.activeObject = settings;
                EditorGUIUtility.PingObject(settings);
                Debug.Log("Bite Back: mosty i kanały " + (settings.enabledInGame ? "WŁĄCZONE" : "WYŁĄCZONE") +
                    ". Pierwszy most jest w początkowej dzielnicy. Zmiany ustawień obowiązują od następnej rundy.", settings);
            }
        }
        [MenuItem(MenuPath, true)]
        public static bool CanConfigure()
        { return !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer; }
    }
}
