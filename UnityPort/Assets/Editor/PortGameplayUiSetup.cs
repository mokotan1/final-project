using System;
using System.IO;
using System.Linq;
using CushionChallenge.UI;
using UnityEditor;
using UnityEngine;

namespace CushionChallenge.Editor
{
    /// <summary>Creates the saved, inspectable gameplay Canvas; never called by the player.</summary>
    public static class PortGameplayUiSetup
    {
        public const string PrefabPath = "Assets/Prefabs/UI/GameplayCanvas.prefab";
        public const string ResourcesPrefabPath = "Assets/Resources/UI/GameplayCanvas.prefab";

        [MenuItem("CushionChallenge/Build Gameplay uGUI Prefab")]
        public static void BuildPrefab()
        {
            ConfigureInventorySprite();
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Prefabs/UI"));
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Resources/UI"));
            var root = new GameObject("GameplayCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            try
            {
                root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                root.GetComponent<Canvas>().sortingOrder = 10;
                var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.referenceResolution = new Vector2(1280, 720);
                scaler.scaleFactor = 1;
                var gui = GameMakerMenuUiRect.Box(root.transform, "GuiRoot", 0, 0, 1280, 720);
                gui.gameObject.AddComponent<GameMakerMenuGuiRootLayout>();
                var view = root.AddComponent<GameMakerGameplayCanvasView>();
                view.moveSprite = Sprite("Items/spr_item_move");
                view.riskSprite = Sprite("Items/spr_item_risk_shot");
                view.removeSprite = Sprite("Items/spr_item_remove");
                view.inventorySlotSprite = Sprite("Items/spr_inventory_slot");
                view.portrait0 = Sprite("Opening/spr_assistant_dialogue", 0);
                view.portrait1 = Sprite("Opening/spr_assistant_dialogue", 1);
                view.portrait2 = Sprite("Opening/spr_assistant_dialogue", 2);
                view.portrait3 = Sprite("Opening/spr_assistant_dialogue", 3);
                view.portrait4 = Sprite("Opening/spr_assistant_dialogue", 4);
                view.portrait5 = Sprite("Opening/spr_assistant_dialogue", 5);
                view.layers = new GameMakerGameplayCanvasView.Layer[Enum.GetValues(typeof(GameplayCanvasLayer)).Length];
                MakeLayer(view, gui, GameplayCanvasLayer.CushionFx, 256, 0, "HitShadow", "HitLabel");
                MakeLayer(view, gui, GameplayCanvasLayer.PayoutFx, 192, 0, "PayoutShadow", "PayoutPoints", "PayoutMultiplier");
                MakeLayer(view, gui, GameplayCanvasLayer.ScoreGainFx, 3, 0, "GainTitle", "GainValue", "GainTotal");
                MakeLayer(view, gui, GameplayCanvasLayer.ScoreVoidFx, 4, 0, "FoulShadow", "LostScoreShadow", "Foul", "LostScore");
                MakeLayer(view, gui, GameplayCanvasLayer.EndlessHud, 7, 0, "Power", "Chances", "Score", "Best", "Status", "FoulCount", "ItemMeter");
                MakeLayer(view, gui, GameplayCanvasLayer.StoryHud, 12, 0, "PowerOrVerify", "RoundOrPlayer", "PlayerOrAi", "AiOrTurn", "DifferenceOrPrediction", "TurnOrResult", "HelpOrSkip", "ItemMessage", "TurnSkip");
                MakeLayer(view, gui, GameplayCanvasLayer.StoryVerify, 8, 0, "VerifyTitle", "PlayerScoreAndChances", "AiScoreAndChances", "CurrentTurn", "AiCushions", "AiResult", "TurnSkip", "Winner");
                MakeLayer(view, gui, GameplayCanvasLayer.Placement, 2, 0, "PlacementTitle", "PlacementDetail");
                MakeLayer(view, gui, GameplayCanvasLayer.Inventory, 5, 12, "InventoryTitle", "PreviousPage", "NextPage", "PageNumber", "InventoryMessage");
                MakeLayer(view, gui, GameplayCanvasLayer.Rewards, 5, 3, "ChooseReward", "OwnedCount", "MoveReward", "RiskReward", "RemoveReward");
                MakeLayer(view, gui, GameplayCanvasLayer.Shop, 8, 3, "ShopTitle", "MoveLabel", "MovePrice", "RiskLabel", "RiskPrice", "RemoveLabel", "RemovePrice", "ShopHint");
                MakeLayer(view, gui, GameplayCanvasLayer.TurnBanner, 1, 0, "TurnBanner");
                MakeLayer(view, gui, GameplayCanvasLayer.Dialogue, 3, 1, "Speaker", "AdvanceHint", "DialogueLine");
                MakeLayer(view, gui, GameplayCanvasLayer.MatchOver, 4, 1, "FinalScoresAndPairs", "ResultDialogue", "Discount", "ReturnHint");
                MakeLayer(view, gui, GameplayCanvasLayer.Tooltip, 3, 0, "ItemName", "ItemEffect", "ItemUsage");
                var author = root.AddComponent<GameMakerGameplayHud>();
                var ui = root.AddComponent<GameMakerGameplayUi>();
                author.BuildEditorPreview(view, ui);
                UnityEngine.Object.DestroyImmediate(author);
                UnityEngine.Object.DestroyImmediate(ui);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                // Save both assets in place: keep their GUIDs stable when rebuilding.
                PrefabUtility.SaveAsPrefabAsset(root, ResourcesPrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("Saved gameplay uGUI prefabs with serialized HUD, inventory, shop, dialogue and FX children.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static void MakeLayer(GameMakerGameplayCanvasView view, Transform gui, GameplayCanvasLayer id, int texts, int sprites, params string[] names)
        {
            var rt = GameMakerMenuUiRect.Box(gui, id.ToString(), 0, 0, 1280, 720);
            var shapeRt = GameMakerMenuUiRect.Box(rt, "GmsGeometry", 0, 0, 1280, 720);
            var shapes = shapeRt.gameObject.AddComponent<GameMakerGameplayShapes>();
            shapes.raycastTarget = false;
            var layer = new GameMakerGameplayCanvasView.Layer { root = rt.gameObject, shapes = shapes, texts = new UnityEngine.UI.Text[texts], sprites = new UnityEngine.UI.RawImage[sprites] };
            // Art comes before labels, matching GMS shop labels drawn over the icon.
            for (var i = 0; i < sprites; i++)
            {
                var name = id == GameplayCanvasLayer.Inventory ? "Slot" + (i / 2 + 1) + (i % 2 == 0 ? "Background" : "Icon") : id is GameplayCanvasLayer.Dialogue or GameplayCanvasLayer.MatchOver ? "AssistantPortrait" : "ItemIcon" + (i + 1);
                var image = GameMakerMenuUiRect.Box(rt, name, 0, 0, 64, 64).gameObject.AddComponent<UnityEngine.UI.RawImage>();
                image.texture = view.moveSprite.texture;
                image.raycastTarget = false;
                image.enabled = false;
                layer.sprites[i] = image;
            }
            for (var i = 0; i < texts; i++)
            {
                var name = names.Length == 0 ? "Label" + i : names[i % names.Length] + (i >= names.Length ? (i / names.Length + 1).ToString() : "");
                var text = GameMakerMenuUiRect.Box(rt, name, 0, 0, 400, 40).gameObject.AddComponent<UnityEngine.UI.Text>();
                GameUiFonts.Apply(text);
                text.fontSize = 22;
                text.color = Color.white;
                text.raycastTarget = false;
                text.enabled = false;
                layer.texts[i] = text;
            }
            view.layers[(int)id] = layer;
        }

        static Sprite Sprite(string path, int frame = 0)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/GameArt/" + path + ".png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
            if (frame >= sprites.Length) throw new InvalidOperationException("Missing GMS sprite: " + path + " frame " + frame);
            return sprites[frame];
        }

        static void ConfigureInventorySprite()
        {
            const string path = "Assets/Resources/GameArt/Items/spr_inventory_slot.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing copied GMS inventory slot art: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 1;
            importer.spritePivot = new Vector2(0.5f, 0.5f);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
