using UnityEngine;

namespace BiteBack.Prototype
{
    public sealed class BiteBackImportedAnimationSettings : ScriptableObject
    {
        public const string ResourceName = "BiteBackImportedAnimationSettings";

        [Header("Porównanie animacji (od następnej akcji)")]
        public bool playerReload = true;
        [Tooltip("Domyślnie wyłączone: zombie używa poprzedniego ataku kodowego.")]
        public bool zombieAttack = false;
        [Tooltip("Klatka kontaktu dłoni w klipie ataku, jako część długości klipu. Nie zmienia momentu obrażeń.")]
        [Range(.05f, .95f)] public float zombieContactTime = .275f;

        [Header("Chód zombie")]
        [Tooltip("Prędkość ruchu w m/s odpowiadająca tempu klipu 1x. Większa wartość spowalnia kroki, bez zmiany prędkości przeciwnika.")]
        [Range(.5f, 3f)] public float zombieWalkReferenceSpeed = 1;
        [HideInInspector] public int walkingSetupVersion;

        [Header("Kontrolery animacji — Bite Back > Assets > Rebuild Imported Animations")]
        public RuntimeAnimatorController sourceController;
        public RuntimeAnimatorController playerController;
        public RuntimeAnimatorController zombieController;
    }
}
