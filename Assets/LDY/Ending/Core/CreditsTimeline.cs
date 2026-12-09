using System;

namespace LDY.Ending.Core {
    public enum CreditsPhase {
        Delay = 0, // 클리어 직후 대기(FlowSettings.clearReturnDelaySeconds)
        Blackout = 1,
        Scroll = 2, // 창 안에서 아래 → 위로 흐름
        Hold = 3, // 마지막 줄 중앙 정지 상태로 대기
        FadeOut = 4,
        Done = 5
    }

    // Progress 0~1(길이 0 구간은 1)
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

    // 시작 시각을 미리 계산해 두는 무상태 구조 - 같은 시각엔 항상 같은 결과
    public sealed class CreditsTimeline {
        public const int PhaseCount = (int)CreditsPhase.Done;

        private readonly float[] _starts = new float[PhaseCount + 1];

        // 음수·NaN·무한대는 0 처리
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

        // 경계 시각은 다음 구간 소속(시작 포함, 끝 제외). 길이 0 구간은 스킵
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
