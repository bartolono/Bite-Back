using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackMenuAdsSetup
    {
        const string Folder = "Assets/_Game/Prototype/Resources";
        const string Path = Folder + "/BiteBackAdsSettings.asset";

        [MenuItem("Bite Back/7 Configure Menu And Ads")]
        public static void Configure()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/_Game/Prototype", "Resources");
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackAdsSettings>(Path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<BiteBackAdsSettings>();
                AssetDatabase.CreateAsset(settings, Path);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
            Debug.Log("Bite Back: wpisz Android Game ID i Rewarded Ad Unit ID z panelu Unity Ads. " +
                "Pozostaw Test Mode włączone. Nowe menu działa w dotychczasowej scenie Prototype; nie uruchamiaj ponownie generatora sceny.");
        }

        [MenuItem("Bite Back/7 Configure Menu And Ads", true)]
        public static bool CanConfigure() { return !EditorApplication.isPlayingOrWillChangePlaymode; }
    }

    [CustomEditor(typeof(BiteBackAdsSettings))]
    public sealed class BiteBackAdsSettingsInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Konfiguracja dla obecnego pakietu Advertisement Legacy (com.unity.ads). " +
                "Game ID i Ad Unit ID to różne pola. Nie wpisuj tu LevelPlay App Key ani identyfikatora banera.", MessageType.Info);
            DrawDefaultInspector();
            var settings = (BiteBackAdsSettings)target;
            if (string.IsNullOrWhiteSpace(settings.androidGameId) || string.IsNullOrWhiteSpace(settings.rewardedAdUnitId))
                EditorGUILayout.HelpBox("Uzupełnij Android Game ID oraz Rewarded Ad Unit ID. Bez nich menu i gra działają, " +
                    "a przycisk reklamy pozostaje nieaktywny.", MessageType.Warning);
            if (settings.enableInterstitials && string.IsNullOrWhiteSpace(settings.interstitialAdUnitId))
                EditorGUILayout.HelpBox("Interstitial jest włączony, ale brakuje jego Ad Unit ID.", MessageType.Warning);
            if (!settings.testMode)
                EditorGUILayout.HelpBox("W zwykłym buildzie reklamy będą produkcyjne. Zakończ testy i konfigurację prywatności " +
                    "w panelu Unity Ads przed dystrybucją. Edytor i Development Build nadal żądają reklam testowych.", MessageType.Info);
        }
    }
}
