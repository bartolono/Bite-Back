using System;

namespace BiteBack.Prototype
{
    public struct BiteBackMeleePose
    {
        public float Weight, Windup, Strike;
        public float Lean { get { return (-5 * Windup + 13 * Strike) * Weight; } }
    }

    // Scaled game time drives both the visible swing and its single impact event.
    // No animation event, coroutine or delayed callback can survive a pooled respawn.
    public struct BiteBackMeleeAttack
    {
        double startedAt, windupEnd, impactAt, finishAt, readyAt;
        bool impactPending;
        public bool IsActive { get; private set; }

        public bool TryStart(double now, double interval, double animationSpeed)
        {
            if (IsActive || !Finite(now) || now < readyAt) return false;
            if (!Finite(interval) || interval <= 0) interval = 1;
            if (!Finite(animationSpeed) || animationSpeed <= 0) animationSpeed = 1;
            animationSpeed = Math.Max(.5, Math.Min(2, animationSpeed));
            startedAt = now;
            windupEnd = now + .28 / animationSpeed;
            impactAt = windupEnd + .10 / animationSpeed;
            finishAt = impactAt + .22 / animationSpeed;
            readyAt = Math.Max(now + interval, finishAt);
            impactPending = true;
            IsActive = true;
            return true;
        }

        // Consume an impact even on a missed attack. Walking back into range later
        // must never turn the recovery animation into a second hit.
        public bool Tick(double now)
        {
            if (!IsActive || !Finite(now) || now < startedAt) return false;
            bool impact = impactPending && now >= impactAt;
            if (impact) impactPending = false;
            if (now >= finishAt) IsActive = false;
            return impact;
        }

        public BiteBackMeleePose Pose(double now)
        {
            if (!IsActive || !Finite(now) || now < startedAt || now >= finishAt)
                return default(BiteBackMeleePose);
            float windup = Smooth((now - startedAt) / (windupEnd - startedAt));
            float strike = Smooth((now - windupEnd) / (impactAt - windupEnd));
            float recovery = Smooth((now - impactAt) / (finishAt - impactAt));
            return new BiteBackMeleePose
            {
                Weight = Smooth((now - startedAt) / .10) * (1 - recovery),
                Windup = windup,
                Strike = strike
            };
        }

        public BiteBackClipSample ImportedPose(double now, float contactTime)
        {
            if (!IsActive || !Finite(now) || now < startedAt || now >= finishAt)
                return default(BiteBackClipSample);
            if (!Finite(contactTime)) contactTime = .5f;
            contactTime = (float)Math.Max(.05, Math.Min(.95, contactTime));
            double time = now <= impactAt
                ? contactTime * (now - startedAt) / (impactAt - startedAt)
                : contactTime + (1 - contactTime) * (now - impactAt) / (finishAt - impactAt);
            return new BiteBackClipSample { Time = BiteBackAnimationTiming.Clamp(time),
                Weight = BiteBackAnimationTiming.Envelope((now - startedAt) / (finishAt - startedAt)) };
        }

        public void Reset() { this = default(BiteBackMeleeAttack); }
        internal static float Smooth(double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return (float)(t * t * (3 - 2 * t));
        }
        static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
    }

    public struct BiteBackDeathPose
    {
        public const float Duration = .9f;
        public float Fall, Sink;
        public bool Finished;

        public static BiteBackDeathPose At(float elapsed)
        {
            return new BiteBackDeathPose
            {
                Fall = BiteBackMeleeAttack.Smooth(elapsed / .45f),
                Sink = BiteBackMeleeAttack.Smooth((elapsed - .65f) / .25f),
                Finished = elapsed >= Duration
            };
        }
    }
}
