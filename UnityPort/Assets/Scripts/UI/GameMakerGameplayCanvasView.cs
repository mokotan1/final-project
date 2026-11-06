using UnityEngine;

namespace CushionChallenge.UI
{
    public enum GameplayCanvasLayer { CushionFx, PayoutFx, ScoreGainFx, ScoreVoidFx, EndlessHud, StoryHud, StoryVerify, Placement, Inventory, Rewards, Shop, TurnBanner, Dialogue, MatchOver, Tooltip }

    /// <summary>All visual objects and art references are authored into GameplayCanvas.prefab by the editor builder.</summary>
    public sealed class GameMakerGameplayCanvasView : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Layer
        {
            public GameObject root;
            public GameMakerGameplayShapes shapes;
            public UnityEngine.UI.Text[] texts;
            public UnityEngine.UI.RawImage[] sprites;
            [System.NonSerialized] public int textCount;
            [System.NonSerialized] public int spriteCount;
        }

        public Layer[] layers;
        [Header("Source sprites (validated by PortUiSpriteValidator)")]
        public Sprite moveSprite;
        public Sprite riskSprite;
        public Sprite removeSprite;
        public Sprite inventorySlotSprite;
        public Sprite portrait0;
        public Sprite portrait1;
        public Sprite portrait2;
        public Sprite portrait3;
        public Sprite portrait4;
        public Sprite portrait5;

        public Sprite Portrait(int frame) => frame switch { 0 => portrait0, 1 => portrait1, 2 => portrait2, 3 => portrait3, 4 => portrait4, _ => portrait5 };

        public Sprite Item(CushionChallenge.Rules.GameItemKind kind) => kind switch
        {
            CushionChallenge.Rules.GameItemKind.Move => moveSprite,
            CushionChallenge.Rules.GameItemKind.RiskShot => riskSprite,
            CushionChallenge.Rules.GameItemKind.RemoveFoul => removeSprite,
            _ => null
        };

        public void BeginFrame()
        {
            foreach (var layer in layers)
            {
                if (!layer.root.activeSelf) layer.root.SetActive(true);
                layer.textCount = layer.spriteCount = 0;
                layer.shapes.ClearGeometry();
            }
        }

        public void EndFrame()
        {
            foreach (var layer in layers)
            {
                for (var i = 0; i < layer.texts.Length; i++) layer.texts[i].enabled = i < layer.textCount;
                for (var i = 0; i < layer.sprites.Length; i++) layer.sprites[i].enabled = i < layer.spriteCount;
                layer.shapes.CommitGeometry();
            }
        }
    }
}
