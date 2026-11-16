using System;
using UnityEngine;

namespace BiteBack.Prototype
{
    [Serializable]
    public sealed class BuildingVisual
    {
        public GameObject model;
        public Material material;
    }

    [Serializable]
    public sealed class WeaponSpec
    {
        public string title = "Blaster";
        public GameObject model;
        public float damage = 28;
        public float shotsPerSecond = 4;
        public int pellets = 1;
        public float spread = 1.5f;
        public int magazine = 12;
        public float reloadSeconds = 1.2f;
        public int price;
    }

    [CreateAssetMenu(menuName = "Bite Back/Prototype Settings")]
    public sealed class BiteBackSettings : ScriptableObject
    {
        [Header("Postacie i animacja")]
        public GameObject characterModel;
        public Avatar characterAvatar;
        public RuntimeAnimatorController characterAnimator;
        public Material playerMaterial;
        public Material zombieMaterial;
        public float characterYaw;
        [Header("Miasto")]
        public BuildingVisual[] buildings = new BuildingVisual[0];
        public Material groundMaterial;
        public Material wallMaterial;
        [Header("Drogi Kenney")]
        public GameObject roadStraight;
        public GameObject roadCrossroad;
        public GameObject roadEnd;
        public Material roadMaterial;
        public Material pavementMaterial;
        [Header("Bronie")]
        public WeaponSpec[] weapons = new WeaponSpec[3];
        public Material weaponMaterial;
        public Vector3 weaponRotation = Vector3.zero;
        public Material tracerMaterial;
        public Material healMaterial;
        public Material boostMaterial;
        public Material grenadeMaterial;
        [Header("Balans prototypu")]
        [Range(3, 10)] public float playerSpeed = 6;
        [Range(10, 40)] public int maxZombies = 28;
        [Range(8, 16)] public float cameraSize = 11;
        [Tooltip("0 = inna mapa przy kazdym rozpoczeciu rundy.")]
        public int fixedSeed;
    }
}
