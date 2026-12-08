using LDY.TitlePlayer;
using UnityEngine;

namespace LDY.Script {
    // 좌우 뒤집기는 TitlePlayerFacing 담당이라 FacingSign은 0
    [RequireComponent(typeof(TitlePlayerMotor), typeof(PlayerInputLock))]
    public sealed class TitlePlayerAnimator : MonoBehaviour, IPlayerMotionSource {
        private IMotorReadout _motor;
        private IInputLock _lock;

        private void Awake() {
            _motor = GetComponent<TitlePlayerMotor>();
            _lock = GetComponent<PlayerInputLock>().Lock;
        }

        public Vector2 Velocity => _motor.Velocity;
        public bool IsGrounded => _motor.IsGrounded;
        public int FacingSign => 0;
        public bool IsInputLocked => _lock.IsLocked;
    }
}
