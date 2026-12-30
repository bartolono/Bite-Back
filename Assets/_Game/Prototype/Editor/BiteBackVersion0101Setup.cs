using System;
using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackVersion0101Setup
    {
        public const string TargetVersion = "0.10.1";
        const string MenuPath = "Bite Back/41 Set Game Version 0.10.1";

        [InitializeOnLoadMethod]
        static void ScheduleUpgrade() { EditorApplication.update += ApplyWhenReady; }
        static void ApplyWhenReady()
        {
            if (!CanSetVersion() || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= ApplyWhenReady;
            SetVersion();
        }

        [MenuItem(MenuPath)]
        public static void SetVersion()
        {
            if (!CanSetVersion()) return;
            Version current;
            if (!Version.TryParse(PlayerSettings.bundleVersion, out current))
            {
                Debug.LogWarning("Bite Back: zachowano niestandardową wersję " + PlayerSettings.bundleVersion +
                    ". Ustaw Version i Bundle Version Code ręcznie w Player Settings.");
                return;
            }
            if (current.CompareTo(new Version(TargetVersion)) >= 0) return;
            if (PlayerSettings.Android.bundleVersionCode >= 2100000000)
            { Debug.LogError("Bite Back: nie można zwiększyć Bundle Version Code. Sprawdź Player Settings."); return; }
            int nextCode = Math.Max(1, PlayerSettings.Android.bundleVersionCode + 1);
            PlayerSettings.Android.bundleVersionCode = nextCode;
            PlayerSettings.bundleVersion = TargetVersion;
            AssetDatabase.SaveAssets();
            Debug.Log("Bite Back: wersja 0.10.1, Android Bundle Version Code " + nextCode +
                ". Przed wysłaniem AAB sprawdź, czy kod jest wyższy od ostatnio przesłanego do Google Play.");
        }

        [MenuItem(MenuPath, true)]
        public static bool CanSetVersion()
        { return !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer; }
    }
}
