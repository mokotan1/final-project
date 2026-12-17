namespace CushionChallenge.Story
{
    public class StoryReactionCounters
    {
        public int PlayerFoul;
        public int PlayerMiss;
        public int PlayerHigh;
        public int Close;
        public int BartenderFoul;
        public int BartenderHigh;
    }

    /// <summary>story_versus_react_to_shot (intro match only).</summary>
    public static class StoryReactiveDialogue
    {
        public static void ReactToShot(
            StoryReactionCounters counters,
            StoryDialogueRuntime dialogue,
            StoryTurnSide turn,
            int points,
            bool foul,
            int playerScore,
            int aiScore,
            bool fiftyRoundMatch,
            bool introMatch)
        {
            if (!introMatch)
                return;

            string id;
            string text;
            if (turn == StoryTurnSide.Player)
            {
                if (foul)
                {
                    if (counters.PlayerFoul % 2 == 0)
                    {
                        id = "EVT-PLAYER-FOUL-01";
                        text = "아, 흰 공에 닿았어요.";
                    }
                    else
                    {
                        id = "EVT-PLAYER-FOUL-02";
                        text = "흰 공부터 보고 길을 잡아 보세요.";
                    }

                    counters.PlayerFoul++;
                }
                else if (points <= 0)
                {
                    if (counters.PlayerMiss % 2 == 0)
                    {
                        id = "EVT-PLAYER-MISS-01";
                        text = "아, 아깝다.";
                    }
                    else
                    {
                        id = "EVT-PLAYER-MISS-02";
                        text = "자, 제가 한번 보여 드릴게요.";
                    }

                    counters.PlayerMiss++;
                }
                else if (points > 1000)
                {
                    if (counters.PlayerHigh % 2 == 0)
                    {
                        id = "EVT-PLAYER-HIGH-01";
                        text = "그 길을 보셨네요. 저도 거길 봤는데.";
                    }
                    else
                    {
                        id = "EVT-PLAYER-HIGH-02";
                        text = "잘 치시네요. 저도 슬슬 욕심나는데요?";
                    }

                    counters.PlayerHigh++;
                }
                else if (aiScore > 0
                         && (fiftyRoundMatch || (playerScore < 300 && aiScore < 300))
                         && System.Math.Abs(playerScore - aiScore) <= StoryConstants.AiCloseMatchDiff)
                {
                    PickCloseLine(counters, out id, out text);
                }
                else
                {
                    id = "EVT-PLAYER-SCORE-01";
                    text = "잘 치셨어요.";
                }
            }
            else
            {
                if (foul)
                {
                    if (counters.BartenderFoul % 2 == 0)
                    {
                        id = "EVT-BARTENDER-FOUL-01";
                        text = "아, 흰 공… 이건 내 실수지.";
                    }
                    else
                    {
                        id = "EVT-BARTENDER-FOUL-02";
                        text = "욕심냈네. 돌아갈걸.";
                    }

                    counters.BartenderFoul++;
                }
                else if (points > 1000)
                {
                    if (counters.BartenderHigh % 2 == 0)
                    {
                        id = "EVT-BARTENDER-HIGH-01";
                        text = "어때요? 딱 제가 본 대로죠.";
                    }
                    else
                    {
                        id = "EVT-BARTENDER-HIGH-02";
                        text = "이 집 쿠션은 제가 제일 잘 알거든요.";
                    }

                    counters.BartenderHigh++;
                }
                else if (points > 0 && playerScore > 0
                         && (fiftyRoundMatch || (playerScore < 300 && aiScore < 300))
                         && System.Math.Abs(playerScore - aiScore) <= StoryConstants.AiCloseMatchDiff)
                {
                    PickCloseLine(counters, out id, out text);
                }
                else if (points > 0)
                {
                    id = "EVT-BARTENDER-SCORE-01";
                    text = "그렇지. 딱 거기.";
                }
                else
                {
                    id = "EVT-BARTENDER-MISS-01";
                    text = "내가 이걸 놓치네.";
                }
            }

            dialogue.QueueReaction(id, text, 4f);
        }

        static void PickCloseLine(StoryReactionCounters counters, out string id, out string text)
        {
            if (counters.Close % 2 == 0)
            {
                id = "EVT-CLOSE-01";
                text = "이거 끝까지 가 봐야겠는데요?";
            }
            else
            {
                id = "EVT-CLOSE-02";
                text = "이 맛에 내기를 하죠.";
            }

            counters.Close++;
        }
    }
}
