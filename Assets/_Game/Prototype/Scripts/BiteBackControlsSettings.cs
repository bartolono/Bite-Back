using UnityEngine;

namespace BiteBack.Prototype
{
    [CreateAssetMenu(menuName = "Bite Back/Controls And Menu Audio", fileName = "BiteBackControlsSettings")]
    public sealed class BiteBackControlsSettings : ScriptableObject
    {
        [Header("Automatyczne celowanie")]
        [Range(4, 32)] public float autoAimRange = 16;
        [Range(.06f, .5f)] public float targetScanInterval = .12f;
        [Header("Dźwięki interfejsu — dodatkowo działa suwak głośności gry")]
        public AudioClip click;
        public AudioClip back;
        public AudioClip confirm;
        public AudioClip error;
        [Range(0, 1)] public float menuVolume = .4f;
    }
}
