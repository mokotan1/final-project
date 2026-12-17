using System.Collections;
using System.Collections.Generic;
using System.Reflection;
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
    public class BarEntryTests
    {
        const string Seen = "story.story_intro_seen", Done = "story.story_first_match_done";
        const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        int? _seen, _done;
        GameMakerMainMenu _menu;
        GameMakerMainMenuView _view;
        System.Action<float, bool> _advance;

        [SetUp]
        public void SaveVisit()
        {
            _seen = PlayerPrefs.HasKey(Seen) ? PlayerPrefs.GetInt(Seen) : (int?)null;
            _done = PlayerPrefs.HasKey(Done) ? PlayerPrefs.GetInt(Done) : (int?)null;
        }

        [TearDown]
        public void RestoreVisit()
        {
            if (_seen.HasValue) PlayerPrefs.SetInt(Seen, _seen.Value);
            else PlayerPrefs.DeleteKey(Seen);
            if (_done.HasValue) PlayerPrefs.SetInt(Done, _done.Value);
            else PlayerPrefs.DeleteKey(Done);
            PlayerPrefs.Save();
            PortAudio.ResetPlayProbe();
        }

        IEnumerator LoadMenu(int seen = 0, bool matchDone = false)
        {
            PlayerPrefs.SetInt(Seen, seen);
            PlayerPrefs.SetInt(Done, matchDone ? 1 : 0);
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
            _menu = Object.FindFirstObjectByType<GameMakerMainMenu>();
            _view = Object.FindFirstObjectByType<GameMakerMainMenuView>();
            Assert.True(_view.titleViewRoot.activeInHierarchy);
            // Drive the same menu tick at a fixed interval without relying on Game View focus.
            var update = typeof(GameMakerMainMenu).GetMethod("UpdateEntry", PrivateInstance);
            _advance = (System.Action<float, bool>)update.CreateDelegate(typeof(System.Action<float, bool>), _menu);
        }

        static IEnumerator ReachMatchPrompt(StoryIntroController intro, int answer)
        {
            var view = intro.GetComponentInChildren<StoryIntroView>();
            yield return new WaitUntil(() => intro.ChoiceCount == 5,
                System.TimeSpan.FromSeconds(5), () => Assert.Fail("No order menu."));
            Assert.AreEqual(5, intro.ChoiceCount);
            intro.Choose(2);
            yield return new WaitUntil(() => view.Body.enabled && intro.CurrentId == "OPN-WHISKY",
                System.TimeSpan.FromSeconds(8), () => Assert.Fail("Service did not finish."));
            for (int i = 0; i < 30 && !view.Opening.activeSelf; i++)
            {
                if (intro.ChoiceCount == 2) intro.Choose(answer);
                else if (intro.InLesson) intro.SkipLesson();
                else intro.Advance();
            }
            Assert.True(view.Opening.activeSelf);
            Assert.False(view.Room.activeSelf);
        }

        void AssertReturningMenu()
        {
            Assert.False(_view.titleViewRoot.activeInHierarchy);
            Assert.True(_view.modeSelectRoot.activeInHierarchy);
            Assert.True(_view.btnStory.isActiveAndEnabled);
            Assert.IsNull(_view.modeSelectRoot.transform.Find("BarRoom/RiverWindow"));
            Assert.AreEqual(1, _view.GetComponentsInChildren<CounterBartenderRig>().Length);
        }

        [UnityTest]
        public IEnumerator DoorBellRingsOnceAtBlackBeforeTakingTheSeat()
        {
            yield return LoadMenu();
            _menu.SendMessage("BeginEntry");
            Assert.NotNull(GameObject.Find("RiverWindow"));
            PortAudio.ResetPlayProbe();
            var sounds = new List<string>();
            var entry = typeof(GameMakerMainMenu).GetField("_entry", PrivateInstance);
            for (int tick = 0; tick < 120 && entry.GetValue(_menu) != null; tick++)
            {
                _advance(.05f, false);
                Assert.False(_view.modeSelectRoot.activeInHierarchy);
                if (PortAudio.PlayProbeCount == sounds.Count) continue;
                Assert.AreEqual(sounds.Count + 1, PortAudio.PlayProbeCount);
                sounds.Add(PortAudio.LastPlayedName);
                Assert.NotNull(PortAudio.ResolveClip(PortAudio.LastPlayedName));
                if (PortAudio.LastPlayedName != "snd_bar_bell") continue;
                var fade = GameObject.Find("EntryFade").GetComponent<Image>();
                Assert.True(fade.isActiveAndEnabled);
                Assert.AreEqual(Color.black, fade.color);
            }
            CollectionAssert.AreEqual(new[] { "snd_bar_latch", "snd_bar_bell", "snd_bar_seat" }, sounds);
            Assert.IsNull(entry.GetValue(_menu), "Entry did not finish within six seconds.");
            yield return null;
            yield return null;
            Assert.AreEqual("StoryIntro", SceneManager.GetActiveScene().name);
            Assert.False(PortSaveStore.StoryIntroSeen);
            yield return new WaitForSeconds(.35f);
            Assert.IsNull(Object.FindFirstObjectByType<BarStoryDissolve>());
            var dialogue = Object.FindFirstObjectByType<StoryIntroController>();
            Assert.NotNull(dialogue);
            yield return ReachMatchPrompt(dialogue, 0);
            Assert.False(PortSaveStore.StoryIntroSeen);
            dialogue.Advance();
            yield return null;
            Assert.AreEqual("GamePlay", SceneManager.GetActiveScene().name);
            Assert.True(PortSaveStore.StoryIntroSeen);
            Assert.AreEqual(GameModeKind.StoryFiftyRound, SessionRequest.PendingMode);
            Assert.True(SessionRequest.StoryIntroMatch);
        }

        [UnityTest]
        public IEnumerator FirstVisitSkipDoesNotUnlockModesOrSkipTheGreeting()
        {
            yield return LoadMenu();
            _menu.SendMessage("BeginEntry");
            for (int tick = 0; tick < 5; tick++) _advance(.1f, false);
            _advance(.05f, true);
            Assert.False(_view.modeSelectRoot.activeInHierarchy);
            yield return null;
            yield return null;
            Assert.AreEqual("StoryIntro", SceneManager.GetActiveScene().name);
            Assert.False(PortSaveStore.StoryIntroSeen);
            var intro = Object.FindFirstObjectByType<StoryIntroController>();
            yield return new WaitUntil(() => intro.ChoiceCount == 5,
                System.TimeSpan.FromSeconds(5), () => Assert.Fail("No order menu."));
            Assert.AreEqual("OPN-01", intro.CurrentId);
            Assert.AreEqual(5, intro.ChoiceCount);
        }

        [UnityTest]
        public IEnumerator LegacyIntroWithoutMatchPlaysBarConversationOnce()
        {
            yield return LoadMenu(seen: 1);
            _menu.SendMessage("BeginEntry");
            for (int tick = 0; tick < 5; tick++) _advance(.1f, false);
            _advance(.05f, true);
            Assert.False(_view.modeSelectRoot.activeInHierarchy);
            yield return null;
            yield return null;
            Assert.AreEqual("StoryIntro", SceneManager.GetActiveScene().name);
            var intro = Object.FindFirstObjectByType<StoryIntroController>();
            yield return ReachMatchPrompt(intro, 1);
            Assert.AreEqual(1, PlayerPrefs.GetInt(Seen), "The opening prompt is still waiting for input.");
            intro.Advance();
            yield return null;
            Assert.AreEqual("GamePlay", SceneManager.GetActiveScene().name);
            Assert.AreEqual(GameModeKind.StoryFiftyRound, SessionRequest.PendingMode);
            Assert.True(PortSaveStore.StoryIntroSeen);
            Assert.False(PortSaveStore.StoryFirstMatchDone);

            yield return LoadMenu(seen: PlayerPrefs.GetInt(Seen));
            _menu.SendMessage("BeginEntry");
            for (int tick = 0; tick < 5; tick++) _advance(.1f, false);
            _advance(.05f, true);
            AssertReturningMenu();
        }

        [UnityTest]
        public IEnumerator InspectorCanPreviewBothVisitsWithoutOverwritingTheSave()
        {
            var field = typeof(GameMakerMainMenu).GetField("_visitMode", PrivateInstance);
            yield return LoadMenu();
            Assert.AreEqual(GameMakerMainMenu.VisitMode.Saved, field.GetValue(_menu));
            field.SetValue(_menu, GameMakerMainMenu.VisitMode.Returning);
            SkipEntry();
            AssertReturningMenu();
            _menu.TestLaunchMode(GameModeKind.StoryFiftyRound);
            yield return null;
            PortSaveStore.StoryFirstMatchDone = true;
            Assert.AreEqual(0, PlayerPrefs.GetInt(Done));

            yield return LoadMenu(seen: 2, matchDone: true);
            field.SetValue(_menu, GameMakerMainMenu.VisitMode.First);
            SkipEntry();
            yield return null;
            yield return null;
            var intro = Object.FindFirstObjectByType<StoryIntroController>();
            Assert.NotNull(intro);
            yield return ReachMatchPrompt(intro, 1);
            intro.Advance();
            yield return null;
            Assert.AreEqual("GamePlay", SceneManager.GetActiveScene().name);
            Assert.AreEqual(2, PlayerPrefs.GetInt(Seen));
            Assert.AreEqual(1, PlayerPrefs.GetInt(Done));
            yield return LoadMenu();
            PortSaveStore.StoryIntroSeen = true;
            Assert.True(PortSaveStore.StoryIntroSeen, "Saved mode restores normal writes.");

            void SkipEntry()
            {
                _menu.SendMessage("BeginEntry");
                for (int i = 0; i < 5; i++) _advance(.1f, false);
                _advance(.05f, true);
            }
        }

        [UnityTest]
        public IEnumerator SkipThenBackAllowsAnotherEntryWithoutDuplicatingTheBartender()
        {
            yield return LoadMenu(seen: 1, matchDone: true);
            for (int visit = 0; visit < 2; visit++)
            {
                _menu.SendMessage("BeginEntry");
                for (int tick = 0; tick < 10; tick++) _advance(.05f, false);
                Assert.False(_view.titleViewRoot.activeInHierarchy);
                Assert.False(_view.modeSelectRoot.activeInHierarchy);
                _advance(.05f, true);
                AssertReturningMenu();
                Assert.True(PortSaveStore.StoryFirstMatchDone);
                Assert.AreEqual(1, PlayerPrefs.GetInt(Seen));
                _menu.SendMessage("HandleUiAction", "back");
                yield return null;
                Assert.True(_view.titleViewRoot.activeInHierarchy);
                Assert.False(_view.modeSelectRoot.activeInHierarchy);
            }
            typeof(GameMakerMainMenu).GetField("_visitMode", PrivateInstance)
                .SetValue(_menu, GameMakerMainMenu.VisitMode.First);
            _menu.SendMessage("BeginEntry");
            Assert.NotNull(GameObject.Find("RiverWindow"), "A reused room must respect the new inspector setting.");
            for (int i = 0; i < 5; i++) _advance(.1f, false);
            _advance(.05f, true);
            yield return null;
            Assert.AreEqual("StoryIntro", SceneManager.GetActiveScene().name);
        }
    }
}
