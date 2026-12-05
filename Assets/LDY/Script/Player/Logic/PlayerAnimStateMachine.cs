using UnityEngine;

namespace LDY.Script {
    public readonly struct PlayerAnimInput {
        public readonly Vector2 Velocity;
        public readonly bool Grounded;
        public readonly bool Locked;
        public readonly float DeltaTime;
        public readonly bool ClipFinished;
        public readonly int ClipFrame;
        public readonly bool Grabbing;
        public readonly bool RopeHanging;
        public readonly RowMoveDirection RowMove;
        public readonly bool LandAvailable;
        public readonly bool Trapped;
        public readonly bool Dead;
        public readonly BoxPose BoxPose;

        // BoxPose.Grip(잡고 정지)일 때 멈출 클립이 pull인지(아니면 push).
        public readonly bool BoxHoldPull;

        public PlayerAnimInput(Vector2 velocity, bool grounded, bool locked, float deltaTime,
            bool clipFinished, int clipFrame, bool grabbing = false, RowMoveDirection rowMove = RowMoveDirection.None,
            bool ropeHanging = false, bool landAvailable = false, bool trapped = false, bool dead = false,
            BoxPose boxPose = BoxPose.None, bool boxHoldPull = false) {
            BoxPose = boxPose;
            BoxHoldPull = boxHoldPull;
            LandAvailable = landAvailable;
            Trapped = trapped;
            Dead = dead;
            Velocity = velocity;
            Grounded = grounded;
            Locked = locked;
            DeltaTime = deltaTime;
            ClipFinished = clipFinished;
            ClipFrame = clipFrame;
            Grabbing = grabbing;
            RopeHanging = ropeHanging;
            RowMove = rowMove;
        }
    }

    public class PlayerAnimStateMachine {
        private readonly AirStateTracker _air;
        private readonly PlayerAnimRules _rules;
        private float _idleTimer;
        private bool _airborne;

        public PlayerAnimStateMachine(PlayerAnimRules rules) {
            _rules = rules;
            _air = new AirStateTracker(rules);
        }

        public PlayerAnimId Current { get; private set; } = PlayerAnimId.Idle;
        public bool Changed { get; private set; }
        public int EntryFrame { get; private set; }

        // true면 Current 클립의 EntryFrame에서 멈춰 있어야 한다(잡고 정지).
        public bool Frozen { get; private set; }

        public PlayerAnimId Tick(in PlayerAnimInput input) {
            Changed = false;
            EntryFrame = 0;
            var wasFrozen = Frozen;
            Frozen = false;

            if (input.Dead || input.Trapped) {
                _air.Reset();
                _airborne = false;
                Enter(input.Dead ? PlayerAnimId.Death : PlayerAnimId.Trapped);
                return Current;
            }

            if (input.RopeHanging) {
                _air.Reset();
                _airborne = false;
                Enter(RopePose.For(input.RowMove));
                return Current;
            }

            if (input.Grabbing) {
                _air.Reset();
                _airborne = false;
                Enter(PlayerAnimId.Grab);
                return Current;
            }

            // 상자 포즈는 들어오면 그대로 쓴다. 점프·낙하·로프 중 제외는 BoxMoveTracker가 미리 None으로 걸러 준다.
            // 잡고 정지(Grip)는 마지막 push/pull 클립의 첫 프레임에서 멈춘다.
            if (input.BoxPose != BoxPose.None) {
                _air.Reset();
                _airborne = false;
                var hold = input.BoxPose == BoxPose.Grip;
                var id = hold ? (input.BoxHoldPull ? PlayerAnimId.Pull : PlayerAnimId.Push) : BoxPoseRules.AnimFor(input.BoxPose);
                Frozen = hold;
                if (id != Current || hold != wasFrozen) {
                    Current = id;
                    Changed = true;
                    _idleTimer = 0f;
                }

                return Current;
            }

            if (_air.TryResolve(input, out var airState)) {
                _airborne = input.RowMove == RowMoveDirection.None;
                Enter(airState);
                return Current;
            }

            var speed = Mathf.Abs(input.Velocity.x);
            var moving = speed >= _rules.idleSpeedThreshold;

            var landed = _airborne;
            _airborne = false;
            if (landed && input.LandAvailable && !moving) {
                Enter(PlayerAnimId.Land);
                return Current;
            }

            switch (Current) {
                case PlayerAnimId.Land:
                    if (moving || input.ClipFinished)
                        Enter(Locomotion(speed));
                    break;

                case PlayerAnimId.StandUp:
                    if (input.ClipFinished)
                        Enter(Locomotion(speed));
                    break;

                case PlayerAnimId.SitDown:
                    if (moving)
                        InterruptSit(input, speed);
                    else if (input.ClipFinished)
                        Enter(PlayerAnimId.SitLoop);
                    break;

                case PlayerAnimId.SitLoop:
                    if (moving)
                        Enter(PlayerAnimId.StandUp);
                    break;

                default:
                    TickFree(input, speed);
                    break;
            }

            return Current;
        }

        private void TickFree(in PlayerAnimInput input, float speed) {
            var target = Locomotion(speed);
            if (target != PlayerAnimId.Idle) {
                if (target != Current)
                    Enter(target);
                return;
            }

            if (Current != PlayerAnimId.Idle) {
                Enter(PlayerAnimId.Idle);
                return;
            }

            // 잠금 중에는 앉기 타이머가 멈춤
            if (input.Locked)
                return;

            _idleTimer += input.DeltaTime;
            if (_idleTimer >= _rules.sitDelay)
                Enter(PlayerAnimId.SitDown);
        }

        private void InterruptSit(in PlayerAnimInput input, float speed) {
            var entry = _rules.StandUpEntryFor(input.ClipFrame);
            if (entry < 0) {
                Enter(Locomotion(speed));
                return;
            }

            Enter(PlayerAnimId.StandUp);
            EntryFrame = entry;
        }

        // Run은 진입/이탈 속도가 달라서 깜빡이지 않음
        private PlayerAnimId Locomotion(float speed) {
            if (speed < _rules.idleSpeedThreshold)
                return PlayerAnimId.Idle;

            var runSpeed = Current == PlayerAnimId.Run ? _rules.runExitSpeed : _rules.runEnterSpeed;
            return speed >= runSpeed ? PlayerAnimId.Run : PlayerAnimId.Walk;
        }

        private void Enter(PlayerAnimId next) {
            if (next == Current)
                return;

            Current = next;
            Changed = true;
            _idleTimer = 0f;
        }
    }
}
