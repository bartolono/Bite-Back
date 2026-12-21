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
        public const int MaxWeaponUpgradeLevel = 5;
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
                weaponUpgradeLevels[i] = unlocked[i] ? Math.Max(0, Math.Min(MaxWeaponUpgradeLevel, weaponUpgradeLevels[i])) : 0;
            if (selected < 0 || selected >= 3 || !unlocked[selected]) selected = 0;
            lastRunReward = Math.Max(0, lastRunReward);
            completedRuns = Math.Max(0, completedRuns);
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

    public struct BuildingLot
    {
        public int X, Z, Width, Depth;
        public BuildingLot(int x, int z, int width, int depth)
        { X = x; Z = z; Width = width; Depth = depth; }
    }

    // One shared breadth-first distance field for all enemies. No NavMesh package required.
    public sealed class CityGrid
    {
        public const int Size = 35;
        public const float CellSize = 2.5f;
        public const int RoadTileCount = 16;
        public const float RoadTileCells = 2;
        public static float RoadCell(int tile) { return 2.5f + tile * RoadTileCells; }
        public static bool IsRoadAxis(int tile) { return tile >= 0 && tile < RoadTileCount && tile % 5 == 0; }
        public readonly bool[] Walkable = new bool[Size * Size];
        public readonly int[] Distance = new int[Size * Size];
        public readonly List<BuildingLot> Lots = new List<BuildingLot>();
        public readonly List<BiteBackNavRect> CollisionRects = new List<BiteBackNavRect>();
        readonly int[] queue = new int[Size * Size];
        static readonly int[] DX = { 1, -1, 0, 0 };
        static readonly int[] DZ = { 0, 0, 1, -1 };
        int goalX = -1, goalZ = -1;

        public CityGrid(int seed)
        {
            var rng = new Random(seed);
            for (int z = 1; z < Size - 1; z++)
                for (int x = 1; x < Size - 1; x++) Walkable[Index(x, z)] = true;
            // Twenty-metre blocks accommodate the original model proportions.
            for (int z = 4; z <= 24; z += 10)
                for (int x = 4; x <= 24; x += 10)
                {
                    if (x == 14 && z == 14) continue; // Keep the starting square open.
                    if (rng.NextDouble() < .1) continue;
                    Lots.Add(new BuildingLot(x, z, 8, 8));
                    CollisionRects.Add(new BiteBackNavRect(
                        (x + 3.5f - Size / 2) * CellSize, (z + 3.5f - Size / 2) * CellSize, 19.5f, 19.5f));
                }
            SetBuildingObstacles(CollisionRects.ToArray());
            RebuildDistances(Size / 2, Size / 2);
        }

        public void SetBuildingObstacles(IEnumerable<BiteBackNavRect> rectangles)
        {
            CollisionRects.Clear();
            CollisionRects.AddRange(rectangles);
            for (int z = 0; z < Size; z++)
                for (int x = 0; x < Size; x++)
                {
                    bool open = x > 0 && z > 0 && x < Size - 1 && z < Size - 1;
                    if (open)
                        foreach (var b in CollisionRects)
                            if (b.ContainsCenter((x - Size / 2) * CellSize, (z - Size / 2) * CellSize))
                            { open = false; break; }
                    Walkable[Index(x, z)] = open;
                    Distance[Index(x, z)] = -1;
                }
            goalX = goalZ = int.MinValue;
        }

        public static int Index(int x, int z) { return z * Size + x; }
        public bool IsOpen(int x, int z)
        { return x >= 0 && z >= 0 && x < Size && z < Size && Walkable[Index(x, z)]; }

        public void RebuildDistances(int x, int z)
        {
            if (!IsOpen(x, z) || (goalX == x && goalZ == z)) return;
            goalX = x; goalZ = z;
            for (int i = 0; i < Distance.Length; i++) Distance[i] = -1;
            int head = 0, tail = 0;
            queue[tail++] = Index(x, z);
            Distance[Index(x, z)] = 0;
            while (head < tail)
            {
                int cell = queue[head++], cx = cell % Size, cz = cell / Size;
                for (int k = 0; k < 4; k++)
                {
                    int nx = cx + DX[k], nz = cz + DZ[k];
                    if (!IsOpen(nx, nz)) continue;
                    int ni = Index(nx, nz);
                    if (Distance[ni] >= 0) continue;
                    Distance[ni] = Distance[cell] + 1;
                    queue[tail++] = ni;
                }
            }
        }

        public bool NextCell(int x, int z, out int nextX, out int nextZ)
        {
            nextX = x; nextZ = z;
            if (!IsOpen(x, z)) return false;
            int current = Distance[Index(x, z)];
            if (current <= 0) return false;
            int best = current;
            for (int k = 0; k < 4; k++)
            {
                int nx = x + DX[k], nz = z + DZ[k];
                if (!IsOpen(nx, nz)) continue;
                int d = Distance[Index(nx, nz)];
                if (d >= 0 && d < best) { best = d; nextX = nx; nextZ = nz; }
            }
            return best < current;
        }
    }
}
