using CushionChallenge.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.Tests.EditMode
{
    public class MainMenuUiPrefabTests
    {
        const string PrefabPath = "Assets/Prefabs/UI/MainMenuCanvas.prefab";

        [TestCase(PrefabPath)]
        [TestCase("Assets/Resources/UI/MainMenuCanvas.prefab")]
        public void ModeFooterButtonsMirrorEachOther(string path)
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<GameMakerMainMenuView>();
            var back = view.btnBack.GuiBounds;
            var start = view.btnStart.GuiBounds;
            Assert.AreEqual(back.size, start.size);
            Assert.AreEqual(back.y, start.y);
            Assert.AreEqual(back.xMin, GameMakerMenuUiRect.Width - start.xMax);
            var panel = view.infoPanelBrassInner.rectTransform;
            Assert.AreEqual(panel.anchoredPosition.x + panel.rect.width, start.xMax);
            Assert.True(back.Contains(new Vector2(320, 630)));
            Assert.True(start.Contains(new Vector2(1200, 630)));
            Assert.False(back.Contains(new Vector2(30, 630)));
            Assert.False(start.Contains(new Vector2(800, 630)));
        }

        [Test]
        public void MainMenuPrefab_HasMenuViewWithSprites()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Assert.Ignore("Run CushionChallenge/Build MainMenu uGUI Prefab first.");
                return;
            }

            var view = prefab.GetComponent<GameMakerMainMenuView>();
            Assert.NotNull(view, "GameMakerMainMenuView on prefab root");
            Assert.NotNull(view.menuBackground);
            Assert.NotNull(view.menuBackground.sprite, "menu background sprite");
            Assert.NotNull(view.modeSelectBg);
            Assert.NotNull(view.modeSelectBg.sprite, "mode select bg sprite");
            Assert.NotNull(view.storyOpeningBg);
            Assert.NotNull(view.storyOpeningBg.sprite, "story opening sprite");
            Assert.NotNull(view.settingsArtOn);
            Assert.NotNull(view.settingsArtOn.sprite, "settings on sprite");
            Assert.NotNull(view.btnStory);
            Assert.NotNull(view.btnStart);
        }

        [Test]
        public void MainMenuPrefab_CanvasScalerMatchesGmsMatrix()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Assert.Ignore("Run CushionChallenge/Build MainMenu uGUI Prefab first.");
                return;
            }

            var scaler = prefab.GetComponent<CanvasScaler>();
            Assert.NotNull(scaler);
            Assert.AreEqual(CanvasScaler.ScaleMode.ConstantPixelSize, scaler.uiScaleMode);
            Assert.AreEqual(1f, scaler.scaleFactor, 0.001f);
            var guiRootLayout = prefab.GetComponentInChildren<GameMakerMenuGuiRootLayout>(true);
            Assert.NotNull(guiRootLayout,
                "GuiRoot scale/letterbox offset comes from GameMakerMenuGuiRootLayout + GameMakerGuiMatrix");
        }
    }
}
