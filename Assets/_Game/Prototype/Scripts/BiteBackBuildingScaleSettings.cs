using System;
using UnityEngine;

namespace BiteBack.Prototype
{
    [Serializable]
    public sealed class BiteBackBuildingScaleProfile
    {
        public GameObject model;
        [Tooltip("Full height measured in the original model, including its roof and details.")]
        [Min(.01f)] public float sourceModelHeight = 1;
        [Tooltip("Entrance height in the same source units. Existing Kenney entrances use 0.27.")]
        [Min(.01f)] public float sourceDoorHeight = .27f;
    }

    [CreateAssetMenu(menuName = "Bite Back/Building Scale Settings")]
    public sealed class BiteBackBuildingScaleSettings : ScriptableObject
    {
        public const float DefaultBuildingHeight = 5.5f;
        [Tooltip("Door height relative to the 1.65 m character. The whole model scales uniformly and shrinks only if the block is too small.")]
        [Range(1.8f, 3)] public float doorwayHeight = 2.2f;
        [Tooltip("Used only for missing models or models without a scale profile.")]
        [Range(2.5f, 20)] public float fallbackBuildingHeight = DefaultBuildingHeight;
        public BiteBackBuildingScaleProfile[] profiles = new BiteBackBuildingScaleProfile[0];

        public float HeightFor(GameObject model)
        {
            float fallback = Finite(fallbackBuildingHeight)
                ? Mathf.Clamp(fallbackBuildingHeight, 2.5f, 20) : DefaultBuildingHeight;
            if (model == null || profiles == null) return fallback;
            foreach (var profile in profiles)
            {
                // References distinguish identically named commercial and industrial FBX files.
                if (profile == null || profile.model != model) continue;
                if (!Finite(profile.sourceModelHeight) || !Finite(profile.sourceDoorHeight) ||
                    profile.sourceDoorHeight <= 0 || profile.sourceModelHeight < profile.sourceDoorHeight)
                    return fallback;
                float door = Finite(doorwayHeight) ? Mathf.Clamp(doorwayHeight, 1.8f, 3) : 2.2f;
                float height = profile.sourceModelHeight / profile.sourceDoorHeight * door;
                return Finite(height) ? Mathf.Clamp(height, door, 30) : fallback;
            }
            return fallback;
        }

        static bool Finite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
    }
}
