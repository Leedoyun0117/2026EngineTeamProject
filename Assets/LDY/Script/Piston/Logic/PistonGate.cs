using System;
using System.Collections.Generic;

namespace LDY.Piston {
    // 피스톤이 주기적으로 길(띠 모양 구간)을 막았다 여는 "문" 역할일 때의 계산(엔진 없음).
    // 띠: 포탄이 지나는 높이 [bandMin, bandMax]. 머리가 띠와 조금이라도 겹치지 않으면 "열림", 띠 전체를 덮으면 "닫힘".
    // 시간은 PistonCycle 규칙을 따른다(대기 → 찍기 → 유지 → 올라오기). 고정 타임스텝의 올림 오차는 무시한다.
    public readonly struct GateWindow {
        public GateWindow(float start, float end) {
            Start = start;
            End = end;
        }

        public float Start { get; }
        public float End { get; }
        public float Length => End - Start;
    }

    public static class PistonGate {
        // 포탄이 머리 폭을 지나는 데 걸리는 시간. 포탄은 중심의 작은 원(radius)이 지면 레이어에 겹치면 사라진다.
        public static float CrossingSeconds(float headWidth, float bulletRadius, float bulletSpeed) =>
            bulletSpeed <= 0f ? float.PositiveInfinity : (headWidth + 2f * bulletRadius) / bulletSpeed;

        // 머리가 띠에서 완전히 비켜 있는 최대 이동량(대기 위치에서 찍는 쪽으로 간 거리). 음수면 대기 위치에서도 띠와 겹친다.
        public static float ClearOffsetLimit(float restBottom, float restTop, float bandMin, float bandMax, PistonDirection direction) =>
            direction == PistonDirection.Down ? restBottom - bandMax : bandMin - restTop;

        // 머리가 띠 전체를 덮는 이동량 범위 [lo, hi]. lo > hi면 어떻게 움직여도 다 덮지 못한다.
        public static (float lo, float hi) CoverOffsetRange(float restBottom, float restTop, float bandMin, float bandMax, PistonDirection direction) =>
            direction == PistonDirection.Down
                ? (restBottom - bandMin, restTop - bandMax)
                : (bandMax - restTop, bandMin - restBottom);

        // 열림 구간 길이 = 대기 시간 + 대기 위치로 돌아오는 마지막 구간 + 찍기 시작 직후 구간.
        public static float OpenSeconds(PistonTiming timing, float clearLimit) {
            var c = Math.Max(0f, clearLimit);
            return timing.IdleTime + Safe(c, timing.RiseSpeed) + Safe(c, timing.SlamSpeed);
        }

        // 필요한 열림 시간을 채우는 대기 시간(step 단위 올림).
        public static float RequiredIdle(PistonTiming timing, float clearLimit, float requiredOpen, float step = 0.05f) {
            var c = Math.Max(0f, clearLimit);
            var idle = Math.Max(0f, requiredOpen - Safe(c, timing.RiseSpeed) - Safe(c, timing.SlamSpeed));
            return step > 0f ? (float)Math.Ceiling(idle / step - 1e-4) * step : idle;
        }

        public static float Period(PistonTiming timing, float stroke) =>
            timing.IdleTime + Safe(stroke, timing.SlamSpeed) + timing.HoldTime + Safe(stroke, timing.RiseSpeed);

        // 씬 시작 후 처음 count번 주기의 열림 구간(첫 구간은 0초부터).
        public static List<GateWindow> OpenWindows(PistonTiming timing, float stroke, float clearLimit, int count) {
            var list = new List<GateWindow>();
            var c = Math.Min(Math.Max(0f, clearLimit), stroke);
            var period = Period(timing, stroke);
            var start = 0f;
            for (var k = 0; k < count; k++) {
                var slamStart = timing.StartDelay + timing.IdleTime + k * period;
                list.Add(new GateWindow(start, slamStart + Safe(c, timing.SlamSpeed)));
                var riseStart = slamStart + Safe(stroke, timing.SlamSpeed) + timing.HoldTime;
                start = riseStart + Safe(stroke - c, timing.RiseSpeed);
            }

            return list;
        }

        // 띠를 완전히 덮고 있는 구간(닫힘). coverLo = CoverOffsetRange의 lo.
        public static List<GateWindow> ClosedWindows(PistonTiming timing, float stroke, float coverLo, int count) {
            var list = new List<GateWindow>();
            var period = Period(timing, stroke);
            for (var k = 0; k < count; k++) {
                var slamStart = timing.StartDelay + timing.IdleTime + k * period;
                var riseStart = slamStart + Safe(stroke, timing.SlamSpeed) + timing.HoldTime;
                list.Add(new GateWindow(slamStart + Safe(coverLo, timing.SlamSpeed), riseStart + Safe(stroke - coverLo, timing.RiseSpeed)));
            }

            return list;
        }

        // 포탄이 발사 후 [enter, leave]초 동안 머리 폭 안에 있을 때, 그 전부가 열림 구간에 들어가는 발사 시각 범위.
        public static List<GateWindow> FireWindows(IReadOnlyList<GateWindow> open, float enter, float leave) {
            var list = new List<GateWindow>();
            foreach (var w in open) {
                var from = Math.Max(0f, w.Start - enter);
                var to = w.End - leave;
                if (to >= from) list.Add(new GateWindow(from, to));
            }

            return list;
        }

        private static float Safe(float distance, float speed) => speed <= 0f ? 0f : Math.Max(0f, distance) / speed;
    }
}
