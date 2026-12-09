using System;

namespace BiteBack.Prototype
{
    public enum BiteBackSound
    {
        Pistol, Shotgun, Rifle, ReloadStart, ReloadReady, ZombieHit, SurfaceHit,
        ZombieDeath, PlayerHurt, GrenadeThrow, Explosion, Pickup, Count
    }

    // A bounded voice pool. Its clock advances only while the audio is not paused.
    // Quiet impacts cannot interrupt a higher-priority shot, explosion or player hurt.
    public sealed class BiteBackFeedbackBudget
    {
        readonly double[] ends;
        readonly int[] priorities;
        readonly BiteBackSound[] sounds;
        readonly double[] nextAllowed = new double[(int)BiteBackSound.Count];
        public int Capacity { get { return ends.Length; } }

        public BiteBackFeedbackBudget(int capacity)
        {
            if (capacity < 1 || capacity > 32) throw new ArgumentOutOfRangeException(nameof(capacity));
            ends = new double[capacity]; priorities = new int[capacity]; sounds = new BiteBackSound[capacity];
            Reset();
        }

        public int Acquire(BiteBackSound sound, double now, double duration, int priority, double cooldown)
        {
            int kind = (int)sound;
            if (kind < 0 || kind >= nextAllowed.Length || !Finite(now) || !Finite(duration) ||
                !Finite(cooldown) || now < 0 || duration <= 0 || cooldown < 0 || priority < 0 ||
                now < nextAllowed[kind]) return -1;
            int slot = -1;
            for (int i = 0; i < ends.Length; i++)
            {
                if (ends[i] <= now) { slot = i; break; }
                if (priorities[i] > priority) continue;
                if (slot < 0 || priorities[i] < priorities[slot] ||
                    (priorities[i] == priorities[slot] && ends[i] < ends[slot])) slot = i;
            }
            if (slot < 0) return -1;
            ends[slot] = now + duration;
            priorities[slot] = priority;
            sounds[slot] = sound;
            nextAllowed[kind] = now + cooldown;
            return slot;
        }

        public bool Contains(int slot, BiteBackSound sound)
        { return slot >= 0 && slot < sounds.Length && sounds[slot] == sound; }

        public void Release(int slot)
        {
            if (slot < 0 || slot >= ends.Length) return;
            ends[slot] = 0; priorities[slot] = 0; sounds[slot] = BiteBackSound.Count;
        }

        public void Reset()
        {
            for (int i = 0; i < ends.Length; i++) Release(i);
            Array.Clear(nextAllowed, 0, nextAllowed.Length);
        }

        static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }

        public static BiteBackSound WeaponSound(int pellets, float shotsPerSecond)
        { return pellets > 1 ? BiteBackSound.Shotgun : shotsPerSecond >= 6 ? BiteBackSound.Rifle : BiteBackSound.Pistol; }
    }
}
