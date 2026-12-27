using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackRunBalanceSetup
    {
        const string Folder = "Assets/_Game/Prototype/Resources";
        const string Path = Folder + "/BiteBackRunBalanceSettings.asset";

        [InitializeOnLoadMethod]
        static void ScheduleUpgrade() { EditorApplication.update += ApplyWhenReady; }
        static void ApplyWhenReady()
        {
            if (!CanConfigure() || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= ApplyWhenReady;
            Apply(false);
        }

        [MenuItem("Bite Back/10 Configure Run Balance")]
        public static void Configure()
        {
            if (CanConfigure()) Apply(true);
        }

        static void Apply(bool select)
        {
            bool changed = false;
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Prototype", "Resources");
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackRunBalanceSettings>(Path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<BiteBackRunBalanceSettings>();
                AssetDatabase.CreateAsset(settings, Path);
                changed = true;
            }
            if (settings.NeedsHordeTimingUpgrade || settings.NeedsDifficultyUpgrade)
            {
                Undo.RecordObject(settings, "Upgrade horde balance");
                settings.UpgradeHordeTiming();
                settings.UpgradeDifficulty();
                EditorUtility.SetDirty(settings);
                changed = true;
            }
            if (changed) AssetDatabase.SaveAssets();
            if (select) { Selection.activeObject = settings; EditorGUIUtility.PingObject(settings); }
            if (changed || select) Debug.Log("Bite Back: balans 0.7.6 gotowy. Pierwsza horda trwa " + settings.hordeDuration +
                " s, każda następna jest dłuższa o " + settings.hordeDurationIncrease +
                " s. Bazowa pogoń: " + settings.timeBetweenHordes +
                " s, skracana po każdej hordzie o " + settings.timeBetweenHordesDecrease +
                " s do minimum " + Mathf.Min(settings.timeBetweenHordes, settings.minimumTimeBetweenHordes) +
                " s. Pierwsza horda po " + settings.firstHordeAt + " s. " +
                "Po ostatnim etapie HP nowych zombie rośnie o " + (settings.lateHealthGrowthPerMinute * 100).ToString("0.#") +
                "% bazowej wartości na minutę. Limit puli zombie pozostaje bez zmian.", settings);
        }

        [MenuItem("Bite Back/10 Configure Run Balance", true)]
        public static bool CanConfigure() { return !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer; }
    }
}
