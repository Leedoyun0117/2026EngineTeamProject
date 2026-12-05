using System;

namespace LDY.Piston {
    // 확대·축소는 고정점(마운트: Down이면 천장, Up이면 바닥)을 기준으로 피스톤 전체가 같은 비율로 커지고 작아진다(엔진 없음).
    // 모든 높이는 진행축 u(Down: u=y, Up: u=-y)로 쓴다. u에서는 마운트가 위, 찍는 쪽이 아래다.
    //  - 대기 위치의 머리 고정변: 마운트에서 restOffset*s 만큼 찍는 쪽
    //  - 머리 높이: headHeight*s
    //  - 찍는 거리: stroke*s  (바닥·상자가 더 가까우면 PistonTravel이 그쪽을 따른다)
    // 그래서 작아진 피스톤이 훑는 구간은 원래 구간 안에 들어가고(포탄이 지나갈 공간이 생긴다), 커지면 더 넓은 구간을 훑는다.
    public static class PistonScale {
        public const float MinFactor = 0.05f;

        // 지금 크기 / 처음 크기. 처음 크기가 0에 가까우면 1.
        public static float Factor(float current, float baseScale) =>
            Math.Abs(baseScale) < 1e-4f ? 1f : Math.Max(MinFactor, Math.Abs(current / baseScale));

        // 대기 위치의 머리 고정변(u). restOffset은 마운트에서 고정변까지의 거리(기둥 길이, 0이면 마운트에 붙음, 음수도 허용).
        public static float RestBase(float mountU, float restOffset, float s) => mountU - restOffset * s;

        public static float HeadHeight(float headHeight, float s) => headHeight * s;

        public static float Stroke(float stroke, float s) => Math.Max(0f, stroke) * s;

        // 찍은 위치(끝)의 머리 고정변(u).
        public static float EndBase(float mountU, float restOffset, float stroke, float s) => mountU - (restOffset + Math.Max(0f, stroke)) * s;

        // 마운트에서 머리 찍는 면이 끝까지 갔을 때의 거리.
        public static float Reach(float restOffset, float headHeight, float stroke, float s) => (restOffset + headHeight + Math.Max(0f, stroke)) * s;

        // 공간 부족 판정: 필요한 길이가 쓸 수 있는 길이보다 tolerance 넘게 크면 false(커지지 않는다).
        public static bool Fits(float needed, float available, float tolerance = 0.05f) => needed <= available + tolerance;

        // 가로: 머리 폭이 s배가 되어 양쪽으로 커질 때 좌우 빈 칸(중심에서 벽까지)에 들어가는가.
        public static bool FitsWidth(float width, float s, float freeLeft, float freeRight, float tolerance = 0.05f) {
            var half = width * s * 0.5f;
            return half <= freeLeft + tolerance && half <= freeRight + tolerance;
        }
    }

    // 시작 위치 보정: 머리가 받침(바닥·기둥)에 닿은 채 놓여 움직일 거리가 0에 가까운 피스톤을, 마운트 면에서 위로 접힌 위치에서 시작해 내려찍게 바꾼다.
    // 접힘은 마운트가 박힌 천장(또는 바닥) 타일 두께까지만 허용한다(위층으로 튀어나오지 않게).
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
        public float Mount { get; }          // 보정 후 마운트(u). 기둥 길이는 그대로
        public bool Possible { get; }
        public float RestBase { get; }       // 보정 후 머리 고정변(u). Needed가 아니면 지금 값
        public float Raise { get; }          // 마운트 면보다 위로 접은 양(천장 타일 안쪽 깊이)
        public float StrokeBefore { get; }
        public float StrokeAfter { get; }
    }

    public static class PistonStartFix {
        public const float StuckStroke = 0.1f;

        // restBase: 지금 머리 고정변(u), headHeight: 머리 높이, surface: 찍는 쪽 멈춤 면(u, 더 작은 값),
        // mountFace: 마운트가 붙을 면(u, 천장 아랫면), retractRoom: 그 면 안쪽 타일 두께(접을 수 있는 최대 깊이).
        public static StartFixPlan Plan(float mountU, float restBase, float headHeight, float surface, float mountFace, float retractRoom) {
            var before = Math.Max(0f, restBase - headHeight - surface);
            var detached = mountFace - mountU > StuckStroke;   // 마운트가 붙을 면에서 떨어져 떠 있다
            var needed = before < StuckStroke || detached;
            if (!needed) return new StartFixPlan(false, true, mountU, restBase, 0f, before, before);

            var rod = mountU - restBase;   // 기둥 길이는 유지
            var raise = Math.Max(0f, retractRoom);
            var newMount = mountFace + raise;
            var newBase = newMount - rod;
            var after = Math.Max(0f, newBase - headHeight - surface);
            return new StartFixPlan(true, after >= StuckStroke, newMount, newBase, raise, before, after);
        }
    }
}
