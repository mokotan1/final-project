using CushionChallenge.Bootstrap;
using UnityEngine;

namespace CushionChallenge.UI
{
    public class MainMenuController : MonoBehaviour
    {
        void Start()
        {
            PortSceneCamera.EnsureMainCamera();
            PortUiRuntime.EnsureEventSystem();
            RemoveLegacyMenuCanvas(transform);
            if (GetComponent<GameMakerMainMenu>() == null)
                gameObject.AddComponent<GameMakerMainMenu>();
        }

        static void RemoveLegacyMenuCanvas(Transform menuRoot)
        {
            var legacy = menuRoot.Find(MainMenuUiBuilder.MenuCanvasName);
            if (legacy != null)
                Destroy(legacy.gameObject);
        }
    }
}
