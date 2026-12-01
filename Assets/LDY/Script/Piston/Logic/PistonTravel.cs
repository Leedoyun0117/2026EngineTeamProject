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
    }
}
