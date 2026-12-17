using CushionChallenge.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.Tests.EditMode
{
    public class MenuParityRegressionTests
    {
        [Test]
        public void ModeButtons_CenterLabelsAndUseGmsEightPointFont()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/MainMenuCanvas.prefab");
            var instance = Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent<GameMakerMainMenuView>();
                foreach (var button in new[] {view.btnStory, view.btnEndless, view.btnClassic, view.btnBack, view.btnStart})
                {
                    var label = button.GetComponentInChildren<Text>(true);
                    var bounds = ((RectTransform)button.transform).rect;
                    button.Apply(GameMakerUiButtonState.Hover);
                    Assert.AreEqual(bounds.center, label.rectTransform.anchoredPosition + new Vector2(label.rectTransform.rect.width / 2, -label.rectTransform.rect.height / 2));
                    Assert.AreEqual(32, label.fontSize, "GMS ui_button_draw base 8 points, scale 3 at 96 DPI");
                    button.Apply(GameMakerUiButtonState.Pressed);
                    Assert.AreEqual(bounds.center + new Vector2(3,-3), label.rectTransform.anchoredPosition + new Vector2(label.rectTransform.rect.width / 2, -label.rectTransform.rect.height / 2));
                }
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void ModeSelect_HasAllThreeOriginalIdleFrames()
        {
            for (var i=0; i<3; i++)
            {
                var sprite = GameMakerGuiSprites.LoadFrame("GameArt/Opening/spr_assistant_bar_idle", i);
                Assert.NotNull(sprite, "missing original GMS idle frame " + i);
                Assert.AreEqual("spr_assistant_bar_idle_"+i, sprite.name);
                Assert.AreEqual(new Vector2(256,0), sprite.pivot);
            }
        }

        [Test]
        public void PressTracker_KeepsSixFrameDelay()
        {
            var tracker = new GameMakerUiPressTracker();
            tracker.PressStart("endless");
            for(var i=0;i<5;i++) Assert.AreEqual("", tracker.PressTick());
            Assert.AreEqual("endless", tracker.PressTick());
        }
    }
}
