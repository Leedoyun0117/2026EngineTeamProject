using System;

namespace LDY.Piston {
    // 확대·축소는 고정점(마운트: Down이면 천장, Up이면 바닥) 기준으로 전체가 같은 비율(엔진 없음)
    // 높이는 전부 진행축 u(Down: u=y, Up: u=-y). u에선 마운트가 위, 찍는 쪽이 아래
    //  - 대기 위치의 머리 고정변: 마운트에서 restOffset*s 만큼 찍는 쪽
    //  - 머리 높이: headHeight*s
    //  - 찍는 거리: stroke*s  (바닥·상자가 더 가까우면 PistonTravel이 그쪽을 따른다)
    // 작아지면 훑는 구간이 원래 구간 안으로 들어가서 포탄 통과 공간 생김, 커지면 더 넓게 훑음
    public static class PistonScale {
        public const float MinFactor = 0.05f;

        // 처음 크기가 0에 가까우면 1(0 나눗셈 방지)
        public static float Factor(float current, float baseScale) =>
            Math.Abs(baseScale) < 1e-4f ? 1f : Math.Max(MinFactor, Math.Abs(current / baseScale));

        // restOffset = 마운트 → 고정변 거리(기둥 길이, 0이면 마운트에 붙음, 음수 허용)
        public static float RestBase(float mountU, float restOffset, float s) => mountU - restOffset * s;

        public static float HeadHeight(float headHeight, float s) => headHeight * s;

        public static float Stroke(float stroke, float s) => Math.Max(0f, stroke) * s;

        public static float EndBase(float mountU, float restOffset, float stroke, float s) => mountU - (restOffset + Math.Max(0f, stroke)) * s;

        // 마운트에서 머리 찍는 면이 끝까지 갔을 때의 거리.
        public static float Reach(float restOffset, float headHeight, float stroke, float s) => (restOffset + headHeight + Math.Max(0f, stroke)) * s;

        // 필요 길이가 가용 길이보다 tolerance 넘게 크면 false(확대 거부)
        public static bool Fits(float needed, float available, float tolerance = 0.05f) => needed <= available + tolerance;

        // 머리 폭이 s배로 양쪽 확장될 때 좌우 빈 칸에 들어가는지
        public static bool FitsWidth(float width, float s, float freeLeft, float freeRight, float tolerance = 0.05f) {
            var half = width * s * 0.5f;
            return half <= freeLeft + tolerance && half <= freeRight + tolerance;
        }
    }

    // 시작 위치 보정: 머리가 받침에 닿은 채 놓여 이동 거리 ≈ 0인 피스톤을 마운트 면 위로 접은 위치에서 시작하게 함
    // 접힘은 마운트가 박힌 천장(바닥) 타일 두께까지만(위층으로 튀어나옴 방지)
    public readonly struct StartFixPlan {
        public StartFixPlan(bool needed, bool possible, float mount, float restBase, float raise, float strokeBefore, float strokeAfter) {
            Needed = needed;
            Mount = mount;
            Possible = possible;
            RestBase = restBase;
            Raise = raise;
            StrokeBefore = strokeBefore;
            StrokeAfter = strokeAfter;
        }

        public bool Needed { get; }
        public float Mount { get; } // 보정 후 마운트(u). 기둥 길이 유지
        public bool Possible { get; }
        public float RestBase { get; } // 보정 후 머리 고정변(u). Needed 아니면 현재 값
        public float Raise { get; } // 마운트 면 위로 접은 양(천장 타일 안쪽 깊이)
        public float StrokeBefore { get; }
        public float StrokeAfter { get; }
    }

    public static class PistonStartFix {
        public const float StuckStroke = 0.1f;

        // surface: 찍는 쪽 멈춤 면(u, 더 작은 값)
        // mountFace: 마운트가 붙을 면(u), retractRoom: 그 면 안쪽 타일 두께(최대 접힘 깊이)
        public static StartFixPlan Plan(float mountU, float restBase, float headHeight, float surface, float mountFace, float retractRoom) {
            var before = Math.Max(0f, restBase - headHeight - surface);
            var detached = mountFace - mountU > StuckStroke; // 마운트가 붙을 면에서 떨어져 떠 있음
            var needed = before < StuckStroke || detached;
            if (!needed) return new StartFixPlan(false, true, mountU, restBase, 0f, before, before);

            var rod = mountU - restBase; // 기둥 길이 유지
            var raise = Math.Max(0f, retractRoom);
            var newMount = mountFace + raise;
            var newBase = newMount - rod;
            var after = Math.Max(0f, newBase - headHeight - surface);
            return new StartFixPlan(true, after >= StuckStroke, newMount, newBase, raise, before, after);
        }
    }
}
