using System.Collections;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CushionChallenge.Tests.PlayMode
{
    public class IntroSettingsTests
    {
        Keyboard _keyboard;
        StoryIntroController _intro;
        float _timeScale;

        [UnitySetUp]
        public IEnumerator LoadOrder()
        {
            _timeScale = Time.timeScale;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            SceneManager.LoadScene("StoryIntro");
            yield return null;
            yield return null;
            _intro = Object.FindFirstObjectByType<StoryIntroController>();
            for (int i = 0; i < 18 && _intro.ChoiceCount == 0; i++)
                _intro.SendMessage("HandMenu", .1f);
            Assert.AreEqual(5, _intro.ChoiceCount);
        }

        [UnityTearDown]
        public IEnumerator UnloadIntro()
        {
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
            Assert.False(SettingsPanel.IsOpen);
            Assert.AreEqual(_timeScale, Time.timeScale);
        }

        IEnumerator Tap(Key key)
        {
            // Drive one dynamic input tick in script execution order. In batch
            // mode the editor can consume queued keys before the game sees them.
            yield return null;
            _keyboard.MakeCurrent();
            InputState.Change(_keyboard, new KeyboardState(key), InputUpdateType.Dynamic);
            Assert.True(_keyboard[key].wasPressedThisFrame, key.ToString());
            _intro.GetComponentInChildren<SettingsPanel>().SendMessage("Update");
            _intro.SendMessage("Update");
            InputState.Change(_keyboard, new KeyboardState(), InputUpdateType.Dynamic);
            yield return null;
        }

        void FinishService()
        {
            for (int i = 0; i < 61 && _intro.CurrentId == "OPN-01"; i++)
                _intro.SendMessage("Serve", .1f);
            Assert.AreEqual("OPN-BEER", _intro.CurrentId);
        }

        [UnityTest]
        public IEnumerator EscapeProtectsOrderPreparationAndDialogue()
        {
            yield return Tap(Key.Escape);
            Assert.True(SettingsPanel.IsOpen);
            Assert.NotNull(Object.FindFirstObjectByType<GameMakerSettingsView>());
            yield return Tap(Key.Digit2);
            yield return Tap(Key.Escape);
            Assert.False(SettingsPanel.IsOpen);
            Assert.AreEqual(5, _intro.ChoiceCount);

            _intro.Choose(1);
            for (int i = 0; i < 33; i++) _intro.SendMessage("Serve", .1f);
            yield return Tap(Key.Escape);
            Assert.True(SettingsPanel.IsOpen);
            // The clip would finish in 0.33 seconds without the pause.
            yield return new WaitForSecondsRealtime(.55f);
            Assert.NotNull(_intro.GetComponentInChildren<DrinkPreparationGraphic>());
            yield return Tap(Key.Escape);
            FinishService();

            yield return Tap(Key.Escape);
            yield return Tap(Key.Enter);
            Assert.AreEqual("OPN-BEER", _intro.CurrentId);
            Assert.True(SettingsPanel.IsOpen);
            // Leave the overlay open to exercise scene cleanup in UnloadIntro.
        }

        [UnityTest]
        public IEnumerator EscapeOpensSettingsInsteadOfSkippingTheLesson()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("The lesson video needs a graphics device.");
            _intro.Choose(1);
            FinishService();
            for (int i = 0; i < 35 && !_intro.InLesson; i++)
            {
                if (_intro.ChoiceCount == 2) _intro.Choose(1);
                else _intro.Advance();
            }
            Assert.True(_intro.InLesson);
            yield return Tap(Key.Escape);
            Assert.True(SettingsPanel.IsOpen);
            yield return Tap(Key.Space);
            Assert.True(_intro.InLesson);
            yield return Tap(Key.Escape);
            Assert.True(_intro.InLesson);
            yield return Tap(Key.Space);
            Assert.AreEqual("OPN-06", _intro.CurrentId);
        }
    }
}
