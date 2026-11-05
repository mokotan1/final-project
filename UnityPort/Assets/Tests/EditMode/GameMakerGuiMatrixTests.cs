using CushionChallenge.Core;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    public class GameMakerGuiMatrixTests
    {
        [Test]
        public void Letterbox_1920x1080_UsesUniformScaleAndCentering()
        {
            GameMakerGuiMatrix.ComputeLetterbox(1920, 1080, out var scale, out var offsetX, out var offsetY);
            Assert.AreEqual(1.5f, scale, 0.001f);
            Assert.AreEqual(0f, offsetX, 0.001f);
            Assert.AreEqual(0f, offsetY, 0.001f);
        }

        [Test]
        public void Letterbox_1024x510_PillarboxesHorizontally()
        {
            GameMakerGuiMatrix.ComputeLetterbox(1024, 510, out var scale, out var offsetX, out var offsetY);
            var expectedScale = 510f / GameConstants.TargetHeight;
            Assert.AreEqual(expectedScale, scale, 0.001f);
            var expectedOffsetX = (1024f - GameConstants.TargetWidth * expectedScale) * 0.5f;
            Assert.AreEqual(expectedOffsetX, offsetX, 0.5f);
            Assert.AreEqual(0f, offsetY, 0.001f);
        }

        [Test]
        public void GmsOrigin_TopLeftPivot_MatchesDrawExtAtZero()
        {
            var sprite = GameMakerGuiSprites.LoadFrame("GameArt/Menu/spr_menu_background", 0);
            Assume.That(sprite, Is.Not.Null);
            GameMakerGuiSprites.GetGmsOrigin(sprite, out var ox, out var oy);
            Assert.AreEqual(0f, ox, 0.01f);
            Assert.AreEqual(0f, oy, 0.01f);
        }
    }
}
