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
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
            Debug.Log("Bite Back: ulepszenia broni gotowe. 5 poziomów każdej broni, kupowanych za dolary z gry. " +
                "Sprawdź koszty w Inspectorze. Poziomy zapisują się wraz z profilem gracza.", settings);
        }

        [MenuItem("Bite Back/12 Configure Weapon Upgrades", true)]
        public static bool CanConfigure() { return !EditorApplication.isPlayingOrWillChangePlaymode; }
    }
}
