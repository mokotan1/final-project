using System.IO;
using System.Linq;
using CushionChallenge.Core;
using CushionChallenge.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.Editor
{
    public static class PortMainMenuUiSetup
    {
        public const string PrefabPath = "Assets/Prefabs/UI/MainMenuCanvas.prefab";

        [MenuItem("CushionChallenge/Build MainMenu uGUI Prefab")]
        public static void BuildPrefabAndWireScene()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Prefabs", "UI"));
            GameObject root = null;
            try
            {
                PortMenuIdleImport.Import();
                root = BuildCanvasHierarchy();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);

            var resourcesDir = "Assets/Resources/UI";
            if (!AssetDatabase.IsValidFolder(resourcesDir))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "UI");
            }

            var resourcesPrefab = resourcesDir + "/MainMenuCanvas.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, resourcesPrefab);

            WireMainMenuScene(prefab);
            AssetDatabase.SaveAssets();
            Debug.Log($"Saved {PrefabPath} and wired MainMenu scene.");
            }
            finally
            {
                if (root != null)
                    Object.DestroyImmediate(root);
                var orphan = GameObject.Find("MenuCanvas");
                if (orphan != null && orphan.transform.parent == null)
                    Object.DestroyImmediate(orphan);
            }
        }

        static void WireMainMenuScene(GameObject prefab)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            var menuRoot = GameObject.Find("MainMenu");
            if (menuRoot == null)
            {
                Debug.LogError("MainMenu scene missing MainMenu root.");
                return;
            }

            var existing = menuRoot.transform.Find(MainMenuUiBuilder.MenuCanvasName);
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, menuRoot.transform);
            instance.name = MainMenuUiBuilder.MenuCanvasName;

            if (menuRoot.GetComponent<GameMakerMainMenu>() == null)
                menuRoot.AddComponent<GameMakerMainMenu>();

            if (menuRoot.GetComponent<MainMenuController>() == null)
                menuRoot.AddComponent<MainMenuController>();

            var menu = menuRoot.GetComponent<GameMakerMainMenu>();
            var view = instance.GetComponent<GameMakerMainMenuView>();
            var menuSo = new SerializedObject(menu);
            menuSo.FindProperty("_view").objectReferenceValue = view;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }

        static GameObject BuildCanvasHierarchy()
        {
            var canvasGo = new GameObject(MainMenuUiBuilder.MenuCanvasName, typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var letterbox = canvasGo.AddComponent<GameMakerMenuLetterbox>();
            CreateLetterboxBars(canvasGo.transform, letterbox);

            var guiRoot = Box(canvasGo.transform, "GuiRoot", 0, 0, GameMakerMenuUiRect.Width, GameMakerMenuUiRect.Height);
            guiRoot.gameObject.AddComponent<GameMakerMenuGuiRootLayout>();
            var view = canvasGo.AddComponent<GameMakerMainMenuView>();

            view.sharedBackgroundRoot = Group(guiRoot, "SharedBackground");
            view.menuBackground = SpriteImage(view.sharedBackgroundRoot.transform, "MenuBackground",
                "GameArt/Menu/spr_menu_background", 0, 0, 1f, 1f);
            view.starsLeft = Part(view.sharedBackgroundRoot.transform, "StarsLeft", "GameArt/Menu/spr_menu_stars_glow",
                new Rect(0, 0, 640, 720), 0, 0);
            view.starsRight = Part(view.sharedBackgroundRoot.transform, "StarsRight", "GameArt/Menu/spr_menu_stars_glow",
                new Rect(640, 0, 640, 720), 640, 0);
            view.windowsLeft = Part(view.sharedBackgroundRoot.transform, "WindowsLeft", "GameArt/Menu/spr_menu_windows_glow",
                new Rect(0, 0, 640, 720), 0, 0);
            view.windowsRight = Part(view.sharedBackgroundRoot.transform, "WindowsRight", "GameArt/Menu/spr_menu_windows_glow",
                new Rect(640, 0, 640, 720), 640, 0);
            view.neonGlow = SpriteImage(view.sharedBackgroundRoot.transform, "NeonGlow",
                "GameArt/Menu/spr_menu_neon_glow", 0, 0, 1f, 1f);

            view.titleViewRoot = Group(guiRoot, "TitleView");
            const float menuX = 500f;
            view.titleCushionShadow = MenuText(view.titleViewRoot.transform, "CushionShadow", menuX + 3f, 118f, 5, Color.black, true);
            view.titleCushionShadow.text = "CUSHION";
            view.titleCushion = MenuText(view.titleViewRoot.transform, "Cushion", menuX, 115f, 5, TitleCream, true);
            view.titleCushion.text = "CUSHION";
            view.titleChallengeShadow = MenuText(view.titleViewRoot.transform, "ChallengeShadow", menuX + 2f, 172f, 3, Color.black, false);
            view.titleChallengeShadow.text = "CHALLENGE";
            view.titleChallenge = MenuText(view.titleViewRoot.transform, "Challenge", menuX, 170f, 3, TitleBrass, false);
            view.titleChallenge.text = "CHALLENGE";
            view.subtitleShadow = MenuText(view.titleViewRoot.transform, "SubtitleShadow", menuX + 1f, 210f, 2, Color.black, false);
            view.subtitle = MenuText(view.titleViewRoot.transform, "Subtitle", menuX, 209f, 2, new Color(205f / 255f, 207f / 255f, 187f / 255f), false);
            view.subtitle.text = "각도의 승부";
            view.rowPlayShadow = MenuText(view.titleViewRoot.transform, "PlayShadow", menuX + 2f, 492f, 3, Color.black, false);
            view.rowPlay = MenuText(view.titleViewRoot.transform, "Play", menuX, 490f, 3, TitleCream, false);
            view.rowPlay.text = "시작";
            view.rowSettingsShadow = MenuText(view.titleViewRoot.transform, "SettingsShadow", menuX + 2f, 562f, 3, Color.black, false);
            view.rowSettings = MenuText(view.titleViewRoot.transform, "Settings", menuX, 560f, 3, TitleCream, false);
            view.rowSettings.text = "설정";
            view.rowQuitShadow = MenuText(view.titleViewRoot.transform, "QuitShadow", menuX + 2f, 632f, 3, Color.black, false);
            view.rowQuit = MenuText(view.titleViewRoot.transform, "Quit", menuX, 630f, 3, TitleCream, false);
            view.rowQuit.text = "종료";

            view.modeSelectRoot = Group(guiRoot, "ModeSelectView");
            view.modeSelectRoot.SetActive(false);
            view.modeSelectBg = SpriteImage(view.modeSelectRoot.transform, "ModeBg", "GameArt/Menu/spr_mode_select_bg", 0, 0, 1f, 1f);
            view.bartenderIdle = SpriteImage(view.modeSelectRoot.transform, "BartenderIdle",
                "GameArt/Opening/spr_assistant_bar_idle", 300, 500, 0.8f, 0.8f, 0);
            view.bartenderTalk = Part(view.modeSelectRoot.transform, "BartenderTalk", "GameArt/Opening/spr_assistant_desk_talk",
                new Rect(238, 208, 32, 27), 300 + (238f - 256f) * 0.8f + 2f, 500 + (208f - 512f) * 0.8f + 4f, 0.8f, 0.8f);
            view.bartenderTalk.gameObject.SetActive(false);
            view.modeSelectForeground = Part(view.modeSelectRoot.transform, "ModeFg",
                "GameArt/Menu/spr_mode_select_bg", new Rect(0, 500, 700, 220), 0, 500, 1f, 1f);
            view.btnStory = ModeButton(view.modeSelectRoot.transform, "Story", "STORY", 695, 90);
            view.btnEndless = ModeButton(view.modeSelectRoot.transform, "Endless", "ENDLESS", 695, 197);
            view.btnClassic = ModeButton(view.modeSelectRoot.transform, "Classic", "CLASSIC", 695, 304);
            const float sideMargin = 44f, buttonY = 590f;
            view.btnBack = ModeButton(view.modeSelectRoot.transform, "Back", "BACK", sideMargin, buttonY,
                GameMakerUiButton.MediumW, GameMakerUiButton.MediumH);
            view.btnStart = ModeButton(view.modeSelectRoot.transform, "Start", "START",
                GameMakerMenuUiRect.Width - sideMargin - GameMakerUiButton.MediumW, buttonY,
                GameMakerUiButton.MediumW, GameMakerUiButton.MediumH);
            BuildInfoPanel(view);

            view.storyOpeningRoot = Group(guiRoot, "StoryOpening");
            view.storyOpeningRoot.SetActive(false);
            view.storyOpeningBg = SpriteImage(view.storyOpeningRoot.transform, "OpeningBg", "GameArt/Opening/spr_story_opening", 0, 0, 1f, 1f);
            view.storyHintBg = Solid(view.storyOpeningRoot.transform, "HintBg", 18, 660, 392, 48, new Color(0, 0, 0, 0.75f));
            view.storyHintLeft = LeftText(view.storyOpeningRoot.transform, "HintLeft", 32, 676, 378, 30, 13, TitleCream);
            view.storyHintLeft.text = "클릭 / ENTER: 시작";
            view.storyPromptShadow = MenuText(view.storyOpeningRoot.transform, "PromptShadow", 642, 674, 2, Color.black, false);
            view.storyPrompt = MenuText(view.storyOpeningRoot.transform, "Prompt", 640, 672, 2, TitleCream, false);
            view.storyPrompt.text = "시작하려면 클릭하세요";

            view.settingsRoot = Group(guiRoot, "SettingsOverlay");
            view.settingsRoot.SetActive(false);
            view.settingsArtOn = SpriteImage(view.settingsRoot.transform, "SettingsOn", "GameArt/Menu/spr_menu_settings_on", 0, 0, 1f, 1f);
            view.settingsArtOff = SpriteImage(view.settingsRoot.transform, "SettingsOff", "GameArt/Menu/spr_menu_settings_off", 0, 0, 1f, 1f);
            BuildSettingsPanel(view);

            return canvasGo;
        }

        static void BuildInfoPanel(GameMakerMainMenuView view)
        {
            var t = view.modeSelectRoot.transform;
            view.infoPanelShadowOuter = Triangle(t, "InfoShadowOuter", new Vector2(600,551), new Vector2(647,514), new Vector2(647,560), Color.black);
            view.infoPanelShadowInner = Solid(t, "InfoShadowInner", 632, 411, 610, 152, Color.black);
            view.infoPanelBrassOuter = Triangle(t, "InfoBrassOuter", new Vector2(607,548), new Vector2(643,521), new Vector2(643,554), TitleBrass);
            view.infoPanelBrassInner = Solid(t, "InfoBrassInner", 636, 407, 600, 150, TitleBrass);
            view.infoPanelFillOuter = Triangle(t, "InfoFillOuter", new Vector2(620,544), new Vector2(651,528), new Vector2(651,548), new Color(5f / 255f, 48f / 255f, 45f / 255f));
            view.infoPanelFillInner = Solid(t, "InfoFillInner", 643, 414, 586, 136, new Color(5f / 255f, 48f / 255f, 45f / 255f));
            view.infoPanelAccent = Solid(t, "InfoAccent", 654, 424, 564, 4, new Color(25f / 255f, 113f / 255f, 93f / 255f));
            view.infoTitle = MenuText(t, "InfoTitle", 940, 454, 2, TitleBrass, false);
            view.infoBody = MenuText(t, "InfoBody", 940, 495, 2, TitleCream, false);
            view.infoEscHint = MenuText(t, "InfoEsc", 1090, 540, 1, MutedGreen, false);
            view.infoEscHint.text = "ESC: 메뉴";
        }

        static void BuildSettingsPanel(GameMakerMainMenuView view)
        {
            var cx = GameConstants.TargetWidth * 0.5f;
            var t = view.settingsRoot.transform;
            view.settingsPanel = Solid(t, "Panel", cx - 290f, 145f, 580f, 460f, SettingsPanel);
            var outlineRoot = Box(t, "Outline", cx - 278f, 157f, 556f, 436f);
            Solid(outlineRoot, "Top", 0, 0, 556f, 2f, TitleBrass);
            Solid(outlineRoot, "Bottom", 0, 434f, 556f, 2f, TitleBrass);
            Solid(outlineRoot, "Left", 0, 0, 2f, 436f, TitleBrass);
            Solid(outlineRoot, "Right", 554f, 0, 2f, 436f, TitleBrass);
            view.settingsTitle = MenuText(t, "Title", cx, 218f, 2, TitleBrass, false);
            view.settingsTitle.text = "설정";
            view.settingsVolumeLabel = MenuText(t, "VolumeLabel", cx, 274f, 2, MutedGreen, false);
            view.settingsVolumeLabel.text = "음량";
            view.settingsBarTrack = Solid(t, "BarTrack", cx - 240f, 320f, 480f, 24f, Charcoal);
            view.settingsBarFill = Solid(t, "BarFill", cx - 240f, 320f, 240f, 24f, TitleBrass);
            view.settingsBarThumb = Solid(t, "BarThumb", cx - 8f, 312f, 16f, 40f, TitleCream);
            view.settingsPercent = MenuText(t, "Percent", cx, 378f, 2, TitleBrass, false);
            view.btnSettingsDone = ModeButton(t, "Done", "완료", cx - GameMakerUiButton.SmallW * 0.5f, 478f,
                GameMakerUiButton.SmallW, GameMakerUiButton.SmallH);
        }

        static void CreateLetterboxBars(Transform canvas, GameMakerMenuLetterbox letterbox)
        {
            var so = new SerializedObject(letterbox);
            so.FindProperty("_left").objectReferenceValue = LetterBar(canvas, "LetterboxLeft");
            so.FindProperty("_right").objectReferenceValue = LetterBar(canvas, "LetterboxRight");
            so.FindProperty("_top").objectReferenceValue = LetterBar(canvas, "LetterboxTop");
            so.FindProperty("_bottom").objectReferenceValue = LetterBar(canvas, "LetterboxBottom");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Image LetterBar(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.SetAsFirstSibling();
            var img = go.AddComponent<Image>();
            img.sprite = PortSettingsUiSetup.WhiteSprite();
            img.color = Color.black;
            img.raycastTarget = false;
            return img;
        }

        static GameObject Group(Transform parent, string name)
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            var r = (RectTransform)g.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            return g;
        }

        static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            return GameMakerMenuUiRect.Box(parent, name, x, y, w, h);
        }

        static Image Triangle(Transform parent, string name, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            var img = Box(parent, name, 0, 0, 1280, 720).gameObject.AddComponent<GameMakerMenuTriangle>();
            img.sprite = PortSettingsUiSetup.WhiteSprite(); img.color = color; img.raycastTarget = false;
            img.Configure(a,b,c); return img;
        }

        static Image Solid(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var img = Box(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = PortSettingsUiSetup.WhiteSprite();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Image SpriteImage(Transform parent, string name, string resourcesPath, float gmsX, float gmsY, float sx, float sy, int frame = 0)
        {
            var sprite = LoadEditorSprite(resourcesPath, frame);
            if (sprite == null)
            {
                Debug.LogError($"Missing sprite for {resourcesPath}");
                return Solid(parent, name, gmsX, gmsY, 4, 4, Color.magenta);
            }

            GameMakerGuiSprites.ComputeDrawExtRect(sprite, gmsX, gmsY, sx, sy, out var l, out var t, out var w, out var h);
            var img = Box(parent, name, l, t, w, h).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = false;
            img.raycastTarget = false;
            var ext = img.gameObject.AddComponent<GameMakerMenuExtImage>();
            ext.Configure(gmsX, gmsY, sx, sy);
            return img;
        }

        static GameMakerMenuPartImage Part(Transform parent, string name, string path, Rect gmsPart, float drawX, float drawY,
            float sx = 1f, float sy = 1f)
        {
            var go = Box(parent, name, drawX, drawY, gmsPart.width * sx, gmsPart.height * sy).gameObject;
            var part = go.AddComponent<GameMakerMenuPartImage>();
            part.Setup(LoadEditorPartCanvas(path), gmsPart, drawX, drawY, sx, sy);
            if (path.StartsWith("GameArt/Menu/"))
            {
                // Menu part draws address the full source canvas, never its tight Sprite mesh bounds.
                var raw = go.GetComponent<RawImage>();
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/{path}.png");
                raw.texture = texture;
                raw.uvRect = new Rect(gmsPart.x / texture.width,
                    (texture.height - gmsPart.yMax) / texture.height,
                    gmsPart.width / texture.width, gmsPart.height / texture.height);
            }
            return part;
        }

        static Sprite LoadEditorSprite(string resourcesPath, int frame = 0)
        {
            var assetPath = $"Assets/Resources/{resourcesPath}.png";
            var sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().OrderBy(s => s.name).ToArray();
            if (sprites.Length == 0)
                return null;
            frame = Mathf.Clamp(frame, 0, sprites.Length - 1);
            return sprites[frame];
        }

        static Sprite LoadEditorPartCanvas(string resourcesPath)
        {
            var assetPath = $"Assets/Resources/{resourcesPath}.png";
            var sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().OrderBy(s => s.name).ToArray();
            if (sprites.Length == 0)
                return null;
            Sprite best = sprites[0];
            var bestArea = best.rect.width * best.rect.height;
            foreach (var sprite in sprites)
            {
                var area = sprite.rect.width * sprite.rect.height;
                if (area > bestArea)
                {
                    best = sprite;
                    bestArea = area;
                }
            }

            return best;
        }

        static GameMakerUiButtonGraphic ModeButton(Transform parent, string name, string label, float x, float y,
            float w = GameMakerUiButton.LargeW, float h = GameMakerUiButton.LargeH)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var btn = go.AddComponent<GameMakerUiButtonGraphic>();
            BuildButtonLayers(go.transform, btn);
            btn.Configure(x, y, w, h, true, label);
            return btn;
        }

        static void BuildButtonLayers(Transform root, GameMakerUiButtonGraphic btn)
        {
            var so = new SerializedObject(btn);
            so.FindProperty("_shadow").objectReferenceValue = LayerImage(root, "Shadow");
            so.FindProperty("_border").objectReferenceValue = LayerImage(root, "Border");
            so.FindProperty("_mid").objectReferenceValue = LayerImage(root, "Mid");
            so.FindProperty("_fill").objectReferenceValue = LayerImage(root, "Fill");
            so.FindProperty("_innerBorder").objectReferenceValue = LayerImage(root, "InnerBorder", true);
            so.FindProperty("_label").objectReferenceValue = ButtonLabel(root, "Label");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Image LayerImage(Transform parent, string name, bool outline = false)
        {
            var box = Box(parent, name, 0, 0, 10, 10).gameObject;
            var img = outline ? box.AddComponent<GameMakerMenuOutlineImage>() : box.AddComponent<Image>();
            img.sprite = PortSettingsUiSetup.WhiteSprite();
            img.raycastTarget = false;
            return img;
        }

        static Text ButtonLabel(Transform parent, string name)
        {
            var rt = Box(parent, name, 0, 0, 200, 40);
            var text = rt.gameObject.AddComponent<Text>();
            GameUiFonts.Apply(text, true);
            text.alignment = TextAnchor.MiddleCenter;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            GameMakerMenuUiRect.Place(rt, 0, 0, 200, 40);
            return text;
        }

        static Text MenuText(Transform parent, string name, float x, float y, int scale, Color color, bool bold)
        {
            var rt = Box(parent, name, x - 300, y - 60, 600, 120);
            var text = rt.gameObject.AddComponent<Text>();
            GameUiFonts.Apply(text, bold);
            text.fontSize = GameMakerMenuUiRect.MenuFontSize(scale);
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            GameMakerMenuUiRect.Place(rt, x - 300, y - 60, 600, 120);
            return text;
        }

        static Text LeftText(Transform parent, string name, float x, float y, float w, float h, int size, Color color)
        {
            var rt = Box(parent, name, x, y, w, h);
            var text = rt.gameObject.AddComponent<Text>();
            GameUiFonts.Apply(text);
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.UpperLeft;
            text.raycastTarget = false;
            return text;
        }

        static readonly Color TitleBrass = new(211f / 255f, 169f / 255f, 78f / 255f);
        static readonly Color TitleCream = new(236f / 255f, 231f / 255f, 204f / 255f);
        static readonly Color MutedGreen = new(164f / 255f, 188f / 255f, 173f / 255f);
        static readonly Color SettingsPanel = new(16f / 255f, 79f / 255f, 58f / 255f);
        static readonly Color Charcoal = new(39f / 255f, 47f / 255f, 43f / 255f);
    }
}
