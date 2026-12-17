using CushionChallenge.Core;
using UnityEngine;

namespace CushionChallenge.Bootstrap
{
    // Fit the entire room to the same letterboxed area as the HUD before cue input runs.
    [DefaultExecutionOrder(-300)]
    [RequireComponent(typeof(Camera))]
    public sealed class PortSceneCamera : MonoBehaviour
    {
        Camera _camera;

        void Awake() => _camera = GetComponent<Camera>();

        void Update()
        {
            float size = HalfHeight(_camera.aspect);
            if (!Mathf.Approximately(_camera.orthographicSize, size))
                _camera.orthographicSize = size;
        }

        static float HalfHeight(float aspect) => 0.5f * Mathf.Max(GameConstants.TargetHeight,
            GameConstants.TargetWidth / Mathf.Max(0.01f, aspect));

        public static Camera EnsureMainCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
                camGo.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            cam.orthographicSize = HalfHeight(cam.aspect);
            cam.transform.position = new Vector3(GameConstants.TargetWidth * 0.5f, GameConstants.TargetHeight * 0.5f, -10f);
            cam.backgroundColor = new Color32(15, 15, 15, 255); // rm_game Background colour 0xff0f0f0f.
            return cam;
        }

        public static void ApplyToExisting(Camera cam)
        {
            if (cam == null)
                return;
            cam.orthographic = true;
            cam.orthographicSize = HalfHeight(cam.aspect);
            cam.transform.position = new Vector3(GameConstants.TargetWidth * 0.5f, GameConstants.TargetHeight * 0.5f, -10f);
            cam.backgroundColor = Color.black;
            if (cam.GetComponent<PortSceneCamera>() == null)
                cam.gameObject.AddComponent<PortSceneCamera>();
        }
    }
}
