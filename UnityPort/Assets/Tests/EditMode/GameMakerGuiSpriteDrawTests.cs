using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    public class GameMakerGuiSpriteDrawTests
    {
        [Test]
        public void DrawExt_TopLeftOrigin_PlacesSpriteAtGmsPoint()
        {
            var sprite = GameMakerGuiSprites.LoadFrame("GameArt/Menu/spr_menu_background", 0);
            Assume.That(sprite, Is.Not.Null);
            GameMakerGuiSprites.GetGmsOrigin(sprite, out var ox, out var oy);
            Assert.AreEqual(0f, ox, 0.01f, "GMS xorigin");
            Assert.AreEqual(0f, oy, 0.01f, "GMS yorigin");
            GameMakerGuiSprites.ComputeDrawExtRect(sprite, 0f, 0f, 1f, 1f, out var left, out var top, out var w, out var h);
            Assert.AreEqual(0f, left, 0.01f);
            Assert.AreEqual(0f, top, 0.01f);
            Assert.AreEqual(1280f, w, 0.01f);
            Assert.AreEqual(720f, h, 0.01f);
        }

        [Test]
        public void DrawPart_MatchesGmsTopLeftPlacement()
        {
            GameMakerGuiSprites.ComputeDrawPartRect(new Rect(0f, 500f, 700f, 220f), 0f, 500f, 1f, 1f,
                out var left, out var top, out var w, out var h);
            Assert.AreEqual(0f, left);
            Assert.AreEqual(500f, top);
            Assert.AreEqual(700f, w);
            Assert.AreEqual(220f, h);
        }

        [Test]
        public void PartTextureRect_UsesAbsoluteCanvasWhenFrameIsTinySlice()
        {
            var canvas = GameMakerGuiSprites.LoadPartCanvas("GameArt/Menu/spr_menu_stars_glow");
            Assume.That(canvas, Is.Not.Null);
            var part = new Rect(640f, 0f, 640f, 720f);
            var texRect = GameMakerGuiSprites.ComputePartTextureRect(canvas, part);
            Assert.AreEqual(640f, texRect.x, 0.01f);
            Assert.AreEqual(0f, texRect.y, 0.01f);
            Assert.AreEqual(640f, texRect.width, 0.01f);
            Assert.AreEqual(720f, texRect.height, 0.01f);
        }

        [Test]
        public void DialoguePortraitPart_UsesFrameRelativeUv()
        {
            var frame = GameMakerGuiSprites.LoadFrame("GameArt/Opening/spr_assistant_dialogue", 0);
            Assume.That(frame, Is.Not.Null);
            var part = new Rect(0f, 0f, 342f, 380f);
            var texRect = GameMakerGuiSprites.ComputePartTextureRect(frame, part);
            Assert.AreEqual(frame.textureRect.x, texRect.x, 0.01f);
            Assert.AreEqual(frame.textureRect.y + frame.textureRect.height - 380f, texRect.y, 0.01f);
            Assert.AreEqual(342f, texRect.width, 0.01f);
            Assert.AreEqual(380f, texRect.height, 0.01f);
        }

        [Test]
        public void MenuBackgroundLoadsFullFrame()
        {
            var sprite = GameMakerGuiSprites.LoadFrame("GameArt/Menu/spr_menu_background", 0);
            Assert.NotNull(sprite);
            Assert.AreEqual(1280, sprite.rect.width);
            Assert.AreEqual(720, sprite.rect.height);
        }
    }
}
