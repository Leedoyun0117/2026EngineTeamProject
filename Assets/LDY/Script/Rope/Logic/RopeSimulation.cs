using System.Collections.Generic;
using UnityEngine;

namespace LDY.Script {
    // RopeCurve + 감쇠 곡선 묶음. 컨트롤러가 곡선 내부(pin, blend)를 몰라도 되게 분리
    public sealed class RopeSimulation {
        private readonly RopeCurve _curve;
        private readonly RopeDampingProfile _damping;
        private int _grabIndex = -1;
        private int _footIndex = -1;
        private bool _held;
        // 감쇠 곡선 입력
        private float _sinceRelease = float.PositiveInfinity;

        public RopeSimulation(RopeCurveTuning curve, RopeDampingTuning damping) {
            _curve = new RopeCurve(curve);
            _damping = new RopeDampingProfile(damping);
        }

        public bool IsHeld => _held;
        public int PinIndex => _curve.PinIndex;
        public int FootIndex => _curve.FootIndex;
        public float TotalLength => _curve.TotalLength;
        public float CurrentLength => _curve.CurrentLength;
        public float SegmentLength => _curve.SegmentLength;
        public IReadOnlyList<Vector2> Points => _curve.Points;

        public Vector2 PointVelocity(int index) {
            return _curve.VelocityOf(index);
        }

        public void Initialize(Vector2 anchor) {
            _held = false;
            _grabIndex = -1;
            _footIndex = -1;
            _sinceRelease = float.PositiveInfinity;
            _curve.Initialize(anchor);
        }

        public Vector2 PrepareGrab(Vector2 position) {
            var point = _curve.GetClosest(position, out var index);
            _grabIndex = index;
            return point;
        }

        // 고정만 풀고 속도 유지
        public void Release() {
            if (!_held)
                return;

            _held = false;
            _grabIndex = -1;
            _footIndex = -1;
            _sinceRelease = 0f;
            _curve.ClearPin();
        }

        public void Step(Vector2 anchor, float deltaTime) {
            _sinceRelease += deltaTime;
            var damping = _damping.AfterRelease(_sinceRelease);
            _curve.Step(anchor, damping, damping, deltaTime);
        }

        public void StepHeld(Vector2 anchor, float distance, Vector2 holdPosition, float deltaTime, FootPin? foot = null) {
            _held = true;
            var index = _curve.PinIndex >= 0 ? _curve.PinIndex : ResolveGrabIndex(distance);
            _curve.SetPin(index, holdPosition, distance);
            ApplyFoot(foot);
            _curve.Step(anchor, _damping.Held, _damping.HeldTail, deltaTime);
        }

        private void ApplyFoot(FootPin? foot) {
            if (!foot.HasValue) {
                _curve.ClearFootPin();
                _footIndex = -1;
                return;
            }

            if (_footIndex < 0)
                _footIndex = _curve.PinIndex + Mathf.Max(1, Mathf.RoundToInt(foot.Value.Distance / SegmentLength));

            _curve.SetFootPin(_footIndex, foot.Value.Target, foot.Value.Distance);
        }

        // 잡은 점 번호 없으면 거리로 계산
        private int ResolveGrabIndex(float distance) {
            return _grabIndex >= 0 ? _grabIndex : _curve.IndexAt(distance);
        }
    }
}
