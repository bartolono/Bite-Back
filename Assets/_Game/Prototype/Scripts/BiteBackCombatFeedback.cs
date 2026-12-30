using UnityEngine;
using UnityEngine.Rendering;

namespace BiteBack.Prototype
{
    public sealed class BiteBackCombatFeedback : MonoBehaviour
    {
        sealed class Ring
        {
            public LineRenderer line;
            public float age, life, radius;
            public Color color;
            public bool active;
        }

        BiteBackGame game;
        BiteBackCombatSettings config;
        AudioClip[] clips;
        AudioSource[] voices;
        float[] voiceVolumes;
        bool[] pausedVoices;
        BiteBackFeedbackBudget budget;
        ParticleSystem particles;
        readonly Ring[] rings = new Ring[4];
        // Cosmetic randomness must not change city seeds, bullet spread or pickup drops.
        readonly System.Random random = new System.Random(73129);
        double audioClock;
        int ringCursor;
        bool paused, ready;
        public Material HitFlashMaterial { get { return config != null && config.effectsEnabled ? config.hitFlashMaterial : null; } }
        public float HitFlashSeconds { get { return config == null ? .075f : config.hitFlashSeconds; } }
        static readonly Color Gold = new Color(1, .68f, .15f, 1);
        static readonly Color Flesh = new Color(.38f, .9f, .52f, 1);

        public void Initialize(BiteBackGame owner)
        {
            game = owner;
            config = Resources.Load<BiteBackCombatSettings>("BiteBackCombatSettings");
            if (config == null)
            {
                Debug.LogWarning("Bite Back: brak BiteBackCombatSettings. Wgraj Assets z paczki dźwięków i efektów.");
                return;
            }
            clips = new[] { config.pistolShot, config.shotgunShot, config.rifleShot,
                config.reloadStart, config.reloadReady, config.zombieHit, config.surfaceHit,
                config.zombieDeath, config.playerHurt, config.grenadeThrow, config.explosion, config.pickup };
            budget = new BiteBackFeedbackBudget(Mathf.Clamp(config.maxVoices, 4, 24));
            voices = new AudioSource[budget.Capacity]; voiceVolumes = new float[budget.Capacity]; pausedVoices = new bool[budget.Capacity];
            for (int i = 0; i < voices.Length; i++)
            {
                var child = new GameObject("Combat voice " + i);
                child.transform.SetParent(transform, false);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false; source.loop = false;
                // The camera is 32 m above/behind the player. Attenuate from the player,
                // not from the camera listener, and pan according to screen direction.
                source.spatialBlend = 0; source.dopplerLevel = 0;
                source.ignoreListenerPause = false; source.ignoreListenerVolume = false;
                voices[i] = source;
            }
            CreateEffects();
            ready = true;
        }

        void CreateEffects()
        {
            if (!config.effectsEnabled) return;
            if (config.particleMaterial != null)
            {
                var child = new GameObject("Combat particles");
                child.transform.SetParent(transform, false);
                particles = child.AddComponent<ParticleSystem>();
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particles.useAutoRandomSeed = false; particles.randomSeed = 73129;
                var main = particles.main;
                main.playOnAwake = false; main.loop = true;
                main.useUnscaledTime = false;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = Mathf.Clamp(config.maxParticles, 64, 256);
                main.gravityModifier = .35f;
                main.startLifetime = .25f; main.startSpeed = 0; main.startSize = .1f;
                var emission = particles.emission; emission.enabled = false;
                var shape = particles.shape; shape.enabled = false;
                var color = particles.colorOverLifetime; color.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.9f, .35f), new GradientAlphaKey(0, 1) });
                color.color = gradient;
                var size = particles.sizeOverLifetime; size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .15f));
                var renderer = child.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>
                    { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV });
                renderer.sharedMaterial = config.particleMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
                renderer.maxParticleSize = .12f;
                particles.Play();
            }
            if (config.ringMaterial == null) return;
            for (int i = 0; i < rings.Length; i++)
            {
                var child = new GameObject("Shockwave " + i);
                child.transform.SetParent(transform, false);
                var line = child.AddComponent<LineRenderer>();
                line.useWorldSpace = false; line.loop = true; line.positionCount = 32;
                line.sharedMaterial = config.ringMaterial;
                line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
                line.startWidth = line.endWidth = .08f;
                for (int j = 0; j < 32; j++)
                {
                    float angle = j * Mathf.PI * 2 / 32;
                    line.SetPosition(j, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)));
                }
                line.enabled = false;
                rings[i] = new Ring { line = line };
            }
        }

        void Update()
        {
            if (!ready) return;
            for (int i = 0; i < voices.Length; i++) voices[i].volume = voiceVolumes[i] * game.Preferences.EffectsVolume;
            if (paused || AudioListener.pause) return;
            audioClock += Time.unscaledDeltaTime;
            for (int i = 0; i < rings.Length; i++)
            {
                Ring ring = rings[i];
                if (ring == null || !ring.active) continue;
                ring.age += Time.deltaTime;
                float t = Mathf.Clamp01(ring.age / ring.life);
                ring.line.transform.localScale = Vector3.one * Mathf.Lerp(.15f, ring.radius, t);
                Color color = ring.color; color.a *= (1 - t) * (1 - t);
                ring.line.startColor = ring.line.endColor = color;
                if (t >= 1) { ring.active = false; ring.line.enabled = false; }
            }
        }

        public void SetPaused(bool value)
        {
            if (!ready || paused == value) return;
            paused = value;
            for (int i = 0; i < voices.Length; i++)
            {
                if (value)
                {
                    pausedVoices[i] = voices[i].isPlaying;
                    if (pausedVoices[i]) voices[i].Pause();
                }
                else if (pausedVoices[i])
                {
                    voices[i].volume = voiceVolumes[i] * game.Preferences.EffectsVolume;
                    voices[i].UnPause(); pausedVoices[i] = false;
                }
            }
            if (particles != null) { if (value) particles.Pause(); else particles.Play(); }
        }

        void Sound(BiteBackSound sound, Vector3 position, float volume, int priority, float cooldown = 0, float pitch = 1)
        {
            if (!ready || paused || AudioListener.pause || config.soundVolume <= 0) return;
            AudioClip clip = clips[(int)sound];
            if (clip == null) return;
            Vector3 relative = game.Player == null ? Vector3.zero : position - game.Player.transform.position;
            relative.y = 0;
            float distance = relative.magnitude;
            float range = Mathf.Max(1, config.audibleDistance);
            float attenuation = 1 - Mathf.Clamp01((distance - 2) / range);
            if (attenuation <= 0) return;
            pitch = Mathf.Clamp(pitch * Range(.96f, 1.04f), .5f, 1.5f);
            int slot = budget.Acquire(sound, audioClock, clip.length / pitch, priority, cooldown);
            if (slot < 0) return;
            var source = voices[slot];
            source.Stop(); source.clip = clip; source.pitch = pitch;
            voiceVolumes[slot] = Mathf.Clamp01(volume * config.soundVolume * attenuation * attenuation);
            source.volume = voiceVolumes[slot] * game.Preferences.EffectsVolume;
            source.panStereo = game.sceneCamera == null ? 0 :
                Mathf.Clamp(Vector3.Dot(relative, game.sceneCamera.transform.right) / 16, -.65f, .65f);
            source.priority = 160 - Mathf.Clamp(priority, 0, 4) * 30;
            source.Play();
        }

        public void WeaponFired(WeaponSpec weapon, Vector3 muzzle, Vector3 forward)
        {
            BiteBackSound kind = BiteBackFeedbackBudget.WeaponSound(weapon.pellets, weapon.shotsPerSecond);
            Sound(kind, muzzle, kind == BiteBackSound.Shotgun ? .65f : .5f, 2);
            Emit(muzzle, forward * .6f, Color.white, kind == BiteBackSound.Shotgun ? .65f : .4f, .05f);
            Emit(muzzle + forward * .12f, forward * 1.8f, Gold, .25f, .085f);
        }
        public void ReloadStarted()
        { Sound(BiteBackSound.ReloadStart, game.Player.transform.position, .45f, 2); }
        public void ReloadCompleted()
        { Sound(BiteBackSound.ReloadReady, game.Player.transform.position, .42f, 2); }
        public void CancelReload()
        {
            if (!ready) return;
            for (int i = 0; i < voices.Length; i++)
                if (budget.Contains(i, BiteBackSound.ReloadStart) || budget.Contains(i, BiteBackSound.ReloadReady))
                { voices[i].Stop(); pausedVoices[i] = false; budget.Release(i); }
        }
        public void ZombieHit(Vector3 point, Vector3 normal)
        {
            Sound(BiteBackSound.ZombieHit, point, .32f, 0, .045f);
            Burst(point + normal * .025f, normal, Flesh, 4, .11f, .2f, 1.7f);
        }
        public void SurfaceHit(Vector3 point, Vector3 normal)
        {
            Sound(BiteBackSound.SurfaceHit, point, .25f, 0, .06f);
            Burst(point + normal * .035f, normal, Gold, 4, .075f, .2f, 2.3f);
        }
        public void ZombieDied(Vector3 position)
        {
            Sound(BiteBackSound.ZombieDeath, position, .36f, 1, .12f);
            Burst(position + Vector3.up * .65f, Vector3.up, new Color(.25f, .6f, .48f, .8f), 9, .28f, .45f, 1.5f);
        }
        public void PlayerHit(Vector3 position)
        { Sound(BiteBackSound.PlayerHurt, position, .6f, 4, .2f); }
        public void PlayerDefeated(Vector3 position)
        { Sound(BiteBackSound.PlayerHurt, position, .6f, 4, 0, .75f); }
        public void GrenadeThrown(Vector3 position)
        { Sound(BiteBackSound.GrenadeThrow, position, .4f, 2); }
        public void Explode(Vector3 position)
        {
            Sound(BiteBackSound.Explosion, position, .8f, 3, .12f);
            Vector3 center = position + Vector3.up * .3f;
            Emit(center, Vector3.up * .3f, new Color(1, .88f, .45f, .95f), 2, .12f);
            Burst(center, Vector3.up, Gold, 22, .18f, .48f, 6);
            Burst(center, Vector3.up, new Color(.28f, .3f, .32f, .65f), 10, .7f, .75f, 2.2f);
            // Roads rise to 0.112 m; keep the shockwave above their surface.
            Pulse(new Vector3(position.x, .18f, position.z), 5, .45f, Gold);
        }
        public void PickupCollected(Vector3 position, int kind)
        {
            Sound(BiteBackSound.Pickup, position, .38f, 1, .08f, 1 + kind * .1f);
            Color color = kind == 0 ? Flesh : kind == 1 ? Gold : new Color(.35f, .8f, 1, 1);
            Burst(position + Vector3.up * .5f, Vector3.up, color, 7, .1f, .4f, 1.8f);
        }

        void Emit(Vector3 position, Vector3 velocity, Color color, float size, float lifetime)
        {
            if (particles == null || paused || !config.effectsEnabled) return;
            var emission = new ParticleSystem.EmitParams
            {
                position = position, velocity = velocity, startColor = color,
                startSize = size * config.effectScale, startLifetime = lifetime,
                applyShapeToPosition = false
            };
            particles.Emit(emission, 1);
        }
        void Burst(Vector3 position, Vector3 normal, Color color, int count, float size, float life, float speed)
        {
            if (particles == null || paused) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 direction = new Vector3(Range(-1, 1), Range(-.4f, 1), Range(-1, 1));
                direction = (direction + normal * .6f).normalized;
                Emit(position, direction * speed * Range(.35f, 1), color, size * Range(.6f, 1.2f), life * Range(.65f, 1.15f));
            }
        }
        void Pulse(Vector3 position, float radius, float life, Color color)
        {
            Ring ring = rings[ringCursor]; ringCursor = (ringCursor + 1) % rings.Length;
            if (ring == null) return;
            ring.age = 0; ring.life = life; ring.radius = radius; ring.color = color; ring.active = true;
            ring.line.transform.position = position; ring.line.transform.localScale = Vector3.one * .15f;
            ring.line.startColor = ring.line.endColor = color; ring.line.enabled = true;
        }
        float Range(float min, float max) { return min + (float)random.NextDouble() * (max - min); }

        public void Clear()
        { StopFeedback(true); }

        void StopFeedback(bool restartParticles)
        {
            if (!ready) return;
            for (int i = 0; i < voices.Length; i++)
            {
                if (voices[i] != null) voices[i].Stop();
                pausedVoices[i] = false;
            }
            budget.Reset(); audioClock = 0; paused = false;
            if (particles != null)
            {
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (restartParticles && isActiveAndEnabled) particles.Play();
            }
            foreach (var ring in rings)
                if (ring != null) { ring.active = false; if (ring.line != null) ring.line.enabled = false; }
        }
        void OnEnable() { if (ready && particles != null) particles.Play(); }
        void OnDisable() { StopFeedback(false); }
    }
}
