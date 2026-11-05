using CushionChallenge.Story;
using NUnit.Framework;

namespace CushionChallenge.Tests.EditMode
{
    public class StoryVersusPortraitFrameTests
    {
        [Test]
        public void PortraitFrameIdsMatchGmsScript()
        {
            Assert.AreEqual(4, StoryVersusPortraitFrame.Resolve("PLAYER-HIGH-1"));
            Assert.AreEqual(3, StoryVersusPortraitFrame.Resolve("BARTENDER-FOUL"));
            Assert.AreEqual(2, StoryVersusPortraitFrame.Resolve("BARTENDER-SCORE"));
            Assert.AreEqual(5, StoryVersusPortraitFrame.Resolve("GENTLE"));
            Assert.AreEqual(1, StoryVersusPortraitFrame.Resolve("OPN-01"));
        }
    }
}
