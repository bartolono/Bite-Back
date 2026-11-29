using System;

namespace BiteBack.Prototype
{
    public enum BiteBackAdResult { Completed, Skipped, Failed }

    // Session-based pacing. A rewarded video also postpones the next interstitial.
    public sealed class BiteBackAdPacing
    {
        public int CompletedRunsSinceAd { get; private set; }
        public double LastFullscreenTime { get; private set; }

        public BiteBackAdPacing(double sessionStart)
        { LastFullscreenTime = sessionStart; }

        public void RecordCompletedRun()
        {
            if (CompletedRunsSinceAd < int.MaxValue) CompletedRunsSinceAd++;
        }

        public bool CanShowInterstitial(double now, int everyRuns, double minimumSeconds)
        {
            return !double.IsNaN(now) && !double.IsInfinity(now) &&
                CompletedRunsSinceAd >= Math.Max(2, everyRuns) &&
                now - LastFullscreenTime >= Math.Max(30, minimumSeconds);
        }

        public void RecordFullscreen(double now)
        {
            if (double.IsNaN(now) || double.IsInfinity(now)) return;
            CompletedRunsSinceAd = 0;
            LastFullscreenTime = Math.Max(LastFullscreenTime, now);
        }
    }
}
