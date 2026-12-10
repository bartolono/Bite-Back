using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackRunBalanceSetup
    {
        const string Folder = "Assets/_Game/Prototype/Resources";
        const string Path = Folder + "/BiteBackRunBalanceSettings.asset";

        [MenuItem("Bite Back/10 Configure Run Balance")]
        public static void Configure()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Prototype", "Resources");
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackRunBalanceSettings>(Path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<BiteBackRunBalanceSettings>();
                AssetDatabase.CreateAsset(settings, Path);
                AssetDatabase.SaveAssets();
            }
            if (settings.NeedsHordeTimingUpgrade)
            {
                Undo.RecordObject(settings, "Upgrade growing horde timing");
                settings.UpgradeHordeTiming();
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
            Debug.Log("Bite Back: rosnące hordy gotowe. Pierwsza trwa " + settings.hordeDuration +
                " s, każda następna jest dłuższa o " + settings.hordeDurationIncrease +
                " s. Bazowa pogoń: " + settings.timeBetweenHordes +
                " s, skracana po każdej hordzie o " + settings.timeBetweenHordesDecrease +
                " s do minimum " + Mathf.Min(settings.timeBetweenHordes, settings.minimumTimeBetweenHordes) +
                " s. Pierwsza horda po " + settings.firstHordeAt + " s.", settings);
        }

        [MenuItem("Bite Back/10 Configure Run Balance", true)]
        public static bool CanConfigure() { return !EditorApplication.isPlayingOrWillChangePlaymode; }
    }
}
