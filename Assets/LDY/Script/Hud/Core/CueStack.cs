using System.Collections.Generic;

namespace LDY.Hud.Core {
    // 말풍선이 다른 대상 위에 겹쳐 그려지지 않게, 대상 위에 쌓인 다른 대상들을 따라 올라가 덩어리 맨 위를 찾는다.
    // 말풍선은 대상 윗변 가운데에서 위로 reach(월드 단위)만큼, 좌우로 halfWidth만큼 차지한다고 본다.
    public static class CueStack {
        private const float Epsilon = 0.001f;
        private const int MaxSteps = 64;

        // 반환값은 target과 같은 X·Y·너비에, 윗변만 덩어리 맨 위로 올린 영역(겹치는 것이 없으면 target 그대로).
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
