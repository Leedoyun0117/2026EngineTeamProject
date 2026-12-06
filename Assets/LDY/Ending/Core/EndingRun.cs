namespace LDY.Ending.Core {
    // 엔딩 한 번의 진행: 실제 시간(unscaled)을 받아 시각을 올리고, 건너뛰기가 확정되면 암전 구간으로 뛴다.
    // 한 틱에 올리는 시간은 maxStep을 넘지 않는다(씬 로드 등으로 프레임이 길게 멈춰도 연출이 통째로 넘어가지 않게).
    public sealed class EndingRun {
        private readonly EndingTimeline _timeline;
        private readonly float _maxStep;

        public EndingRun(EndingTimeline timeline, float skipHoldSeconds, float maxStep = 0.1f) {
            _timeline = timeline;
            _maxStep = maxStep > 0f ? maxStep : 0.1f;
            Skip = new SkipHold(skipHoldSeconds);
            Frame = timeline.Evaluate(0f);
        }

        public EndingTimeline Timeline => _timeline;
        public SkipHold Skip { get; }
        public float Time { get; private set; }
        public EndingFrame Frame { get; private set; }
        public bool Skipped { get; private set; }
        public bool Finished => Frame.Phase == EndingPhase.Done;

        // 암전이 시작된 뒤에는 건너뛸 것이 없다.
        public bool CanSkip => Frame.Phase < EndingPhase.FadeOut;

        public EndingFrame Tick(float deltaSeconds, bool skipPressed) {
            if (Finished) return Frame;
            var dt = deltaSeconds > 0f ? (deltaSeconds < _maxStep ? deltaSeconds : _maxStep) : 0f;
            if (CanSkip && Skip.Tick(dt, skipPressed)) {
                Skipped = true;
                var fade = _timeline.StartOf(EndingPhase.FadeOut);
                Time = Time > fade ? Time : fade;
            }
            else {
                Time += dt;
            }

            Frame = _timeline.Evaluate(Time);
            return Frame;
        }
    }
}
