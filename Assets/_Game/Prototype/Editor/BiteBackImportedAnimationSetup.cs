using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    // Only copies made by this command are edited. The original controller,
    // character avatar and licensed FBX imports remain intact.
    public static class BiteBackImportedAnimationSetup
    {
        const string MenuPath = "Bite Back/33 Configure Imported Animations";
        const string Root = "Assets/_Game/Prototype/Resources/BiteBackImportedAnimations";
        const string SettingsPath = "Assets/_Game/Prototype/Resources/BiteBackImportedAnimationSettings.asset";
        const string PrototypePath = "Assets/_Game/Prototype/Data/PrototypeSettings.asset";
        const string HumanRoot = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/";
        const string ZombieRoot = "Assets/Kevin Iglesias/Zombie Animations/Animations/";

        [MenuItem(MenuPath)]
        public static void Configure()
        {
            if (!CanConfigure()) return;
            var prototype = AssetDatabase.LoadAssetAtPath<BiteBackSettings>(PrototypePath);
            var source = prototype != null ? prototype.characterAnimator as AnimatorController : null;
            if (source == null || AssetDatabase.GetAssetPath(source).StartsWith(Root, StringComparison.Ordinal))
            {
                Debug.LogWarning("Bite Back: brak źródłowego Character.controller. Najpierw uruchom 6 Repair Character Rig And Animations.");
                return;
            }
            var pistol = FindClip("bdb80e4d639605e42a7d10532126585d", HumanRoot + "Gun/HumanM@Gun_Reload01.fbx");
            var shotgun = FindClip("13df193d70211f14592969dc962d1e70", HumanRoot + "Rifle/HumanM@Rifle_Reload01.fbx");
            var rifle = FindClip("50f71b756bdde96479a87b69de66a397", HumanRoot + "AssaultRifle/HumanM@AssaultRifle_Reload01.fbx");
            var attack = FindClip("df45eaf8e6125d74d88e4d605fdf7a40", ZombieRoot + "Zombie@Attack01.fbx");
            // The FBX also contains a [RM] variant. Select the in-place clip by exact name.
            var walk = FindClip("1621ac1817ce8ec4e8f03177b169b81a", ZombieRoot + "Zombie@Walk01.fbx", "Zombie@Walk01");
            bool reloadReady = pistol != null && shotgun != null && rifle != null;
            if (!reloadReady) Debug.LogWarning("Bite Back: przeładowanie wymaga Human Soldier Animations FREE: folderów Models i Animations. Zaimportuj oryginalną paczkę z avatarami Humanoid, a potem powtórz polecenie 33.");
            if (attack == null) Debug.LogWarning("Bite Back: atak wymaga Zombie Monster Animations FREE: folderów Model i Animations. Zaimportuj oryginalną paczkę z avatarem Humanoid, a potem powtórz polecenie 33.");
            if (walk == null) Debug.LogWarning("Bite Back: brak klipu Humanoid Zombie@Walk01. Zaimportuj foldery Model i Animations z paczki zombie, a potem powtórz polecenie 33. Zachowano dotychczasowy ruch.");
            if (!reloadReady && attack == null && walk == null) return;

            EnsureFolder(Root);
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackImportedAnimationSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<BiteBackImportedAnimationSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            if (settings.walkingSetupVersion < 1)
            {
                // One-time 0.8.0 -> 0.8.1 migration requested for the visual comparison.
                // Keep the player's reload preference and later edits intact.
                settings.zombieAttack = false;
                settings.walkingSetupVersion = 1;
            }
            var mask = BuildMask();
            var playerController = reloadReady ? BuildController(source, mask, "Player.controller",
                new[] { BiteBackImportedAnimation.PistolState, BiteBackImportedAnimation.ShotgunState, BiteBackImportedAnimation.RifleState },
                new[] { CopyClip(pistol, "PistolReload"), CopyClip(shotgun, "ShotgunReload"), CopyClip(rifle, "RifleReload") }) : null;
            var zombieController = attack != null || walk != null ? BuildController(source, mask, "Zombie.controller",
                attack != null ? new[] { BiteBackImportedAnimation.AttackState } : Array.Empty<string>(),
                attack != null ? new[] { CopyClip(attack, "ZombieAttack") } : Array.Empty<AnimationClip>()) : null;
            bool walkReady = zombieController != null && walk != null && ConfigureWalk(zombieController, CopyClip(walk, "ZombieWalk", true));
            // Rebuilding preserves the user's comparison toggles and contact marker.
            settings.sourceController = source;
            settings.playerController = playerController;
            settings.zombieController = zombieController;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
            Debug.Log("Bite Back: animacje 0.8.1 gotowe. Player Reload: " + (playerController != null ? "dostępne" : "brak paczki") +
                "; chód zombie: " + (walkReady ? "dostępny" : "dotychczasowy") +
                "; atak zombie: " + (settings.zombieAttack ? "klip z paczki" : "poprzedni kodowy") +
                ". Uruchom ponownie Play Mode. Zombie Walk Reference Speed reguluje tempo kroków, nie prędkość przeciwnika.", settings);
        }

        static AnimationClip FindClip(string guid, string fallback, string exactName = null)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) path = fallback;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                var clip = asset as AnimationClip;
                if (clip != null && !clip.name.StartsWith("__preview__", StringComparison.Ordinal) &&
                    (exactName == null || clip.name == exactName) &&
                    clip.humanMotion && !clip.legacy && clip.length > 0) return clip;
            }
            return null;
        }

        static AnimationClip CopyClip(AnimationClip source, string name, bool loop = false)
        {
            string path = Root + "/" + name + ".anim";
            var result = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (result == null)
            {
                result = UnityEngine.Object.Instantiate(source);
                AssetDatabase.CreateAsset(result, path);
            }
            else EditorUtility.CopySerialized(source, result);
            result.name = name;
            result.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
            var clipSettings = AnimationUtility.GetAnimationClipSettings(result);
            clipSettings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(result, clipSettings);
            AnimationUtility.SetAnimationEvents(result, Array.Empty<AnimationEvent>());
            EditorUtility.SetDirty(result);
            return result;
        }

        static bool ConfigureWalk(AnimatorController controller, AnimationClip walk)
        {
            // Only replace the moving state. Idle stays unchanged, so the existing
            // procedural attack still starts from the same standing pose.
            foreach (var child in controller.layers[0].stateMachine.states)
            {
                var state = child.state;
                if (state.name != "Run") continue;
                controller.AddParameter(BiteBackImportedAnimation.WalkRateParameter, AnimatorControllerParameterType.Float);
                state.motion = walk;
                state.speed = 1;
                state.speedParameter = BiteBackImportedAnimation.WalkRateParameter;
                state.speedParameterActive = true;
                EditorUtility.SetDirty(state);
                EditorUtility.SetDirty(controller);
                return true;
            }
            Debug.LogWarning("Bite Back: kontroler nie ma stanu Run. Zachowano dotychczasowy ruch zombie.");
            return false;
        }

        static AvatarMask BuildMask()
        {
            string path = Root + "/UpperBody.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if (mask == null) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, path); }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                bool enabled = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head ||
                    part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm ||
                    part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers;
                mask.SetHumanoidBodyPartActive(part, enabled);
            }
            mask.transformCount = 0;
            EditorUtility.SetDirty(mask);
            return mask;
        }

        static AnimatorController BuildController(AnimatorController source, AvatarMask mask,
            string filename, string[] names, AnimationClip[] clips)
        {
            string path = Root + "/" + filename;
            // This path is owned/generated; never remove a layer from the user's source asset.
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), path))
                throw new InvalidOperationException("Bite Back: nie można skopiować kontrolera do " + path);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            controller.AddParameter(BiteBackImportedAnimation.TimeParameter, AnimatorControllerParameterType.Float);
            controller.AddLayer(BiteBackImportedAnimation.LayerName);
            var layers = controller.layers;
            var layer = layers[layers.Length - 1];
            layer.avatarMask = mask;
            layer.defaultWeight = 0;
            layer.blendingMode = AnimatorLayerBlendingMode.Override;
            layer.iKPass = false;
            for (int i = 0; i < names.Length; i++)
            {
                var state = layer.stateMachine.AddState(names[i]);
                state.motion = clips[i];
                state.timeParameter = BiteBackImportedAnimation.TimeParameter;
                state.timeParameterActive = true;
                state.writeDefaultValues = false;
                state.iKOnFeet = false;
                if (i == 0) layer.stateMachine.defaultState = state;
            }
            if (names.Length == 0)
            {
                var off = layer.stateMachine.AddState("Off");
                off.writeDefaultValues = false;
                layer.stateMachine.defaultState = off;
            }
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        [MenuItem(MenuPath, true)]
        public static bool CanConfigure()
        { return !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer &&
            !EditorApplication.isCompiling && !EditorApplication.isUpdating; }
    }
}
