using System;
using System.Collections.Generic;

namespace LDY.Hud.Core {
    // 말풍선 위치·상태 규칙(월드 좌표, 순수 계산).
    // 회전하는 대상은 콜라이더 AABB가 프레임마다 변하므로 AABB 윗변에 붙이면 말풍선이 출렁인다. 대신 회전축(pivot) 위,
    // 대상이 돌면서 닿는 최대 반경(reach) 위에 고정한다. 반경은 회전해도 변하지 않는다.
    public static class CueBubbleRules {
        // 멈춘 대상을 R로 골랐을 때(C를 한 번 더 누르면 풀림) 아이콘 밝기. 평소는 1.
        public const float ReleaseIconBrightness = 0.6f;

        // pivot에서 가장 먼 점까지의 거리. xy는 x0,y0,x1,y1,... 로 이어 붙인 월드 좌표(스프라이트 경계 모서리 등).
        public static float MaxReach(float pivotX, float pivotY, IReadOnlyList<float> xy) {
            var best = 0f;
            if (xy == null)
                return best;

            for (var i = 0; i + 1 < xy.Count; i += 2) {
                var dx = xy[i] - pivotX;
                var dy = xy[i + 1] - pivotY;
                best = Math.Max(best, (float)Math.Sqrt(dx * dx + dy * dy));
            }

            return best;
        }

        // 가운데가 pivotX, 윗변이 pivotY + reach인 영역(CueStack.Lift·말풍선 배치가 읽는 영역). 너비는 대상 너비 그대로.
        public static HudRect AnchorAbovePivot(HudRect bounds, float pivotX, float pivotY, float reach) {
            reach = Math.Max(0f, reach);
            return new HudRect(pivotX - bounds.Width * 0.5f, pivotY - reach, bounds.Width, reach * 2f);
        }

        // 윗변만 amount만큼 올린다(멈춤 테두리 장식과 겹치지 않게).
        public static HudRect RaiseTop(HudRect bounds, float amount) =>
            new HudRect(bounds.X, bounds.Y, bounds.Width, bounds.Height + Math.Max(0f, amount));

        // 멈춤 테두리 장식이 대상 경계 밖으로 나오는 월드 거리. 회전 대상은 모서리 방향으로 반경이 √2배 늘어난다.
        public static float RingClearance(bool stopped, int marginCells, float pixelsPerUnit, bool rotating) {
            if (!stopped || marginCells <= 0 || pixelsPerUnit <= 0f)
                return 0f;

            var clearance = marginCells / pixelsPerUnit;
            return rotating ? clearance * 1.4142135f : clearance;
        }

        public static float IconBrightness(bool stopped) => stopped ? ReleaseIconBrightness : 1f;
    }
}
