using System;

namespace JuiceLab.Core
{
    /// <summary>The curve a move follows from start (0) to end (1).</summary>
    public enum Ease { Linear, InQuad, OutQuad, InOutQuad, InCubic, OutCubic, InBack, OutBack, OutElastic, OutBounce }

    /// <summary>Easing curves as plain math, so timing can be tested without Unity.</summary>
    public static class Easing
    {
        const float BackOvershoot = 1.70158f;

        public static float Clamp01(float t) => t < 0f ? 0f : t > 1f ? 1f : t;

        public static float Apply(Ease ease, float t)
        {
            t = Clamp01(t);
            switch (ease)
            {
                case Ease.InQuad: return t * t;
                case Ease.OutQuad: return 1f - (1f - t) * (1f - t);
                case Ease.InOutQuad: return t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
                case Ease.InCubic: return t * t * t;
                case Ease.OutCubic: { float u = 1f - t; return 1f - u * u * u; }
                case Ease.InBack: return (BackOvershoot + 1f) * t * t * t - BackOvershoot * t * t;
                case Ease.OutBack: { float u = t - 1f; return 1f + (BackOvershoot + 1f) * u * u * u + BackOvershoot * u * u; }
                case Ease.OutElastic:
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return (float)(Math.Pow(2.0, -10.0 * t) * Math.Sin((t * 10.0 - 0.75) * (2.0 * Math.PI / 3.0)) + 1.0);
                case Ease.OutBounce: return Bounce(t);
                default: return t;
            }
        }

        static float Bounce(float t)
        {
            const float n = 7.5625f, d = 2.75f;
            if (t < 1f / d) return n * t * t;
            if (t < 2f / d) { t -= 1.5f / d; return n * t * t + 0.75f; }
            if (t < 2.5f / d) { t -= 2.25f / d; return n * t * t + 0.9375f; }
            t -= 2.625f / d;
            return n * t * t + 0.984375f;
        }
    }
}
