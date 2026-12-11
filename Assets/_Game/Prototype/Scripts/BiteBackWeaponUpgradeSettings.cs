using UnityEngine;

namespace BiteBack.Prototype
{
    [CreateAssetMenu(menuName = "Bite Back/Weapon Upgrades")]
    public sealed class BiteBackWeaponUpgradeSettings : ScriptableObject
    {
        [SerializeField, HideInInspector] int economyVersion;
        [Header("Efekt każdego z 5 poziomów — względem wartości bazowej")]
        [Range(0, .25f)] public float damageBonusPerLevel = .1f;
        [Range(0, .1f)] public float reloadReductionPerLevel = .03f;
        [Header("Koszty poziomów 1–5 w dolarach z gry")]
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
                blasterCosts = BiteBackUpgradeEconomy.EffectiveCosts(blasterCosts, 0, economyVersion),
                shotgunCosts = BiteBackUpgradeEconomy.EffectiveCosts(shotgunCosts, 1, economyVersion),
                rifleCosts = BiteBackUpgradeEconomy.EffectiveCosts(rifleCosts, 2, economyVersion) };
        }
    }
}
