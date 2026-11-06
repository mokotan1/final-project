using System.Collections;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CushionChallenge.Tests.PlayMode
{
    public class MainMenuSceneButtonTests
    {
        IEnumerator LoadMenu()
        {
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator MainMenuCanvasHasSprites()
        {
            yield return LoadMenu();
            var view = GameObject.Find("MainMenu").GetComponentInChildren<GameMakerMainMenuView>(true);
            Assert.NotNull(view);
            Assert.NotNull(view.menuBackground.sprite);
            Assert.NotNull(view.modeSelectBg.sprite);
        }

        [UnityTest]
        public IEnumerator StoryStartsGame()
        {
            yield return LoadMenu();
            var menu = GameObject.Find("MainMenu").GetComponent<GameMakerMainMenu>();
            menu.TestLaunchMode(GameModeKind.StoryFiftyRound);
            yield return null;
            Assert.AreEqual("GamePlay", SceneManager.GetActiveScene().name);
            Assert.AreEqual(GameModeKind.StoryFiftyRound, SessionRequest.PendingMode);
            Assert.IsTrue(SessionRequest.StoryIntroMatch);
        }

        [UnityTest]
        public IEnumerator EndlessStartsGame()
        {
            yield return LoadMenu();
            GameObject.Find("MainMenu").GetComponent<GameMakerMainMenu>().TestLaunchMode(GameModeKind.Endless);
            yield return null;
            Assert.AreEqual("GamePlay", SceneManager.GetActiveScene().name);
            Assert.AreEqual(GameModeKind.Endless, SessionRequest.PendingMode);
        }

        [UnityTest]
        public IEnumerator ClassicStartsGame()
        {
            yield return LoadMenu();
            GameObject.Find("MainMenu").GetComponent<GameMakerMainMenu>().TestLaunchMode(GameModeKind.Classic);
            yield return null;
            Assert.AreEqual("GamePlay", SceneManager.GetActiveScene().name);
            Assert.AreEqual(GameModeKind.Classic, SessionRequest.PendingMode);
        }

        [UnityTest]
        public IEnumerator SettingsOpenAndVolumeAdjust()
        {
            yield return LoadMenu();
            var menu = GameObject.Find("MainMenu").GetComponent<GameMakerMainMenu>();
            Assert.IsFalse(menu.SettingsOpen);
            menu.TestOpenSettings();
            Assert.IsTrue(menu.SettingsOpen);
            var before = PortSaveStore.AudioVolumePercent;
            try
            {
                menu.TestAdjustVolume(640f, 332f);
                Assert.AreEqual(50, PortSaveStore.AudioVolumePercent);
                menu.TestCloseSettings();
                Assert.IsFalse(menu.SettingsOpen);
            }
            finally { PortSaveStore.AudioVolumePercent = before; }
        }
    }
}
