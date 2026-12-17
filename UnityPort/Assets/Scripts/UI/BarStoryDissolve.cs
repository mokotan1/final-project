using UnityEngine;

namespace CushionChallenge.UI
{
    // Carry just the rendered room across the scene boundary. No menu controller,
    // input handler or copy of the story script comes with it.
    public sealed class BarStoryDissolve : MonoBehaviour
    {

        internal static void Hold(RectTransform viewport)
        {
            var overlay = new GameObject("BarStoryDissolve", typeof(Canvas));
            DontDestroyOnLoad(overlay);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var root = GameMakerMenuUiRect.Box(overlay.transform, "GuiRoot", 0, 0, 1280, 720);
            root.gameObject.AddComponent<GameMakerMenuGuiRootLayout>();
            viewport.SetParent(root, false);
            overlay.AddComponent<BarStoryDissolve>();
        }

        // The two scenes now use identical furniture and actor placement.
        // Retire the opaque hold as a whole so stools never bleed through the wood.
        void LateUpdate()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == Bootstrap.PortScenes.StoryIntro)
                Destroy(gameObject);
        }
    }
}
