using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackVersion050Setup
    {
        // Keep this file and class name so importing the patch replaces the old migration.
        const string TargetVersion = "0.5.1";
        const string MenuPath = "Bite Back/14 Set Game Version 0.5.1";

        [InitializeOnLoadMethod]
        static void ScheduleUpgrade()
        {
            EditorApplication.delayCall += UpgradeOriginalVersion;
        }

        static void UpgradeOriginalVersion()
        {
            // Migrate known previous releases only; preserve later/custom versions.
            if (CanSetVersion() && IsPreviousVersion(PlayerSettings.bundleVersion))
                SetVersion();
        }

        static bool IsPreviousVersion(string version)
        {
            return version == "0.1.0" || version == "0.5.0";
        }

        [MenuItem(MenuPath)]
        public static void SetVersion()
        {
            if (!CanSetVersion() || PlayerSettings.bundleVersion == TargetVersion) return;
            if (!IsPreviousVersion(PlayerSettings.bundleVersion))
            {
                Debug.LogWarning("Bite Back: zachowano istniejącą wersję " + PlayerSettings.bundleVersion +
                    ". Migracja do 0.5.1 dotyczy wersji 0.1.0 i 0.5.0.");
                return;
            }
            if (PlayerSettings.Android.bundleVersionCode == int.MaxValue)
            {
                Debug.LogError("Bite Back: nie można zwiększyć Android Bundle Version Code. Sprawdź Player Settings.");
                return;
            }

            // Increase once per migration, not once per import or APK build.
            PlayerSettings.Android.bundleVersionCode = Mathf.Max(2, PlayerSettings.Android.bundleVersionCode + 1);
            PlayerSettings.bundleVersion = TargetVersion;
            AssetDatabase.SaveAssets();
            Debug.Log("Bite Back: ustawiono wersję 0.5.1 (Android version code: " +
                PlayerSettings.Android.bundleVersionCode + "). Uruchom menu ponownie lub zbuduj nowe APK.");
        }

        [MenuItem(MenuPath, true)]
        public static bool CanSetVersion()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer;
        }
    }
}
