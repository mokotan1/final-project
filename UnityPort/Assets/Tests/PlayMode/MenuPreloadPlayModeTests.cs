using System.Collections;
using CushionChallenge.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CushionChallenge.Tests.PlayMode
{
    public class MenuPreloadPlayModeTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            MenuPreload.ResetForTests();
            PortAudio.ResetPlayProbe();
            MenuPreload.Enabled = true;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MenuPreload.ResetForTests();
            PortAudio.ResetPlayProbe();
            yield return null;
        }

        [UnityTest]
        public IEnumerator EnsureStarted_CompletesAcrossFrames_WithoutBlocking()
        {
            MenuPreload.EnsureStarted();
            Assert.IsFalse(MenuPreload.IsComplete, "should not finish synchronously on start");

            var frames = 0;
            while (!MenuPreload.IsComplete && frames < 180)
            {
                frames++;
                yield return null;
            }

            Assert.IsTrue(MenuPreload.IsComplete, "preload should finish within 180 frames");
            Assert.Greater(PortAudio.CachedClipCount, 0);
            Assert.AreEqual(0, PortAudio.PlayProbeCount, "silent warmup must not pollute probes");
        }
    }
}
