namespace LDY.Ending.Core {
    // unscaled 시간으로 진행, 스킵 확정 시 암전 구간으로 점프
    // 틱당 maxStep 제한 - 씬 로드 등으로 프레임이 길게 멈춰도 스크롤이 통째로 넘어가지 않게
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

        // 암전 시작 후엔 스킵할 게 없음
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
