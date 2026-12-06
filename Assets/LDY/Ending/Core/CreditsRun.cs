namespace LDY.Ending.Core {
    // 크레딧 한 번의 진행: 실제 시간(unscaled)을 받아 시각을 올리고, 건너뛰기가 확정되면 암전 구간으로 뛴다.
    // 한 틱에 올리는 시간은 maxStep을 넘지 않는다(씬 로드 등으로 프레임이 길게 멈춰도 스크롤이 통째로 넘어가지 않게).
    public sealed class CreditsRun {
        private readonly CreditsTimeline _timeline;
        private readonly float _maxStep;

        public CreditsRun(CreditsTimeline timeline, float skipHoldSeconds, float maxStep = 0.1f) {
            CoreGuard.NotNull(timeline, nameof(timeline));
            _timeline = timeline;
            _maxStep = maxStep > 0f ? maxStep : 0.1f;
            Skip = new SkipHold(skipHoldSeconds);
            Frame = timeline.Evaluate(0f);
        }

        public CreditsTimeline Timeline => _timeline;
        public SkipHold Skip { get; }
        public float Time { get; private set; }
        public CreditsFrame Frame { get; private set; }
        public bool Skipped { get; private set; }
        public bool Finished => Frame.Phase == CreditsPhase.Done;

        // 암전이 시작된 뒤에는 건너뛸 것이 없다.
        public bool CanSkip => Frame.Phase < CreditsPhase.FadeOut;

        public CreditsFrame Tick(float deltaSeconds, bool skipPressed) {
            if (Finished) return Frame;
            var dt = deltaSeconds > 0f ? (deltaSeconds < _maxStep ? deltaSeconds : _maxStep) : 0f;
            if (CanSkip && Skip.Tick(dt, skipPressed)) {
                Skipped = true;
                var fade = _timeline.StartOf(CreditsPhase.FadeOut);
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
