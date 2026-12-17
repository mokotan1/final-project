using CushionChallenge.Core;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests
{
    public class PortDisplayTests
    {
        static readonly string[] Keys = { "display.width", "display.height", "display.mode", "display.vsync" };
        readonly int?[] _previous = new int?[Keys.Length];

        [SetUp]
        public void SavePreferences()
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                _previous[i] = PlayerPrefs.HasKey(Keys[i]) ? PlayerPrefs.GetInt(Keys[i]) : (int?)null;
                PlayerPrefs.DeleteKey(Keys[i]);
            }
        }

        [TearDown]
        public void RestorePreferences()
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                if (_previous[i].HasValue) PlayerPrefs.SetInt(Keys[i], _previous[i].Value);
                else PlayerPrefs.DeleteKey(Keys[i]);
            }
            PlayerPrefs.Save();
        }

        [TestCase(FullScreenMode.Windowed, true)]
        [TestCase(FullScreenMode.FullScreenWindow, false)]
        [TestCase(FullScreenMode.ExclusiveFullScreen, true)]
        public void ApplySavesChoiceWithoutResizingEditor(FullScreenMode mode, bool vsync)
        {
            var before = new Vector2Int(Screen.width, Screen.height);
            var options = PortDisplay.Resolutions(mode);
            Assert.IsNotEmpty(options);
            CollectionAssert.AllItemsAreUnique(options);
            Assert.True(options.TrueForAll(size => size.x > 0 && size.y > 0));
            var size = options[options.Count / 2];
            PortDisplay.Apply(size, mode, vsync);
            Assert.AreEqual(size.x, PlayerPrefs.GetInt("display.width"));
            Assert.AreEqual(size.y, PlayerPrefs.GetInt("display.height"));
            Assert.AreEqual(size, PortDisplay.Size);
            Assert.AreEqual(mode, PortDisplay.Mode);
            Assert.AreEqual(vsync, PortDisplay.VSync);
            Assert.AreEqual(before, new Vector2Int(Screen.width, Screen.height));
        }

        [Test]
        public void UnsupportedSavedModeAndResolutionFallBackToAvailableChoices()
        {
            PlayerPrefs.SetInt("display.mode", -1);
            PlayerPrefs.SetInt("display.width", 50000);
            PlayerPrefs.SetInt("display.height", 50000);
            Assert.AreEqual(FullScreenMode.FullScreenWindow, PortDisplay.Mode);
            CollectionAssert.Contains(PortDisplay.Resolutions(PortDisplay.Mode), PortDisplay.Size);

            PortDisplay.Apply(Vector2Int.zero, FullScreenMode.Windowed, false);
            Assert.AreEqual(PortDisplay.Resolutions(FullScreenMode.Windowed)[0], PortDisplay.Size);
        }
    }
}
