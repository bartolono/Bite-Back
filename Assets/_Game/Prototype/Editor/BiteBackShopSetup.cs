using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackShopSetup
    {
        [MenuItem("Bite Back/16 Set Game Version 0.6.0 (Shop)")]
        public static void SetVersion()
        {
            if (PlayerSettings.bundleVersion == "0.6.0") return;
            if (PlayerSettings.bundleVersion != "0.5.1")
            { Debug.LogWarning("Bite Back: zachowano niestandardową wersję. Ustaw ją ręcznie w Player Settings."); return; }
            if (PlayerSettings.Android.bundleVersionCode == int.MaxValue) return;
            PlayerSettings.bundleVersion = "0.6.0";
            PlayerSettings.Android.bundleVersionCode++;
            AssetDatabase.SaveAssets();
            Debug.Log("Bite Back 0.6.0. Przed wysłaniem AAB sprawdź, czy Bundle Version Code jest większy niż w Google Play. Identyfikator aplikacji i podpisywanie pozostają bez zmian.");
        }
        [MenuItem("Bite Back/16 Set Game Version 0.6.0 (Shop)", true)]
        public static bool CanSetVersion()
        { return !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer; }
    }
}
