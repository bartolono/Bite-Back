using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackWeaponUpgradeSetup
    {
        const string Folder = "Assets/_Game/Prototype/Resources";
        const string Path = Folder + "/BiteBackWeaponUpgradeSettings.asset";

        [MenuItem("Bite Back/12 Configure Weapon Upgrades")]
        public static void Configure()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Prototype", "Resources");
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackWeaponUpgradeSettings>(Path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<BiteBackWeaponUpgradeSettings>();
                AssetDatabase.CreateAsset(settings, Path);
                AssetDatabase.SaveAssets();
            }
            Undo.RecordObject(settings, "Update prototype upgrade prices");
            if (settings.UpgradeEconomy())
            {
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
            Debug.Log("Bite Back: ulepszenia broni gotowe. 5 poziomów każdej broni, kupowanych za dolary z gry. " +
                "Cenniki prototypowe zostały zaktualizowane; własne cenniki zachowano. " +
                "Sprawdź koszty w Inspectorze. Kupione poziomy i zapis gracza pozostają zachowane.", settings);
        }

        [MenuItem("Bite Back/12 Configure Weapon Upgrades", true)]
        public static bool CanConfigure() { return !EditorApplication.isPlayingOrWillChangePlaymode; }
    }
}
