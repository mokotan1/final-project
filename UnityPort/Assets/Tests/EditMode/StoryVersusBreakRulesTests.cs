using CushionChallenge.Story;
using NUnit.Framework;

namespace CushionChallenge.Tests
{
    public class StoryVersusBreakRulesTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void VisibleDialogue_BlocksShotAndShopUntilDismissed(bool reaction)
        {
            var session = new StoryVersusSession { IntroMatch = false };
            session.BeginFiftyRoundMatch();
            session.BreakPending = false;
            typeof(StoryVersusSession).GetProperty("PlayerScore").SetValue(session, 10000);
            if (reaction) session.Dialogue.QueueReaction("REACTION", "Wait", 4);
            else session.Dialogue.ShowMain("MAIN", "Bartender", "Wait", 4);

            Assert.True(session.InputLocked());
            Assert.False(session.IsHumanTurn());
            Assert.False(session.TryBeginShot(StoryTurnSide.Player));
            Assert.False(session.TryPurchaseItem(CushionChallenge.Rules.GameItemKind.RiskShot, true));
            Assert.AreEqual(10000, session.PlayerScore);
            session.Dialogue.Skip();
            Assert.False(session.InputLocked());
            Assert.True(session.TryPurchaseItem(CushionChallenge.Rules.GameItemKind.RiskShot, true));
            Assert.True(session.TryBeginShot(StoryTurnSide.Player));
        }

        [Test]
        public void BreakFoulRulesSuppressed_MatchesGameMakerPredicate()
        {
            Assert.IsTrue(StoryVersusBreakRules.BreakFoulRulesSuppressed(true, true));
            Assert.IsFalse(StoryVersusBreakRules.BreakFoulRulesSuppressed(true, false));
            Assert.IsFalse(StoryVersusBreakRules.BreakFoulRulesSuppressed(false, true));
        }

        [Test]
        public void TryShowBreakAssignDialogue_UsesBreakAssignCopy()
        {
            var session = new StoryVersusSession();
            session.IntroMatch = true;
            session.BeginFiftyRoundMatch();
            session.AssignBreakBreaker(StoryTurnSide.Ai);
            Assert.IsTrue(session.BreakAssignDialoguePending);
            Assert.IsTrue(session.TryShowBreakAssignDialogue());
            Assert.IsFalse(session.BreakAssignDialoguePending);
            Assert.IsTrue(session.Dialogue.HasVisibleDialogue);
        }
    }
}
