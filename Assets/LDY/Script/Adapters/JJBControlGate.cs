using JJB.Script;
using JJB.Script.Player;
using UnityEngine;

namespace LDY.Script
{
    [RequireComponent(typeof(JJBPlayer), typeof(JJBPlayerJump))]
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputLock))]
    [DefaultExecutionOrder(-100)]
    public class JJBControlGate : MonoBehaviour, IPlayerControl, IJumpBlock
    {
        private JJBPlayer _player;
        private JJBPlayerJump _jump;
        private Rigidbody2D _rb;
        private IInputLock _lock;
        private bool _suspended;
        private bool _jumpBlocked;

        private void Awake()
        {
            _player = GetComponent<JJBPlayer>();
            _jump = GetComponent<JJBPlayerJump>();
            _rb = GetComponent<Rigidbody2D>();
            _lock = GetComponent<PlayerInputLock>().Lock;
        }

        private void OnEnable()
        {
            _lock.LockChanged += HandleLockChanged;
            Apply();
        }

        private void OnDisable()
        {
            _lock.LockChanged -= HandleLockChanged;
        }

        public void SetSuspended(bool suspended)
        {
            if (_suspended == suspended)
                return;

            _suspended = suspended;
            Apply();

            if (suspended)
                ClearPendingJump();
        }

        private void HandleLockChanged(bool locked)
        {
            Apply(); 

            if (locked)
                _rb.linearVelocityX = 0f; // 잠기는 순간 미끄러지지 않게 수평 속도 제거
        }

        private void Apply()
        {
            if (_player == null)
                return;

            _player.enabled = !(_suspended || _lock.IsLocked); // 일시정지·입력 잠금 중 하나라도 걸리면 JJBPlayer 자체를 꺼서 이동 처리 중단
        }

        private void FixedUpdate()
        {
            if (_jumpBlocked)
                ClearPendingJump();
        }

        public void SetJumpBlocked(bool blocked)
        {
            _jumpBlocked = blocked;
            if (blocked)
            {
                _jump.enabled = false;
                return;
            }

            ClearPendingJump();
            _jump.enabled = true;
        }

        // JJBPlayerJump.OnDisable이 점프 요청 플래그를 초기화하는 걸 이용하는 꼼수
        private void ClearPendingJump()
        {
            if (_jump == null)
                return;

            bool wasEnabled = _jump.enabled;
            _jump.enabled = true;
            _jump.enabled = false;
            _jump.enabled = wasEnabled;
        }
    }
}
