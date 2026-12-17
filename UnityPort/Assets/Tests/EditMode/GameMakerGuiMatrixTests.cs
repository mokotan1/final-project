using CushionChallenge.Core;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    public class GameMakerGuiMatrixTests
    {
        [TestCase(1280, 720, 640f, 212f)]
        [TestCase(1920, 1080, 960f, 318f)]
        [TestCase(1920, 1200, 960f, 378f)]
        [TestCase(1024, 510, 512f, 150.16667f)]
        public void ScreenToGui_UsesCurrentLetterboxWithoutOnGui(int width, int height, float x, float y)
        {
            GameMakerMenuScreenSize.SetCaptureSize(width, height);
            try
            {
                var gui = GameMakerGuiMatrix.ScreenToGui(new Vector2(x, y));
                Assert.That(gui.x, Is.EqualTo(640f).Within(0.001f));
                Assert.That(gui.y, Is.EqualTo(508f).Within(0.001f));
                Assert.True(GameMakerUiLayout.HitRect(new Rect(520, 478, 240, 60), gui), "RESUME hit box");
                var outside = GameMakerGuiMatrix.ScreenToGui(new Vector2(0, height));
                Assert.False(GameMakerUiLayout.HitRect(GameMakerUiLayout.StoryShopStripRect(1280), outside));
            }
            finally { GameMakerMenuScreenSize.ClearCaptureSize(); }
        }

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
