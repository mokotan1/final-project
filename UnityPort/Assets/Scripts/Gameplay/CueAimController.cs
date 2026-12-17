using CushionChallenge.Core;
using CushionChallenge.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CushionChallenge.Gameplay
{
    public class CueAimController : MonoBehaviour
    {
        BilliardBallView _player;
        public BilliardBallView Player => _player;
        public float DragPower => _charge;
        public bool IsDragging => _dragging;
        public float AimDirectionDeg => _aimDirectionDeg;
        Camera _cam;
        GameRoomController _room;
        GameMakerGameplayUi _ui;
        float _charge;
        float _aimDirectionDeg;
        float _pendingShotPower;
        Vector2 _pendingShotDir;
        const float MaxPower = 18f;
        const float PowerPerPixel = 0.075f;

        public static float PowerForDragDistance(float distance) => Mathf.Clamp(distance * PowerPerPixel, 0f, MaxPower);

        /// <summary>GameMaker point_direction(from, to) in y-down room space (0=right, 90=up).</summary>
        public static float PointDirectionDegrees(Vector2 from, Vector2 to) =>
            Mathf.Atan2(from.y - to.y, to.x - from.x) * Mathf.Rad2Deg;

        /// <summary>obj_cue aim_direction = point_direction(mouse, player).</summary>
        public static float AimDirectionDegrees(Vector2 roomPointer, Vector2 playerRoomPos) =>
            PointDirectionDegrees(roomPointer, playerRoomPos);

        /// <summary>
        /// Room-space direction for <see cref="Physics.BilliardBallMotor.Shoot"/> matching
        /// GMS lengthdir of point_direction(mouse, player).
        /// </summary>
        public static Vector2 ShotDirectionRoom(Vector2 roomPointer, Vector2 playerRoomPos) =>
            GameConstants.LengthDir(AimDirectionDegrees(roomPointer, playerRoomPos), 1f);

        public static Vector2 ScreenPointerToRoom(Camera cam, Vector2 screenPosition)
        {
            var world = cam.ScreenToWorldPoint(screenPosition);
            return GameMakerDisplay.ToRoom(world);
        }

        public bool WantsShoot { get; private set; }

        public bool TryGetPowerNormalized(out float normalized)
        {
            normalized = MaxPower <= 0f ? 0f : Mathf.Clamp01(_charge / MaxPower);
            return _player != null && _dragging;
        }

        // Capture/fixture helper: same injected power_normalized path GMS parity runners use.
        public void ApplyCaptureDrag(Vector2 roomPointer)
        {
            if (_player == null)
                return;
            _dragging = true;
            var playerPos = (Vector2)_player.transform.position;
            _charge = PowerForDragDistance(Vector2.Distance(roomPointer, playerPos));
            _aimDirectionDeg = AimDirectionDegrees(roomPointer, playerPos);
            _pendingShotPower = _charge;
            _pendingShotDir = GameConstants.LengthDir(_aimDirectionDeg, 1f);
        }

        bool _dragging;

        public void Bind(BilliardBallView player)
        {
            _player = player;
            _cam = Camera.main;
            if (_room == null)
                _room = GetComponentInParent<GameRoomController>();
            if (_ui == null && _room != null)
                _ui = GameMakerGameplayUi.Ensure(_room);
        }

        void Update()
        {
            WantsShoot = false;
            if (_player == null || _cam == null)
                return;

            var mouse = Mouse.current;
            if (mouse == null)
                return;

            ProcessRoomPointer(
                ScreenPointerToRoom(_cam, mouse.position.ReadValue()),
                mouse.leftButton.wasPressedThisFrame,
                mouse.leftButton.isPressed,
                mouse.leftButton.wasReleasedThisFrame);
        }

        /// <summary>
        /// GMS obj_cue Step_0 pointer path in room space. Update() feeds screen→room mouse here.
        /// </summary>
        public void ProcessRoomPointer(Vector2 roomMouse, bool pressedThisFrame, bool held, bool releasedThisFrame)
        {
            WantsShoot = false;
            if (_player == null)
                return;

            if (!CanDragCue())
            {
                _dragging = false;
                _charge = 0f;
                return;
            }

            var playerPos = (Vector2)_player.transform.position;
            // Cue stick angle: point_direction(player, mouse) — same as GMS _cue_angle.
            var cueAngle = PointDirectionDegrees(playerPos, roomMouse);
            var rad = cueAngle * Mathf.Deg2Rad;
            var cueNearX = playerPos.x + Mathf.Cos(rad) * 28f;
            var cueNearY = playerPos.y - Mathf.Sin(rad) * 28f;
            var mouseDx = roomMouse.x - cueNearX;
            var mouseDy = roomMouse.y - cueNearY;
            var cueAlong = mouseDx * Mathf.Cos(rad) - mouseDy * Mathf.Sin(rad);
            var cueAcross = mouseDx * Mathf.Sin(rad) + mouseDy * Mathf.Cos(rad);
            var cueHit = cueAlong >= -4f && cueAlong <= 223f && Mathf.Abs(cueAcross) <= 10f;

            // Always track aim like GMS Step_0 before the drag branch.
            _aimDirectionDeg = AimDirectionDegrees(roomMouse, playerPos);

            if (pressedThisFrame && cueHit)
                _dragging = true;

            if (_dragging && held)
            {
                var dist = Vector2.Distance(roomMouse, playerPos);
                _charge = PowerForDragDistance(dist);
                _aimDirectionDeg = AimDirectionDegrees(roomMouse, playerPos);
            }

            if (_dragging && releasedThisFrame)
            {
                // Capture power/direction at release like GMS before clearing drag state.
                _pendingShotPower = _charge;
                _pendingShotDir = GameConstants.LengthDir(_aimDirectionDeg, 1f);
                if (_pendingShotPower > 0.5f)
                    WantsShoot = true;
                _dragging = false;
                if (!WantsShoot)
                {
                    _charge = 0f;
                    _pendingShotPower = 0f;
                }
            }
        }

        bool CanDragCue()
        {
            if (SettingsPanel.IsOpen) return false;
            if (_room == null)
                return true;
            if (_room.StorySession != null && _room.Mode == GameModeKind.StoryFiftyRound)
            {
                var story = _room.StorySession;
                if (!story.IsHumanTurn() || story.PlaceMode || story.ShotActive || story.InputLocked())
                    return false;
            }
            else if (_room.EndlessRules != null)
            {
                var rules = _room.EndlessRules;
                if (rules.PlaceMode || rules.RewardChoiceOpen || rules.Items.PendingRewardChoice
                    || rules.ShotActive || rules.GameOver)
                    return false;
            }

            if (_ui != null && _ui.BlocksCueDrag(_dragging))
                return false;

            return true;
        }

        public void ExecuteShot()
        {
            if (_player?.Motor == null)
                return;
            if (_pendingShotPower > 0f)
            {
                ExecuteShot(_pendingShotDir, _pendingShotPower);
                _pendingShotPower = 0f;
                return;
            }

            // Fallback for callers that charge via ApplyCaptureDrag without a mouse release.
            var mouse = Mouse.current;
            if (mouse == null || _cam == null)
                return;
            var roomMouse = ScreenPointerToRoom(_cam, mouse.position.ReadValue());
            var playerPos = (Vector2)_player.transform.position;
            ExecuteShot(ShotDirectionRoom(roomMouse, playerPos), _charge);
        }

        public void ExecuteShot(Vector2 direction, float power)
        {
            if (_player?.Motor == null)
                return;
            _player.Motor.Shoot(direction, power);
            _charge = 0f;
            _dragging = false;
            _pendingShotPower = 0f;
            CushionHitPresentation.PlayShotSfx();
        }

        /// <summary>GMS obj_cue Draw_0 guide while dragging with drag_power &gt; 0.</summary>
        public bool TryGetAimGuide(out CueAimGuideMath.Result guide)
        {
            guide = default;
            if (_player == null || !_dragging || _charge <= 0f)
                return false;
            return CueAimGuideMath.TryCompute(
                (Vector2)_player.transform.position,
                _aimDirectionDeg,
                _charge,
                out guide,
                dragging: true);
        }
    }
}
