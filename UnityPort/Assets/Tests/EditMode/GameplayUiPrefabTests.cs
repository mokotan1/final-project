using CushionChallenge.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    public class GameplayUiPrefabTests
    {
        const string Path = "Assets/Resources/UI/GameplayCanvas.prefab";

        static GameMakerGameplayCanvasView Prefab()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            Assert.NotNull(root, "Run CushionChallenge/Build Gameplay uGUI Prefab.");
            return root.GetComponent<GameMakerGameplayCanvasView>();
        }

        [Test]
        public void GameplayPrefab_HasSavedGmsLayersArtAndStaticCoordinates()
        {
            var view = Prefab();
            Assert.NotNull(view);
            Assert.AreEqual(System.Enum.GetValues(typeof(GameplayCanvasLayer)).Length, view.layers.Length);
            Assert.NotNull(view.GetComponentInChildren<GameMakerMenuGuiRootLayout>(true));
            Assert.NotNull(view.inventorySlotSprite);
            Assert.AreEqual(76, view.inventorySlotSprite.rect.width);
            Assert.NotNull(view.moveSprite);
            Assert.NotNull(view.riskSprite);
            Assert.NotNull(view.removeSprite);
            for (var frame = 0; frame < 6; frame++) Assert.NotNull(view.Portrait(frame));
            var story = view.layers[(int)GameplayCanvasLayer.StoryHud];
            Assert.AreEqual(new Vector2(38, -12), story.texts[0].rectTransform.anchoredPosition);
            Assert.AreEqual(29, story.texts[0].fontSize, "22 GMS points rasterize at 96 DPI.");
            var verify = view.layers[(int)GameplayCanvasLayer.StoryVerify];
            Assert.AreEqual(new Vector2(24, -16), verify.texts[0].rectTransform.anchoredPosition);
            Assert.AreEqual("STORY AI VERIFY", verify.texts[0].text);
            Assert.AreEqual(15, verify.texts[0].fontSize);
            var result = view.layers[(int)GameplayCanvasLayer.MatchOver];
            StringAssert.Contains("합", result.texts[0].text);
            StringAssert.StartsWith("바텐더:", result.texts[1].text);
            StringAssert.StartsWith("술값:", result.texts[2].text);
            var shopIcon = view.layers[(int)GameplayCanvasLayer.Shop].sprites[0].rectTransform;
            Assert.AreEqual(564, shopIcon.anchoredPosition.x + shopIcon.sizeDelta.x * 0.5f, 0.01f,
                "Shop sprite is centered using its GMS origin, not placed with its top-left at the slot center.");
        }

        [Test]
        public void RetainedGameplayPainter_ReusesPrefabChildrenAndClearsStaleTextAndArt()
        {
            var instance = UnityEngine.Object.Instantiate(Prefab());
            try
            {
                var painter = new GameMakerGameplayPainter(instance);
                var initialCount = instance.GetComponentsInChildren<Transform>(true).Length;
                for (var frame = 0; frame < 120; frame++)
                {
                    instance.BeginFrame();
                    painter.Layer(GameplayCanvasLayer.Inventory);
                    painter.DrawTopCentered(640, 592, "Inventory", 1, Color.white);
                    painter.DrawExt(instance.moveSprite, 640, 658, 0.7f, 0.7f, Color.white);
                    instance.EndFrame();
                }
                Assert.AreEqual(initialCount, instance.GetComponentsInChildren<Transform>(true).Length);
                var image = instance.layers[(int)GameplayCanvasLayer.Inventory].sprites[0];
                Assert.AreEqual(640, image.rectTransform.anchoredPosition.x + image.rectTransform.sizeDelta.x * 0.5f, 0.01f);
                Assert.IsTrue(image.enabled);
                instance.BeginFrame();
                instance.EndFrame();
                Assert.IsFalse(image.enabled);
                Assert.IsFalse(instance.layers[(int)GameplayCanvasLayer.Inventory].texts[0].enabled);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance.gameObject); }
        }

        [Test]
        public void PortraitPart_UsesSelectedFrameCellAndGmsTopLeftCrop()
        {
            var instance = UnityEngine.Object.Instantiate(Prefab());
            try
            {
                instance.BeginFrame();
                var painter = new GameMakerGameplayPainter(instance);
                painter.Layer(GameplayCanvasLayer.Dialogue);
                painter.DrawPartExt(instance.portrait4, new Rect(0, 0, 342, 380), 192, 94, 0.34f, 0.34f, Color.white);
                instance.EndFrame();
                var raw = instance.layers[(int)GameplayCanvasLayer.Dialogue].sprites[0];
                Assert.AreEqual(new Vector2(192, -94), raw.rectTransform.anchoredPosition);
                Assert.AreEqual(instance.portrait4.textureRect.x / instance.portrait4.texture.width, raw.uvRect.x, 0.0001f);
                Assert.AreEqual((instance.portrait4.textureRect.yMax - 380) / instance.portrait4.texture.height, raw.uvRect.y, 0.0001f);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance.gameObject); }
        }
    }
}
