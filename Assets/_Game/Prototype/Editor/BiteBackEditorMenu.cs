using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    // Shortcuts select existing assets. They never run historical setup migrations.
    public static class BiteBackEditorMenu
    {
        const string Root = "Assets/_Game/Prototype";
        const string ResourcesFolder = Root + "/Resources";
        const string ScenePath = Root + "/Scenes/Prototype.unity";
        const string AdsPath = ResourcesFolder + "/BiteBackAdsSettings.asset";
        const string SettingsMenu = "Bite Back/Settings/";

        public static bool CanEditAssets
        {
            get
            {
                return !Application.isBatchMode && !EditorApplication.isPlayingOrWillChangePlaymode &&
                    !EditorApplication.isCompiling && !EditorApplication.isUpdating && !BuildPipeline.isBuildingPlayer;
            }
        }

        [MenuItem("Bite Back/Open Game Scene", false, 10)]
        public static void OpenGameScene()
        {
            if (!CanOpenGameScene() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Bite Back/Open Game Scene", true)]
        public static bool CanOpenGameScene()
        {
            return CanEditAssets && PrefabStageUtility.GetCurrentPrefabStage() == null &&
                AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
        }

        [MenuItem(SettingsMenu + "Gameplay", false, 10)]
        public static void OpenGameplay() { SelectAsset(Root + "/Data/PrototypeSettings.asset"); }

        [MenuItem(SettingsMenu + "Run Balance", false, 11)]
        public static void OpenRunBalance() { SelectResource("BiteBackRunBalanceSettings.asset"); }

        [MenuItem(SettingsMenu + "Zombie Types", false, 12)]
        public static void OpenZombieTypes() { SelectResource("BiteBackZombieTypesSettings.asset"); }

        [MenuItem(SettingsMenu + "Weapons and Economy", false, 13)]
        public static void OpenEconomy() { SelectResource("BiteBackWeaponUpgradeSettings.asset"); }

        [MenuItem(SettingsMenu + "Controls and UI Audio", false, 30)]
        public static void OpenControls() { SelectResource("BiteBackControlsSettings.asset"); }

        [MenuItem(SettingsMenu + "Combat Audio and Effects", false, 31)]
        public static void OpenCombat() { SelectResource("BiteBackCombatSettings.asset"); }

        [MenuItem(SettingsMenu + "Imported Animations", false, 32)]
        public static void OpenAnimations() { SelectResource("BiteBackImportedAnimationSettings.asset"); }

        [MenuItem(SettingsMenu + "City Layout", false, 50)]
        public static void OpenCity() { SelectResource("BiteBackCitySettings.asset"); }

        [MenuItem(SettingsMenu + "Building Scale", false, 51)]
        public static void OpenBuildingScale() { SelectResource("BiteBackBuildingScaleSettings.asset"); }

        [MenuItem(SettingsMenu + "Traffic", false, 52)]
        public static void OpenTraffic() { SelectResource("BiteBackTrafficSettings.asset"); }

        [MenuItem(SettingsMenu + "Fire", false, 53)]
        public static void OpenFire() { SelectResource("BiteBackFireSettings.asset"); }

        [MenuItem(SettingsMenu + "Bridges", false, 54)]
        public static void OpenBridges() { SelectResource("BiteBackBridgeSettings.asset"); }

        [MenuItem(SettingsMenu + "Water", false, 55)]
        public static void OpenWater() { SelectResource("BiteBackWater/Water.mat"); }

        [MenuItem(SettingsMenu + "Ads", false, 70)]
        public static void OpenAds()
        {
            if (!CanEditAssets) return;
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackAdsSettings>(AdsPath);
            if (settings == null)
            {
                if (!AssetDatabase.IsValidFolder(ResourcesFolder))
                {
                    Debug.LogWarning("Bite Back: brak " + ResourcesFolder + ". Sprawdź kompletność projektu.");
                    return;
                }
                // This local, ignored asset is the sole create-on-demand shortcut.
                settings = ScriptableObject.CreateInstance<BiteBackAdsSettings>();
                settings.testMode = true;
                AssetDatabase.CreateAsset(settings, AdsPath);
                AssetDatabase.SaveAssets();
            }
            SelectAsset(AdsPath);
        }

        [MenuItem(SettingsMenu + "Player Settings", false, 71)]
        public static void OpenPlayerSettings()
        {
            if (CanEditAssets) SettingsService.OpenProjectSettings("Project/Player");
        }

        [MenuItem(SettingsMenu + "Gameplay", true)]
        [MenuItem(SettingsMenu + "Run Balance", true)]
        [MenuItem(SettingsMenu + "Zombie Types", true)]
        [MenuItem(SettingsMenu + "Weapons and Economy", true)]
        [MenuItem(SettingsMenu + "Controls and UI Audio", true)]
        [MenuItem(SettingsMenu + "Combat Audio and Effects", true)]
        [MenuItem(SettingsMenu + "Imported Animations", true)]
        [MenuItem(SettingsMenu + "City Layout", true)]
        [MenuItem(SettingsMenu + "Building Scale", true)]
        [MenuItem(SettingsMenu + "Traffic", true)]
        [MenuItem(SettingsMenu + "Fire", true)]
        [MenuItem(SettingsMenu + "Bridges", true)]
        [MenuItem(SettingsMenu + "Water", true)]
        [MenuItem(SettingsMenu + "Ads", true)]
        [MenuItem(SettingsMenu + "Player Settings", true)]
        public static bool CanOpenSettings() { return CanEditAssets; }

        static void SelectResource(string filename) { SelectAsset(ResourcesFolder + "/" + filename); }

        static void SelectAsset(string path)
        {
            if (!CanEditAssets) return;
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
            if (asset == null)
            {
                Debug.LogWarning("Bite Back: brak " + path + ". Sprawdź kompletność projektu.");
                return;
            }
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }
    }
}
