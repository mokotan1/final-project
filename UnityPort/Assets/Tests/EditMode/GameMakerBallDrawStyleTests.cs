using CushionChallenge.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    public class GameMakerBallDrawStyleTests
    {
        [Test]
        public void AiBallTintMatchesGmsObjBallDraw()
        {
            Assert.AreEqual(100, GameMakerBallDrawStyle.AiTintR);
            Assert.AreEqual(160, GameMakerBallDrawStyle.AiTintG);
            Assert.AreEqual(255, GameMakerBallDrawStyle.AiTintB);
            Assert.AreEqual(GameMakerBallDrawStyle.AiBallTint, GameMakerBallDrawStyle.TintForRole(BallRole.AiStriker));
            Assert.AreEqual(Color.white, GameMakerBallDrawStyle.TintForRole(BallRole.Player));
        }
    }
}
