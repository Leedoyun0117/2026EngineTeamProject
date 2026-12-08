using LDY.Audio;
using LDY.Audio.Core;
using LDY.PlayerLocate;
using UnityEngine;

namespace LDY.Script {
    // 팀원 점프 코드(JJBPlayerJump)엔 알림 이벤트가 없고 수정도 안 해서 IPlayerMotionSource를 읽어
    // 접지 → 공중 + 위 속도로 이륙 감지 후 SfxKey.Jump. StagePlayerAnimBootstrap이 런타임 부착(프리팹 수정 없음)
    // 복사 플레이어가 같이 뛰어도 소리 겹침 방지로 본체만
    [DisallowMultipleComponent]
    public sealed class PlayerJumpSfx : MonoBehaviour {
        private const float PrimaryRefreshSeconds = 0.5f;

        private IPlayerMotionSource _motion;
        private bool _wasGrounded = true;
        private bool _isPrimary = true;
        private float _primaryRefresh;

        private void Start() {
            _motion = GetComponent<IPlayerMotionSource>();
            if (_motion == null) {
                SfxHookLog.Failed("PlayerJumpSfx", $"{name}에 IPlayerMotionSource 없음 → 점프 소리 꺼짐");
                enabled = false;
                return;
            }

            _wasGrounded = _motion.IsGrounded;
            SfxHookLog.Connected("PlayerJumpSfx", $"{name} → Jump, 접지→공중+위 속도>{JumpRule.DefaultMinUpVelocity}");
        }

        private void Update() {
            if (_motion == null)
                return;

            _primaryRefresh -= Time.unscaledDeltaTime;
            if (_primaryRefresh <= 0f) {
                _primaryRefresh = PrimaryRefreshSeconds;
                _isPrimary = PrimaryPlayerLocator.IsPrimary(gameObject);
            }

            var grounded = _motion.IsGrounded;
            if (_isPrimary && JumpRule.IsTakeoff(_wasGrounded, grounded, _motion.Velocity.y, JumpRule.DefaultMinUpVelocity))
                SfxPlayer.Play(SfxKey.Jump);
            _wasGrounded = grounded;
        }
    }
}
