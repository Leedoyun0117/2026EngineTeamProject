using System;

namespace LDY.Ending.Core {
    // 크레딧의 구간. 순서대로 흘러가며 Done이 끝이다.
    public enum CreditsPhase {
        Delay = 0,    // 클리어 직후 기다림(FlowSettings.clearReturnDelaySeconds)
        Blackout = 1, // 화면이 검게 덮인다
        Scroll = 2,   // 창 안에서 크레딧이 아래 → 위로 흐른다
        Hold = 3,     // 마지막 줄이 가운데 멈춘 채 기다림
        FadeOut = 4,  // 암전
        Done = 5
    }

    // 어느 시각의 구간과 그 안에서의 위치. Progress는 0~1(길이 0인 구간은 1).
    public readonly struct CreditsFrame {
        public CreditsFrame(CreditsPhase phase, float local, float duration, float time) {
            Phase = phase;
            Local = local;
            Duration = duration;
            Time = time;
            Progress = duration > 0f ? Clamp01(local / duration) : 1f;
        }

        public CreditsPhase Phase { get; }
        public float Local { get; }
        public float Duration { get; }
        public float Progress { get; }
        public float Time { get; }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    // 구간 길이들로 시작 시각을 미리 계산하고, 시각 → 구간을 돌려준다. 상태가 없어 같은 시각에는 언제나 같은 답.
    public sealed class CreditsTimeline {
        public const int PhaseCount = (int)CreditsPhase.Done;

        private readonly float[] _starts = new float[PhaseCount + 1];

        // 음수·NaN·무한대는 0으로 본다.
        public CreditsTimeline(float delay, float blackout, float scroll, float hold, float fadeOut) {
            var seconds = new[] { delay, blackout, scroll, hold, fadeOut };
            var t = 0f;
            for (var i = 0; i < PhaseCount; i++) {
                _starts[i] = t;
                t += Sanitize(seconds[i]);
            }

            _starts[PhaseCount] = t;
        }

        public float Total => _starts[PhaseCount];

        public float StartOf(CreditsPhase phase) => _starts[Index(phase)];

        public float DurationOf(CreditsPhase phase) =>
            phase == CreditsPhase.Done ? 0f : _starts[Index(phase) + 1] - _starts[Index(phase)];

        // 구간 경계 시각은 다음 구간에 속한다(시작 포함, 끝 제외). 길이 0인 구간은 건너뛴다.
        public CreditsFrame Evaluate(float time) {
            if (float.IsNaN(time) || time < 0f) time = 0f;
            for (var i = 0; i < PhaseCount; i++)
                if (time < _starts[i + 1])
                    return new CreditsFrame((CreditsPhase)i, time - _starts[i], _starts[i + 1] - _starts[i], time);
            return new CreditsFrame(CreditsPhase.Done, 0f, 0f, time);
        }

        private static int Index(CreditsPhase phase) =>
            phase < 0 ? 0 : phase > CreditsPhase.Done ? PhaseCount : (int)phase;

        private static float Sanitize(float s) => float.IsNaN(s) || float.IsInfinity(s) || s < 0f ? 0f : s;
    }

    internal static class CoreGuard {
        public static void NotNull(object value, string name) {
            if (value == null) throw new ArgumentNullException(name);
        }
    }
}
