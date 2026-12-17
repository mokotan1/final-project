using UnityEngine;

namespace CushionChallenge.Bootstrap
{
    /// <summary>Every launch starts at the title, including the first visit.</summary>
    public class BootSceneController : MonoBehaviour
    {
        void Start() => SceneFlow.LoadMainMenu();
    }
}
