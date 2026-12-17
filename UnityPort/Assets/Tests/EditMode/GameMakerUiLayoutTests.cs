using CushionChallenge.Core;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    public class GameMakerUiLayoutTests
    {
        [Test]
        public void PowerPanelMatchesDraw64()
        {
            const float guiW = GameConstants.TargetWidth;
            Assert.AreEqual(24f, GameMakerUiLayout.PowerPanelLeft);
            Assert.AreEqual(Mathf.Clamp(guiW * 0.27f, 250f, 330f), GameMakerUiLayout.PowerPanelRight(guiW));
            Assert.AreEqual(GameMakerUiLayout.PowerPanelRight(guiW) + 16f, GameMakerUiLayout.MainPanelLeft(guiW));
            Assert.AreEqual(guiW - 18f, GameMakerUiLayout.MainPanelRight(guiW));
        }

        [Test]
        public void InventoryLayoutMatchesObjUiCreate()
        {
            const float guiW = GameConstants.TargetWidth;
            Assert.AreEqual(6, GameMakerUiLayout.SlotCount);
            Assert.AreEqual(64f, GameMakerUiLayout.SlotSize);
            Assert.AreEqual(12f, GameMakerUiLayout.SlotGap);
            Assert.AreEqual(626f, GameMakerUiLayout.InventoryY);
            var total = GameMakerUiLayout.InventoryTotalWidth();
            Assert.AreEqual(6 * 64f + 5 * 12f, total);
            Assert.AreEqual((guiW - total) * 0.5f, GameMakerUiLayout.InventoryStartX(guiW));
            var prev = GameMakerUiLayout.InventoryPagePrevRect(guiW);
            Assert.AreEqual(GameMakerUiLayout.InventoryStartX(guiW) - 48f, prev.x);
            Assert.AreEqual(40f, prev.width);
        }

        [Test]
        public void StoryShopMatchesStoryVersusDrawHud()
        {
            const float guiW = GameConstants.TargetWidth;
            Assert.AreEqual(648f, GameMakerUiLayout.StoryShopY);
            var start = GameMakerUiLayout.StoryShopStartX(guiW);
            Assert.AreEqual((guiW - (3f * 64f + 2f * 12f)) * 0.5f, start);
            var slot0 = GameMakerUiLayout.StoryShopSlotRect(guiW, 0);
            Assert.AreEqual(start, slot0.x);
            Assert.AreEqual(648f, slot0.y);
        }

        [Test]
        public void RewardChoicePanelMatchesDraw64()
        {
            var panel = GameMakerUiLayout.RewardChoicePanel;
            Assert.AreEqual(430f, panel.x);
            Assert.AreEqual(230f, panel.y);
            Assert.AreEqual(420f, panel.width);
            var c2 = GameMakerUiLayout.RewardChoiceButton(2);
            Assert.AreEqual(640f - 180f + 120f, c2.x);
            Assert.AreEqual(280f, c2.y);
            Assert.AreEqual(100f, c2.width);
            Assert.AreEqual(110f, c2.height);
        }
    }
}
