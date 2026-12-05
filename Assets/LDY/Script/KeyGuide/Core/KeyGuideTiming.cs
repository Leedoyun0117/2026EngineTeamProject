using System;

namespace LDY.KeyGuide.Core {
    // 시간 값(초)은 부르는 쪽이 unscaledTime으로 넘긴다. 여기서는 엔진 시계를 읽지 않는다.
    public static class KeyGuideBlink {
        // min ↔ 1.0을 period초 주기로 부드럽게 오간다(코사인). t=0에서 1.0.
        public static float Alpha(double time, float period, float min) {
            if (period <= 0f) return 1f;
            var phase = time % period / period;
            var wave = (Math.Cos(phase * Math.PI * 2.0) + 1.0) * 0.5; // 1 → 0 → 1
            return (float)(min + (1.0 - min) * wave);
        }
    }

    // 방향키를 눌렀을 때 화살표를 잠깐 눌림으로 보이는 타이머.
    public sealed class KeyGuidePressFlash {
        private double _until = double.NegativeInfinity;

        public void Trigger(double now, float seconds) => _until = now + seconds;

        public bool IsOn(double now) => now < _until;

        public void Clear() => _until = double.NegativeInfinity;
    }
}
