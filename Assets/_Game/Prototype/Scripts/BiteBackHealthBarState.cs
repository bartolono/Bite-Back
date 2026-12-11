using System;

namespace BiteBack.Prototype
{
    public struct BiteBackHealthBarFrame
    {
        public bool Visible;
        public float Fraction, Alpha;
    }

    public static class BiteBackHealthBarPlacement
    {
        // Keep the actual head anchor. UI and world occlusion must never move or hide a visible bar.
        public static bool TryPlace(float anchorX, float anchorY, float width, float height,
            float left, float bottom, float right, float top, out float x, out float y)
        {
            x = y = 0;
            if (!Finite(anchorX) || !Finite(anchorY) || !Finite(width) || !Finite(height) ||
                !Finite(left) || !Finite(bottom) || !Finite(right) || !Finite(top) ||
                width <= 0 || height <= 0 || right <= left || top <= bottom ||
                anchorX + width * .5f <= left || anchorX - width * .5f >= right ||
                anchorY + height * .5f <= bottom || anchorY - height * .5f >= top)
                return false;
            x = anchorX;
            y = anchorY;
            return true;
        }

        static bool Finite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
    }

    // Presentation only. Combat health remains authoritative in BiteBackZombie.
    public struct BiteBackHealthBarState
    {
        public const double VisibleSeconds = 3;
        public const double FadeSeconds = .5;
        double revealedAt;
        float fraction;
        bool revealed;

        public void Reset() { this = default(BiteBackHealthBarState); }

        public void Reveal(float remaining, float maximum, double gameTime)
        {
            if (!Finite(remaining) || !Finite(maximum) || !Finite(gameTime) || gameTime < 0 ||
                maximum <= 0 || remaining <= 0 || remaining >= maximum)
            { Reset(); return; }
            fraction = (float)Math.Max(0, Math.Min(1, (double)remaining / maximum));
            revealedAt = gameTime;
            revealed = true;
        }

        public BiteBackHealthBarFrame Evaluate(double gameTime)
        {
            double elapsed = gameTime - revealedAt;
            if (!revealed || !Finite(gameTime) || elapsed < 0 || elapsed >= VisibleSeconds)
                return default(BiteBackHealthBarFrame);
            return new BiteBackHealthBarFrame
            {
                Visible = true, Fraction = fraction,
                Alpha = (float)Math.Min(1, (VisibleSeconds - elapsed) / FadeSeconds)
            };
        }

        static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
    }
}
