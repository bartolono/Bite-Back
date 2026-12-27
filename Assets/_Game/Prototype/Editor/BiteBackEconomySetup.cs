using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackEconomySetup
    {
        const string Folder = "Assets/_Game/Prototype/Resources";
        const string UpgradePath = Folder + "/BiteBackWeaponUpgradeSettings.asset";
        const string PrototypePath = "Assets/_Game/Prototype/Data/PrototypeSettings.asset";
        const string MenuPath = "Bite Back/24 Configure Economy";

        [InitializeOnLoadMethod]
        static void ScheduleUpgrade() { EditorApplication.update += ApplyWhenReady; }
        static void ApplyWhenReady()
        {
            if (!CanConfigure() || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= ApplyWhenReady;
            Apply(false);
        }

        [MenuItem(MenuPath)]
        public static void Configure()
        {
            if (CanConfigure()) Apply(true);
        }

        static void Apply(bool select)
        {
            bool changed = false;
            var upgrades = AssetDatabase.LoadAssetAtPath<BiteBackWeaponUpgradeSettings>(UpgradePath);
            if (upgrades == null)
            {
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Prototype", "Resources");
                upgrades = ScriptableObject.CreateInstance<BiteBackWeaponUpgradeSettings>();
                AssetDatabase.CreateAsset(upgrades, UpgradePath);
                changed = true;
            }
            Undo.RecordObject(upgrades, "Update weapon upgrade economy");
            if (upgrades.UpgradeEconomy())
            {
                EditorUtility.SetDirty(upgrades);
                changed = true;
            }
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackSettings>(PrototypePath);
            if (settings != null && settings.weapons != null)
            {
                Undo.RecordObject(settings, "Update weapon unlock prices");
                for (int i = 0; i < settings.weapons.Length; i++)
                {
                    var weapon = settings.weapons[i];
                    if (weapon == null) continue;
                    int price = BiteBackUpgradeEconomy.EffectiveUnlockPrice(i, weapon.price);
                    if (price == weapon.price) continue;
                    weapon.price = price;
                    EditorUtility.SetDirty(settings);
                    changed = true;
                }
            }
            if (changed) AssetDatabase.SaveAssets();
            if (select)
            {
                Selection.activeObject = upgrades;
                EditorGUIUtility.PingObject(upgrades);
            }
            if (changed || select)
                Debug.Log("Bite Back: ekonomia 0.7.5 gotowa. Ulepszanie trwa po poziomie 5. " +
                    "Zaktualizowano rozpoznane cenniki prototypowe; własne cenniki zachowano. " +
                    "Zapisane bronie, poziomy i dolary pozostają zachowane.", upgrades);
        }

        [MenuItem(MenuPath, true)]
        public static bool CanConfigure()
        { return !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer; }
    }
}
