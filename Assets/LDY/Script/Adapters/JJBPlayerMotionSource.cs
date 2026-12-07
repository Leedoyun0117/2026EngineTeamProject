using JJB.Script.Player;
using UnityEngine;

namespace LDY.Script {
    // PlayerRenderer용 움직임 정보를 JJB 플레이어에서 읽기만 함(상태 변경 없음)
    [RequireComponent(typeof(Rigidbody2D), typeof(JJBPlayerJump), typeof(PlayerInputLock))]
    public class JJBPlayerMotionSource : MonoBehaviour, IPlayerMotionSource {
        private const float GroundNormalY = 0.5f;

        [SerializeField] [Min(0f)] private float facingDeadZone = 0.05f;
        private readonly ContactPoint2D[] _contacts = new ContactPoint2D[8];
        private JJBPlayerJump _jump;
        private IInputLock _lock;

        private Rigidbody2D _rb;

        private void Awake() {
            _rb = GetComponent<Rigidbody2D>();
            _jump = GetComponent<JJBPlayerJump>();
            _lock = GetComponent<PlayerInputLock>().Lock;
        }

        public Vector2 Velocity => _rb.linearVelocity;
        public bool IsInputLocked => _lock.IsLocked;

        public int FacingSign {
            get {
                var vx = _rb.linearVelocity.x;
                return Mathf.Abs(vx) <= facingDeadZone ? 0 : vx > 0f ? 1 : -1;
            }
        }

        // 설정창에서 점프 차단으로 JJBPlayerJump가 꺼지면 땅 판정이 false로 굳어 버림
        // 그 경우 물리 접촉으로 대체 판정
        public bool IsGrounded => _jump.enabled ? _jump.IsGrounded : IsTouchingGround();

        private bool IsTouchingGround() {
            var count = _rb.GetContacts(_contacts);
            for (var i = 0; i < count; i++)
                if (_contacts[i].normal.y > GroundNormalY)
                    return true;

            return false;
        }
    }
}