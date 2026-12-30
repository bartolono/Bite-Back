using System;
using System.Collections.Generic;

namespace BiteBack.Prototype
{
    public enum BiteBackAnnouncementKind { Horde, Runner, Brute }

    public sealed class BiteBackAnnouncement
    {
        public readonly BiteBackAnnouncementKind Kind;
        public readonly int Wave;
        public float HoldSeconds { get { return Kind == BiteBackAnnouncementKind.Horde ? 2.8f : 3.8f; } }
        public float Duration { get { return .3f + HoldSeconds + .65f; } }
        public BiteBackAnnouncement(BiteBackAnnouncementKind kind, int wave = 0) { Kind = kind; Wave = wave; }
    }

    public sealed class BiteBackAnnouncementQueue
    {
        const int Capacity = 4;
        readonly Queue<BiteBackAnnouncement> waiting = new Queue<BiteBackAnnouncement>(Capacity);
        public BiteBackAnnouncement Current { get; private set; }
        public float Age { get; private set; }
        public int Count { get { return waiting.Count + (Current == null ? 0 : 1); } }
        public float Alpha
        {
            get
            {
                if (Current == null) return 0;
                float t = Age < .3f ? Age / .3f : (Current.Duration - Age) / .65f;
                t = Math.Max(0, Math.Min(1, t));
                return t * t * (3 - 2 * t);
            }
        }
        public void Add(BiteBackAnnouncementKind kind, int wave = 0)
        {
            if (Current != null && Current.Kind == kind && Current.Wave == wave) return;
            foreach (var pending in waiting) if (pending.Kind == kind && pending.Wave == wave) return;
            if (Count >= Capacity) return;
            var item = new BiteBackAnnouncement(kind, wave);
            if (Current == null) { Current = item; Age = 0; }
            else waiting.Enqueue(item);
        }
        public void Tick(float seconds)
        {
            if (seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds) || Current == null) return;
            Age += seconds;
            while (Current != null && Age >= Current.Duration)
            {
                Age -= Current.Duration;
                Current = waiting.Count == 0 ? null : waiting.Dequeue();
            }
            if (Current == null) Age = 0;
        }
        public void Clear() { waiting.Clear(); Current = null; Age = 0; }
    }
}
