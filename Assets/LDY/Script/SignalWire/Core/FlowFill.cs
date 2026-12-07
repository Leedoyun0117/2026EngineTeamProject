using System;

namespace LDY.SignalWire.Core {
    // 연결 하나의 차오름(0..1). 켜지면 travelSeconds 동안 0→1, 꺼지면 같은 속도로 1→0
    public sealed class FlowFill {
        private readonly float _seconds;

        public FlowFill(float travelSeconds) {
            _seconds = Math.Max(0f, travelSeconds);
        }

        public float Progress { get; private set; }
        public WirePhase Phase => Progress <= 0f ? WirePhase.Dim : Progress >= 1f ? WirePhase.Lit : WirePhase.Travel;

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
