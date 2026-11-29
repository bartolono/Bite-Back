using UnityEngine;

namespace BiteBack.Prototype
{
    public sealed class BiteBackPreferences
    {
        const string VolumeKey = "BiteBack.Options.Volume.v1";
        const string FrameRateKey = "BiteBack.Options.FPS.v1";
        public float Volume { get; private set; }
        public int FrameRate { get; private set; }

        public void Load()
        {
            float volume = PlayerPrefs.GetFloat(VolumeKey, 1);
            SetVolume(float.IsNaN(volume) || float.IsInfinity(volume) ? 1 : volume);
            SetFrameRate(PlayerPrefs.GetInt(FrameRateKey, 60));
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

        public void Save() { PlayerPrefs.Save(); }
    }
}
