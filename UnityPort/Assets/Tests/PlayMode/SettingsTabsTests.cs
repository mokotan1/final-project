using System.Collections;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;
using System.Reflection;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CushionChallenge.Tests.PlayMode
{
    public class SettingsTabsTests
    {
        static readonly string[] Keys = {
            "record.audio_volume", "record.sfx_volume", "record.bgm_volume", "record.language",
            "display.mode", "display.width", "display.height", "display.vsync"
        };
        readonly int?[] _previous = new int?[Keys.Length];
        SettingsTabs _tabs;
        int _sync;

        [SetUp]
        public void SetUp()
        {
            _sync = QualitySettings.vSyncCount;
            for (int i = 0; i < Keys.Length; i++)
                _previous[i] = PlayerPrefs.HasKey(Keys[i]) ? PlayerPrefs.GetInt(Keys[i]) : (int?)null;
            GameMakerMenuScreenSize.SetCaptureSize(1280, 720);
        }

        [TearDown]
        public void TearDown()
        {
            GameMakerMenuScreenSize.ClearCaptureSize();
            QualitySettings.vSyncCount = _sync;
            PortSaveStore.AudioVolumePercent = _previous[0] ?? 100;
            PortSaveStore.SfxVolumePercent = _previous[1] ?? 100;
            PortSaveStore.BgmVolumePercent = _previous[2] ?? 100;
            for (int i = 0; i < Keys.Length; i++)
                if (_previous[i].HasValue) PlayerPrefs.SetInt(Keys[i], _previous[i].Value);
                else PlayerPrefs.DeleteKey(Keys[i]);
            PlayerPrefs.Save();
        }

        // Feed the same GUI coordinates as the input adapter, without requiring a focused Game view.
        static SettingsTabs Panel(MonoBehaviour owner) => (SettingsTabs)owner.GetType()
            .GetField("_tabs", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(owner);

        void Click(int x, int y)
        {
            var gui = new Vector2(x, y);
            _tabs.ProcessPointer(gui, true, true);
            _tabs.ProcessPointer(gui, false, false);
        }

        [UnityTest]
        public IEnumerator GameplayFitsTheHudAfterAspectChanges()
        {
            SessionRequest.PendingMode = GameModeKind.Endless;
            SceneManager.LoadScene("GamePlay");
            yield return null;
            var cam = Camera.main;
            var oldTarget = cam.targetTexture;
            RenderTexture target = null;
            try
            {
                foreach (var size in new[] { new Vector2Int(1280, 1024), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                {
                    if (target != null) { cam.targetTexture = oldTarget; Object.Destroy(target); }
                    target = new RenderTexture(size.x, size.y, 24);
                    cam.targetTexture = target;
                    cam.aspect = (float)size.x / size.y;
                    GameMakerMenuScreenSize.SetCaptureSize(size.x, size.y);
                    yield return null;
                    var screen = cam.WorldToScreenPoint(new Vector3(160, 90, 0));
                    Assert.That(GameMakerGuiMatrix.ScreenToGui(screen).x, Is.EqualTo(160).Within(.1f));
                    Assert.That(GameMakerGuiMatrix.ScreenToGui(screen).y, Is.EqualTo(630).Within(.1f));
                    var room = CueAimController.ScreenPointerToRoom(cam, screen);
                    Assert.That(room.x, Is.EqualTo(160).Within(.1f));
                    Assert.That(room.y, Is.EqualTo(630).Within(.1f));
                }
            }
            finally
            {
                cam.targetTexture = oldTarget;
                if (target != null) Object.Destroy(target);
                cam.ResetAspect();
            }
            SceneManager.LoadScene("MainMenu");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TitleAndPauseShareVolumesAndOnlyApplyConfirmedDisplayChanges()
        {
            SceneManager.LoadScene("MainMenu");
            for (int i = 0; i < 25; i++) yield return null;
            var title = Object.FindFirstObjectByType<GameMakerMainMenu>();
            title.TestOpenSettings();
            _tabs = Panel(title);
            Assert.True(title.SettingsOpen);
            Click(660, 277);
            Click(580, 357);
            Click(740, 437);
            Click(858, 357);
            Assert.AreEqual(50, PortSaveStore.AudioVolumePercent);
            Assert.AreEqual(30, PortSaveStore.SfxVolumePercent);
            Assert.AreEqual(75, PortSaveStore.BgmVolumePercent);
            _tabs.ProcessPointer(new Vector2(580, 437), true, true);
            _tabs.ProcessPointer(new Vector2(950, 357), false, true);
            _tabs.ProcessPointer(new Vector2(950, 357), false, false);
            Assert.AreEqual(100, PortSaveStore.BgmVolumePercent);
            Assert.AreEqual(30, PortSaveStore.SfxVolumePercent);
            var oldSync = PortDisplay.VSync;
            Click(800, 185);
            Click(oldSync ? 550 : 850, 437);
            Assert.AreEqual(oldSync, PortDisplay.VSync, "Do not commit pending changes on selection.");
            Click(518, 577);
            for (int i = 0; i < 8; i++) yield return null;
            Assert.False(title.SettingsOpen);
            Assert.AreEqual(oldSync, PortDisplay.VSync);

            SessionRequest.PendingMode = GameModeKind.Endless;
            SceneManager.LoadScene("GamePlay");
            yield return null;
            var pause = Object.FindFirstObjectByType<SettingsPanel>();
            pause.Show();
            _tabs = Panel(pause);
            Assert.AreEqual("30%", GameObject.Find("EffectsValue").GetComponent<Text>().text);
            Click(800, 185);
            Assert.IsTrue(SettingsPanel.IsOpen);
            Assert.NotNull(GameObject.Find("DisplayPage"));
#if UNITY_EDITOR
            Click(900, 277);
            Click(965, 357);
            string size = GameObject.Find("DisplayPage/Size").GetComponent<Text>().text;
            Click(oldSync ? 550 : 850, 437);
            Click(880, 577);
            Assert.AreEqual(FullScreenMode.FullScreenWindow, PortDisplay.Mode);
            Assert.AreEqual(!oldSync, PortDisplay.VSync);
            Assert.AreEqual(!oldSync, QualitySettings.vSyncCount != 0);
            Assert.AreEqual(size, $"{PortDisplay.Size.x} x {PortDisplay.Size.y}");
#endif
            Click(640, 577);
            for (int i = 0; i < 8; i++) yield return null;
            Assert.False(SettingsPanel.IsOpen);
            SceneManager.LoadScene("MainMenu");
            yield return null;
        }
    }
}
