using UnityEngine;

namespace CushionChallenge.Gameplay
{
    /// <summary>objects/obj_ball/Draw_0.gml draw_sprite_ext tint for obj_ball_ai.</summary>
    public static class GameMakerBallDrawStyle
    {
        public const byte AiTintR = 100;
        public const byte AiTintG = 160;
        public const byte AiTintB = 255;

        public static readonly Color AiBallTint = new(AiTintR / 255f, AiTintG / 255f, AiTintB / 255f, 1f);
        public static readonly Color DefaultBallTint = Color.white;

        public static Color TintForRole(BallRole role) =>
            role == BallRole.AiStriker ? AiBallTint : DefaultBallTint;
    }
}
