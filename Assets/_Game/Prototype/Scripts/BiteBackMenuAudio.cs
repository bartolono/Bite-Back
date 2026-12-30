using UnityEngine;

namespace BiteBack.Prototype
{
    public enum BiteBackUISound { Click, Back, Confirm, Error }

    // Lives on the UI root, so changing screens or clearing combat effects does not cut a click.
    // Combat pause stops its own sources; menu audio remains available in the pause menu.
    public sealed class BiteBackMenuAudio : MonoBehaviour
    {
        BiteBackGame game;
        BiteBackControlsSettings config;
        AudioSource source;
        float nextClick, nextPreview;

        public void Initialize(BiteBackGame owner)
        {
            game = owner;
            config = Resources.Load<BiteBackControlsSettings>("BiteBackControlsSettings");
            if (config == null)
            {
                Debug.LogWarning("Bite Back: brak BiteBackControlsSettings. Sprawdź kompletność Assets/_Game/Prototype/Resources oraz Bite Back > Settings > Controls and UI Audio.");
                return;
            }
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = false;
            source.spatialBlend = 0; source.dopplerLevel = 0;
            source.ignoreListenerPause = false; source.ignoreListenerVolume = false;
            source.priority = 48;
        }

        public void Play(BiteBackUISound sound = BiteBackUISound.Click)
        {
            if (source == null || config == null || AudioListener.pause || game.Ads.IsShowing ||
                game.IsTransitioning || config.menuVolume <= 0 || AudioListener.volume <= 0) return;
            // An error may replace the ordinary click from the same button press.
            if (sound != BiteBackUISound.Error && Time.unscaledTime < nextClick) return;
            AudioClip clip = sound == BiteBackUISound.Back ? config.back :
                sound == BiteBackUISound.Confirm ? config.confirm : sound == BiteBackUISound.Error ? config.error : config.click;
            if (clip == null) return;
            nextClick = Time.unscaledTime + .035f;
            source.Stop(); source.clip = clip; source.pitch = 1;
            source.volume = Mathf.Clamp01(config.menuVolume) * game.Preferences.EffectsVolume;
            source.Play();
        }

        public void PreviewVolume()
        {
            if (Time.unscaledTime < nextPreview) return;
            nextPreview = Time.unscaledTime + .12f;
            Play();
        }
        public void Stop() { if (source != null) source.Stop(); }
        void Update()
        {
            if (AudioListener.pause || (game != null && game.Ads != null && game.Ads.IsShowing)) Stop();
            if (source != null && config != null && game != null)
                source.volume = Mathf.Clamp01(config.menuVolume) * game.Preferences.EffectsVolume;
        }
        void OnApplicationPause(bool paused) { if (paused) Stop(); }
        void OnDisable() { Stop(); }
    }
}
