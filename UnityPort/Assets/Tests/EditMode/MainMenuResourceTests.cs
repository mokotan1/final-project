using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    public class MainMenuResourceTests
    {
        [Test]
        public void MenuSpritesLoadFromResources()
        {
            foreach (var path in new[]
                     {
                         "GameArt/Menu/spr_menu_background",
                         "GameArt/Menu/spr_mode_select_bg",
                         "GameArt/Menu/spr_menu_settings_on",
                         "GameArt/Opening/spr_story_opening"
                     })
            {
                var sprite = GameMakerGuiSprites.LoadFrame(path, 0);
                Assert.NotNull(sprite, path);
            }
        }
    }
}
