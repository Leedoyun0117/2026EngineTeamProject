using System;

namespace LDY.Ending.Core {
    // 엔딩의 구간. 순서대로 흘러가며 Done이 끝이다.
    public enum EndingPhase {
        Delay = 0,       // 클리어 직후 기다림(FlowSettings.clearReturnDelaySeconds)
        Blackout = 1,    // 화면이 검게 덮인다
        Restore = 2,     // "Cursor.exe" 복원 창 + 진행 막대 + 아이콘이 모인다
        WindowClose = 3, // 창이 닫힌다
        Reveal = 4,      // 캐릭터가 반짝이며 나타난다
        Line1 = 5,       // 첫 줄(타이핑)
        Line2 = 6,       // 둘째 줄(타이핑)
        Pointer = 7,     // 포인터가 캐릭터가 된다 + 셋째 줄
        FadeOut = 8,     // 암전
        Done = 9
    }

    // 어느 시각의 구간과 그 안에서의 위치. Progress는 0~1(길이 0인 구간은 1).
    public readonly struct EndingFrame {
        public EndingFrame(EndingPhase phase, float local, float duration, float time) {
            Phase = phase;
            Local = local;
            Duration = duration;
            Time = time;
            Progress = duration > 0f ? Clamp01(local / duration) : 1f;
        }

        public EndingPhase Phase { get; }
        public float Local { get; }
        public float Duration { get; }
        public float Progress { get; }
        public float Time { get; }

        public bool IsBefore(EndingPhase phase) => Phase < phase;
        public bool IsAfter(EndingPhase phase) => Phase > phase;

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    // 구간 길이들로 시작 시각을 미리 계산하고, 시각 → 구간을 돌려준다. 상태가 없어 같은 시각에는 언제나 같은 답.
    public sealed class EndingTimeline {
        public const int PhaseCount = (int)EndingPhase.Done;

        private readonly float[] _starts = new float[PhaseCount + 1];

        // seconds[i] = (EndingPhase)i 구간 길이. 음수·NaN·무한대는 0으로 본다.
        public EndingTimeline(params float[] seconds) {
            if (seconds == null || seconds.Length != PhaseCount)
                throw new ArgumentException("구간 길이는 " + PhaseCount + "개여야 한다.", nameof(seconds));
            var t = 0f;
            for (var i = 0; i < PhaseCount; i++) {
                _starts[i] = t;
                t += Sanitize(seconds[i]);
            }

            _starts[PhaseCount] = t;
        }

        public float Total => _starts[PhaseCount];

        public float StartOf(EndingPhase phase) => _starts[Index(phase)];

        public float DurationOf(EndingPhase phase) =>
            phase == EndingPhase.Done ? 0f : _starts[Index(phase) + 1] - _starts[Index(phase)];

        // 구간 경계 시각은 다음 구간에 속한다(시작 포함, 끝 제외). 길이 0인 구간은 건너뛴다.
        public EndingFrame Evaluate(float time) {
            if (float.IsNaN(time) || time < 0f) time = 0f;
            for (var i = 0; i < PhaseCount; i++)
                if (time < _starts[i + 1])
                    return new EndingFrame((EndingPhase)i, time - _starts[i], _starts[i + 1] - _starts[i], time);
            return new EndingFrame(EndingPhase.Done, 0f, 0f, time);
        }

        private static int Index(EndingPhase phase) => phase < 0 ? 0 : phase > EndingPhase.Done ? PhaseCount : (int)phase;

        private static float Sanitize(float s) => float.IsNaN(s) || float.IsInfinity(s) || s < 0f ? 0f : s;
    }
}
