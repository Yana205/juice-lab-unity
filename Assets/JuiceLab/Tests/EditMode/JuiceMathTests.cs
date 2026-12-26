using System;
using JuiceLab.Core;
using NUnit.Framework;

namespace JuiceLab.Tests
{
    /// <summary>The maths behind the feel: curves, arcs, shakes and counters behave at their ends and in between.</summary>
    public class JuiceMathTests
    {
        [Test]
        public void EveryEase_StartsAtZero_AndEndsAtOne([Values] Ease ease)
        {
            Assert.AreEqual(0f, Easing.Apply(ease, 0f), 0.0001f);
            Assert.AreEqual(1f, Easing.Apply(ease, 1f), 0.0001f);
            Assert.AreEqual(1f, Easing.Apply(ease, 5f), 0.0001f, "Time past the end stays at the end.");
        }

        [Test]
        public void OutBack_Overshoots_ThenSettles()
        {
            float peak = 0f;
            for (float t = 0f; t <= 1f; t += 0.01f) peak = Math.Max(peak, Easing.Apply(Ease.OutBack, t));
            Assert.Greater(peak, 1.05f);
        }

        [Test]
        public void CoinArc_StartsAtA_EndsAtB_AndSwingsOutInBetween()
        {
            JuiceMath.CoinArc(0f, 0f, 4f, 2f, 3f, 0f, out float x0, out float y0);
            JuiceMath.CoinArc(0f, 0f, 4f, 2f, 3f, 1f, out float x1, out float y1);
            JuiceMath.CoinArc(0f, 0f, 4f, 2f, 3f, 0.5f, out float xm, out float ym);
            Assert.AreEqual(0f, x0, 0.0001f);
            Assert.AreEqual(0f, y0, 0.0001f);
            Assert.AreEqual(4f, x1, 0.0001f);
            Assert.AreEqual(2f, y1, 0.0001f);
            Assert.AreEqual(2f, xm, 0.0001f);
            Assert.AreEqual(2.5f, ym, 0.0001f, "Half the lift above the straight line's middle.");
        }

        [Test]
        public void SquashStretch_KeepsTheArea([Values(-0.5f, -0.2f, 0f, 0.3f, 0.6f)] float amount)
        {
            JuiceMath.SquashStretch(amount, out float x, out float y);
            Assert.AreEqual(1f, x * y, 0.0001f);
            Assert.AreEqual(1f + amount, y, 0.0001f);
        }

        [Test]
        public void Shake_StartsStrong_AndEndsStill()
        {
            JuiceMath.Shake(0.5f, 30f, 0.3f, 1f, out float x, out float y);
            Assert.AreEqual(0f, x, 0.0001f);
            Assert.AreEqual(0f, y, 0.0001f);
            for (float t = 0f; t <= 1f; t += 0.05f)
            {
                JuiceMath.Shake(0.5f, 30f, 0.3f, t, out x, out y);
                Assert.LessOrEqual(Math.Abs(x), 0.5f + 0.0001f);
                Assert.LessOrEqual(Math.Abs(y), 0.5f + 0.0001f);
            }
        }

        [Test]
        public void Counter_NeverGoesBack_NeverPassesTheTarget_AndLandsOnIt()
        {
            int last = 100;
            for (int i = 0; i <= 60; i++)
            {
                int now = JuiceMath.CounterValue(100, 180, i / 60f);
                Assert.GreaterOrEqual(now, last);
                Assert.LessOrEqual(now, 180);
                last = now;
            }
            Assert.AreEqual(180, last);
        }

        [Test]
        public void Punch_IsAtRest_AtBothEnds()
        {
            Assert.AreEqual(1f, JuiceMath.Punch(0.4f, 0f), 0.0001f);
            Assert.AreEqual(1f, JuiceMath.Punch(0.4f, 1f), 0.0001f);
            Assert.Greater(JuiceMath.Punch(0.4f, 0.4f), 1.2f);
        }

        [Test]
        public void Rattle_EndsUpright()
        {
            Assert.AreEqual(0f, JuiceMath.Rattle(10f, 3f, 0f), 0.0001f);
            Assert.AreEqual(0f, JuiceMath.Rattle(10f, 3f, 1f), 0.0001f);
        }
    }
}
