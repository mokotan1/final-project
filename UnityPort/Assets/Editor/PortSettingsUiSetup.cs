using System.IO;
using CushionChallenge.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace CushionChallenge.Editor
{
    public static class PortSettingsUiSetup
    {
        public static Sprite WhiteSprite()
        {
            const string path = "Assets/Resources/UI/UiWhite.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(1, 1); texture.SetPixel(0, 0, Color.white); texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 1;
                importer.filterMode = FilterMode.Point; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        [MenuItem("CushionChallenge/Build Settings uGUI Prefab")]
        public static void Build()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(PortMainMenuUiSetup.PrefabPath).GetComponent<GameMakerMainMenuView>();
            var root = new GameObject("SettingsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                root.GetComponent<Canvas>().sortingOrder = 30;
                root.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                var gui = GameMakerMenuUiRect.Box(root.transform, "GuiRoot", 0, 0, 1280, 720);
                gui.gameObject.AddComponent<GameMakerMenuGuiRootLayout>();
                var body = Object.Instantiate(source.settingsRoot, gui, false); body.name = "SettingsOverlay"; body.SetActive(true);
                var view = root.AddComponent<GameMakerSettingsView>();
                view.artOn = body.transform.Find("SettingsOn").GetComponent<Image>(); view.artOff = body.transform.Find("SettingsOff").GetComponent<Image>();
                view.title = body.transform.Find("Title").GetComponent<Text>(); view.sound = body.transform.Find("VolumeLabel").GetComponent<Text>();
                view.percent = body.transform.Find("Percent").GetComponent<Text>(); view.fill = body.transform.Find("BarFill").GetComponent<Image>();
                view.thumb = body.transform.Find("BarThumb").GetComponent<Image>();
                view.resume = body.transform.Find("Done").GetComponent<GameMakerUiButtonGraphic>();
                view.resume.Configure(520, 478, 240, 60, true, "RESUME");
                view.menu = Object.Instantiate(view.resume, body.transform, false); view.menu.name = "MainMenu";
                view.menu.Configure(520, 540, 240, 60, true, "MAIN MENU");
                view.title.fontSize = view.sound.fontSize = view.percent.fontSize = 29;
                view.languageTitle = MakeText(body.transform, "LanguageTitle", 410, 29, "언어");
                view.language = MakeText(body.transform, "Language", 452, 44, "한국어");
                var whitePath = "Assets/Resources/UI/UiWhite.png";
                if (!File.Exists(whitePath))
                {
                    var texture = new Texture2D(1, 1); texture.SetPixel(0, 0, Color.white); texture.Apply();
                    File.WriteAllBytes(whitePath, texture.EncodeToPNG()); Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(whitePath);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(whitePath);
                    importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 1;
                    importer.filterMode = FilterMode.Point; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
                }
                var white = AssetDatabase.LoadAssetAtPath<Sprite>(whitePath);
                foreach (var img in root.GetComponentsInChildren<Image>(true)) if (img.sprite == null) img.sprite = white;
                PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/UI/SettingsCanvas.prefab");
                PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/UI/SettingsCanvas.prefab"); AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(root); }
        }
        static Text MakeText(Transform parent, string name, float cy, int size, string value)
        {
            var text = GameMakerMenuUiRect.Box(parent, name, 360, cy - 22, 560, 44).gameObject.AddComponent<Text>();
            GameUiFonts.Apply(text, true); text.fontSize = size; text.alignment = TextAnchor.MiddleCenter;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = new Color(211f/255, 169f/255, 78f/255); text.text = value; text.raycastTarget = false; return text;
        }
    }
}
