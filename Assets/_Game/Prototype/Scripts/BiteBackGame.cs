using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BiteBack.Prototype
{
    public enum PrototypeState { Menu, Playing, Paused, Results }

    public sealed class BiteBackGame : MonoBehaviour
    {
        public BiteBackSettings settings;
        public Camera sceneCamera;
        public PrototypeState State { get; private set; }
        public bool IsPlaying { get { return State == PrototypeState.Playing; } }
        public BiteBackPlayer Player { get; private set; }
        public BiteBackWorld World { get; private set; }
        public BiteBackUI UI { get; private set; }
        public BiteBackAds Ads { get; private set; }
        public BiteBackStore Store { get; private set; }
        public bool ProfileStorageReady { get; private set; }
        public BiteBackCombatFeedback Feedback { get; private set; }
        public BiteBackAutoAim AutoAim { get; private set; }
        public BiteBackPreferences Preferences { get; private set; }
        public BiteBackRunPacing CurrentPacing { get; private set; }
        public bool IsTransitioning { get; private set; }
        public RunScore Score { get; private set; } = new RunScore();
        public LocalProfile Profile { get; private set; }
        public BiteBackWeaponUpgradeRules WeaponUpgrades { get; private set; }
        public int Grenades { get; private set; }
        public int LastReward { get; private set; }
        public int Seed { get; private set; }
        const string SaveKey = "BiteBack.Prototype.Profile.v1";
        BiteBackProfileRepository profileRepository;
        [Serializable] sealed class ProfileFile
        {
            public string format = "BiteBack.Profile.2";
            public LocalProfile profile;
        }
        BiteBackZombie[] enemies;
        internal BiteBackZombie[] Zombies { get { return enemies; } }
        LineRenderer[] tracers;
        float[] tracerUntil;
        Pickup[] pickups;
        BiteBackPickupVisuals pickupVisuals;
        Transform actors, effects;
        int traceIndex, previousSleep;
        int lastWeaponUpgradeFrame = -1;
        BiteBackRunBalanceSettings runBalanceSettings;
        BiteBackRunDirector runDirector;
        BiteBackZombieTypesSettings zombieTypesSettings;
        BiteBackZombieTypeDirector zombieTypeDirector;
        Material runnerMaterial, bruteMaterial;
        bool initialized;
        string currentRunId;
        BiteBackExploration exploration;
        readonly BiteBackSpawnPressure spawnPressure = new BiteBackSpawnPressure();

        public bool RewardBonusClaimed
        { get { return Profile != null && Profile.lastRunId == currentRunId && Profile.lastRunBonusClaimed; } }

        sealed class Pickup
        {
            public GameObject view;
            public MeshFilter mesh;
            public Vector3 position;
            public int kind;
            public bool active;
        }

        void Start()
        {
            if (settings == null || settings.weapons == null || settings.weapons.Length != 3)
            { Debug.LogError("Bite Back: przypisz asset PrototypeSettings do pola Settings.", this); enabled = false; return; }
            for (int i = 0; i < 3; i++)
                if (settings.weapons[i] == null)
                { Debug.LogError("Bite Back: brakuje definicji broni nr " + i, this); enabled = false; return; }
            Preferences = new BiteBackPreferences();
            Preferences.Load();
            runBalanceSettings = Resources.Load<BiteBackRunBalanceSettings>("BiteBackRunBalanceSettings");
            zombieTypesSettings = Resources.Load<BiteBackZombieTypesSettings>("BiteBackZombieTypesSettings");
            previousSleep = Screen.sleepTimeout;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Time.timeScale = 1;
            try { Profile = JsonUtility.FromJson<LocalProfile>(PlayerPrefs.GetString(SaveKey, "")); }
            catch (Exception) { Profile = null; }
            if (Profile == null) Profile = new LocalProfile();
            Profile.Sanitize();
            // Migrate the existing wallet once. Purchases and wallet subsequently share
            // a single atomic snapshot; the old PlayerPrefs value remains a migration backup.
            try
            {
                profileRepository = new BiteBackProfileRepository(
                    Path.Combine(Application.persistentDataPath, "BiteBack.Profile.v2.json"), Profile,
                    value => JsonUtility.ToJson(new ProfileFile { profile = value }), ReadProfile);
                Profile = profileRepository.Profile;
                ProfileStorageReady = true;
            }
            catch (Exception error)
            {
                ProfileStorageReady = false;
                Debug.LogError("Bite Back: profile unavailable; purchases disabled (" + error.GetType().Name + ").");
            }
            var upgradeSettings = Resources.Load<BiteBackWeaponUpgradeSettings>("BiteBackWeaponUpgradeSettings");
            WeaponUpgrades = new BiteBackWeaponUpgradeRules(upgradeSettings == null ? null : upgradeSettings.CreateConfig());
            if (sceneCamera == null) sceneCamera = Camera.main;
            if (sceneCamera == null)
            {
                var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                sceneCamera = cameraObject.GetComponent<Camera>();
            }
            sceneCamera.orthographic = true;
            sceneCamera.orthographicSize = settings.cameraSize;
            sceneCamera.nearClipPlane = .1f; sceneCamera.farClipPlane = 150;
            sceneCamera.transform.rotation = Quaternion.Euler(35.264f, 45, 0);
            sceneCamera.clearFlags = CameraClearFlags.SolidColor;
            sceneCamera.backgroundColor = new Color(.09f, .12f, .15f);
            Feedback = new GameObject("Combat Feedback").AddComponent<BiteBackCombatFeedback>();
            Feedback.transform.SetParent(transform, false);
            Feedback.Initialize(this);
            actors = new GameObject("Actors").transform; actors.SetParent(transform);
            effects = new GameObject("Temporary Effects").transform; effects.SetParent(transform);
            Player = new GameObject("Player").AddComponent<BiteBackPlayer>();
            Player.transform.SetParent(actors);
            Player.Initialize(this);
            Player.ResetPlayer(WeaponFor(Profile.selected));
            // Shared by the whole pool, created once and released with the game.
            runnerMaterial = CreateZombieMaterial("Runner", new Color(1, .6f, .22f));
            bruteMaterial = CreateZombieMaterial("Brute", new Color(.73f, .43f, 1));
            enemies = new BiteBackZombie[Mathf.Clamp(settings.maxZombies, 1, 40)];
            for (int i = 0; i < enemies.Length; i++)
            {
                enemies[i] = new GameObject("Zombie " + i).AddComponent<BiteBackZombie>();
                enemies[i].transform.SetParent(actors);
                enemies[i].Initialize(this, i);
            }
            AutoAim = new BiteBackAutoAim(this, enemies);
            tracers = new LineRenderer[64]; tracerUntil = new float[64];
            for (int i = 0; i < tracers.Length; i++)
            {
                var line = new GameObject("Tracer " + i).AddComponent<LineRenderer>();
                line.transform.SetParent(transform);
                line.positionCount = 2; line.startWidth = .055f; line.endWidth = .025f;
                line.sharedMaterial = settings.tracerMaterial;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.enabled = false; tracers[i] = line;
            }
            pickupVisuals = new BiteBackPickupVisuals(settings.healMaterial);
            pickups = new Pickup[18];
            for (int i = 0; i < pickups.Length; i++)
            {
                MeshFilter mesh;
                var view = pickupVisuals.Create("Pickup " + i, transform, out mesh);
                view.SetActive(false);
                pickups[i] = new Pickup { view = view, mesh = mesh };
            }
            Ads = new GameObject("Unity Ads").AddComponent<BiteBackAds>();
            Ads.transform.SetParent(transform, false);
            Ads.SuppressInterstitials = Profile.noForcedAds;
            Store = new GameObject("Google Play Store").AddComponent<BiteBackStore>();
            Store.transform.SetParent(transform, false);
            UI = new GameObject("Bite Back UI").AddComponent<BiteBackUI>();
            UI.transform.SetParent(transform);
            UI.Initialize(this);
            RebuildWorld();
            State = PrototypeState.Menu;
            UI.ShowMenu();
            PositionCamera(true);
            initialized = true;
            Ads.Initialize();
            Store.Initialize(this);
        }

        void RebuildWorld()
        {
            if (World != null) { World.gameObject.SetActive(false); Destroy(World.gameObject); }
            Seed = settings.fixedSeed != 0 ? settings.fixedSeed : UnityEngine.Random.Range(1, int.MaxValue);
            World = new GameObject("Generated City").AddComponent<BiteBackWorld>();
            World.transform.SetParent(transform);
            World.Generate(Seed, settings);
        }
        public void BeginRun()
        {
            if (!initialized || IsTransitioning || Ads.IsShowing || IsPlaying) return;
            currentRunId = Guid.NewGuid().ToString("N");
            ClearEffects();
            foreach (var enemy in enemies) enemy.Despawn();
            foreach (var p in pickups) { p.active = false; p.view.SetActive(false); }
            RebuildWorld();
            Score = new RunScore(); LastReward = 0;
            exploration = new BiteBackExploration();
            spawnPressure.Reset();
            Grenades = 2;
            runDirector = new BiteBackRunDirector(runBalanceSettings == null ? null : runBalanceSettings.CreateBalance());
            zombieTypeDirector = new BiteBackZombieTypeDirector(zombieTypesSettings == null ? null : zombieTypesSettings.CreateConfig());
            CurrentPacing = runDirector.Evaluate(0, 0, enemies.Length);
            Player.ResetPlayer(WeaponFor(Profile.selected));
            World.UpdateTarget(Player.transform.position);
            for (int i = 0; i < 12; i++)
            {
                Vector3 point;
                if (World.RandomFree(Vector3.zero, 4, i < 4 ? 15 : 48, null, out point)) AddPickup(point, i % 3);
            }
            Time.timeScale = 1;
            State = PrototypeState.Playing;
            UI.ShowRun();
            PositionCamera(true);
            Physics.SyncTransforms();
        }
        void Update()
        {
            if (!initialized) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                UI.GoBack();
            for (int i = 0; i < tracers.Length; i++)
                if (tracers[i].enabled && Time.time >= tracerUntil[i]) tracers[i].enabled = false;
            if (!IsPlaying) return;
            Vector3 position = Player.transform.position;
            Score.Advance(Time.deltaTime, new Vector2(position.x, position.z).magnitude);
            spawnPressure.Observe(Score.Seconds, position.x, position.z);
            World.UpdateTarget(position);
            UpdateExploration(position);
            var previousPacing = CurrentPacing;
            var plan = runDirector.Tick(Score.Seconds, Score.MaxDistance, CountLivingZombies(), enemies.Length);
            CurrentPacing = plan.Pacing;
            if (CurrentPacing.Phase == BiteBackRunPhase.Horde &&
                (previousPacing.Phase != BiteBackRunPhase.Horde || previousPacing.Wave != CurrentPacing.Wave))
                UI.Notice(BiteBackText.Get("Nadciąga horda ") + CurrentPacing.Wave + "!");
            SpawnEnemies(plan, position);
            foreach (var pickup in pickups)
            {
                if (!pickup.active) continue;
                pickup.view.transform.position = pickup.position + Vector3.up * (.65f + Mathf.Sin(Time.time * 3) * .12f);
                pickup.view.transform.Rotate(Vector3.up, 70 * Time.deltaTime, Space.World);
                if ((position - pickup.position).sqrMagnitude > 1.15f * 1.15f) continue;
                if (pickup.kind == 0 && Player.Health >= 100) continue;
                if (pickup.kind == 2 && Grenades >= 3) continue;
                pickup.active = false; pickup.view.SetActive(false);
                if (pickup.kind == 0) { Player.Heal(); UI.Notice(BiteBackText.Get("Apteczka +30 HP")); }
                else if (pickup.kind == 1) { Player.Boost(); UI.Notice(BiteBackText.Get("Obrażenia x1.5 przez 10 sekund")); }
                else { Grenades++; UI.Notice(BiteBackText.Get("Granat +1")); }
                Feedback.PickupCollected(pickup.position, pickup.kind);
            }
        }
        void LateUpdate() { if (initialized) PositionCamera(false); }
        void UpdateExploration(Vector3 position)
        {
            // Return abandoned objects to their existing pools without awarding kills.
            foreach (var enemy in enemies)
            {
                if (!enemy.gameObject.activeSelf) continue;
                Vector3 delta = enemy.transform.position - position;
                if (BiteBackExploration.TooFar(delta.x, delta.z) ||
                    (CurrentPacing.ForwardSpawnChance > 0 && enemy.IsAlive &&
                        spawnPressure.IsAbandonedBehind(enemy.transform.position.x, enemy.transform.position.z) &&
                        OutsideView(enemy.transform.position, enemy.ExpectedVisualHeight))) enemy.Despawn();
            }
            foreach (var pickup in pickups)
            {
                if (!pickup.active) continue;
                Vector3 delta = pickup.position - position;
                if (!BiteBackExploration.TooFar(delta.x, delta.z)) continue;
                pickup.active = false;
                pickup.view.SetActive(false);
            }
            if (exploration == null || !exploration.Advance(Score.MaxDistance)) return;
            for (int i = 0; i < 2; i++)
            {
                Vector3 point;
                if (World.RandomFree(position, 16, 32, sceneCamera, out point))
                    AddPickup(point, UnityEngine.Random.Range(0, 3));
            }
        }
        int CountLivingZombies()
        {
            int count = 0;
            foreach (var enemy in enemies) if (enemy.IsAlive) count++;
            return count;
        }
        void SpawnEnemies(BiteBackSpawnPlan plan, Vector3 position)
        {
            if (plan.Count <= 0) return;
            int livingRunners = 0, livingBrutes = 0;
            foreach (var enemy in enemies)
            {
                if (!enemy.IsAlive) continue;
                if (enemy.Type == BiteBackZombieType.Runner) livingRunners++;
                else if (enemy.Type == BiteBackZombieType.Brute) livingBrutes++;
            }
            for (int i = 0; i < plan.Count; i++)
            {
                BiteBackZombie available = null;
                foreach (var enemy in enemies)
                    if (!enemy.gameObject.activeSelf) { available = enemy; break; }
                // A cosmetic fall must not lower the director's living enemy budget.
                // Prefer an inactive slot, then shorten the oldest corpse's animation.
                if (available == null)
                    foreach (var enemy in enemies)
                        if (enemy.CanRecycle && (available == null || enemy.DefeatedAt < available.DefeatedAt))
                            available = enemy;
                if (available == null) return;
                bool preferAhead = spawnPressure.HasDirection && UnityEngine.Random.value < plan.Pacing.ForwardSpawnChance;
                var choice = new BiteBackSpawnChoice(preferAhead);
                for (int attempt = 0; attempt < BiteBackSpawnPressure.CandidateAttempts; attempt++)
                {
                    Vector3 point;
                    if (!World.RandomFree(position, 16, 35, sceneCamera, out point)) break;
                    if (!FreeZombieSpawn(point)) continue;
                    if (choice.Consider(point.x, point.z, spawnPressure.IsAhead(point.x, point.z))) break;
                }
                // Failed placements expire; they cannot accumulate into a later burst.
                if (!choice.Found) return;
                var type = zombieTypeDirector.Select(plan.Pacing, livingRunners, livingBrutes, UnityEngine.Random.value);
                available.Spawn(new Vector3(choice.X, 0, choice.Z),
                    zombieTypeDirector.CreateSpawn(type, plan.Pacing.Zombie, plan.Pacing, settings.playerSpeed));
                if (type == BiteBackZombieType.Runner) livingRunners++;
                else if (type == BiteBackZombieType.Brute) livingBrutes++;
                if (zombieTypeDirector.MarkSpawned(type))
                    UI.Notice(type == BiteBackZombieType.Runner ?
                        BiteBackText.Get("Biegacz — szybki, ale mniej wytrzymały!") : BiteBackText.Get("Twardziel — wolny, wytrzymały i mocno uderza!"));
            }
        }
        bool OutsideView(Vector3 position, float height)
        {
            if (sceneCamera == null) return false;
            return OutsideViewport(sceneCamera.WorldToViewportPoint(position)) &&
                OutsideViewport(sceneCamera.WorldToViewportPoint(position + Vector3.up * height));
        }
        static bool OutsideViewport(Vector3 point)
        { return point.z <= 0 || point.x < -.1f || point.x > 1.1f || point.y < -.1f || point.y > 1.1f; }
        bool FreeZombieSpawn(Vector3 point)
        {
            foreach (var enemy in enemies)
            {
                if (!enemy.IsAlive) continue;
                Vector3 delta = enemy.transform.position - point; delta.y = 0;
                if (delta.sqrMagnitude < 1f) return false;
            }
            return true;
        }
        void PositionCamera(bool instant)
        {
            Vector3 destination = Player.transform.position + Vector3.up * .8f - sceneCamera.transform.forward * 32;
            sceneCamera.transform.position = instant ? destination : Vector3.Lerp(sceneCamera.transform.position, destination, 1 - Mathf.Exp(-10 * Time.unscaledDeltaTime));
        }
        internal Material ZombieMaterial(BiteBackZombieType type)
        {
            return type == BiteBackZombieType.Runner ? runnerMaterial :
                type == BiteBackZombieType.Brute ? bruteMaterial : settings.zombieMaterial;
        }
        Material CreateZombieMaterial(string name, Color color)
        {
            if (settings.zombieMaterial == null) return null;
            var material = new Material(settings.zombieMaterial) { name = "Bite Back " + name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            return material;
        }
        public void ZombieKilled(Vector3 position, int points = 10)
        {
            if (!IsPlaying) return;
            Score.RegisterKill(points);
            Feedback.ZombieDied(position);
            if (UnityEngine.Random.value < .16f) AddPickup(new Vector3(position.x, 0, position.z), UnityEngine.Random.Range(0, 3));
        }
        void AddPickup(Vector3 point, int kind)
        {
            kind = Mathf.Clamp(kind, 0, 2);
            foreach (var p in pickups)
                if (p.active && (p.position - point).sqrMagnitude < 2) return;
            foreach (var p in pickups)
            {
                if (p.active) continue;
                p.position = point; p.kind = kind; p.active = true;
                p.mesh.sharedMesh = pickupVisuals.MeshFor(kind);
                p.view.transform.position = point + Vector3.up * .65f;
                p.view.transform.localRotation = Quaternion.identity;
                p.view.SetActive(true);
                return;
            }
        }
        public void Trace(Vector3 from, Vector3 to)
        {
            traceIndex = (traceIndex + 1) % tracers.Length;
            tracers[traceIndex].SetPosition(0, from); tracers[traceIndex].SetPosition(1, to);
            tracerUntil[traceIndex] = Time.time + .065f; tracers[traceIndex].enabled = true;
        }
        public void ThrowGrenade()
        {
            if (!IsPlaying || Grenades <= 0) return;
            Grenades--;
            Vector3 start = Player.transform.position + Vector3.up;
            Feedback.GrenadeThrown(start);
            Vector3 target = Player.transform.position + Player.transform.forward * 6;
            RaycastHit hit;
            if (Physics.Raycast(start, Player.transform.forward, out hit, 6, ~0, QueryTriggerInteraction.Ignore))
                target = start + Player.transform.forward * Mathf.Max(.3f, hit.distance - .4f);
            target.y = .15f;
            StartCoroutine(GrenadeFlight(start, target));
        }
        IEnumerator GrenadeFlight(Vector3 start, Vector3 target)
        {
            var view = BiteBackVisuals.Primitive("Grenade", PrimitiveType.Sphere, effects,
                Vector3.zero, Vector3.one * .25f, settings.grenadeMaterial);
            for (float t = 0; t < 1; t += Time.deltaTime / .6f)
            {
                view.transform.position = Vector3.Lerp(start, target, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2;
                yield return null;
            }
            view.SetActive(false); Destroy(view);
            Feedback.Explode(target);
            foreach (var enemy in enemies)
            {
                if (!enemy.IsAlive || (enemy.transform.position - target).sqrMagnitude > 25) continue;
                Vector3 center = target + Vector3.up * .8f;
                Vector3 end = enemy.transform.position + Vector3.up * .8f;
                RaycastHit hit;
                if (!Physics.Linecast(center, end, out hit, ~0, QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<BiteBackZombie>() == enemy)
                    enemy.Damage(130);
            }
        }
        public void EndRun()
        {
            if (!IsPlaying) return;
            int reward;
            if (!Score.Complete(out reward)) return;
            LastReward = reward;
            Profile.RecordRun(currentRunId, reward, Score.Total);
            Ads.RecordCompletedRun();
            SaveProfile();
            State = PrototypeState.Results;
            ClearEffects(); Player.SetAnimation(0);
            if (Player.Health <= 0) Feedback.PlayerDefeated(Player.transform.position);
            Time.timeScale = 0;
            UI.ShowResults();
        }
        public void PauseRun()
        {
            if (!IsPlaying) return;
            State = PrototypeState.Paused; Time.timeScale = 0; UI.ShowPause(); SaveProfile();
            Feedback.SetPaused(true);
        }
        public void ResumeRun()
        {
            if (State != PrototypeState.Paused || Ads.IsShowing || IsTransitioning) return;
            Time.timeScale = 1; State = PrototypeState.Playing; UI.ShowRun();
            Feedback.SetPaused(false);
        }
        public void ReturnToMenu()
        {
            if (Ads.IsShowing || IsTransitioning) return;
            State = PrototypeState.Menu; Time.timeScale = 1;
            ClearEffects();
            foreach (var enemy in enemies) enemy.Despawn();
            Player.SetAnimation(0); UI.ShowMenu();
        }

        public void WatchRewardAd()
        {
            if (State != PrototypeState.Results || IsTransitioning || Ads.IsShowing ||
                LastReward <= 0 || RewardBonusClaimed) return;
            string receipt = currentRunId;
            if (!Ads.TryShowRewarded(result =>
            {
                if (this == null) return;
                int bonus;
                if (result == BiteBackAdResult.Completed && Profile.TryClaimRunBonus(receipt, out bonus))
                {
                    SaveProfile();
                    UI.ResultMessage(BiteBackText.Get("Odebrano bonus: +") + bonus + BiteBackText.Get(" $. Zapisano w portfelu."));
                }
                else if (result == BiteBackAdResult.Skipped)
                    UI.ResultMessage(BiteBackText.Get("Reklama przerwana. Podstawowa nagroda pozostaje w portfelu."));
                else if (result == BiteBackAdResult.Failed)
                    UI.ResultMessage(BiteBackText.Get("Nie udało się wyświetlić reklamy. Możesz spróbować ponownie."));
                UI.RefreshResults();
            })) UI.ResultMessage(Ads.Status);
        }

        // Called only from results: never display an interstitial at startup or in gameplay.
        public void LeaveResults(bool playAgain)
        {
            if (State != PrototypeState.Results || IsTransitioning || Ads.IsShowing) return;
            IsTransitioning = true;
            Action leave = () =>
            {
                if (this == null) return;
                IsTransitioning = false;
                if (playAgain) BeginRun(); else ReturnToMenu();
            };
            if (!Ads.TryShowInterstitial(result => leave())) leave();
        }
        public void SelectWeapon(int index)
        {
            if (!initialized || State != PrototypeState.Menu || IsTransitioning || Ads.IsShowing || index < 0 || index >= 3) return;
            if (Profile.Buy(index, WeaponUnlockPrice(index)))
            { SaveProfile(); Player.ResetPlayer(WeaponFor(index)); UI.RefreshMenu(); PositionCamera(true); }
            else UI.MenuMessage(BiteBackText.Get("Za malo dolarow. Zdobadz punkty w kolejnej rundzie."));
        }
        public int WeaponUnlockPrice(int index)
        {
            if (settings == null || settings.weapons == null || index < 0 || index >= settings.weapons.Length || settings.weapons[index] == null)
                return int.MaxValue;
            return BiteBackUpgradeEconomy.EffectiveUnlockPrice(index, settings.weapons[index].price);
        }
        public WeaponSpec WeaponAtLevel(int index, int level)
        {
            if (WeaponUpgrades == null || settings == null || settings.weapons == null ||
                index < 0 || index >= settings.weapons.Length) return null;
            return WeaponUpgrades.CreateWeapon(settings.weapons[index], level);
        }
        WeaponSpec WeaponFor(int index)
        { return WeaponAtLevel(index, WeaponUpgrades.LevelOf(Profile, index)); }

        public void UpgradeWeapon(BiteBackUpgradeOffer offer)
        {
            if (!initialized || State != PrototypeState.Menu || IsTransitioning || Ads.IsShowing ||
                lastWeaponUpgradeFrame == Time.frameCount) return;
            var result = WeaponUpgrades.Buy(Profile, offer);
            if (result == BiteBackUpgradeState.Purchased)
            {
                lastWeaponUpgradeFrame = Time.frameCount;
                SaveProfile();
                if (Profile.selected == offer.WeaponIndex)
                { Player.ResetPlayer(WeaponFor(Profile.selected)); PositionCamera(true); }
                UI.RefreshMenu();
                UI.MenuMessage(BiteBackText.Get(settings.weapons[offer.WeaponIndex].title) + BiteBackText.Get(": ulepszenie ") +
                    WeaponUpgrades.LevelOf(Profile, offer.WeaponIndex) +
                    BiteBackText.Get(" zapisane. Koszt: ") + offer.Cost + " $.", true);
                return;
            }
            UI.RefreshMenu();
            UI.MenuMessage(result == BiteBackUpgradeState.NotEnoughMoney ? BiteBackText.Get("Za mało dolarów na to ulepszenie.") :
                result == BiteBackUpgradeState.Locked ? BiteBackText.Get("Najpierw odblokuj tę broń.") :
                result == BiteBackUpgradeState.Maximum ? BiteBackText.Get("Nie można dalej zwiększyć poziomu tej broni.") :
                BiteBackText.Get("Oferta została odświeżona. Sprawdź aktualną cenę i poziom broni."));
        }
        public void SaveProfile()
        {
            if (Profile != null && ProfileStorageReady)
            {
                try { profileRepository.Save(); }
                catch (Exception error) { Debug.LogWarning("Bite Back: profile save failed (" + error.GetType().Name + ")."); }
            }
            PlayerPrefs.Save();
        }
        static LocalProfile ReadProfile(string json)
        {
            var saved = JsonUtility.FromJson<ProfileFile>(json);
            if (saved == null || saved.format != "BiteBack.Profile.2" || saved.profile == null)
                throw new InvalidDataException("Invalid Bite Back profile");
            return saved.profile;
        }
        public bool TryGrantPurchase(string product, string transaction, int quantity)
        {
            if (!ProfileStorageReady) return false;
            try
            {
                if (!profileRepository.Grant(product, transaction, quantity)) return false;
                RefreshShopProfile(); return true;
            }
            catch (Exception error) { PurchaseSaveFailed(error); return false; }
        }
        public bool TrySetNoForcedAds(bool owned)
        {
            if (!ProfileStorageReady) return false;
            try { profileRepository.SetNoForcedAds(owned); RefreshShopProfile(); return true; }
            catch (Exception error) { PurchaseSaveFailed(error); return false; }
        }
        static void PurchaseSaveFailed(Exception error)
        { Debug.LogWarning("Bite Back: purchase not confirmed; save failed (" + error.GetType().Name + ")."); }
        void RefreshShopProfile()
        {
            Profile = profileRepository.Profile;
            Ads.SuppressInterstitials = Profile.noForcedAds;
            UI.RefreshMenu();
        }
        void ClearEffects()
        {
            StopAllCoroutines();
            foreach (Transform child in effects) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            foreach (var line in tracers) line.enabled = false;
            Feedback.Clear();
            AutoAim.Reset();
            Player.ResetCombatFeedback();
            foreach (var enemy in enemies) enemy.ResetCombatFeedback();
            if (UI != null) UI.ResetSticks();
        }
        void OnApplicationPause(bool paused) { if (initialized && paused) { PauseRun(); SaveProfile(); } }
        void OnApplicationFocus(bool focus) { if (initialized && !focus) PauseRun(); }
        void OnDestroy()
        {
            if (pickupVisuals != null) pickupVisuals.Dispose();
            if (runnerMaterial != null) Destroy(runnerMaterial);
            if (bruteMaterial != null) Destroy(bruteMaterial);
            Time.timeScale = 1;
            if (initialized) { Screen.sleepTimeout = previousSleep; SaveProfile(); }
        }
    }
}
