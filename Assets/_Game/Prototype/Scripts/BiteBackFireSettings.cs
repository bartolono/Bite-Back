using System;
using UnityEngine;

namespace BiteBack.Prototype
{
    [Serializable]
    public sealed class BiteBackRoofAnchor
    {
        public GameObject model;
        // Relative to the centred model's bottom; units are fractions of its height.
        public Vector3 normalizedPosition;
    }

    [CreateAssetMenu(menuName = "Bite Back/Fire Settings")]
    public sealed class BiteBackFireSettings : ScriptableObject
    {
        public bool enabledInGame = true;
        public Material particleMaterial;
        [Range(1, 16)] public int maxActiveFires = 12;
        [Range(20, 55)] public float visibleDistance = 42;
        [Range(0, 3)] public int roofFiresPerDistrict = 2;
        public BiteBackRoofAnchor[] roofs = new BiteBackRoofAnchor[0];

        public bool TryRoof(GameObject model, out Vector3 point)
        {
            if (roofs != null) foreach (var roof in roofs)
                if (roof != null && roof.model == model) { point = roof.normalizedPosition; return true; }
            point = Vector3.zero; return false;
        }
    }
}
