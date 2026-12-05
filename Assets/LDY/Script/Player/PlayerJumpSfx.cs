using LDY.Audio;
using LDY.Audio.Core;
using LDY.PlayerLocate;
using UnityEngine;

namespace LDY.Script {
    // 점프 소리. 팀원 점프 코드(JJBPlayerJump)에는 알림 이벤트가 없고 고치지도 않으므로, IPlayerMotionSource를 읽어
    // 접지 → 공중 + 위 속도로 이륙을 감지해 SfxKey.Jump를 낸다. StagePlayerAnimBootstrap이 런타임으로 붙인다(프리팹 수정 없음).
    // 복사 플레이어가 함께 뛰어도 겹치지 않게 본체만 낸다.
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
