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
            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
            Assert.AreEqual(1280f, scaler.referenceResolution.x);
            Assert.AreEqual(720f, scaler.referenceResolution.y);
            Assert.AreEqual(0.5f, scaler.matchWidthOrHeight, 0.001f);
        }
    }
}
