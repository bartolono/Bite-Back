using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BiteBack.Prototype.Editor
{
    public sealed class BiteBackStartupSceneSetup : AssetPostprocessor
    {
        const string ScenePath = "Assets/_Game/Prototype/Scenes/Prototype.unity";
        const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        const string SessionKey = "BiteBack.StartupScene.Checked";
        const string MenuPath = "Bite Back/15 Open Game Scene";
        static double idleSince = -1;

        static string MarkerPath
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/BiteBackStartupScene.checked")); }
        }

        // Asset loading is safe after the import pass, not during InitializeOnLoad.
        static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
            string[] movedAssets, string[] movedFromAssetPaths, bool didDomainReload)
        {
            if (!didDomainReload || Application.isBatchMode || File.Exists(MarkerPath) ||
                SessionState.GetBool(SessionKey, false)) return;

            idleSince = -1;
            EditorApplication.update -= OpenOnFirstImport;
            EditorApplication.update += OpenOnFirstImport;
        }

        static void OpenOnFirstImport()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            { FinishAttempt(false); return; }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { idleSince = -1; return; }
            if (idleSince < 0) idleSince = EditorApplication.timeSinceStartup;
            if (EditorApplication.timeSinceStartup - idleSince < 1.0) return;

            // Respect a restored editing session, additive scenes and Prefab Mode.
            if (PrefabStageUtility.GetCurrentPrefabStage() != null || SceneManager.sceneCount > 1)
            { FinishAttempt(true); return; }
            if (SceneManager.sceneCount == 1)
            {
                var current = SceneManager.GetSceneAt(0);
                if (!current.IsValid() || !current.isLoaded) { idleSince = -1; return; }
                if (current.isDirty)
                {
                    FinishAttempt(true);
                    Debug.Log("Bite Back: zachowano niezapisane zmiany sceny. Aby otworzyć grę, wybierz " + MenuPath + ".");
                    return;
                }
                if (!string.IsNullOrEmpty(current.path) && current.path != SampleScenePath)
                { FinishAttempt(true); return; }
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                FinishAttempt(false);
                Debug.LogWarning("Bite Back: brak sceny " + ScenePath + ". Sprawdź kompletność projektu.");
                return;
            }
            OpenPrototype();
        }

        [MenuItem(MenuPath)]
        public static void OpenGameScene()
        {
            if (!CanOpenGameScene()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            OpenPrototype();
        }

        [MenuItem(MenuPath, true)]
        public static bool CanOpenGameScene()
        {
            return !Application.isBatchMode && !EditorApplication.isPlayingOrWillChangePlaymode &&
                !EditorApplication.isCompiling && !EditorApplication.isUpdating && !BuildPipeline.isBuildingPlayer &&
                PrefabStageUtility.GetCurrentPrefabStage() == null &&
                AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
        }

        static void OpenPrototype()
        {
            try
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                FinishAttempt(true);
                Debug.Log("Bite Back: otwarto Prototype. Kliknij Play, a następnie GRAJ.");
            }
            catch (Exception exception)
            {
                FinishAttempt(false);
                Debug.LogError("Bite Back: nie można otworzyć sceny gry. " + exception.Message);
            }
        }

        static void FinishAttempt(bool rememberProject)
        {
            EditorApplication.update -= OpenOnFirstImport;
            SessionState.SetBool(SessionKey, true);
            if (!rememberProject) return;
            try
            {
                // Library is local cache, deliberately omitted from a portable project ZIP.
                Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
                File.WriteAllText(MarkerPath, ScenePath);
            }
            catch (IOException exception)
            { Debug.LogWarning("Bite Back: nie zapisano lokalnego znacznika uruchomienia. " + exception.Message); }
            catch (UnauthorizedAccessException exception)
            { Debug.LogWarning("Bite Back: nie zapisano lokalnego znacznika uruchomienia. " + exception.Message); }
        }
    }
}
