using System;

namespace BiteBack.Prototype
{
    public enum BiteBackZombieType { Normal, Runner, Brute }

    [Serializable]
    public sealed class BiteBackZombieModifiers
    {
        public float healthMultiplier = 1;
        public float speedMultiplier = 1;
        public float damageMultiplier = 1;
        public float attackIntervalMultiplier = 1;
        public int killPoints = 10;

        public static BiteBackZombieModifiers Runner()
        { return new BiteBackZombieModifiers { healthMultiplier = .65f, speedMultiplier = 1.45f,
            damageMultiplier = .75f, attackIntervalMultiplier = .9f, killPoints = 15 }; }
        public static BiteBackZombieModifiers Brute()
        { return new BiteBackZombieModifiers { healthMultiplier = 2.6f, speedMultiplier = .75f,
            damageMultiplier = 1.5f, attackIntervalMultiplier = 1.35f, killPoints = 25 }; }
    }

    public sealed class BiteBackZombieTypesConfig
    {
        public bool specialZombiesEnabled = true;
        public int runnerFromHorde = 2, bruteFromHorde = 3;
        public float runnerChance = .2f, bruteChance = .12f, hordeChanceBonus = .05f;
        public int maxRunners = 6, maxBrutes = 3;
        public int runnerLimitIncreasePerHorde = 1, bruteLimitIncreasePerHorde = 1;
        public int runnerLimitCeiling = 12, bruteLimitCeiling = 6;
        public float healthIncreasePerHorde = .08f, healthMultiplierCeiling = 3;
        public float normalSpeedIncreasePerHorde = .06f, normalSpeedCeiling = 4;
        public float runnerSpeedIncreasePerHorde = .12f, runnerSpeedCeiling = 4.8f;
        public float bruteSpeedIncreasePerHorde = .05f, bruteSpeedCeiling = 3.4f;
        public BiteBackZombieModifiers runner = BiteBackZombieModifiers.Runner();
        public BiteBackZombieModifiers brute = BiteBackZombieModifiers.Brute();
    }

    public struct BiteBackZombieSpawn
    {
        public BiteBackZombieType Type;
        public BiteBackSpawnStats Stats;
        public int KillPoints;
        public float WidthScale, HeightScale, CollisionRadius;
    }

    public struct BiteBackZombieTypeLimits
    {
        public int Runners, Brutes;
    }

    // Pure rules. Type selection never changes the run clock, spawn budget or pool capacity.
    public sealed class BiteBackZombieTypeDirector
    {
        readonly bool enabled;
        readonly int runnerFrom, bruteFrom, maxRunners, maxBrutes;
        readonly int runnerIncrease, bruteIncrease, runnerCeiling, bruteCeiling;
        readonly float runnerChance, bruteChance, hordeBonus;
        readonly float healthIncrease, healthCeiling, runnerSpeedIncrease, runnerSpeedCeiling;
        readonly float normalSpeedIncrease, normalSpeedCeiling, bruteSpeedIncrease, bruteSpeedCeiling;
        readonly BiteBackZombieModifiers normal, runner, brute;
        bool runnerIntroduced, bruteIntroduced;

        public BiteBackZombieTypeDirector(BiteBackZombieTypesConfig config)
        {
            var value = config ?? new BiteBackZombieTypesConfig();
            enabled = value.specialZombiesEnabled;
            runnerFrom = Clamp(value.runnerFromHorde, 1, 1000);
            bruteFrom = Clamp(value.bruteFromHorde, 1, 1000);
            maxRunners = Clamp(value.maxRunners, 0, 40); maxBrutes = Clamp(value.maxBrutes, 0, 40);
            runnerIncrease = Clamp(value.runnerLimitIncreasePerHorde, 0, 10);
            bruteIncrease = Clamp(value.bruteLimitIncreasePerHorde, 0, 10);
            runnerCeiling = Math.Max(maxRunners, Clamp(value.runnerLimitCeiling, 0, 40));
            bruteCeiling = Math.Max(maxBrutes, Clamp(value.bruteLimitCeiling, 0, 40));
            runnerChance = Clean(value.runnerChance, 0, 1, .2f);
            bruteChance = Clean(value.bruteChance, 0, 1, .12f);
            hordeBonus = Clean(value.hordeChanceBonus, 0, .25f, .05f);
            healthIncrease = Clean(value.healthIncreasePerHorde, 0, .5f, .08f);
            healthCeiling = Clean(value.healthMultiplierCeiling, 1, 10, 3);
            normalSpeedIncrease = Clean(value.normalSpeedIncreasePerHorde, 0, 1, .06f);
            normalSpeedCeiling = Clean(value.normalSpeedCeiling, .1f, 5.5f, 4);
            runnerSpeedIncrease = Clean(value.runnerSpeedIncreasePerHorde, 0, 1, .12f);
            runnerSpeedCeiling = Clean(value.runnerSpeedCeiling, .1f, 5.5f, 4.8f);
            bruteSpeedIncrease = Clean(value.bruteSpeedIncreasePerHorde, 0, 1, .05f);
            bruteSpeedCeiling = Clean(value.bruteSpeedCeiling, .1f, 5.5f, 3.4f);
            normal = new BiteBackZombieModifiers();
            runner = Copy(value.runner, BiteBackZombieModifiers.Runner());
            brute = Copy(value.brute, BiteBackZombieModifiers.Brute());
        }

        public BiteBackZombieType Select(BiteBackRunPacing pacing, int livingRunners, int livingBrutes, double roll)
        {
            if (!enabled) return BiteBackZombieType.Normal;
            var limits = GetLimits(pacing);
            float bonus = pacing.Phase == BiteBackRunPhase.Horde ? hordeBonus : 0;
            double runnerWeight = Math.Max(0, livingRunners) < limits.Runners
                ? Math.Min(1, runnerChance + bonus) : 0;
            double bruteWeight = Math.Max(0, livingBrutes) < limits.Brutes
                ? Math.Min(1, bruteChance + bonus) : 0;
            // Guarantee one introduction, but consume it only after a successful placement.
            if (!runnerIntroduced && runnerWeight > 0) return BiteBackZombieType.Runner;
            if (!bruteIntroduced && bruteWeight > 0) return BiteBackZombieType.Brute;
            double total = runnerWeight + bruteWeight;
            if (total > 1) { runnerWeight /= total; bruteWeight /= total; }
            roll = double.IsNaN(roll) || double.IsInfinity(roll) ? 1 : Math.Max(0, Math.Min(1, roll));
            if (roll < bruteWeight) return BiteBackZombieType.Brute;
            if (roll < bruteWeight + runnerWeight) return BiteBackZombieType.Runner;
            return BiteBackZombieType.Normal;
        }

        public BiteBackZombieTypeLimits GetLimits(BiteBackRunPacing pacing)
        {
            if (!enabled) return new BiteBackZombieTypeLimits();
            // During Hunt, Wave names the upcoming horde. Its increase starts only when that horde begins.
            long reached = StartedHorde(pacing);
            return new BiteBackZombieTypeLimits
            {
                Runners = GrowingLimit(maxRunners, runnerIncrease, runnerCeiling, runnerFrom, reached),
                Brutes = GrowingLimit(maxBrutes, bruteIncrease, bruteCeiling, bruteFrom, reached)
            };
        }

        static int GrowingLimit(int initial, int increase, int ceiling, int unlock, long reached)
        {
            // A zero starting limit continues to disable that type, including late in the run.
            if (initial == 0 || reached < unlock) return 0;
            return (int)Math.Min(ceiling, initial + (reached - unlock) * increase);
        }

        public bool MarkSpawned(BiteBackZombieType type)
        {
            if (type == BiteBackZombieType.Runner && !runnerIntroduced)
            { runnerIntroduced = true; return true; }
            if (type == BiteBackZombieType.Brute && !bruteIntroduced)
            { bruteIntroduced = true; return true; }
            return false;
        }

        public BiteBackZombieSpawn CreateSpawn(BiteBackZombieType type, BiteBackSpawnStats baseline,
            BiteBackRunPacing pacing = default(BiteBackRunPacing), float playerSpeed = 6)
        {
            if (type != BiteBackZombieType.Runner && type != BiteBackZombieType.Brute) type = BiteBackZombieType.Normal;
            var modifiers = type == BiteBackZombieType.Runner ? runner : type == BiteBackZombieType.Brute ? brute : normal;
            long reached = StartedHorde(pacing);
            // Each new enemy takes one snapshot. Existing enemies are never healed by a horde transition.
            float healthMultiplier = (float)Math.Min(healthCeiling, 1 + Math.Max(0, reached - 1) * (double)healthIncrease);
            float speed = Clean(Clean(baseline.Speed, .1f, 5.5f, 1.7f) * modifiers.speedMultiplier, .1f, 5.5f, 1.7f);
            int speedFrom = type == BiteBackZombieType.Runner ? runnerFrom : type == BiteBackZombieType.Brute ? bruteFrom : 1;
            float speedIncrease = type == BiteBackZombieType.Runner ? runnerSpeedIncrease :
                type == BiteBackZombieType.Brute ? bruteSpeedIncrease : normalSpeedIncrease;
            float speedCeiling = type == BiteBackZombieType.Runner ? runnerSpeedCeiling :
                type == BiteBackZombieType.Brute ? bruteSpeedCeiling : normalSpeedCeiling;
            speed = (float)Math.Min(speedCeiling, speed + Math.Max(0, reached - speedFrom) * (double)speedIncrease);
            speed = Math.Min(speed, PlayerSpeedLimit(playerSpeed));
            return new BiteBackZombieSpawn
            {
                Type = type, KillPoints = modifiers.killPoints,
                WidthScale = type == BiteBackZombieType.Runner ? .85f : type == BiteBackZombieType.Brute ? 1.12f : 1,
                HeightScale = type == BiteBackZombieType.Brute ? 1.22f : 1,
                // All radii plus the .025 skin remain within the navigation grid's .34 clearance.
                CollisionRadius = type == BiteBackZombieType.Runner ? .27f : type == BiteBackZombieType.Brute ? .31f : .3f,
                Stats = new BiteBackSpawnStats
                {
                    Health = Clean(Clean(baseline.Health, 1, 10000, 42) * modifiers.healthMultiplier * healthMultiplier, 1, 10000, 42),
                    Speed = speed,
                    Damage = Clamp((int)Math.Round(Clamp(baseline.Damage, 1, 100) * modifiers.damageMultiplier,
                        MidpointRounding.AwayFromZero), 1, 100),
                    AttackInterval = Clean(Clean(baseline.AttackInterval, .2f, 5, 1) * modifiers.attackIntervalMultiplier, .2f, 5, 1)
                }
            };
        }

        // Full-stick player movement stays faster, even with custom player/type speed settings.
        public static float PlayerSpeedLimit(float playerSpeed)
        {
            if (float.IsNaN(playerSpeed) || float.IsInfinity(playerSpeed) || playerSpeed <= 0) return 0;
            return Math.Min(5.5f, playerSpeed * .9f);
        }

        static long StartedHorde(BiteBackRunPacing pacing)
        { return Math.Max(0, (long)pacing.Wave - (pacing.Phase == BiteBackRunPhase.Horde ? 0 : 1)); }

        static BiteBackZombieModifiers Copy(BiteBackZombieModifiers source, BiteBackZombieModifiers fallback)
        {
            var value = source ?? fallback;
            return new BiteBackZombieModifiers
            {
                healthMultiplier = Clean(value.healthMultiplier, .1f, 10, fallback.healthMultiplier),
                speedMultiplier = Clean(value.speedMultiplier, .1f, 3, fallback.speedMultiplier),
                damageMultiplier = Clean(value.damageMultiplier, .1f, 5, fallback.damageMultiplier),
                attackIntervalMultiplier = Clean(value.attackIntervalMultiplier, .2f, 3, fallback.attackIntervalMultiplier),
                killPoints = Clamp(value.killPoints, 1, 100)
            };
        }
        static float Clean(float value, float min, float max, float fallback)
        { return Math.Max(min, Math.Min(max, float.IsNaN(value) || float.IsInfinity(value) ? fallback : value)); }
        static int Clamp(int value, int min, int max) { return Math.Max(min, Math.Min(max, value)); }
    }
}
