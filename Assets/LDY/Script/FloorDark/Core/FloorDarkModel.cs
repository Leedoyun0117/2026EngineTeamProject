using System;

namespace LDY.FloorDark {
    // 입력은 (현재 층, 밝기 능력 보유) + unscaled 시간뿐,
    // 출력은 층별 알파. 매번 입력에서 재계산해서 능력 교체·사망·재시작·Alt 후에도 어긋날 일 없음
    public sealed class FloorDarkModel {
        private readonly FloorDarkSettings _settings;
        private readonly FloorFadeTracker _fade;
        private readonly bool[] _lit;
        private bool _primed;

        public FloorDarkModel(int floorCount, FloorDarkSettings settings) {
            _settings = settings ?? new FloorDarkSettings();
            var count = floorCount < 0 ? 0 : floorCount;
            _fade = new FloorFadeTracker(count);
            _lit = new bool[count];
        }

        public int FloorCount => _lit.Length;

        public float Alpha(int floor) => _fade.Alpha(floor);
        public bool IsLit(int floor) => floor >= 0 && floor < _lit.Length && _lit[floor];
        public bool IsSettled => _fade.AllSettled;

        // 첫 평가는 페이드 없이 즉시 - 씬 시작 시 엉뚱한 상태에서 천천히 바뀌어 보이지 않게
        public void Evaluate(int currentFloor, bool holdsLight) {
            FloorDarkRules.Resolve(_lit.Length, currentFloor, holdsLight, _lit);
            for (var i = 0; i < _lit.Length; i++)
                _fade.SetTarget(i, _settings.TargetAlpha(_lit[i]));

            if (_primed) return;
            _fade.Snap();
            _primed = true;
        }

        // 컴포넌트 재활성 시 다음 Evaluate를 첫 평가로 취급
        public void Reprime() => _primed = false;

        // 값이 바뀐 층이 있으면 true
        public bool Tick(float unscaledDelta) {
            var swing = Math.Abs(_settings.SafeDarkAlpha - _settings.SafeLitAlpha);
            return _fade.Step(unscaledDelta, swing, _settings.SafeFadeSeconds);
        }
    }
}
