using UnityEngine;

namespace BiteBack.Prototype
{
    [CreateAssetMenu(menuName = "Bite Back/Run Balance")]
    public sealed class BiteBackRunBalanceSettings : ScriptableObject
    {
        [SerializeField, HideInInspector] int hordeTimingVersion;
        [SerializeField, HideInInspector] int difficultyCurveVersion;
        [Header("Krótsza pogoń i rosnący czas hord (sekundy)")]
        [Range(0, 30)] public float initialSpawnDelay = 3;
        [Min(0)] public float firstHordeAt = 30;
        [Tooltip("Bazowy czas zwykłej pogoni. Po pierwszej hordzie jest już pomniejszony o jedną redukcję.")]
        [Min(0)] public float timeBetweenHordes = 30;
        [Tooltip("O ile sekund skraca się pogoń po każdej ukończonej hordzie. Zero wyłącza skracanie.")]
        [Min(0)] public float timeBetweenHordesDecrease = 5;
        [Tooltip("Minimalny czas pogoni między hordami. Nie przekracza bazowego czasu pogoni.")]
        [Min(0)] public float minimumTimeBetweenHordes = 10;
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
        [Header("Dalszy wzrost po ostatnim etapie krzywej")]
        [Tooltip("Przyrost bazowego HP na minutę po ostatnim etapie, względem jego HP. 0.04 = +4%. Zero wyłącza dalszy wzrost.")]
        [Range(0, .5f)] public float lateHealthGrowthPerMinute = .04f;
        [Tooltip("Tempo napływu = końcowe tempo × (1 + ta wartość × minuty po ostatnim etapie). Limit żywych zombie pozostaje bez zmian.")]
        [Range(0, .2f)] public float lateSpawnGrowthPerMinute = .02f;
        [Header("Narastający napływ z kierunku ruchu — zawsze poza ekranem")]
        [Min(0)] public float forwardBiasStartSeconds = 120;
        [Min(0)] public float forwardBiasFullSeconds = 480;
        [Tooltip("Maksymalna szansa preferowania miejsca przed graczem. Brak wolnego miejsca pozwala na zwykłe pojawienie z innego kierunku.")]
        [Range(0, .75f)] public float forwardSpawnChance = .6f;

        public bool NeedsHordeTimingUpgrade { get { return hordeTimingVersion < 4; } }
        public bool NeedsDifficultyUpgrade { get { return difficultyCurveVersion < 1; } }

        public bool UpgradeDifficulty()
        {
            if (!NeedsDifficultyUpgrade) return false;
            stages = BiteBackRunBalance.EffectiveStages(stages, difficultyCurveVersion);
            difficultyCurveVersion = 1;
            return true;
        }

        public bool UpgradeHordeTiming()
        {
            if (!NeedsHordeTimingUpgrade) return false;
            // Apply the requested 30 -> 10 second pacing once. Preserve combat stages and growing duration.
            if (hordeTimingVersion < 2) hordeDurationIncrease = 5;
            firstHordeAt = 30;
            timeBetweenHordes = 30;
            timeBetweenHordesDecrease = 5;
            minimumTimeBetweenHordes = 10;
            hordeTimingVersion = 4;
            return true;
        }

        public BiteBackRunBalance CreateBalance()
        {
            return new BiteBackRunBalance
            {
                initialSpawnDelay = initialSpawnDelay,
                // Legacy assets also work at runtime before the editor migration has been saved.
                firstHordeAt = NeedsHordeTimingUpgrade ? 30 : firstHordeAt,
                timeBetweenHordes = NeedsHordeTimingUpgrade ? 30 : timeBetweenHordes,
                timeBetweenHordesDecrease = NeedsHordeTimingUpgrade ? 5 : timeBetweenHordesDecrease,
                minimumTimeBetweenHordes = NeedsHordeTimingUpgrade ? 10 : minimumTimeBetweenHordes,
                hordeDuration = hordeDuration,
                hordeDurationIncrease = hordeTimingVersion < 2 ? 5 : hordeDurationIncrease,
                hordeIntervalMultiplier = hordeIntervalMultiplier,
                extraHordeZombies = extraHordeZombies, hordeBatchSize = hordeBatchSize,
                distanceSecondsPerMeter = distanceSecondsPerMeter,
                maxDistanceBonusSeconds = maxDistanceBonusSeconds,
                stages = BiteBackRunBalance.EffectiveStages(stages, difficultyCurveVersion),
                lateHealthGrowthPerMinute = lateHealthGrowthPerMinute, lateSpawnGrowthPerMinute = lateSpawnGrowthPerMinute,
                forwardBiasStartSeconds = forwardBiasStartSeconds, forwardBiasFullSeconds = forwardBiasFullSeconds,
                forwardSpawnChance = forwardSpawnChance
            };
        }
    }
}
