using System;

namespace LDY.Flow.Core {
    // 시도 1회 경과 시간. 엔진 의존 없음 - dt와 running 여부는 외부에서 결정
    // 새 시도 시작 시 Reset. 시도가 끝나도 값이 남아서 기록 저장 쪽이 읽을 수 있음
    public sealed class StageTimer {
        public double Elapsed { get; private set; }

        public void Reset() => Elapsed = 0d;

        // 멈춘 상태·0 이하 시간은 무시
        public bool Tick(float deltaSeconds, bool running) {
            if (!running || deltaSeconds <= 0f) return false;
            Elapsed += deltaSeconds;
            return true;
        }
    }

    // "MM:SS.t" 고정 폭. 선택 화면 기록(MM:SS)과 같은 모양, 60초 넘어도 글자 수 불변
    // 0.1초 단위는 버림(스톱워치 방식). 99:59.9 초과 시 그 값에서 정지
    public static class StageTimeFormat {
        public const long MaxTenths = 99 * 600 + 59 * 10 + 9;

        // 부동소수 오차(12.3 → 122.99999)로 한 칸 모자라게 나오는 것 방지
        private const double Epsilon = 1e-6;

        public static long Tenths(double seconds) {
            var tenths = (long)Math.Floor(Math.Max(0d, seconds) * 10d + Epsilon);
            return Math.Min(tenths, MaxTenths);
        }

        public static string Format(double seconds) {
            var tenths = Tenths(seconds);
            return $"{tenths / 600:00}:{tenths / 10 % 60:00}.{tenths % 10}";
        }
    }
}
