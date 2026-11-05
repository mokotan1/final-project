using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    /// <summary>Inspector wiring for MainMenu uGUI (built in editor / prefab).</summary>
    public sealed class GameMakerMainMenuView : MonoBehaviour
    {
        [Header("Layers")]
        public GameObject sharedBackgroundRoot;
        public Image menuBackground;
        public GameMakerMenuPartImage starsLeft;
        public GameMakerMenuPartImage starsRight;
        public GameMakerMenuPartImage windowsLeft;
        public GameMakerMenuPartImage windowsRight;
        public Image neonGlow;

        [Header("Title view")]
        public GameObject titleViewRoot;
        public Text titleCushionShadow;
        public Text titleCushion;
        public Text titleChallengeShadow;
        public Text titleChallenge;
        public Text subtitleShadow;
        public Text subtitle;
        public Text rowPlayShadow;
        public Text rowPlay;
        public Text rowSettingsShadow;
        public Text rowSettings;
        public Text rowQuitShadow;
        public Text rowQuit;

        [Header("Mode select")]
        public GameObject modeSelectRoot;
        public Image modeSelectBg;
        public Image bartenderIdle;
        public GameMakerMenuPartImage bartenderTalk;
        public GameMakerMenuPartImage modeSelectForeground;
        public GameMakerUiButtonGraphic btnStory;
        public GameMakerUiButtonGraphic btnEndless;
        public GameMakerUiButtonGraphic btnClassic;
        public GameMakerUiButtonGraphic btnBack;
        public GameMakerUiButtonGraphic btnStart;
        public Image infoPanelShadowOuter;
        public Image infoPanelShadowInner;
        public Image infoPanelBrassOuter;
        public Image infoPanelBrassInner;
        public Image infoPanelFillOuter;
        public Image infoPanelFillInner;
        public Image infoPanelAccent;
        public Text infoTitle;
        public Text infoBody;
        public Text infoEscHint;

        [Header("Story opening")]
        public GameObject storyOpeningRoot;
        public Image storyOpeningBg;
        public Image storyHintBg;
        public Text storyHintLeft;
        public Text storyPromptShadow;
        public Text storyPrompt;

        [Header("Settings")]
        public GameObject settingsRoot;
        public Image settingsArtOn;
        public Image settingsArtOff;
        public Image settingsPanel;
        public Image settingsOutline;
        public Text settingsTitle;
        public Text settingsVolumeLabel;
        public Image settingsBarTrack;
        public Image settingsBarFill;
        public Image settingsBarThumb;
        public Text settingsPercent;
        public GameMakerUiButtonGraphic btnSettingsDone;
    }
}
