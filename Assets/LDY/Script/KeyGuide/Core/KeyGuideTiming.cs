using System;

namespace LDY.KeyGuide.Core {
    // 시간(초)은 호출부가 unscaledTime으로 넘김. 여기선 엔진 시계 안 읽음
    public static class KeyGuideBlink {
        // min ↔ 1.0 코사인 왕복, t=0에서 1.0
        public static float Alpha(double time, float period, float min) {
            if (period <= 0f) return 1f;
            var phase = time % period / period;
            var wave = (Math.Cos(phase * Math.PI * 2.0) + 1.0) * 0.5; // 1 → 0 → 1
            return (float)(min + (1.0 - min) * wave);
        }
    }

    // 방향키 입력 시 화살표 잠깐 눌림 표시용
    public sealed class KeyGuidePressFlash {
        private double _until = double.NegativeInfinity;

        public void Trigger(double now, float seconds) => _until = now + seconds;

        public bool IsOn(double now) => now < _until;

        public void Clear() => _until = double.NegativeInfinity;
    }
}
