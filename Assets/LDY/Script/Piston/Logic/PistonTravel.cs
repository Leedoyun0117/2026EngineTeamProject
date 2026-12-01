using System;

namespace LDY.Piston {
    public enum StopKind {
        Floor,
        Stopper
    }

    public readonly struct StopSurface {
        public StopSurface(float top, StopKind kind) {
            Top = top;
            Kind = kind;
        }

        public float Top { get; }
        public StopKind Kind { get; }
    }

    // EndTop: 끝 위치의 고정변 높이(방향 없는 계산에서는 머리 윗변, 방향 포함 계산에서는 Up이면 아랫변).
    public readonly struct TravelEnd {
        public TravelEnd(float endTop, bool onStopper) {
            EndTop = endTop;
            OnStopper = onStopper;
        }

        public float EndTop { get; }
        public bool OnStopper { get; }
    }

    // 높이는 모두 머리 윗변(y) 기준. 머리는 윗변을 피벗으로 커지고 줄어든다.
    public static class PistonTravel {
        // 원래 크기의 머리가 바닥에 닿는 윗변 높이. 줄어든 머리는 여기서 멈춰 아래에 틈이 생긴다.
        public static float StrokeLimitTop(float floorTop, float originalHeight) => floorTop + originalHeight;

        public static TravelEnd End(float restTop, float strokeLimitTop, StopSurface? obstacle, float height) {
            var end = strokeLimitTop;
            var onStopper = false;
            if (obstacle.HasValue) {
                var touch = obstacle.Value.Top + height;
                if (touch >= end) {
                    end = touch;
                    onStopper = obstacle.Value.Kind == StopKind.Stopper;
                }
            }

            return new TravelEnd(Math.Min(restTop, end), onStopper);
        }

        public static float MaxOffset(float restTop, TravelEnd end) => Math.Max(0f, restTop - end.EndTop);

        public static float GapBelow(float endTop, float height, float floorTop) => Math.Max(0f, endTop - height - floorTop);

        // ---- 방향 포함. 높이는 모두 고정변(Down: 윗변, Up: 아랫변) 기준이고, surface·obstacle.Top은 멈추는 면
        //      (Down: 바닥·상자 윗면, Up: 천장·상자 아랫면). 머리는 고정변을 피벗으로 커지고 줄어든다. ----

        public static float StrokeLimitBase(float surface, float originalHeight, PistonDirection direction) =>
            PistonAxis.FromAxis(StrokeLimitTop(PistonAxis.ToAxis(surface, direction), originalHeight), direction);

        public static TravelEnd End(float restBase, float strokeLimitBase, StopSurface? obstacle, float height, PistonDirection direction) {
            StopSurface? onAxis = null;
            if (obstacle.HasValue) onAxis = new StopSurface(PistonAxis.ToAxis(obstacle.Value.Top, direction), obstacle.Value.Kind);
            var end = End(PistonAxis.ToAxis(restBase, direction), PistonAxis.ToAxis(strokeLimitBase, direction), onAxis, height);
            return new TravelEnd(PistonAxis.FromAxis(end.EndTop, direction), end.OnStopper);
        }

        public static float MaxOffset(float restBase, TravelEnd end, PistonDirection direction) =>
            Math.Max(0f, PistonAxis.ToAxis(restBase, direction) - PistonAxis.ToAxis(end.EndTop, direction));

        // 줄어든 머리가 끝까지 갔을 때 찍는 면과 멈추는 면 사이 틈.
        public static float Gap(float endBase, float height, float surface, PistonDirection direction) =>
            GapBelow(PistonAxis.ToAxis(endBase, direction), height, PistonAxis.ToAxis(surface, direction));
    }
}
