using System.Collections.Generic;

namespace LDY.Hud.Core {
    // 말풍선이 다른 대상 위에 겹치지 않게, 위에 쌓인 대상들을 타고 올라가 덩어리 꼭대기를 찾음
    // 말풍선 점유 영역 = 윗변 중앙에서 위로 reach(월드), 좌우 halfWidth
    public static class CueStack {
        private const float Epsilon = 0.001f;
        private const int MaxSteps = 64;

        // target과 같은 X·Y·너비에 윗변만 덩어리 꼭대기로 올린 영역(겹침 없으면 target 그대로)
        public static HudRect Lift(HudRect target, IReadOnlyList<HudRect> others, float halfWidth, float reach) {
            var left = target.CenterX - halfWidth + Epsilon;
            var right = target.CenterX + halfWidth - Epsilon;
            var top = target.Top;

            for (var step = 0; step < MaxSteps; step++) {
                var raised = top;
                foreach (var o in others) {
                    var overlapsX = o.X < right && o.X + o.Width > left;
                    var overlapsY = o.Y < top + reach - Epsilon && o.Top > top + Epsilon;
                    if (overlapsX && overlapsY && o.Top > raised)
                        raised = o.Top;
                }

                if (raised <= top)
                    break;
                top = raised;
            }

            return new HudRect(target.X, target.Y, target.Width, top - target.Y);
        }
    }
}
