using System;

namespace LDY.Hud.Core {
    // 화면 폭보다 넓게 퍼진 대상(예: 1-4 위쪽 벽 AAA)을 멈췄을 때 "||" 아이콘을 둘 자리(월드 좌표, 순수 계산).
    // 대상 가운데·오른쪽 위 모서리는 화면 밖일 수 있으므로, 화면과 대상이 겹친 영역의 오른쪽 끝에서 Inset만큼 안쪽에 둔다.
    // 위치는 카메라 기준 오프셋으로 부드럽게 따라가게 해서(카메라가 움직여도 화면 안 자리는 고정) 갑자기 튀지 않게 한다.
    public static class LongTargetAnchor {
        // 대상 폭이 화면 폭의 이 비율을 넘으면 "긴 대상".
        public const float WidthRatio = 0.4f;
        // 겹친 영역 오른쪽 끝에서 안쪽으로 들어오는 거리(유닛).
        public const float Inset = 1.5f;
        // 화면 위·아래 가장자리에서 띄우는 거리(유닛). 화면 위쪽 HUD에 가려지지 않게.
        public const float VerticalMargin = 1f;
        // 따라가는 속도(1/초). 클수록 빨리 붙는다.
        public const float FollowRate = 14f;

        public static bool IsLong(HudRect target, HudRect view) =>
            view.Width > 0f && target.Width > view.Width * WidthRatio;

        // 두 영역의 겹친 부분. 겹치지 않으면 false(대상이 완전히 화면 밖).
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

        // 겹친 영역 오른쪽 끝에서 inset 안쪽 x. 겹친 폭이 좁으면 가운데를 넘어가지 않는다.
        public static float RightInsideX(HudRect overlap, float inset) =>
            overlap.X + overlap.Width - Math.Min(Math.Max(0f, inset), overlap.Width * 0.5f);

        // 아래쪽 y가 bottom이고 높이가 height인 것이 화면 안(위·아래 margin 여백)에 들어오게 제한. 화면이 너무 낮으면 가운데.
        public static float ClampBottom(float bottom, float height, HudRect view, float margin) {
            var min = view.Y + margin;
            var max = view.Top - margin - Math.Max(0f, height);
            if (max < min)
                return (view.Y + view.Top - height) * 0.5f;
            return Math.Min(Math.Max(bottom, min), max);
        }

        // 지수 감쇠로 target에 다가간다(프레임 속도와 무관). dt가 0 이하면 그대로.
        public static float Follow(float current, float target, float deltaTime, float rate) {
            if (deltaTime <= 0f || rate <= 0f)
                return current;
            var k = 1f - (float)Math.Exp(-rate * deltaTime);
            return current + (target - current) * k;
        }
    }
}
