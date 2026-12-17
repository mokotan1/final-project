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
            if (GetComponent<GameMakerMainMenu>() == null)
                gameObject.AddComponent<GameMakerMainMenu>();
        }
    }
}
