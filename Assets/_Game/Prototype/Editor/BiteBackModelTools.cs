using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackModelTools
    {
        const string Data = "Assets/_Game/Prototype/Data";

        [MenuItem("Bite Back/Diagnostics/Check Model Sizes", false, 20)]
        public static void CheckModelSizes()
        {
            if (!CanCheckModelSizes()) return;
            foreach (var player in Object.FindObjectsByType<BiteBackPlayer>()) CheckActorSize(player.transform);
            foreach (var zombie in Object.FindObjectsByType<BiteBackZombie>()) CheckActorSize(zombie.transform);
        }

        static void CheckActorSize(Transform actor)
        {
            Transform body = actor.Find("Zombie Appearance");
            if (body == null)
                foreach (Transform child in actor)
                    if (child.Find("Normalized Size") != null) { body = child; break; }
            if (body == null) body = actor.Find("Character placeholder");
            Bounds bounds;
            if (body == null || !BiteBackVisuals.GeometryBounds(body, out bounds))
            { Debug.LogError("Bite Back: nie mozna zmierzyc " + actor.name, actor); return; }
            var zombie = actor.GetComponent<BiteBackZombie>();
            float expected = zombie == null ? 1.65f : zombie.ExpectedVisualHeight;
            float height = bounds.size.y * Mathf.Abs(body.lossyScale.y);
            string message = "Bite Back: " + actor.name + " - wysokosc samej postaci " + height.ToString("F2") +
                " m (oczekiwane ok. " + expected.ToString("F2") + " m; bron pominieta).";
            if (height < expected * .67f || height > expected * 1.4f) Debug.LogError(message, actor);
            else Debug.Log(message, actor);
        }

        static bool PrepareCharacterImports()
        {
            string[] paths =
            {
                "Assets/Models/Survivors/Model/characterMedium.fbx",
                "Assets/Models/Survivors/Animations/idle.fbx",
                "Assets/Models/Survivors/Animations/run.fbx"
            };
            try
            {
                for (int i = 0; i < paths.Length; i++)
                {
                    var importer = AssetImporter.GetAtPath(paths[i]) as ModelImporter;
                    if (importer == null)
                    { Debug.LogError("Bite Back: brak importera " + paths[i]); return false; }
                    EditorUtility.DisplayProgressBar("Bite Back", "Import Humanoid: " + Path.GetFileName(paths[i]), i / 3f);
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.optimizeGameObjects = false;
                    importer.importAnimation = true;
                    if (i > 0)
                    {
                        var clips = importer.clipAnimations;
                        if (clips.Length == 0) clips = importer.defaultClipAnimations;
                        foreach (var clip in clips)
                        {
                            clip.loopTime = clip.name.IndexOf("Targeting", System.StringComparison.OrdinalIgnoreCase) < 0;
                            clip.lockRootRotation = true;
                            clip.keepOriginalOrientation = true;
                            clip.lockRootHeightY = true;
                            clip.lockRootPositionXZ = true;
                        }
                        importer.clipAnimations = clips;
                    }
                    importer.SaveAndReimport();
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            return true;
        }

        static Avatar LoadCharacterAvatar()
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath("Assets/Models/Survivors/Model/characterMedium.fbx"))
            {
                var avatar = asset as Avatar;
                if (avatar != null && avatar.isValid && avatar.isHuman) return avatar;
            }
            Debug.LogError("Bite Back: nie utworzono poprawnego Avatara Humanoid dla characterMedium.fbx. Sprawdz zakladke Rig > Configure.");
            return null;
        }

        [MenuItem("Bite Back/Assets/Repair Character Rig", false, 20)]
        public static void RepairCharacterRigAndAnimations()
        {
            if (!BiteBackEditorMenu.CanEditAssets) return;
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackSettings>(Data + "/PrototypeSettings.asset");
            if (settings == null)
            { EditorUtility.DisplayDialog("Bite Back", "Brak Assets/_Game/Prototype/Data/PrototypeSettings.asset. Sprawdź kompletność projektu.", "OK"); return; }
            if (!PrepareCharacterImports()) return;
            Directory.CreateDirectory(Data + "/Animations");
            AssetDatabase.Refresh();
            settings.characterModel = LoadModel("Assets/Models/Survivors/Model/characterMedium.fbx");
            settings.characterAvatar = LoadCharacterAvatar();
            settings.characterAnimator = RebuildLocomotionController();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Selection.activeObject = settings;
            bool ready = settings.characterAvatar != null && settings.characterAnimator != null;
            EditorUtility.DisplayDialog("Bite Back", ready
                ? "Utworzono Avatar Humanoid i odswiezono wlasciwe klipy Idle/Run.\nKliknij Play > GRAJ.\n\nPomiar samej postaci: Bite Back > Diagnostics > Check Model Sizes."
                : "Nie udalo sie przygotowac postaci. Sprawdz pierwszy blad w Console.", "OK");
        }
        static GameObject LoadModel(string path)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) Debug.LogWarning("Bite Back: nie znaleziono modelu " + path + ". Uzyty zostanie prosty zamiennik.");
            return model;
        }
        static AnimationClip CopyLoop(string source, string name)
        {
            string path = Data + "/Animations/" + name + ".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            AnimationClip selected = null;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(source))
            {
                var original = asset as AnimationClip;
                if (original == null || original.name.StartsWith("__preview__") ||
                    original.name.IndexOf("Targeting", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (selected == null) selected = original;
                if (original.name.Equals(name, System.StringComparison.OrdinalIgnoreCase) ||
                    original.name.EndsWith("|" + name, System.StringComparison.OrdinalIgnoreCase))
                { selected = original; break; }
            }
            if (selected == null || !selected.humanMotion)
            { Debug.LogError("Bite Back: brak wlasciwego klipu Humanoid " + name + " w " + source); return null; }
            var clip = Object.Instantiate(selected);
            clip.name = name; clip.hideFlags = HideFlags.None;
            var config = AnimationUtility.GetAnimationClipSettings(clip);
            config.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, config);
            if (existing == null) { AssetDatabase.CreateAsset(clip, path); existing = clip; }
            else { EditorUtility.CopySerialized(clip, existing); Object.DestroyImmediate(clip); EditorUtility.SetDirty(existing); }
            Debug.Log("Bite Back: " + name + " <- " + selected.name + ", czas " + selected.length.ToString("F2") + " s.");
            return existing;
        }
        static RuntimeAnimatorController RebuildLocomotionController()
        {
            string path = Data + "/Animations/Character.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            var idleClip = CopyLoop("Assets/Models/Survivors/Animations/idle.fbx", "Idle");
            var runClip = CopyLoop("Assets/Models/Survivors/Animations/run.fbx", "Run");
            if (idleClip == null || runClip == null) return null;
            var controller = existing != null ? existing : AnimatorController.CreateAnimatorControllerAtPath(path);
            bool hasSpeed = false;
            foreach (var parameter in controller.parameters) if (parameter.name == "Speed") hasSpeed = true;
            if (!hasSpeed) controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var machine = controller.layers[0].stateMachine;
            AnimatorState idle = null, run = null;
            foreach (var state in machine.states)
            { if (state.state.name == "Idle") idle = state.state; if (state.state.name == "Run") run = state.state; }
            if (idle == null) idle = machine.AddState("Idle");
            if (run == null) run = machine.AddState("Run");
            idle.motion = idleClip; run.motion = runClip;
            machine.defaultState = idle;
            bool hasStart = false, hasStop = false;
            foreach (var transition in idle.transitions) if (transition.destinationState == run) hasStart = true;
            foreach (var transition in run.transitions) if (transition.destinationState == idle) hasStop = true;
            if (!hasStart)
            {
                var start = idle.AddTransition(run); start.hasExitTime = false; start.duration = .12f;
                start.AddCondition(AnimatorConditionMode.Greater, .1f, "Speed");
            }
            if (!hasStop)
            {
                var stop = run.AddTransition(idle); stop.hasExitTime = false; stop.duration = .12f;
                stop.AddCondition(AnimatorConditionMode.Less, .1f, "Speed");
            }
            EnableHandIK(controller);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static void EnableHandIK(AnimatorController controller)
        {
            var layers = controller.layers;
            if (layers.Length == 0 || layers[0].iKPass) return;
            layers[0].iKPass = true;
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
        }

        [MenuItem("Bite Back/Diagnostics/Check Model Sizes", true)]
        public static bool CanCheckModelSizes()
        { return EditorApplication.isPlaying && !BuildPipeline.isBuildingPlayer; }

        [MenuItem("Bite Back/Assets/Repair Character Rig", true)]
        public static bool CanRepairCharacterRig()
        { return BiteBackEditorMenu.CanEditAssets; }
    }
}
