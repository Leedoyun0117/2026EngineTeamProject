using System;

namespace LDY.FloorDark {
    // 층별 알파를 목표값으로 등속 이동. 시간은 호출부가 unscaled 델타로 넘김
    // 속도 = |어둠 - 밝음| / fadeSeconds라 완전 왕복은 fadeSeconds, 중간에 방향 바뀌어도 이어서 진행
    public sealed class FloorFadeTracker {
        private readonly float[] _alpha;
        private readonly float[] _target;

        public FloorFadeTracker(int floorCount) {
            var count = floorCount < 0 ? 0 : floorCount;
            _alpha = new float[count];
            _target = new float[count];
        }

        public int Count => _alpha.Length;

        public float Alpha(int floor) => InRange(floor) ? _alpha[floor] : 0f;
        public float Target(int floor) => InRange(floor) ? _target[floor] : 0f;
        public bool IsSettled(int floor) => !InRange(floor) || _alpha[floor] == _target[floor];

        public bool AllSettled {
            get {
                for (var i = 0; i < _alpha.Length; i++)
                    if (_alpha[i] != _target[i]) return false;
                return true;
            }
        }

        public void SetTarget(int floor, float alpha) {
            if (InRange(floor)) _target[floor] = float.IsNaN(alpha) ? 0f : alpha;
        }

        // 첫 평가·씬 시작·재활성 시 즉시 목표값으로
        public void Snap() => Array.Copy(_target, _alpha, _alpha.Length);

        // swing = 어둠↔밝음 알파 차이. fullSwingSeconds 이하면 즉시
        // 값이 바뀐 층이 있으면 true
        public bool Step(float unscaledDelta, float swing, float fullSwingSeconds) {
            var changed = false;
            var instant = !(fullSwingSeconds > 0f) || !(swing > 0f);
            var step = instant || !(unscaledDelta > 0f) ? 0f : swing / fullSwingSeconds * unscaledDelta;

            for (var i = 0; i < _alpha.Length; i++) {
                var from = _alpha[i];
                if (from == _target[i]) continue;

                float next;
                if (instant) {
                    next = _target[i];
                } else {
                    var diff = _target[i] - from;
                    next = diff > 0f ? Math.Min(from + step, _target[i]) : Math.Max(from - step, _target[i]);
                }

                if (next != from) {
                    _alpha[i] = next;
                    changed = true;
                }
            }

            return changed;
        }

        private bool InRange(int floor) => floor >= 0 && floor < _alpha.Length;
    }
}
