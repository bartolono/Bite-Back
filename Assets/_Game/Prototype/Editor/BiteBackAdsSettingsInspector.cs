using UnityEditor;

namespace BiteBack.Prototype.Editor
{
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
