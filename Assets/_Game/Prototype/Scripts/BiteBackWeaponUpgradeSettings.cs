using UnityEngine;

namespace BiteBack.Prototype
{
    [CreateAssetMenu(menuName = "Bite Back/Weapon Upgrades")]
    public sealed class BiteBackWeaponUpgradeSettings : ScriptableObject
    {
        [Header("Efekt każdego z 5 poziomów — względem wartości bazowej")]
        [Range(0, .25f)] public float damageBonusPerLevel = .1f;
        [Range(0, .1f)] public float reloadReductionPerLevel = .03f;
        [Header("Koszty poziomów 1–5 w dolarach z gry")]
        public int[] blasterCosts = { 5, 10, 20, 35, 55 };
        public int[] shotgunCosts = { 8, 16, 30, 50, 80 };
        public int[] rifleCosts = { 12, 24, 45, 75, 120 };

        public BiteBackWeaponUpgradeConfig CreateConfig()
        {
            return new BiteBackWeaponUpgradeConfig { damageBonusPerLevel = damageBonusPerLevel,
                reloadReductionPerLevel = reloadReductionPerLevel,
                blasterCosts = blasterCosts, shotgunCosts = shotgunCosts, rifleCosts = rifleCosts };
        }
    }
}
