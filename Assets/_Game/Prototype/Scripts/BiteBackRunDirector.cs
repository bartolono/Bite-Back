using System;
using System.Collections.Generic;

namespace BiteBack.Prototype
{
    public enum BiteBackRunPhase { Hunt, Horde }

    [Serializable]
    public sealed class BiteBackDifficultyStage
    {
        public float seconds;
        public float spawnInterval = 2.8f;
        public int maxAlive = 6;
        public float zombieHealth = 42;
        public float zombieSpeed = 1.7f;
        public int zombieDamage = 8;
        public float attackInterval = 1;

        public BiteBackDifficultyStage() { }
        public BiteBackDifficultyStage(float at, float interval, int alive, float health, float speed, int damage, float attack)
        { seconds = at; spawnInterval = interval; maxAlive = alive; zombieHealth = health; zombieSpeed = speed; zombieDamage = damage; attackInterval = attack; }
    }

    // Data-only configuration: usable in Unity and in standalone tests.
    public sealed class BiteBackRunBalance
    {
        public float initialSpawnDelay = 3;
        public float firstHordeAt = 30;
        public float timeBetweenHordes = 30;
        public float timeBetweenHordesDecrease = 5;
        public float minimumTimeBetweenHordes = 10;
        public float hordeDuration = 15;
        public float hordeDurationIncrease = 5;
        public float hordeIntervalMultiplier = .65f;
        public int extraHordeZombies = 4;
        public int hordeBatchSize = 2;
        public float distanceSecondsPerMeter = .4f;
        public float maxDistanceBonusSeconds = 25;
        public float lateHealthGrowthPerMinute = .04f;
        public float lateSpawnGrowthPerMinute = .02f;
        public float forwardBiasStartSeconds = 120;
        public float forwardBiasFullSeconds = 480;
        public float forwardSpawnChance = .6f;
        public BiteBackDifficultyStage[] stages = DefaultStages();

        public static BiteBackDifficultyStage[] DefaultStages()
        {
            return new[]
            {
                new BiteBackDifficultyStage(0,   2.8f, 6,  42, 1.7f,  8, 1f),
                new BiteBackDifficultyStage(45,  2.2f, 10, 48, 1.95f, 8, .95f),
                new BiteBackDifficultyStage(120, 1.5f, 16, 56, 2.4f, 10, .9f),
                new BiteBackDifficultyStage(240, .95f,24, 68, 2.85f,10, .85f),
                new BiteBackDifficultyStage(360, .75f,28, 80, 3.2f, 12, .8f),
                new BiteBackDifficultyStage(600, .6f, 28, 96, 3.6f, 14, .75f)
            };
        }

        // Migrate only the complete known prototype curve; retain custom stages and later edits.
        public static BiteBackDifficultyStage[] EffectiveStages(BiteBackDifficultyStage[] source, int version)
        {
            if (version >= 1 || source == null || source.Length != 6) return source;
            var old = new[] {
                new BiteBackDifficultyStage(0,2.8f,6,42,1.7f,8,1),
                new BiteBackDifficultyStage(45,2.2f,10,48,1.95f,8,.95f),
                new BiteBackDifficultyStage(120,1.65f,16,56,2.25f,10,.9f),
                new BiteBackDifficultyStage(240,1.15f,22,64,2.55f,10,.85f),
                new BiteBackDifficultyStage(360,.9f,28,72,2.8f,12,.8f),
                new BiteBackDifficultyStage(600,.7f,28,84,3.1f,12,.75f)
            };
            for (int i = 0; i < old.Length; i++)
            {
                var a = source[i]; var b = old[i];
                if (a == null || a.seconds != b.seconds || a.spawnInterval != b.spawnInterval || a.maxAlive != b.maxAlive ||
                    a.zombieHealth != b.zombieHealth || a.zombieSpeed != b.zombieSpeed || a.zombieDamage != b.zombieDamage ||
                    a.attackInterval != b.attackInterval) return source;
            }
            return DefaultStages();
        }
    }

    public struct BiteBackSpawnStats
    {
        public float Health, Speed, AttackInterval;
        public int Damage;
    }

    public struct BiteBackRunPacing
    {
        public BiteBackRunPhase Phase;
        public int Wave, MaxAlive, BatchSize;
        public float SpawnInterval, NextHordeIn, HuntDuration, HordeDuration, HordeRemaining, ForwardSpawnChance;
        public BiteBackSpawnStats Zombie;
    }

    public struct BiteBackSpawnPlan
    {
        public BiteBackRunPacing Pacing;
        public int Count;
    }

    // At most one bounded batch per Tick. No accumulated spawning debt after a pause or lag.
    // The configuration is copied and sanitized once; changing an asset cannot mutate an active run.
    public sealed class BiteBackRunDirector
    {
        readonly float initialDelay, firstHorde, betweenHordes, gapDecrease, minimumGap, horde, growth, hordeMultiplier;
        readonly float distanceFactor, maxDistanceBonus;
        readonly float lateHealthGrowth, lateSpawnGrowth, forwardStart, forwardFull, forwardChance;
        readonly int extraHorde, hordeBatch;
        readonly BiteBackDifficultyStage[] stages;
        double nextSpawn, lastTime;
        bool hasTicked;

        public BiteBackRunDirector(BiteBackRunBalance input)
        {
            var value = input ?? new BiteBackRunBalance();
            initialDelay = Clean(value.initialSpawnDelay, 0, 30, 3);
            firstHorde = Math.Max(initialDelay, Clean(value.firstHordeAt, 0, 3600, 30));
            betweenHordes = Clean(value.timeBetweenHordes, 0, 3600, 30);
            gapDecrease = Clean(value.timeBetweenHordesDecrease, 0, 600, 5);
            // A custom floor must not make a short or zero gap longer than its starting value.
            minimumGap = Clean(value.minimumTimeBetweenHordes, 0, betweenHordes, 10);
            horde = Clean(value.hordeDuration, 1, 3600, 15);
            growth = Clean(value.hordeDurationIncrease, 0, 600, 5);
            hordeMultiplier = Clean(value.hordeIntervalMultiplier, .25f, 1, .65f);
            extraHorde = Clamp(value.extraHordeZombies, 0, 12);
            hordeBatch = Clamp(value.hordeBatchSize, 1, 4);
            distanceFactor = Clean(value.distanceSecondsPerMeter, 0, 2, .4f);
            maxDistanceBonus = Clean(value.maxDistanceBonusSeconds, 0, 120, 25);
            lateHealthGrowth = Clean(value.lateHealthGrowthPerMinute, 0, .5f, .04f);
            lateSpawnGrowth = Clean(value.lateSpawnGrowthPerMinute, 0, .2f, .02f);
            forwardStart = Clean(value.forwardBiasStartSeconds, 0, 86400, 120);
            forwardFull = Math.Max(forwardStart + 1, Clean(value.forwardBiasFullSeconds, 0, 86400, 480));
            forwardChance = Clean(value.forwardSpawnChance, 0, .75f, .6f);
            stages = CopyStages(value.stages);
            Reset();
        }

        public void Reset() { nextSpawn = initialDelay; lastTime = 0; hasTicked = false; }

        public BiteBackSpawnPlan Tick(double seconds, double maxDistance, int alive, int capacity)
        {
            var plan = new BiteBackSpawnPlan { Pacing = Evaluate(seconds, maxDistance, capacity) };
            if (!Finite(seconds) || seconds < 0 || (hasTicked && seconds <= lastTime)) return plan;
            lastTime = seconds; hasTicked = true;
            if (seconds < nextSpawn) return plan;
            nextSpawn = seconds + plan.Pacing.SpawnInterval;
            int free = plan.Pacing.MaxAlive - Math.Max(0, alive);
            plan.Count = Math.Max(0, Math.Min(plan.Pacing.BatchSize, free));
            return plan;
        }

        public BiteBackRunPacing Evaluate(double seconds, double maxDistance, int capacity)
        {
            seconds = Finite(seconds) ? Math.Max(0, seconds) : 0;
            maxDistance = Finite(maxDistance) ? Math.Max(0, maxDistance) : 0;
            double age = seconds + Math.Min(maxDistance * distanceFactor, maxDistanceBonus);
            var lower = stages[0]; var upper = lower;
            for (int i = 1; i < stages.Length; i++)
            {
                upper = stages[i];
                if (age < upper.seconds) break;
                lower = upper;
            }
            float blend = upper.seconds > lower.seconds ? (float)Math.Max(0, Math.Min(1, (age - lower.seconds) / (upper.seconds - lower.seconds))) : 0;
            var result = new BiteBackRunPacing
            {
                Phase = BiteBackRunPhase.Hunt,
                Wave = 1,
                NextHordeIn = (float)Math.Max(0, firstHorde - seconds),
                HuntDuration = firstHorde,
                HordeDuration = horde,
                SpawnInterval = Lerp(lower.spawnInterval, upper.spawnInterval, blend),
                MaxAlive = Round(Lerp(lower.maxAlive, upper.maxAlive, blend)),
                BatchSize = 1,
                Zombie = new BiteBackSpawnStats
                {
                    Health = Lerp(lower.zombieHealth, upper.zombieHealth, blend),
                    Speed = Lerp(lower.zombieSpeed, upper.zombieSpeed, blend),
                    Damage = Round(Lerp(lower.zombieDamage, upper.zombieDamage, blend)),
                    AttackInterval = Lerp(lower.attackInterval, upper.attackInterval, blend)
                }
            };
            // Continue after the final authored stage. This only affects newly spawned enemies.
            double lateMinutes = Math.Max(0, age - stages[stages.Length - 1].seconds) / 60;
            result.Zombie.Health = (float)Math.Min(10000, result.Zombie.Health * (1 + lateMinutes * lateHealthGrowth));
            result.SpawnInterval = (float)Math.Max(.2, result.SpawnInterval / (1 + lateMinutes * lateSpawnGrowth));
            result.ForwardSpawnChance = forwardChance * (float)Math.Max(0, Math.Min(1, (seconds - forwardStart) / (forwardFull - forwardStart)));
            SetHordeTiming(seconds, ref result);
            if (result.Phase == BiteBackRunPhase.Horde)
            {
                result.SpawnInterval *= hordeMultiplier;
                result.MaxAlive += extraHorde;
                result.BatchSize = hordeBatch;
            }
            result.MaxAlive = Math.Min(result.MaxAlive, Clamp(capacity, 0, 40));
            result.SpawnInterval = Clean(result.SpawnInterval, .2f, 90, 2.8f);
            return result;
        }

        void SetHordeTiming(double seconds, ref BiteBackRunPacing result)
        {
            if (seconds < firstHorde) return;
            double elapsed = seconds - firstHorde;
            // Sum completed hordes and their shrinking, floor-clamped pursuit intervals.
            // A bounded binary search handles long sessions without replaying past waves.
            int low = 0, high = int.MaxValue - 2;
            while (low < high)
            {
                int middle = low + (int)(((long)high - low + 1) / 2);
                if (HordeStart(middle) <= elapsed) low = middle;
                else high = middle - 1;
            }
            double timeInWave = elapsed - HordeStart(low);
            double duration = horde + (double)growth * low;
            if (timeInWave < duration)
            {
                result.Phase = BiteBackRunPhase.Horde;
                result.Wave = low + 1;
                result.NextHordeIn = 0;
                result.HordeDuration = (float)duration;
                result.HordeRemaining = (float)Math.Max(0, duration - timeInWave);
            }
            else
            {
                result.Wave = low + 2;
                result.HuntDuration = (float)Math.Max(minimumGap, betweenHordes - ((double)low + 1) * gapDecrease);
                result.NextHordeIn = (float)Math.Max(0, HordeStart(low + 1) - elapsed);
                result.HordeDuration = (float)(duration + growth);
            }
        }

        double HordeStart(int index)
        {
            double n = index;
            double pursuitTime = n * betweenHordes;
            if (gapDecrease > 0)
            {
                // Gap j follows completed horde j: max(minimumGap, baseGap - j * decrease).
                // Sum the shrinking prefix, then add all remaining intervals at the floor.
                double shrinking = Math.Min(n, Math.Floor((betweenHordes - (double)minimumGap) / gapDecrease));
                pursuitTime = shrinking * (betweenHordes - (shrinking + 1) * gapDecrease * .5) +
                    (n - shrinking) * minimumGap;
            }
            return n * horde + n * (n - 1) * .5 * growth + pursuitTime;
        }

        static BiteBackDifficultyStage[] CopyStages(BiteBackDifficultyStage[] source)
        {
            var unique = new Dictionary<float, BiteBackDifficultyStage>();
            if (source != null)
                foreach (var stage in source)
                {
                    if (stage == null || !Finite(stage.seconds) || stage.seconds < 0) continue;
                    float at = Math.Min(stage.seconds, 86400);
                    unique[at] = new BiteBackDifficultyStage(at,
                        Clean(stage.spawnInterval, .2f, 15, 2.8f), Clamp(stage.maxAlive, 1, 40),
                        Clean(stage.zombieHealth, 1, 10000, 42), Clean(stage.zombieSpeed, .1f, 5.5f, 1.7f),
                        Clamp(stage.zombieDamage, 1, 100), Clean(stage.attackInterval, .2f, 5, 1));
                }
            if (unique.Count == 0) return BiteBackRunBalance.DefaultStages();
            var ordered = new List<BiteBackDifficultyStage>(unique.Values);
            ordered.Sort((a, b) => a.seconds.CompareTo(b.seconds));
            return ordered.ToArray();
        }

        static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
        static float Clean(float value, float min, float max, float fallback)
        { return Math.Max(min, Math.Min(max, Finite(value) ? value : fallback)); }
        static int Clamp(int value, int min, int max) { return Math.Max(min, Math.Min(max, value)); }
        static int Round(float value) { return (int)Math.Round(value, MidpointRounding.AwayFromZero); }
        static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    }
}
