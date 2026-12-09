using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackCombatSetup
    {
        const string ResourcesFolder = "Assets/_Game/Prototype/Resources";
        const string ContentFolder = ResourcesFolder + "/BiteBackCombat";
        const string SettingsPath = ResourcesFolder + "/BiteBackCombatSettings.asset";
        static readonly string[] ClipFields = { "pistolShot", "shotgunShot", "rifleShot", "reloadStart",
            "reloadReady", "zombieHit", "surfaceHit", "zombieDeath", "playerHurt", "grenadeThrow", "explosion", "pickup" };
        static readonly string[] ClipFiles = { "PistolShot", "ShotgunShot", "RifleShot", "ReloadStart",
            "ReloadReady", "ZombieHit", "SurfaceHit", "ZombieDeath", "PlayerHurt", "GrenadeThrow", "Explosion", "Pickup" };

        [MenuItem("Bite Back/8 Configure Combat Feedback")]
        public static void Configure()
        {
            if (!AssetDatabase.IsValidFolder(ContentFolder))
            {
                Debug.LogError("Bite Back: wgraj cały folder Assets z paczki Combat Feedback, razem z plikami .meta.");
                return;
            }
            foreach (string file in ClipFiles) ConfigureAudio(ContentFolder + "/Audio/" + file + ".wav");
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackCombatSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<BiteBackCombatSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            Undo.RecordObject(settings, "Configure combat feedback");
            var serialized = new SerializedObject(settings);
            int missing = 0;
            for (int i = 0; i < ClipFields.Length; i++)
                if (!Fill(serialized, ClipFields[i], ContentFolder + "/Audio/" + ClipFiles[i] + ".wav", typeof(AudioClip))) missing++;
            if (!Fill(serialized, "particleMaterial", ContentFolder + "/Materials/Particles.mat", typeof(Material))) missing++;
            if (!Fill(serialized, "ringMaterial", ContentFolder + "/Materials/Shockwave.mat", typeof(Material))) missing++;
            if (!Fill(serialized, "hitFlashMaterial", ContentFolder + "/Materials/HitFlash.mat", typeof(Material))) missing++;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
            if (missing > 0)
                Debug.LogError("Bite Back: brakuje " + missing + " plików dźwięków lub materiałów. Wgraj ponownie całą paczkę.", settings);
            else
                Debug.Log("Bite Back: Combat Feedback gotowe — 12 dźwięków, błyski trafień i efekty wybuchu. " +
                    "Uruchom dotychczasową scenę Prototype. Głośność reguluje suwak w menu gry.", settings);
        }

        static bool Fill(SerializedObject target, string field, string path, System.Type type)
        {
            var property = target.FindProperty(field);
            if (property.objectReferenceValue == null)
                property.objectReferenceValue = AssetDatabase.LoadAssetAtPath(path, type);
            return property.objectReferenceValue != null;
        }

        static void ConfigureAudio(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) return;
            var sample = importer.defaultSampleSettings;
            var android = importer.GetOverrideSampleSettings("Android");
            bool change = !importer.forceToMono || importer.loadInBackground || !Ready(sample) ||
                (importer.ContainsSampleSettingsOverride("Android") && !Ready(android));
            if (!change) return;
            importer.forceToMono = true;
            importer.loadInBackground = false;
            sample.loadType = AudioClipLoadType.DecompressOnLoad;
            sample.compressionFormat = AudioCompressionFormat.PCM;
            sample.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            sample.preloadAudioData = true;
            importer.defaultSampleSettings = sample;
            // This is only applied to the twelve small bundled clips, not to other project audio.
            if (importer.ContainsSampleSettingsOverride("Android")) importer.ClearSampleSettingOverride("Android");
            importer.SaveAndReimport();
        }
        static bool Ready(AudioImporterSampleSettings sample)
        {
            return sample.loadType == AudioClipLoadType.DecompressOnLoad &&
                sample.compressionFormat == AudioCompressionFormat.PCM && sample.preloadAudioData &&
                sample.sampleRateSetting == AudioSampleRateSetting.PreserveSampleRate;
        }

        [MenuItem("Bite Back/8 Configure Combat Feedback", true)]
        public static bool CanConfigure() { return !EditorApplication.isPlayingOrWillChangePlaymode; }
    }
}
