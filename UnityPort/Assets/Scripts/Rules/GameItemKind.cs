namespace CushionChallenge.Rules
{
    /// <summary>scr_game_rules rules_item_*</summary>
    public enum GameItemKind
    {
        Move = 1,
        RiskShot = 2,
        RemoveFoul = 3
    }

    public static class GameItemRules
    {
        public static int StoryPrice(GameItemKind item, bool playerSide)
        {
            if (playerSide)
            {
                return item switch
                {
                    GameItemKind.Move => 200,
                    GameItemKind.RiskShot => 800,
                    GameItemKind.RemoveFoul => 400,
                    _ => -1
                };
            }

            return item switch
            {
                GameItemKind.Move => 800,
                GameItemKind.RiskShot => 3200,
                GameItemKind.RemoveFoul => 1600,
                _ => -1
            };
        }

        public static string DisplayName(GameItemKind item) =>
            item switch
            {
                GameItemKind.Move => "Move",
                GameItemKind.RiskShot => "Risk Shot",
                GameItemKind.RemoveFoul => "Remove Foul",
                _ => "Unknown"
            };

        public static string KoreanName(GameItemKind item) =>
            item switch
            {
                GameItemKind.Move => "이동",
                GameItemKind.RiskShot => "위험",
                GameItemKind.RemoveFoul => "제거",
                _ => "?"
            };

        public static string KoreanEffect(GameItemKind item) =>
            item switch
            {
                GameItemKind.Move => "공을 테이블의 빈 곳으로 옮깁니다.",
                GameItemKind.RiskShot => "다음 샷의 쿠션 배율이 10배가 됩니다.",
                GameItemKind.RemoveFoul => "파울 공 하나를 제거합니다.",
                _ => ""
            };

        public static string KoreanHint(GameItemKind item) =>
            item switch
            {
                GameItemKind.Move => "인벤토리 슬롯 클릭",
                GameItemKind.RiskShot => "인벤토리 슬롯 클릭",
                GameItemKind.RemoveFoul => "인벤토리 슬롯 클릭",
                _ => ""
            };

        public static GameItemKind MilestoneItem(int milestoneIndex) =>
            milestoneIndex switch
            {
                0 => GameItemKind.Move,
                1 => GameItemKind.RemoveFoul,
                2 => GameItemKind.RiskShot,
                _ => (GameItemKind)(-1)
            };

        public static int NextItemGoal(int milestoneIndex) =>
            milestoneIndex switch
            {
                < 2 => milestoneIndex == 0 ? 5 : 7,
                _ => 8
            };
    }
}
