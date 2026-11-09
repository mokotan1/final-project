using CushionChallenge.Core;
using UnityEngine;

namespace CushionChallenge.Gameplay
{
    /// <summary>GMS obj_cue Draw_0 first-cushion prediction while drag_power &gt; 0.</summary>
    public static class CueAimGuideMath
    {
        public struct Result
        {
            public Vector2 Start;
            public Vector2 End;
            public float Distance;
            public bool HitsCushion;
        }

        public static float StoppingDistance(float dragPower, float friction, float stopSpeed)
        {
            var steps = Mathf.Max(0, Mathf.CeilToInt((dragPower - stopSpeed) / Mathf.Max(friction, 0.0001f)));
            return Mathf.Max(0f, steps * dragPower - friction * steps * (steps + 1) * 0.5f);
        }

        public static bool TryCompute(
            Vector2 playerRoom,
            float aimDirectionDeg,
            float dragPower,
            out Result guide,
            bool dragging = true,
            float radius = GameConstants.BallRadius,
            float friction = GameConstants.BallFriction,
            float stopSpeed = GameConstants.BallStopSpeed)
        {
            guide = default;
            if (!dragging || dragPower <= 0f)
                return false;

            var left = GameConstants.TableLeft + radius;
            var top = GameConstants.TableTop + radius;
            var right = GameConstants.TableRight - radius;
            var bottom = GameConstants.TableBottom - radius;
            var dir = GameConstants.LengthDir(aimDirectionDeg, 1f);
            var distanceToCushion = 1000000f;

            if (dir.x > 0f)
                distanceToCushion = Mathf.Min(distanceToCushion, (right - playerRoom.x) / dir.x);
            else if (dir.x < 0f)
                distanceToCushion = Mathf.Min(distanceToCushion, (left - playerRoom.x) / dir.x);
            if (dir.y > 0f)
                distanceToCushion = Mathf.Min(distanceToCushion, (bottom - playerRoom.y) / dir.y);
            else if (dir.y < 0f)
                distanceToCushion = Mathf.Min(distanceToCushion, (top - playerRoom.y) / dir.y);

            var stopping = StoppingDistance(dragPower, friction, stopSpeed);
            var guideDistance = Mathf.Min(distanceToCushion, stopping);
            guide = new Result
            {
                Start = playerRoom,
                End = playerRoom + dir * guideDistance,
                Distance = guideDistance,
                HitsCushion = distanceToCushion <= stopping
            };
            return true;
        }
    }
}
