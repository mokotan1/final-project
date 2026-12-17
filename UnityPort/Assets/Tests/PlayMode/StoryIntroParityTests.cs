using System.Collections;
using System.Linq;
using CushionChallenge.Core;
using CushionChallenge.Story;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CushionChallenge.Tests.PlayMode
{
    public class StoryIntroParityTests
    {
        [UnityTest]
        public IEnumerator FiveDrinksAppearOnlyAfterBlackoutAndBothRepliesReachTheMatchPrompt()
        {
            string[] drinks = { "Cocktail", "Beer", "Whisky", "Vodka", "Gin" };
            var preparation = new (int firstFrame, string first, int secondFrame, string second)[]
            {
                (6, "snd_shaker", 20, "snd_spirit_pour"),
                (10, "snd_beer_pour", 0, null),
                (5, "snd_ice", 10, "snd_spirit_pour"),
                (10, "snd_spirit_pour", 0, null),
                (8, "snd_spirit_pour", 25, "snd_ice")
            };
            for (int index = 0; index < drinks.Length; index++)
            {
                SceneManager.LoadScene("StoryIntro");
                yield return null;
                yield return null;
                var intro = Object.FindFirstObjectByType<StoryIntroController>();
                var v = intro.GetComponentInChildren<StoryIntroView>();
                Assert.AreSame(v, StoryIntroUiBuilder.Build(intro.transform, out var speaker, out var body));
                Assert.AreEqual(1, intro.GetComponentsInChildren<CounterBartenderRig>().Length);
                Assert.Zero(intro.ChoiceCount);
                intro.Choose(1);
                Assert.False(v.Drink.enabled);
                var room = (RectTransform)v.Room.transform;
                var topLeft = new Vector2(room.rect.xMin, room.rect.yMax);
                for (int f = 0; f < 18 && intro.ChoiceCount == 0; f++)
                {
                    intro.SendMessage("HandMenu", .1f);
                    if (f == 9)
                    {
                        v.Offer(24 / 38.4f);
                        Assert.True(v.Cover.enabled);
                        var outer = v.Menu.TransformPoint(new Vector3(v.Menu.rect.xMax, 0, 0));
                        var edge = (Vector2)room.InverseTransformPoint(outer) - topLeft;
                        Assert.AreEqual(526 + 20 * .63f, edge.x, .5f, "Free edge should meet the curled fingers.");
                        Assert.AreEqual(-466, edge.y, .5f);
                    }
                    if (f == 12)
                    {
                        v.Offer(.8075f);
                        var spine = v.Menu.Find("Spine").GetComponent<UnityEngine.UI.RawImage>();
                        Assert.True(spine.isActiveAndEnabled);
                        Assert.AreEqual("OrderSpine", spine.texture.name);
                        Assert.False(spine.raycastTarget);
                        Assert.Greater(spine.rectTransform.rect.width * v.Menu.localScale.x, 24,
                            "The binding must stay visible when the menu turns edge-on.");
                        Assert.False(room.Find("Thumb").gameObject.activeSelf, "Release before turning.");
                    }
                    if (f != 5) continue;
                    var behind = v.Room.transform.Find("Gesture");
                    var front = v.Room.transform.Find("Thumb");
                    Assert.True(v.Cover.enabled && behind.gameObject.activeSelf && front.gameObject.activeSelf);
                    Assert.Less(behind.GetSiblingIndex(), v.Menu.GetSiblingIndex());
                    Assert.Greater(front.GetSiblingIndex(), v.Menu.GetSiblingIndex());
                    Assert.NotNull(behind.GetComponent<CounterPoseGraphic>().mainTexture);
                }
                Assert.True(v.Page.gameObject.activeInHierarchy);
                Assert.False(v.Cover.enabled);
                Assert.False(v.Menu.Find("Spine").GetComponent<UnityEngine.UI.RawImage>().enabled);
                Assert.AreEqual(Vector3.one, v.Page.rectTransform.localScale);
                var pageOrigin = (Vector2)room.InverseTransformPoint(v.Menu.TransformPoint(
                    new Vector3(v.Menu.rect.xMin, v.Menu.rect.yMax, 0))) - topLeft;
                Assert.AreEqual(584, pageOrigin.x, .5f);
                Assert.AreEqual(-24, pageOrigin.y, .5f);
                Assert.IsEmpty(v.Room.GetComponentsInChildren<CounterPoseGraphic>());
                Assert.NotNull(v.Page.texture);
                Assert.NotNull(v.Cover.texture);
                Assert.IsFalse(v.Replies.activeSelf);
                Assert.IsNull(v.Room.transform.Find("Chalkboard"));
                Assert.AreEqual("BarRiverWindow", v.Room.transform.Find("RiverWindow")
                    .GetComponent<UnityEngine.UI.RawImage>().texture.name);
                Assert.AreEqual(5, intro.ChoiceCount);
                Assert.AreEqual(5, v.Rows.Count(row => row.gameObject.activeSelf));
                Assert.False(v.Coaster.enabled || v.Drink.enabled || v.Opening.activeSelf);
                intro.Advance();
                intro.Choose(-1);
                Assert.AreEqual("OPN-01", intro.CurrentId);
                PortAudio.ResetPlayProbe();
                intro.Choose(index);
                intro.Choose((index + 1) % 5);
                intro.Advance();
                Assert.AreEqual(0, intro.ChoiceCount);
                Assert.False(v.Drink.enabled);
                Assert.AreEqual("Drink" + drinks[index], v.Drink.texture.name);
                Assert.AreEqual("snd_ui_click", PortAudio.LastPlayedName);
                var cues = preparation[index];
                bool blinked = false, reopened = false;
                // Drive the same service timeline without a real-time wait for every glass.
                for (int frame = 1; frame <= 61; frame++)
                {
                    intro.SendMessage("Serve", .1f);
                    if (frame == cues.firstFrame - 1) Assert.AreEqual(1, PortAudio.PlayProbeCount);
                    if (frame == cues.firstFrame)
                    {
                        Assert.AreEqual(2, PortAudio.PlayProbeCount);
                        Assert.AreEqual(cues.first, PortAudio.LastPlayedName);
                        if (index == 4) Assert.AreEqual(1.08f, PortAudio.LastPlayedPitch);
                    }
                    if (frame == cues.secondFrame - 2) Assert.AreEqual(2, PortAudio.PlayProbeCount);
                    if (frame == cues.secondFrame)
                    {
                        Assert.AreEqual(3, PortAudio.PlayProbeCount);
                        Assert.AreEqual(cues.second, PortAudio.LastPlayedName);
                    }
                    if (frame >= 5 && frame <= 36)
                    {
                        Assert.AreEqual(Color.black, v.Fade.color);
                        Assert.False(v.Panel.activeSelf);
                        Assert.False(v.Menu.gameObject.activeSelf);
                        var cutscene = v.Fade.GetComponentInChildren<DrinkPreparationGraphic>(true);
                        Assert.NotNull(cutscene);
                        Assert.True(cutscene.isActiveAndEnabled);
                        Assert.AreEqual(drinks[index], cutscene.mainTexture.name);
                        blinked |= cutscene.IsBlinking;
                        reopened |= blinked && !cutscene.IsBlinking;
                        if (frame == 15)
                        {
                            intro.Choose((index + 1) % 5);
                            intro.Advance();
                            Assert.AreEqual("OPN-01", intro.CurrentId);
                            Assert.Zero(intro.ChoiceCount);
                        }
                    }
                    if (frame == 44)
                    {
                        var cutscene = v.Fade.GetComponentInChildren<DrinkPreparationGraphic>(true);
                        Assert.True(cutscene == null || !cutscene.isActiveAndEnabled);
                        Assert.True(v.Drink.enabled);
                        Assert.AreEqual(Color.clear, v.Fade.color);
                        Assert.Greater(v.Drink.rectTransform.anchoredPosition.y, -350);
                    }
                    if (frame == 46 || frame == 49 || frame == 56)
                    {
                        var fingers = room.Find("Fingers");
                        Assert.Less(room.Find("Sleeve").GetSiblingIndex(), v.Drink.transform.GetSiblingIndex());
                        Assert.Greater(fingers.GetSiblingIndex(), v.Drink.transform.GetSiblingIndex());
                        Assert.AreEqual(frame != 56, fingers.gameObject.activeSelf, "Release only after landing.");
                        var foot = v.Drink.rectTransform.anchoredPosition + new Vector2(64, -89 * 1.6f);
                        if (frame == 46) Assert.AreEqual(new Vector2(480, -463), foot, "Close before lift.");
                        if (frame == 49) Assert.Greater(foot.y, -450, "Lift clear of the counter.");
                        if (frame == 56) Assert.AreEqual(new Vector2(425, -554), foot, "Release on the coaster.");
                    }
                    if (frame == 52) Assert.AreNotEqual("snd_bar_clink", PortAudio.LastPlayedName);
                    if (frame == 54) Assert.AreEqual("snd_bar_clink", PortAudio.LastPlayedName);
                    if (intro.CurrentId != "OPN-01") break;
                }
                Assert.True(reopened, drinks[index] + " should blink and reopen during preparation.");
                Assert.AreEqual(cues.second == null ? 3 : 4, PortAudio.PlayProbeCount, "Click, preparation, glass contact");
                Assert.AreEqual(-554 + 89 * 1.6f, v.Drink.rectTransform.anchoredPosition.y, .01);
                Assert.AreEqual("OPN-" + drinks[index].ToUpperInvariant(), intro.CurrentId);
                int answer = index % 2;
                var rows = StoryDialogueDatabase.Entries;
                var path = rows.Where(r => r.id == intro.CurrentId).ToList();
                foreach (var trigger in new[] { "small_talk", answer == 0 ? "experienced" : "beginner", "lesson_intro" })
                    path.AddRange(rows.Where(r => r.trigger == trigger));
                CollectionAssert.AreEqual(
                    new[] { "OPN-BET", "OPN-LOSE", "OPN-TWIST", "OPN-COLORS", "OPN-SPECIAL", "OPN-SHOW" },
                    path.Where(r => r.trigger == "lesson_intro").Select(r => r.id),
                    "Both replies should lead to the same wager and demonstration.");
                foreach (var row in path)
                {
                    Assert.AreEqual(row.id, intro.CurrentId);
                    Assert.AreEqual(row.speaker, speaker.text);
                    Assert.AreEqual(row.line, body.text.Replace("\n", " "));
                    Assert.LessOrEqual(body.preferredHeight, body.rectTransform.rect.height + 1, row.id);
                    Assert.True(v.Actor.isActiveAndEnabled && v.Drink.enabled && v.Coaster.enabled);
                    Assert.AreEqual(row.id == "OPN-ASK", v.Replies.activeSelf);
                    Assert.False(row.id == "OPN-YES" || row.id == "OPN-NO", "Do not echo the chosen answer.");
                    StringAssert.DoesNotContain("두 배", row.line, "Only B demonstrates the multiplier.");
                    if (row.speaker == "플레이어") Assert.AreEqual(0, v.Actor.MouthFrame);
                    if (row.id == "OPN-TAP")
                    {
                        yield return new WaitForSeconds(.43f);
                        Assert.AreEqual(1, v.Room.GetComponentsInChildren<CounterPoseGraphic>().Length);
                        yield return new WaitForSeconds(1.08f);
                        Assert.IsEmpty(v.Room.GetComponentsInChildren<CounterPoseGraphic>());
                    }
                    if (row.id == "OPN-ASK")
                    {
                        Assert.AreEqual(2, intro.ChoiceCount);
                        Assert.AreEqual(2, v.Rows.Count(r => r.gameObject.activeSelf));
                        intro.Advance();
                        Assert.AreEqual(row.id, intro.CurrentId);
                        Assert.AreSame(v.Replies.transform, v.Rows[5 + answer].parent);
                        intro.Choose(answer);
                        Assert.AreEqual(answer == 0 ? "OPN-TAP" : "OPN-TEACH", intro.CurrentId);
                    }
                    else intro.Advance();
                }
                Assert.True(intro.InLesson);
                Assert.False(v.Opening.activeSelf);
                intro.Advance();
                Assert.True(intro.InLesson);
                if (index < 2) // Exercise the text fallback once for each reply.
                {
                    intro.SendMessage("UseDialogueFallback");
                    foreach (var row in rows.Where(r => r.trigger == "house_rules"))
                    {
                        Assert.AreEqual(row.id, intro.CurrentId);
                        Assert.AreNotEqual("OPN-06", intro.CurrentId, "Save acceptance for the match prompt.");
                        Assert.LessOrEqual(body.preferredHeight, body.rectTransform.rect.height + 1, row.id);
                        intro.Advance();
                    }
                }
                else intro.SkipLesson();
                Assert.True(v.Opening.activeSelf);
                Assert.False(v.Room.activeSelf);
                var acceptance = rows.Single(r => r.trigger == "match_prompt");
                Assert.AreEqual("OPN-06", acceptance.id);
                Assert.AreEqual(acceptance.id, intro.CurrentId);
                Assert.AreEqual("플레이어", acceptance.speaker);
                Assert.True(v.Acceptance.isActiveAndEnabled && v.Prompt.isActiveAndEnabled);
                Assert.AreNotSame(v.Acceptance, v.Prompt);
                Assert.AreEqual(acceptance.line, v.Acceptance.text);
                Assert.LessOrEqual(v.Acceptance.preferredWidth, v.Acceptance.rectTransform.rect.width + 1);
                Assert.IsNotEmpty(v.Prompt.text);
                Assert.AreEqual("StoryIntro", SceneManager.GetActiveScene().name);
            }
            PortAudio.ResetPlayProbe();
            SceneManager.LoadScene("MainMenu");
            yield return null;
        }
    }
}
