using UnityEngine;

namespace BiteBack.Prototype
{
    [CreateAssetMenu(menuName = "Bite Back/Zombie Types")]
    public sealed class BiteBackZombieTypesSettings : ScriptableObject
    {
        [SerializeField, HideInInspector] int limitGrowthVersion;
        [SerializeField, HideInInspector] int statGrowthVersion;
        public bool specialZombiesEnabled = true;
        [Header("Odblokowanie po rozpoczęciu hordy")]
        [Min(1)] public int runnerFromHorde = 2;
        [Min(1)] public int bruteFromHorde = 3;
        [Header("Udział w nowych przeciwnikach, po pierwszym gwarantowanym pojawieniu")]
        [Range(0, 1)] public float runnerChance = .2f;
        [Range(0, 1)] public float bruteChance = .12f;
        [Range(0, .25f)] public float hordeChanceBonus = .05f;
        [Header("Początkowe limity żywych zombie przy odblokowaniu typu")]
        [Range(0, 40)] public int maxRunners = 6;
        [Range(0, 40)] public int maxBrutes = 3;
        [Header("Przyrost limitu na kolejną hordę oraz maksimum")]
        [Range(0, 10)] public int runnerLimitIncreasePerHorde = 1;
        [Range(0, 40)] public int runnerLimitCeiling = 12;
        [Range(0, 10)] public int bruteLimitIncreasePerHorde = 1;
        [Range(0, 40)] public int bruteLimitCeiling = 6;
        [Header("Dodatkowe HP wszystkich nowo pojawiających się zombie")]
        [Tooltip("Przyrost za każdą hordę po pierwszej, względem HP wynikającego z bieżącego balansu. 0.08 = +8% na hordę.")]
        [Range(0, .5f)] public float healthIncreasePerHorde = .08f;
        [Tooltip("Limit dodatkowego mnożnika HP. Bazowa krzywa czasu i dystansu oraz mnożniki typu nadal obowiązują.")]
        [Range(1, 10)] public float healthMultiplierCeiling = 3;
        [Header("Dodatkowa prędkość biegaczy po hordzie odblokowania")]
        [Tooltip("Jednostki/s dodawane za każdą kolejną rozpoczętą hordę po odblokowaniu biegacza.")]
        [Range(0, 1)] public float runnerSpeedIncreasePerHorde = .12f;
        [Tooltip("Maksymalna końcowa prędkość biegacza, po wszystkich mnożnikach i przyrostach.")]
        [Range(.1f, 5.5f)] public float runnerSpeedCeiling = 4.8f;
        [Header("Mnożniki bieżących statystyk z balansu rundy")]
        public BiteBackZombieModifiers runner = BiteBackZombieModifiers.Runner();
        public BiteBackZombieModifiers brute = BiteBackZombieModifiers.Brute();

        public bool NeedsLimitGrowthUpgrade { get { return limitGrowthVersion < 1; } }
        public bool NeedsStatGrowthUpgrade { get { return statGrowthVersion < 1; } }

        public bool UpgradeStatGrowth()
        {
            if (!NeedsStatGrowthUpgrade) return false;
            healthIncreasePerHorde = .08f;
            healthMultiplierCeiling = 3;
            runnerSpeedIncreasePerHorde = .12f;
            runnerSpeedCeiling = 4.8f;
            statGrowthVersion = 1;
            return true;
        }

        public bool UpgradeLimitGrowth()
        {
            if (!NeedsLimitGrowthUpgrade) return false;
            // Initialize only the new fields; retain custom starting limits, chances and modifiers.
            runnerLimitIncreasePerHorde = 1;
            bruteLimitIncreasePerHorde = 1;
            runnerLimitCeiling = System.Math.Max(maxRunners, 12);
            bruteLimitCeiling = System.Math.Max(maxBrutes, 6);
            limitGrowthVersion = 1;
            return true;
        }

        public BiteBackZombieTypesConfig CreateConfig()
        {
            return new BiteBackZombieTypesConfig
            {
                specialZombiesEnabled = specialZombiesEnabled,
                runnerFromHorde = runnerFromHorde, bruteFromHorde = bruteFromHorde,
                runnerChance = runnerChance, bruteChance = bruteChance, hordeChanceBonus = hordeChanceBonus,
                maxRunners = maxRunners, maxBrutes = maxBrutes,
                // Old assets also receive growth at runtime before the editor upgrade is saved.
                runnerLimitIncreasePerHorde = NeedsLimitGrowthUpgrade ? 1 : runnerLimitIncreasePerHorde,
                bruteLimitIncreasePerHorde = NeedsLimitGrowthUpgrade ? 1 : bruteLimitIncreasePerHorde,
                runnerLimitCeiling = NeedsLimitGrowthUpgrade ? System.Math.Max(maxRunners, 12) : runnerLimitCeiling,
                bruteLimitCeiling = NeedsLimitGrowthUpgrade ? System.Math.Max(maxBrutes, 6) : bruteLimitCeiling,
                healthIncreasePerHorde = NeedsStatGrowthUpgrade ? .08f : healthIncreasePerHorde,
                healthMultiplierCeiling = NeedsStatGrowthUpgrade ? 3 : healthMultiplierCeiling,
                runnerSpeedIncreasePerHorde = NeedsStatGrowthUpgrade ? .12f : runnerSpeedIncreasePerHorde,
                runnerSpeedCeiling = NeedsStatGrowthUpgrade ? 4.8f : runnerSpeedCeiling,
                runner = runner, brute = brute
            };
        }
    }
}
