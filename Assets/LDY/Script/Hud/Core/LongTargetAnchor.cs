using System;

namespace LDY.Hud.Core {
    // 화면 폭보다 넓은 대상(예: 1-4 위쪽 벽 AAA)을 멈췄을 때 "||" 아이콘 위치(월드 좌표)
    // 대상 중앙·우상단은 화면 밖일 수 있어서, 화면∩대상 영역 오른쪽 끝에서 Inset만큼 안쪽에 배치
    // 카메라 기준 오프셋으로 부드럽게 따라가서(카메라가 움직여도 화면 내 자리 고정) 튀지 않게
    public static class LongTargetAnchor {
        // 대상 폭이 화면 폭의 이 비율 초과면 "긴 대상"
        public const float WidthRatio = 0.4f;
        // 유닛
        public const float Inset = 1.5f;
        // 상단 HUD에 가려지지 않게 위아래 여백(유닛)
        public const float VerticalMargin = 1f;
        // 1/초, 클수록 빨리 붙음
        public const float FollowRate = 14f;

        public static bool IsLong(HudRect target, HudRect view) =>
            view.Width > 0f && target.Width > view.Width * WidthRatio;

        // 안 겹치면 false(대상이 완전히 화면 밖)
        public static bool TryOverlap(HudRect a, HudRect b, out HudRect overlap) {
            var minX = Math.Max(a.X, b.X);
            var minY = Math.Max(a.Y, b.Y);
            var maxX = Math.Min(a.X + a.Width, b.X + b.Width);
            var maxY = Math.Min(a.Top, b.Top);
            if (maxX <= minX || maxY <= minY) {
                overlap = default;
                return false;
            }

            overlap = new HudRect(minX, minY, maxX - minX, maxY - minY);
            return true;
        }

        // 겹친 폭이 좁으면 중앙을 넘지 않음
        public static float RightInsideX(HudRect overlap, float inset) =>
            overlap.X + overlap.Width - Math.Min(Math.Max(0f, inset), overlap.Width * 0.5f);

        // 화면 안(위아래 margin)으로 제한. 화면이 너무 낮으면 중앙
        public static float ClampBottom(float bottom, float height, HudRect view, float margin) {
            var min = view.Y + margin;
            var max = view.Top - margin - Math.Max(0f, height);
            if (max < min)
                return (view.Y + view.Top - height) * 0.5f;
            return Math.Min(Math.Max(bottom, min), max);
        }

        // 지수 감쇠(프레임 속도 무관). dt 0 이하면 그대로
        public static float Follow(float current, float target, float deltaTime, float rate) {
            if (deltaTime <= 0f || rate <= 0f)
                return current;
            var k = 1f - (float)Math.Exp(-rate * deltaTime);
            return current + (target - current) * k;
        }
    }
}
