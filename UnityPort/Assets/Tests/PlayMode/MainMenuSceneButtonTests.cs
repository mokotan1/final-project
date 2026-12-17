using System.Collections;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CushionChallenge.Tests.PlayMode
{
    public class MainMenuSceneButtonTests
    {
        const string Seen = "story.story_intro_seen", Done = "story.story_first_match_done";
        int? _seen, _done;

        [SetUp]
        public void UseFirstVisit()
        {
            _seen = PlayerPrefs.HasKey(Seen) ? PlayerPrefs.GetInt(Seen) : (int?)null;
            _done = PlayerPrefs.HasKey(Done) ? PlayerPrefs.GetInt(Done) : (int?)null;
            PlayerPrefs.SetInt(Seen, 0);
            PlayerPrefs.SetInt(Done, 0);
        }

        [TearDown]
        public void RestoreVisit()
        {
            if (_seen.HasValue) PlayerPrefs.SetInt(Seen, _seen.Value);
            else PlayerPrefs.DeleteKey(Seen);
            if (_done.HasValue) PlayerPrefs.SetInt(Done, _done.Value);
            else PlayerPrefs.DeleteKey(Done);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator BootWaitsForTitleThenStoryConfirmation()
        {
            SceneManager.LoadScene("Boot");
            yield return null; // Boot.Start requests MainMenu.
            yield return null;
            yield return null;
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            var menu = Object.FindFirstObjectByType<GameMakerMainMenu>();
            var view = Object.FindFirstObjectByType<GameMakerMainMenuView>();
            Assert.NotNull(menu);
            Assert.NotNull(view);
            Assert.True(view.titleViewRoot.activeInHierarchy);
            Assert.False(view.modeSelectRoot.activeInHierarchy);

            // Exercise the same completed button actions without relying on Game View focus.
            menu.TestShowModeSelectView();
            Assert.True(view.modeSelectRoot.activeInHierarchy);
            Assert.False(view.titleViewRoot.activeInHierarchy);
            var counter = view.modeSelectRoot.GetComponentInChildren<CounterBartenderRig>();
            Assert.NotNull(counter);
            Assert.True(counter.isActiveAndEnabled);
            menu.SendMessage("HandleUiAction", "story");
            yield return null;
            Assert.AreEqual("스토리", view.infoTitle.text);
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            Assert.False(PortSaveStore.StoryIntroSeen);

            menu.SendMessage("HandleUiAction", "back");
            yield return null;
            Assert.True(view.titleViewRoot.activeInHierarchy);
            Assert.False(view.modeSelectRoot.activeInHierarchy);
            menu.TestShowModeSelectView();
            menu.SendMessage("HandleUiAction", "story");
            yield return null;
            Assert.True(view.modeSelectRoot.activeInHierarchy);
            Assert.AreEqual("스토리", view.infoTitle.text);
            menu.SendMessage("HandleUiAction", "start");
            yield return null;
            yield return null;
            Assert.AreEqual("StoryIntro", SceneManager.GetActiveScene().name);
            Assert.False(PortSaveStore.StoryIntroSeen, "Only completing the intro may mark it seen.");
            var interior = GameObject.Find("StoryIntro/IntroCanvas/DialogueScreen/BarInterior");
            Assert.NotNull(interior);
            var bar = interior.GetComponent<RawImage>();
            Assert.NotNull(bar);
            Assert.True(bar.isActiveAndEnabled);
            Assert.NotNull(bar.texture);
            Assert.AreEqual("spr_mode_select_bg", bar.texture.name);
        }

        [UnityTest]
        public IEnumerator BartenderUsesAllSixDialoguePoses()
        {
            yield return LoadMenu();
            var parent = Object.FindFirstObjectByType<GameMakerMainMenuView>().transform;
            var actor = BartenderRig.Create(parent, 0, 0, 1f);
            Assert.NotNull(actor);

            void Check(string id, int pose, bool speaking = true)
            {
                actor.SetLine(id, "한 판 어때요?", speaking);
                Assert.AreEqual(pose, actor.PoseIndex, id);
            }

            Check("OPN-02", 0, false);
            Check("OPN-01", 1);
            Check("EVT-BARTENDER-SCORE-01", 2);
            Check("EVT-BARTENDER-MISS-01", 3);
            Check("EVT-PLAYER-HIGH-01", 4);
            Check("EVT-PLAYER-SCORE-01", 5);
            Check("RESULT-WIN", 3);
            Check("RESULT-LOSE", 2);
            Check("RESULT-DRAW", 5);
            Check("OPN-03", 5);
            Object.Destroy(actor.gameObject);
        }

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
            PortSaveStore.StoryIntroSeen = true;
            yield return LoadMenu();
            var menu = GameObject.Find("MainMenu").GetComponent<GameMakerMainMenu>();
            menu.TestLaunchMode(GameModeKind.StoryFiftyRound);
            yield return null;
            Assert.AreEqual("GamePlay", SceneManager.GetActiveScene().name);
            Assert.AreEqual(GameModeKind.StoryFiftyRound, SessionRequest.PendingMode);
            Assert.IsTrue(SessionRequest.StoryIntroMatch);
        }

        [UnityTest]
        public IEnumerator CompletedMatchAlsoSkipsIntro()
        {
            PlayerPrefs.SetInt(Done, 1);
            yield return LoadMenu();
            GameObject.Find("MainMenu").GetComponent<GameMakerMainMenu>().TestLaunchMode(GameModeKind.StoryFiftyRound);
            yield return null;
            Assert.AreEqual("GamePlay", SceneManager.GetActiveScene().name);
            Assert.True(SessionRequest.StoryIntroMatch);
        }

        [UnityTest]
        public IEnumerator EndlessStartsGame()
        {
            yield return LoadMenu();
            GameObject.Find("MainMenu").GetComponent<GameMakerMainMenu>().TestLaunchMode(GameModeKind.Endless);
            yield return null;
            Assert.AreEqual("GamePlay", SceneManager.GetActiveScene().name);
            Assert.AreEqual(GameModeKind.Endless, SessionRequest.PendingMode);
            Assert.False(PortSaveStore.StoryIntroSeen);
            Assert.False(SessionRequest.StoryIntroMatch);
        }

        [UnityTest]
        public IEnumerator ClassicStartsGame()
        {
            yield return LoadMenu();
            GameObject.Find("MainMenu").GetComponent<GameMakerMainMenu>().TestLaunchMode(GameModeKind.Classic);
            yield return null;
            Assert.AreEqual("GamePlay", SceneManager.GetActiveScene().name);
            Assert.AreEqual(GameModeKind.Classic, SessionRequest.PendingMode);
            Assert.False(PortSaveStore.StoryIntroSeen);
            Assert.False(SessionRequest.StoryIntroMatch);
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
