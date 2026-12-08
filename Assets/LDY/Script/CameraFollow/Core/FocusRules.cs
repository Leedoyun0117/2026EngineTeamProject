using System;

namespace LDY.CameraFollow.Core {
    // 초점이 안 움직이면 카메라도 안 움직임
    public static class FocusRules {
        public static float Horizontal(float focus, float player, FollowTuning t) =>
            PushToEdge(focus, player, t.HalfDeadZoneWidth);

        // 땅: 데드존 안이면 유지, 벗어나면 그 높이로. 공중: 한계선 넘을 때만 한계선까지
        public static float Vertical(float focus, float player, bool grounded, FollowTuning t, ViewSize view) {
            if (grounded)
                return Math.Abs(player - focus) > t.HalfDeadZoneHeight ? player : focus;
            return PushToEdge(focus, player, AirborneLimit(t, view));
        }

        // 초점에서 이 거리(칸)를 넘으면 공중이어도 추적
        public static float AirborneLimit(FollowTuning t, ViewSize view) {
            var wanted = t.HalfDeadZoneHeight + t.AirborneEscape * view.Height;
            var screenCap = view.HalfHeight - t.EdgeMargin;
            return Math.Max(t.HalfDeadZoneHeight, Math.Min(wanted, screenCap));
        }

        public static float HorizontalLimit(FollowTuning t, ViewSize view) =>
            Math.Max(t.HalfDeadZoneWidth, view.HalfWidth - t.EdgeMargin);

        public static float PushToEdge(float focus, float player, float halfZone) {
            if (player > focus + halfZone)
                return player - halfZone;
            if (player < focus - halfZone)
                return player + halfZone;
            return focus;
        }
    }
}
