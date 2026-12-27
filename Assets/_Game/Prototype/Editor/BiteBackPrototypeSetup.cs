using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackPrototypeSetup
    {
        const string Root = "Assets/_Game/Prototype";
        const string Data = Root + "/Data";
        const string ScenePath = Root + "/Scenes/Prototype.unity";

        [MenuItem("Bite Back/1 Create Prototype Scene")]
        public static void CreateScene()
        {
            if (EditorApplication.isPlaying)
            { EditorUtility.DisplayDialog("Bite Back", "Najpierw wylacz Play Mode.", "OK"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                Debug.Log("Bite Back: otwarto istniejaca scene " + ScenePath);
                return;
            }
            Directory.CreateDirectory(Data + "/Materials");
            Directory.CreateDirectory(Data + "/Animations");
            Directory.CreateDirectory(Root + "/Scenes");
            AssetDatabase.Refresh();
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackSettings>(Data + "/PrototypeSettings.asset");
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<BiteBackSettings>();
                ConfigureAssets(settings);
                AssetDatabase.CreateAsset(settings, Data + "/PrototypeSettings.asset");
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = settings.cameraSize;
            camera.transform.rotation = Quaternion.Euler(35.264f, 45, 0);
            camera.transform.position = Vector3.up * .8f - camera.transform.forward * 32;
            var lightObject = new GameObject("Directional Light", typeof(Light));
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.25f;
            light.shadows = LightShadows.None;
            light.transform.rotation = Quaternion.Euler(50, -35, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.65f, .68f, .73f);
            var root = new GameObject("BiteBackPrototype");
            var game = root.AddComponent<BiteBackGame>();
            game.settings = settings; game.sceneCamera = camera;
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
            EditorUtility.DisplayDialog("Bite Back", "Scena gotowa. Kliknij Play, a potem GRAJ.\nMiasto, postacie i UI powstaja po uruchomieniu.\n\nScena: " + ScenePath, "OK");
        }

        static void ConfigureAssets(BiteBackSettings settings)
        {
            PrepareCharacterImports();
            settings.characterModel = LoadModel("Assets/Models/Survivors/Model/characterMedium.fbx");
            settings.characterAvatar = LoadCharacterAvatar();
            settings.playerMaterial = Material("Player", Color.white, "Assets/Models/Survivors/Skins/survivorMaleB.png");
            settings.zombieMaterial = Material("Zombie", Color.white, "Assets/Models/Survivors/Skins/zombieA.png");
            settings.weaponMaterial = Material("Weapons", Color.white, "Assets/Models/Weapons/Textures/colormap.png");
            settings.groundMaterial = Material("Asphalt", new Color(.2f, .24f, .28f));
            settings.wallMaterial = Material("Concrete", new Color(.48f, .53f, .58f));
            settings.tracerMaterial = Material("Tracer", new Color(1, .82f, .22f), null, true);
            settings.healMaterial = Material("Heal", new Color(.1f, 1, .35f), null, true);
            settings.boostMaterial = Material("DamageBoost", new Color(1, .15f, .15f), null, true);
            settings.grenadeMaterial = Material("Grenade", new Color(1, .75f, .05f), null, true);
            var suburban = Material("Suburban", Color.white, "Assets/Models/CitySuburban/Textures/colormap.png");
            var commercial = Material("Commercial", Color.white, "Assets/Models/CityCommercial/Textures/colormap.png");
            var industrial = Material("Industrial", Color.white, "Assets/Models/CityIndustrial/Textures/colormap.png");
            settings.buildings = new[]
            {
                Building("Assets/Models/CitySuburban/building-type-a.fbx", suburban),
                Building("Assets/Models/CitySuburban/building-type-b.fbx", suburban),
                Building("Assets/Models/CitySuburban/building-type-d.fbx", suburban),
                Building("Assets/Models/CitySuburban/building-type-h.fbx", suburban),
                Building("Assets/Models/CityCommercial/building-a.fbx", commercial),
                Building("Assets/Models/CityCommercial/building-d.fbx", commercial),
                Building("Assets/Models/CityIndustrial/building-a.fbx", industrial),
                Building("Assets/Models/CityIndustrial/building-d.fbx", industrial)
            };
            settings.weapons = new[]
            {
                new WeaponSpec { title = "Blaster", model = LoadModel("Assets/Models/Weapons/blaster-a.fbx"), damage = 28,
                    shotsPerSecond = 4, pellets = 1, spread = 1.5f, magazine = 12, reloadSeconds = 1.2f, price = 0 },
                new WeaponSpec { title = "Strzelba", model = LoadModel("Assets/Models/Weapons/blaster-c.fbx"), damage = 16,
                    shotsPerSecond = 1.3f, pellets = 7, spread = 12, magazine = 6, reloadSeconds = 1.8f, price = BiteBackUpgradeEconomy.DefaultUnlockPrice(1) },
                new WeaponSpec { title = "Automat", model = LoadModel("Assets/Models/Weapons/blaster-n.fbx"), damage = 19,
                    shotsPerSecond = 9, pellets = 1, spread = 3.5f, magazine = 30, reloadSeconds = 1.6f, price = BiteBackUpgradeEconomy.DefaultUnlockPrice(2) }
            };
            settings.characterAnimator = CreateAnimator();
            ConfigureRoads(settings);
        }

        static void ConfigureRoads(BiteBackSettings settings)
        {
            settings.roadStraight = LoadModel("Assets/Models/CityRoads/road-straight.fbx");
            settings.roadCrossroad = LoadModel("Assets/Models/CityRoads/road-crossroad.fbx");
            settings.roadEnd = LoadModel("Assets/Models/CityRoads/road-end.fbx");
            settings.roadMaterial = Material("Roads", Color.white, "Assets/Models/CityRoads/Textures/colormap.png");
            settings.pavementMaterial = Material("Pavement", new Color(.58f, .61f, .60f));
            EditorUtility.SetDirty(settings);
        }

        [MenuItem("Bite Back/4 Fix Models And Add Roads")]
        public static void FixModelsAndAddRoads()
        {
            if (EditorApplication.isPlaying)
            { EditorUtility.DisplayDialog("Bite Back", "Najpierw wylacz Play Mode.", "OK"); return; }
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackSettings>(Data + "/PrototypeSettings.asset");
            if (settings == null)
            { EditorUtility.DisplayDialog("Bite Back", "Najpierw wykonaj 1 Create Prototype Scene.", "OK"); return; }
            Directory.CreateDirectory(Data + "/Materials");
            AssetDatabase.Refresh();
            ConfigureRoads(settings);
            AssetDatabase.SaveAssets();
            Selection.activeObject = settings;
            if (settings.roadStraight == null || settings.roadCrossroad == null || settings.roadMaterial.mainTexture == null)
                EditorUtility.DisplayDialog("Bite Back", "Brakuje modelu lub tekstury drog. Sprawdz ostrzezenia w Console i folder Assets/Models/CityRoads.", "OK");
            else
                EditorUtility.DisplayDialog("Bite Back", "Podpieto drogi i material chodnikow. Nowe skalowanie postaci dziala po ponownym uruchomieniu.\nKliknij Play > GRAJ. Istniejaca scena i balans pozostaja zachowane.", "OK");
        }

        [MenuItem("Bite Back/5 Check Model Sizes")]
        public static void CheckModelSizes()
        {
            if (!EditorApplication.isPlaying)
            { EditorUtility.DisplayDialog("Bite Back", "Uruchom Play > GRAJ, potem sprawdz rozmiary.", "OK"); return; }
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

        [MenuItem("Bite Back/6 Repair Character Rig And Animations")]
        public static void RepairCharacterRigAndAnimations()
        {
            if (EditorApplication.isPlaying)
            { EditorUtility.DisplayDialog("Bite Back", "Najpierw wylacz Play Mode.", "OK"); return; }
            var settings = AssetDatabase.LoadAssetAtPath<BiteBackSettings>(Data + "/PrototypeSettings.asset");
            if (settings == null)
            { EditorUtility.DisplayDialog("Bite Back", "Najpierw wykonaj 1 Create Prototype Scene.", "OK"); return; }
            if (!PrepareCharacterImports()) return;
            Directory.CreateDirectory(Data + "/Animations");
            AssetDatabase.Refresh();
            settings.characterModel = LoadModel("Assets/Models/Survivors/Model/characterMedium.fbx");
            settings.characterAvatar = LoadCharacterAvatar();
            settings.characterAnimator = CreateAnimator(true);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Selection.activeObject = settings;
            bool ready = settings.characterAvatar != null && settings.characterAnimator != null;
            EditorUtility.DisplayDialog("Bite Back", ready
                ? "Utworzono Avatar Humanoid i odswiezono wlasciwe klipy Idle/Run.\nKliknij Play > GRAJ.\n\nPomiar samej postaci: Bite Back > 5 Check Model Sizes."
                : "Nie udalo sie przygotowac postaci. Sprawdz pierwszy blad w Console.", "OK");
        }
        static GameObject LoadModel(string path)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) Debug.LogWarning("Bite Back: nie znaleziono modelu " + path + ". Uzyty zostanie prosty zamiennik.");
            return model;
        }
        static BuildingVisual Building(string path, Material material)
        { return new BuildingVisual { model = LoadModel(path), material = material }; }
        static Material Material(string name, Color color, string texturePath = null, bool unlit = false)
        {
            string path = Data + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find(unlit ? "Unlit/Color" : "Standard");
            if (shader == null) throw new System.InvalidOperationException("Brak shadera. Sprawdz instalacje URP.");
            material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .1f);
            if (texturePath != null)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (texture == null) Debug.LogWarning("Bite Back: brak tekstury " + texturePath);
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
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
        static RuntimeAnimatorController CreateAnimator(bool refresh = false)
        {
            string path = Data + "/Animations/Character.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null && !refresh)
            { EnableHandIK(existing); return existing; }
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

        [MenuItem("Bite Back/2 Configure Android Prototype")]
        public static void ConfigureAndroid()
        {
            if (EditorApplication.isPlaying) return;
            PlayerSettings.productName = "Bite Back Prototype";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.bartolono.biteback.prototype");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.splitApplicationBinary = false;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            Debug.Log("Bite Back: Android ARM64 / IL2CPP / Landscape Left / APK / podpis testowy. Teraz File > Build Profiles > Android > Switch Profile.");
            EditorUtility.DisplayDialog("Bite Back", "Ustawienia prototypu zapisane.\nW File > Build Profiles dodaj Android i wybierz Switch Profile.\nPotem Bite Back > 3 Build Prototype APK.\n\nAPK bedzie podpisane kluczem testowym.", "OK");
        }

        [MenuItem("Bite Back/3 Build Prototype APK")]
        public static void BuildApk()
        {
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Bite Back", "Wylacz Play Mode.", "OK"); return; }
            if (!File.Exists(ScenePath)) { EditorUtility.DisplayDialog("Bite Back", "Najpierw wykonaj krok 1 Create Prototype Scene.", "OK"); return; }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            { EditorUtility.DisplayDialog("Bite Back", "Najpierw File > Build Profiles > Android > Switch Profile.", "OK"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string version = PlayerSettings.bundleVersion;
            string destination = EditorUtility.SaveFilePanel("Zapisz APK Bite Back " + version, "",
                "BiteBack_v" + version + "_Android", "apk");
            if (string.IsNullOrEmpty(destination)) return;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = destination,
                target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.RevealInFinder(destination);
                Debug.Log("Bite Back APK v" + version + " gotowe: " + destination);
            }
            else Debug.LogError("Budowanie APK nie powiodlo sie. Sprawdz pierwszy blad w Console. Wynik: " + report.summary.result);
        }
    }
}
