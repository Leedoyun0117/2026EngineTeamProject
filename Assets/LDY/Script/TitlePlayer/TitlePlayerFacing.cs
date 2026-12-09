using LDY.TitlePlayer.Core;
using UnityEngine;

namespace LDY.TitlePlayer {
    // 좌우 뒤집기는 이 컴포넌트만. 데드존 안에선 마지막 방향 유지
    [RequireComponent(typeof(TitlePlayerMotor))]
    public sealed class TitlePlayerFacing : MonoBehaviour {
        [SerializeField] private SpriteRenderer sprite;
        [SerializeField] [Min(0f)] private float deadZone = 0.05f;

        private IMotorReadout _motor;
        private int _sign = 1;

        private void Awake() {
            _motor = GetComponent<TitlePlayerMotor>();
            if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        }

        // 멈춰 있을 땐 손대지 않음 → Alt 복귀가 되돌린 방향 덮어쓰기 방지
        private void LateUpdate() {
            var velocityX = _motor.Velocity.x;
            _sign = FacingRule.Next(velocityX, deadZone, _sign);
            if (sprite == null || Mathf.Abs(velocityX) <= deadZone) return;
            sprite.flipX = _sign < 0;
        }
    }
}
