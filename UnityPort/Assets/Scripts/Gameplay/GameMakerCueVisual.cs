using System.Linq;
using CushionChallenge.Core;
using CushionChallenge.Physics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CushionChallenge.Gameplay
{
    /// <summary>GMS obj_cue Draw_0 — spr_cue at 28px + pullback, room coordinates via GameMakerDisplay.</summary>
    public sealed class GameMakerCueVisual : MonoBehaviour
    {
        const float NearOffset = 28f;
        const float PullbackPerPower = 3f;

        CueAimController _aim;
        GameRoomController _room;
        Camera _cam;
        SpriteRenderer _renderer;

        void Awake()
        {
            _aim = GetComponent<CueAimController>();
            _room = GetComponentInParent<GameRoomController>();
            EnsureRenderer();
        }

        void EnsureRenderer()
        {
            var child = transform.Find("GmVisual");
            if (child == null)
            {
                var go = new GameObject("GmVisual");
                child = go.transform;
                child.SetParent(transform, false);
            }

            if (!child.TryGetComponent(out _renderer))
                _renderer = child.gameObject.AddComponent<SpriteRenderer>();

            var sources = Resources.LoadAll<Sprite>("GameArt/Table/spr_cue");
            if (sources.Length > 0)
                _renderer.sprite = sources[0];

            var mat = Resources.Load<Material>("GameArt/GameplayUnlit");
            if (mat != null)
                _renderer.sharedMaterial = mat;

            _renderer.sortingOrder = 3;
        }

        void LateUpdate()
        {
            if (_renderer == null || _aim == null)
                return;

            if (!TryGetDrawState(out var nearRoom, out var angleDeg))
            {
                _renderer.enabled = false;
                return;
            }

            _renderer.enabled = true;
            _renderer.transform.position = GameMakerDisplay.ToDisplay(new Vector3(nearRoom.x, nearRoom.y, 0f));
            _renderer.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
        }

        bool TryGetDrawState(out Vector2 nearRoom, out float angleDeg)
        {
            nearRoom = default;
            angleDeg = 0f;

            var player = _aim.Player;
            if (player == null)
                return false;

            if (_room != null && (_room.Mode == GameModeKind.StoryFiftyRound
                ? _room.StorySession.MatchOver : _room.EndlessRules.GameOver))
                return false;

            if (!AllBallsStopped())
                return false;

            if (IsPlaceMode())
                return false;

            if (_cam == null)
                _cam = Camera.main;

            var playerPos = (Vector2)player.transform.position;
            float cueAngle;
            if (_aim.IsDragging)
            {
                // The controller owns the sampled drag aim used by the guide and shot.
                // The sprite extends from its tip toward the mouse, opposite the push.
                cueAngle = _aim.DragPower == 0f ? 0f : _aim.AimDirectionDeg + 180f;
            }
            else
            {
                var mouse = Mouse.current;
                if (mouse == null || _cam == null)
                    return false;
                var roomMouse = CueAimController.ScreenPointerToRoom(_cam, mouse.position.ReadValue());
                cueAngle = CueAimController.PointDirectionDegrees(playerPos, roomMouse);
            }

            // GMS degrees and Unity display-space rotation both have positive Y up.
            angleDeg = cueAngle;
            var pullback = _aim.IsDragging ? _aim.DragPower * PullbackPerPower : 0f;
            nearRoom = playerPos + GameConstants.LengthDir(cueAngle, NearOffset + pullback);
            return _renderer.sprite != null;
        }

        bool AllBallsStopped() =>
            FindObjectsByType<BilliardBallMotor>(FindObjectsSortMode.None).All(b => !b.IsMoving);

        bool IsPlaceMode()
        {
            if (_room == null)
                return false;
            if (_room.Mode == GameModeKind.StoryFiftyRound && _room.StorySession != null)
                return _room.StorySession.PlaceMode;
            if (_room.EndlessRules != null)
                return _room.EndlessRules.PlaceMode;
            return false;
        }
    }
}
