using System;
using System.Collections.Generic;

namespace LDY.Hud.Core {
    // 말풍선 위치·상태 규칙(월드 좌표)
    // 회전 대상은 AABB가 매 프레임 변해서 윗변에 붙이면 말풍선이 출렁임 → 회전축(pivot) 위,
    // 돌면서 닿는 최대 반경(reach) 위에 고정. 반경은 회전해도 불변
    public static class CueBubbleRules {
        // 멈춘 대상을 R로 골랐을 때(C 한 번 더 누르면 해제) 아이콘 밝기. 평소 1
        public const float ReleaseIconBrightness = 0.6f;

        // xy = x0,y0,x1,y1,... 로 이어 붙인 월드 좌표(스프라이트 경계 모서리 등)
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

        // 중심 pivotX, 윗변 pivotY + reach(CueStack.Lift·말풍선 배치가 읽는 영역). 너비는 대상 그대로
        public static HudRect AnchorAbovePivot(HudRect bounds, float pivotX, float pivotY, float reach) {
            reach = Math.Max(0f, reach);
            return new HudRect(pivotX - bounds.Width * 0.5f, pivotY - reach, bounds.Width, reach * 2f);
        }

        // 멈춤 테두리 장식과 안 겹치게 윗변만 올림
        public static HudRect RaiseTop(HudRect bounds, float amount) =>
            new HudRect(bounds.X, bounds.Y, bounds.Width, bounds.Height + Math.Max(0f, amount));

        // 멈춤 테두리가 대상 경계 밖으로 나오는 월드 거리. 회전 대상은 모서리 방향으로 √2배
        public static float RingClearance(bool stopped, int marginCells, float pixelsPerUnit, bool rotating) {
            if (!stopped || marginCells <= 0 || pixelsPerUnit <= 0f)
                return 0f;

            var clearance = marginCells / pixelsPerUnit;
            return rotating ? clearance * 1.4142135f : clearance;
        }

        public static float IconBrightness(bool stopped) => stopped ? ReleaseIconBrightness : 1f;
    }
}
