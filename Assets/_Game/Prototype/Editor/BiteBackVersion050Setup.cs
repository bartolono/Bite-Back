using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackVersion050Setup
    {
        const string TargetVersion = "0.5.0";
        const string MenuPath = "Bite Back/14 Set Game Version 0.5.0";

        [InitializeOnLoadMethod]
        static void ScheduleUpgrade()
        {
            EditorApplication.delayCall += UpgradeOriginalVersion;
        }

        static void UpgradeOriginalVersion()
        {
            // Migrate only the original version; later releases keep their own number.
            if (CanSetVersion() && PlayerSettings.bundleVersion == "0.1.0")
                SetVersion();
        }

        [MenuItem(MenuPath)]
        public static void SetVersion()
        {
            if (!CanSetVersion() || PlayerSettings.bundleVersion == TargetVersion) return;

            PlayerSettings.bundleVersion = TargetVersion;
            AssetDatabase.SaveAssets();
            Debug.Log("Bite Back: ustawiono wersję 0.5.0. Uruchom menu ponownie lub zbuduj nowe APK.");
        }

        [MenuItem(MenuPath, true)]
        public static bool CanSetVersion()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer;
        }
    }
}
