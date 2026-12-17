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
    public class BartenderDialogueTests
    {
        [UnityTest]
        public IEnumerator OpeningTalksBlinksAndListensWithoutLosingTheRig()
        {
            SceneManager.LoadScene("StoryIntro");
            yield return null;
            var intro = Object.FindFirstObjectByType<StoryIntroController>();
            var actor = intro.GetComponentInChildren<CounterBartenderRig>();
            Assert.NotNull(actor);
            Assert.False(actor.raycastTarget);
            Assert.AreEqual(1536, actor.mainTexture.width);
            Assert.False(intro.GetComponentInChildren<TavernDialogueFrame>(true).Compact);
            yield return new WaitUntil(() => intro.ChoiceCount == 5,
                System.TimeSpan.FromSeconds(5), () => Assert.Fail("Menu did not open."));
            bool open = false, closed = false, blink = false;
            float start = Time.time;
            while (Time.time - start < 4.5f)
            {
                open |= actor.MouthFrame != 0;
                closed |= actor.MouthFrame == 0;
                blink |= actor.PoseIndex == 1;
                yield return null;
            }
            Assert.True(open && closed && blink, $"open={open} closed={closed} blink={blink}");
            intro.Advance();
            Assert.AreEqual(5, intro.ChoiceCount);
            intro.Choose(3);
            yield return null;
            Assert.AreEqual(0, actor.MouthFrame);
            Assert.AreEqual(1, intro.GetComponentsInChildren<CounterBartenderRig>().Length);
            Assert.IsNull(intro.GetComponentInChildren<BartenderRig>());
            SceneManager.LoadScene("MainMenu");
            yield return null;
        }

        [UnityTest]
        public IEnumerator MatchHidesAndReusesPortraitBetweenLines()
        {
            SessionRequest.PendingMode = GameModeKind.StoryFiftyRound;
            SessionRequest.StoryIntroMatch = true;
            SceneManager.LoadScene("GamePlay");
            yield return null;
            var room = Object.FindFirstObjectByType<GameRoomController>();
            room.enabled = false;
            var dialogue = room.StorySession.Dialogue;
            dialogue.ShowMain("EVT-PLAYER-HIGH-01", "Bartender", "그 길을 보셨네요. 저도 거길 봤는데.", 5);
            yield return null;
            var frame = room.GetComponentInChildren<TavernDialogueFrame>();
            Assert.True(frame.Compact);
            Assert.False(frame.raycastTarget);
            Assert.IsTrue(room.StorySession.InputLocked());
            var actor = frame.GetComponentInChildren<BartenderRig>();
            Assert.NotNull(actor);
            dialogue.Skip();
            yield return null;
            Assert.False(frame.gameObject.activeInHierarchy);
            dialogue.ShowMain("EVT-BARTENDER-MISS-01", "Bartender", "내가 이걸 놓치네.", 5);
            yield return null;
            Assert.AreSame(actor, room.GetComponentInChildren<BartenderRig>());
            Assert.AreEqual(1, room.GetComponentsInChildren<TavernDialogueFrame>(true).Length);
            SceneManager.LoadScene("MainMenu");
            yield return null;
        }
    }
}
