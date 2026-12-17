using System.Collections;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Physics;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CushionChallenge.Tests.PlayMode
{
    public class AudioSettingsTests
    {
        const string Master = "record.audio_volume";
        const string Sfx = "record.sfx_volume";
        const string Bgm = "record.bgm_volume";
        int? _master, _sfx, _bgm;

        static int? Read(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;

        [SetUp]
        public void SaveVolumes()
        {
            _master = Read(Master);
            _sfx = Read(Sfx);
            _bgm = Read(Bgm);
        }

        [TearDown]
        public void RestoreVolumes()
        {
            PortAudio.StopSfx("snd_slot_spin");
            PortAudio.ResetPlayProbe();
            PortSaveStore.AudioVolumePercent = _master ?? 100;
            PortSaveStore.SfxVolumePercent = _sfx ?? 100;
            PortSaveStore.BgmVolumePercent = _bgm ?? 100;
            if (!_master.HasValue) PlayerPrefs.DeleteKey(Master);
            if (!_sfx.HasValue) PlayerPrefs.DeleteKey(Sfx);
            if (!_bgm.HasValue) PlayerPrefs.DeleteKey(Bgm);
            PlayerPrefs.Save();
        }

        [Test]
        public void ExistingMasterSurvivesIndependentChannelSettings()
        {
            PlayerPrefs.SetInt(Master, 36);
            PlayerPrefs.DeleteKey(Sfx);
            PlayerPrefs.DeleteKey(Bgm);
            Assert.AreEqual(36, PortSaveStore.AudioVolumePercent);
            Assert.AreEqual(100, PortSaveStore.SfxVolumePercent);
            Assert.AreEqual(100, PortSaveStore.BgmVolumePercent);
            PortSaveStore.SfxVolumePercent = -10;
            PortSaveStore.BgmVolumePercent = 125;
            Assert.AreEqual(0, Read(Sfx));
            Assert.AreEqual(100, Read(Bgm));
            Assert.AreEqual(36, Read(Master));
        }

        [UnityTest]
        public IEnumerator MusicFollowsTheRoomAndBallAudioFollowsLiveMotion()
        {
            PortSaveStore.AudioVolumePercent = PortSaveStore.SfxVolumePercent = 100;
            SceneManager.LoadScene("StoryIntro");
            yield return new WaitForSeconds(.8f);
            var music = GameObject.Find("PortBgm").GetComponent<AudioSource>();
            Assert.AreEqual("bgm_cozy_puzzle", music.clip.name);
            SessionRequest.PendingMode = GameModeKind.Endless;
            SceneManager.LoadScene("GamePlay");
            yield return new WaitForSeconds(.8f);
            Assert.AreEqual("bgm_blue_felt", music.clip.name);
            var room = GameRoomController.Instance;
            var a = room.transform.Find("PlayerBall").GetComponent<BilliardBallMotor>();
            var b = room.transform.Find("TargetBall").GetComponent<BilliardBallMotor>();
            a.transform.position = new Vector3(500, 360);
            b.transform.position = new Vector3(531, 360);
            a.Shoot(Vector2.right, 12);
            PortAudio.ResetPlayProbe();
            BilliardLivePhysics.StepWorld(new[] { a, b }, null);
            Assert.AreEqual("snd_ball_hit", PortAudio.LastPlayedName);
            Assert.AreEqual(1, PortAudio.PlayProbeCount);
            room.SendMessage("LateUpdate");
            var loop = room.GetComponent<AudioSource>();
            Assert.True(loop.loop);
            Assert.AreEqual("snd_ball_roll", loop.clip.name);
            Assert.Greater(loop.volume, 0);
            bool playingWithDevice = loop.isPlaying;
            float pitch = loop.pitch;
            a.Stop();
            b.Shoot(Vector2.right, 3);
            PortSaveStore.SfxVolumePercent = 0;
            room.SendMessage("LateUpdate");
            Assert.AreEqual(0, loop.volume);
            Assert.Less(loop.pitch, pitch);
            PortSaveStore.SfxVolumePercent = 100;
            var settings = room.GetComponentInChildren<SettingsPanel>();
            settings.Show();
            room.SendMessage("LateUpdate");
            Assert.False(loop.isPlaying);
            settings.Hide();
            room.SendMessage("LateUpdate");
            Assert.Greater(loop.volume, 0);
            if (playingWithDevice) Assert.True(loop.isPlaying);
            b.Stop();
            room.SendMessage("LateUpdate");
            Assert.False(loop.isPlaying);
            SceneManager.LoadScene("MainMenu");
            yield return new WaitForSeconds(.8f);
            Assert.True(loop == null);
            Assert.AreEqual("bgm_riverside", music.clip.name);
        }

        [UnityTest]
        public IEnumerator ChangesReachPlayingMusicAndEffectsWithoutRestartingMusic()
        {
            SceneManager.LoadScene("MainMenu");
            yield return new WaitForSeconds(.8f);
            PortSaveStore.AudioVolumePercent = 100;
            PortSaveStore.SfxVolumePercent = 100;
            PortSaveStore.BgmVolumePercent = 100;
            var music = GameObject.Find("PortBgm").GetComponent<AudioSource>();
            Assert.True(music.loop);
            Assert.AreEqual("bgm_riverside", music.clip.name);
            var musicGain = music.volume;
            Assert.Greater(musicGain, 0f);

            PortAudio.PlaySfx("snd_shot");
            PortAudio.PlaySfx("snd_cushion", 0.8f, 1.2f);
            PortAudio.PlayLoop("snd_slot_spin", 0.4f);
            var shot = GameObject.Find("PortAudio").GetComponent<AudioSource>();
            var hit = GameObject.Find("PortAudioPitch").GetComponent<AudioSource>();
            var spin = GameObject.Find("PortAudioLoop_snd_slot_spin").GetComponent<AudioSource>();
            PortSaveStore.AudioVolumePercent = 50;
            PortSaveStore.SfxVolumePercent = 25;
            Assert.AreEqual(0.125f, shot.volume, 0.0001f);
            Assert.AreEqual(0.1f, hit.volume, 0.0001f);
            Assert.AreEqual(0.05f, spin.volume, 0.0001f);
            Assert.AreEqual(0.5f * musicGain, music.volume, 0.0001f);
            PortSaveStore.BgmVolumePercent = 0;
            Assert.AreEqual(0f, music.volume);
            Assert.AreEqual(0.05f, spin.volume, 0.0001f);
            PortSaveStore.BgmVolumePercent = 40;
            PortSaveStore.AudioVolumePercent = 0;
            Assert.AreEqual(0f, music.volume);
            Assert.AreEqual(0f, spin.volume);
            PortSaveStore.AudioVolumePercent = 100;
            Assert.AreEqual(0.1f, spin.volume, 0.0001f);
            PortAudio.StopSfx("snd_slot_spin");

            SceneManager.LoadScene("MainMenu");
            yield return null;
            Assert.AreSame(music, GameObject.Find("PortBgm").GetComponent<AudioSource>());
            Assert.AreEqual(0.4f * musicGain, music.volume, 0.0001f);
        }
    }
}
