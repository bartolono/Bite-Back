using UnityEngine;

namespace BiteBack.Prototype
{
    public enum BiteBackFireMode { Manual = 0, Automatic = 1 }

    public sealed class BiteBackPreferences
    {
        const string AudioDefaultsKey = "BiteBack.Options.AudioDefaults.v2";
        const string MusicVolumeKey = "BiteBack.Options.MusicVolume.v1";
        const string EffectsVolumeKey = "BiteBack.Options.EffectsVolume.v1";
        const string VolumeKey = "BiteBack.Options.Volume.v1";
        const string FrameRateKey = "BiteBack.Options.FPS.v1";
        const string FireModeKey = "BiteBack.Options.FireMode.v1";
        const string LanguageKey = "BiteBack.Options.Language.v1";
        public float Volume { get; private set; }
        public float MusicVolume { get; private set; }
        public float EffectsVolume { get; private set; }
        public int FrameRate { get; private set; }
        public BiteBackFireMode FireMode { get; private set; }
        public bool AutomaticFire { get { return FireMode == BiteBackFireMode.Automatic; } }

        public void Load()
        {
            SetLanguage((BiteBackLanguage)PlayerPrefs.GetInt(LanguageKey,
                Application.systemLanguage == SystemLanguage.Polish ? 0 : 1));
            float volume = PlayerPrefs.GetFloat(VolumeKey, 1);
            SetVolume(float.IsNaN(volume) || float.IsInfinity(volume) ? 1 : volume);
            float music = PlayerPrefs.GetFloat(MusicVolumeKey, 1);
            // Migrate only the previous 65% default once; retain other saved choices.
            if (PlayerPrefs.GetInt(AudioDefaultsKey, 0) == 0 && System.Math.Abs(music - .65f) < .00001f) music = 1;
            SetMusicVolume(music);
            PlayerPrefs.SetInt(AudioDefaultsKey, 1);
            SetEffectsVolume(PlayerPrefs.GetFloat(EffectsVolumeKey, 1));
            SetFrameRate(PlayerPrefs.GetInt(FrameRateKey, 60));
            SetFireMode((BiteBackFireMode)PlayerPrefs.GetInt(FireModeKey, (int)BiteBackFireMode.Manual));
        }

        public void SetVolume(float value)
        {
            Volume = SafeVolume(value, 1);
            AudioListener.volume = Volume;
            PlayerPrefs.SetFloat(VolumeKey, Volume);
        }

        public void SetMusicVolume(float value)
        { MusicVolume = SafeVolume(value, 1); PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume); }

        public void SetEffectsVolume(float value)
        { EffectsVolume = SafeVolume(value, 1); PlayerPrefs.SetFloat(EffectsVolumeKey, EffectsVolume); }

        static float SafeVolume(float value, float fallback)
        { return float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp01(value); }

        public void SetFrameRate(int value)
        {
            FrameRate = value == 30 ? 30 : 60;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = FrameRate;
            PlayerPrefs.SetInt(FrameRateKey, FrameRate);
        }

        public void SetFireMode(BiteBackFireMode value)
        {
            FireMode = value == BiteBackFireMode.Automatic ? BiteBackFireMode.Automatic : BiteBackFireMode.Manual;
            PlayerPrefs.SetInt(FireModeKey, (int)FireMode);
        }

        public void Save() { PlayerPrefs.Save(); }
        public void SetLanguage(BiteBackLanguage language)
        {
            BiteBackText.Language = language == BiteBackLanguage.Polish ? BiteBackLanguage.Polish : BiteBackLanguage.English;
            PlayerPrefs.SetInt(LanguageKey, (int)BiteBackText.Language);
        }
    }
}
