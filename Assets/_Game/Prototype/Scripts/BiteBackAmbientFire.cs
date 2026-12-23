using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BiteBack.Prototype
{
    // One bounded particle system for the whole streamed world. Cosmetic only.
    public sealed class BiteBackAmbientFire : MonoBehaviour
    {
        sealed class Site
        {
            public CityChunkKey Owner;
            public Vector3 Position;
            public float Scale;
            public System.Random Random;
        }
        readonly List<Site> sites = new List<Site>(96);
        readonly Site[] active = new Site[16];
        readonly float[] distances = new float[16];
        BiteBackFireSettings settings;
        ParticleSystem particles;
        int activeCount, tick;
        float selectionClock, emissionClock;
        public int RegisteredCount { get { return sites.Count; } }
        public int ActiveCount { get { return activeCount; } }

        public void Initialize(BiteBackFireSettings config)
        {
            settings = config;
            if (settings == null || !settings.enabledInGame || settings.particleMaterial == null) return;
            var child = new GameObject("City fire and smoke"); child.transform.SetParent(transform, false);
            particles = child.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.useAutoRandomSeed = false; particles.randomSeed = 7401;
            var main = particles.main;
            main.playOnAwake = false; main.loop = true; main.useUnscaledTime = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = 256; main.startSize3D = true;
            main.startSpeed = 0; main.gravityModifier = 0;
            var emission = particles.emission; emission.enabled = false;
            var shape = particles.shape; shape.enabled = false;
            var color = particles.colorOverLifetime; color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(.7f, 0), new GradientAlphaKey(1, .2f), new GradientAlphaKey(0, 1) });
            color.color = gradient;
            var size = particles.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .7f, 1, 1.35f));
            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
                { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV });
            renderer.sharedMaterial = settings.particleMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            renderer.maxParticleSize = .15f;
            particles.Play();
        }

        public void Register(CityChunkKey owner, Vector3 position, float scale, uint seed)
        {
            if (particles == null) return;
            sites.Add(new Site { Owner = owner, Position = position, Scale = Mathf.Clamp(scale, .6f, 1.5f), Random = new System.Random((int)seed) });
            selectionClock = 0;
        }
        public void Unregister(CityChunkKey owner)
        {
            sites.RemoveAll(s => s.Owner.Equals(owner));
            for (int i = 0; i < active.Length; i++) active[i] = null;
            activeCount = 0; selectionClock = 0;
        }
        public void Tick(Vector3 observer, float deltaTime)
        {
            if (particles == null || deltaTime <= 0) return;
            float dt = Mathf.Clamp(deltaTime, 0, .1f);
            selectionClock -= dt;
            if (selectionClock <= 0) { Select(observer); selectionClock = .25f; }
            emissionClock += dt;
            if (emissionClock < .125f) return;
            emissionClock -= .125f; tick++;
            for (int i = 0; i < activeCount; i++)
            {
                Emit(active[i], false);
                if (tick % 4 == 0) Emit(active[i], true);
            }
        }
        void Select(Vector3 observer)
        {
            activeCount = 0;
            int limit = Mathf.Clamp(settings.maxActiveFires, 1, active.Length);
            float range = Mathf.Clamp(settings.visibleDistance, 20, 55), rangeSquared = range * range;
            foreach (var site in sites)
            {
                float dx = site.Position.x - observer.x, dz = site.Position.z - observer.z, distance = dx * dx + dz * dz;
                if (distance > rangeSquared) continue;
                int slot = activeCount;
                while (slot > 0 && distance < distances[slot - 1]) slot--;
                if (slot >= limit) continue;
                for (int j = System.Math.Min(activeCount, limit - 1); j > slot; j--)
                { active[j] = active[j - 1]; distances[j] = distances[j - 1]; }
                active[slot] = site; distances[slot] = distance;
                if (activeCount < limit) activeCount++;
            }
            for (int i = activeCount; i < active.Length; i++) active[i] = null;
        }
        static float Range(Site site, float min, float max) { return min + (max - min) * (float)site.Random.NextDouble(); }
        void Emit(Site site, bool smoke)
        {
            float scale = site.Scale, width = Range(site, smoke ? .65f : .26f, smoke ? .95f : .45f) * scale;
            float tone = Range(site, .20f, .31f);
            var p = new ParticleSystem.EmitParams
            {
                position = site.Position + new Vector3(Range(site, -.22f, .22f) * scale, smoke ? .38f * scale : .10f, Range(site, -.22f, .22f) * scale),
                velocity = new Vector3(Range(site, .02f, .16f), Range(site, smoke ? .65f : .85f, smoke ? .95f : 1.35f) * scale, Range(site, -.08f, .10f)),
                startLifetime = Range(site, smoke ? 1.8f : .5f, smoke ? 2.4f : .85f),
                startSize3D = new Vector3(width, width * (smoke ? 1 : 2), width),
                startColor = smoke ? new Color(tone, tone, tone, .42f) : new Color(1, Range(site, .25f, .78f), .045f, .95f),
                rotation = Range(site, smoke ? -25 : -12, smoke ? 25 : 12)
            };
            particles.Emit(p, 1);
        }
    }
}
