namespace CushionChallenge.Story
{
    /// <summary>scr_story_versus.gml story_versus_portrait_frame</summary>
    public static class StoryVersusPortraitFrame
    {
        public static int Resolve(string dialogueId)
        {
            if (string.IsNullOrEmpty(dialogueId))
                return 1;
            if (dialogueId.Contains("PLAYER-HIGH"))
                return 4;
            if (dialogueId.Contains("BARTENDER-FOUL") || dialogueId.Contains("BARTENDER-MISS"))
                return 3;
            if (dialogueId.Contains("BARTENDER-HIGH") || dialogueId.Contains("BARTENDER-SCORE"))
                return 2;
            if (dialogueId.Contains("PLAYER-SCORE") || dialogueId == "GENTLE")
                return 5;
            return 1;
        }
    }
}
