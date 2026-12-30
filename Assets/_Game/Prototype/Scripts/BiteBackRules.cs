using System;
using System.Collections.Generic;

namespace BiteBack.Prototype
{
    // Pure C# rules: also exercised by the standalone tests included in this ZIP.
    public sealed class RunScore
    {
        public double Seconds { get; private set; }
        public double MaxDistance { get; private set; }
        public int Kills { get; private set; }
        public int KillPoints { get; private set; }
        public int Streak { get; private set; }
        public int BestCombo { get; private set; } = 1;
        public bool Finished { get; private set; }
        double sinceKill = 100;
        public int Combo { get { return Math.Min(5, 1 + Math.Max(0, Streak - 1) / 5); } }
        public int Total { get { return KillPoints + (int)Math.Floor(Seconds * 2 + MaxDistance); } }

        public void Advance(double dt, double distance)
        {
            if (Finished || dt < 0 || double.IsNaN(dt) || double.IsInfinity(dt)) return;
            Seconds += dt;
            sinceKill += dt;
            if (sinceKill > 3) Streak = 0;
            if (!double.IsNaN(distance) && !double.IsInfinity(distance))
                MaxDistance = Math.Max(MaxDistance, Math.Max(0, distance));
        }

        public void RegisterKill(int basePoints = 10)
        {
            if (Finished) return;
            if (sinceKill > 3) Streak = 0;
            Streak++;
            sinceKill = 0;
            Kills++;
            KillPoints += Math.Max(1, Math.Min(100, basePoints)) * Combo;
            BestCombo = Math.Max(BestCombo, Combo);
        }

        public bool Complete(out int dollars)
        {
            dollars = 0;
            if (Finished) return false;
            Finished = true;
            dollars = Total / 100;
            return true;
        }
    }

    [Serializable]
    public sealed class LocalProfile
    {
        public int version = 1;
        public int money;
        public int bestScore;
        public int selected;
        public bool[] unlocked = { true, false, false };
        public int[] weaponUpgradeLevels = new int[3];
        // Stored with the existing v1 profile, so previously earned money and weapons survive.
        public string lastRunId;
        public int lastRunReward;
        public bool lastRunBonusClaimed;
        public int completedRuns;
        public bool noForcedAds;
        // Local recovery reserve created only by the explicit in-game progress reset.
        public long recoverablePurchasedCash;
        public List<BiteBackPurchaseStamp> purchases = new List<BiteBackPurchaseStamp>();

        public void Sanitize()
        {
            money = Math.Max(0, money);
            bestScore = Math.Max(0, bestScore);
            if (unlocked == null || unlocked.Length != 3) unlocked = new[] { true, false, false };
            unlocked[0] = true;
            if (weaponUpgradeLevels == null || weaponUpgradeLevels.Length != 3)
            {
                var previous = weaponUpgradeLevels;
                weaponUpgradeLevels = new int[3];
                if (previous != null) Array.Copy(previous, weaponUpgradeLevels, Math.Min(previous.Length, 3));
            }
            for (int i = 0; i < weaponUpgradeLevels.Length; i++)
                weaponUpgradeLevels[i] = unlocked[i] ? Math.Max(0, weaponUpgradeLevels[i]) : 0;
            if (selected < 0 || selected >= 3 || !unlocked[selected]) selected = 0;
            lastRunReward = Math.Max(0, lastRunReward);
            completedRuns = Math.Max(0, completedRuns);
            recoverablePurchasedCash = Math.Max(0, recoverablePurchasedCash);
            if (purchases == null) purchases = new List<BiteBackPurchaseStamp>();
        }

        public bool RecordRun(string runId, int reward, int score)
        {
            if (string.IsNullOrEmpty(runId) || runId == lastRunId || reward < 0) return false;
            Sanitize();
            lastRunId = runId;
            lastRunReward = reward;
            lastRunBonusClaimed = false;
            money = (int)Math.Min(int.MaxValue, (long)money + reward);
            bestScore = Math.Max(bestScore, score);
            completedRuns = (int)Math.Min(int.MaxValue, (long)completedRuns + 1);
            return true;
        }

        public bool TryClaimRunBonus(string runId, out int granted)
        {
            granted = 0;
            if (string.IsNullOrEmpty(runId) || runId != lastRunId ||
                lastRunBonusClaimed || lastRunReward <= 0) return false;
            Sanitize();
            granted = (int)Math.Min(lastRunReward, (long)int.MaxValue - money);
            money += granted;
            lastRunBonusClaimed = true;
            return true;
        }

        public bool Buy(int index, int price)
        {
            Sanitize();
            if (index < 0 || index >= unlocked.Length || price < 0) return false;
            if (unlocked[index]) { selected = index; return true; }
            if (money < price) return false;
            money -= price;
            unlocked[index] = true;
            selected = index;
            return true;
        }
    }

}
