using UnityEngine;

namespace BiteBack.Prototype
{
    [CreateAssetMenu(menuName = "Bite Back/Weapon Upgrades")]
    public sealed class BiteBackWeaponUpgradeSettings : ScriptableObject
    {
        [SerializeField, HideInInspector] int economyVersion;
        [Header("Premie poziomów 1–5; kolejne poziomy dają malejące przyrosty")]
        [Range(0, .25f)] public float damageBonusPerLevel = .1f;
        [Range(0, .1f)] public float reloadReductionPerLevel = .03f;
        [Header("Wzrost kosztów od poziomu 6 — względem ceny poziomu 5")]
        [Tooltip("Cena = koszt poziomu 5 × (1 + A × n + B × n²), n = poziom - 5. Wynik zaokrąglany w górę do 5 dolarów.")]
        [Range(.05f, 1)] public float laterCostLinearGrowth = .2f;
        [Range(.005f, .2f)] public float laterCostQuadraticGrowth = .03f;
        [Header("Koszty pierwszych 5 poziomów; ulepszanie trwa dalej")]
        public int[] blasterCosts = BiteBackUpgradeEconomy.DefaultCosts(0);
        public int[] shotgunCosts = BiteBackUpgradeEconomy.DefaultCosts(1);
        public int[] rifleCosts = BiteBackUpgradeEconomy.DefaultCosts(2);

        public bool UpgradeEconomy()
        {
            if (economyVersion >= BiteBackUpgradeEconomy.Version) return false;
            blasterCosts = BiteBackUpgradeEconomy.EffectiveCosts(blasterCosts, 0, economyVersion);
            shotgunCosts = BiteBackUpgradeEconomy.EffectiveCosts(shotgunCosts, 1, economyVersion);
            rifleCosts = BiteBackUpgradeEconomy.EffectiveCosts(rifleCosts, 2, economyVersion);
            economyVersion = BiteBackUpgradeEconomy.Version;
            return true;
        }

        public BiteBackWeaponUpgradeConfig CreateConfig()
        {
            return new BiteBackWeaponUpgradeConfig { damageBonusPerLevel = damageBonusPerLevel,
                reloadReductionPerLevel = reloadReductionPerLevel,
                laterCostLinearGrowth = laterCostLinearGrowth, laterCostQuadraticGrowth = laterCostQuadraticGrowth,
                blasterCosts = BiteBackUpgradeEconomy.EffectiveCosts(blasterCosts, 0, economyVersion),
                shotgunCosts = BiteBackUpgradeEconomy.EffectiveCosts(shotgunCosts, 1, economyVersion),
                rifleCosts = BiteBackUpgradeEconomy.EffectiveCosts(rifleCosts, 2, economyVersion) };
        }
    }
}
