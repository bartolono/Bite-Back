using UnityEngine;

namespace BiteBack.Prototype
{
    public enum BiteBackFireMode { Manual = 0, Automatic = 1 }

    public sealed class BiteBackPreferences
    {
        const string VolumeKey = "BiteBack.Options.Volume.v1";
        const string FrameRateKey = "BiteBack.Options.FPS.v1";
        const string FireModeKey = "BiteBack.Options.FireMode.v1";
        const string LanguageKey = "BiteBack.Options.Language.v1";
        public float Volume { get; private set; }
        public int FrameRate { get; private set; }
        public BiteBackFireMode FireMode { get; private set; }
        public bool AutomaticFire { get { return FireMode == BiteBackFireMode.Automatic; } }

        public void Load()
        {
            SetLanguage((BiteBackLanguage)PlayerPrefs.GetInt(LanguageKey,
                Application.systemLanguage == SystemLanguage.Polish ? 0 : 1));
            float volume = PlayerPrefs.GetFloat(VolumeKey, 1);
            SetVolume(float.IsNaN(volume) || float.IsInfinity(volume) ? 1 : volume);
            SetFrameRate(PlayerPrefs.GetInt(FrameRateKey, 60));
            SetFireMode((BiteBackFireMode)PlayerPrefs.GetInt(FireModeKey, (int)BiteBackFireMode.Manual));
        }

        public void SetVolume(float value)
        {
            Volume = Mathf.Clamp01(value);
            AudioListener.volume = Volume;
            PlayerPrefs.SetFloat(VolumeKey, Volume);
        }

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
