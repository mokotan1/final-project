using CushionChallenge.Core;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    public class MenuPreloadTests
    {
        [SetUp]
        public void SetUp()
        {
            MenuPreload.ResetForTests();
            PortAudio.ResetPlayProbe();
            PortAudio.SilentWarmupMode = false;
            MenuPreload.Enabled = true;
        }

        [TearDown]
        public void TearDown()
        {
            PortAudio.SilentWarmupMode = false;
            MenuPreload.ResetForTests();
            PortAudio.ResetPlayProbe();
        }

        [Test]
        public void FlushRemaining_LoadsAllSfx_IntoCache_AndLoadStateLoaded()
        {
            MenuPreload.FlushRemaining();

            Assert.IsTrue(MenuPreload.IsComplete);
            Assert.GreaterOrEqual(PortAudio.CachedClipCount, MenuPreload.SfxNames.Length);

            foreach (var name in MenuPreload.SfxNames)
            {
                Assert.IsTrue(PortAudio.TryGetCached(name, out var clip), name);
                Assert.IsNotNull(clip, name);
                Assert.AreEqual(AudioDataLoadState.Loaded, clip.loadState, name);
            }
        }

        [Test]
        public void PlaySfx_AfterPreload_IsCacheHit()
        {
            MenuPreload.FlushRemaining();
            PortAudio.ResetPlayProbe();

            PortAudio.PlaySfx("snd_cushion", 0.42f, 1f);

            Assert.IsTrue(PortAudio.LastResolveWasCacheHit);
            Assert.AreEqual("snd_cushion", PortAudio.LastPlayedName);
            Assert.AreEqual(1, PortAudio.PlayProbeCount);
        }

        [Test]
        public void FlushRemaining_Twice_IsIdempotent()
        {
            MenuPreload.FlushRemaining();
            var count = PortAudio.CachedClipCount;
            Assert.IsTrue(MenuPreload.IsComplete);

            MenuPreload.FlushRemaining();
            Assert.IsTrue(MenuPreload.IsComplete);
            Assert.AreEqual(count, PortAudio.CachedClipCount);
        }

        [Test]
        public void EnsureComplete_FromGameplayFallback_Completes()
        {
            Assert.IsFalse(MenuPreload.IsComplete);
            MenuPreload.EnsureComplete();
            Assert.IsTrue(MenuPreload.IsComplete);
        }

        [Test]
        public void TickBudget_EventuallyCompletes()
        {
            var guard = 0;
            while (!MenuPreload.IsComplete && guard++ < 200)
                MenuPreload.TickBudget(1f); // generous budget per tick

            Assert.IsTrue(MenuPreload.IsComplete);
            Assert.Less(guard, 200);
        }

        [Test]
        public void FontWarmup_RequestsExpectedCharsAndSizes()
        {
            MenuPreload.FlushRemaining();

            Assert.AreEqual(MenuPreload.FontWarmupChars, MenuPreload.LastFontWarmupChars);
            CollectionAssert.AreEqual(MenuPreload.FontWarmupSizes, MenuPreload.LastFontWarmupSizes);
            Assert.Greater(MenuPreload.FontWarmupRequestCount, 0);
            CollectionAssert.Contains(MenuPreload.LastFontWarmupSizes, 33);
            CollectionAssert.Contains(MenuPreload.LastFontWarmupSizes, 44);
        }

        [Test]
        public void SilentWarmup_DoesNotPollutePlayProbes()
        {
            PortAudio.ResetPlayProbe();
            MenuPreload.FlushRemaining();

            Assert.AreEqual(0, PortAudio.PlayProbeCount);
            Assert.AreEqual("", PortAudio.LastPlayedName);
        }

        [Test]
        public void StartingPreloadTwice_IsSafe()
        {
            MenuPreload.EnsureComplete();
            MenuPreload.EnsureStarted();
            MenuPreload.FlushRemaining();
            Assert.IsTrue(MenuPreload.IsComplete);
        }
    }
}
