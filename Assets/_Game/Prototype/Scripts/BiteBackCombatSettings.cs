using UnityEngine;

namespace BiteBack.Prototype
{
    [CreateAssetMenu(menuName = "Bite Back/Combat Settings", fileName = "BiteBackCombatSettings")]
    public sealed class BiteBackCombatSettings : ScriptableObject
    {
        [Header("Dźwięki walki")]
        public AudioClip pistolShot;
        public AudioClip shotgunShot;
        public AudioClip rifleShot;
        public AudioClip reloadStart;
        public AudioClip reloadReady;
        public AudioClip zombieHit;
        public AudioClip surfaceHit;
        public AudioClip zombieDeath;
        public AudioClip playerHurt;
        public AudioClip grenadeThrow;
        public AudioClip explosion;
        public AudioClip pickup;
        [Header("Głośność — dodatkowo działa suwak w menu")]
        [Range(0, 1)] public float soundVolume = .75f;
        [Range(4, 24)] public int maxVoices = 12;
        [Range(12, 50)] public float audibleDistance = 28;
        [Header("Efekty")]
        public bool effectsEnabled = true;
        public Material particleMaterial;
        public Material ringMaterial;
        public Material hitFlashMaterial;
        [Range(64, 256)] public int maxParticles = 160;
        [Range(.5f, 2)] public float effectScale = 1;
        [Range(.03f, .15f)] public float hitFlashSeconds = .075f;
    }
}
