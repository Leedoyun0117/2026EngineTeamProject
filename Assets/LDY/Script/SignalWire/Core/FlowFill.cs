using System;

namespace LDY.SignalWire.Core {
    // 연결 하나의 "차오름" 정도(0..1). 소스가 켜지면 travelSeconds 동안 0→1로 차오르고, 꺼지면 같은 속도로 1→0으로 빠진다.
    public sealed class FlowFill {
        private readonly float _seconds;

        public FlowFill(float travelSeconds) {
            _seconds = Math.Max(0f, travelSeconds);
        }

        public float Progress { get; private set; }
        public WirePhase Phase => Progress <= 0f ? WirePhase.Dim : Progress >= 1f ? WirePhase.Lit : WirePhase.Travel;

        // 값이 바뀌었으면 true.
        public bool Tick(float deltaSeconds, bool on) {
            var before = Progress;
            var target = on ? 1f : 0f;
            if (_seconds <= 0f) Progress = target;
            else {
                var step = Math.Max(0f, deltaSeconds) / _seconds;
                Progress = on ? Math.Min(1f, Progress + step) : Math.Max(0f, Progress - step);
            }

            return Math.Abs(Progress - before) > 1e-6f;
        }
    }
}
