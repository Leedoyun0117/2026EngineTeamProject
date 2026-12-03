using System;

namespace LDY.Flow.Core {
    // 스테이지 한 번의 시도에서 흐른 시간. 엔진을 모른다. 얼마만큼 흘렀는지(dt)와 지금 흘러도 되는지(running)는 바깥이 정한다.
    // 새 시도가 시작되면 Reset으로 0이 된다. 시도가 끝난 뒤에도 값은 남아서 기록 저장 쪽이 읽을 수 있다.
    public sealed class StageTimer {
        public double Elapsed { get; private set; }

        public void Reset() => Elapsed = 0d;

        // 흘렀으면 true. 멈춘 상태나 음수/0 시간은 무시한다.
        public bool Tick(float deltaSeconds, bool running) {
            if (!running || deltaSeconds <= 0f) return false;
            Elapsed += deltaSeconds;
            return true;
        }
    }

    // "MM:SS.t" 고정 폭 표기. 선택 화면의 클리어 기록(MM:SS)과 같은 모양이고, 60초를 넘겨도 글자 수가 바뀌지 않는다.
    // 0.1초 단위는 올림이 아니라 버림(스톱워치와 같다). 99:59.9를 넘으면 그 값에서 멈춘다.
    public static class StageTimeFormat {
        public const long MaxTenths = 99 * 600 + 59 * 10 + 9;

        // 부동소수 오차(12.3 → 122.99999)로 한 칸 모자라게 나오지 않도록 아주 작은 값을 더한다.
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
