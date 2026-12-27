using System;

namespace BiteBack.Prototype
{
    public enum BiteBackUpgradeState { Invalid, Ready, Locked, Maximum, NotEnoughMoney, StaleOffer, Purchased }

    public struct BiteBackUpgradeOffer
    {
        public int WeaponIndex, Level, Cost;
        public BiteBackUpgradeState State;
    }

    public sealed class BiteBackWeaponUpgradeConfig
    {
        public float damageBonusPerLevel = .1f;
        public float reloadReductionPerLevel = .03f;
        public float laterCostLinearGrowth = .2f;
        public float laterCostQuadraticGrowth = .03f;
        public int[] blasterCosts = BiteBackUpgradeEconomy.DefaultCosts(0);
        public int[] shotgunCosts = BiteBackUpgradeEconomy.DefaultCosts(1);
        public int[] rifleCosts = BiteBackUpgradeEconomy.DefaultCosts(2);
    }

    public static class BiteBackUpgradeEconomy
    {
        public const int Version = 2;
        public const int IntroLevels = 5;

        public static int DefaultUnlockPrice(int weapon)
        { return weapon == 1 ? 300 : weapon == 2 ? 750 : 0; }

        public static int EffectiveUnlockPrice(int weapon, int configuredPrice)
        {
            if ((weapon == 1 && configuredPrice == 5) || (weapon == 2 && configuredPrice == 15))
                return DefaultUnlockPrice(weapon);
            return Math.Max(0, configuredPrice);
        }

        public static int[] DefaultCosts(int weapon)
        {
            if (weapon == 1) return new[] { 90, 135, 200, 300, 450 };
            if (weapon == 2) return new[] { 120, 180, 270, 400, 600 };
            return new[] { 60, 90, 135, 200, 300 };
        }

        // Upgrade only recognized prototype tables. Custom prices and later edits remain intact.
        public static int[] EffectiveCosts(int[] prices, int weapon, int version)
        {
            if (version >= Version || prices == null || prices.Length != IntroLevels) return prices;
            int[] legacy = weapon == 1 ? new[] { 8, 16, 30, 50, 80 } :
                weapon == 2 ? new[] { 12, 24, 45, 75, 120 } : new[] { 5, 10, 20, 35, 55 };
            int[] previous = weapon == 1 ? new[] { 350, 950, 2200, 4500, 9000 } :
                weapon == 2 ? new[] { 500, 1400, 3200, 6500, 13000 } : new[] { 200, 600, 1400, 3000, 6000 };
            return Matches(prices, legacy) || Matches(prices, previous) ? DefaultCosts(weapon) : prices;
        }

        static bool Matches(int[] a, int[] b)
        {
            for (int i = 0; i < b.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }

    // Quotes and purchases share one snapshotted price list. All purchases use in-game dollars.
    public sealed class BiteBackWeaponUpgradeRules
    {
        readonly int[][] prices;
        readonly float damagePerLevel, reloadPerLevel;
        readonly decimal linearGrowth, quadraticGrowth;

        public BiteBackWeaponUpgradeRules(BiteBackWeaponUpgradeConfig config = null)
        {
            var defaults = new BiteBackWeaponUpgradeConfig();
            var value = config ?? defaults;
            damagePerLevel = Clean(value.damageBonusPerLevel, 0, .25f, .1f);
            reloadPerLevel = Clean(value.reloadReductionPerLevel, 0, .1f, .03f);
            linearGrowth = (decimal)Clean(value.laterCostLinearGrowth, .05f, 1, .2f);
            quadraticGrowth = (decimal)Clean(value.laterCostQuadraticGrowth, .005f, .2f, .03f);
            prices = new[] { CopyCosts(value.blasterCosts, defaults.blasterCosts),
                CopyCosts(value.shotgunCosts, defaults.shotgunCosts), CopyCosts(value.rifleCosts, defaults.rifleCosts) };
        }

        public int LevelOf(LocalProfile profile, int index)
        {
            if (!Owned(profile, index) || profile.weaponUpgradeLevels == null || index >= profile.weaponUpgradeLevels.Length) return 0;
            return Level(profile.weaponUpgradeLevels[index]);
        }

        public BiteBackUpgradeOffer Quote(LocalProfile profile, int index)
        {
            var offer = new BiteBackUpgradeOffer { WeaponIndex = index, State = BiteBackUpgradeState.Invalid };
            if (profile == null || index < 0 || index >= prices.Length) return offer;
            offer.Level = LevelOf(profile, index);
            if (!Owned(profile, index)) { offer.State = BiteBackUpgradeState.Locked; return offer; }
            // Only the integer storage boundary stops progression; there is no gameplay level cap.
            if (offer.Level == int.MaxValue) { offer.State = BiteBackUpgradeState.Maximum; return offer; }
            offer.Cost = NextCost(index, offer.Level);
            offer.State = profile.money >= offer.Cost ? BiteBackUpgradeState.Ready : BiteBackUpgradeState.NotEnoughMoney;
            return offer;
        }

        public BiteBackUpgradeState Buy(LocalProfile profile, BiteBackUpgradeOffer offered)
        {
            if (profile == null) return BiteBackUpgradeState.Invalid;
            profile.Sanitize();
            var current = Quote(profile, offered.WeaponIndex);
            if (current.State != BiteBackUpgradeState.Ready) return current.State;
            if (offered.State != BiteBackUpgradeState.Ready || offered.Level != current.Level || offered.Cost != current.Cost)
                return BiteBackUpgradeState.StaleOffer;
            // Validate everything before changing either the wallet or level.
            profile.money -= current.Cost;
            profile.weaponUpgradeLevels[current.WeaponIndex] = current.Level + 1;
            return BiteBackUpgradeState.Purchased;
        }

        public float DamageMultiplier(int level) { return (float)(1 + EffectiveLevel(level) * damagePerLevel); }
        public float ReloadMultiplier(int level) { return (float)Math.Max(.4, 1 - EffectiveLevel(level) * reloadPerLevel); }

        // Keep the bonuses already bought at levels 1-5. Later levels continue to improve
        // damage with diminishing gains; reload can never fall below 40% of its base time.
        static double EffectiveLevel(int level)
        {
            int value = Level(level);
            return value <= BiteBackUpgradeEconomy.IntroLevels ? value :
                BiteBackUpgradeEconomy.IntroLevels + 10 * Math.Log(1 + ((double)value - BiteBackUpgradeEconomy.IntroLevels) / 10);
        }

        int NextCost(int weapon, int currentLevel)
        {
            if (currentLevel < prices[weapon].Length) return prices[weapon][currentLevel];
            decimal step = (decimal)currentLevel + 1 - prices[weapon].Length;
            decimal cost = prices[weapon][prices[weapon].Length - 1] * (1 + linearGrowth * step + quadraticGrowth * step * step);
            // Round future costs up to a whole five dollars; saturate before converting to int.
            return (int)Math.Min(int.MaxValue, Math.Ceiling(cost / 5) * 5);
        }

        public WeaponSpec CreateWeapon(WeaponSpec source, int level)
        {
            if (source == null) return null;
            // Copy the definition so upgrades never mutate the shared PrototypeSettings asset.
            return new WeaponSpec
            {
                title = source.title, model = source.model,
                damage = Clean(source.damage, .1f, 10000, 28) * DamageMultiplier(level),
                reloadSeconds = Clean(source.reloadSeconds, .1f, 30, 1.2f) * ReloadMultiplier(level),
                shotsPerSecond = source.shotsPerSecond, pellets = source.pellets, spread = source.spread,
                magazine = source.magazine, price = source.price
            };
        }

        static bool Owned(LocalProfile profile, int index)
        { return profile != null && index >= 0 && index < 3 && profile.unlocked != null &&
            index < profile.unlocked.Length && profile.unlocked[index]; }
        static int Level(int value) { return Math.Max(0, value); }
        static int[] CopyCosts(int[] source, int[] fallback)
        {
            var result = new int[BiteBackUpgradeEconomy.IntroLevels];
            for (int i = 0; i < result.Length; i++)
                result[i] = source != null && i < source.Length && source[i] > 0 ? source[i] : fallback[i];
            return result;
        }
        static float Clean(float value, float min, float max, float fallback)
        { return Math.Max(min, Math.Min(max, float.IsNaN(value) || float.IsInfinity(value) ? fallback : value)); }
    }
}
