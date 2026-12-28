using UnityEngine;

namespace BiteBack.Prototype
{
    [CreateAssetMenu(menuName = "Bite Back/Bridge Settings")]
    public sealed class BiteBackBridgeSettings : ScriptableObject
    {
        public bool enabledInGame = true;
        [Tooltip("Distance between parallel canals, in 60-metre districts. Applied on the next run.")]
        [Range(4, 10)] public int canalSpacing = 5;
        [Tooltip("Percentage of bridges with angled wrecks. Requires configured car models.")]
        [Range(0, 100)] public int wreckPercent = 55;
        public CityCanalOptions Options { get { return new CityCanalOptions(enabledInGame, canalSpacing, wreckPercent); } }
    }
}
