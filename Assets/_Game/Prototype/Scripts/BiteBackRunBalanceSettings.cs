using UnityEngine;

namespace BiteBack.Prototype
{
    [CreateAssetMenu(menuName = "Bite Back/Run Balance")]
    public sealed class BiteBackRunBalanceSettings : ScriptableObject
    {
        [SerializeField, HideInInspector] int hordeTimingVersion;
        [Header("Krótsza pogoń i rosnący czas hord (sekundy)")]
        [Range(0, 30)] public float initialSpawnDelay = 3;
        [Min(0)] public float firstHordeAt = 45;
        [Tooltip("Bazowy czas zwykłej pogoni. Po pierwszej hordzie jest już pomniejszony o jedną redukcję.")]
        [Min(0)] public float timeBetweenHordes = 45;
        [Tooltip("O ile sekund skraca się pogoń po każdej ukończonej hordzie. Zero wyłącza skracanie.")]
        [Min(0)] public float timeBetweenHordesDecrease = 5;
        [Tooltip("Minimalny czas pogoni między hordami. Nie przekracza bazowego czasu pogoni.")]
        [Min(0)] public float minimumTimeBetweenHordes = 20;
        [Tooltip("Długość pierwszej hordy.")]
        [Min(1)] public float hordeDuration = 15;
        [Tooltip("O ile sekund wydłuża się każda kolejna horda.")]
        [Min(0)] public float hordeDurationIncrease = 5;
        [Header("Napływ przeciwników")]
        [Range(.25f, 1)] public float hordeIntervalMultiplier = .65f;
        [Range(0, 12)] public int extraHordeZombies = 4;
        [Range(1, 4)] public int hordeBatchSize = 2;
        [Header("Wpływ najdalszej odległości od startu")]
        [Tooltip("Metry przyspieszają krzywą trudności, ale nie zegar hord.")]
        [Range(0, 2)] public float distanceSecondsPerMeter = .4f;
        [Range(0, 120)] public float maxDistanceBonusSeconds = 25;
        [Header("Krzywa trudności — wartości pomiędzy etapami są interpolowane")]
        public BiteBackDifficultyStage[] stages = BiteBackRunBalance.DefaultStages();

        public bool NeedsHordeTimingUpgrade { get { return hordeTimingVersion < 3; } }

        public bool UpgradeHordeTiming()
        {
            if (!NeedsHordeTimingUpgrade) return false;
            // Upgrade only newly introduced fields; preserve settings from the previous patch.
            if (hordeTimingVersion < 2)
            {
                timeBetweenHordes = 45;
                hordeDurationIncrease = 5;
            }
            timeBetweenHordesDecrease = 5;
            minimumTimeBetweenHordes = 20;
            hordeTimingVersion = 3;
            return true;
        }

        public BiteBackRunBalance CreateBalance()
        {
            return new BiteBackRunBalance
            {
                initialSpawnDelay = initialSpawnDelay, firstHordeAt = firstHordeAt,
                // Legacy assets also work at runtime before the editor migration has been saved.
                timeBetweenHordes = hordeTimingVersion < 2 ? 45 : timeBetweenHordes,
                timeBetweenHordesDecrease = hordeTimingVersion < 3 ? 5 : timeBetweenHordesDecrease,
                minimumTimeBetweenHordes = hordeTimingVersion < 3 ? 20 : minimumTimeBetweenHordes,
                hordeDuration = hordeDuration,
                hordeDurationIncrease = hordeTimingVersion < 2 ? 5 : hordeDurationIncrease,
                hordeIntervalMultiplier = hordeIntervalMultiplier,
                extraHordeZombies = extraHordeZombies, hordeBatchSize = hordeBatchSize,
                distanceSecondsPerMeter = distanceSecondsPerMeter,
                maxDistanceBonusSeconds = maxDistanceBonusSeconds, stages = stages
            };
        }
    }
}
