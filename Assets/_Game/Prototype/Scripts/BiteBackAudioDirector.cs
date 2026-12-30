using UnityEngine;

namespace BiteBack.Prototype
{
    // Four persistent sources. No allocations or new sources during combat.
    // Music and result cues use unscaled time; ads/focus suspend every layer.
    public sealed class BiteBackAudioDirector : MonoBehaviour
    {
        const string Root = "BiteBackAudio/";
        BiteBackGame game;
        AudioSource menu, gameplay, cue, groan;
        AudioSource[] sources;
        readonly bool[] resume = new bool[4];
        AudioClip defeat, horde, zombie;
        float menuGain, gameGain, resultDelay, nextGroan, groanGain;
        bool focused = true, appPaused, suspended, cueIsMusic;
        PrototypeState previousState;
        readonly System.Random random = new System.Random(81427);

        public void Initialize(BiteBackGame owner)
        {
            game = owner;
            menu = Source("Menu score", true, 96);
            gameplay = Source("Gameplay score", true, 96);
            cue = Source("Round cue", false, 24);
            groan = Source("Nearby zombie", false, 180);
            sources = new[] { menu, gameplay, cue, groan };
            menu.clip = Resources.Load<AudioClip>(Root + "MenuLoop");
            gameplay.clip = Resources.Load<AudioClip>(Root + "GameplayLoop");
            defeat = Resources.Load<AudioClip>(Root + "Defeat");
            horde = Resources.Load<AudioClip>(Root + "HordeWarning");
            zombie = Resources.Load<AudioClip>(Root + "ZombieGroan");
            previousState = game.State;
            if (menu.clip == null || gameplay.clip == null || defeat == null || horde == null || zombie == null)
                Debug.LogWarning("Bite Back: brakuje plików audio 0.10.0. Wgraj cały folder Assets z aktualizacji.");
        }

        AudioSource Source(string name, bool loop, int priority)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = loop;
            source.spatialBlend = 0; source.dopplerLevel = 0;
            source.ignoreListenerPause = false; source.ignoreListenerVolume = false;
            source.priority = priority; source.volume = 0;
            return source;
        }

        bool Blocked
        {
            get { return !focused || appPaused || AudioListener.pause || game == null ||
                game.IsTransitioning || (game.Ads != null && game.Ads.IsShowing) ||
                (game.Store != null && game.Store.CheckoutOpen); }
        }

        public void RoundStarted()
        {
            if (sources == null) return;
            resultDelay = 0; nextGroan = 4;
            cue.Stop(); groan.Stop(); gameplay.Stop(); gameGain = 0;
            resume[1] = resume[2] = resume[3] = false;
        }

        public void RoundEnded(bool died)
        {
            if (sources == null) return;
            groan.Stop(); cue.Stop(); resume[2] = resume[3] = false;
            // End the action score immediately so the defeat cue can be heard.
            gameplay.Stop(); gameGain = 0;
            resultDelay = died && defeat != null ? defeat.length + .35f : .4f;
            if (died) PlayCue(defeat, true);
        }

        public void HordeStarted() { PlayCue(horde, false); }

        void PlayCue(AudioClip clip, bool music)
        {
            if (cue == null || clip == null || Blocked) return;
            cue.Stop(); cue.clip = clip; cueIsMusic = music;
            cue.volume = (music ? .6f * game.Preferences.MusicVolume : .55f * game.Preferences.EffectsVolume);
            cue.Play();
        }

        void Update()
        {
            if (sources == null) return;
            SetSuspended(Blocked);
            if (suspended) return;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0, .1f);
            if (game.State == PrototypeState.Menu && previousState != PrototypeState.Menu)
            {
                cue.Stop(); groan.Stop(); resultDelay = 0;
            }
            previousState = game.State;
            if (game.State == PrototypeState.Results) resultDelay = Mathf.Max(0, resultDelay - dt);
            float menuTarget = game.State == PrototypeState.Menu ? .38f :
                game.State == PrototypeState.Results && resultDelay <= 0 ? .22f : 0;
            float gameTarget = game.State == PrototypeState.Playing ? .32f :
                game.State == PrototypeState.Paused ? .10f : 0;
            Fade(menu, ref menuGain, menuTarget, dt);
            Fade(gameplay, ref gameGain, gameTarget, dt);
            cue.volume = cueIsMusic ? .6f * game.Preferences.MusicVolume : .55f * game.Preferences.EffectsVolume;
            UpdateGroan(dt);
        }

        void Fade(AudioSource source, ref float gain, float target, float dt)
        {
            gain = Mathf.MoveTowards(gain, target, dt * .34f);
            source.volume = gain * game.Preferences.MusicVolume;
            if (source.clip == null) return;
            if (target > 0 && !source.isPlaying) source.Play();
            else if (target == 0 && gain <= 0 && source.isPlaying) source.Stop();
        }

        void UpdateGroan(float dt)
        {
            if (!game.IsPlaying || game.Player == null || game.Preferences.EffectsVolume <= 0)
            { groan.Stop(); return; }
            groan.volume = groanGain * game.Preferences.EffectsVolume;
            nextGroan -= dt;
            if (nextGroan > 0 || zombie == null) return;
            nextGroan = 4.5f + (float)random.NextDouble() * 3.5f;
            var enemies = game.Zombies;
            if (enemies == null) return;
            Vector3 relative = Vector3.zero;
            float nearest = 14 * 14;
            bool found = false;
            foreach (var enemy in enemies)
            {
                if (enemy == null || !enemy.IsAlive) continue;
                var delta = enemy.transform.position - game.Player.transform.position;
                float distance = delta.sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance; relative = delta; found = true;
            }
            if (!found) return;
            groan.clip = zombie;
            groan.pitch = .92f + (float)random.NextDouble() * .16f;
            groanGain = .27f * (1 - Mathf.Sqrt(nearest) / 18);
            groan.volume = groanGain * game.Preferences.EffectsVolume;
            groan.panStereo = game.sceneCamera == null ? 0 :
                Mathf.Clamp(Vector3.Dot(relative, game.sceneCamera.transform.right) / 14, -.6f, .6f);
            groan.Play();
        }

        void SetSuspended(bool value)
        {
            if (sources == null || suspended == value) return;
            suspended = value;
            for (int i = 0; i < sources.Length; i++)
            {
                if (value) { resume[i] = sources[i].isPlaying; if (resume[i]) sources[i].Pause(); }
                else { if (resume[i]) sources[i].UnPause(); resume[i] = false; }
            }
        }
        void OnApplicationFocus(bool value) { focused = value; if (!value) SetSuspended(true); }
        void OnApplicationPause(bool value) { appPaused = value; if (value) SetSuspended(true); }
        void OnDisable()
        {
            if (sources == null) return;
            for (int i = 0; i < sources.Length; i++) { sources[i].Stop(); resume[i] = false; }
            suspended = false; menuGain = gameGain = 0;
        }
    }
}
