using UnityEngine;

namespace BiteBack.Prototype
{
    [CreateAssetMenu(menuName = "Bite Back/City Settings")]
    public sealed class BiteBackCitySettings : ScriptableObject
    {
        [Header("Streaming")]
        [Tooltip("Maximum plots instantiated each frame while streaming distant districts.")]
        [Range(1, 4)] public int plotsPerFrame = 1;
        [Header("Vegetation")]
        public GameObject treeModel;
        public Material treeMaterial;
        [Header("Dead-end fences")]
        public GameObject woodenFenceModel;
        public Material woodenFenceMaterial;
        public GameObject metalFenceModel;
        public Material metalFenceMaterial;
    }
}
