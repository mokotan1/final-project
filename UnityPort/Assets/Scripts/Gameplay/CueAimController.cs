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
        Camera _cam;
        GameRoomController _room;
        GameMakerGameplayUi _ui;
        float _charge;
        const float MaxPower = 18f;
        const float PowerPerPixel = 0.075f;

        public static float PowerForDragDistance(float distance) => Mathf.Clamp(distance * PowerPerPixel, 0f, MaxPower);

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
            _charge = PowerForDragDistance(Vector2.Distance(roomPointer, (Vector2)_player.transform.position));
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

            if (!CanDragCue())
            {
                _dragging = false;
                _charge = 0f;
                return;
            }

            var mouse = Mouse.current;
            if (mouse == null)
                return;

            var world = _cam.ScreenToWorldPoint(mouse.position.ReadValue());
            var roomMouse = (Vector2)GameMakerDisplay.ToRoom(world);
            var playerPos = (Vector2)_player.transform.position;
            var aimAngle = Mathf.Atan2(playerPos.y - roomMouse.y, roomMouse.x - playerPos.x) * Mathf.Rad2Deg;
            var rad = aimAngle * Mathf.Deg2Rad;
            var cueNearX = playerPos.x + Mathf.Cos(rad) * 28f;
            var cueNearY = playerPos.y - Mathf.Sin(rad) * 28f;
            var mouseDx = roomMouse.x - cueNearX;
            var mouseDy = roomMouse.y - cueNearY;
            var cueAlong = mouseDx * Mathf.Cos(rad) - mouseDy * Mathf.Sin(rad);
            var cueAcross = mouseDx * Mathf.Sin(rad) + mouseDy * Mathf.Cos(rad);
            var cueHit = cueAlong >= -4f && cueAlong <= 223f && Mathf.Abs(cueAcross) <= 10f;

            if (mouse.leftButton.wasPressedThisFrame && cueHit)
                _dragging = true;

            if (_dragging && mouse.leftButton.isPressed)
            {
                var dist = Vector2.Distance(roomMouse, playerPos);
                _charge = PowerForDragDistance(dist);
            }

            if (_dragging && mouse.leftButton.wasReleasedThisFrame)
            {
                if (_charge > 0.5f)
                    WantsShoot = true;
                _dragging = false;
                if (!WantsShoot)
                    _charge = 0f;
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

            if (_ui != null && _ui.BlocksCueDrag())
                return false;

            return true;
        }

        public void ExecuteShot()
        {
            if (_player?.Motor == null)
                return;
            var mouse = Mouse.current;
            if (mouse == null)
                return;
            var world = _cam.ScreenToWorldPoint(mouse.position.ReadValue());
            var dir = (Vector2)GameMakerDisplay.ToRoom(world) - (Vector2)_player.transform.position;
            ExecuteShot(dir, _charge);
        }

        public void ExecuteShot(Vector2 direction, float power)
        {
            if (_player?.Motor == null)
                return;
            _player.Motor.Shoot(direction, power);
            _charge = 0f;
            _dragging = false;
            PortAudio.PlaySfx("snd_shot");
        }
    }
}
