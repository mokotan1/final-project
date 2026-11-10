using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    /// <summary>GMS obj_ball Step_0 scroll += vel/(2πr) with floor wrap.</summary>
    public class BallScrollMathTests
    {
        [Test]
        public void AdvanceScroll_AddsVelocityOverCircumference()
        {
            var radius = GameConstants.BallRadius;
            var circumference = Mathf.PI * 2f * radius;
            var velocity = new Vector2(circumference * 0.25f, 0f);
            var next = GameMakerBallScrollDriver.AdvanceScroll(Vector2.zero, velocity, radius);
            Assert.AreEqual(0.25f, next.x, 0.0001f);
            Assert.AreEqual(0f, next.y, 0.0001f);
        }

        [Test]
        public void AdvanceScroll_WrapsWithFloor()
        {
            var radius = GameConstants.BallRadius;
            var circumference = Mathf.PI * 2f * radius;
            var velocity = new Vector2(circumference * 1.75f, -circumference * 0.25f);
            var next = GameMakerBallScrollDriver.AdvanceScroll(new Vector2(0.4f, 0.1f), velocity, radius);
            Assert.AreEqual(0.15f, next.x, 0.0001f); // 0.4 + 1.75 = 2.15 → 0.15
            Assert.AreEqual(0.85f, next.y, 0.0001f); // 0.1 - 0.25 = -0.15 → 0.85
        }

        [Test]
        public void AdvanceScroll_ZeroRadiusLeavesScrollUnchanged()
        {
            var scroll = new Vector2(0.3f, 0.7f);
            var next = GameMakerBallScrollDriver.AdvanceScroll(scroll, new Vector2(10f, 10f), 0f);
            Assert.AreEqual(scroll, next);
        }
    }
}
