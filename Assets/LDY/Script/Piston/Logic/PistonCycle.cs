using System;

namespace LDY.Piston {
    public enum PistonPhase {
        Idle,
        Slam,
        Hold,
        Rise
    }

    public readonly struct PistonTiming {
        public PistonTiming(float slamSpeed, float riseSpeed, float holdTime, float idleTime, float startDelay) {
            SlamSpeed = Math.Max(0f, slamSpeed);
            RiseSpeed = Math.Max(0f, riseSpeed);
            HoldTime = Math.Max(0f, holdTime);
            IdleTime = Math.Max(0f, idleTime);
            StartDelay = Math.Max(0f, startDelay);
        }

        public float SlamSpeed { get; }
        public float RiseSpeed { get; }
        public float HoldTime { get; }
        public float IdleTime { get; }
        public float StartDelay { get; }
    }

    // Offset은 대기 위치에서 내려간 거리. maxOffset(바닥까지 거리)은 매 틱 외부에서 받음
    public sealed class PistonCycle {
        private const float Epsilon = 0.0001f;

        private readonly PistonTiming _timing;
        private float _timer;

        public PistonCycle(PistonTiming timing) {
            _timing = timing;
            _timer = timing.StartDelay + timing.IdleTime;
        }

        public PistonPhase Phase { get; private set; } = PistonPhase.Idle;
        public float Offset { get; private set; }
        public bool IsSlamming => Phase == PistonPhase.Slam;

        // 고정변(Down: 머리 윗변, Up: 머리 아랫변) 높이
        public static float BaseAt(float restBase, float offset, PistonDirection direction) =>
            restBase + PistonAxis.Sign(direction) * Math.Max(0f, offset);

        public float BaseAt(float restBase, PistonDirection direction) => BaseAt(restBase, Offset, direction);

        // stopperBelow: 막는 게 상자(IPistonStopper)면 치워질 때까지 Hold 유지
        public float Tick(float dt, float maxOffset, bool stopperBelow) {
            dt = Math.Max(0f, dt);
            maxOffset = Math.Max(0f, maxOffset);
            if (Offset > maxOffset) Offset = maxOffset;

            switch (Phase) {
                case PistonPhase.Idle:
                    _timer -= dt;
                    if (_timer <= 0f) Phase = PistonPhase.Slam;
                    break;
                case PistonPhase.Slam:
                    Offset = Math.Min(maxOffset, Offset + _timing.SlamSpeed * dt);
                    if (Offset >= maxOffset - Epsilon) Enter(PistonPhase.Hold, _timing.HoldTime);
                    break;
                case PistonPhase.Hold:
                    if (Offset < maxOffset - Epsilon) {
                        Phase = PistonPhase.Slam;
                        break;
                    }

                    if (stopperBelow) break;
                    _timer -= dt;
                    if (_timer <= 0f) Phase = PistonPhase.Rise;
                    break;
                case PistonPhase.Rise:
                    Offset = Math.Max(0f, Offset - _timing.RiseSpeed * dt);
                    if (Offset <= Epsilon) {
                        Offset = 0f;
                        Enter(PistonPhase.Idle, _timing.IdleTime);
                    }

                    break;
            }

            return Offset;
        }

        private void Enter(PistonPhase phase, float timer) {
            Phase = phase;
            _timer = timer;
        }
    }
}
