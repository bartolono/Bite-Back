using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackZombieTypesSetup
    {
        const string Folder = "Assets/_Game/Prototype/Resources";
        const string Path = Folder + "/BiteBackZombieTypesSettings.asset";

        [MenuItem("Bite Back/11 Configure Zombie Types")]
        public static void Configure()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Prototype", "Resources");
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackZombieTypesSettings>(Path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<BiteBackZombieTypesSettings>();
                AssetDatabase.CreateAsset(settings, Path);
                AssetDatabase.SaveAssets();
            }
            if (settings.NeedsLimitGrowthUpgrade || settings.NeedsStatGrowthUpgrade)
            {
                Undo.RecordObject(settings, "Upgrade zombie population and stat growth");
                settings.UpgradeLimitGrowth();
                settings.UpgradeStatGrowth();
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
            Debug.Log("Bite Back: typy zombie gotowe. Biegacz od hordy " + settings.runnerFromHorde +
                ", twardziel od hordy " + settings.bruteFromHorde +
                ". Limity startowe: " + settings.maxRunners + " / " + settings.maxBrutes +
                ", przyrost na hordę: +" + settings.runnerLimitIncreasePerHorde + " / +" + settings.bruteLimitIncreasePerHorde +
                ", maksima: " + settings.runnerLimitCeiling + " / " + settings.bruteLimitCeiling +
                ". HP: +" + (settings.healthIncreasePerHorde * 100).ToString("0.#") + "% na hordę po pierwszej, do ×" +
                settings.healthMultiplierCeiling + ". Prędkość zwykłego zombie: +" + settings.normalSpeedIncreasePerHorde +
                " na hordę po pierwszej, maks. " + settings.normalSpeedCeiling + ". Prędkość biegacza: +" + settings.runnerSpeedIncreasePerHorde +
                " na hordę po odblokowaniu, maks. " + settings.runnerSpeedCeiling + " jednostki/s" +
                ". Prędkość olbrzyma: +" + settings.bruteSpeedIncreasePerHorde +
                " na hordę po odblokowaniu, maks. " + settings.bruteSpeedCeiling + " jednostki/s" +
                ". Wszystkie typy: najwyżej 90% pełnej prędkości bohatera" +
                ". Zmieniaj wartości poza Play; nowa runda pobierze nowy balans.", settings);
        }

        [MenuItem("Bite Back/11 Configure Zombie Types", true)]
        public static bool CanConfigure() { return !EditorApplication.isPlayingOrWillChangePlaymode; }
    }
}
