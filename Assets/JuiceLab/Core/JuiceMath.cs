using System;

namespace JuiceLab.Core
{
    /// <summary>The math behind each layer of juice, as plain functions: the arc of a coin, a shake, a squash, a ticking number.</summary>
    public static class JuiceMath
    {
        /// <summary>
        /// A point on a coin's flight from A to B. The path is a curve (quadratic Bezier) whose middle is lifted by height,
        /// so the coin swings out before it lands. t runs from 0 (at A) to 1 (at B).
        /// </summary>
        public static void CoinArc(float ax, float ay, float bx, float by, float height, float t, out float x, out float y)
        {
            t = Easing.Clamp01(t);
            float cx = (ax + bx) * 0.5f, cy = (ay + by) * 0.5f + height;
            float u = 1f - t;
            x = u * u * ax + 2f * u * t * cx + t * t * bx;
            y = u * u * ay + 2f * u * t * cy + t * t * by;
        }

        /// <summary>
        /// A squash (amount below 0) or stretch (above 0) that keeps the area: what is added to the height is taken from the width.
        /// </summary>
        public static void SquashStretch(float amount, out float scaleX, out float scaleY)
        {
            scaleY = Math.Max(0.05f, 1f + amount);
            scaleX = 1f / scaleY;
        }

        /// <summary>A scale that jumps to 1 + amount and settles back to 1 as t goes from 0 to 1.</summary>
        public static float Punch(float amount, float t)
        {
            t = Easing.Clamp01(t);
            return 1f + amount * (float)Math.Sin(t * Math.PI) * (1f - t * 0.5f);
        }

        /// <summary>
        /// A shake offset at time t (0 to 1 of the shake's life). It fades out with the square of the time left, so it
        /// starts hard and ends soft. The two axes use different speeds, so the path does not look like a line.
        /// </summary>
        public static void Shake(float amplitude, float frequency, float seconds, float t, out float x, out float y)
        {
            t = Easing.Clamp01(t);
            float fade = (1f - t) * (1f - t);
            double phase = t * seconds * frequency * 2.0 * Math.PI;
            x = amplitude * fade * (float)Math.Sin(phase);
            y = amplitude * fade * (float)Math.Cos(phase * 1.31 + 0.7);
        }

        /// <summary>The number a counter shows on its way from one value to another. It never passes the target or goes back.</summary>
        public static int CounterValue(int from, int to, float t, Ease ease = Ease.OutCubic)
        {
            float eased = Easing.Apply(ease, t);
            if (eased >= 1f) return to;
            return from + (int)Math.Floor((to - from) * Math.Min(1f, Math.Max(0f, eased)));
        }

        /// <summary>A tilt in degrees for a rattling chest: a few fast swings that die out, t from 0 to 1.</summary>
        public static float Rattle(float degrees, float swings, float t)
        {
            t = Easing.Clamp01(t);
            return degrees * (1f - t) * (float)Math.Sin(t * swings * 2.0 * Math.PI);
        }
    }
}
