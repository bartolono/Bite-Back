using System;
using System.Collections.Generic;

namespace BiteBack.Prototype
{
    public sealed class BiteBackPickupNotice
    {
        public readonly int Kind;
        public int Count { get; private set; } = 1;
        public BiteBackPickupNotice(int kind) { Kind = kind; }
        public void Add() { if (Count < int.MaxValue) Count++; }
    }

    // Independent of urgent alerts. At most one waiting entry per pickup type.
    public sealed class BiteBackPickupNoticeQueue
    {
        public const float FadeIn = .2f, Hold = 1.7f, FadeOut = .5f;
        public const float Duration = FadeIn + Hold + FadeOut;
        readonly Queue<BiteBackPickupNotice> waiting = new Queue<BiteBackPickupNotice>(3);
        public BiteBackPickupNotice Current { get; private set; }
        public float Age { get; private set; }
        public int Count { get { return waiting.Count + (Current == null ? 0 : 1); } }
        public float Alpha
        {
            get
            {
                if (Current == null) return 0;
                float t = Age < FadeIn ? Age / FadeIn : (Duration - Age) / FadeOut;
                t = Math.Max(0, Math.Min(1, t));
                return t * t * (3 - 2 * t);
            }
        }
        public void Add(int kind)
        {
            if (kind < 0 || kind > 2) return;
            if (Current == null) { Current = new BiteBackPickupNotice(kind); Age = 0; return; }
            // A new different pickup must not wait forever behind repeated pickups.
            if (Current.Kind == kind && waiting.Count == 0 && Age < FadeIn + Hold)
            { Current.Add(); Age = Math.Min(Age, FadeIn); return; }
            foreach (var item in waiting)
                if (item.Kind == kind) { item.Add(); return; }
            waiting.Enqueue(new BiteBackPickupNotice(kind));
        }
        public void Tick(float seconds)
        {
            if (seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds) || Current == null) return;
            Age += seconds;
            while (Current != null && Age >= Duration)
            { Age -= Duration; Current = waiting.Count == 0 ? null : waiting.Dequeue(); }
            if (Current == null) Age = 0;
        }
        public void Clear() { waiting.Clear(); Current = null; Age = 0; }
    }
}
