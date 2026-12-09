using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackControlsSetup
    {
        const string Folder = "Assets/_Game/Prototype/Resources";
        const string AudioFolder = Folder + "/BiteBackControls/Audio";
        const string SettingsPath = Folder + "/BiteBackControlsSettings.asset";
        static readonly string[] Fields = { "click", "back", "confirm", "error" };
        static readonly string[] Clips = { "UIClick", "UIBack", "UIConfirm", "UIError" };

        [MenuItem("Bite Back/9 Configure Auto Fire And Menu Audio")]
        public static void Configure()
        {
            if (!AssetDatabase.IsValidFolder(AudioFolder))
            {
                Debug.LogError("Bite Back: wgraj cały folder Assets z paczki Auto Fire, razem z plikami .meta.");
                return;
            }
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackControlsSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<BiteBackControlsSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            Undo.RecordObject(settings, "Configure auto fire and menu audio");
            var serialized = new SerializedObject(settings);
            int missing = 0;
            for (int i = 0; i < Clips.Length; i++)
            {
                string path = AudioFolder + "/" + Clips[i] + ".wav";
                ConfigureAudio(path);
                var property = serialized.FindProperty(Fields[i]);
                if (property.objectReferenceValue == null)
                    property.objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (property.objectReferenceValue == null) missing++;
            }
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
            if (missing > 0) Debug.LogError("Bite Back: brakuje " + missing + " dźwięków menu. Wgraj ponownie Assets z paczki.", settings);
            else Debug.Log("Bite Back: Auto Fire i dźwięki menu gotowe. Włącz Play, otwórz USTAWIENIA " +
                "i wybierz AUTOMATYCZNE. Wybór zapisuje się na urządzeniu.", settings);
        }

        static void ConfigureAudio(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) return;
            var sample = importer.defaultSampleSettings;
            if (importer.forceToMono && !importer.loadInBackground &&
                sample.loadType == AudioClipLoadType.DecompressOnLoad && sample.compressionFormat == AudioCompressionFormat.PCM &&
                sample.preloadAudioData && sample.sampleRateSetting == AudioSampleRateSetting.PreserveSampleRate &&
                !importer.ContainsSampleSettingsOverride("Android")) return;
            importer.forceToMono = true; importer.loadInBackground = false;
            sample.loadType = AudioClipLoadType.DecompressOnLoad;
            sample.compressionFormat = AudioCompressionFormat.PCM;
            sample.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            sample.preloadAudioData = true;
            importer.defaultSampleSettings = sample;
            if (importer.ContainsSampleSettingsOverride("Android")) importer.ClearSampleSettingOverride("Android");
            importer.SaveAndReimport();
        }

        [MenuItem("Bite Back/9 Configure Auto Fire And Menu Audio", true)]
        public static bool CanConfigure() { return !EditorApplication.isPlayingOrWillChangePlaymode; }
    }
}
