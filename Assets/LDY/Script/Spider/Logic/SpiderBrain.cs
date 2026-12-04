using System;
using System.Collections.Generic;
using System.Linq;

namespace LDY.Spider {
    public enum SpiderState {
        Idle,
        Aim,
        Reposition,
        Telegraph,
        Stab,
        Stuck,
        Retract,
        Hurt,
        Flee,
        Gone
    }

    public struct SpiderBrainConfig {
        public int LegCount;
        public float AimDuration;
        public float TelegraphTime;
        public float LockTime;
        public float StuckTime;
        public float RetractTime;
        public float Cooldown;
        public float TargetError;
        public int SeversToDefeat;
        public float FleeTime;
        public float HurtTime;
        public float HurtCooldown;
        public IReadOnlyList<LegReach> Reach;
        public float Standoff;
        public float ArriveTolerance;
        public CombatZone Zone;
        // true면 몸이 움직이지 않으므로 사거리 밖일 때 자리를 옮기지 않고 기다린다. 기본값(false)은 기존 동작.
        public bool Pinned;
        // true면(고정 모드 전용) 공격 여부를 "플레이어가 공격 구역 안에 있는가"로만 정한다. 사거리 밖 목표는 닿는 곳까지만 찍는다.
        public bool ZoneGated;
        // 다리별로 실제 바닥에 닿는 가로 거리(자기 소켓 x 기준). 음수면 그 다리는 바닥에 닿지 못한다. null이면 제한 없음.
        public IReadOnlyList<float> LegHorizontal;
    }

    public sealed class SpiderBrain {
        private readonly SpiderBrainConfig _config;
        private readonly Func<float> _signedRandom;
        private readonly bool[] _alive;
        private float _idleLength;
        private float _nextIdleLength;
        private float _targetOffset;

        public SpiderBrain(SpiderBrainConfig config, Func<float> signedRandom) {
            _config = config;
            _signedRandom = signedRandom;
            _alive = new bool[config.LegCount];
            Array.Fill(_alive, true);
            ActiveLeg = -1;
            _idleLength = config.Cooldown;
            _nextIdleLength = config.Cooldown;
        }

        public SpiderState State { get; private set; } = SpiderState.Idle;
        public float Elapsed { get; private set; }
        public int ActiveLeg { get; private set; }
        public float TargetX { get; private set; }
        public float BodyGoalX { get; private set; }
        public int SeveredCount { get; private set; }
        public IReadOnlyList<bool> LegAlive => _alive;

        // 컨트롤러가 매 틱 Tick 전에 넣는다. ZoneGated일 때만 의미가 있다.
        public bool PlayerInZone { get; set; }
        // 마지막 상태 전이의 이유(디버그 로그용).
        public string LastReason { get; private set; } = "";

        // 텔레그래프 앞부분은 플레이어를 따라가고, LockTime 이후와 그 뒤 상태에서는 목표가 굳는다.
        public bool IsTargetLocked => State != SpiderState.Telegraph || Elapsed >= _config.LockTime;

        public bool IsStriking => State == SpiderState.Stab || State == SpiderState.Stuck;
        public bool IsFleeing => State == SpiderState.Flee || State == SpiderState.Gone;
        public bool HasActiveLeg => State >= SpiderState.Telegraph && State <= SpiderState.Retract;

        public float Progress => Fraction(Elapsed, DurationOf(State));

        public event Action<SpiderState> StateChanged;
        public event Action Defeated;

        public bool IsLegAlive(int leg) => leg >= 0 && leg < _alive.Length && _alive[leg];

        public void Tick(float deltaTime, float playerX, IReadOnlyList<float> legX) {
            Tick(deltaTime, playerX, legX.Count == 0 ? 0f : legX.Average(), legX);
        }

        public void Tick(float deltaTime, float playerX, float bodyX, IReadOnlyList<float> legX) {
            var before = Elapsed;
            Elapsed += deltaTime;
            switch (State) {
                case SpiderState.Idle when Elapsed >= _idleLength:
                    Enter(SpiderState.Aim);
                    break;
                case SpiderState.Aim:
                    TickAim(playerX, bodyX, legX);
                    break;
                case SpiderState.Reposition:
                    TickReposition(playerX, bodyX, legX);
                    break;
                case SpiderState.Telegraph:
                    TickTelegraph(playerX, before, legX);
                    break;
                case SpiderState.Stuck when Elapsed >= _config.StuckTime:
                    Enter(SpiderState.Retract);
                    break;
                case SpiderState.Retract when Elapsed >= _config.RetractTime:
                    Enter(SpiderState.Idle);
                    break;
                case SpiderState.Hurt when Elapsed >= _config.HurtTime:
                    _nextIdleLength = _config.HurtCooldown;
                    Enter(SpiderState.Idle);
                    break;
                case SpiderState.Flee when Elapsed >= _config.FleeTime:
                    Enter(SpiderState.Gone);
                    Defeated?.Invoke();
                    break;
            }
        }

        public void TipArrived() {
            if (State == SpiderState.Stab)
                Enter(SpiderState.Stuck);
        }

        public bool Sever(int leg) {
            if (!IsLegAlive(leg) || IsFleeing)
                return false;

            _alive[leg] = false;
            SeveredCount++;
            if (SeveredCount >= _config.SeversToDefeat)
                Enter(SpiderState.Flee);
            else if (leg == ActiveLeg && IsAttacking(State))
                Enter(SpiderState.Hurt);

            return true;
        }

        // LockTime을 넘기는 틱까지는 플레이어 위치를 한 번 더 받고, 그다음 틱부터 굳는다.
        // 직전 Elapsed를 그대로 비교한다(뺄셈으로 되돌리면 float 오차로 경계가 흔들린다).
        private void TickTelegraph(float playerX, float elapsedBefore, IReadOnlyList<float> legX) {
            if (elapsedBefore < _config.LockTime)
                TargetX = _config.ZoneGated ? ClampToLeg(playerX + _targetOffset, legX) : playerX + _targetOffset;

            if (Elapsed >= _config.TelegraphTime)
                Enter(SpiderState.Stab);
        }

        private void TickAim(float playerX, float bodyX, IReadOnlyList<float> legX) {
            if (_config.ZoneGated) {
                if (!PlayerInZone)
                    Enter(SpiderState.Idle, "공격 구역 밖");
                else if (Elapsed >= _config.AimDuration)
                    BeginTelegraph(playerX, bodyX, legX);
                return;
            }

            if (!Reaches(playerX, bodyX, legX))
                Enter(PinRule.MayReposition(_config.Pinned) ? SpiderState.Reposition : SpiderState.Idle);
            else if (Elapsed >= _config.AimDuration)
                BeginTelegraph(playerX, bodyX, legX);
        }

        private void TickReposition(float playerX, float bodyX, IReadOnlyList<float> legX) {
            BodyGoalX = AttackRangeRule.StandoffBodyX(playerX, bodyX, legX, _alive, _config.Standoff, _config.Zone);
            if (Math.Abs(bodyX - BodyGoalX) > _config.ArriveTolerance)
                return;

            Enter(Reaches(playerX, bodyX, legX) ? SpiderState.Aim : SpiderState.Idle);
        }

        private void BeginTelegraph(float playerX, float bodyX, IReadOnlyList<float> legX) {
            if (_config.ZoneGated) {
                BeginZoneTelegraph(playerX, legX);
                return;
            }

            _targetOffset = _signedRandom() * _config.TargetError;
            TargetX = playerX + _targetOffset;
            var leg = PickLeg(TargetX, bodyX, legX);
            if (leg < 0) {
                _targetOffset = 0f;
                TargetX = playerX;
                leg = PickLeg(TargetX, bodyX, legX);
            }

            if (leg < 0) {
                Enter(SpiderState.Idle);
                return;
            }

            ActiveLeg = leg;
            Enter(SpiderState.Telegraph);
        }

        // 구역 모드: 사거리 표 대신 다리마다 "소켓 x ± 바닥에 닿는 가로 거리"만 본다. 닿지 않는 목표는 닿는 곳까지 당겨 찍는다.
        private void BeginZoneTelegraph(float playerX, IReadOnlyList<float> legX) {
            _targetOffset = _signedRandom() * _config.TargetError;
            var leg = AttackRangeRule.PickReachable(playerX + _targetOffset, legX, _alive, _config.LegHorizontal, out var strikeX);
            if (leg < 0) {
                Enter(SpiderState.Idle, "바닥에 닿는 다리 없음");
                return;
            }

            ActiveLeg = leg;
            TargetX = strikeX;
            Enter(SpiderState.Telegraph, "구역 안 플레이어");
        }

        private float ClampToLeg(float x, IReadOnlyList<float> legX) {
            if (ActiveLeg < 0 || ActiveLeg >= legX.Count)
                return x;

            return AttackRangeRule.ClampToLeg(x, legX[ActiveLeg], HorizontalOf(ActiveLeg));
        }

        private float HorizontalOf(int leg) {
            return _config.LegHorizontal == null || leg >= _config.LegHorizontal.Count
                ? float.PositiveInfinity
                : _config.LegHorizontal[leg];
        }

        private bool Reaches(float playerX, float bodyX, IReadOnlyList<float> legX) {
            return _config.Reach == null || PickLeg(playerX, bodyX, legX) >= 0;
        }

        private int PickLeg(float targetX, float bodyX, IReadOnlyList<float> legX) {
            return _config.Reach == null
                ? LegPicker.Pick(targetX, legX, _alive)
                : AttackRangeRule.Pick(targetX, bodyX, legX, _alive, _config.Reach);
        }

        private void Enter(SpiderState next, string reason = "") {
            State = next;
            LastReason = reason;
            Elapsed = 0f;
            if (next == SpiderState.Idle) {
                ActiveLeg = -1;
                _idleLength = _nextIdleLength;
                _nextIdleLength = _config.Cooldown;
            }

            StateChanged?.Invoke(next);
        }

        private static bool IsAttacking(SpiderState state) {
            return state == SpiderState.Telegraph || state == SpiderState.Stab || state == SpiderState.Stuck;
        }

        private float DurationOf(SpiderState state) {
            switch (state) {
                case SpiderState.Telegraph: return _config.TelegraphTime;
                case SpiderState.Stuck: return _config.StuckTime;
                case SpiderState.Retract: return _config.RetractTime;
                case SpiderState.Hurt: return _config.HurtTime;
                case SpiderState.Flee: return _config.FleeTime;
                default: return 0f;
            }
        }

        private static float Fraction(float elapsed, float duration) {
            return duration <= 0f ? 0f : Math.Clamp(elapsed / duration, 0f, 1f);
        }
    }
}
