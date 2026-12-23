using System;
using UnityEngine;

namespace BiteBack.Prototype
{
    [Serializable]
    public sealed class CityVehicleVisual
    {
        public GameObject model;
        [Range(1, 2)] public float height = 1.5f;
    }
    [CreateAssetMenu(menuName = "Bite Back/Traffic Settings")]
    public sealed class BiteBackTrafficSettings : ScriptableObject
    {
        public bool enabledInGame = true;
        public Material material;
        public CityVehicleVisual[] vehicles = new CityVehicleVisual[0];
    }
}
